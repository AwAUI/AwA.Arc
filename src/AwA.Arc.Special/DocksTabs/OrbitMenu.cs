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
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Special;

/// <summary>Semantic tone for an <see cref="OrbitMenuAction"/>.</summary>
public enum OrbitMenuActionTone
{
    /// <summary>Foreground neutral ink and inverted lens.</summary>
    Neutral,

    /// <summary>Danger semantic color and danger-tinted lens for destructive actions.</summary>
    Danger,
}

/// <summary>One radial quick action inside <see cref="OrbitMenu"/>.</summary>
public sealed class OrbitMenuAction
{
    public string Id { get; set; } = "";
    public string Label { get; set; } = "";
    public string? DoneText { get; set; }
    public SvgDocument? Glyph { get; set; }
    public OrbitMenuActionTone Tone { get; set; } = OrbitMenuActionTone.Neutral;
    public bool IsEnabled { get; set; } = true;
    public bool IsVisible { get; set; } = true;
    public ICommand? Command { get; set; }
    public object? CommandParameter { get; set; }
    public object? Tag { get; set; }

    public override string ToString() => !string.IsNullOrEmpty(Label) ? Label : Id;
}

/// <summary>
/// Quick actions for one object, arrayed on an arc around a round trigger: press and drag in an action's angular
/// sector and release to fire it, or tap to keep the arc open for hover and click. Features staggered swirling
/// deployment with launch blur, quartic magnetic pull and growth, an arc-gliding selection lens, a 3-line morphing
/// trigger glyph (ellipsis ↔ close ↔ check), and a frosted-glass label pill with springing width and BlurSwap text —
/// all rendered on <see cref="DrawingSurface"/> with zero per-frame DOM rebuilds.
/// </summary>
public sealed partial class OrbitMenu : Component
{
    private static readonly IReadOnlyList<OrbitMenuAction> s_defaultActions =
    [
        new OrbitMenuAction { Id = "favorite", Label = "Favorite", DoneText = "Favorited", Glyph = ArcIcons.Heart },
        new OrbitMenuAction { Id = "share", Label = "Share", DoneText = "Shared", Glyph = ArcIcons.Share2 },
        new OrbitMenuAction { Id = "copy", Label = "Copy link", DoneText = "Copied", Glyph = ArcIcons.Copy },
        new OrbitMenuAction { Id = "edit", Label = "Edit", DoneText = "Editing", Glyph = ArcIcons.PenLine },
        new OrbitMenuAction { Id = "delete", Label = "Delete", DoneText = "Deleted", Glyph = ArcIcons.Trash2, Tone = OrbitMenuActionTone.Danger },
    ];

    private readonly State<bool?> _uncontrolledOpen = new((bool?)null);
    private readonly Ref<Element> _rootRef = new();
    private readonly Ref<Element> _surfaceRef = new();
    private readonly Ref<Element> _triggerRef = new();
    private readonly List<OrbitActionSlot> _slots = new();
    private readonly Dictionary<OrbitMenuAction, OrbitActionSlot> _slotScratch = new(ReferenceEqualityComparer.Instance);
    private readonly List<Ref<Element>> _actionRefs = new();

    private Action<DrawingSurfacePaintContext>? _drawDelegate;
    private int _paintVersion;

    // Motion state (zero per-frame DOM rebuilds)
    private OrbitSpringState _trackProgress = new(0.0);
    private OrbitSpringState _lensAngle = new(0.0);
    private OrbitSpringState _lensPresence = new(0.0);
    private OrbitTweenState _lensReducedFade = new(0.0);
    private bool _lensUsingReducedFade;
    private OrbitTweenState _lensDangerBlend = new(0.0);
    private OrbitActionSlot? _lensFollow;

    private OrbitSpringState _triggerScale = new(1.0);
    private OrbitTweenState _triggerOpenBlend = new(0.0);
    private OrbitTweenState _triggerHoverBlend = new(0.0);
    private readonly OrbitGlyphMorph _glyph = new();
    private readonly OrbitPillState _pill = new();

    // Computed lens pose
    private Point _lensOffset;
    private double _lensVisualScale;
    private double _lensVisualOpacity;

    // Lifecycle & prop tracking
    private bool _initialized;
    private bool _lastOpen;
    private double _lastRadius;
    private double _lastSpread;
    private double _lastDirection;
    private bool _lastDisabled;
    private string? _lastLabel;
    private string? _lastCancelText;
    private ArcMotionLevel _lastMotionLevel = ArcMotionLevel.Full;

    // Interaction state
    private PressSession? _session;
    private Point? _pointer;
    private int _target = -1;
    private bool _keyboardTarget;
    private bool _triggerHovered;
    private bool _triggerHolding;
    private bool _showTriggerFocusRing;
    private bool _suppressNextTriggerClick;
    private bool _pointerDownOnTrigger;
    private int _pendingFocusIndex = -1;
    private int _offscreenPressedSlot = -1;
    private string? _doneText;
    private string? _announcement;

    private IDisposable? _animTimer;
    private IDisposable? _doneTimer;
    private TimeSpan _lastTickTime;
    private bool _hasLastTickTime;
    private UIRoot? _subscribedRoot;

    /// <summary>Actions arrayed along the orbit arc.</summary>
    public IReadOnlyList<OrbitMenuAction>? Actions { get; set; }

    /// <summary>Controlled open state. Leave null for uncontrolled open/close state.</summary>
    public bool? IsOpen { get; set; }

    /// <summary>Initial open state when <see cref="IsOpen"/> is uncontrolled.</summary>
    public bool DefaultOpen { get; set; }

    /// <summary>Distance from trigger center to each action's resting center in px (default 104).</summary>
    public float Radius { get; set; } = 104f;

    /// <summary>Angular span of the arc in degrees (default 150; 360 spreads evenly round a full ring).</summary>
    public double SpreadDegrees { get; set; } = 150.0;

    /// <summary>Direction the arc faces in degrees clockwise from right (default -90: straight up).</summary>
    public double DirectionDegrees { get; set; } = -90.0;

    /// <summary>Accessible name of the trigger and menu; also shown in the pill when open with no target.</summary>
    public string Label { get; set; } = "Actions";

    /// <summary>Pill hint shown while dragging away from all actions.</summary>
    public string CancelText { get; set; } = "Release to cancel";

    /// <summary>Disables the trigger and closes any open arc (opacity 0.45).</summary>
    public bool IsDisabled { get; set; }

    /// <summary>Whether confirmations are announced through a polite live region (default true).</summary>
    public bool Announces { get; set; } = true;

    /// <summary>Whether pressing outside an open arc closes it automatically (default true).</summary>
    public bool CloseOnOutsideClick { get; set; } = true;

    /// <summary>Invoked when an action fires via release, click, or keyboard.</summary>
    public Action<OrbitMenuAction, int>? OnActionInvoked { get; set; }

    /// <summary>Invoked whenever the arc opens or closes.</summary>
    public Action<bool>? OnOpenChange { get; set; }

    /// <summary>Additional CSS classes merged onto the root element.</summary>
    public string? Class { get; set; }

    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    /// <summary>Opens the arc.</summary>
    public void Open() => SetOpenState(true, raiseCallback: true);

    /// <summary>Folds the arc back into the trigger.</summary>
    public void Close() => SetOpenState(false, raiseCallback: true);

    /// <summary>Opens the arc when closed and folds it when open.</summary>
    public void Toggle() => SetOpenState(!CurrentIsOpen, raiseCallback: true);

    /// <summary>Ends any active confirmation immediately.</summary>
    public void ExpireDone()
    {
        _doneTimer?.Dispose();
        _doneTimer = null;
        if (_doneText is null)
        {
            return;
        }
        _doneText = null;
        UpdatePill();
        UpdateGlyph();
        EnsureAnimationRunning();
        InvalidateSurface();
    }

