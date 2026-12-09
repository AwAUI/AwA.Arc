using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using AwA.Arc.Motion;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Platform;
using AwAUI.Svg;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;

namespace AwA.Arc.Special;

/// <summary>
/// One tool slot or expandable tool group inside <see cref="ToolDock"/>.
/// With members in <see cref="Members"/> the entry is a group: its slot shows the selected member,
/// else the one chosen last, else the first, and choosing it opens a filleted tray of members above the dock.
/// </summary>
public sealed class ToolDockItem
{
    public string Value { get; set; } = "";
    public string Label { get; set; } = "";
    public SvgDocument? Glyph { get; set; }
    public string? Shortcut { get; set; }
    public int Badge { get; set; }
    public bool Disabled { get; set; }
    public IReadOnlyList<ToolDockItem> Members { get; set; } = Array.Empty<ToolDockItem>();
    public bool IsGroup => Members.Count > 0;
}

/// <summary>
/// Floating canvas tool dock with 1:1 fidelity to <c>TKCode.Arc.ToolDock</c>:
/// a single seamless filleted bar-and-tray surface with 0.5px hairline and raised shadow,
/// spring-gliding accent selection tint with velocity handoff, 90ms press dip &amp; 580ms release spring,
/// dual-layer 2px blur-morph group glyph swaps, rolling tabular odometer danger badges with 2px cutout rings,
/// 5×5px L-shaped group corner marks, floating inverted tooltip pill with shortcut keycaps and 800ms warm window,
/// horizontal/vertical orientation, direct drag-to-reorder with neighbor FLIP springs &amp; Alt+Arrow keyboard reorder,
/// and full Reduced/Off motion compliance — all animated with ZERO per-frame DOM rebuilds via <see cref="DrawingSurface"/>.
/// </summary>
public sealed partial class ToolDock : Component
{
    private static readonly IReadOnlyList<ToolDockItem> s_defaultItems =
    [
        new ToolDockItem { Value = "select", Label = "Select", Glyph = ToolDockMetrics.MousePointer2, Shortcut = "V" },
        new ToolDockItem { Value = "pan", Label = "Pan", Glyph = ToolDockMetrics.Hand, Shortcut = "H" },
        new ToolDockItem
        {
            Value = "shapes",
            Label = "Shapes",
            Glyph = ArcIcons.Square,
            Members =
            [
                new ToolDockItem { Value = "rectangle", Label = "Rectangle", Glyph = ArcIcons.Square, Shortcut = "R" },
                new ToolDockItem { Value = "ellipse", Label = "Ellipse", Glyph = ArcIcons.Circle, Shortcut = "O" },
                new ToolDockItem { Value = "diamond", Label = "Diamond", Glyph = ToolDockMetrics.Diamond },
                new ToolDockItem { Value = "hexagon", Label = "Hexagon", Glyph = ToolDockMetrics.Hexagon },
            ],
        },
        new ToolDockItem { Value = "text", Label = "Text", Glyph = ArcIcons.Type, Shortcut = "T" },
        new ToolDockItem { Value = "note", Label = "Note", Glyph = ToolDockMetrics.StickyNote, Shortcut = "N" },
        new ToolDockItem { Value = "comment", Label = "Comment", Glyph = ArcIcons.MessageCircle, Shortcut = "C", Badge = 2 },
    ];

    private enum LabelTargetKind : byte { None = 0, Slot = 1, Member = 2 }

    private readonly Ref<Element> _rootRef = new();
    private readonly Ref<Element> _surfaceRef = new();
    private readonly Ref<Element> _trayRef = new();
    private readonly List<ToolDockSlotState> _slots = new();
    private readonly List<ToolDockTrayMemberState> _trayMembers = new();
    private readonly Dictionary<string, string> _groupLastMember = new(StringComparer.Ordinal);
    private readonly ToolDockLabelState _label = new();
    private readonly ToolDockBadgeDigits _badgeDigits = new();

    private Ref<Element>[] _slotRefs = [];
    private Ref<Element>[] _memberRefs = [];
    private int _builtSlotCount = -1;
    private int _builtMaxMembers = -1;
    private ToolDockOrientation _builtOrientation = ToolDockOrientation.Horizontal;

    // Selection & tint glide
    private string? _internalSelectedValue;
    private string? _lastPropSelectedValue;
    private bool _hasLastPropSelectedValue;
    private int _selectedSlotIndex = -1;
    private ToolDockChannel _tintAlong = new(ToolDockMetrics.BarPadding);
    private bool _hasSelection;
    private bool _initialized;

    // Tray geometry & animation
    private int _openGroupIndex = -1;
    private ToolDockItem? _trayGroupItem;
    private Rect _trayPlacement;
    private ToolDockChannel _tabPos = new(0.0);
    private ToolDockChannel _tabSpan = new(0.0);
    private ToolDockChannel _tabDepth = new(0.0);
    private bool _trayVisualActive;

    // Pointer press & drag-to-reorder
    private long _pressPointerId = -1;
    private ToolDockSlotState? _pressedSlot;
    private Point _pressStartClient;
    private double _dragStartLayoutAlong;
    private bool _isDragging;

    // Tray member press
    private long _memberPressPointerId = -1;
    private int _pressedMemberIndex = -1;

    // Focus & roving tabindex
    private int _tabStopSlotIndex = 0;
    private int _focusedSlotIndex = -1;
    private int _focusedMemberIndex = -1;
    private bool _showFocusRing;

    // Floating label hover/focus/warm state
    private LabelTargetKind _hoverKind;
    private int _hoverIndex = -1;
    private LabelTargetKind _focusKind;
    private int _focusIndex = -1;
    private LabelTargetKind _labelTargetKind;
    private int _labelTargetIndex = -1;
    private ToolDockItem? _suppressedItem;
    private TimeSpan _warmUntil = TimeSpan.MinValue;
    private IDisposable? _labelShowTimer;
    private IDisposable? _labelHideTimer;

    // Outside click & animation clock
    private UIRoot? _subscribedRoot;
    private IDisposable? _animTimer;
    private TimeSpan _lastFrameTime;
    private bool _clockInitialized;
    private Size _barSize;

    // ---- Public API ---------------------------------------------------------------------------------------------

    /// <summary>Dock entries (single tools and/or expandable groups). Uses the default 6-tool canvas dock when null or empty.</summary>
    public IReadOnlyList<ToolDockItem>? Items { get; set; }

    /// <summary>Controlled selected tool or group member value. When null, selection is managed internally.</summary>
    public string? SelectedValue { get; set; }

    /// <summary>Whether users can reorder slots by dragging along the dock or pressing Alt + Arrow keys.</summary>
    public bool CanReorder { get; set; }

    /// <summary>Accessible toolbar name for the dock (default "Tools").</summary>
    public string Label { get; set; } = "Tools";

    /// <summary>Bar orientation: <see cref="ToolDockOrientation.Horizontal"/> (official default) or <see cref="ToolDockOrientation.Vertical"/>.</summary>
    public ToolDockOrientation Orientation { get; set; } = ToolDockOrientation.Horizontal;

    /// <summary>Optional per-instance motion level override (defaults to the active <see cref="ArcThemeManager"/> motion level).</summary>
    public ArcMotionLevel? MotionLevel { get; set; }

    /// <summary>Whether clicking outside the dock closes an open group tray (default true).</summary>
    public bool CloseOnOutsideClick { get; set; } = true;

    /// <summary>Raised when a tool or group member is chosen by pointer or keyboard (even if already selected).</summary>
    public Action<ToolDockItem>? OnSelect { get; set; }

    /// <summary>Raised when the effective selected value changes (<c>oldValue</c>, <c>newValue</c>).</summary>
    public Action<string?, string?>? OnSelectionChanged { get; set; }

    /// <summary>Raised when a slot moves from <c>oldIndex</c> to <c>newIndex</c>.</summary>
    public Action<int, int>? OnReorder { get; set; }

    /// <summary>Raised when a slot moves (<c>item</c>, <c>oldIndex</c>, <c>newIndex</c>).</summary>
    public Action<ToolDockItem, int, int>? OnReordered { get; set; }

    /// <summary>Additional CSS classes merged onto the root dock element.</summary>
    public string? Class { get; set; }

    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    /// <summary>Current slot order (reflects any drag or Alt+Arrow reordering).</summary>
    public IReadOnlyList<ToolDockItem> OrderedItems
    {
        get
        {
            var result = new ToolDockItem[_slots.Count];
            for (int i = 0; i < _slots.Count; i++) result[i] = _slots[i].Item;
            return result;
        }
    }

    // ---- Internal test inspection hooks -------------------------------------------------------------------------
    internal string? ActiveSelectedValue => EffectiveSelectedValue();
    internal int SelectedSlotIndex => _selectedSlotIndex;
    internal double TintAlong => _tintAlong.Value;
    internal bool IsTrayOpen => _openGroupIndex >= 0;
    internal int OpenGroupIndex => _openGroupIndex;
    internal double TabDepth => _tabDepth.Value;
    internal double TabPos => _tabPos.Value;
    internal double TabSpan => _tabSpan.Value;
    internal Rect CurrentTrayPlacement => _trayPlacement;
    internal bool IsLabelShown => _label.IsShown;
    internal double LabelPresence => _label.Presence.Value;
    internal string LabelText => _label.CurrentText;
    internal string? LabelShortcut => _label.CurrentShortcut;
    internal bool IsDraggingSlot => _isDragging;
    internal double GetSlotOffset(int index) => (uint)index < (uint)_slots.Count ? _slots[index].Offset.Value : 0.0;
    internal double GetSlotPress(int index) => (uint)index < (uint)_slots.Count ? _slots[index].Press.Value : 1.0;
    internal double GetSlotLift(int index) => (uint)index < (uint)_slots.Count ? _slots[index].Lift.Value : 1.0;
    internal double GetBadgeOpacity(int index) => (uint)index < (uint)_slots.Count ? _slots[index].Badge.Opacity : 0.0;
    internal double GetBadgePopScale(int index) => (uint)index < (uint)_slots.Count ? _slots[index].Badge.PopScale : 1.0;
    internal double GetBadgeRollProgress(int index) => (uint)index < (uint)_slots.Count ? _slots[index].Badge.RollProgress : 1.0;
    internal double GetGlyphBackOpacity(int index) => (uint)index < (uint)_slots.Count ? _slots[index].Glyph.BackOpacity.Value : 0.0;

