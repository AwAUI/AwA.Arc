using System;
using System.Collections.Generic;
using System.Globalization;
using AwA.Arc.Motion;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Platform;
using AwAUI.UI;

namespace AwA.Arc;

/// <summary>
/// A pie / radial command menu arranging commands in a full circle or a sector around a central dead-zone hub.
/// 1:1 port of TKCode.Arc's <c>RadialMenu</c>: exact rounded annular sector geometry with constant-width parallel gaps,
/// polar angle hit-testing, press-drag-release marking gestures, click-to-select &amp; hub toggle, full keyboard
/// navigation (Arrows, Tab, Home/End, type-ahead, Enter/Space, Escape), and snappy spring motion rendered natively
/// on AwAUI's <see cref="DrawingSurface"/> with zero per-frame DOM rebuilds.
/// </summary>
public sealed partial class RadialMenu : Component
{
    private static readonly TimeSpan s_frameInterval = TimeSpan.FromMilliseconds(16);
    private const double SubStepDt = 1.0 / 240.0;
    private const double ColorFadeFastSec = 0.16;
    private const double ColorFadeInstantSec = 0.12;
    private const double CenterSwapSec = 0.14;

    private readonly RadialMenuRenderer _renderer = new();
    private readonly Ref<Element> _rootRef = new();
    private readonly Ref<Element> _surfaceRef = new();
    private readonly Ref<Element> _hubRef = new();
    private readonly List<RadialMenuItem> _visibleItems = new();
    private readonly List<Point> _gestureTrail = new();

    private Action<DrawingSurfacePaintContext>? _drawDelegate;
    private ArcDesignTokens? _lastTokens;
    private int _paintVersion;

    // Backing fields for Radius / OuterRadius / InnerRadius / Open synchronization
    private double? _explicitInnerRadius;
    private double? _explicitOuterRadius;
    private bool? _openProp;

    // Controlled / uncontrolled open state (imperatively synced to avoid per-frame DOM rebuilds)
    private bool _openInitialized;
    private bool _isOpen = true;
    private bool? _lastControlledOpen;

    // Highlight, selection, and press state
    private int _highlightedIndex = -1;
    private int _pressedIndex = -1;
    private bool _pressVisualActive;
    private string? _selectedId;
    private string? _lastControlledSelectedId;
    private bool _centerPressed;
    private long _pressPointerId = -1;
    private bool _keyboardModality;

    // Marking gesture (press-drag-release) state
    private bool _gestureActive;
    private long _gesturePointerId = -1;
    private Point _gestureOrigin;
    private bool _leftDeadZone;

    // Spring & fade motion channels (never mutate State<T> during animation)
    private SpringChannel _ringScale;
    private double _ringOpacity = 1.0;
    private double _ringOpacityTarget = 1.0;
    private double _collapsedHubOpacity;
    private double _collapsedHubOpacityTarget;
    private SpringChannel[] _sectorScales = [];
    private double[] _sectorHighlightT = [];
    private double[] _sectorPressT = [];
    private RadialMenuRenderer.ItemVisualState[] _visualBuffer = [];

    // Center label cross-fade state
    private string? _activeCenterText;
    private string? _previousCenterText;
    private bool _activeCenterWasHighlight;
    private bool _previousCenterWasHighlight;
    private double _centerSwapT = 1.0;

    // Clock loop
    private IDisposable? _loopTimer;
    private TimeSpan _lastTickTime;
    private bool _hasLastTickTime;
    private int _buildCount;

    #region Public Properties (Backwards-Compatible + Full TKCode.Arc API)

    /// <summary>Radial command slices arranged clockwise from <see cref="StartAngle"/>.</summary>
    public IReadOnlyList<RadialMenuItem> Items { get; set; } = Array.Empty<RadialMenuItem>();

    /// <summary>Controlled open state of the radial ring (null = uncontrolled).</summary>
    public bool? Open
    {
        get => _openProp;
        set => _openProp = value;
    }

    /// <summary>Alias for <see cref="Open"/> matching TKCode.Arc <c>IsOpen</c>.</summary>
    public bool? IsOpen
    {
        get => _openProp;
        set => _openProp = value;
    }

    /// <summary>Initial uncontrolled open state (default true so standalone rings preview cleanly).</summary>
    public bool DefaultOpen { get; set; } = true;

    /// <summary>Invoked when open state changes.</summary>
    public Action<bool>? OpenChanged { get; set; }

    /// <summary>Invoked when any radial slice is chosen.</summary>
    public Action<RadialMenuItem>? OnItemSelected { get; set; }

    /// <summary>Invoked when the highlighted item changes (pointer, keyboard, or code).</summary>
    public Action<RadialMenuItem?>? OnSelectionChanged { get; set; }

    /// <summary>Invoked when the menu opens.</summary>
    public Action? OnOpened { get; set; }

    /// <summary>Invoked when the menu finishes closing.</summary>
    public Action? OnClosed { get; set; }

    /// <summary>
    /// Outer radius of the radial ring in logical pixels (backwards-compatible alias for <see cref="OuterRadius"/>;
    /// defaults to TKCode.Arc's 124 px).
    /// </summary>
    public float Radius
    {
        get => (float)OuterRadius;
        set => _explicitOuterRadius = value;
    }

    /// <summary>Radius of the centre dead zone and label area (default 44 px, matching TKCode.Arc).</summary>
    public double InnerRadius
    {
        get => _explicitInnerRadius ?? ComputeDefaultInnerRadius();
        set => _explicitInnerRadius = value;
    }

    /// <summary>Radius of the sectors' outer edge (default 124 px, matching TKCode.Arc).</summary>
    public double OuterRadius
    {
        get => _explicitOuterRadius ?? RadialMenuLayout.DefaultOuterRadius;
        set => _explicitOuterRadius = value;
    }