    // ---- Internal inspection hooks for Fidelity tests (mirroring TKCode.Arc's test API) ----

    internal bool CurrentIsOpen => !IsDisabled && (IsOpen ?? (_uncontrolledOpen.Peek() ?? DefaultOpen));
    internal int VisibleCount => _slots.Count;
    internal int TargetIndex => _target;
    internal string? DoneText => _doneText;
    internal string? Announcement => _announcement;
    internal OrbitMenuGlyphState TriggerGlyphState => _glyph.State;
    internal double TriggerGlyphStrokeWidth => _glyph.StrokeWidth;
    internal double TriggerGlyphRotation => _glyph.Rotation;
    internal double TriggerScale => _triggerScale.Value;
    internal double TrackProgress => _trackProgress.Value;
    internal double LensAngle => _lensAngle.Value;
    internal double LensPresence => _lensUsingReducedFade ? _lensReducedFade.Value : _lensPresence.Value;
    internal double LensScale => _lensVisualScale;
    internal Point LensOffset => _lensOffset;
    internal double LensOpacity => _lensVisualOpacity;
    internal string? PillText => _pill.Text;
    internal bool PillIsDone => _pill.IsDone;
    internal bool PillIsShown => _pill.IsShown;
    internal double PillPresence => _pill.PresenceValue;
    internal double PillFade => _pill.FadeValue;
    internal bool IsMotionRunning => _animTimer is not null;
    internal bool IsDraggingSession => _session is { Dragging: true };

    internal Point ActionRest(int index) =>
        index >= 0 && index < _slots.Count ? _slots[index].Rest : default;

    internal double ActionTravel(int index) =>
        index >= 0 && index < _slots.Count ? _slots[index].Travel.Value : 0.0;

    internal double ActionFade(int index) =>
        index >= 0 && index < _slots.Count ? _slots[index].Fade.Value : 0.0;

    internal double ActionBoost(int index) =>
        index >= 0 && index < _slots.Count ? _slots[index].Boost.Value : 0.0;

    internal Point ActionVisualOffset(int index) =>
        index >= 0 && index < _slots.Count ? _slots[index].VisualOffset : default;

    internal double ActionVisualScale(int index) =>
        index >= 0 && index < _slots.Count ? _slots[index].VisualScale : 1.0;

    internal double ActionLaunchBlur(int index) =>
        index >= 0 && index < _slots.Count ? _slots[index].LaunchBlur : 0.0;

    internal bool ActionIsShown(int index) =>
        index >= 0 && index < _slots.Count && _slots[index].IsShown;

    internal Point PillAnchor
    {
        get
        {
            double heading = DirectionDegrees * (Math.PI / 180.0);
            double triggerR = OrbitMenuGeometry.TriggerSize * 0.5;
            double actionR = OrbitMenuGeometry.ActionSize * 0.5;
            double radius = EffectiveRadius;
            double w = _pill.HasWidth ? _pill.Width.Value : OrbitMenuPainter.MeasurePillWidth(_pill.CurrentLayout, _pill.Text, _pill.IsDone);
            return OrbitMenuGeometry.ComputePillAnchor(
                heading,
                w,
                OrbitMenuGeometry.PillHeight,
                near: triggerR + OrbitMenuGeometry.PillGap,
                arcInner: radius - actionR - OrbitMenuGeometry.PillGap,
                arcOuter: radius + actionR + OrbitMenuGeometry.PillGap);
        }
    }

    internal bool Advance(double seconds) => StepMotion(seconds);

    private double EffectiveRadius => Math.Clamp((double)Radius, 48.0, 220.0);
    private static Point TriggerCenter => new((float)(OrbitMenuGeometry.TriggerSize * 0.5), (float)(OrbitMenuGeometry.TriggerSize * 0.5));
    private static ArcMotionLevel CurrentMotionLevel => ArcThemeManager.Peek().MotionLevel;
    private static bool IsFullMotion => CurrentMotionLevel == ArcMotionLevel.Full;

    private double NowMilliseconds => Root?.Clock is { } clock ? clock.Now.TotalMilliseconds : Environment.TickCount64;

    protected override void OnUnmount()
    {
        StopAnimation();
        _doneTimer?.Dispose();
        _doneTimer = null;
        EndSession(releaseCapture: false);
        UnsubscribeRootInput();
        _pill.ClearLayouts();
        _pointer = null;
        _target = -1;
        _keyboardTarget = false;
        _triggerHovered = false;
        _triggerHolding = false;
        _showTriggerFocusRing = false;
    }

    private void SchedulePendingFocus(int slotIndex)
    {
        _pendingFocusIndex = slotIndex;
        if (slotIndex < 0)
        {
            return;
        }
        if (slotIndex < _actionRefs.Count && _actionRefs[slotIndex].Current is { } el)
        {
            _pendingFocusIndex = -1;
            el.Focus();
            _keyboardTarget = true;
            _showTriggerFocusRing = false;
            SetTarget(slotIndex);
            InvalidateSurface();
            return;
        }
        _keyboardTarget = true;
        _showTriggerFocusRing = false;
        SetTarget(slotIndex);
        Root?.Clock?.Schedule(TimeSpan.Zero, ApplyPendingFocus);
    }

    private void ApplyPendingFocus()
    {
        if (_pendingFocusIndex < 0 || !CurrentIsOpen)
        {
            return;
        }
        int idx = _pendingFocusIndex;
        _pendingFocusIndex = -1;
        if (idx >= 0 && idx < _actionRefs.Count && _actionRefs[idx].Current is { } el)
        {
            el.Focus();
            _keyboardTarget = true;
            _showTriggerFocusRing = false;
            SetTarget(idx);
            InvalidateSurface();
        }
    }