    /// <summary>Closes any currently open group tray.</summary>
    public void CloseTray()
    {
        if (_openGroupIndex < 0)
        {
            return;
        }

        _openGroupIndex = -1;
        UnsubscribeOutside();

        ArcMotionLevel motion = EffectiveMotion();
        bool animate = motion != ArcMotionLevel.Off;

        for (int i = 0; i < _trayMembers.Count; i++)
        {
            var m = _trayMembers[i];
            m.IsHovered = false;
            m.IsPressed = false;
            m.Hover.Jump(0.0);
            m.Press.Jump(1.0);
            if (!animate)
            {
                m.EntryOpacity.Jump(0.0);
                m.EntryScale.Jump(0.92);
                m.EntryRise.Jump(0.0);
            }
            else
            {
                m.EntryOpacity.TweenTo(0.0, ToolDockMetrics.MemberExitSeconds, ToolDockEase.Standard);
                m.EntryScale.TweenTo(0.92, ToolDockMetrics.MemberExitSeconds, ToolDockEase.Standard);
            }
        }

        if (!animate)
        {
            _tabDepth.Jump(0.0);
            _trayVisualActive = false;
        }
        else
        {
            _tabDepth.SpringTo(0.0, ToolDockMetrics.TrayCloseSpring);
        }

        if (_labelTargetKind == LabelTargetKind.Member)
        {
            HideLabel();
        }
        if (_hoverKind == LabelTargetKind.Member)
        {
            _hoverKind = LabelTargetKind.None;
            _hoverIndex = -1;
        }
        if (_focusKind == LabelTargetKind.Member)
        {
            _focusKind = LabelTargetKind.None;
            _focusIndex = -1;
        }
        _focusedMemberIndex = -1;

        SyncDomImperative();
        EnsureAnimationLoop();
        InvalidateSurface();
    }

    /// <summary>Opens the tray for the group at <paramref name="slotIndex"/>, optionally focusing its active member.</summary>
    public void OpenTray(int slotIndex, bool focusMember = false)
    {
        if ((uint)slotIndex >= (uint)_slots.Count)
        {
            return;
        }
        var group = _slots[slotIndex].Item;
        if (!group.IsGroup || group.Disabled)
        {
            return;
        }

        if (_openGroupIndex == slotIndex)
        {
            if (focusMember) FocusTrayMember();
            return;
        }

        bool wasOpen = _openGroupIndex >= 0;
        _openGroupIndex = slotIndex;
        _trayGroupItem = group;

        ArcMotionLevel motion = EffectiveMotion();
        bool animate = motion != ArcMotionLevel.Off;
        bool full = motion == ArcMotionLevel.Full;

        string? selVal = EffectiveSelectedValue();
        _trayMembers.Clear();
        for (int i = 0; i < group.Members.Count; i++)
        {
            var member = group.Members[i];
            var ms = new ToolDockTrayMemberState(member)
            {
                IsSelected = selVal is not null && string.Equals(member.Value, selVal, StringComparison.Ordinal),
            };
            if (animate && full)
            {
                double delay = ToolDockMetrics.MemberStaggerBaseSeconds + ToolDockMetrics.MemberStaggerStepSeconds * i;
                ms.EntryOpacity.Jump(0.0);
                ms.EntryScale.Jump(0.9);
                ms.EntryRise.Jump(8.0);
                ms.EntryOpacity.SpringTo(1.0, ToolDockMetrics.EnterSpring, delay);
                ms.EntryScale.SpringTo(1.0, ToolDockMetrics.EnterSpring, delay);
                ms.EntryRise.SpringTo(0.0, ToolDockMetrics.EnterSpring, delay);
            }
            else
            {
                ms.EntryOpacity.Jump(1.0);
                ms.EntryScale.Jump(1.0);
                ms.EntryRise.Jump(0.0);
            }
            _trayMembers.Add(ms);
        }

        _trayPlacement = ToolDockGeometry.TrayPlacement(slotIndex, group.Members.Count, _slots.Count, Orientation);
        double targetPos = Orientation == ToolDockOrientation.Horizontal ? _trayPlacement.Left : _trayPlacement.Top;
        double targetSpan = Orientation == ToolDockOrientation.Horizontal ? _trayPlacement.Width : _trayPlacement.Height;
        double targetDepth = Orientation == ToolDockOrientation.Horizontal ? _trayPlacement.Height : _trayPlacement.Width;

        if (!wasOpen && _tabDepth.Value < 0.5)
        {
            Rect slotRect = ToolDockGeometry.SlotRect(slotIndex, Orientation);
            double slotPos = Orientation == ToolDockOrientation.Horizontal ? slotRect.Left : slotRect.Top;
            double slotSpan = Orientation == ToolDockOrientation.Horizontal ? slotRect.Width : slotRect.Height;
            _tabPos.Jump(slotPos);
            _tabSpan.Jump(slotSpan);
            _tabDepth.Jump(0.0);
        }

        _trayVisualActive = true;
        if (!animate)
        {
            _tabPos.Jump(targetPos);
            _tabSpan.Jump(targetSpan);
            _tabDepth.Jump(targetDepth);
        }
        else
        {
            _tabPos.SpringTo(targetPos, ToolDockMetrics.SmoothSpring);
            _tabSpan.SpringTo(targetSpan, ToolDockMetrics.SmoothSpring);
            _tabDepth.SpringTo(targetDepth, ToolDockMetrics.SmoothSpring);
        }

        if (_labelTargetKind == LabelTargetKind.Slot && _labelTargetIndex == slotIndex)
        {
            HideLabel();
        }

        SubscribeOutside();
        SyncDomImperative();
        if (focusMember)
        {
            FocusTrayMember();
        }
        EnsureAnimationLoop();
        InvalidateSurface();
    }

    protected override void OnMount()
    {
        SyncDomImperative();
        if (HasActiveMotion())
        {
            EnsureAnimationLoop();
        }
        InvalidateSurface();
    }

    protected override void OnUnmount()
    {
        StopAnimationLoop();
        StopLabelTimers();
        UnsubscribeOutside();
        _pressPointerId = -1;
        _pressedSlot = null;
        _isDragging = false;
        _memberPressPointerId = -1;
        _pressedMemberIndex = -1;
    }

