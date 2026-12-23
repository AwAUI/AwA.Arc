using System;
using System.Collections.Generic;
using System.Globalization;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Platform;
using AwAUI.UI;

namespace AwA.Arc;

/// <summary>
/// Interactive surface / trigger host that attaches a floating <see cref="RadialMenu"/> to any board or button
/// with 1:1 TKCode.Arc behavior: <see cref="RadialMenuTrigger.RightPress"/>, 400 ms <see cref="RadialMenuTrigger.Hold"/>
/// (8 px slop), <see cref="RadialMenuTrigger.Click"/>, keyboard <c>ContextMenu</c> / <c>Shift+F10</c>,
/// edge-avoidance viewport shifting via <see cref="RadialMenuLayout.Shift"/>, live press-drag-release marking gesture
/// (including optional accent trail polyline), and outside-click dismissal.
/// </summary>
public sealed partial class RadialMenuTriggerZone : Component
{
    private Ref<Element> _boardRef => field ??= new();
    private Ref<Element> _trailSurfaceRef => field ??= new();
    private State<bool> _isOpen => field ??= new(false);
    private State<Point> _center => field ??= new(new Point(160f, 140f));
    private List<Point> _trailPoints => field ??= new();

    private RadialMenu? _floatingMenu;
    private IDisposable? _holdTimer;
    private long _holdPointerId = -1;
    private Point _holdStart;
    private Point? _lastPointer;
    private Point _requestedCenter;
    private bool _gestureTracking;
    private long _gesturePointerId = -1;

    private static readonly Stroke s_trailStroke = new(3f, StrokeCap.Round, StrokeJoin.Round);

    /// <summary>Items shown in the floating <see cref="RadialMenu"/>.</summary>
    public IReadOnlyList<RadialMenuItem> Items { get; set; } = Array.Empty<RadialMenuItem>();

    /// <summary>Which pointer gestures open the floating menu (default RightPress | Hold).</summary>
    public RadialMenuTrigger Trigger { get; set; } = RadialMenuTrigger.RightPress | RadialMenuTrigger.Hold;

    /// <summary>Where a Click trigger centres the ring (default Center).</summary>
    public RadialMenuPlacement Placement { get; set; } = RadialMenuPlacement.Center;

    /// <summary>Inner dead-zone radius (default 44).</summary>
    public double InnerRadius { get; set; } = RadialMenuLayout.DefaultInnerRadius;

    /// <summary>Outer sector radius (default 124).</summary>
    public double OuterRadius { get; set; } = RadialMenuLayout.DefaultOuterRadius;

    /// <summary>Start angle in degrees clockwise from 12 o'clock (default 0).</summary>
    public double StartAngle { get; set; }

    /// <summary>Angular sweep in degrees (default 360).</summary>
    public double SweepAngle { get; set; } = 360.0;

    /// <summary>Constant-width sector gap (default 4).</summary>
    public double SectorGap { get; set; } = RadialMenuLayout.DefaultSectorGap;

    /// <summary>Edge-avoidance viewport margin (default 8).</summary>
    public double ViewportMargin { get; set; } = RadialMenuLayout.DefaultViewportMargin;

    /// <summary>Whether sectors display labels under icons (default true).</summary>
    public bool IsItemLabelVisible { get; set; } = true;

    /// <summary>Whether the center shows the highlighted item's label (default true).</summary>
    public bool IsCenterLabelVisible { get; set; } = true;

    /// <summary>Optional selected item ID.</summary>
    public string? SelectedId { get; set; }

    /// <summary>Fallback center text when nothing is highlighted.</summary>
    public string CenterLabel { get; set; } = "";

    /// <summary>Accessible menu label.</summary>
    public string Label { get; set; } = "Radial menu";

    /// <summary>Draws a persistent marking-gesture polyline trail on the board (for MarkingMenu demo).</summary>
    public bool DrawGestureTrail { get; set; }

    /// <summary>Initial open state for previews/tests (default false).</summary>
    public bool DefaultOpen { get; set; }

    /// <summary>Invoked when an item is chosen.</summary>
    public Action<RadialMenuItem>? OnItemSelected { get; set; }

    /// <summary>Invoked when highlight changes.</summary>
    public Action<RadialMenuItem?>? OnSelectionChanged { get; set; }

