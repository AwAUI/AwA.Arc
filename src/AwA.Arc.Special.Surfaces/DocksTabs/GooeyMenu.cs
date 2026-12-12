using System;
using System.Collections.Generic;
using System.Globalization;
using System.Windows.Input;
using AwA.Arc.Motion;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Platform;
using AwAUI.Svg;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;

namespace AwA.Arc.Special;

/// <summary>Direction in which <see cref="GooeyMenu"/> action bubbles bud from the trigger.</summary>
public enum GooeyMenuDirection
{
    /// <summary>Bubbles bud upward from the trigger (the first sits just above it).</summary>
    Up,

    /// <summary>Bubbles bud downward from the trigger (the first sits just below it).</summary>
    Down,

    /// <summary>Bubbles bud to the left of the trigger (the first sits just to its left).</summary>
    Left,

    /// <summary>Bubbles bud to the right of the trigger (the first sits just to its right).</summary>
    Right,
}

/// <summary>Side where vertical <see cref="GooeyMenu"/> places its floating label pills.</summary>
public enum GooeyMenuLabelSide
{
    /// <summary>Before the bubbles in reading direction (left in left-to-right layouts).</summary>
    Start,

    /// <summary>After the bubbles in reading direction (right in left-to-right layouts).</summary>
    End,
}

/// <summary>
/// One budding action bubble inside <see cref="GooeyMenu"/>: a stroked glyph, a label pill (also its accessible name),
/// an optional single-character shortcut key, optional <see cref="ICommand"/>, danger tone, enabled and visible flags.
/// </summary>
public sealed class GooeyMenuItem
{
    public string Id { get; set; } = "";
    public string Label { get; set; } = "";
    public SvgDocument? Glyph { get; set; }
    public string? Shortcut { get; set; }
    public bool IsDanger { get; set; }
    public bool IsEnabled { get; set; } = true;
    public bool IsVisible { get; set; } = true;
    public ICommand? Command { get; set; }
    public object? CommandParameter { get; set; }
    public object? Tag { get; set; }

    internal bool MatchesShortcut(string? symbol) =>
        Shortcut is { Length: > 0 } shortcut
        && symbol is { Length: > 0 }
        && string.Equals(shortcut.Trim(), symbol.Trim(), StringComparison.OrdinalIgnoreCase);

    public override string ToString() => !string.IsNullOrEmpty(Label) ? Label : Id;
}

/// <summary>
/// A floating action button whose actions bud off it like liquid droplets with analytical tangent-continuous
/// cubic-Bezier metaball bridges, pinch off cleanly as surface tension breaks, and merge back in as one pull on close.
/// Labels fade in beside vertical menus and appear above the hovered or focused bubble on horizontal menus.
/// </summary>
public sealed partial class GooeyMenu : Component
{
    internal const int HitNone = -1;
    internal const int HitTrigger = -2;

    private static readonly IReadOnlyList<GooeyMenuItem> s_defaultItems =
    [
        new GooeyMenuItem { Id = "note", Label = "New note", Glyph = ArcIcons.FilePlus, Shortcut = "N" },
        new GooeyMenuItem { Id = "upload", Label = "Upload file", Glyph = ArcIcons.Upload, Shortcut = "U" },
        new GooeyMenuItem { Id = "share", Label = "Share link", Glyph = ArcIcons.Share2, Shortcut = "S" },
        new GooeyMenuItem { Id = "delete", Label = "Delete draft", Glyph = ArcIcons.Trash2, Shortcut = "D", IsDanger = true },
    ];

    private readonly State<bool?> _uncontrolledOpen = new((bool?)null);
    private readonly Ref<Element> _rootRef = new();
    private readonly Ref<Element> _surfaceRef = new();
    private readonly Ref<Element> _triggerRef = new();
    private readonly List<GooeyBubbleSlot> _slots = new();
    private readonly Dictionary<GooeyMenuItem, GooeyBubbleSlot> _slotScratch = new(ReferenceEqualityComparer.Instance);
    private readonly PathBuilder _liquidPathBuilder = new();

    private Action<DrawingSurfacePaintContext>? _drawDelegate;
    private VectorPath? _liquidPath;
    private bool _geometryDirty = true;
    private bool _hasActiveBridge;

    private GooeySpringState _triggerScale = new(1.0);
    private GooeySpringState _triggerRotation = new(0.0);
    private bool _reducedFadeActive;

    private bool _openInitialized;
    private bool _lastOpen;
    private GooeyMenuDirection _lastDirection;
    private GooeyMenuLabelSide _lastLabelSide;
    private double _lastSize;
    private double _lastGap;
    private bool _lastDisabled;
    private ArcMotionLevel _lastMotionLevel = ArcMotionLevel.Full;
    private bool _motionLevelInitialized;

    private int _hoveredTarget = HitNone;
    private int _pressedTarget = HitNone;
    private int _focusedIndex = -1;
    private bool _showFocusRing;
    private bool _pointerPressActive;
    private bool _pendingKeyboardFocusFirst;
    private int _paintVersion;

    private IDisposable? _animTimer;
    private TimeSpan _lastTickTime;
    private bool _hasLastTickTime;
    private UIRoot? _subscribedRoot;

    /// <summary>Actions displayed as budding bubbles (first item sits nearest the trigger).</summary>
    public IReadOnlyList<GooeyMenuItem>? Items { get; set; }

    /// <summary>Controlled open state. Leave null for uncontrolled open/close state.</summary>
    public bool? IsOpen { get; set; }

    /// <summary>Initial open state when <see cref="IsOpen"/> is uncontrolled.</summary>
    public bool DefaultOpen { get; set; }

    /// <summary>Direction in which action bubbles bud out from the trigger.</summary>
    public GooeyMenuDirection Direction { get; set; } = GooeyMenuDirection.Right;

    /// <summary>Side on which floating labels appear for vertical menus (<see cref="GooeyMenuDirection.Up"/> or <see cref="GooeyMenuDirection.Down"/>).</summary>
    public GooeyMenuLabelSide LabelSide { get; set; } = GooeyMenuLabelSide.End;

    /// <summary>Accessible name of the trigger button and menu.</summary>
    public string Label { get; set; } = "Quick actions";

    /// <summary>Optional 24x24 stroked trigger glyph; defaults to <see cref="ArcIcons.Plus"/> and rotates 45 degrees when open.</summary>
    public SvgDocument? TriggerGlyph { get; set; }

    /// <summary>Diameter of the round trigger button in px (default 56). Action bubbles are 80% of this size.</summary>
    public float TriggerSize { get; set; } = (float)GooeyMenuPainter.DefaultTriggerSize;

    /// <summary>Optional alias for <see cref="TriggerSize"/> matching official Arc's <c>Size</c> property.</summary>
    public float? Size { get; set; }

    /// <summary>Edge-to-edge gap between resting bubbles in px (default 14).</summary>
    public float Gap { get; set; } = (float)GooeyMenuPainter.DefaultGap;

    /// <summary>Whether clicking outside an open menu closes it automatically (default true).</summary>
    public bool CloseOnOutsideClick { get; set; } = true;

    /// <summary>Whether invoking an action closes the menu automatically (default true).</summary>
    public bool CloseOnInvoke { get; set; } = true;