    /// <summary>
    /// Where items start in degrees clockwise from 12 o'clock (default 0°).
    /// In a full circle the first item is centred on this angle; in a sector its leading edge sits on it.
    /// </summary>
    public double StartAngle { get; set; }

    /// <summary>The angular arc shared by the items in degrees: 360 (default) is a full circle, less is a sector.</summary>
    public double SweepAngle { get; set; } = 360.0;

    /// <summary>Constant-width parallel gap between neighbouring sectors in logical pixels (default 4 px).</summary>
    public double SectorGap { get; set; } = RadialMenuLayout.DefaultSectorGap;

    /// <summary>How far the raised plate reaches past the sectors (default 6 px).</summary>
    public double PlatePadding { get; set; } = RadialMenuLayout.DefaultPlatePadding;

    /// <summary>Distance between the centre label and the edge of the centre dead zone (default 10 px).</summary>
    public double CenterLabelPadding { get; set; } = RadialMenuLayout.DefaultCenterLabelPadding;

    /// <summary>Controlled/initial highlighted or selected item ID.</summary>
    public string? SelectedId { get; set; }

    /// <summary>Center hub text shown when no slice is highlighted (default "Menu").</summary>
    public string CenterLabel { get; set; } = "Menu";

    /// <summary>Whether the centre shows the highlighted item's label (default true).</summary>
    public bool IsCenterLabelVisible { get; set; } = true;

    /// <summary>Whether sectors show their text label under the icon (default true).</summary>
    public bool IsItemLabelVisible { get; set; } = true;

    /// <summary>Closes the ring automatically after choosing a slice (default false for inline dial).</summary>
    public bool CloseOnSelect { get; set; }

    /// <summary>Shows a compact toggle hub disc when the inline ring is closed (default true).</summary>
    public bool ShowCollapsedHub { get; set; } = true;

    /// <summary>Draws an accent trail line during a press-drag-release marking gesture (default false).</summary>
    public bool ShowGestureTrail { get; set; }

    /// <summary>Accessible name for the radial menu (default "Radial menu").</summary>
    public string Label { get; set; } = "Radial menu";

    /// <summary>Additional Tailwind classes merged onto the root container.</summary>
    public string? Class { get; set; }

    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    #endregion

    #region Effective Geometry

    internal double EffectiveInnerRadius
        => Math.Max(Math.Max(0.0, InnerRadius), Math.Max(0.0, SectorGap) * 0.5 + 1.0);

    internal double EffectiveOuterRadius
        => Math.Max(OuterRadius, EffectiveInnerRadius + 8.0);

    internal double EffectivePlatePadding => Math.Max(0.0, PlatePadding);

    internal double EffectiveSectorGap => Math.Max(0.0, SectorGap);

    internal double LayoutSide => 2.0 * (EffectiveOuterRadius + EffectivePlatePadding);

    private Point RingCenter => new((float)(LayoutSide * 0.5), (float)(LayoutSide * 0.5));

    private double ComputeDefaultInnerRadius()
    {
        if (_explicitOuterRadius is { } r)
        {
            return Math.Clamp(r * (RadialMenuLayout.DefaultInnerRadius / RadialMenuLayout.DefaultOuterRadius), 26.0, 56.0);
        }
        return RadialMenuLayout.DefaultInnerRadius;
    }

    #endregion

    #region Lifecycle & Build

    protected override void OnUnmount()
    {
        StopLoop();
        _gestureActive = false;
        _gesturePointerId = -1;
        _pressPointerId = -1;
        _pressedIndex = -1;
        _centerPressed = false;
    }

    protected override Node Build()
    {
        _buildCount++;
        var tokens = ArcThemeManager.Tokens;

        RebuildVisibleItems();
        SyncOpenStateFromProps();
        SyncSelectedIdFromProps();
        EnsurePerItemMotionBuffers();

        if (!ReferenceEquals(_lastTokens, tokens))
        {
            _lastTokens = tokens;
            _paintVersion++;
        }

        _drawDelegate ??= PaintSurface;

        float side = (float)LayoutSide;
        var center = RingCenter;
        double inner = EffectiveInnerRadius;
        double outer = EffectiveOuterRadius;
        double sweep = RadialMenuLayout.ClampSweep(SweepAngle);
        int visibleCount = _visibleItems.Count;

        var surface = new DrawingSurface(_drawDelegate)
        {
            Ref = _surfaceRef,
            Width = side,
            Height = side,
            PaintVersion = _paintVersion,
            ClipToBounds = false,
            Class = "block select-none touch-none outline-none cursor-pointer",
            Style = FormattableString.Invariant($"width: {side:0.##}px; height: {side:0.##}px;"),
            OnPointerMove = HandlePointerMove,
            OnPointerLeave = HandlePointerLeave,
            OnPointerDown = HandlePointerDown,
            OnPointerUp = HandlePointerUp,
            OnPointerCancel = HandlePointerCancel,
        };
        surface.Attributes["data-slot"] = "arc-radial-menu-plate";

        var stageChildren = new NodeList(visibleCount + 2);
        stageChildren.Add(surface);

        // Lightweight invisible semantic overlays for accessibility & coordinate-based click testing.
        // pointer-events-none lets every pointer gesture route cleanly through the polar DrawingSurface.
        for (int i = 0; i < visibleCount; i++)
        {
            var item = _visibleItems[i];
            var slot = RadialMenuLayout.Slot(i, visibleCount, StartAngle, sweep);
            var lp = RadialMenuLayout.LabelPoint(center, slot, inner, outer);

            var itemEl = new Div
            {
                Key = item.Id,
                Role = Role.MenuItem,
                Class = "pointer-events-none absolute size-9 -translate-x-1/2 -translate-y-1/2",
                Style = FormattableString.Invariant($"left: {lp.X:0.##}px; top: {lp.Y:0.##}px;"),
            };
            itemEl.Attributes["aria-label"] = item.Label;
            if (item.Disabled)
            {
                itemEl.Attributes["aria-disabled"] = "true";
            }
            itemEl.Attributes["data-slot"] = "arc-radial-menu-item";
            itemEl.Attributes["data-item-id"] = item.Id;
            stageChildren.Add(itemEl);
        }

        float hubSize = (float)Math.Max(32.0, inner * 1.6);
        var hubEl = new Div
        {
            Ref = _hubRef,
            Class = "pointer-events-none absolute -translate-x-1/2 -translate-y-1/2",
            Style = FormattableString.Invariant($"left: {center.X:0.##}px; top: {center.Y:0.##}px; width: {hubSize:0.##}px; height: {hubSize:0.##}px;"),
        };
        hubEl.Attributes["aria-expanded"] = _isOpen ? "true" : "false";
        hubEl.Attributes["aria-label"] = _isOpen ? "Close radial menu" : "Open radial menu";
        hubEl.Attributes["data-slot"] = "arc-radial-menu-hub";
        stageChildren.Add(hubEl);

        var stage = new Div
        {
            Ref = _rootRef,
            Role = Role.Menu,
            TabIndex = 0,
            Class = "relative inline-flex items-center justify-center outline-none focus-visible:ring-2 focus-visible:ring-focus-ring rounded-pill",
            Style = FormattableString.Invariant($"width: {side:0.##}px; height: {side:0.##}px;"),
            OnKeyDown = HandleKeyDown,
            Children = stageChildren,
        };
        stage.Attributes["aria-label"] = Label;
        stage.Attributes["data-open"] = _isOpen ? "true" : "false";
        stage.Attributes["data-active-index"] = _highlightedIndex.ToString(CultureInfo.InvariantCulture);
        stage.Attributes["data-sector"] = RadialMenuLayout.IsFullCircle(SweepAngle) ? "false" : "true";

        return ArcParts.Style(stage, "arc-radial-menu", "inline-flex items-center justify-center", Class, Rest);
    }