    /// <summary>Optional Tailwind classes merged on the board container.</summary>
    public string? Class { get; set; }

    /// <summary>Content rendered inside the trigger zone (instructions, button, etc.).</summary>
    public NodeList Children { get; set; } = new();

    private bool _defaultApplied;

    protected override void OnUnmount()
    {
        CancelHold();
        _gestureTracking = false;
        _gesturePointerId = -1;
    }

    protected override Node Build()
    {
        if (!_defaultApplied)
        {
            _defaultApplied = true;
            if (DefaultOpen)
            {
                _isOpen.Value = true;
            }
        }

        bool open = _isOpen.Value;
        var center = _center.Value;
        double side = 2.0 * (OuterRadius + RadialMenuLayout.DefaultPlatePadding);
        float left = center.X - (float)(side * 0.5);
        float top = center.Y - (float)(side * 0.5);

        var layerChildren = new NodeList(Children.Count + 3);
        for (int i = 0; i < Children.Count; i++)
        {
            layerChildren.Add(Children[i]);
        }

        if (DrawGestureTrail)
        {
            var trailSurface = new DrawingSurface(PaintTrail)
            {
                Ref = _trailSurfaceRef,
                ClipToBounds = false,
                Class = "pointer-events-none absolute inset-0 size-full",
            };
            trailSurface.Attributes["data-slot"] = "arc-radial-menu-trail";
            layerChildren.Add(trailSurface);
        }

        if (open)
        {
            // Transparent backdrop inside the zone so clicking outside the ring dismisses (or reopens on right-press)
            var backdrop = new Div
            {
                Class = "absolute inset-0 z-10",
                OnPointerDown = HandleBackdropPointerDown,
                OnPointerMove = HandleBoardPointerMove,
                OnPointerUp = HandleBoardPointerUp,
            };
            backdrop.Attributes["data-slot"] = "arc-radial-menu-backdrop";
            layerChildren.Add(backdrop);

            var menu = new RadialMenu
            {
                Items = Items,
                Open = true,
                CloseOnSelect = true,
                ShowCollapsedHub = false,
                InnerRadius = InnerRadius,
                OuterRadius = OuterRadius,
                StartAngle = StartAngle,
                SweepAngle = SweepAngle,
                SectorGap = SectorGap,
                IsItemLabelVisible = IsItemLabelVisible,
                IsCenterLabelVisible = IsCenterLabelVisible,
                SelectedId = SelectedId,
                CenterLabel = CenterLabel,
                Label = Label,
                OpenChanged = nextOpen =>
                {
                    if (!nextOpen)
                    {
                        _isOpen.Value = false;
                    }
                },
                OnItemSelected = item =>
                {
                    OnItemSelected?.Invoke(item);
                    _isOpen.Value = false;
                },
                OnSelectionChanged = OnSelectionChanged,
            };
            _floatingMenu = menu;

            var ringWrap = new Div
            {
                Class = "absolute z-20",
                Style = FormattableString.Invariant($"left: {left:0.##}px; top: {top:0.##}px;"),
                Children = [menu],
            };
            ringWrap.Attributes["data-slot"] = "arc-radial-menu-overlay";
            layerChildren.Add(ringWrap);
        }
        else
        {
            _floatingMenu = null;
        }

        var board = new Div
        {
            Ref = _boardRef,
            TabIndex = 0,
            Class = ArcParts.Cn(
                "relative overflow-visible rounded-[18px] border border-border bg-surface-muted select-none outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
                Class),
            OnPointerDown = HandleBoardPointerDown,
            OnPointerMove = HandleBoardPointerMove,
            OnPointerUp = HandleBoardPointerUp,
            OnPointerCancel = _ => CancelHold(),
            OnKeyDown = HandleBoardKeyDown,
            Children = layerChildren,
        };
        board.Attributes["data-slot"] = "arc-radial-menu-zone";
        board.Attributes["data-open"] = open ? "true" : "false";
        return board;
    }