    protected override Node Build()
    {
        // Subscribe to ArcThemeManager so light/dark/accent/motion changes immediately repaint.
        var tokens = ArcThemeManager.Tokens;
        ArcMotionLevel motion = EffectiveMotion(tokens.MotionLevel);

        var source = Items is { Count: > 0 } custom ? custom : s_defaultItems;
        bool structureChanged = SyncSlotsFromSource(source, motion);

        // Controlled SelectedValue synchronization
        if (SelectedValue is not null)
        {
            bool propChanged = !_hasLastPropSelectedValue
                || !string.Equals(_lastPropSelectedValue, SelectedValue, StringComparison.Ordinal);
            if (propChanged)
            {
                string? oldVal = _hasLastPropSelectedValue ? _lastPropSelectedValue : _internalSelectedValue;
                _lastPropSelectedValue = SelectedValue;
                _hasLastPropSelectedValue = true;
                _internalSelectedValue = SelectedValue;
                SyncSelectionVisuals(SelectedValue, animate: _initialized, motion);
                if (_initialized && !string.Equals(oldVal, SelectedValue, StringComparison.Ordinal))
                {
                    OnSelectionChanged?.Invoke(oldVal, SelectedValue);
                }
            }
        }
        else
        {
            _hasLastPropSelectedValue = false;
            if (_internalSelectedValue is null && _slots.Count > 0)
            {
                var firstShown = ResolveShownItem(_slots[0].Item, null);
                _internalSelectedValue = firstShown.Value;
            }
            SyncSelectionVisuals(_internalSelectedValue, animate: false, motion);
        }

        _initialized = true;

        int maxMembers = 0;
        for (int i = 0; i < _slots.Count; i++)
        {
            if (_slots[i].Item.Members.Count > maxMembers)
            {
                maxMembers = _slots[i].Item.Members.Count;
            }
        }

        if (_builtSlotCount != _slots.Count || _builtMaxMembers != maxMembers || _builtOrientation != Orientation || structureChanged)
        {
            _builtSlotCount = _slots.Count;
            _builtMaxMembers = maxMembers;
            _builtOrientation = Orientation;
            _slotRefs = new Ref<Element>[_slots.Count];
            for (int i = 0; i < _slots.Count; i++) _slotRefs[i] = new Ref<Element>();
            _memberRefs = new Ref<Element>[maxMembers];
            for (int i = 0; i < maxMembers; i++) _memberRefs[i] = new Ref<Element>();
        }

        _barSize = ToolDockGeometry.BarSize(_slots.Count, Orientation);

        float bleedLeft = Orientation == ToolDockOrientation.Horizontal ? ToolDockMetrics.HorizontalBleedSide : ToolDockMetrics.VerticalBleedLeft;
        float bleedRight = Orientation == ToolDockOrientation.Horizontal ? ToolDockMetrics.HorizontalBleedSide : ToolDockMetrics.VerticalBleedRight;
        float bleedTop = Orientation == ToolDockOrientation.Horizontal ? ToolDockMetrics.HorizontalBleedTop : ToolDockMetrics.VerticalBleedTop;
        float bleedBottom = Orientation == ToolDockOrientation.Horizontal ? ToolDockMetrics.HorizontalBleedBottom : ToolDockMetrics.VerticalBleedBottom;
        float surfW = _barSize.Width + bleedLeft + bleedRight;
        float surfH = _barSize.Height + bleedTop + bleedBottom;

        var surface = new DrawingSurface(PaintSurface)
        {
            Ref = _surfaceRef,
            Width = surfW,
            Height = surfH,
            ClipToBounds = false,
            Class = "absolute block pointer-events-none",
            Style = FormattableString.Invariant($"left: {-bleedLeft:0.##}px; top: {-bleedTop:0.##}px; width: {surfW:0.##}px; height: {surfH:0.##}px;"),
        };

        var rootChildren = new NodeList(_slots.Count + 2);
        rootChildren.Add(surface);

        string? selVal = EffectiveSelectedValue();
        EnsureValidTabStop();

        for (int i = 0; i < _slots.Count; i++)
        {
            int slotIndex = i;
            var slotState = _slots[i];
            Rect slotRect = ToolDockGeometry.SlotRect(i, Orientation);
            bool isSelected = i == _selectedSlotIndex;
            bool isTrayOpen = _openGroupIndex == i && slotState.Item.IsGroup;

            var btn = new UIButton
            {
                Ref = _slotRefs[i],
                Disabled = slotState.Item.Disabled,
                Class = "absolute bg-transparent p-0 border-0 outline-none select-none " +
                        (slotState.Item.Disabled ? "cursor-default" : "cursor-pointer"),
                Style = FormattableString.Invariant(
                    $"left: {slotRect.Left:0.##}px; top: {slotRect.Top:0.##}px; width: {slotRect.Width:0.##}px; height: {slotRect.Height:0.##}px; z-index: 2;"),
                OnPointerEnter = e => OnSlotPointerEnter(slotIndex, e),
                OnPointerLeave = e => OnSlotPointerLeave(slotIndex, e),
                OnPointerDown = e => OnSlotPointerDown(slotIndex, e),
                OnPointerMove = e => OnSlotPointerMove(slotIndex, e),
                OnPointerUp = e => OnSlotPointerUp(slotIndex, e),
                OnPointerCancel = e => OnSlotPointerCancel(slotIndex, e),
                OnClick = e => OnSlotClick(slotIndex, e),
                OnFocus = e => OnSlotFocus(slotIndex, e),
                OnBlur = _ => OnControlBlur(),
                OnKeyDown = e => OnSlotKeyDown(slotIndex, e),
            };
            btn.Attributes["type"] = "button";
            btn.Attributes["data-slot"] = "arc-tool-dock-slot";
            btn.Attributes["data-slot-index"] = i.ToString(CultureInfo.InvariantCulture);
            btn.Attributes["data-value"] = slotState.Item.Value;
            btn.Attributes["aria-label"] = BuildSlotAccessibleName(slotState.Item, selVal, isSelected);
            btn.Attributes["tabindex"] = i == _tabStopSlotIndex ? "0" : "-1";
            if (slotState.Item.IsGroup)
            {
                btn.Attributes["aria-expanded"] = isTrayOpen ? "true" : "false";
            }
            else
            {
                btn.Attributes["aria-pressed"] = isSelected ? "true" : "false";
            }
            rootChildren.Add(btn);
        }

        // Tray hit-target container (imperatively positioned and shown/hidden on OpenTray/CloseTray -> ZERO DOM rebuilds!)
        var trayButtons = new NodeList(maxMembers);
        for (int m = 0; m < maxMembers; m++)
        {
            int memberIdx = m;
            var mBtn = new UIButton
            {
                Ref = _memberRefs[m],
                Class = "absolute bg-transparent p-0 border-0 outline-none select-none cursor-pointer",
                Style = "display: none; left: 0px; top: 0px; width: 36px; height: 36px;",
                OnPointerEnter = e => OnMemberPointerEnter(memberIdx, e),
                OnPointerLeave = e => OnMemberPointerLeave(memberIdx, e),
                OnPointerDown = e => OnMemberPointerDown(memberIdx, e),
                OnPointerUp = e => OnMemberPointerUp(memberIdx, e),
                OnPointerCancel = e => OnMemberPointerCancel(memberIdx, e),
                OnClick = e => OnMemberClick(memberIdx, e),
                OnFocus = e => OnMemberFocus(memberIdx, e),
                OnBlur = _ => OnControlBlur(),
                OnKeyDown = e => OnMemberKeyDown(memberIdx, e),
            };
            mBtn.Attributes["type"] = "button";
            mBtn.Attributes["data-slot"] = "arc-tool-dock-member";
            mBtn.Attributes["data-member-index"] = m.ToString(CultureInfo.InvariantCulture);
            mBtn.Attributes["tabindex"] = "-1";
            trayButtons.Add(mBtn);
        }

        var trayContainer = new Div
        {
            Ref = _trayRef,
            Class = "absolute",
            Style = _openGroupIndex >= 0
                ? FormattableString.Invariant(
                    $"display: block; left: {_trayPlacement.Left:0.##}px; top: {_trayPlacement.Top:0.##}px; width: {_trayPlacement.Width:0.##}px; height: {_trayPlacement.Height:0.##}px; z-index: 3; pointer-events: auto;")
                : "display: none; left: 0px; top: 0px; width: 0px; height: 0px; z-index: 3; pointer-events: none;",
            Children = trayButtons,
        };
        trayContainer.Attributes["data-slot"] = "arc-tool-dock-tray";
        trayContainer.Attributes["role"] = "group";
        rootChildren.Add(trayContainer);

        var root = new Div
        {
            Ref = _rootRef,
            Class = "relative inline-block select-none",
            Style = FormattableString.Invariant($"width: {_barSize.Width:0.##}px; height: {_barSize.Height:0.##}px;"),
            Children = rootChildren,
        };
        root.Attributes["role"] = "toolbar";
        root.Attributes["aria-label"] = Label;
        root.Attributes["data-open"] = _openGroupIndex >= 0 ? "true" : "false";
        root.Attributes["data-orientation"] = Orientation == ToolDockOrientation.Vertical ? "vertical" : "horizontal";
        if (selVal is not null)
        {
            root.Attributes["data-selected"] = selVal;
        }

        if (HasActiveMotion())
        {
            EnsureAnimationLoop();
        }
        InvalidateSurface();

        return ArcSpecialParts.Style(root, "arc-tool-dock", "relative inline-block", Class, Rest);
    }

    // ---- Source & selection synchronization ---------------------------------------------------------------------

    private bool SyncSlotsFromSource(IReadOnlyList<ToolDockItem> source, ArcMotionLevel motion)
    {
        bool animate = _initialized && motion != ArcMotionLevel.Off;

        if (_slots.Count == source.Count && source.Count > 0)
        {
            // Check whether source contains the exact same set of item Values (preserving drag-reordered sequence!).
            var byValue = new Dictionary<string, ToolDockItem>(source.Count, StringComparer.Ordinal);
            bool allUnique = true;
            for (int i = 0; i < source.Count; i++)
            {
                if (!byValue.TryAdd(source[i].Value, source[i]))
                {
                    allUnique = false;
                    break;
                }
            }

            if (allUnique)
            {
                bool sameSet = true;
                for (int i = 0; i < _slots.Count; i++)
                {
                    if (!byValue.ContainsKey(_slots[i].Item.Value))
                    {
                        sameSet = false;
                        break;
                    }
                }

                if (sameSet)
                {
                    string? selVal = EffectiveSelectedValue();
                    bool anyAnimated = false;
                    for (int i = 0; i < _slots.Count; i++)
                    {
                        var st = _slots[i];
                        var fresh = byValue[st.Item.Value];
                        st.Item = fresh;
                        var shown = ResolveShownItem(fresh, selVal);
                        anyAnimated |= st.Glyph.Show(shown.Glyph ?? fresh.Glyph ?? ArcIcons.Sparkles, animate, motion);
                        anyAnimated |= st.Badge.SetCount(fresh.Badge, animate, motion);
                    }
                    if (anyAnimated) EnsureAnimationLoop();
                    return false;
                }
            }
        }

        // Full rebuild of slot runtime states
        _slots.Clear();
        string? curSel = EffectiveSelectedValue();
        for (int i = 0; i < source.Count; i++)
        {
            var item = source[i];
            var st = new ToolDockSlotState(item);
            var shown = ResolveShownItem(item, curSel);
            st.Glyph.Show(shown.Glyph ?? item.Glyph ?? ArcIcons.Sparkles, animate: false, motion);
            st.Badge.SetCount(item.Badge, animate: false, motion);
            _slots.Add(st);
        }
        _openGroupIndex = -1;
        _trayVisualActive = false;
        _tabDepth.Jump(0.0);
        return true;
    }

    private void SyncSelectionVisuals(string? selectedVal, bool animate, ArcMotionLevel motion)
    {
        int oldIndex = _selectedSlotIndex;
        double oldTintPos = _hasSelection && oldIndex >= 0 && oldIndex < _slots.Count
            ? _tintAlong.Value + _slots[oldIndex].Offset.Value
            : double.NaN;
        double oldTintVel = _tintAlong.IsAnimating ? _tintAlong.Velocity : 0.0;

        int newIndex = FindSelectedSlot(selectedVal);
        _selectedSlotIndex = newIndex;
        _hasSelection = newIndex >= 0;

        bool allowAnim = animate && motion != ArcMotionLevel.Off;
        bool full = motion == ArcMotionLevel.Full;
        double colorDur = full ? ToolDockMetrics.ColorTransitionSeconds : ToolDockMetrics.ReducedColorTransitionSeconds;

        for (int i = 0; i < _slots.Count; i++)
        {
            var st = _slots[i];
            bool isSel = i == newIndex;
            var shown = ResolveShownItem(st.Item, selectedVal);
            st.Glyph.Show(shown.Glyph ?? st.Item.Glyph ?? ArcIcons.Sparkles, allowAnim, motion);

            double targetSel = isSel ? 1.0 : 0.0;
            if (allowAnim)
            {
                st.SelectedMix.TweenTo(targetSel, colorDur, ToolDockEase.Standard);
            }
            else
            {
                st.SelectedMix.Jump(targetSel);
            }
        }

        if (_hasSelection)
        {
            double targetAlong = SlotAlong(newIndex);
            if (allowAnim && full && oldIndex >= 0 && oldIndex != newIndex && !double.IsNaN(oldTintPos))
            {
                double startAlong = oldTintPos - _slots[newIndex].Offset.Value;
                _tintAlong.Jump(startAlong);
                _tintAlong.SpringTo(targetAlong, ToolDockMetrics.TintSpring, 0.0, oldTintVel);
            }
            else
            {
                _tintAlong.Jump(targetAlong);
            }
        }

        // Sync tray member selected highlights if tray is open
        for (int i = 0; i < _trayMembers.Count; i++)
        {
            _trayMembers[i].IsSelected = selectedVal is not null
                && string.Equals(_trayMembers[i].Member.Value, selectedVal, StringComparison.Ordinal);
        }

        if (_focusedSlotIndex < 0 && newIndex >= 0)
        {
            _tabStopSlotIndex = newIndex;
        }

        SyncDomImperative();
        EnsureAnimationLoop();
        InvalidateSurface();
    }