    private void RebuildVisibleItems()
    {
        _visibleItems.Clear();
        if (Items is { Count: > 0 } items)
        {
            for (int i = 0; i < items.Count; i++)
            {
                if (items[i] is { Visible: true } item)
                {
                    _visibleItems.Add(item);
                }
            }
        }

        if (_highlightedIndex >= _visibleItems.Count)
        {
            _highlightedIndex = -1;
        }
        if (_pressedIndex >= _visibleItems.Count)
        {
            _pressedIndex = -1;
        }
    }

    private void SyncOpenStateFromProps()
    {
        if (!_openInitialized)
        {
            _openInitialized = true;
            _isOpen = Open ?? DefaultOpen;
            _lastControlledOpen = Open;
            _ringScale.Jump(_isOpen ? 1.0 : RadialMenuLayout.ExitScale);
            _ringOpacity = _ringOpacityTarget = _isOpen ? 1.0 : 0.0;
            _collapsedHubOpacity = _collapsedHubOpacityTarget = _isOpen ? 0.0 : 1.0;
            _activeCenterText = ComputeTargetCenterText(out _activeCenterWasHighlight);
            _previousCenterText = null;
            _centerSwapT = 1.0;
            return;
        }

        if (Open.HasValue && Open != _lastControlledOpen)
        {
            _lastControlledOpen = Open;
            SetOpenCore(Open.Value, notify: false, animate: true);
        }
        else
        {
            _lastControlledOpen = Open;
        }
    }

    private void SyncSelectedIdFromProps()
    {
        if (string.Equals(SelectedId, _lastControlledSelectedId, StringComparison.Ordinal))
        {
            return;
        }
        _lastControlledSelectedId = SelectedId;
        _selectedId = SelectedId;

        if (!string.IsNullOrEmpty(SelectedId))
        {
            for (int i = 0; i < _visibleItems.Count; i++)
            {
                if (string.Equals(_visibleItems[i].Id, SelectedId, StringComparison.Ordinal) && !_visibleItems[i].Disabled)
                {
                    SetHighlightCore(i, notify: false);
                    return;
                }
            }
        }
    }

    private void EnsurePerItemMotionBuffers()
    {
        int count = _visibleItems.Count;
        if (_sectorScales.Length == count)
        {
            return;
        }

        _sectorScales = count == 0 ? [] : new SpringChannel[count];
        _sectorHighlightT = count == 0 ? [] : new double[count];
        _sectorPressT = count == 0 ? [] : new double[count];
        _visualBuffer = count == 0 ? [] : new RadialMenuRenderer.ItemVisualState[count];

        for (int i = 0; i < count; i++)
        {
            bool hi = i == _highlightedIndex;
            bool pr = i == _pressedIndex;
            _sectorScales[i].Jump(hi && CanFullMotion ? RadialMenuLayout.HighlightScale : 1.0);
            _sectorHighlightT[i] = hi ? 1.0 : 0.0;
            _sectorPressT[i] = pr ? 1.0 : 0.0;
        }
    }

    #endregion

    #region Public Programmatic Controls & Polar Hit-Testing

    /// <summary>Opens the radial menu with spring expansion motion.</summary>
    public void OpenMenu(bool animate = true) => SetOpenCore(true, notify: true, animate: animate);

    /// <summary>Closes the radial menu with exit motion.</summary>
    public void CloseMenu(bool animate = true) => SetOpenCore(false, notify: true, animate: animate);

    /// <summary>Toggles the open/closed state.</summary>
    public void ToggleOpen(bool animate = true) => SetOpenCore(!_isOpen, notify: true, animate: animate);

    /// <summary>Highlights the visible item at <paramref name="index"/> (-1 clears).</summary>
    public void SetHighlightedIndex(int index) => SetHighlightCore(index, notify: true);