    /// <summary>Disables the trigger and all action bubbles.</summary>
    public bool IsDisabled { get; set; }

    /// <summary>Right-to-left reading direction override (flips <see cref="LabelSide"/> <see cref="GooeyMenuLabelSide.Start"/> / <see cref="GooeyMenuLabelSide.End"/>).</summary>
    public bool IsRtl { get; set; }

    /// <summary>Optional fill override for the liquid trigger, action bubbles, and metaball bridges (defaults to theme Accent).</summary>
    public Color? LiquidColor { get; set; }

    /// <summary>Optional fill override for the closed trigger on pointer hover (defaults to theme AccentStrong).</summary>
    public Color? LiquidHoverColor { get; set; }

    /// <summary>Optional stroke override for glyphs inside normal liquid bubbles (defaults to theme AccentForeground).</summary>
    public Color? LiquidForeground { get; set; }

    /// <summary>Optional fill override for danger-marked action bubbles (defaults to theme Danger).</summary>
    public Color? DangerColor { get; set; }

    /// <summary>Optional stroke override for glyphs inside danger bubbles (defaults to theme Background).</summary>
    public Color? DangerForeground { get; set; }

    /// <summary>Invoked when an action bubble is activated by click, tap, label click, keyboard, or shortcut.</summary>
    public Action<GooeyMenuItem, int>? OnItemInvoked { get; set; }

    /// <summary>Invoked whenever the menu opens or closes.</summary>
    public Action<bool>? OnOpenChange { get; set; }

    /// <summary>Additional CSS classes merged onto the root element.</summary>
    public string? Class { get; set; }

    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    /// <summary>Opens the menu so its action bubbles bud out from the trigger.</summary>
    public void Open() => SetOpenState(true, raiseCallback: true);

    /// <summary>Closes the menu so its action bubbles merge back into the trigger.</summary>
    public void Close() => SetOpenState(false, raiseCallback: true);

    /// <summary>Opens the menu when closed, or closes it when open.</summary>
    public void Toggle() => SetOpenState(!CurrentIsOpen, raiseCallback: true);

    // Internal inspection hooks for fidelity tests (mirroring TKCode.Arc's test API).
    internal bool CurrentIsOpen => IsOpen ?? (_uncontrolledOpen.Peek() ?? DefaultOpen);
    internal int VisibleCount => _slots.Count;
    internal double TriggerRotation => _triggerRotation.Value;
    internal double TriggerScale => _triggerScale.Value;
    internal int FocusedVisibleIndex => _focusedIndex;
    internal int HoveredTarget => _hoveredTarget;
    internal int PressedTarget => _pressedTarget;
    internal bool IsMotionRunning => _animTimer is not null;

    internal bool HasActiveBridge
    {
        get
        {
            EnsureLiquidGeometry();
            return _hasActiveBridge;
        }
    }

    internal Point BubbleCenter(int visibleIndex)
    {
        if (visibleIndex < 0 || visibleIndex >= _slots.Count)
        {
            return TriggerCenter;
        }
        return ComputeBubbleCenter(visibleIndex, _slots[visibleIndex].Travel.Value);
    }

    internal double BubbleRadius(int visibleIndex)
    {
        if (visibleIndex < 0 || visibleIndex >= _slots.Count)
        {
            return 0.0;
        }
        return ComputeBubbleRadius(_slots[visibleIndex]);
    }

    internal double BubbleTravel(int visibleIndex) =>
        visibleIndex >= 0 && visibleIndex < _slots.Count ? _slots[visibleIndex].Travel.Value : 0.0;

    internal double BubbleOpacity(int visibleIndex) =>
        visibleIndex >= 0 && visibleIndex < _slots.Count ? _slots[visibleIndex].FadeOpacity : 0.0;

    internal double LabelOpacity(int visibleIndex) =>
        visibleIndex >= 0 && visibleIndex < _slots.Count ? _slots[visibleIndex].LabelOpacity : 0.0;

    internal bool Advance(double seconds) => StepMotion(seconds);

    private double EffectiveSize => Math.Clamp((double)(Size ?? TriggerSize), 32.0, 96.0);
    private double EffectiveGap => Math.Max(0.0, (double)Gap);
    private bool IsVerticalDirection => Direction is GooeyMenuDirection.Up or GooeyMenuDirection.Down;
    private bool PlaceLabelOnLeft => (LabelSide == GooeyMenuLabelSide.Start) ^ IsRtl;
    private Point TriggerCenter => new((float)(EffectiveSize * 0.5), (float)(EffectiveSize * 0.5));
    private double TriggerBaseRadius => EffectiveSize * 0.5;
    private double BubbleBaseRadius => EffectiveSize * GooeyMenuPainter.BubbleScale * 0.5;

    private static ArcMotionLevel CurrentMotionLevel => ArcThemeManager.Peek().MotionLevel;
    private static bool IsFullMotion => CurrentMotionLevel == ArcMotionLevel.Full;

    protected override void OnUnmount()
    {
        StopAnimation();
        UnsubscribeRootInput();
        _hoveredTarget = HitNone;
        _pressedTarget = HitNone;
        _focusedIndex = -1;
        _showFocusRing = false;
        _pointerPressActive = false;
        _pendingKeyboardFocusFirst = false;
    }