    protected override Node Build()
    {
        var tokens = ArcThemeManager.Tokens;
        var actions = Actions is { Count: > 0 } custom ? custom : s_defaultActions;
        double radius = EffectiveRadius;
        double spread = SpreadDegrees;
        double direction = DirectionDegrees;

        if (!_initialized)
        {
            _initialized = true;
            _lastOpen = !IsDisabled && (IsOpen ?? (_uncontrolledOpen.Value ?? DefaultOpen));
            _lastRadius = radius;
            _lastSpread = spread;
            _lastDirection = direction;
            _lastDisabled = IsDisabled;
            _lastLabel = Label;
            _lastCancelText = CancelText;
            _lastMotionLevel = tokens.MotionLevel;

            SyncSlots(actions, _lastOpen);
            RelayoutSlots(radius, direction, spread);
            SnapAll(_lastOpen);
        }
        else
        {
            bool openNow = !IsDisabled && (IsOpen ?? (_uncontrolledOpen.Value ?? DefaultOpen));
            SyncSlots(actions, openNow);

            if (_lastMotionLevel != tokens.MotionLevel)
            {
                _lastMotionLevel = tokens.MotionLevel;
                OnMotionLevelChanged(tokens.MotionLevel, openNow);
            }

            bool geomChanged =
                Math.Abs(_lastRadius - radius) > 1e-4
                || Math.Abs(_lastSpread - spread) > 1e-4
                || Math.Abs(_lastDirection - direction) > 1e-4;
            if (geomChanged)
            {
                _lastRadius = radius;
                _lastSpread = spread;
                _lastDirection = direction;
                RelayoutSlots(radius, direction, spread);
                UpdateMagnet();
                ApplyAllPoses();
            }

            if (IsDisabled && !_lastDisabled)
            {
                EndSession(releaseCapture: true);
                _triggerHovered = false;
                _triggerHolding = false;
                _showTriggerFocusRing = false;
                UpdateTriggerSprings(openNow);
            }
            _lastDisabled = IsDisabled;

            if (!string.Equals(_lastLabel, Label, StringComparison.Ordinal)
                || !string.Equals(_lastCancelText, CancelText, StringComparison.Ordinal))
            {
                _lastLabel = Label;
                _lastCancelText = CancelText;
                UpdatePill();
            }

            if (openNow != _lastOpen)
            {
                _lastOpen = openNow;
                ApplyOpenTransition(openNow);
            }
        }

        bool open = !IsDisabled && (IsOpen ?? (_uncontrolledOpen.Value ?? DefaultOpen));
        SyncRootInputSubscription(open);

        _drawDelegate ??= PaintSurface;
        _paintVersion++;

        double triggerSize = OrbitMenuGeometry.TriggerSize;
        double actionSize = OrbitMenuGeometry.ActionSize;
        Point center = TriggerCenter;

        var children = new NodeList(4 + (open ? _slots.Count : 0));

        // 1. Circular hover field (only when open; sits below trigger and actions so clicks outside actions close the menu)
        if (open)
        {
            double fieldRadius = radius + OrbitMenuGeometry.FieldPadding;
            double fieldSize = fieldRadius * 2.0;
            var field = new Div
            {
                Key = "field",
                Style = FormattableString.Invariant(
                    $"left: {center.X - fieldRadius:0.##}px; top: {center.Y - fieldRadius:0.##}px; width: {fieldSize:0.##}px; height: {fieldSize:0.##}px;"),
                Class = "absolute z-0 rounded-pill bg-transparent",
                OnPointerDown = HandleFieldPointerDown,
            };
            field.Attributes["data-slot"] = "arc-orbit-menu-field";
            children.Add(field);
        }

        // 2. Non-clipped DrawingSurface rendering track, lens, trigger, actions, and glass label pill
        var surface = new DrawingSurface(_drawDelegate)
        {
            Key = "surface",
            Ref = _surfaceRef,
            Width = (float)triggerSize,
            Height = (float)triggerSize,
            ClipToBounds = false,
            PaintVersion = _paintVersion,
            Class = "block relative z-10 pointer-events-none",
            Style = FormattableString.Invariant($"width: {triggerSize:0.##}px; height: {triggerSize:0.##}px;"),
        };
        surface.Attributes["data-slot"] = "arc-orbit-menu-surface";
        children.Add(surface);

        // 3. Center trigger semantic hit/focus button (always mounted; 56×56)
        var triggerBtn = new UIButton
        {
            Key = "trigger",
            Ref = _triggerRef,
            Disabled = IsDisabled,
            Style = FormattableString.Invariant($"left: 0px; top: 0px; width: {triggerSize:0.##}px; height: {triggerSize:0.##}px;"),
            Class = ArcSpecialParts.Cn(
                "absolute z-20 rounded-pill bg-transparent border-0 p-0 outline-none",
                IsDisabled ? "cursor-not-allowed" : "cursor-pointer"),
            OnPointerEnter = HandleTriggerPointerEnter,
            OnPointerLeave = HandleTriggerPointerLeave,
            OnPointerDown = HandleTriggerPointerDown,
            OnPointerMove = HandleTriggerPointerMove,
            OnPointerUp = HandleTriggerPointerUp,
            OnPointerCancel = HandleTriggerPointerCancel,
            OnClick = _ => HandleTriggerClick(),
            OnFocus = _ => HandleTriggerFocus(),
            OnBlur = _ => HandleTriggerBlur(),
            OnKeyDown = HandleTriggerKeyDown,
        };
        triggerBtn.Attributes["type"] = "button";
        triggerBtn.Attributes["aria-label"] = Label;
        triggerBtn.Attributes["aria-haspopup"] = "menu";
        triggerBtn.Attributes["aria-expanded"] = open ? "true" : "false";
        triggerBtn.Attributes["data-slot"] = "arc-orbit-menu-trigger";
        children.Add(triggerBtn);

        // 4. Semantic hit/focus buttons for open satellite actions (transparent; all visuals drawn on DrawingSurface)
        EnsureActionRefCount(_slots.Count);
        if (open)
        {
            for (int i = 0; i < _slots.Count; i++)
            {
                int slotIdx = i;
                OrbitActionSlot slot = _slots[i];
                OrbitMenuAction action = slot.Action;
                double left = center.X + slot.Rest.X - actionSize * 0.5;
                double top = center.Y + slot.Rest.Y - actionSize * 0.5;

                var actionBtn = new UIButton
                {
                    Key = FormattableString.Invariant($"action-{i}"),
                    Ref = _actionRefs[i],
                    Disabled = !action.IsEnabled || IsDisabled,
                    Style = FormattableString.Invariant(
                        $"left: {left:0.##}px; top: {top:0.##}px; width: {actionSize:0.##}px; height: {actionSize:0.##}px;"),
                    Class = ArcSpecialParts.Cn(
                        "absolute z-20 rounded-pill bg-transparent border-0 p-0 outline-none",
                        action.IsEnabled && !IsDisabled ? "cursor-pointer" : "cursor-not-allowed"),
                    OnPointerDown = e =>
                    {
                        if (!action.IsEnabled || IsDisabled) return;
                        e.StopPropagation();
                    },
                    OnClick = _ => HandleActionClick(slotIdx),
                    OnFocus = _ => HandleActionFocus(slotIdx),
                    OnBlur = _ => HandleActionBlur(),
                    OnKeyDown = e => HandleActionKeyDown(slotIdx, e),
                };
                actionBtn.Attributes["type"] = "button";
                actionBtn.Attributes["role"] = "menuitem";
                actionBtn.Attributes["tabindex"] = "-1";
                actionBtn.Attributes["aria-label"] = action.Label;
                actionBtn.Attributes["data-slot"] = "arc-orbit-menu-action";
                if (!string.IsNullOrEmpty(action.Id))
                {
                    actionBtn.Attributes["data-action-id"] = action.Id;
                }
                if (action.Tone == OrbitMenuActionTone.Danger)
                {
                    actionBtn.Attributes["data-danger"] = "true";
                }
                children.Add(actionBtn);
            }
        }

        // 5. Polite live region announcer (only when Announces is enabled and an announcement exists)
        if (Announces && !string.IsNullOrEmpty(_announcement))
        {
            var announcer = new Div
            {
                Key = "announcer",
                Style = "position: absolute; left: 0px; top: 0px; width: 1px; height: 1px; opacity: 0; overflow: hidden; pointer-events: none;",
                Children = [new UIText(_announcement)],
            };
            announcer.Attributes["aria-live"] = "polite";
            announcer.Attributes["data-slot"] = "arc-orbit-menu-announcer";
            children.Add(announcer);
        }

        string rootStyle = FormattableString.Invariant($"width: {triggerSize:0.##}px; height: {triggerSize:0.##}px; overflow: visible;");
        var root = ArcSpecialParts.Style(
            new Div
            {
                Ref = _rootRef,
                Style = rootStyle,
                Class = ArcSpecialParts.Cn(
                    "relative inline-block select-none",
                    open ? "z-30" : "z-10"),
                OnPointerMove = HandleRootPointerMove,
                OnPointerLeave = HandleRootPointerLeave,
                Children = children,
            },
            "arc-orbit-menu",
            "relative inline-block select-none",
            Class,
            Rest);
        root.Attributes["data-state"] = open ? "open" : "closed";
        if (_doneText is not null)
        {
            root.Attributes["data-done"] = "true";
        }
        if (IsDisabled)
        {
            root.Attributes["data-disabled"] = "true";
        }
        return root;
    }

    // ---- Slot synchronization & geometry layout ----