    /// <summary>Programmatically opens the floating radial menu at <paramref name="localPoint"/> (shifted inside bounds).</summary>
    public void OpenAt(Point localPoint, long gesturePointerId = -1)
    {
        CancelHold();
        _requestedCenter = localPoint;
        var shifted = ClampCenterToBoard(localPoint);
        _center.Value = shifted;
        _isOpen.Value = true;

        if (gesturePointerId >= 0)
        {
            _gestureTracking = true;
            _gesturePointerId = gesturePointerId;
            if (DrawGestureTrail)
            {
                _trailPoints.Clear();
                _trailPoints.Add(localPoint);
                InvalidateTrail();
            }
            _boardRef.Current?.SetPointerCapture(gesturePointerId);
        }
    }

    /// <summary>Opens the floating radial menu at the board's center (or last pointer when Placement == Pointer).</summary>
    public void OpenMenu()
    {
        var box = _boardRef.Current?.GetBoundingClientRect() ?? new Rect(0, 0, 320, 280);
        Point pt = Placement == RadialMenuPlacement.Pointer && _lastPointer is { } p
            ? p
            : new Point(box.Width * 0.5f, box.Height * 0.5f);
        OpenAt(pt);
    }

    /// <summary>Closes the floating radial menu.</summary>
    public void CloseMenu()
    {
        CancelHold();
        EndZoneGesture();
        _isOpen.Value = false;
    }

    private Point ClampCenterToBoard(Point requested)
    {
        var box = _boardRef.Current?.GetBoundingClientRect() ?? new Rect(0, 0, 320, 280);
        if (box.Width <= 1f || box.Height <= 1f)
        {
            return requested;
        }
        double margin = Math.Max(0.0, ViewportMargin);
        var bounds = new Rect(
            (float)margin,
            (float)margin,
            (float)Math.Max(0.0, box.Width - 2.0 * margin),
            (float)Math.Max(0.0, box.Height - 2.0 * margin));
        var extent = RadialMenuLayout.Extent(
            InnerRadius,
            OuterRadius,
            RadialMenuLayout.DefaultPlatePadding,
            StartAngle,
            SweepAngle);
        var shift = RadialMenuLayout.Shift(requested, extent, bounds);
        return new Point(requested.X + shift.X, requested.Y + shift.Y);
    }

    private Point ToLocal(PointerEvent e)
    {
        if (_boardRef.Current is { IsAttached: true } el)
        {
            var box = el.GetBoundingClientRect();
            return new Point(e.Position.X - box.X, e.Position.Y - box.Y);
        }
        return e.Position;
    }

    private Point ToRingCoordinates(Point boardPoint)
    {
        var center = _center.Value;
        float halfSide = (float)(OuterRadius + RadialMenuLayout.DefaultPlatePadding);
        return new Point(boardPoint.X - (center.X - halfSide), boardPoint.Y - (center.Y - halfSide));
    }

    private void HandleBoardPointerDown(PointerEvent e)
    {
        var pt = ToLocal(e);
        _lastPointer = pt;

        if (e.Button == PointerButtons.Right && Trigger.HasFlag(RadialMenuTrigger.RightPress))
        {
            e.PreventDefault();
            e.StopPropagation();
            OpenAt(pt, gesturePointerId: e.PointerId);
            return;
        }

        if (e.Button == PointerButtons.Left)
        {
            if (Trigger.HasFlag(RadialMenuTrigger.Hold) && !_isOpen.Peek())
            {
                CancelHold();
                _holdPointerId = e.PointerId;
                _holdStart = pt;
                if (DrawGestureTrail)
                {
                    _trailPoints.Clear();
                    _trailPoints.Add(pt);
                    InvalidateTrail();
                }
                if (Root?.Clock is { } clock)
                {
                    _holdTimer = clock.Schedule(TimeSpan.FromMilliseconds(RadialMenuLayout.HoldDelayMs), OnHoldElapsed);
                }
            }
            else if (Trigger.HasFlag(RadialMenuTrigger.Click) && !_isOpen.Peek())
            {
                e.StopPropagation();
                Point target = Placement == RadialMenuPlacement.Pointer
                    ? pt
                    : new Point((_boardRef.Current?.GetBoundingClientRect().Width ?? 320f) * 0.5f,
                                (_boardRef.Current?.GetBoundingClientRect().Height ?? 280f) * 0.5f);
                OpenAt(target);
            }
        }
    }

    private void HandleBackdropPointerDown(PointerEvent e)
    {
        var pt = ToLocal(e);
        if (e.Button == PointerButtons.Right && Trigger.HasFlag(RadialMenuTrigger.RightPress))
        {
            e.PreventDefault();
            e.StopPropagation();
            OpenAt(pt, gesturePointerId: e.PointerId);
            return;
        }
        e.StopPropagation();
        CloseMenu();
    }