    protected override Node Build()
    {
        var tokens = ArcThemeManager.Tokens;
        var items = Items is { Count: > 0 } custom ? custom : s_defaultItems;
        double size = EffectiveSize;
        double gap = EffectiveGap;

        if (!_openInitialized)
        {
            _openInitialized = true;
            _lastOpen = IsOpen ?? (_uncontrolledOpen.Value ?? DefaultOpen);
            if (IsDisabled)
            {
                _lastOpen = false;
            }
            _lastDirection = Direction;
            _lastLabelSide = LabelSide;
            _lastSize = size;
            _lastGap = gap;
            _lastDisabled = IsDisabled;
            _lastMotionLevel = tokens.MotionLevel;
            _motionLevelInitialized = true;

            SyncSlots(items, _lastOpen);
            SnapAll(_lastOpen, invalidate: false);
        }
        else
        {
            bool openNow = IsOpen ?? (_uncontrolledOpen.Value ?? DefaultOpen);
            if (IsDisabled && openNow)
            {
                openNow = false;
            }

            SyncSlots(items, openNow);

            if (_motionLevelInitialized && _lastMotionLevel != tokens.MotionLevel)
            {
                _lastMotionLevel = tokens.MotionLevel;
                OnMotionLevelChanged(tokens.MotionLevel, openNow);
            }

            bool layoutPropsChanged =
                _lastDirection != Direction
                || _lastLabelSide != LabelSide
                || Math.Abs(_lastSize - size) > 1e-4
                || Math.Abs(_lastGap - gap) > 1e-4;
            if (layoutPropsChanged)
            {
                _lastDirection = Direction;
                _lastLabelSide = LabelSide;
                _lastSize = size;
                _lastGap = gap;
                MarkGeometryDirty();
                UpdateInteractionSprings(openNow);
            }

            if (IsDisabled && !_lastDisabled)
            {
                _hoveredTarget = HitNone;
                _pressedTarget = HitNone;
                _focusedIndex = -1;
                _showFocusRing = false;
                UpdateInteractionSprings(openNow);
            }
            _lastDisabled = IsDisabled;

            if (openNow != _lastOpen)
            {
                _lastOpen = openNow;
                ApplyOpenTransition(openNow);
            }
        }

        bool open = IsOpen ?? (_uncontrolledOpen.Value ?? DefaultOpen);
        if (IsDisabled)
        {
            open = false;
        }

        SyncRootInputSubscription(open);

        _drawDelegate ??= PaintSurface;
        _paintVersion++;

        var surface = new DrawingSurface(_drawDelegate)
        {
            Key = "surface",
            Ref = _surfaceRef,
            Width = (float)size,
            Height = (float)size,
            ClipToBounds = false,
            PaintVersion = _paintVersion,
            Class = "block pointer-events-none",
            Style = FormattableString.Invariant($"width: {size:0.##}px; height: {size:0.##}px;"),
        };
        surface.Attributes["data-slot"] = "arc-gooey-menu-surface";

        var triggerBtn = new UIButton
        {
            Key = "trigger",
            Ref = _triggerRef,
            Disabled = IsDisabled,
            Style = FormattableString.Invariant($"left: 0px; top: 0px; width: {size:0.##}px; height: {size:0.##}px;"),
            Class = ArcSpecialParts.Cn(
                "absolute z-10 rounded-pill bg-transparent border-0 p-0 outline-none",
                IsDisabled ? "cursor-not-allowed" : "cursor-pointer"),
            OnPointerEnter = _ => HandleTriggerPointerEnter(),
            OnPointerLeave = _ => HandleTriggerPointerLeave(),
            OnPointerDown = HandleTriggerPointerDown,
            OnPointerUp = _ => HandleTriggerPointerUp(),
            OnClick = _ => HandleTriggerClick(),
            OnFocus = _ => HandleTriggerFocus(),
            OnBlur = _ => HandleTriggerBlur(),
            OnKeyDown = HandleKeyDown,
        };
        triggerBtn.Attributes["type"] = "button";
        triggerBtn.Attributes["aria-label"] = Label;
        triggerBtn.Attributes["aria-haspopup"] = "menu";
        triggerBtn.Attributes["aria-expanded"] = open ? "true" : "false";
        triggerBtn.Attributes["data-slot"] = "arc-gooey-menu-trigger";

        var children = new NodeList(2 + (open ? _slots.Count * 2 : 0));
        children.Add(surface);
        children.Add(triggerBtn);

        if (open)
        {
            double bubbleR = BubbleBaseRadius;
            double hitR = Math.Max(GooeyMenuPainter.MinTouchTargetRadius, bubbleR);
            bool vertical = IsVerticalDirection;
            bool placeLeft = PlaceLabelOnLeft;

            for (int i = 0; i < _slots.Count; i++)
            {
                int visibleIdx = i;
                GooeyBubbleSlot slot = _slots[i];
                GooeyMenuItem item = slot.Item;
                Point restCenter = ComputeBubbleCenter(i, 1.0);

                string itemStyle = FormattableString.Invariant(
                    $"left: {restCenter.X - hitR:0.##}px; top: {restCenter.Y - hitR:0.##}px; width: {hitR * 2.0:0.##}px; height: {hitR * 2.0:0.##}px;");

                var bubbleBtn = new UIButton
                {
                    Key = FormattableString.Invariant($"item-{i}"),
                    Style = itemStyle,
                    Disabled = !item.IsEnabled || IsDisabled,
                    Class = ArcSpecialParts.Cn(
                        "absolute rounded-pill bg-transparent border-0 p-0 outline-none",
                        item.IsEnabled && !IsDisabled ? "cursor-pointer" : "cursor-not-allowed"),
                    OnPointerEnter = _ => HandleItemPointerEnter(visibleIdx),
                    OnPointerLeave = _ => HandleItemPointerLeave(visibleIdx),
                    OnPointerDown = e => HandleItemPointerDown(visibleIdx, e),
                    OnPointerUp = _ => HandleItemPointerUp(visibleIdx),
                    OnClick = _ => HandleItemClick(visibleIdx),
                    OnKeyDown = HandleKeyDown,
                };
                bubbleBtn.Attributes["type"] = "button";
                bubbleBtn.Attributes["role"] = "menuitem";
                bubbleBtn.Attributes["tabindex"] = "-1";
                bubbleBtn.Attributes["aria-label"] = item.Label;
                if (!string.IsNullOrWhiteSpace(item.Shortcut))
                {
                    bubbleBtn.Attributes["aria-keyshortcuts"] = item.Shortcut.Trim().ToUpperInvariant();
                }
                bubbleBtn.Attributes["data-slot"] = "arc-gooey-menu-item";
                if (!string.IsNullOrEmpty(item.Id))
                {
                    bubbleBtn.Attributes["data-item-id"] = item.Id;
                }
                if (item.IsDanger)
                {
                    bubbleBtn.Attributes["data-danger"] = "true";
                }
                children.Add(bubbleBtn);

                if (vertical && !string.IsNullOrWhiteSpace(item.Label))
                {
                    Rect pillRect = GooeyMenuPainter.ComputeLabelPillRect(
                        slot,
                        restCenter,
                        bubbleR,
                        isVertical: true,
                        placeOnLeft: placeLeft,
                        applySlide: false,
                        fullMotion: false);
                    if (pillRect.Width > 0f && pillRect.Height > 0f)
                    {
                        string pillStyle = FormattableString.Invariant(
                            $"left: {pillRect.X:0.##}px; top: {pillRect.Y:0.##}px; width: {pillRect.Width:0.##}px; height: {pillRect.Height:0.##}px;");
                        var labelHit = new UIButton
                        {
                            Key = FormattableString.Invariant($"label-{i}"),
                            Style = pillStyle,
                            Disabled = !item.IsEnabled || IsDisabled,
                            Class = ArcSpecialParts.Cn(
                                "absolute rounded-pill bg-transparent border-0 p-0 outline-none",
                                item.IsEnabled && !IsDisabled ? "cursor-pointer" : "cursor-not-allowed"),
                            OnPointerEnter = _ => HandleItemPointerEnter(visibleIdx),
                            OnPointerLeave = _ => HandleItemPointerLeave(visibleIdx),
                            OnPointerDown = e => HandleItemPointerDown(visibleIdx, e),
                            OnPointerUp = _ => HandleItemPointerUp(visibleIdx),
                            OnClick = _ => HandleItemClick(visibleIdx),
                            OnKeyDown = HandleKeyDown,
                        };
                        labelHit.Attributes["type"] = "button";
                        labelHit.Attributes["tabindex"] = "-1";
                        labelHit.Attributes["aria-hidden"] = "true";
                        labelHit.Attributes["data-slot"] = "arc-gooey-menu-label";
                        children.Add(labelHit);
                    }
                }
            }
        }

        string rootStyle = FormattableString.Invariant($"width: {size:0.##}px; height: {size:0.##}px;");
        var root = ArcSpecialParts.Style(
            new Div
            {
                Ref = _rootRef,
                Style = rootStyle,
                Class = ArcSpecialParts.Cn(
                    "relative inline-block select-none",
                    open ? "z-30" : "z-10",
                    IsDisabled ? "opacity-45" : null),
                Children = children,
            },
            "arc-gooey-menu",
            "relative inline-block select-none",
            Class,
            Rest);
        root.Attributes["data-state"] = open ? "open" : "closed";
        root.Attributes["data-direction"] = Direction switch
        {
            GooeyMenuDirection.Up => "up",
            GooeyMenuDirection.Down => "down",
            GooeyMenuDirection.Left => "left",
            _ => "right",
        };
        if (IsDisabled)
        {
            root.Attributes["data-disabled"] = "true";
        }
        return root;
    }