    private void SyncSlots(IReadOnlyList<OrbitMenuAction> actions, bool open)
    {
        OrbitMenuAction? targetedAction = _target >= 0 && _target < _slots.Count ? _slots[_target].Action : null;
        OrbitMenuAction? followAction = _lensFollow?.Action;

        _slotScratch.Clear();
        for (int i = 0; i < _slots.Count; i++)
        {
            _slotScratch[_slots[i].Action] = _slots[i];
        }
        _slots.Clear();

        for (int i = 0; i < actions.Count; i++)
        {
            OrbitMenuAction action = actions[i];
            if (action is null || !action.IsVisible)
            {
                continue;
            }
            if (_slotScratch.Remove(action, out var existing))
            {
                existing.SourceIndex = i;
                _slots.Add(existing);
            }
            else
            {
                var slot = new OrbitActionSlot(action, i);
                double at = open ? 1.0 : 0.0;
                slot.Travel.Jump(at);
                slot.Fade.Jump(at);
                slot.Boost.Jump(0.0);
                slot.TargetBlend.Jump(0.0);
                slot.IsShown = open;
                _slots.Add(slot);
            }
        }
        _slotScratch.Clear();

        _target = targetedAction is not null ? FindSlotIndex(targetedAction) : -1;
        _lensFollow = followAction is not null && FindSlotIndex(followAction) is var fi and >= 0 ? _slots[fi] : null;
        RelayoutSlots(EffectiveRadius, DirectionDegrees, SpreadDegrees);
    }

    private void EnsureActionRefCount(int count)
    {
        while (_actionRefs.Count < count)
        {
            _actionRefs.Add(new Ref<Element>());
        }
    }

    private int FindSlotIndex(OrbitMenuAction action)
    {
        for (int i = 0; i < _slots.Count; i++)
        {
            if (ReferenceEquals(_slots[i].Action, action))
            {
                return i;
            }
        }
        return -1;
    }

    private void RelayoutSlots(double radius, double direction, double spread)
    {
        int count = _slots.Count;
        for (int i = 0; i < count; i++)
        {
            OrbitActionSlot slot = _slots[i];
            double deg = OrbitMenuGeometry.AngleOf(i, count, direction, spread);
            slot.RestAngle = deg * (Math.PI / 180.0);
            slot.OrbitRadius = radius;
            slot.Rest = OrbitMenuGeometry.PlaceOnArc(i, count, radius, direction, spread);
        }
    }

    private void SnapAll(bool open)
    {
        for (int i = 0; i < _slots.Count; i++)
        {
            OrbitActionSlot slot = _slots[i];
            double at = open ? 1.0 : 0.0;
            slot.Travel.Jump(at);
            slot.Fade.Jump(at);
            slot.Boost.Jump(0.0);
            slot.TargetBlend.Jump(0.0);
            slot.IsTargeted = false;
            slot.IsShown = open;
            slot.Pull = default;
            slot.PullScale = 1.0;
        }
        _trackProgress.Jump(open ? 1.0 : 0.0);
        _lensAngle.Jump(DirectionDegrees * (Math.PI / 180.0));
        _lensPresence.Jump(0.0);
        _lensReducedFade.Jump(0.0);
        _lensUsingReducedFade = false;
        _lensDangerBlend.Jump(0.0);
        _lensFollow = null;
        _triggerScale.Jump(TargetTriggerScale(open, holding: false));
        _triggerOpenBlend.Jump(open ? 1.0 : 0.0);
        _triggerHoverBlend.Jump(0.0);
        _glyph.SetState(CurrentGlyphState(open), animate: false);
        if (open)
        {
            _pill.Show(Label, done: false, ArcMotionLevel.Off);
        }
        else
        {
            _pill.Hide(ArcMotionLevel.Off);
        }
        ApplyAllPoses();
    }

    // ---- Open / close transitions ----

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
        ArcMotionLevel level = CurrentMotionLevel;
        bool full = level == ArcMotionLevel.Full;
        bool off = level == ArcMotionLevel.Off;

        if (open)
        {
            ClearDone();
        }
        else
        {
            EndSession(releaseCapture: true);
            _lensFollow = _target >= 0 && _target < _slots.Count ? _slots[_target] : null;
            _pointer = null;
            SetTarget(-1);
        }

        RelayoutSlots(EffectiveRadius, DirectionDegrees, SpreadDegrees);

        int count = _slots.Count;
        for (int i = 0; i < count; i++)
        {
            OrbitActionSlot slot = _slots[i];
            int order = open ? i : count - 1 - i;

            if (open)
            {
                slot.IsShown = true;
            }

            if (off)
            {
                slot.Travel.Jump(open ? 1.0 : 0.0);
                slot.Fade.Jump(open ? 1.0 : 0.0);
                if (!open) slot.IsShown = false;
            }
            else if (!full)
            {
                // Reduced: fade in/out in place without stagger
                slot.Travel.Jump(open ? 1.0 : 0.0);
                slot.Fade.AnimateTo(open ? 1.0 : 0.0, OrbitMenuGeometry.FastTweenSeconds);
            }
            else
            {
                double travelDelay = open
                    ? OrbitMenuGeometry.OpenStaggerSeconds * order
                    : OrbitMenuGeometry.CloseStaggerSeconds * order;
                double fadeDelay = open
                    ? OrbitMenuGeometry.OpenStaggerSeconds * order
                    : OrbitMenuGeometry.CloseStaggerSeconds * order + OrbitMenuGeometry.CloseFadeDelaySeconds;

                slot.Travel.Retarget(open ? 1.0 : 0.0, open ? OrbitMenuGeometry.OpenSpring : OrbitMenuGeometry.CloseSpring, travelDelay);
                slot.Fade.AnimateTo(open ? 1.0 : 0.0, OrbitMenuGeometry.FastTweenSeconds, fadeDelay);
            }
        }

        if (off)
        {
            _trackProgress.Jump(open ? 1.0 : 0.0);
        }
        else
        {
            _trackProgress.Retarget(open ? 1.0 : 0.0, open ? OrbitMenuGeometry.MorphSpring : OrbitMenuGeometry.CloseSpring);
        }