    /// <summary>
    /// Begins a press-drag-release marking gesture from <paramref name="origin"/> in ring coordinates
    /// (used both internally and by <see cref="RadialMenuTriggerZone"/>).
    /// </summary>
    public void BeginGesture(long pointerId, Point origin, bool capturePointer = true)
    {
        _gestureActive = true;
        _gesturePointerId = pointerId;
        _gestureOrigin = origin;
        _leftDeadZone = false;
        _gestureTrail.Clear();
        if (ShowGestureTrail)
        {
            _gestureTrail.Add(origin);
        }
        if (capturePointer)
        {
            _surfaceRef.Current?.SetPointerCapture(pointerId);
        }
        InvalidateSurfacePaint();
    }

    /// <summary>
    /// Updates an active marking gesture with <paramref name="point"/> in ring coordinates.
    /// </summary>
    internal void UpdateGesture(Point point)
    {
        if (!_gestureActive)
        {
            return;
        }
        if (ShowGestureTrail)
        {
            if (_gestureTrail.Count == 0 || RadialMenuLayout.Distance(_gestureTrail[_gestureTrail.Count - 1], point) > 2.5)
            {
                _gestureTrail.Add(point);
            }
        }
        double dist = RadialMenuLayout.Distance(_gestureOrigin, point);
        int target = GestureTargetIndex(point);
        if (dist > EffectiveInnerRadius || (dist > RadialMenuLayout.GestureSlop && ItemIndexAtRing(point) >= 0))
        {
            _leftDeadZone = true;
        }
        _keyboardModality = false;
        SetHighlightCore(target, notify: true);
        InvalidateSurfacePaint();
    }

    /// <summary>
    /// Completes an active marking gesture at <paramref name="point"/> in ring coordinates.
    /// Returns true if an item was invoked or the menu was explicitly cancelled by returning to the dead zone.
    /// </summary>
    internal bool CompleteGesture(Point point, bool closeOnCancel)
    {
        if (!_gestureActive)
        {
            return false;
        }
        bool moved = _leftDeadZone;
        int target = moved ? GestureTargetIndex(point) : -1;
        EndGesture();

        if (!moved)
        {
            // Released without leaving the dead zone -> plain click; keep menu open for clicking.
            SetHighlightCore(ItemIndexAtRing(point), notify: true);
            return false;
        }

        if (target >= 0 && target < _visibleItems.Count)
        {
            InvokeIndex(target);
            return true;
        }

        if (closeOnCancel)
        {
            SetOpenCore(false, notify: true, animate: true);
        }
        return true;
    }

    private void EndGesture()
    {
        if (!_gestureActive)
        {
            return;
        }
        long ptr = _gesturePointerId;
        _gestureActive = false;
        _gesturePointerId = -1;
        _leftDeadZone = false;
        _gestureTrail.Clear();
        if (ptr >= 0)
        {
            _surfaceRef.Current?.ReleasePointerCapture(ptr);
        }
        InvalidateSurfacePaint();
    }

    /// <summary>
    /// Returns the visible item index under <paramref name="point"/> (in ring coordinates) on the band
    /// between <see cref="EffectiveInnerRadius"/> and <c>EffectiveOuterRadius + EffectivePlatePadding</c>, or -1.
    /// </summary>
    internal int ItemIndexAtRing(Point point, bool includeDisabled = false)
    {
        if (!_isOpen || _visibleItems.Count == 0)
        {
            return -1;
        }
        var center = RingCenter;
        double distance = RadialMenuLayout.Distance(center, point);
        if (distance <= EffectiveInnerRadius || distance > EffectiveOuterRadius + EffectivePlatePadding)
        {
            return -1;
        }
        double angle = RadialMenuLayout.AngleOf(center, point);
        if (!RadialMenuLayout.InSweep(angle, StartAngle, SweepAngle, 0.0))
        {
            return -1;
        }
        int index = RadialMenuLayout.IndexAt(angle, _visibleItems.Count, StartAngle, SweepAngle);
        if (index < 0 || index >= _visibleItems.Count)
        {
            return -1;
        }
        return includeDisabled || !_visibleItems[index].Disabled ? index : -1;
    }

    /// <summary>
    /// Returns the visible item index targeted by a marking gesture from <see cref="GestureOrigin"/>:
    /// a sector directly under the pointer wins; otherwise, past the dead zone, the direction chooses even beyond the ring.
    /// </summary>
    internal int GestureTargetIndex(Point point)
    {
        if (!_isOpen || _visibleItems.Count == 0)
        {
            return -1;
        }
        int under = ItemIndexAtRing(point, includeDisabled: true);
        if (under >= 0)
        {
            return _visibleItems[under].Disabled ? -1 : under;
        }
        if (RadialMenuLayout.Distance(_gestureOrigin, point) <= EffectiveInnerRadius)
        {
            return -1;
        }
        double angle = RadialMenuLayout.AngleOf(_gestureOrigin, point);
        double step = RadialMenuLayout.ClampSweep(SweepAngle) / _visibleItems.Count;
        int index = RadialMenuLayout.IndexAt(angle, _visibleItems.Count, StartAngle, SweepAngle, tolerance: step * 0.5);
        if (index < 0 || index >= _visibleItems.Count)
        {
            return -1;
        }
        return _visibleItems[index].Disabled ? -1 : index;
    }