    // ---- Slot synchronization --------------------------------------------------------------------------------------

    private void SyncSlots(IReadOnlyList<GooeyMenuItem> items, bool open)
    {
        GooeyMenuItem? focusedItem = _focusedIndex >= 0 && _focusedIndex < _slots.Count ? _slots[_focusedIndex].Item : null;
        GooeyMenuItem? hoveredItem = _hoveredTarget >= 0 && _hoveredTarget < _slots.Count ? _slots[_hoveredTarget].Item : null;
        GooeyMenuItem? pressedItem = _pressedTarget >= 0 && _pressedTarget < _slots.Count ? _slots[_pressedTarget].Item : null;

        _slotScratch.Clear();
        for (int i = 0; i < _slots.Count; i++)
        {
            _slotScratch[_slots[i].Item] = _slots[i];
        }
        _slots.Clear();

        for (int i = 0; i < items.Count; i++)
        {
            GooeyMenuItem item = items[i];
            if (item is null || !item.IsVisible)
            {
                continue;
            }
            if (_slotScratch.Remove(item, out var existing))
            {
                existing.SourceIndex = i;
                _slots.Add(existing);
            }
            else
            {
                var slot = new GooeyBubbleSlot(item, i);
                if (open)
                {
                    slot.Travel.Jump(1.0);
                    slot.FadeOpacity = 1.0;
                    slot.LabelOpacity = IsVerticalDirection ? 1.0 : 0.0;
                    slot.TargetLabelOpacity = slot.LabelOpacity;
                }
                else
                {
                    slot.Travel.Jump(0.0);
                    slot.FadeOpacity = 0.0;
                    slot.LabelOpacity = 0.0;
                    slot.TargetLabelOpacity = 0.0;
                }
                _slots.Add(slot);
            }
        }
        _slotScratch.Clear();

        _focusedIndex = focusedItem is not null && focusedItem.IsEnabled ? FindVisibleIndex(focusedItem) : -1;
        if (_hoveredTarget >= 0)
        {
            _hoveredTarget = hoveredItem is not null && hoveredItem.IsEnabled ? FindVisibleIndex(hoveredItem) : HitNone;
        }
        if (_pressedTarget >= 0)
        {
            _pressedTarget = pressedItem is not null && pressedItem.IsEnabled ? FindVisibleIndex(pressedItem) : HitNone;
        }
        MarkGeometryDirty();
    }

    private int FindVisibleIndex(GooeyMenuItem item)
    {
        for (int i = 0; i < _slots.Count; i++)
        {
            if (ReferenceEquals(_slots[i].Item, item))
            {
                return i;
            }
        }
        return -1;
    }

    // ---- Open/Close transitions ------------------------------------------------------------------------------------

    private void SetOpenState(bool nextOpen, bool raiseCallback)
    {
        if (IsDisabled && nextOpen)
        {
            return;
        }
        bool current = CurrentIsOpen;
        if (current == nextOpen)
        {
            return;
        }

        if (!IsOpen.HasValue)
        {
            _lastOpen = nextOpen;
            ApplyOpenTransition(nextOpen);
            _uncontrolledOpen.Value = nextOpen;
        }

        if (raiseCallback)
        {
            OnOpenChange?.Invoke(nextOpen);
        }
    }

    private void ApplyOpenTransition(bool open)
    {
        if (open)
        {
            if (_pendingKeyboardFocusFirst)
            {
                _pendingKeyboardFocusFirst = false;
                _focusedIndex = FirstEnabledVisibleIndex();
            }
        }
        else
        {
            _pendingKeyboardFocusFirst = false;
            _focusedIndex = -1;
            if (_hoveredTarget >= 0)
            {
                _hoveredTarget = HitNone;
            }
            if (_pressedTarget >= 0)
            {
                _pressedTarget = HitNone;
            }
        }

        SyncRootInputSubscription(open);
        RetargetOpenClose(open);
        InvalidateSurface();
    }

    // ---- Root outside-click & pointer-up tracking ------------------------------------------------------------------

    private void SyncRootInputSubscription(bool open)
    {
        UIRoot? root = Root;
        bool wantSubscription = root is not null && (open || _pressedTarget != HitNone);
        if (!wantSubscription)
        {
            UnsubscribeRootInput();
            return;
        }
        if (ReferenceEquals(_subscribedRoot, root))
        {
            return;
        }
        UnsubscribeRootInput();
        _subscribedRoot = root;
        _subscribedRoot!.Input.PreviewPointerDown += OnRootPreviewPointerDown;
        _subscribedRoot.Input.PreviewPointerUp += OnRootPreviewPointerUp;
    }

    private void UnsubscribeRootInput()
    {
        if (_subscribedRoot is not null)
        {
            _subscribedRoot.Input.PreviewPointerDown -= OnRootPreviewPointerDown;
            _subscribedRoot.Input.PreviewPointerUp -= OnRootPreviewPointerUp;
            _subscribedRoot = null;
        }
    }

    private void OnRootPreviewPointerDown(PointerEvent e)
    {
        if (!CurrentIsOpen || !CloseOnOutsideClick)
        {
            return;
        }
        if (IsInsideElement(e.Target, _rootRef.Current))
        {
            return;
        }
        SetOpenState(false, raiseCallback: true);
    }

    private void OnRootPreviewPointerUp(PointerEvent e)
    {
        _pointerPressActive = false;
        if (_pressedTarget != HitNone)
        {
            _pressedTarget = HitNone;
            UpdateInteractionSprings(CurrentIsOpen);
            InvalidateSurface();
        }
        if (!CurrentIsOpen)
        {
            UnsubscribeRootInput();
        }
    }

    private static bool IsInsideElement(Element? target, Element? ancestor)
    {
        if (target is null || ancestor is null)
        {
            return false;
        }
        for (Element? cur = target; cur is not null; cur = cur.Parent)
        {
            if (ReferenceEquals(cur, ancestor))
            {
                return true;
            }
        }
        return false;
    }

    // ---- Pointer & focus handlers ----------------------------------------------------------------------------------

    private void HandleTriggerPointerEnter()
    {
        if (IsDisabled) return;
        SetHoveredTarget(HitTrigger);
    }

    private void HandleTriggerPointerLeave()
    {
        if (_hoveredTarget == HitTrigger)
        {
            SetHoveredTarget(HitNone);
        }
    }

    private void HandleTriggerPointerDown(PointerEvent e)
    {
        if (IsDisabled) return;
        if (e.Button != PointerButtons.Left) return;
        _pointerPressActive = true;
        _showFocusRing = false;
        _pressedTarget = HitTrigger;
        SyncRootInputSubscription(CurrentIsOpen);
        UpdateInteractionSprings(CurrentIsOpen);
        InvalidateSurface();
    }