    private string? EffectiveSelectedValue() => SelectedValue ?? _internalSelectedValue;

    private ArcMotionLevel EffectiveMotion(ArcMotionLevel? fallback = null)
        => MotionLevel ?? fallback ?? ArcThemeManager.Peek().MotionLevel;

    private ToolDockItem ResolveShownItem(ToolDockItem item, string? selectedVal)
    {
        if (!item.IsGroup) return item;
        if (selectedVal is not null)
        {
            for (int i = 0; i < item.Members.Count; i++)
            {
                if (string.Equals(item.Members[i].Value, selectedVal, StringComparison.Ordinal))
                {
                    _groupLastMember[item.Value] = selectedVal;
                    return item.Members[i];
                }
            }
        }
        if (_groupLastMember.TryGetValue(item.Value, out string? lastVal))
        {
            for (int i = 0; i < item.Members.Count; i++)
            {
                if (string.Equals(item.Members[i].Value, lastVal, StringComparison.Ordinal))
                {
                    return item.Members[i];
                }
            }
        }
        return item.Members[0];
    }

    private int FindSelectedSlot(string? selectedVal)
    {
        if (selectedVal is null) return -1;
        for (int i = 0; i < _slots.Count; i++)
        {
            var item = _slots[i].Item;
            if (string.Equals(item.Value, selectedVal, StringComparison.Ordinal)) return i;
            if (item.IsGroup)
            {
                for (int m = 0; m < item.Members.Count; m++)
                {
                    if (string.Equals(item.Members[m].Value, selectedVal, StringComparison.Ordinal)) return i;
                }
            }
        }
        return -1;
    }

    private static double SlotAlong(int index) => ToolDockMetrics.BarPadding + index * ToolDockGeometry.SlotPitch;

    private static double LayoutCenter(int index) => SlotAlong(index) + ToolDockMetrics.SlotSize * 0.5;

    // ---- Slot & Member Selection Actions ------------------------------------------------------------------------

    private void ChooseSlot(int slotIndex, bool keyboard)
    {
        if ((uint)slotIndex >= (uint)_slots.Count) return;
        var item = _slots[slotIndex].Item;
        if (item.Disabled) return;

        if (item.IsGroup)
        {
            bool wasOpen = _openGroupIndex == slotIndex;
            var shown = ResolveShownItem(item, EffectiveSelectedValue());
            SelectItem(shown, item);
            if (wasOpen)
            {
                CloseTray();
            }
            else
            {
                OpenTray(slotIndex, focusMember: false);
            }
            return;
        }

        CloseTray();
        SelectItem(item, null);
    }

    private void ChooseMember(int memberIndex, bool keyboard)
    {
        if ((uint)memberIndex >= (uint)_trayMembers.Count || _openGroupIndex < 0 || _openGroupIndex >= _slots.Count)
        {
            return;
        }
        var member = _trayMembers[memberIndex].Member;
        if (member.Disabled) return;

        int groupIdx = _openGroupIndex;
        var group = _slots[groupIdx].Item;
        SelectItem(member, group);
        CloseTray();

        if (keyboard && (uint)groupIdx < (uint)_slotRefs.Length && _slotRefs[groupIdx].Current is { } grpEl)
        {
            Root?.FocusManager.Focus(grpEl, FocusOrigin.Keyboard);
        }
    }

    private void SelectItem(ToolDockItem chosen, ToolDockItem? group)
    {
        if (group is not null)
        {
            _groupLastMember[group.Value] = chosen.Value;
        }

        string? oldVal = EffectiveSelectedValue();
        string newVal = chosen.Value;
        bool changed = !string.Equals(oldVal, newVal, StringComparison.Ordinal);

        if (SelectedValue is null)
        {
            _internalSelectedValue = newVal;
        }
        else
        {
            // Keep internal mirror aligned immediately so hover/glyph/selection visuals respond cleanly even before parent re-renders.
            _internalSelectedValue = newVal;
            _lastPropSelectedValue = newVal;
        }

        SyncSelectionVisuals(newVal, animate: true, EffectiveMotion());

        if (changed)
        {
            OnSelectionChanged?.Invoke(oldVal, newVal);
        }
        OnSelect?.Invoke(chosen);
    }

    // ---- Slot Pointer Handling & Drag-to-Reorder ----------------------------------------------------------------

    private void OnSlotPointerEnter(int slotIndex, PointerEvent e)
    {
        if (e.PointerType == PointerType.Touch || (uint)slotIndex >= (uint)_slots.Count) return;
        var st = _slots[slotIndex];
        st.IsHovered = true;
        AnimateHover(ref st.Hover, 1.0);
        OnHoverChanged(LabelTargetKind.Slot, slotIndex, entered: true);
        EnsureAnimationLoop();
        InvalidateSurface();
    }

    private void OnSlotPointerLeave(int slotIndex, PointerEvent e)
    {
        if ((uint)slotIndex >= (uint)_slots.Count) return;
        var st = _slots[slotIndex];
        st.IsHovered = false;
        AnimateHover(ref st.Hover, 0.0);
        OnHoverChanged(LabelTargetKind.Slot, slotIndex, entered: false);
        EnsureAnimationLoop();
        InvalidateSurface();
    }

    private void OnSlotPointerDown(int slotIndex, PointerEvent e)
    {
        if ((uint)slotIndex >= (uint)_slots.Count) return;
        var st = _slots[slotIndex];
        if (st.Item.Disabled) return;
        if (e.PointerType == PointerType.Mouse && e.Button != PointerButtons.Left) return;

        _pressPointerId = e.PointerId;
        _pressedSlot = st;
        _pressStartClient = e.Position;
        _isDragging = false;
        st.IsPressed = true;

        if (_slotRefs[slotIndex].Current is { } el)
        {
            el.SetPointerCapture(e.PointerId);
            if (e.PointerType != PointerType.Touch)
            {
                _showFocusRing = false;
                Root?.FocusManager.Focus(el, FocusOrigin.Pointer);
            }
        }

        if (EffectiveMotion() == ArcMotionLevel.Full)
        {
            st.Press.TweenTo(ToolDockMetrics.PressScale, ToolDockMetrics.PressDurationSeconds, ToolDockEase.EaseOut);
        }
        else
        {
            st.Press.Jump(1.0);
        }

        EnsureAnimationLoop();
        InvalidateSurface();
    }

    private void OnSlotPointerMove(int slotIndex, PointerEvent e)
    {
        if (_pressPointerId != e.PointerId || _pressedSlot is null) return;
        if (!CanReorder) return;

        double delta = Orientation == ToolDockOrientation.Horizontal
            ? e.Position.X - _pressStartClient.X
            : e.Position.Y - _pressStartClient.Y;

        int currentIdx = _slots.IndexOf(_pressedSlot);
        if (currentIdx < 0) return;

        if (!_isDragging && Math.Abs(delta) >= ToolDockMetrics.DragThreshold)
        {
            _isDragging = true;
            _dragStartLayoutAlong = SlotAlong(currentIdx);
            CloseTray();
            CoolLabel(null);
            _pressedSlot.IsDragged = true;
            if (EffectiveMotion() == ArcMotionLevel.Full)
            {
                _pressedSlot.Lift.SpringTo(ToolDockMetrics.LiftScale, ToolDockMetrics.SmoothSpring);
            }
            else
            {
                _pressedSlot.Lift.Jump(1.0);
            }
        }

        if (!_isDragging) return;

        double left = _dragStartLayoutAlong + delta;
        double slotSize = ToolDockMetrics.SlotSize;

        while (currentIdx < _slots.Count - 1 && left + slotSize > LayoutCenter(currentIdx + 1))
        {
            SwapSlots(currentIdx, currentIdx + 1, draggedSlot: _pressedSlot);
            currentIdx++;
        }
        while (currentIdx > 0 && left < LayoutCenter(currentIdx - 1))
        {
            SwapSlots(currentIdx, currentIdx - 1, draggedSlot: _pressedSlot);
            currentIdx--;
        }

        _pressedSlot.Offset.Jump(left - SlotAlong(currentIdx));
        EnsureAnimationLoop();
        InvalidateSurface();
    }

    private void OnSlotPointerUp(int slotIndex, PointerEvent e)
    {
        if (_pressPointerId != e.PointerId || _pressedSlot is null) return;

        var st = _pressedSlot;
        int currentIdx = _slots.IndexOf(st);
        bool wasDragging = _isDragging;

        ReleaseSlotPointer(slotIndex, e.PointerId);

        if (wasDragging)
        {
            FinishSlotDrag(st);
            return;
        }

        EndSlotPress(st, animate: true);

        bool inside = true;
        if (currentIdx >= 0 && (uint)currentIdx < (uint)_slotRefs.Length && _slotRefs[currentIdx].Current is { } el)
        {
            var rect = el.GetBoundingClientRect();
            if (rect.Width > 0 && rect.Height > 0)
            {
                inside = rect.Contains(e.Position);
            }
        }

        if (inside && currentIdx >= 0 && !st.Item.Disabled)
        {
            e.StopPropagation();
            CoolLabel(e.PointerType == PointerType.Touch ? null : st.Item);
            ChooseSlot(currentIdx, keyboard: false);
        }
    }