    private void SetOpenCore(bool open, bool notify, bool animate)
    {
        if (_isOpen == open)
        {
            return;
        }

        _isOpen = open;
        if (!open)
        {
            EndGesture();
            ClearPress();
        }

        var motion = EffectiveMotionLevel;
        if (open)
        {
            _ringOpacityTarget = 1.0;
            _collapsedHubOpacityTarget = 0.0;
            if (animate && motion == ArcMotionLevel.Full)
            {
                if (_ringOpacity < 0.05)
                {
                    _ringScale.Jump(RadialMenuLayout.EnterScale);
                }
                _ringScale.Target = 1.0;
            }
            else if (animate && motion == ArcMotionLevel.Reduced)
            {
                _ringScale.Jump(1.0);
            }
            else
            {
                _ringScale.Jump(1.0);
                _ringOpacity = 1.0;
                _collapsedHubOpacity = 0.0;
            }
        }
        else
        {
            _ringOpacityTarget = 0.0;
            _collapsedHubOpacityTarget = ShowCollapsedHub ? 1.0 : 0.0;
            if (animate && motion == ArcMotionLevel.Full)
            {
                _ringScale.Target = RadialMenuLayout.ExitScale;
            }
            else if (animate && motion == ArcMotionLevel.Reduced)
            {
                _ringScale.Jump(1.0);
            }
            else
            {
                _ringScale.Jump(RadialMenuLayout.ExitScale);
                _ringOpacity = 0.0;
                _collapsedHubOpacity = _collapsedHubOpacityTarget;
            }
        }

        SyncImperativeAttributes();
        KickMotion();

        if (notify)
        {
            OpenChanged?.Invoke(open);
        }
        if (open)
        {
            OnOpened?.Invoke();
        }
        else
        {
            OnClosed?.Invoke();
        }
    }

    private void SetHighlightCore(int index, bool notify)
    {
        if (index < 0 || index >= _visibleItems.Count || _visibleItems[index].Disabled)
        {
            index = -1;
        }

        if (index == _highlightedIndex)
        {
            return;
        }

        _highlightedIndex = index;
        var item = index >= 0 ? _visibleItems[index] : null;
        if (item is not null)
        {
            _selectedId = item.Id;
        }

        UpdateCenterLabelTransition();
        SyncImperativeAttributes();
        KickMotion();

        if (notify)
        {
            OnSelectionChanged?.Invoke(item);
        }
    }

    private void InvokeIndex(int index)
    {
        if (index < 0 || index >= _visibleItems.Count)
        {
            return;
        }
        var item = _visibleItems[index];
        if (item.Disabled)
        {
            return;
        }

        SetHighlightCore(index, notify: true);
        _selectedId = item.Id;
        item.OnInvoke?.Invoke();
        OnItemSelected?.Invoke(item);
        if (CloseOnSelect)
        {
            SetOpenCore(false, notify: true, animate: true);
        }
    }

    private void ClearPress()
    {
        long ptr = _pressPointerId;
        _pressedIndex = -1;
        _pressVisualActive = false;
        _pressPointerId = -1;
        _centerPressed = false;
        if (ptr >= 0)
        {
            _surfaceRef.Current?.ReleasePointerCapture(ptr);
        }
        KickMotion();
    }

    private string ComputeTargetCenterText(out bool isHighlight)
    {
        if (IsCenterLabelVisible && _highlightedIndex >= 0 && _highlightedIndex < _visibleItems.Count)
        {
            isHighlight = true;
            return _visibleItems[_highlightedIndex].Label;
        }
        isHighlight = false;
        return CenterLabel ?? string.Empty;
    }

    private void UpdateCenterLabelTransition()
    {
        string next = ComputeTargetCenterText(out bool nextIsHighlight);
        if (string.Equals(next, _activeCenterText, StringComparison.Ordinal) && nextIsHighlight == _activeCenterWasHighlight)
        {
            return;
        }

        _previousCenterText = _activeCenterText;
        _previousCenterWasHighlight = _activeCenterWasHighlight;
        _activeCenterText = next;
        _activeCenterWasHighlight = nextIsHighlight;
        _centerSwapT = EffectiveMotionLevel == ArcMotionLevel.Off ? 1.0 : 0.0;
    }

    private void SyncImperativeAttributes()
    {
        if (_rootRef.Current is { IsAttached: true } rootEl)
        {
            rootEl.SetAttributeOverride("data-open", _isOpen ? "true" : "false");
            rootEl.SetAttributeOverride("data-active-index", _highlightedIndex.ToString(CultureInfo.InvariantCulture));
        }
        if (_hubRef.Current is { IsAttached: true } hubEl)
        {
            hubEl.SetAttributeOverride("aria-expanded", _isOpen ? "true" : "false");
            hubEl.SetAttributeOverride("aria-label", _isOpen ? "Close radial menu" : "Open radial menu");
        }
    }

    #endregion

    #region Pointer & Keyboard Input (1:1 TKCode.Arc RadialMenu.Input.cs)

    private Point ToRingPoint(PointerEvent e)
    {
        if (_surfaceRef.Current is { IsAttached: true } el)
        {
            var box = el.GetBoundingClientRect();
            return new Point(e.Position.X - box.X, e.Position.Y - box.Y);
        }
        return e.Position;
    }

    private void HandlePointerMove(PointerEvent e)
    {
        var pt = ToRingPoint(e);

        if (_gestureActive && e.PointerId == _gesturePointerId)
        {
            e.StopPropagation();
            UpdateGesture(pt);
            return;
        }

        if (_centerPressed && e.PointerId == _pressPointerId && _isOpen)
        {
            // Dragging out from the center hub turns into a live marking gesture!
            double dist = RadialMenuLayout.Distance(_gestureOrigin, pt);
            if (dist > EffectiveInnerRadius || (dist > RadialMenuLayout.GestureSlop && ItemIndexAtRing(pt) >= 0))
            {
                _centerPressed = false;
                _pressPointerId = -1;
                _gestureActive = true;
                _gesturePointerId = e.PointerId;
                _leftDeadZone = true;
                if (ShowGestureTrail)
                {
                    _gestureTrail.Clear();
                    _gestureTrail.Add(_gestureOrigin);
                    _gestureTrail.Add(pt);
                }
                UpdateGesture(pt);
            }
            return;
        }

        if (_pressedIndex >= 0 && e.PointerId == _pressPointerId)
        {
            // Click mode: sector stays highlighted and looks pressed only while pointer remains on it.
            bool stillOn = ItemIndexAtRing(pt) == _pressedIndex;
            if (stillOn != _pressVisualActive)
            {
                _pressVisualActive = stillOn;
                KickMotion();
            }
            return;
        }

        if (e.PointerType == PointerType.Touch || _centerPressed || !_isOpen)
        {
            return;
        }

        _keyboardModality = false;
        SetHighlightCore(ItemIndexAtRing(pt), notify: true);
    }