        UpdateTriggerSprings(open);
        UpdateMagnet();
        ApplyAllPoses();
        UpdateGlyph(open);
        UpdatePill(open);
        SyncRootInputSubscription(open);
        EnsureAnimationRunning();
        InvalidateSurface();
    }

    private void OnMotionLevelChanged(ArcMotionLevel level, bool open)
    {
        if (level == ArcMotionLevel.Off)
        {
            for (int i = 0; i < _slots.Count; i++)
            {
                OrbitActionSlot s = _slots[i];
                s.Travel.Jump(open ? 1.0 : 0.0);
                s.Fade.Jump(open ? 1.0 : 0.0);
                s.Boost.Jump(s.IsTargeted ? 1.0 : 0.0);
                s.TargetBlend.Jump(s.IsTargeted ? 1.0 : 0.0);
                s.IsShown = open;
            }
            _trackProgress.Jump(open ? 1.0 : 0.0);
            _triggerScale.Jump(TargetTriggerScale(open, _triggerHolding));
            _triggerOpenBlend.Jump(open ? 1.0 : 0.0);
            _triggerHoverBlend.Jump(_triggerHovered ? 1.0 : 0.0);
            _glyph.SetState(CurrentGlyphState(open), animate: false);
            UpdateMagnet();
            ApplyAllPoses();
            InvalidateSurface();
        }
    }

    private OrbitMenuGlyphState CurrentGlyphState(bool? openOverride = null)
    {
        bool open = openOverride ?? CurrentIsOpen;
        return _doneText is not null
            ? OrbitMenuGlyphState.Check
            : open
                ? OrbitMenuGlyphState.Close
                : OrbitMenuGlyphState.Dots;
    }

    private void UpdateGlyph(bool? openOverride = null)
    {
        _glyph.SetState(CurrentGlyphState(openOverride), animate: IsFullMotion);
    }

    private static double TargetTriggerScale(bool open, bool holding) =>
        (open, holding) switch
        {
            (true, true) => OrbitMenuGeometry.TriggerOpenHoldingScale,
            (true, false) => OrbitMenuGeometry.TriggerOpenScale,
            (false, true) => OrbitMenuGeometry.TriggerHoldingScale,
            _ => 1.0,
        };

    private void UpdateTriggerSprings(bool open)
    {
        double targetScale = TargetTriggerScale(open, _triggerHolding);
        double openTarget = open ? 1.0 : 0.0;
        double hoverTarget = _triggerHovered ? 1.0 : 0.0;
        if (IsFullMotion)
        {
            _triggerScale.Retarget(targetScale, OrbitMenuGeometry.CloseSpring);
            _triggerOpenBlend.AnimateTo(openTarget, OrbitMenuGeometry.StandardTweenSeconds);
            _triggerHoverBlend.AnimateTo(hoverTarget, OrbitMenuGeometry.FastTweenSeconds);
        }
        else
        {
            _triggerScale.Jump(targetScale);
            _triggerOpenBlend.Jump(openTarget);
            _triggerHoverBlend.Jump(hoverTarget);
        }
    }

    // ---- Targeting, magnet, and arc-gliding lens ----

    private int TargetFrom(Point offset)
        => OrbitMenuGeometry.TargetAt(
            offset,
            _slots.Count,
            EffectiveRadius,
            DirectionDegrees,
            SpreadDegrees,
            i => i >= 0 && i < _slots.Count && _slots[i].Action.IsEnabled && _slots[i].IsShown);

    private void SetTarget(int index)
    {
        if (index == _target)
        {
            return;
        }
        OrbitActionSlot? previous = _target >= 0 && _target < _slots.Count ? _slots[_target] : null;
        _target = index;
        if (index < 0)
        {
            _keyboardTarget = false;
        }
        OrbitActionSlot? next = index >= 0 && index < _slots.Count ? _slots[index] : null;
        bool full = IsFullMotion;

        if (previous is not null)
        {
            previous.IsTargeted = false;
            if (full)
            {
                previous.Boost.Retarget(0.0, OrbitMenuGeometry.QuickSpring);
                previous.TargetBlend.AnimateTo(0.0, OrbitMenuGeometry.FastTweenSeconds);
            }
            else
            {
                previous.Boost.Jump(0.0);
                previous.TargetBlend.Jump(0.0);
            }
        }
        if (next is not null)
        {
            next.IsTargeted = true;
            if (full)
            {
                next.Boost.Retarget(1.0, OrbitMenuGeometry.QuickSpring);
                next.TargetBlend.AnimateTo(1.0, OrbitMenuGeometry.FastTweenSeconds);
            }
            else
            {
                next.Boost.Jump(1.0);
                next.TargetBlend.Jump(1.0);
            }
        }

        UpdateLens();
        UpdatePill();
        EnsureAnimationRunning();
        InvalidateSurface();
    }

    private void UpdateMagnet()
    {
        Point? pointer = CurrentIsOpen ? _pointer : null;
        bool full = IsFullMotion;
        for (int i = 0; i < _slots.Count; i++)
        {
            OrbitActionSlot slot = _slots[i];
            if (pointer is { } at)
            {
                double dx = at.X - slot.Rest.X;
                double dy = at.Y - slot.Rest.Y;
                double dist = Math.Sqrt(dx * dx + dy * dy);
                double weight = OrbitMenuGeometry.Weight(dist);
                slot.Pull = full
                    ? new Point((float)(dx * OrbitMenuGeometry.MagnetPull * weight), (float)(dy * OrbitMenuGeometry.MagnetPull * weight))
                    : default;
                slot.PullScale = 1.0 + OrbitMenuGeometry.MagnetGrowth * weight;
            }
            else
            {
                slot.Pull = default;
                slot.PullScale = 1.0;
            }
        }
    }

    private void UpdateLens()
    {
        OrbitActionSlot? target = CurrentIsOpen && _target >= 0 && _target < _slots.Count ? _slots[_target] : null;
        ArcMotionLevel level = CurrentMotionLevel;
        bool full = level == ArcMotionLevel.Full;
        bool off = level == ArcMotionLevel.Off;

        if (target is not null)
        {
            _lensFollow = null;
            double dangerTarget = target.Action.Tone == OrbitMenuActionTone.Danger ? 1.0 : 0.0;
            if (full)
            {
                _lensDangerBlend.AnimateTo(dangerTarget, OrbitMenuGeometry.FastTweenSeconds);
            }
            else
            {
                _lensDangerBlend.Jump(dangerTarget);
            }

            double angle = target.RestAngle;
            double curPresence = LensPresence;
            if (!full || (curPresence < 0.05 && _lensPresence.Target < 0.5))
            {
                _lensAngle.Jump(angle);
            }
            else
            {
                double current = _lensAngle.Value;
                double turn = OrbitMenuGeometry.Wrap((angle - current) * (180.0 / Math.PI)) * (Math.PI / 180.0);
                _lensAngle.Retarget(current + turn, OrbitMenuGeometry.QuickSpring);
            }

            if (off)
            {
                _lensUsingReducedFade = false;
                _lensPresence.Jump(1.0);
                _lensReducedFade.Jump(1.0);
            }
            else if (full)
            {
                _lensUsingReducedFade = false;
                _lensPresence.Retarget(1.0, OrbitMenuGeometry.QuickSpring);
            }
            else
            {
                _lensUsingReducedFade = true;
                _lensPresence.Jump(1.0);
                _lensReducedFade.AnimateTo(1.0, OrbitMenuGeometry.InstantTweenSeconds);
            }
        }
        else
        {
            if (off)
            {
                _lensUsingReducedFade = false;
                _lensPresence.Jump(0.0);
                _lensReducedFade.Jump(0.0);
            }
            else if (full)
            {
                _lensUsingReducedFade = false;
                _lensPresence.Retarget(0.0, OrbitMenuGeometry.LensHideSpring);
            }
            else
            {
                _lensUsingReducedFade = true;
                _lensReducedFade.AnimateTo(0.0, OrbitMenuGeometry.InstantTweenSeconds);
            }
        }

        ApplyLensPose();
    }

    private void ApplyLensPose()
    {
        bool full = IsFullMotion;
        double presence = Math.Max(0.0, LensPresence);
        double angle = _lensAngle.Value;
        double radius = EffectiveRadius;

        if (_lensFollow is { } follow && full)
        {
            radius *= Math.Clamp(follow.Travel.Value, 0.0, 1.0);
        }

        double restX = Math.Cos(angle) * radius;
        double restY = Math.Sin(angle) * radius;
        double ox = restX;
        double oy = restY;

        if (full && _target >= 0 && _target < _slots.Count)
        {
            OrbitActionSlot target = _slots[_target];
            double gap = Math.Abs(OrbitMenuGeometry.Wrap((angle - target.RestAngle) * (180.0 / Math.PI))) * (Math.PI / 180.0) * radius;
            double sigma = OrbitMenuGeometry.LensPullSigma;
            double settle = Math.Exp(-(gap / sigma) * (gap / sigma));
            ox += target.Pull.X * settle;
            oy += target.Pull.Y * settle;
        }

        double grow = 1.0;
        if (_pointer is { } ptr && CurrentIsOpen)
        {
            double dx = ptr.X - restX;
            double dy = ptr.Y - restY;
            double dist = Math.Sqrt(dx * dx + dy * dy);
            grow = 1.0 + OrbitMenuGeometry.MagnetGrowth * OrbitMenuGeometry.Weight(dist);
        }

        double scale = OrbitMenuGeometry.LensScale * grow;
        _lensOffset = new Point((float)ox, (float)oy);
        if (full)
        {
            double shown = scale * presence;
            _lensVisualScale = shown;
            _lensVisualOpacity = Math.Clamp(shown / OrbitMenuGeometry.LensOpaqueScale, 0.0, 1.0);
        }
        else
        {
            _lensVisualScale = scale;
            _lensVisualOpacity = Math.Clamp(presence, 0.0, 1.0);
        }
    }

    private void ApplyAllPoses()
    {
        bool full = IsFullMotion;
        for (int i = 0; i < _slots.Count; i++)
        {
            _slots[i].UpdateVisualPose(full);
        }
        ApplyLensPose();
    }

    private void TrackPointer(Point offset, PointerType pointerType)
    {
        _pointer = pointerType == PointerType.Touch ? null : offset;
        int target = TargetFrom(offset);
        if (target >= 0 || !_keyboardTarget)
        {
            _keyboardTarget = false;
            SetTarget(target);
        }
        UpdateMagnet();
        ApplyAllPoses();
        InvalidateSurface();
    }

    // ---- Pill, confirmation, and announcements ----

    private void UpdatePill(bool? openOverride = null)
    {
        bool open = openOverride ?? CurrentIsOpen;
        string? text;
        bool done = false;

        if (_doneText is { } confirmation)
        {
            text = confirmation;
            done = true;
        }
        else if (!open)
        {
            text = null;
        }
        else if (_target >= 0 && _target < _slots.Count)
        {
            OrbitMenuAction targetAction = _slots[_target].Action;
            text = !string.IsNullOrEmpty(targetAction.Label) ? targetAction.Label : Label;
        }
        else if (_session is { Dragging: true })
        {
            text = CancelText;
        }
        else
        {
            text = Label;
        }

        if (text is null)
        {
            _pill.Hide(CurrentMotionLevel);
        }
        else
        {
            _pill.Show(text, done, CurrentMotionLevel);
        }
        EnsureAnimationRunning();
        InvalidateSurface();
    }

    private void ShowDone(string text)
    {
        _doneText = text;
        if (Announces)
        {
            _announcement = text;
        }
        UpdatePill(openOverride: false);
        UpdateGlyph(openOverride: false);
        EnsureAnimationRunning();
        InvalidateSurface();

        _doneTimer?.Dispose();
        _doneTimer = Root?.Clock?.Schedule(TimeSpan.FromMilliseconds(OrbitMenuGeometry.DoneDurationMs), ExpireDone);
    }

    private void ClearDone()
    {
        _doneTimer?.Dispose();
        _doneTimer = null;
        _doneText = null;
    }

    // ---- Firing actions ----

    private void InvokeSlot(int slotIndex, bool fromKeyboard)
    {
        if (IsDisabled || slotIndex < 0 || slotIndex >= _slots.Count)
        {
            return;
        }
        OrbitActionSlot slot = _slots[slotIndex];
        OrbitMenuAction action = slot.Action;
        if (!action.IsEnabled)
        {
            return;
        }

        if (CurrentIsOpen && _target != slotIndex)
        {
            SetTarget(slotIndex);
        }

        OnActionInvoked?.Invoke(action, slot.SourceIndex);
        if (action.Command?.CanExecute(action.CommandParameter) == true)
        {
            action.Command.Execute(action.CommandParameter);
        }

        string doneMsg = !string.IsNullOrEmpty(action.DoneText)
            ? action.DoneText!
            : !string.IsNullOrEmpty(action.Label)
                ? action.Label
                : Label;

        if (fromKeyboard)
        {
            _showTriggerFocusRing = true;
            _triggerRef.Current?.Focus();
        }
        else
        {
            _showTriggerFocusRing = false;
        }

        SetOpenState(false, raiseCallback: true);
        ShowDone(doneMsg);
    }

    // ---- Press, drag, release, and hover handling ----

    private Point OffsetFromTriggerCenter(Point viewportPosition)
    {
        if (_rootRef.Current is not { } el)
        {
            return default;
        }
        Rect rect = el.BoundingRect;
        if (!rect.IsFinite || rect.Width <= 0f)
        {
            rect = el.GetBoundingClientRect();
        }
        Point center = TriggerCenter;
        return new Point(
            (viewportPosition.X - rect.Left) - center.X,
            (viewportPosition.Y - rect.Top) - center.Y);
    }

    private void HandleTriggerPointerEnter(PointerEvent e)
    {
        if (IsDisabled || e.PointerType == PointerType.Touch)
        {
            return;
        }
        _triggerHovered = true;
        UpdateTriggerSprings(CurrentIsOpen);
        EnsureAnimationRunning();
        InvalidateSurface();
    }

    private void HandleTriggerPointerLeave(PointerEvent e)
    {
        if (!_triggerHovered)
        {
            return;
        }
        _triggerHovered = false;
        UpdateTriggerSprings(CurrentIsOpen);
        EnsureAnimationRunning();
        InvalidateSurface();
    }

    private void HandleTriggerPointerDown(PointerEvent e)
    {
        if (IsDisabled)
        {
            return;
        }
        if (e.PointerType == PointerType.Mouse && e.Button != PointerButtons.Left)
        {
            return;
        }
        e.StopPropagation();
        _pointerDownOnTrigger = true;
        _suppressNextTriggerClick = true;
        _showTriggerFocusRing = false;

        Point offset = OffsetFromTriggerCenter(e.Position);
        bool wasOpen = CurrentIsOpen;
        _session = new PressSession(e.PointerId, e.PointerType, offset, NowMilliseconds, wasOpen);
        _triggerRef.Current?.SetPointerCapture(e.PointerId);

        _triggerHolding = true;
        if (wasOpen)
        {
            ClearDone();
            UpdateTriggerSprings(open: true);
        }
        else
        {
            SetOpenState(true, raiseCallback: true);
        }

        TrackPointer(offset, e.PointerType);
        UpdatePill();
        UpdateGlyph();
        EnsureAnimationRunning();
        InvalidateSurface();
    }

    private void HandleTriggerPointerMove(PointerEvent e)
    {
        if (_session is { } session && e.PointerId == session.PointerId)
        {
            e.StopPropagation();
            ProcessSessionMove(session, e);
        }
    }

    private void HandleTriggerPointerUp(PointerEvent e)
    {
        _pointerDownOnTrigger = false;
        if (_session is not { } session || e.PointerId != session.PointerId)
        {
            return;
        }
        e.StopPropagation();
        CompleteSession(session, e);
    }

    private void HandleTriggerPointerCancel(PointerEvent e)
    {
        _pointerDownOnTrigger = false;
        if (_session is { } session && e.PointerId == session.PointerId)
        {
            EndSession(releaseCapture: true);
            SetOpenState(false, raiseCallback: true);
        }
    }

    private void ProcessSessionMove(PressSession session, PointerEvent e)
    {
        Point offset = OffsetFromTriggerCenter(e.Position);
        if (!session.Dragging)
        {
            double dx = offset.X - session.Start.X;
            double dy = offset.Y - session.Start.Y;
            if (Math.Sqrt(dx * dx + dy * dy) > OrbitMenuGeometry.DragThreshold)
            {
                session.Dragging = true;
            }
        }
        TrackPointer(offset, e.PointerType);
        UpdatePill();
    }

    private void CompleteSession(PressSession session, PointerEvent e)
    {
        _session = null;
        _triggerHolding = false;
        _triggerRef.Current?.ReleasePointerCapture(e.PointerId);
        UpdateTriggerSprings(CurrentIsOpen);

        Point offset = OffsetFromTriggerCenter(e.Position);
        int target = TargetFrom(offset);
        if (e.PointerType == PointerType.Touch)
        {
            _pointer = null;
        }

        if (target >= 0 && target < _slots.Count && _slots[target].Action.IsEnabled)
        {
            SetTarget(target);
            InvokeSlot(target, fromKeyboard: false);
            return;
        }

        double heldMs = NowMilliseconds - session.StartedMs;
        if (!session.Dragging && heldMs < OrbitMenuGeometry.TapDurationMs)
        {
            // Short tap: keeps a newly opened arc open for hover/click, or folds an already open one.
            if (session.WasOpen)
            {
                SetOpenState(false, raiseCallback: true);
            }
            else
            {
                if (e.PointerType == PointerType.Touch)
                {
                    SetTarget(-1);
                    UpdateMagnet();
                    ApplyAllPoses();
                }
                UpdatePill();
                EnsureAnimationRunning();
                InvalidateSurface();
            }
            return;
        }

        // Hold >= 350ms without drag, or release in dead zone / outside arc: fold without firing.
        SetOpenState(false, raiseCallback: true);
    }

    private void HandleTriggerClick()
    {
        if (IsDisabled)
        {
            return;
        }
        if (_suppressNextTriggerClick)
        {
            _suppressNextTriggerClick = false;
            return;
        }
        // Keyboard / assistive technology activation
        if (CurrentIsOpen)
        {
            _showTriggerFocusRing = true;
            SetOpenState(false, raiseCallback: true);
            _triggerRef.Current?.Focus();
        }
        else
        {
            int first = FirstEnabled(0, 1);
            SetOpenState(true, raiseCallback: true);
            SchedulePendingFocus(first);
        }
    }

    private void HandleRootPointerMove(PointerEvent e)
    {
        if (_session is { } session)
        {
            if (e.PointerId == session.PointerId)
            {
                ProcessSessionMove(session, e);
            }
            return;
        }
        if (!CurrentIsOpen || e.PointerType == PointerType.Touch)
        {
            return;
        }
        Point offset = OffsetFromTriggerCenter(e.Position);
        TrackPointer(offset, e.PointerType);
    }

    private void HandleRootPointerLeave(PointerEvent e)
    {
        if (_session is not null || _pointer is null)
        {
            return;
        }
        _pointer = null;
        if (!_keyboardTarget)
        {
            SetTarget(-1);
        }
        UpdateMagnet();
        ApplyAllPoses();
        EnsureAnimationRunning();
        InvalidateSurface();
    }

    private void HandleFieldPointerDown(PointerEvent e)
    {
        if (!CurrentIsOpen || _session is not null)
        {
            return;
        }
        Point offset = OffsetFromTriggerCenter(e.Position);
        int hitSlot = HitTestActionCircle(offset);
        if (hitSlot >= 0)
        {
            e.StopPropagation();
            _offscreenPressedSlot = hitSlot;
            return;
        }
        double dist = Math.Sqrt((double)offset.X * offset.X + (double)offset.Y * offset.Y);
        if (dist <= EffectiveRadius + OrbitMenuGeometry.FieldPadding)
        {
            e.StopPropagation();
            SetOpenState(false, raiseCallback: true);
        }
    }

    private void HandleActionClick(int slotIndex)
    {
        if (IsDisabled || !CurrentIsOpen)
        {
            return;
        }
        InvokeSlot(slotIndex, fromKeyboard: false);
    }

    private void EndSession(bool releaseCapture)
    {
        if (_session is not { } session)
        {
            return;
        }
        _session = null;
        _triggerHolding = false;
        if (releaseCapture)
        {
            _triggerRef.Current?.ReleasePointerCapture(session.PointerId);
        }
        UpdateTriggerSprings(CurrentIsOpen);
    }

    // ---- Root outside-click tracking ----

    private void SyncRootInputSubscription(bool open)
    {
        UIRoot? root = Root;
        bool want = root is not null && (open || _session is not null);
        if (!want)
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
        if (!CurrentIsOpen)
        {
            return;
        }
        if (IsInsideElement(e.Target, _rootRef.Current))
        {
            _offscreenPressedSlot = -1;
            return;
        }
        // If an open action overflows outside the viewport (negative coordinates culled from hit table),
        // recognize a direct hit on its circle instead of treating it as an outside dismiss click.
        int hitSlot = HitTestActionCircle(OffsetFromTriggerCenter(e.Position));
        if (hitSlot >= 0)
        {
            _offscreenPressedSlot = hitSlot;
            return;
        }
        _offscreenPressedSlot = -1;
        if (!CloseOnOutsideClick)
        {
            return;
        }
        SetOpenState(false, raiseCallback: true);
    }

    private void OnRootPreviewPointerUp(PointerEvent e)
    {
        _pointerDownOnTrigger = false;
        if (_session is { } session && e.PointerId == session.PointerId)
        {
            // Fallback in case pointer capture was not delivered to trigger
            CompleteSession(session, e);
            return;
        }
        if (_offscreenPressedSlot >= 0)
        {
            int pressed = _offscreenPressedSlot;
            _offscreenPressedSlot = -1;
            if (CurrentIsOpen && HitTestActionCircle(OffsetFromTriggerCenter(e.Position)) == pressed)
            {
                InvokeSlot(pressed, fromKeyboard: false);
            }
        }
    }

    private int HitTestActionCircle(Point offset)
    {
        double hitR = OrbitMenuGeometry.ActionSize * 0.5 + 1.0;
        double hitR2 = hitR * hitR;
        for (int i = 0; i < _slots.Count; i++)
        {
            OrbitActionSlot slot = _slots[i];
            if (!slot.IsShown || !slot.Action.IsEnabled)
            {
                continue;
            }
            double dx = offset.X - slot.Rest.X;
            double dy = offset.Y - slot.Rest.Y;
            if (dx * dx + dy * dy <= hitR2)
            {
                return i;
            }
        }
        return -1;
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

    // ---- Keyboard and focus ----

    private void HandleTriggerFocus()
    {
        if (!_pointerDownOnTrigger)
        {
            _showTriggerFocusRing = true;
            InvalidateSurface();
        }
    }

    private void HandleTriggerBlur()
    {
        _showTriggerFocusRing = false;
        Element? nextFocused = Root?.FocusManager.FocusedElement;
        if (CurrentIsOpen && _session is null && nextFocused is not null && !IsInsideElement(nextFocused, _rootRef.Current))
        {
            SetOpenState(false, raiseCallback: true);
        }
        InvalidateSurface();
    }

    private void HandleActionFocus(int slotIndex)
    {
        if (!CurrentIsOpen || slotIndex < 0 || slotIndex >= _slots.Count)
        {
            return;
        }
        _showTriggerFocusRing = false;
        _keyboardTarget = true;
        SetTarget(slotIndex);
    }

    private void HandleActionBlur()
    {
        Element? nextFocused = Root?.FocusManager.FocusedElement;
        if (CurrentIsOpen && _session is null && nextFocused is not null && !IsInsideElement(nextFocused, _rootRef.Current))
        {
            SetOpenState(false, raiseCallback: true);
        }
    }

    private void HandleTriggerKeyDown(KeyEvent e)
    {
        if (IsDisabled)
        {
            return;
        }
        if (string.Equals(e.Key, "Escape", StringComparison.Ordinal) && CurrentIsOpen)
        {
            e.PreventDefault();
            _showTriggerFocusRing = true;
            SetOpenState(false, raiseCallback: true);
            _triggerRef.Current?.Focus();
            InvalidateSurface();
            return;
        }
        if (string.Equals(e.Key, "Tab", StringComparison.Ordinal) && CurrentIsOpen)
        {
            _showTriggerFocusRing = false;
            SetOpenState(false, raiseCallback: true);
            return;
        }
        if (e.Key is "Enter" or " ")
        {
            e.PreventDefault();
            _suppressNextTriggerClick = false;
            if (CurrentIsOpen && _keyboardTarget && _target >= 0 && _target < _slots.Count)
            {
                InvokeSlot(_target, fromKeyboard: true);
                return;
            }
            HandleTriggerClick();
            return;
        }
        if (e.Key is "Home" or "End" && CurrentIsOpen)
        {
            e.PreventDefault();
            int idx = string.Equals(e.Key, "Home", StringComparison.Ordinal)
                ? FirstEnabled(0, 1)
                : FirstEnabled(_slots.Count - 1, -1);
            if (idx >= 0)
            {
                FocusActionAt(idx);
            }
            return;
        }
        if (e.Key is "ArrowRight" or "ArrowDown" or "ArrowLeft" or "ArrowUp")
        {
            e.PreventDefault();
            if (CurrentIsOpen)
            {
                int targetIdx;
                if (_target >= 0 && _target < _slots.Count)
                {
                    int dir = e.Key is "ArrowRight" or "ArrowDown" ? 1 : -1;
                    targetIdx = StepEnabled(_target, dir);
                }
                else
                {
                    targetIdx = string.Equals(e.Key, "ArrowUp", StringComparison.Ordinal)
                        ? FirstEnabled(_slots.Count - 1, -1)
                        : FirstEnabled(0, 1);
                }
                if (targetIdx >= 0)
                {
                    FocusActionAt(targetIdx);
                }
            }
            else
            {
                int targetIdx = string.Equals(e.Key, "ArrowUp", StringComparison.Ordinal)
                    ? FirstEnabled(_slots.Count - 1, -1)
                    : FirstEnabled(0, 1);
                SetOpenState(true, raiseCallback: true);
                SchedulePendingFocus(targetIdx);
            }
        }
    }

    private void HandleActionKeyDown(int currentIndex, KeyEvent e)
    {
        if (IsDisabled)
        {
            return;
        }
        if (string.Equals(e.Key, "Escape", StringComparison.Ordinal))
        {
            e.PreventDefault();
            _showTriggerFocusRing = true;
            SetOpenState(false, raiseCallback: true);
            _triggerRef.Current?.Focus();
            InvalidateSurface();
            return;
        }
        if (string.Equals(e.Key, "Tab", StringComparison.Ordinal))
        {
            _showTriggerFocusRing = false;
            SetOpenState(false, raiseCallback: true);
            return;
        }
        if (e.Key is "Enter" or " ")
        {
            e.PreventDefault();
            InvokeSlot(currentIndex, fromKeyboard: true);
            return;
        }

        int? next = e.Key switch
        {
            "ArrowRight" or "ArrowDown" => StepEnabled(currentIndex, 1),
            "ArrowLeft" or "ArrowUp" => StepEnabled(currentIndex, -1),
            "Home" => FirstEnabled(0, 1),
            "End" => FirstEnabled(_slots.Count - 1, -1),
            _ => null,
        };
        if (next is { } targetIdx)
        {
            e.PreventDefault();
            if (targetIdx >= 0)
            {
                FocusActionAt(targetIdx);
            }
        }
    }

    private void FocusActionAt(int slotIndex)
    {
        if (slotIndex < 0 || slotIndex >= _slots.Count)
        {
            return;
        }
        _keyboardTarget = true;
        _showTriggerFocusRing = false;
        if (slotIndex < _actionRefs.Count && _actionRefs[slotIndex].Current is { } el)
        {
            el.Focus();
        }
        SetTarget(slotIndex);
    }

    private int StepEnabled(int from, int direction)
    {
        int count = _slots.Count;
        if (count == 0) return -1;
        for (int i = 1; i <= count; i++)
        {
            int idx = ((from + direction * i) % count + count) % count;
            if (_slots[idx].Action.IsEnabled)
            {
                return idx;
            }
        }
        return -1;
    }

    private int FirstEnabled(int from, int direction)
    {
        for (int idx = from; idx >= 0 && idx < _slots.Count; idx += direction)
        {
            if (_slots[idx].Action.IsEnabled)
            {
                return idx;
            }
        }
        return -1;
    }

    // ---- Zero-DOM-rebuild animation loop ----

    private bool HasActiveMotion()
    {
        if (_trackProgress.IsMoving
            || _lensAngle.IsMoving
            || (_lensUsingReducedFade ? _lensReducedFade.IsMoving : _lensPresence.IsMoving)
            || _lensDangerBlend.IsMoving
            || _triggerScale.IsMoving
            || _triggerOpenBlend.IsMoving
            || _triggerHoverBlend.IsMoving
            || _glyph.IsMoving
            || _pill.IsMoving)
        {
            return true;
        }
        for (int i = 0; i < _slots.Count; i++)
        {
            if (_slots[i].IsMoving)
            {
                return true;
            }
        }
        return false;
    }

    private void EnsureAnimationRunning()
    {
        if (!HasActiveMotion())
        {
            StopAnimation();
            return;
        }
        if (_animTimer is not null || Root?.Clock is not { } clock)
        {
            return;
        }
        _lastTickTime = clock.Now;
        _hasLastTickTime = true;
        ScheduleNextTick();
    }

    private void ScheduleNextTick()
    {
        if (Root?.Clock is not { } clock)
        {
            _animTimer = null;
            return;
        }
        _animTimer = clock.Schedule(TimeSpan.FromMilliseconds(16), OnAnimationTick);
    }

    private void OnAnimationTick()
    {
        _animTimer = null;
        if (Root?.Clock is not { } clock)
        {
            return;
        }
        TimeSpan now = clock.Now;
        double dt = _hasLastTickTime ? (now - _lastTickTime).TotalSeconds : (1.0 / 60.0);
        _lastTickTime = now;
        _hasLastTickTime = true;
        dt = Math.Clamp(dt, 1.0 / 240.0, 0.05);

        bool stillMoving = StepMotion(dt);
        if (stillMoving)
        {
            ScheduleNextTick();
        }
    }

    private void StopAnimation()
    {
        _animTimer?.Dispose();
        _animTimer = null;
        _hasLastTickTime = false;
    }

    private bool StepMotion(double dt)
    {
        if (dt <= 0.0)
        {
            return HasActiveMotion();
        }
        bool open = CurrentIsOpen;
        bool moving = false;

        moving |= _trackProgress.Step(dt);
        moving |= _lensAngle.Step(dt);
        moving |= _lensUsingReducedFade ? _lensReducedFade.Step(dt) : _lensPresence.Step(dt);
        moving |= _lensDangerBlend.Step(dt);
        moving |= _triggerScale.Step(dt);
        moving |= _triggerOpenBlend.Step(dt);
        moving |= _triggerHoverBlend.Step(dt);
        moving |= _glyph.Step(dt);
        moving |= _pill.Step(dt);

        for (int i = 0; i < _slots.Count; i++)
        {
            OrbitActionSlot slot = _slots[i];
            bool travelMoving = slot.Travel.Step(dt);
            bool fadeMoving = slot.Fade.Step(dt);
            bool boostMoving = slot.Boost.Step(dt);
            bool blendMoving = slot.TargetBlend.Step(dt);
            if (!open && !fadeMoving && slot.Fade.Value <= 0.001)
            {
                slot.IsShown = false;
            }
            moving |= travelMoving || fadeMoving || boostMoving || blendMoving;
        }

        ApplyAllPoses();
        InvalidateSurface();
        return moving;
    }

    private void InvalidateSurface()
    {
        if (_surfaceRef.Current is DrawingSurfaceElement dse)
        {
            dse.InvalidatePaint();
        }
    }

    // ---- DrawingSurface Paint ----

    private void PaintSurface(DrawingSurfacePaintContext ctx)
    {
        OrbitMenuPainter.Paint(
            ctx.DrawingContext,
            ctx.TextEngine,
            TriggerCenter,
            EffectiveRadius,
            DirectionDegrees,
            SpreadDegrees,
            _slots,
            _trackProgress.Value,
            _lensAngle.Value,
            LensPresence,
            _lensDangerBlend.Value,
            _lensVisualScale,
            _lensOffset,
            _lensVisualOpacity,
            _triggerScale.Value,
            _triggerOpenBlend.Value,
            _triggerHoverBlend.Value,
            IsDisabled,
            _showTriggerFocusRing,
            _glyph,
            _pill,
            CurrentMotionLevel,
            ArcThemeManager.Tokens);
    }

    private sealed class PressSession(long pointerId, PointerType pointerType, Point start, double startedMs, bool wasOpen)
    {
        public long PointerId { get; } = pointerId;
        public PointerType PointerType { get; } = pointerType;
        public Point Start { get; } = start;
        public double StartedMs { get; } = startedMs;
        public bool WasOpen { get; } = wasOpen;
        public bool Dragging { get; set; }
    }
}