    private void HandleTriggerPointerUp()
    {
        _pointerPressActive = false;
        if (_pressedTarget == HitTrigger)
        {
            _pressedTarget = HitNone;
            UpdateInteractionSprings(CurrentIsOpen);
            InvalidateSurface();
        }
    }

    private void HandleTriggerClick()
    {
        if (IsDisabled) return;
        _showFocusRing = false;
        _focusedIndex = -1;
        Toggle();
    }

    private void HandleTriggerFocus()
    {
        if (!_pointerPressActive)
        {
            _showFocusRing = true;
        }
        InvalidateSurface();
    }

    private void HandleTriggerBlur()
    {
        // Only dismiss focus ring / open menu when focus leaves the menu entirely (not moving to an internal child).
        Element? nextFocused = Root?.FocusManager.FocusedElement;
        if (IsInsideElement(nextFocused, _rootRef.Current))
        {
            return;
        }
        _focusedIndex = -1;
        _showFocusRing = false;
        InvalidateSurface();
    }

    private void HandleItemPointerEnter(int visibleIndex)
    {
        if (IsDisabled || visibleIndex < 0 || visibleIndex >= _slots.Count || !_slots[visibleIndex].Item.IsEnabled)
        {
            return;
        }
        SetHoveredTarget(visibleIndex);
    }

    private void HandleItemPointerLeave(int visibleIndex)
    {
        if (_hoveredTarget == visibleIndex)
        {
            SetHoveredTarget(HitNone);
        }
    }

    private void HandleItemPointerDown(int visibleIndex, PointerEvent e)
    {
        if (IsDisabled || visibleIndex < 0 || visibleIndex >= _slots.Count || !_slots[visibleIndex].Item.IsEnabled)
        {
            return;
        }
        if (e.Button != PointerButtons.Left) return;
        _pointerPressActive = true;
        _showFocusRing = false;
        _pressedTarget = visibleIndex;
        SyncRootInputSubscription(CurrentIsOpen);
        UpdateInteractionSprings(CurrentIsOpen);
        InvalidateSurface();
    }

    private void HandleItemPointerUp(int visibleIndex)
    {
        _pointerPressActive = false;
        if (_pressedTarget == visibleIndex)
        {
            _pressedTarget = HitNone;
            UpdateInteractionSprings(CurrentIsOpen);
            InvalidateSurface();
        }
    }

    private void HandleItemClick(int visibleIndex)
    {
        if (IsDisabled) return;
        _showFocusRing = false;
        InvokeVisibleAt(visibleIndex, fromKeyboard: false);
    }

    private void SetHoveredTarget(int target)
    {
        if (target == _hoveredTarget)
        {
            return;
        }
        _hoveredTarget = target;
        UpdateInteractionSprings(CurrentIsOpen);
        InvalidateSurface();
    }

    // ---- Keyboard navigation (WAI-ARIA Menu Button + Shortcuts) ----------------------------------------------------

    private void HandleKeyDown(KeyEvent e)
    {
        if (IsDisabled)
        {
            return;
        }
        bool open = CurrentIsOpen;
        bool hasModifiers = (e.Modifiers & (KeyModifiers.Control | KeyModifiers.Alt | KeyModifiers.Meta)) != 0;

        if (string.Equals(e.Key, "Tab", StringComparison.Ordinal))
        {
            if (open)
            {
                _focusedIndex = -1;
                _showFocusRing = false;
                SetOpenState(false, raiseCallback: true);
            }
            return;
        }

        if (string.Equals(e.Key, "Escape", StringComparison.Ordinal) && !hasModifiers)
        {
            if (open)
            {
                e.PreventDefault();
                _focusedIndex = -1;
                _showFocusRing = true;
                SetOpenState(false, raiseCallback: true);
                _triggerRef.Current?.Focus();
                InvalidateSurface();
            }
            return;
        }

        if ((string.Equals(e.Key, "Enter", StringComparison.Ordinal) || string.Equals(e.Key, " ", StringComparison.Ordinal))
            && !hasModifiers)
        {
            e.PreventDefault();
            if (!open)
            {
                _showFocusRing = true;
                _pendingKeyboardFocusFirst = true;
                SetOpenState(true, raiseCallback: true);
                UpdateInteractionSprings(true);
            }
            else if (_focusedIndex >= 0 && _focusedIndex < _slots.Count)
            {
                InvokeVisibleAt(_focusedIndex, fromKeyboard: true);
            }
            else
            {
                SetOpenState(false, raiseCallback: true);
            }
            return;
        }

        if (e.Key is "ArrowUp" or "ArrowDown" or "ArrowLeft" or "ArrowRight")
        {
            if (!open)
            {
                bool opensWithKey = e.Key is "ArrowUp" or "ArrowDown"
                    || (!IsVerticalDirection && e.Key is "ArrowLeft" or "ArrowRight");
                if (opensWithKey)
                {
                    e.PreventDefault();
                    _showFocusRing = true;
                    _pendingKeyboardFocusFirst = true;
                    SetOpenState(true, raiseCallback: true);
                    UpdateInteractionSprings(true);
                }
                return;
            }

            e.PreventDefault();
            int step = ArrowStep(e.Key);
            int next = _focusedIndex < 0
                ? (step > 0 ? FirstEnabledVisibleIndex() : LastEnabledVisibleIndex())
                : StepEnabledVisible(_focusedIndex, step);
            if (next >= 0)
            {
                _focusedIndex = next;
                _showFocusRing = true;
                UpdateInteractionSprings(true);
                InvalidateSurface();
            }
            return;
        }

        if (open && string.Equals(e.Key, "Home", StringComparison.Ordinal))
        {
            e.PreventDefault();
            int first = FirstEnabledVisibleIndex();
            if (first >= 0)
            {
                _focusedIndex = first;
                _showFocusRing = true;
                UpdateInteractionSprings(true);
                InvalidateSurface();
            }
            return;
        }

        if (open && string.Equals(e.Key, "End", StringComparison.Ordinal))
        {
            e.PreventDefault();
            int last = LastEnabledVisibleIndex();
            if (last >= 0)
            {
                _focusedIndex = last;
                _showFocusRing = true;
                UpdateInteractionSprings(true);
                InvalidateSurface();
            }
            return;
        }

        if (open && !hasModifiers && e.Key is { Length: 1 } sym && char.IsLetterOrDigit(sym[0]))
        {
            for (int i = 0; i < _slots.Count; i++)
            {
                GooeyMenuItem item = _slots[i].Item;
                if (item.IsEnabled && item.MatchesShortcut(sym))
                {
                    e.PreventDefault();
                    InvokeVisibleAt(i, fromKeyboard: true);
                    return;
                }
            }
        }
    }

    private int ArrowStep(string key) => Direction switch
    {
        GooeyMenuDirection.Up => key is "ArrowUp" or "ArrowRight" ? 1 : -1,
        GooeyMenuDirection.Down => key is "ArrowDown" or "ArrowRight" ? 1 : -1,
        GooeyMenuDirection.Right => key is "ArrowRight" or "ArrowDown" ? 1 : -1,
        GooeyMenuDirection.Left => key is "ArrowLeft" or "ArrowDown" ? 1 : -1,
        _ => 1,
    };

    private int FirstEnabledVisibleIndex()
    {
        for (int i = 0; i < _slots.Count; i++)
        {
            if (_slots[i].Item.IsEnabled) return i;
        }
        return -1;
    }