    private void HandleBoardPointerMove(PointerEvent e)
    {
        var pt = ToLocal(e);
        _lastPointer = pt;

        if (_holdPointerId == e.PointerId && RadialMenuLayout.Distance(_holdStart, pt) > RadialMenuLayout.HoldSlop)
        {
            CancelHold();
        }

        if (_gestureTracking && e.PointerId == _gesturePointerId)
        {
            if (DrawGestureTrail && (_trailPoints.Count == 0 || RadialMenuLayout.Distance(_trailPoints[_trailPoints.Count - 1], pt) > 2.0))
            {
                _trailPoints.Add(pt);
                InvalidateTrail();
            }

            if (_floatingMenu is { } menu)
            {
                if (!menu.IsGestureActive)
                {
                    menu.BeginGesture(e.PointerId, ToRingCoordinates(_requestedCenter), capturePointer: false);
                }
                menu.UpdateGesture(ToRingCoordinates(pt));
            }
        }
    }

    private void HandleBoardPointerUp(PointerEvent e)
    {
        if (e.PointerId == _holdPointerId)
        {
            CancelHold();
        }

        if (_gestureTracking && e.PointerId == _gesturePointerId)
        {
            var pt = ToLocal(e);
            EndZoneGesture();
            if (_floatingMenu is { } menu)
            {
                if (!menu.IsGestureActive)
                {
                    menu.BeginGesture(e.PointerId, ToRingCoordinates(_requestedCenter), capturePointer: false);
                }
                menu.CompleteGesture(ToRingCoordinates(pt), closeOnCancel: true);
            }
        }
    }

    private void HandleBoardKeyDown(KeyEvent e)
    {
        bool isContextKey = e.Key == "ContextMenu"
            || (e.Key == "F10" && (e.Modifiers & KeyModifiers.Shift) != 0);
        if (isContextKey)
        {
            e.PreventDefault();
            var box = _boardRef.Current?.GetBoundingClientRect() ?? new Rect(0, 0, 320, 280);
            OpenAt(new Point(box.Width * 0.5f, box.Height * 0.5f));
            _floatingMenu?.HighlightFirstEnabled();
        }
        else if (e.Key == "Escape" && _isOpen.Peek())
        {
            e.PreventDefault();
            CloseMenu();
        }
    }

    private void OnHoldElapsed()
    {
        _holdTimer = null;
        long ptr = _holdPointerId;
        _holdPointerId = -1;
        if (ptr < 0 || !IsMounted)
        {
            return;
        }
        OpenAt(_holdStart, gesturePointerId: ptr);
    }

    private void CancelHold()
    {
        _holdTimer?.Dispose();
        _holdTimer = null;
        _holdPointerId = -1;
    }

    private void EndZoneGesture()
    {
        long ptr = _gesturePointerId;
        _gestureTracking = false;
        _gesturePointerId = -1;
        if (ptr >= 0)
        {
            _boardRef.Current?.ReleasePointerCapture(ptr);
        }
    }

    private void InvalidateTrail()
    {
        if (_trailSurfaceRef.Current is DrawingSurfaceElement dse)
        {
            dse.InvalidatePaint();
        }
    }

    private void PaintTrail(DrawingSurfacePaintContext ctx)
    {
        if (_trailPoints.Count < 2)
        {
            return;
        }
        var dc = ctx.DrawingContext;
        var box = ctx.ContentBox;
        var pb = new PathBuilder();
        pb.MoveTo(box.X + _trailPoints[0].X, box.Y + _trailPoints[0].Y);
        for (int i = 1; i < _trailPoints.Count; i++)
        {
            pb.LineTo(box.X + _trailPoints[i].X, box.Y + _trailPoints[i].Y);
        }
        dc.StrokePath(pb.ToPath(), ArcThemeManager.Tokens.Accent, s_trailStroke);
    }

    internal bool IsOpenState => _isOpen.Peek();
    internal Point CurrentCenter => _center.Peek();
    internal Point RequestedCenter => _requestedCenter;
    internal RadialMenu? FloatingMenu => _floatingMenu;
}