    private void HandlePointerLeave(PointerEvent e)
    {
        if (!_gestureActive && _pressedIndex < 0 && !_centerPressed && !_keyboardModality)
        {
            SetHighlightCore(-1, notify: true);
        }
    }

    private void HandlePointerDown(PointerEvent e)
    {
        var pt = ToRingPoint(e);
        _keyboardModality = false;

        if (_gestureActive)
        {
            return;
        }

        double dist = RadialMenuLayout.Distance(RingCenter, pt);

        // Closed inline hub click reopens the menu
        if (!_isOpen)
        {
            if (ShowCollapsedHub && dist <= Math.Max(EffectiveInnerRadius, 40.0))
            {
                e.StopPropagation();
                _centerPressed = true;
                _pressPointerId = e.PointerId;
                _gestureOrigin = pt;
                _surfaceRef.Current?.SetPointerCapture(e.PointerId);
            }
            return;
        }

        // Right-button press on open ring initiates a marking gesture from press point
        if (e.Button == PointerButtons.Right)
        {
            e.StopPropagation();
            e.PreventDefault();
            BeginGesture(e.PointerId, pt);
            return;
        }

        if (e.PointerType == PointerType.Mouse && e.Button != PointerButtons.Left)
        {
            return;
        }

        if (dist <= EffectiveInnerRadius)
        {
            e.StopPropagation();
            _centerPressed = true;
            _pressPointerId = e.PointerId;
            _gestureOrigin = pt;
            _surfaceRef.Current?.SetPointerCapture(e.PointerId);
            return;
        }

        int hit = ItemIndexAtRing(pt);
        if (hit < 0)
        {
            return;
        }

        e.StopPropagation();
        _pressedIndex = hit;
        _pressVisualActive = true;
        _pressPointerId = e.PointerId;
        SetHighlightCore(hit, notify: true);
        _surfaceRef.Current?.SetPointerCapture(e.PointerId);
        KickMotion();
    }

    private void HandlePointerUp(PointerEvent e)
    {
        var pt = ToRingPoint(e);

        if (_gestureActive && e.PointerId == _gesturePointerId)
        {
            e.StopPropagation();
            CompleteGesture(pt, closeOnCancel: CloseOnSelect);
            return;
        }

        if (e.PointerId != _pressPointerId)
        {
            return;
        }

        e.StopPropagation();

        if (_centerPressed)
        {
            double dist = RadialMenuLayout.Distance(RingCenter, pt);
            bool inCenter = dist <= Math.Max(EffectiveInnerRadius, 40.0);
            ClearPress();
            if (inCenter)
            {
                ToggleOpen(animate: true);
            }
            return;
        }

        int pressed = _pressedIndex;
        ClearPress();
        if (pressed >= 0 && ItemIndexAtRing(pt) == pressed)
        {
            InvokeIndex(pressed);
        }
    }

    private void HandlePointerCancel(PointerEvent e)
    {
        if (_gestureActive && e.PointerId == _gesturePointerId)
        {
            EndGesture();
        }
        if (e.PointerId == _pressPointerId)
        {
            ClearPress();
        }
    }

    private void HandleKeyDown(KeyEvent e)
    {
        if (!_isOpen)
        {
            if (e.Key is "Enter" or " " or "Space")
            {
                e.PreventDefault();
                SetOpenCore(true, notify: true, animate: true);
                HighlightFirstEnabled();
            }
            return;
        }

        bool shift = (e.Modifiers & KeyModifiers.Shift) != 0;
        switch (e.Key)
        {
            case "ArrowRight" or "ArrowDown":
                e.PreventDefault();
                MoveSelection(1);
                return;
            case "ArrowLeft" or "ArrowUp":
                e.PreventDefault();
                MoveSelection(-1);
                return;
            case "Tab":
                e.PreventDefault();
                MoveSelection(shift ? -1 : 1);
                return;
            case "Home":
                e.PreventDefault();
                MoveToEnd(first: true);
                return;
            case "End":
                e.PreventDefault();
                MoveToEnd(first: false);
                return;
            case "Enter" or " " or "Space":
                if (_highlightedIndex >= 0 && _highlightedIndex < _visibleItems.Count)
                {
                    e.PreventDefault();
                    _keyboardModality = true;
                    InvokeIndex(_highlightedIndex);
                }
                return;
            case "Escape":
                e.PreventDefault();
                _keyboardModality = true;
                SetOpenCore(false, notify: true, animate: true);
                return;
        }

        if (TryTypeAhead(e))
        {
            e.PreventDefault();
        }
    }

    private void MoveSelection(int delta)
    {
        _keyboardModality = true;
        int count = _visibleItems.Count;
        if (count == 0)
        {
            return;
        }

        int start = _highlightedIndex;
        if (start < 0)
        {
            start = delta > 0 ? -1 : count;
        }

        for (int step = 1; step <= count; step++)
        {
            int idx = ((start + delta * step) % count + count) % count;
            if (!_visibleItems[idx].Disabled)
            {
                SetHighlightCore(idx, notify: true);
                return;
            }
        }
    }

    private void MoveToEnd(bool first)
    {
        _keyboardModality = true;
        int count = _visibleItems.Count;
        for (int i = 0; i < count; i++)
        {
            int idx = first ? i : count - 1 - i;
            if (!_visibleItems[idx].Disabled)
            {
                SetHighlightCore(idx, notify: true);
                return;
            }
        }
    }

    internal void HighlightFirstEnabled() => MoveToEnd(first: true);