    private int LastEnabledVisibleIndex()
    {
        for (int i = _slots.Count - 1; i >= 0; i--)
        {
            if (_slots[i].Item.IsEnabled) return i;
        }
        return -1;
    }

    private int StepEnabledVisible(int from, int direction)
    {
        int count = _slots.Count;
        if (count == 0) return -1;
        for (int i = 1; i <= count; i++)
        {
            int index = ((from + direction * i) % count + count) % count;
            if (_slots[index].Item.IsEnabled) return index;
        }
        return -1;
    }

    internal void InvokeVisibleAt(int visibleIndex, bool fromKeyboard = false)
    {
        if (IsDisabled || visibleIndex < 0 || visibleIndex >= _slots.Count)
        {
            return;
        }
        GooeyBubbleSlot slot = _slots[visibleIndex];
        GooeyMenuItem item = slot.Item;
        if (!item.IsEnabled || !item.IsVisible)
        {
            return;
        }

        OnItemInvoked?.Invoke(item, slot.SourceIndex);
        ICommand? command = item.Command;
        object? parameter = item.CommandParameter;
        if (command?.CanExecute(parameter) == true)
        {
            command.Execute(parameter);
        }

        if (CloseOnInvoke)
        {
            _focusedIndex = -1;
            _showFocusRing = fromKeyboard;
            SetOpenState(false, raiseCallback: true);
            if (fromKeyboard)
            {
                _triggerRef.Current?.Focus();
            }
            InvalidateSurface();
        }
    }

    // ---- Motion engine (closed-form springs, zero DOM rebuilds) ----------------------------------------------------

    private void RetargetOpenClose(bool open)
    {
        ArcMotionLevel level = CurrentMotionLevel;
        if (level == ArcMotionLevel.Off || Root?.Clock is null)
        {
            SnapAll(open, invalidate: true);
            return;
        }

        if (level == ArcMotionLevel.Reduced)
        {
            _reducedFadeActive = true;
            _triggerScale.Jump(1.0);
            _triggerRotation.Jump(open ? GooeyMenuMotion.OpenRotationDegrees : 0.0);
            for (int i = 0; i < _slots.Count; i++)
            {
                GooeyBubbleSlot slot = _slots[i];
                slot.Scale.Jump(1.0);
                if (open)
                {
                    slot.Travel.Jump(1.0);
                }
                else if (slot.FadeOpacity > 0.001)
                {
                    slot.Travel.Jump(1.0);
                }
                else
                {
                    slot.Travel.Jump(0.0);
                }
            }
            UpdateLabelTargets(open);
            MarkGeometryDirty();
            EnsureAnimationRunning();
            return;
        }

        _reducedFadeActive = false;
        _triggerRotation.Retarget(open ? GooeyMenuMotion.OpenRotationDegrees : 0.0, GooeyMenuMotion.RotationSpring);
        int count = _slots.Count;
        for (int i = 0; i < count; i++)
        {
            GooeyBubbleSlot slot = _slots[i];
            if (open)
            {
                slot.FadeOpacity = 1.0;
                slot.Travel.Retarget(1.0, GooeyMenuMotion.OpenTravelSpring, delaySeconds: i * GooeyMenuMotion.OpenStaggerSeconds);
            }
            else
            {
                int reverseOrder = (count - 1) - i;
                slot.Travel.Retarget(0.0, GooeyMenuMotion.CloseTravelSpring, delaySeconds: reverseOrder * GooeyMenuMotion.CloseStaggerSeconds);
            }
        }
        UpdateInteractionSprings(open);
        UpdateLabelTargets(open);
        MarkGeometryDirty();
        EnsureAnimationRunning();
    }

    private void UpdateInteractionSprings(bool open)
    {
        ArcMotionLevel level = CurrentMotionLevel;
        bool full = level == ArcMotionLevel.Full;
        bool hasClock = Root?.Clock is not null;

        double triggerTarget = 1.0;
        if (full && !IsDisabled)
        {
            if (_pressedTarget == HitTrigger)
            {
                triggerTarget = GooeyMenuMotion.TriggerPressScale;
            }
            else if (_hoveredTarget == HitTrigger)
            {
                triggerTarget = GooeyMenuMotion.TriggerHoverScale;
            }
        }

        if (full && hasClock)
        {
            _triggerScale.Retarget(triggerTarget, GooeyMenuMotion.TriggerScaleSpring);
        }
        else
        {
            _triggerScale.Jump(1.0);
        }

        for (int i = 0; i < _slots.Count; i++)
        {
            GooeyBubbleSlot slot = _slots[i];
            double targetScale = 1.0;
            if (full && open && slot.Item.IsEnabled && !IsDisabled)
            {
                if (_pressedTarget == i)
                {
                    targetScale = GooeyMenuMotion.BubblePressScale;
                }
                else if (_hoveredTarget == i)
                {
                    targetScale = GooeyMenuMotion.BubbleHoverScale;
                }
            }

            if (full && hasClock)
            {
                slot.Scale.Retarget(targetScale, GooeyMenuMotion.BubbleScaleSpring);
            }
            else
            {
                slot.Scale.Jump(1.0);
            }
        }

        UpdateLabelTargets(open);

        if (level == ArcMotionLevel.Off || !hasClock)
        {
            for (int i = 0; i < _slots.Count; i++)
            {
                _slots[i].LabelOpacity = _slots[i].TargetLabelOpacity;
            }
            MarkGeometryDirty();
            InvalidateSurface();
            return;
        }

        if (HasPendingMotion(open))
        {
            EnsureAnimationRunning();
        }
    }

    private void UpdateLabelTargets(bool open)
    {
        bool vertical = IsVerticalDirection;
        for (int i = 0; i < _slots.Count; i++)
        {
            GooeyBubbleSlot slot = _slots[i];
            bool hasText = !string.IsNullOrWhiteSpace(slot.Item.Label);
            if (!open || !hasText)
            {
                slot.TargetLabelOpacity = 0.0;
            }
            else if (vertical)
            {
                slot.TargetLabelOpacity = 1.0;
            }
            else
            {
                slot.TargetLabelOpacity = (_hoveredTarget == i || _focusedIndex == i) ? 1.0 : 0.0;
            }
        }
    }

    private void OnMotionLevelChanged(ArcMotionLevel level, bool open)
    {
        if (level == ArcMotionLevel.Off)
        {
            SnapAll(open, invalidate: true);
            return;
        }
        if (level == ArcMotionLevel.Reduced)
        {
            _reducedFadeActive = false;
            _triggerScale.Jump(1.0);
            _triggerRotation.Jump(open ? GooeyMenuMotion.OpenRotationDegrees : 0.0);
            for (int i = 0; i < _slots.Count; i++)
            {
                GooeyBubbleSlot slot = _slots[i];
                slot.Scale.Jump(1.0);
                slot.Travel.Jump(open ? 1.0 : 0.0);
                slot.FadeOpacity = open ? 1.0 : 0.0;
            }
            UpdateLabelTargets(open);
            for (int i = 0; i < _slots.Count; i++)
            {
                _slots[i].LabelOpacity = _slots[i].TargetLabelOpacity;
            }
            StopAnimation();
            MarkGeometryDirty();
            InvalidateSurface();
        }
    }