    private void OnSlotPointerCancel(int slotIndex, PointerEvent e)
    {
        if (_pressPointerId != e.PointerId || _pressedSlot is null) return;
        var st = _pressedSlot;
        bool wasDragging = _isDragging;
        ReleaseSlotPointer(slotIndex, e.PointerId);
        if (wasDragging)
        {
            FinishSlotDrag(st);
        }
        else
        {
            EndSlotPress(st, animate: true);
        }
    }

    private void OnSlotClick(int slotIndex, PointerEvent e)
    {
        // Only handle synthetic/assistive clicks here; real pointer clicks are handled in OnSlotPointerUp.
        if (!e.IsSynthetic || (uint)slotIndex >= (uint)_slots.Count) return;
        ChooseSlot(slotIndex, keyboard: false);
    }

    private void ReleaseSlotPointer(int fallbackIndex, long pointerId)
    {
        if ((uint)fallbackIndex < (uint)_slotRefs.Length && _slotRefs[fallbackIndex].Current is { } el && el.HasPointerCapture(pointerId))
        {
            el.ReleasePointerCapture(pointerId);
        }
        else
        {
            for (int i = 0; i < _slotRefs.Length; i++)
            {
                if (_slotRefs[i].Current is { } other && other.HasPointerCapture(pointerId))
                {
                    other.ReleasePointerCapture(pointerId);
                    break;
                }
            }
        }
        _pressPointerId = -1;
        _pressedSlot = null;
        _isDragging = false;
    }

    private void FinishSlotDrag(ToolDockSlotState st)
    {
        st.IsDragged = false;
        EndSlotPress(st, animate: true);
        if (EffectiveMotion() == ArcMotionLevel.Full)
        {
            st.Lift.SpringTo(1.0, ToolDockMetrics.SmoothSpring);
            st.Offset.SpringTo(0.0, ToolDockMetrics.SmoothSpring);
        }
        else
        {
            st.Lift.Jump(1.0);
            st.Offset.Jump(0.0);
        }
        EnsureAnimationLoop();
        InvalidateSurface();
    }

    private void EndSlotPress(ToolDockSlotState st, bool animate)
    {
        st.IsPressed = false;
        if (animate && EffectiveMotion() == ArcMotionLevel.Full)
        {
            st.Press.SpringTo(1.0, ToolDockMetrics.ReleaseSpring);
        }
        else
        {
            st.Press.Jump(1.0);
        }
        EnsureAnimationLoop();
        InvalidateSurface();
    }

    private void SwapSlots(int fromIndex, int toIndex, ToolDockSlotState? draggedSlot)
    {
        if (fromIndex == toIndex || (uint)fromIndex >= (uint)_slots.Count || (uint)toIndex >= (uint)_slots.Count)
        {
            return;
        }

        var moving = _slots[fromIndex];
        var other = _slots[toIndex];

        double movingOldVisual = SlotAlong(fromIndex) + moving.Offset.Value;
        double otherOldVisual = SlotAlong(toIndex) + other.Offset.Value;

        (_slots[fromIndex], _slots[toIndex]) = (_slots[toIndex], _slots[fromIndex]);

        bool full = EffectiveMotion() == ArcMotionLevel.Full;

        // FLIP-spring the displaced neighbor from its previous visual coordinate
        double otherDelta = otherOldVisual - SlotAlong(fromIndex);
        if (full && Math.Abs(otherDelta) > 0.5)
        {
            other.Offset.Jump(otherDelta);
            other.Offset.SpringTo(0.0, ToolDockMetrics.SmoothSpring);
        }
        else
        {
            other.Offset.Jump(0.0);
        }

        // If keyboard-triggered (not pointer-dragged), FLIP-spring the moved slot too!
        if (!ReferenceEquals(moving, draggedSlot))
        {
            double movingDelta = movingOldVisual - SlotAlong(toIndex);
            if (full && Math.Abs(movingDelta) > 0.5)
            {
                moving.Offset.Jump(movingDelta);
                moving.Offset.SpringTo(0.0, ToolDockMetrics.SmoothSpring);
            }
            else
            {
                moving.Offset.Jump(0.0);
            }
        }

        // Update indices that track slot positions
        if (_selectedSlotIndex == fromIndex)
        {
            _selectedSlotIndex = toIndex;
            _tintAlong.Jump(SlotAlong(toIndex));
        }
        else if (_selectedSlotIndex == toIndex)
        {
            _selectedSlotIndex = fromIndex;
            _tintAlong.Jump(SlotAlong(fromIndex));
        }

        if (_tabStopSlotIndex == fromIndex) _tabStopSlotIndex = toIndex;
        else if (_tabStopSlotIndex == toIndex) _tabStopSlotIndex = fromIndex;

        if (_focusedSlotIndex == fromIndex) _focusedSlotIndex = toIndex;
        else if (_focusedSlotIndex == toIndex) _focusedSlotIndex = fromIndex;

        if (_labelTargetKind == LabelTargetKind.Slot)
        {
            if (_labelTargetIndex == fromIndex) _labelTargetIndex = toIndex;
            else if (_labelTargetIndex == toIndex) _labelTargetIndex = fromIndex;
        }

        SyncDomImperative();

        // Update floating label position if currently showing a slot
        if (_label.IsShown && _labelTargetKind == LabelTargetKind.Slot)
        {
            ShowLabelFor(LabelTargetKind.Slot, _labelTargetIndex);
        }

        OnReorder?.Invoke(fromIndex, toIndex);
        OnReordered?.Invoke(moving.Item, fromIndex, toIndex);
    }

    // ---- Tray Member Pointer Handling ---------------------------------------------------------------------------

    private void OnMemberPointerEnter(int memberIdx, PointerEvent e)
    {
        if (e.PointerType == PointerType.Touch || (uint)memberIdx >= (uint)_trayMembers.Count) return;
        var m = _trayMembers[memberIdx];
        m.IsHovered = true;
        AnimateHover(ref m.Hover, 1.0);
        OnHoverChanged(LabelTargetKind.Member, memberIdx, entered: true);
        EnsureAnimationLoop();
        InvalidateSurface();
    }

    private void OnMemberPointerLeave(int memberIdx, PointerEvent e)
    {
        if ((uint)memberIdx >= (uint)_trayMembers.Count) return;
        var m = _trayMembers[memberIdx];
        m.IsHovered = false;
        AnimateHover(ref m.Hover, 0.0);
        OnHoverChanged(LabelTargetKind.Member, memberIdx, entered: false);
        EnsureAnimationLoop();
        InvalidateSurface();
    }

    private void OnMemberPointerDown(int memberIdx, PointerEvent e)
    {
        if ((uint)memberIdx >= (uint)_trayMembers.Count) return;
        var m = _trayMembers[memberIdx];
        if (m.Member.Disabled) return;
        if (e.PointerType == PointerType.Mouse && e.Button != PointerButtons.Left) return;

        e.StopPropagation();
        _memberPressPointerId = e.PointerId;
        _pressedMemberIndex = memberIdx;
        m.IsPressed = true;
        if (EffectiveMotion() == ArcMotionLevel.Full)
        {
            m.Press.TweenTo(ToolDockMetrics.MemberPressScale, ToolDockMetrics.ColorTransitionSeconds, ToolDockEase.Standard);
        }
        else
        {
            m.Press.Jump(1.0);
        }
        if ((uint)memberIdx < (uint)_memberRefs.Length && _memberRefs[memberIdx].Current is { } el)
        {
            el.SetPointerCapture(e.PointerId);
        }
        EnsureAnimationLoop();
        InvalidateSurface();
    }

    private void OnMemberPointerUp(int memberIdx, PointerEvent e)
    {
        if (_memberPressPointerId != e.PointerId || _pressedMemberIndex != memberIdx) return;
        ReleaseMemberPointer(memberIdx, e.PointerId);

        if ((uint)memberIdx >= (uint)_trayMembers.Count) return;
        var m = _trayMembers[memberIdx];
        m.IsPressed = false;
        m.Press.TweenTo(1.0, ToolDockMetrics.ColorTransitionSeconds, ToolDockEase.Standard);

        bool inside = true;
        if ((uint)memberIdx < (uint)_memberRefs.Length && _memberRefs[memberIdx].Current is { } el)
        {
            var rect = el.GetBoundingClientRect();
            if (rect.Width > 0 && rect.Height > 0)
            {
                inside = rect.Contains(e.Position);
            }
        }
        if (inside && !m.Member.Disabled)
        {
            e.StopPropagation();
            CoolLabel(null);
            ChooseMember(memberIdx, keyboard: false);
        }
        EnsureAnimationLoop();
        InvalidateSurface();
    }

    private void OnMemberPointerCancel(int memberIdx, PointerEvent e)
    {
        if (_memberPressPointerId != e.PointerId) return;
        ReleaseMemberPointer(memberIdx, e.PointerId);
        if ((uint)memberIdx < (uint)_trayMembers.Count)
        {
            _trayMembers[memberIdx].IsPressed = false;
            _trayMembers[memberIdx].Press.Jump(1.0);
        }
        InvalidateSurface();
    }

    private void OnMemberClick(int memberIdx, PointerEvent e)
    {
        if (!e.IsSynthetic || (uint)memberIdx >= (uint)_trayMembers.Count) return;
        ChooseMember(memberIdx, keyboard: false);
    }

    private void ReleaseMemberPointer(int memberIdx, long pointerId)
    {
        if ((uint)memberIdx < (uint)_memberRefs.Length && _memberRefs[memberIdx].Current is { } el && el.HasPointerCapture(pointerId))
        {
            el.ReleasePointerCapture(pointerId);
        }
        _memberPressPointerId = -1;
        _pressedMemberIndex = -1;
    }