    private bool TryTypeAhead(KeyEvent e)
    {
        if ((e.Modifiers & (KeyModifiers.Control | KeyModifiers.Alt | KeyModifiers.Meta)) != 0)
        {
            return false;
        }
        if (string.IsNullOrEmpty(e.Key) || e.Key.Length != 1 || !char.IsLetterOrDigit(e.Key[0]))
        {
            return false;
        }

        int count = _visibleItems.Count;
        if (count == 0)
        {
            return false;
        }

        int start = _highlightedIndex;
        for (int step = 1; step <= count; step++)
        {
            int idx = (start + step + count) % count;
            var item = _visibleItems[idx];
            if (!item.Disabled && item.Label.StartsWith(e.Key, StringComparison.CurrentCultureIgnoreCase))
            {
                _keyboardModality = true;
                SetHighlightCore(idx, notify: true);
                return true;
            }
        }
        return false;
    }

    #endregion

    #region Motion & DrawingSurface Painting (Zero DOM Rebuilds)

    private ArcMotionLevel EffectiveMotionLevel => ArcThemeManager.Peek().MotionLevel;

    private bool CanFullMotion => IsMounted && EffectiveMotionLevel == ArcMotionLevel.Full;

    private void KickMotion()
    {
        var motion = EffectiveMotionLevel;
        EnsurePerItemMotionBuffers();

        for (int i = 0; i < _sectorScales.Length; i++)
        {
            _sectorScales[i].Target = (i == _highlightedIndex && motion == ArcMotionLevel.Full)
                ? RadialMenuLayout.HighlightScale
                : 1.0;
        }

        if (!IsMounted || motion == ArcMotionLevel.Off)
        {
            SnapMotionToTargets();
            InvalidateSurfacePaint();
            return;
        }

        if (IsAnyAnimationActive())
        {
            EnsureLoop();
        }
        InvalidateSurfacePaint();
    }

    private void SnapMotionToTargets()
    {
        _ringScale.Jump(_isOpen ? 1.0 : RadialMenuLayout.ExitScale);
        _ringOpacity = _ringOpacityTarget;
        _collapsedHubOpacity = _collapsedHubOpacityTarget;
        _centerSwapT = 1.0;
        _previousCenterText = null;

        for (int i = 0; i < _sectorScales.Length; i++)
        {
            _sectorScales[i].Jump(i == _highlightedIndex && EffectiveMotionLevel == ArcMotionLevel.Full
                ? RadialMenuLayout.HighlightScale
                : 1.0);
            _sectorHighlightT[i] = i == _highlightedIndex ? 1.0 : 0.0;
            _sectorPressT[i] = i == _pressedIndex ? 1.0 : 0.0;
        }
    }

    private bool IsAnyAnimationActive()
    {
        if (!_ringScale.IsSettled()) return true;
        if (Math.Abs(_ringOpacity - _ringOpacityTarget) > 0.002) return true;
        if (Math.Abs(_collapsedHubOpacity - _collapsedHubOpacityTarget) > 0.002) return true;
        if (_centerSwapT < 0.998) return true;

        for (int i = 0; i < _sectorScales.Length; i++)
        {
            if (!_sectorScales[i].IsSettled()) return true;
            double hTarget = i == _highlightedIndex ? 1.0 : 0.0;
            double pTarget = i == _pressedIndex && _pressVisualActive ? 1.0 : 0.0;
            if (Math.Abs(_sectorHighlightT[i] - hTarget) > 0.002) return true;
            if (Math.Abs(_sectorPressT[i] - pTarget) > 0.002) return true;
        }
        return false;
    }

    private void EnsureLoop()
    {
        if (_loopTimer is not null || Root?.Clock is not { } clock)
        {
            return;
        }
        _lastTickTime = clock.Now;
        _hasLastTickTime = true;
        _loopTimer = clock.Schedule(s_frameInterval, OnMotionTick);
    }

    private void StopLoop()
    {
        _loopTimer?.Dispose();
        _loopTimer = null;
        _hasLastTickTime = false;
    }

    private void OnMotionTick()
    {
        _loopTimer = null;
        if (!IsMounted || Root?.Clock is not { } clock)
        {
            return;
        }

        double dt = _hasLastTickTime ? (clock.Now - _lastTickTime).TotalSeconds : 0.016;
        _lastTickTime = clock.Now;
        _hasLastTickTime = true;
        dt = Math.Clamp(dt, 0.001, 0.05);

        StepMotion(dt);
        InvalidateSurfacePaint();

        if (IsAnyAnimationActive())
        {
            _loopTimer = clock.Schedule(s_frameInterval, OnMotionTick);
        }
    }

    private void StepMotion(double dt)
    {
        var motion = EffectiveMotionLevel;
        if (motion == ArcMotionLevel.Off)
        {
            SnapMotionToTargets();
            return;
        }

        var snappy = ArcMotionPresets.Get(ArcSpring.Snappy);
        bool full = motion == ArcMotionLevel.Full;

        // Ring scale spring (full) or flat (reduced)
        if (full)
        {
            if (_isOpen)
            {
                _ringScale.Step(snappy, dt);
            }
            else
            {
                _ringScale.MoveLinear(dt, ColorFadeInstantSec);
            }
        }
        else
        {
            _ringScale.Jump(1.0);
        }

        // Ring opacity & collapsed hub opacity
        double opacityDur = _isOpen
            ? (full ? ColorFadeFastSec : ColorFadeInstantSec)
            : ColorFadeInstantSec;
        _ringOpacity = MoveTowards(_ringOpacity, _ringOpacityTarget, dt / opacityDur);
        _collapsedHubOpacity = MoveTowards(_collapsedHubOpacity, _collapsedHubOpacityTarget, dt / ColorFadeInstantSec);

        // Center label cross-fade
        if (_centerSwapT < 1.0)
        {
            _centerSwapT = Math.Min(1.0, _centerSwapT + dt / CenterSwapSec);
            if (_centerSwapT >= 1.0)
            {
                _previousCenterText = null;
            }
        }

        // Per-sector spring step-out & color fades
        double fadeDur = full ? ColorFadeFastSec : ColorFadeInstantSec;
        for (int i = 0; i < _sectorScales.Length; i++)
        {
            if (full)
            {
                _sectorScales[i].Step(snappy, dt);
            }
            else
            {
                _sectorScales[i].Jump(1.0);
            }

            double hTarget = i == _highlightedIndex ? 1.0 : 0.0;
            double pTarget = i == _pressedIndex && _pressVisualActive ? 1.0 : 0.0;
            _sectorHighlightT[i] = MoveTowards(_sectorHighlightT[i], hTarget, dt / fadeDur);
            _sectorPressT[i] = MoveTowards(_sectorPressT[i], pTarget, dt / ColorFadeInstantSec);
        }
    }