    private void SnapAll(bool open, bool invalidate)
    {
        StopAnimation();
        _reducedFadeActive = false;
        _triggerScale.Jump(1.0);
        _triggerRotation.Jump(open ? GooeyMenuMotion.OpenRotationDegrees : 0.0);
        UpdateLabelTargets(open);
        for (int i = 0; i < _slots.Count; i++)
        {
            GooeyBubbleSlot slot = _slots[i];
            slot.Scale.Jump(1.0);
            slot.Travel.Jump(open ? 1.0 : 0.0);
            slot.FadeOpacity = open ? 1.0 : 0.0;
            slot.LabelOpacity = slot.TargetLabelOpacity;
        }
        MarkGeometryDirty();
        if (invalidate)
        {
            InvalidateSurface();
        }
    }

    private bool HasPendingMotion(bool open)
    {
        if (_triggerScale.IsMoving || _triggerRotation.IsMoving)
        {
            return true;
        }
        double targetFade = open ? 1.0 : 0.0;
        for (int i = 0; i < _slots.Count; i++)
        {
            GooeyBubbleSlot slot = _slots[i];
            if (slot.Travel.IsMoving
                || slot.Scale.IsMoving
                || Math.Abs(slot.LabelOpacity - slot.TargetLabelOpacity) > 0.001
                || (_reducedFadeActive && Math.Abs(slot.FadeOpacity - targetFade) > 0.001))
            {
                return true;
            }
        }
        return false;
    }

    private void EnsureAnimationRunning()
    {
        if (_animTimer is not null)
        {
            return;
        }
        UIClock? clock = Root?.Clock;
        if (clock is null)
        {
            return;
        }
        _lastTickTime = clock.Now;
        _hasLastTickTime = true;
        ScheduleTick();
    }

    private void ScheduleTick()
    {
        UIClock? clock = Root?.Clock;
        if (clock is null)
        {
            _animTimer = null;
            return;
        }
        _animTimer = clock.Schedule(TimeSpan.FromMilliseconds(16), () =>
        {
            _animTimer = null;
            UIClock? currentClock = Root?.Clock;
            double dt = 1.0 / 60.0;
            if (currentClock is not null)
            {
                TimeSpan now = currentClock.Now;
                if (_hasLastTickTime)
                {
                    double elapsed = (now - _lastTickTime).TotalSeconds;
                    if (elapsed > 0.0005)
                    {
                        dt = Math.Min(elapsed, 0.05);
                    }
                }
                _lastTickTime = now;
                _hasLastTickTime = true;
            }

            if (StepMotion(dt))
            {
                ScheduleTick();
            }
        });
    }

    private void StopAnimation()
    {
        _animTimer?.Dispose();
        _animTimer = null;
        _hasLastTickTime = false;
    }

    private bool StepMotion(double dt)
    {
        if (dt <= 0.0 || !double.IsFinite(dt))
        {
            return HasPendingMotion(CurrentIsOpen);
        }

        ArcMotionLevel level = CurrentMotionLevel;
        bool open = CurrentIsOpen;
        if (level == ArcMotionLevel.Off)
        {
            SnapAll(open, invalidate: true);
            return false;
        }

        bool moving = false;
        bool geometryChanged = false;

        if (level == ArcMotionLevel.Reduced)
        {
            double fadeStep = dt / GooeyMenuMotion.ReducedFadeSeconds;
            double targetFade = open ? 1.0 : 0.0;
            for (int i = 0; i < _slots.Count; i++)
            {
                GooeyBubbleSlot slot = _slots[i];
                if (slot.FadeOpacity != targetFade)
                {
                    slot.FadeOpacity = targetFade > slot.FadeOpacity
                        ? Math.Min(targetFade, slot.FadeOpacity + fadeStep)
                        : Math.Max(targetFade, slot.FadeOpacity - fadeStep);
                    if (slot.FadeOpacity != targetFade)
                    {
                        moving = true;
                    }
                    else if (!open)
                    {
                        slot.Travel.Jump(0.0);
                    }
                    geometryChanged = true;
                }
                if (GooeyMenuMotion.StepLabelOpacity(slot, dt, allowFadeIn: true))
                {
                    moving = true;
                }
            }
            if (!moving)
            {
                _reducedFadeActive = false;
            }
            if (geometryChanged)
            {
                MarkGeometryDirty();
            }
            InvalidateSurface();
            return moving;
        }

        // Full motion: step all closed-form springs and label fades with zero heap allocations.
        if (_triggerScale.IsMoving)
        {
            moving |= _triggerScale.Step(dt);
            geometryChanged = true;
        }
        if (_triggerRotation.IsMoving)
        {
            moving |= _triggerRotation.Step(dt);
        }

        bool vertical = IsVerticalDirection;
        for (int i = 0; i < _slots.Count; i++)
        {
            GooeyBubbleSlot slot = _slots[i];
            if (slot.Travel.IsMoving)
            {
                moving |= slot.Travel.Step(dt);
                geometryChanged = true;
            }
            if (slot.Scale.IsMoving)
            {
                moving |= slot.Scale.Step(dt);
                geometryChanged = true;
            }
            slot.FadeOpacity = slot.Travel.Value > 0.005 || open ? 1.0 : 0.0;
            bool emergedForLabel = !vertical || slot.Travel.Value >= 0.35;
            if (GooeyMenuMotion.StepLabelOpacity(slot, dt, allowFadeIn: emergedForLabel))
            {
                moving = true;
            }
        }

        if (geometryChanged)
        {
            MarkGeometryDirty();
        }
        InvalidateSurface();
        return moving;
    }

    // ---- Directional geometry --------------------------------------------------------------------------------------

    private double RestDistance(int visibleIndex)
    {
        double triggerR = TriggerBaseRadius;
        double bubbleR = BubbleBaseRadius;
        double gap = EffectiveGap;
        return triggerR + gap + bubbleR + visibleIndex * (2.0 * bubbleR + gap);
    }

    private Point ComputeBubbleCenter(int visibleIndex, double travel)
    {
        double distance = RestDistance(visibleIndex) * travel;
        Point center = TriggerCenter;
        return Direction switch
        {
            GooeyMenuDirection.Down => new Point(center.X, (float)(center.Y + distance)),
            GooeyMenuDirection.Left => new Point((float)(center.X - distance), center.Y),
            GooeyMenuDirection.Right => new Point((float)(center.X + distance), center.Y),
            _ => new Point(center.X, (float)(center.Y - distance)),
        };
    }

    private double ComputeBubbleRadius(GooeyBubbleSlot slot)
    {
        double baseR = BubbleBaseRadius;
        if (!IsFullMotion)
        {
            return baseR;
        }
        double travel = Math.Clamp(slot.Travel.Value, 0.0, 1.15);
        double travelScale = 0.56 + 0.44 * travel;
        return baseR * travelScale * slot.Scale.Value;
    }

    private void MarkGeometryDirty() => _geometryDirty = true;