    // ---- Keyboard Navigation & Focus ----------------------------------------------------------------------------

    private void OnSlotFocus(int slotIndex, FocusEvent e)
    {
        _focusedSlotIndex = slotIndex;
        _focusedMemberIndex = -1;
        _tabStopSlotIndex = slotIndex;
        _showFocusRing = e.Origin == FocusOrigin.Keyboard;
        SyncDomImperative();

        if (e.Origin == FocusOrigin.Keyboard)
        {
            OnKeyboardTarget(LabelTargetKind.Slot, slotIndex);
        }
        InvalidateSurface();
    }

    private void OnMemberFocus(int memberIdx, FocusEvent e)
    {
        _focusedMemberIndex = memberIdx;
        _focusedSlotIndex = -1;
        _showFocusRing = e.Origin == FocusOrigin.Keyboard;
        SyncDomImperative();

        if (e.Origin == FocusOrigin.Keyboard)
        {
            OnKeyboardTarget(LabelTargetKind.Member, memberIdx);
        }
        InvalidateSurface();
    }

    private void OnControlBlur()
    {
        // Defer check until focus settles (may have moved to another slot or tray member).
        var prevFocusKind = _focusKind;
        var prevFocusIdx = _focusIndex;
        _focusedSlotIndex = -1;
        _focusedMemberIndex = -1;
        _showFocusRing = false;
        InvalidateSurface();

        if (prevFocusKind != LabelTargetKind.None)
        {
            _focusKind = LabelTargetKind.None;
            _focusIndex = -1;
            if (_hoverKind == LabelTargetKind.None)
            {
                StopTimer(ref _labelShowTimer);
                StartTimer(ref _labelHideTimer, ToolDockMetrics.FocusLeaveDelay, OnLabelHideTimer);
            }
        }
        _ = prevFocusIdx;
    }

    private void OnSlotKeyDown(int slotIndex, KeyEvent e)
    {
        if ((uint)slotIndex >= (uint)_slots.Count) return;
        bool alt = (e.Modifiers & KeyModifiers.Alt) != 0;
        bool noMods = e.Modifiers == KeyModifiers.None;

        string prevKey = Orientation == ToolDockOrientation.Horizontal ? "ArrowLeft" : "ArrowUp";
        string nextKey = Orientation == ToolDockOrientation.Horizontal ? "ArrowRight" : "ArrowDown";
        string openKey = Orientation == ToolDockOrientation.Horizontal ? "ArrowUp" : "ArrowRight";

        if (alt && (string.Equals(e.Key, prevKey, StringComparison.Ordinal) || string.Equals(e.Key, nextKey, StringComparison.Ordinal)))
        {
            if (CanReorder)
            {
                e.PreventDefault();
                int dir = string.Equals(e.Key, nextKey, StringComparison.Ordinal) ? 1 : -1;
                int target = slotIndex + dir;
                if (target >= 0 && target < _slots.Count)
                {
                    CloseTray();
                    SwapSlots(slotIndex, target, draggedSlot: null);
                    FocusSlot(target);
                    EnsureAnimationLoop();
                    InvalidateSurface();
                }
            }
            return;
        }

        if (string.Equals(e.Key, prevKey, StringComparison.Ordinal))
        {
            e.PreventDefault();
            int next = StepEnabledSlot(slotIndex, -1);
            if (next >= 0) FocusSlot(next);
            return;
        }
        if (string.Equals(e.Key, nextKey, StringComparison.Ordinal))
        {
            e.PreventDefault();
            int next = StepEnabledSlot(slotIndex, 1);
            if (next >= 0) FocusSlot(next);
            return;
        }
        if (string.Equals(e.Key, "Home", StringComparison.Ordinal))
        {
            e.PreventDefault();
            int first = FirstEnabledSlot();
            if (first >= 0) FocusSlot(first);
            return;
        }
        if (string.Equals(e.Key, "End", StringComparison.Ordinal))
        {
            e.PreventDefault();
            int last = LastEnabledSlot();
            if (last >= 0) FocusSlot(last);
            return;
        }
        if (noMods && (string.Equals(e.Key, "Enter", StringComparison.Ordinal) || string.Equals(e.Key, " ", StringComparison.Ordinal)))
        {
            e.PreventDefault();
            ChooseSlot(slotIndex, keyboard: true);
            return;
        }
        if (string.Equals(e.Key, openKey, StringComparison.Ordinal) && _slots[slotIndex].Item.IsGroup)
        {
            e.PreventDefault();
            OpenTray(slotIndex, focusMember: true);
            return;
        }
        if (string.Equals(e.Key, "Escape", StringComparison.Ordinal) && _openGroupIndex >= 0)
        {
            e.PreventDefault();
            int grp = _openGroupIndex;
            CloseTray();
            FocusSlot(grp);
        }
    }

    private void OnMemberKeyDown(int memberIdx, KeyEvent e)
    {
        if (_openGroupIndex < 0 || _trayMembers.Count == 0) return;
        string prevKey = Orientation == ToolDockOrientation.Horizontal ? "ArrowLeft" : "ArrowUp";
        string nextKey = Orientation == ToolDockOrientation.Horizontal ? "ArrowRight" : "ArrowDown";
        string closeKey = Orientation == ToolDockOrientation.Horizontal ? "ArrowDown" : "ArrowLeft";

        if (string.Equals(e.Key, prevKey, StringComparison.Ordinal) || string.Equals(e.Key, nextKey, StringComparison.Ordinal))
        {
            e.PreventDefault();
            int dir = string.Equals(e.Key, nextKey, StringComparison.Ordinal) ? 1 : -1;
            int next = StepEnabledMember(memberIdx, dir);
            if (next >= 0) FocusMemberButton(next);
            return;
        }
        if (string.Equals(e.Key, "Home", StringComparison.Ordinal))
        {
            e.PreventDefault();
            for (int i = 0; i < _trayMembers.Count; i++)
            {
                if (!_trayMembers[i].Member.Disabled) { FocusMemberButton(i); break; }
            }
            return;
        }
        if (string.Equals(e.Key, "End", StringComparison.Ordinal))
        {
            e.PreventDefault();
            for (int i = _trayMembers.Count - 1; i >= 0; i--)
            {
                if (!_trayMembers[i].Member.Disabled) { FocusMemberButton(i); break; }
            }
            return;
        }
        if (e.Modifiers == KeyModifiers.None && (string.Equals(e.Key, "Enter", StringComparison.Ordinal) || string.Equals(e.Key, " ", StringComparison.Ordinal)))
        {
            e.PreventDefault();
            ChooseMember(memberIdx, keyboard: true);
            return;
        }
        if (string.Equals(e.Key, closeKey, StringComparison.Ordinal) || string.Equals(e.Key, "Escape", StringComparison.Ordinal))
        {
            e.PreventDefault();
            int grp = _openGroupIndex;
            CloseTray();
            FocusSlot(grp);
            return;
        }
        if (string.Equals(e.Key, "Tab", StringComparison.Ordinal))
        {
            CloseTray();
        }
    }

    private void FocusSlot(int index)
    {
        if ((uint)index >= (uint)_slotRefs.Length) return;
        _tabStopSlotIndex = index;
        _focusedSlotIndex = index;
        _focusedMemberIndex = -1;
        _showFocusRing = true;
        SyncDomImperative();
        if (_slotRefs[index].Current is { } slotEl)
        {
            Root?.FocusManager.Focus(slotEl, FocusOrigin.Keyboard);
        }
        OnKeyboardTarget(LabelTargetKind.Slot, index);
        InvalidateSurface();
    }

    private void FocusTrayMember()
    {
        if (_openGroupIndex < 0 || _trayMembers.Count == 0) return;
        string? selVal = EffectiveSelectedValue();
        int target = 0;
        for (int i = 0; i < _trayMembers.Count; i++)
        {
            if (selVal is not null && string.Equals(_trayMembers[i].Member.Value, selVal, StringComparison.Ordinal))
            {
                target = i;
                break;
            }
        }
        FocusMemberButton(target);
    }

    private void FocusMemberButton(int index)
    {
        if ((uint)index >= (uint)_memberRefs.Length) return;
        _focusedMemberIndex = index;
        _focusedSlotIndex = -1;
        _showFocusRing = true;
        SyncDomImperative();
        if (_memberRefs[index].Current is { } memberEl)
        {
            Root?.FocusManager.Focus(memberEl, FocusOrigin.Keyboard);
        }
        OnKeyboardTarget(LabelTargetKind.Member, index);
        InvalidateSurface();
    }

    private int StepEnabledSlot(int from, int dir)
    {
        int count = _slots.Count;
        for (int i = 1; i <= count; i++)
        {
            int idx = ((from + dir * i) % count + count) % count;
            if (!_slots[idx].Item.Disabled) return idx;
        }
        return -1;
    }

    private int FirstEnabledSlot()
    {
        for (int i = 0; i < _slots.Count; i++)
        {
            if (!_slots[i].Item.Disabled) return i;
        }
        return -1;
    }

    private int LastEnabledSlot()
    {
        for (int i = _slots.Count - 1; i >= 0; i--)
        {
            if (!_slots[i].Item.Disabled) return i;
        }
        return -1;
    }

    private int StepEnabledMember(int from, int dir)
    {
        int count = _trayMembers.Count;
        for (int i = 1; i <= count; i++)
        {
            int idx = ((from + dir * i) % count + count) % count;
            if (!_trayMembers[idx].Member.Disabled) return idx;
        }
        return -1;
    }

    private void EnsureValidTabStop()
    {
        if ((uint)_tabStopSlotIndex < (uint)_slots.Count && !_slots[_tabStopSlotIndex].Item.Disabled)
        {
            return;
        }
        if (_selectedSlotIndex >= 0 && _selectedSlotIndex < _slots.Count && !_slots[_selectedSlotIndex].Item.Disabled)
        {
            _tabStopSlotIndex = _selectedSlotIndex;
            return;
        }
        int first = FirstEnabledSlot();
        _tabStopSlotIndex = first >= 0 ? first : 0;
    }