    private static double MoveTowards(double current, double target, double maxDelta)
    {
        if (Math.Abs(target - current) <= maxDelta)
        {
            return target;
        }
        return current + Math.Sign(target - current) * maxDelta;
    }

    private void InvalidateSurfacePaint()
    {
        if (_surfaceRef.Current is DrawingSurfaceElement dse)
        {
            dse.InvalidatePaint();
        }
    }

    private void PaintSurface(DrawingSurfacePaintContext ctx)
    {
        var tokens = ArcThemeManager.Tokens;
        var box = ctx.ContentBox;
        if (box.Width <= 2f || box.Height <= 2f)
        {
            return;
        }

        EnsurePerItemMotionBuffers();

        int count = _visibleItems.Count;
        for (int i = 0; i < count; i++)
        {
            var item = _visibleItems[i];
            _visualBuffer[i] = new RadialMenuRenderer.ItemVisualState
            {
                Item = item,
                HighlightT = _sectorHighlightT[i],
                PressT = _sectorPressT[i],
                Scale = _sectorScales[i].Value,
                IsSelected = !string.IsNullOrEmpty(_selectedId) && string.Equals(item.Id, _selectedId, StringComparison.Ordinal),
            };
        }

        var center = new Point(box.X + box.Width * 0.5f, box.Y + box.Height * 0.5f);
        var state = new RadialMenuRenderer.PaintState
        {
            Tokens = tokens,
            Center = center,
            InnerRadius = EffectiveInnerRadius,
            OuterRadius = EffectiveOuterRadius,
            StartAngle = StartAngle,
            SweepAngle = SweepAngle,
            SectorGap = EffectiveSectorGap,
            PlatePadding = EffectivePlatePadding,
            CenterLabelPadding = CenterLabelPadding,
            IsItemLabelVisible = IsItemLabelVisible,
            IsCenterLabelVisible = IsCenterLabelVisible,
            ShowCollapsedHub = ShowCollapsedHub,
            RingOpacity = _ringOpacity,
            RingScale = _ringScale.Value,
            CollapsedHubOpacity = _collapsedHubOpacity,
            CenterFallbackText = CenterLabel ?? string.Empty,
            HighlightedText = _activeCenterWasHighlight ? _activeCenterText : null,
            CenterLabelSwapT = _centerSwapT,
            PreviousCenterText = _previousCenterText,
            PreviousCenterWasHighlight = _previousCenterWasHighlight,
            HighlightedIndex = _highlightedIndex,
            PressedIndex = _pressedIndex,
            Items = _visualBuffer.AsMemory(0, count),
            GestureTrail = ShowGestureTrail && _gestureTrail.Count >= 2 ? _gestureTrail : null,
        };

        _renderer.Render(ctx.DrawingContext, ctx.TextEngine, state);
    }

    private struct SpringChannel
    {
        public double Value;
        public double Velocity;
        public double Target;

        public void Jump(double v)
        {
            Value = v;
            Target = v;
            Velocity = 0.0;
        }

        public bool IsSettled()
            => Math.Abs(Value - Target) < 0.0005 && Math.Abs(Velocity) < 0.002;

        public void Step(SpringSpec spec, double dt)
        {
            if (IsSettled())
            {
                Value = Target;
                Velocity = 0.0;
                return;
            }

            int steps = Math.Max(1, (int)Math.Ceiling(dt / SubStepDt));
            double h = dt / steps;
            double k = spec.Stiffness;
            double c = spec.Damping;
            double invMass = 1.0 / Math.Max(0.0001, spec.Mass);

            for (int i = 0; i < steps; i++)
            {
                double accel = (-k * (Value - Target) - c * Velocity) * invMass;
                Velocity += accel * h;
                Value += Velocity * h;
            }

            if (IsSettled())
            {
                Value = Target;
                Velocity = 0.0;
            }
        }

        public void MoveLinear(double dt, double duration)
        {
            Velocity = 0.0;
            double step = dt / Math.Max(0.001, duration);
            if (Math.Abs(Target - Value) <= step)
            {
                Value = Target;
            }
            else
            {
                Value += Math.Sign(Target - Value) * step;
            }
        }
    }

    #endregion

    #region Internal Inspection (for Fidelity Tests)

    internal bool CurrentIsOpen => _isOpen;
    internal int HighlightedIndex => _highlightedIndex;
    internal int PressedIndex => _pressedIndex;
    internal bool IsGestureActive => _gestureActive;
    internal Point GestureOrigin => _gestureOrigin;
    internal double RingScale => _ringScale.Value;
    internal double RingOpacity => _ringOpacity;
    internal double SectorScaleOf(int index) => index >= 0 && index < _sectorScales.Length ? _sectorScales[index].Value : 1.0;
    internal double SectorHighlightOf(int index) => index >= 0 && index < _sectorHighlightT.Length ? _sectorHighlightT[index] : 0.0;
    internal bool IsMotionRunning => _loopTimer is not null;
    internal int BuildCount => _buildCount;

    #endregion
}