    private void InvalidateSurface() => (_surfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();

    private void EnsureLiquidGeometry()
    {
        if (!_geometryDirty && _liquidPath is not null)
        {
            return;
        }
        _geometryDirty = false;
        _hasActiveBridge = false;

        if (!IsFullMotion)
        {
            _liquidPath = null;
            return;
        }

        int count = _slots.Count;
        Span<Point> centers = count <= 16 ? stackalloc Point[count] : new Point[count];
        Span<double> radii = count <= 16 ? stackalloc double[count] : new double[count];
        for (int i = 0; i < count; i++)
        {
            centers[i] = ComputeBubbleCenter(i, _slots[i].Travel.Value);
            radii[i] = ComputeBubbleRadius(_slots[i]);
        }

        _liquidPath = GooeyMenuPainter.BuildLiquidPath(
            _liquidPathBuilder,
            TriggerCenter,
            TriggerBaseRadius * _triggerScale.Value,
            _slots,
            centers,
            radii,
            EffectiveGap,
            out _hasActiveBridge);
    }

    // ---- 5-pass DrawingSurface renderer ----------------------------------------------------------------------------

    private void PaintSurface(DrawingSurfacePaintContext ctx)
    {
        ArcDesignTokens tokens = ArcThemeManager.PeekTokens();
        bool open = CurrentIsOpen;
        bool full = tokens.MotionLevel == ArcMotionLevel.Full;
        bool isDark = tokens.IsDark;

        Color liquidFill = (!open && _hoveredTarget == HitTrigger && !LiquidColor.HasValue)
            ? (LiquidHoverColor ?? tokens.AccentStrong)
            : (LiquidColor ?? tokens.Accent);
        Color inkColor = LiquidForeground ?? tokens.AccentForeground;
        Color dangerFill = DangerColor ?? tokens.Danger;
        Color dangerInk = DangerForeground ?? tokens.Background;

        Point triggerCenter = TriggerCenter;
        double triggerRadius = TriggerBaseRadius * _triggerScale.Value;

        int count = _slots.Count;
        Span<Point> centers = count <= 16 ? stackalloc Point[count] : new Point[count];
        Span<double> radii = count <= 16 ? stackalloc double[count] : new double[count];
        for (int i = 0; i < count; i++)
        {
            centers[i] = ComputeBubbleCenter(i, _slots[i].Travel.Value);
            radii[i] = ComputeBubbleRadius(_slots[i]);
        }

        DrawingContext dc = ctx.DrawingContext;

        // Pass 1: Soft elevation shadows under the trigger and emerged bubbles.
        if (liquidFill.A >= 0.999f)
        {
            GooeyMenuPainter.DrawBubbleShadow(dc, triggerCenter, (float)triggerRadius, isDark, 1f);
            for (int i = 0; i < count; i++)
            {
                GooeyBubbleSlot slot = _slots[i];
                double shadowAlpha = full
                    ? Math.Clamp((slot.Travel.Value - 0.15) / 0.35, 0.0, 1.0)
                    : slot.FadeOpacity;
                if (shadowAlpha <= 0.01)
                {
                    continue;
                }
                GooeyMenuPainter.DrawBubbleShadow(dc, centers[i], (float)radii[i], isDark, (float)shadowAlpha);
            }
        }

        // Pass 2: Unified crisp liquid silhouette (analytical metaball union in Full motion; clean circles in Reduced/Off).
        if (full)
        {
            EnsureLiquidGeometry();
            if (_liquidPath is not null)
            {
                dc.FillPath(_liquidPath, liquidFill);
            }

            // Danger-marked bubbles cross-fade smoothly into the danger fill once clear of the liquid neck.
            for (int i = 0; i < count; i++)
            {
                GooeyBubbleSlot slot = _slots[i];
                if (!slot.Item.IsDanger || slot.Travel.Value <= 0.30)
                {
                    continue;
                }
                float dangerAlpha = (float)Math.Clamp((slot.Travel.Value - 0.30) / 0.45, 0.0, 1.0);
                Color col = dangerAlpha >= 0.999f
                    ? dangerFill
                    : ArcSpecialParts.WithAlpha(dangerFill, dangerFill.A * dangerAlpha);
                ArcSpecialParts.DrawCircle(dc, centers[i].X, centers[i].Y, (float)radii[i], col);
            }
        }
        else
        {
            _hasActiveBridge = false;
            ArcSpecialParts.DrawCircle(dc, triggerCenter.X, triggerCenter.Y, (float)triggerRadius, liquidFill);
            for (int i = 0; i < count; i++)
            {
                GooeyBubbleSlot slot = _slots[i];
                if (slot.FadeOpacity <= 0.005)
                {
                    continue;
                }
                Color baseFill = slot.Item.IsDanger ? dangerFill : liquidFill;
                Color col = slot.FadeOpacity >= 0.999
                    ? baseFill
                    : ArcSpecialParts.WithAlpha(baseFill, baseFill.A * (float)slot.FadeOpacity);
                ArcSpecialParts.DrawCircle(dc, centers[i].X, centers[i].Y, (float)radii[i], col);
            }
        }

        // Pass 3: Crisp stroked foreground glyphs above the liquid layer.
        SvgDocument triggerGlyph = TriggerGlyph ?? ArcIcons.Plus;
        double triggerGlyphSize = GooeyMenuPainter.TriggerGlyphSize * _triggerScale.Value;
        GooeyMenuPainter.DrawGlyph(
            dc,
            triggerGlyph,
            triggerCenter,
            triggerGlyphSize,
            _triggerRotation.Value,
            inkColor,
            opacity: 1.0);

        for (int i = 0; i < count; i++)
        {
            GooeyBubbleSlot slot = _slots[i];
            if (slot.Item.Glyph is not { } glyph)
            {
                continue;
            }
            double iconAlpha;
            double iconScale;
            if (full)
            {
                double emerge = Math.Clamp((slot.Travel.Value - 0.25) / 0.45, 0.0, 1.0);
                iconAlpha = emerge;
                iconScale = (0.65 + 0.35 * emerge) * slot.Scale.Value;
            }
            else
            {
                iconAlpha = slot.FadeOpacity;
                iconScale = 1.0;
            }
            if (!slot.Item.IsEnabled)
            {
                iconAlpha *= 0.42;
            }
            if (iconAlpha <= 0.01)
            {
                continue;
            }
            Color glyphColor = (slot.Item.IsDanger && (!full || slot.Travel.Value > 0.50)) ? dangerInk : inkColor;
            GooeyMenuPainter.DrawGlyph(
                dc,
                glyph,
                centers[i],
                GooeyMenuPainter.ItemGlyphSize * iconScale,
                rotationDegrees: 0.0,
                glyphColor,
                iconAlpha);
        }

        // Pass 4: Keyboard focus ring around the trigger or currently focused satellite action bubble.
        if (_showFocusRing && !IsDisabled)
        {
            if (open && _focusedIndex >= 0 && _focusedIndex < count)
            {
                GooeyMenuPainter.DrawFocusRing(dc, centers[_focusedIndex], radii[_focusedIndex], tokens.FocusRing);
            }
            else if (_focusedIndex < 0)
            {
                GooeyMenuPainter.DrawFocusRing(dc, triggerCenter, triggerRadius, tokens.FocusRing);
            }
        }

        // Pass 5: Floating label pills with optional shortcut keycaps.
        GooeyMenuPainter.DrawLabelPills(
            dc,
            ctx.TextEngine,
            _slots,
            centers,
            radii,
            IsVerticalDirection,
            PlaceLabelOnLeft,
            full,
            tokens);
    }
}