    // ---- Floating Label Timing & Warm Window (1:1 port of ToolDock.Label.cs) ------------------------------------

    private TimeSpan Now() => Root?.Clock?.Now ?? TimeSpan.Zero;

    private bool IsLabelWarm() => _label.IsShown || Now() < _warmUntil;

    private void OnHoverChanged(LabelTargetKind kind, int index, bool entered)
    {
        ToolDockItem? item = GetTargetItem(kind, index);
        if (entered)
        {
            if (ReferenceEquals(item, _suppressedItem) || _isDragging) return;
            _hoverKind = kind;
            _hoverIndex = index;
            StopTimer(ref _labelHideTimer);
            RequestLabel(kind, index, ToolDockMetrics.HoverDelay);
            return;
        }

        if (ReferenceEquals(item, _suppressedItem))
        {
            _suppressedItem = null;
        }
        if (_hoverKind != kind || _hoverIndex != index) return;

        _hoverKind = LabelTargetKind.None;
        _hoverIndex = -1;

        if (_label.IsShown)
        {
            _warmUntil = Now() + ToolDockMetrics.WarmWindow;
        }
        if (_focusKind != LabelTargetKind.None && CanLabel(_focusKind, _focusIndex))
        {
            ShowLabelFor(_focusKind, _focusIndex);
            return;
        }
        StartTimer(ref _labelHideTimer, ToolDockMetrics.LeaveDelay, OnLabelHideTimer);
    }

    private void OnKeyboardTarget(LabelTargetKind kind, int index)
    {
        _focusKind = kind;
        _focusIndex = index;
        StopTimer(ref _labelHideTimer);
        if (_hoverKind != LabelTargetKind.None && _label.IsShown)
        {
            // Mouse keeps the label where it is.
            return;
        }
        RequestLabel(kind, index, ToolDockMetrics.FocusDelay);
    }

    private void RequestLabel(LabelTargetKind kind, int index, TimeSpan coldDelay)
    {
        if (!CanLabel(kind, index))
        {
            if ((_labelTargetKind == kind && _labelTargetIndex == index) || _label.IsShown)
            {
                HideLabel();
            }
            return;
        }

        if (IsLabelWarm())
        {
            StopTimer(ref _labelShowTimer);
            ShowLabelFor(kind, index);
            return;
        }

        _labelTargetKind = kind;
        _labelTargetIndex = index;
        if (_labelShowTimer is not null)
        {
            // First delay counts from when pointer reached the dock, not each slot crossed.
            return;
        }
        StartTimer(ref _labelShowTimer, coldDelay, () =>
        {
            _labelShowTimer = null;
            var curKind = _hoverKind != LabelTargetKind.None ? _hoverKind : _focusKind;
            int curIdx = _hoverKind != LabelTargetKind.None ? _hoverIndex : _focusIndex;
            if (curKind != LabelTargetKind.None && CanLabel(curKind, curIdx))
            {
                ShowLabelFor(curKind, curIdx);
            }
        });
    }

    private bool CanLabel(LabelTargetKind kind, int index) => kind switch
    {
        LabelTargetKind.Slot => (uint)index < (uint)_slots.Count && _openGroupIndex != index && !_isDragging,
        LabelTargetKind.Member => _openGroupIndex >= 0 && (uint)index < (uint)_trayMembers.Count,
        _ => false,
    };

    private void ShowLabelFor(LabelTargetKind kind, int index)
    {
        if (!CanLabel(kind, index)) return;
        _labelTargetKind = kind;
        _labelTargetIndex = index;

        string text;
        string? shortcut;
        double anchorX;
        double anchorY;

        if (kind == LabelTargetKind.Member)
        {
            var member = _trayMembers[index].Member;
            text = DisplayNameOf(member);
            shortcut = member.Shortcut;
            Rect rect = ToolDockGeometry.MemberRect(_trayPlacement, index, Orientation);
            if (Orientation == ToolDockOrientation.Horizontal)
            {
                anchorX = rect.Center.X;
                anchorY = _trayPlacement.Top - ToolDockMetrics.LabelGap;
            }
            else
            {
                anchorX = _trayPlacement.Right + ToolDockMetrics.LabelGap;
                anchorY = rect.Center.Y;
            }
        }
        else
        {
            var item = _slots[index].Item;
            var shown = ResolveShownItem(item, EffectiveSelectedValue());
            text = item.IsGroup ? $"{DisplayNameOf(item)}: {DisplayNameOf(shown)}" : DisplayNameOf(item);
            shortcut = item.IsGroup ? shown.Shortcut : item.Shortcut;
            Rect rect = ToolDockGeometry.SlotRect(index, Orientation);
            if (Orientation == ToolDockOrientation.Horizontal)
            {
                anchorX = rect.Center.X;
                anchorY = -ToolDockMetrics.LabelGap;
            }
            else
            {
                anchorX = _barSize.Width + ToolDockMetrics.LabelGap;
                anchorY = rect.Center.Y;
            }
        }

        _label.ShowAt(text, shortcut, anchorX, anchorY, EffectiveMotion());
        EnsureAnimationLoop();
        InvalidateSurface();
    }

    private void HideLabel()
    {
        StopTimer(ref _labelShowTimer);
        _label.Hide(EffectiveMotion());
        EnsureAnimationLoop();
        InvalidateSurface();
    }

    private void OnLabelHideTimer()
    {
        if (_hoverKind != LabelTargetKind.None || _focusKind != LabelTargetKind.None)
        {
            return;
        }
        HideLabel();
        _labelTargetKind = LabelTargetKind.None;
        _labelTargetIndex = -1;
    }

    private void CoolLabel(ToolDockItem? clicked)
    {
        StopTimer(ref _labelShowTimer);
        StopTimer(ref _labelHideTimer);
        _warmUntil = TimeSpan.MinValue;
        _suppressedItem = clicked;
        _hoverKind = LabelTargetKind.None;
        _hoverIndex = -1;
        HideLabel();
    }

    private ToolDockItem? GetTargetItem(LabelTargetKind kind, int index) => kind switch
    {
        LabelTargetKind.Slot when (uint)index < (uint)_slots.Count => _slots[index].Item,
        LabelTargetKind.Member when (uint)index < (uint)_trayMembers.Count => _trayMembers[index].Member,
        _ => null,
    };

    private void StartTimer(ref IDisposable? timer, TimeSpan delay, Action callback)
    {
        StopTimer(ref timer);
        if (delay <= TimeSpan.Zero || Root?.Clock is null)
        {
            callback();
            return;
        }
        IDisposable? scheduled = null;
        scheduled = Root.Clock.Schedule(delay, () =>
        {
            callback();
        });
        timer = scheduled;
    }

    private static void StopTimer(ref IDisposable? timer)
    {
        timer?.Dispose();
        timer = null;
    }

    private void StopLabelTimers()
    {
        StopTimer(ref _labelShowTimer);
        StopTimer(ref _labelHideTimer);
    }

    // ---- Outside Click Dismissal --------------------------------------------------------------------------------

    private void SubscribeOutside()
    {
        if (_subscribedRoot is not null || Root is null) return;
        _subscribedRoot = Root;
        _subscribedRoot.Input.PreviewPointerDown += OnRootPreviewPointerDown;
    }

    private void UnsubscribeOutside()
    {
        if (_subscribedRoot is null) return;
        _subscribedRoot.Input.PreviewPointerDown -= OnRootPreviewPointerDown;
        _subscribedRoot = null;
    }

    private void OnRootPreviewPointerDown(PointerEvent e)
    {
        if (_openGroupIndex < 0 || !CloseOnOutsideClick) return;
        if (_rootRef.Current is not { } rootEl) return;

        // Check ancestor chain from hit target
        for (Element? cur = e.Target; cur is not null; cur = cur.Parent)
        {
            if (ReferenceEquals(cur, rootEl)) return;
        }
        // Also check bounding rects in case hit landed on bleed area
        if (rootEl.GetBoundingClientRect().Contains(e.Position)) return;
        if (_trayRef.Current is { } trayEl && trayEl.GetBoundingClientRect().Contains(e.Position)) return;

        CloseTray();
    }

    // ---- Imperative DOM Sync (ZERO DOM rebuilds!) ---------------------------------------------------------------

    private void SyncDomImperative()
    {
        string? selVal = EffectiveSelectedValue();
        EnsureValidTabStop();

        if (_rootRef.Current is { } rootEl)
        {
            rootEl.SetAttributeOverride("data-open", _openGroupIndex >= 0 ? "true" : "false");
            if (selVal is not null)
            {
                rootEl.SetAttributeOverride("data-selected", selVal);
            }
        }

        for (int i = 0; i < _slots.Count && i < _slotRefs.Length; i++)
        {
            if (_slotRefs[i].Current is not { } btn) continue;
            var item = _slots[i].Item;
            bool isSel = i == _selectedSlotIndex;
            bool isTrayOpen = _openGroupIndex == i && item.IsGroup;
            Rect r = ToolDockGeometry.SlotRect(i, Orientation);

            btn.SetStyleOverride("left", FormattableString.Invariant($"{r.Left:0.##}px"));
            btn.SetStyleOverride("top", FormattableString.Invariant($"{r.Top:0.##}px"));
            btn.SetAttributeOverride("data-slot-index", i.ToString(CultureInfo.InvariantCulture));
            btn.SetAttributeOverride("data-value", item.Value);
            btn.SetAttributeOverride("aria-label", BuildSlotAccessibleName(item, selVal, isSel));
            btn.SetAttributeOverride("tabindex", i == _tabStopSlotIndex ? "0" : "-1");
            if (item.IsGroup)
            {
                btn.SetAttributeOverride("aria-expanded", isTrayOpen ? "true" : "false");
            }
            else
            {
                btn.SetAttributeOverride("aria-pressed", isSel ? "true" : "false");
            }
        }

        if (_trayRef.Current is { } trayEl)
        {
            if (_openGroupIndex >= 0 && _openGroupIndex < _slots.Count)
            {
                var group = _slots[_openGroupIndex].Item;
                trayEl.SetStyleOverride("display", "block");
                trayEl.SetStyleOverride("left", FormattableString.Invariant($"{_trayPlacement.Left:0.##}px"));
                trayEl.SetStyleOverride("top", FormattableString.Invariant($"{_trayPlacement.Top:0.##}px"));
                trayEl.SetStyleOverride("width", FormattableString.Invariant($"{_trayPlacement.Width:0.##}px"));
                trayEl.SetStyleOverride("height", FormattableString.Invariant($"{_trayPlacement.Height:0.##}px"));
                trayEl.SetStyleOverride("pointer-events", "auto");
                trayEl.SetAttributeOverride("aria-label", DisplayNameOf(group));

                for (int m = 0; m < _memberRefs.Length; m++)
                {
                    if (_memberRefs[m].Current is not { } mBtn) continue;
                    if (m < _trayMembers.Count)
                    {
                        var ms = _trayMembers[m];
                        Rect mr = ToolDockGeometry.MemberRect(_trayPlacement, m, Orientation);
                        float localX = mr.Left - _trayPlacement.Left;
                        float localY = mr.Top - _trayPlacement.Top;
                        mBtn.SetStyleOverride("display", "block");
                        mBtn.SetStyleOverride("left", FormattableString.Invariant($"{localX:0.##}px"));
                        mBtn.SetStyleOverride("top", FormattableString.Invariant($"{localY:0.##}px"));
                        mBtn.SetStyleOverride("width", FormattableString.Invariant($"{mr.Width:0.##}px"));
                        mBtn.SetStyleOverride("height", FormattableString.Invariant($"{mr.Height:0.##}px"));
                        mBtn.SetAttributeOverride("data-value", ms.Member.Value);
                        mBtn.SetAttributeOverride("aria-label", BuildMemberAccessibleName(ms.Member));
                        mBtn.SetAttributeOverride("aria-pressed", ms.IsSelected ? "true" : "false");
                        mBtn.SetAttributeOverride("tabindex", _focusedMemberIndex == m || (_focusedMemberIndex < 0 && m == 0) ? "0" : "-1");
                    }
                    else
                    {
                        mBtn.SetStyleOverride("display", "none");
                        mBtn.SetAttributeOverride("tabindex", "-1");
                    }
                }
            }
            else
            {
                trayEl.SetStyleOverride("display", "none");
                trayEl.SetStyleOverride("pointer-events", "none");
                for (int m = 0; m < _memberRefs.Length; m++)
                {
                    if (_memberRefs[m].Current is { } mBtn)
                    {
                        mBtn.SetStyleOverride("display", "none");
                        mBtn.SetAttributeOverride("tabindex", "-1");
                    }
                }
            }
        }
    }

    // ---- Animation Loop (60fps via Root.Clock -> InvalidatePaint ONLY) ------------------------------------------

    private void AnimateHover(ref ToolDockChannel channel, double target)
    {
        ArcMotionLevel motion = EffectiveMotion();
        if (motion == ArcMotionLevel.Off)
        {
            channel.Jump(target);
        }
        else
        {
            double dur = motion == ArcMotionLevel.Full ? ToolDockMetrics.ColorTransitionSeconds : ToolDockMetrics.ReducedColorTransitionSeconds;
            channel.TweenTo(target, dur, ToolDockEase.Standard);
        }
    }

    private bool HasActiveMotion()
    {
        if (_tintAlong.IsAnimating || _tabPos.IsAnimating || _tabSpan.IsAnimating || _tabDepth.IsAnimating)
        {
            return true;
        }
        if (_label.AnchorX.IsAnimating || _label.AnchorY.IsAnimating || _label.Width.IsAnimating
            || _label.Presence.IsAnimating || _label.LayerA.Opacity.IsAnimating || _label.LayerB.Opacity.IsAnimating)
        {
            return true;
        }
        for (int i = 0; i < _slots.Count; i++)
        {
            var s = _slots[i];
            if (s.Press.IsAnimating || s.Lift.IsAnimating || s.Offset.IsAnimating
                || s.Hover.IsAnimating || s.SelectedMix.IsAnimating
                || s.Glyph.FrontOpacity.IsAnimating || s.Glyph.FrontMorph.IsAnimating
                || s.Glyph.BackOpacity.IsAnimating || s.Glyph.BackMorph.IsAnimating
                || s.Badge.IsVisible && (s.Badge.RollProgress < 0.999 || s.Badge.Opacity < 0.999 || s.Badge.Count == 0))
            {
                return true;
            }
        }
        for (int i = 0; i < _trayMembers.Count; i++)
        {
            var m = _trayMembers[i];
            if (m.EntryOpacity.IsAnimating || m.EntryScale.IsAnimating || m.EntryRise.IsAnimating
                || m.Hover.IsAnimating || m.Press.IsAnimating)
            {
                return true;
            }
        }
        return false;
    }

    private void EnsureAnimationLoop()
    {
        if (_animTimer is not null || Root?.Clock is null) return;
        _lastFrameTime = Root.Clock.Now;
        _clockInitialized = true;
        ScheduleNextFrame();
    }

    private void StopAnimationLoop()
    {
        _animTimer?.Dispose();
        _animTimer = null;
        _clockInitialized = false;
    }

    private void ScheduleNextFrame()
    {
        _animTimer = Root?.Clock?.Schedule(TimeSpan.FromMilliseconds(16), OnAnimationTick);
    }

    private void OnAnimationTick()
    {
        _animTimer = null;
        if (!IsMounted) return;

        TimeSpan now = Root?.Clock?.Now ?? _lastFrameTime + TimeSpan.FromMilliseconds(16);
        double dt = _clockInitialized ? (now - _lastFrameTime).TotalSeconds : 1.0 / 60.0;
        _lastFrameTime = now;
        _clockInitialized = true;
        dt = Math.Clamp(dt, 1.0 / 240.0, 0.05);

        bool active = false;
        active |= _tintAlong.Step(dt, 0.08, 0.4);
        active |= _tabPos.Step(dt, 0.08, 0.4);
        active |= _tabSpan.Step(dt, 0.08, 0.4);
        active |= _tabDepth.Step(dt, 0.08, 0.4);
        active |= _label.Step(dt);

        for (int i = 0; i < _slots.Count; i++)
        {
            active |= _slots[i].Step(dt);
        }
        for (int i = 0; i < _trayMembers.Count; i++)
        {
            active |= _trayMembers[i].Step(dt);
        }

        if (_openGroupIndex < 0 && !_tabDepth.IsAnimating && _tabDepth.Value <= 0.25)
        {
            _trayVisualActive = false;
        }

        InvalidateSurface();

        if (active)
        {
            ScheduleNextFrame();
        }
    }

    private void InvalidateSurface() => (_surfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();

    // ---- Surface Painting ---------------------------------------------------------------------------------------

    private void PaintSurface(DrawingSurfacePaintContext ctx)
    {
        var tokens = ArcThemeManager.PeekTokens();
        double cornerFactor = ArcThemeManager.Peek().CornerFactor ?? 1.0;

        float originX = Orientation == ToolDockOrientation.Horizontal ? ToolDockMetrics.HorizontalBleedSide : ToolDockMetrics.VerticalBleedLeft;
        float originY = Orientation == ToolDockOrientation.Horizontal ? ToolDockMetrics.HorizontalBleedTop : ToolDockMetrics.VerticalBleedTop;

        double fullTrayDepth = Orientation == ToolDockOrientation.Horizontal
            ? Math.Max(1.0, _trayPlacement.Height)
            : Math.Max(1.0, _trayPlacement.Width);
        double trayContentOpacity = _trayVisualActive
            ? Math.Clamp((_tabDepth.Value / fullTrayDepth - ToolDockMetrics.TrayContentFadeStart) / ToolDockMetrics.TrayContentFadeSpan, 0.0, 1.0)
            : 0.0;

        ToolDockPainter.Paint(
            ctx.DrawingContext,
            ctx.TextEngine,
            originX,
            originY,
            _barSize,
            Orientation,
            _slots,
            _selectedSlotIndex,
            _tintAlong.Value,
            _hasSelection,
            _tabPos.Value,
            _tabSpan.Value,
            _tabDepth.Value,
            _trayVisualActive,
            _trayPlacement,
            _trayMembers,
            trayContentOpacity,
            _focusedSlotIndex,
            _focusedMemberIndex,
            _showFocusRing,
            _label,
            _badgeDigits,
            EffectiveMotion(tokens.MotionLevel),
            tokens,
            cornerFactor);
    }

    // ---- Accessibility Name Formatting (matches ToolDockItem.AccessibleName) ------------------------------------

    private static string DisplayNameOf(ToolDockItem item)
        => !string.IsNullOrEmpty(item.Label) ? item.Label : item.Value;

    private string BuildSlotAccessibleName(ToolDockItem item, string? selectedVal, bool isSelected)
    {
        var shown = ResolveShownItem(item, selectedVal);
        var sb = new StringBuilder();
        if (item.IsGroup)
        {
            sb.Append(DisplayNameOf(item)).Append(": ").Append(DisplayNameOf(shown));
        }
        else
        {
            sb.Append(DisplayNameOf(item));
        }

        string? shortcut = item.IsGroup ? shown.Shortcut : item.Shortcut;
        if (!string.IsNullOrEmpty(shortcut))
        {
            sb.Append(", ").Append(shortcut);
        }
        if (item.Badge > 0)
        {
            sb.Append(", ").Append(item.Badge.ToString(CultureInfo.InvariantCulture));
        }
        if (item.IsGroup && isSelected)
        {
            sb.Append(", selected");
        }
        return sb.ToString();
    }

    private static string BuildMemberAccessibleName(ToolDockItem member)
        => !string.IsNullOrEmpty(member.Shortcut)
            ? $"{DisplayNameOf(member)}, {member.Shortcut}"
            : DisplayNameOf(member);
}
