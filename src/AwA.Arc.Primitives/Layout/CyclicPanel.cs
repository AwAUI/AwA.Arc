using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using AwA.Arc.Motion;
using AwAUI;
using AwAUI.Controls.Primitives;
using AwAUI.Platform;
using AwAUI.UI;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc;

/// <summary>Scroll axis for <see cref="CyclicPanel"/>.</summary>
public enum CyclicOrientation
{
    Horizontal,
    Vertical,
}

/// <summary>
/// Seamless looping panel whose items wrap end-to-end without a seam: after the last item comes the first again,
/// displaying <see cref="VisibleItemCount"/> equal slots with zero-rebuild spring sliding physics,
/// pointer swipe/drag with momentum snap, optional mouse wheel stepping, and keyboard navigation.
/// </summary>
[SuppressMessage("Design", "CA1001:Types that own disposable fields should be disposable", Justification = "MotionValue is disposed in Component.OnUnmount.")]
public sealed partial class CyclicPanel : Component
{
    private const double FlickVelocityThreshold = 300.0;

    private readonly ControllableState<int> _offset = new();
    private readonly MotionValue _slideOffset = new(0.0);
    private readonly Ref<Element> _viewportRef = new();
    private readonly Ref<Element> _trackRef = new();

    private int? _lastCommittedOffset;
    private int _pendingDirection;
    private double _pendingStartOffset;
    private double _pendingReleaseVelocity;
    private bool _hasExplicitStartOffset;

    private long? _dragPointerId;
    private Element? _dragCaptureEl;
    private double _dragStartCoord;
    private double _lastDragCoord;
    private TimeSpan _lastDragTime;
    private double _dragVelocity;
    private double _dragDelta;
    private bool _dragging;
    private bool _lastHorizontal = true;
    private int _buildCount;

    internal int BuildCount => _buildCount;
    internal bool IsAnimating => _slideOffset.IsAnimating;
    internal double CurrentSlideOffset => _slideOffset.Peek();

    /// <summary>Child nodes to cycle seamlessly through the viewport.</summary>
    public IReadOnlyList<Node> Items { get; set; } = Array.Empty<Node>();

    /// <summary>Scroll direction (default <see cref="CyclicOrientation.Horizontal"/>).</summary>
    public CyclicOrientation Orientation { get; set; } = CyclicOrientation.Horizontal;

    /// <summary>Number of visible slots in the viewport (default 3).</summary>
    public int VisibleItemCount { get; set; } = 3;

    /// <summary>Gap in logical pixels between adjacent slots (default 8).</summary>
    public float Spacing { get; set; } = 8f;

    /// <summary>Controlled leading item index (automatically wrapped into <c>[0, Items.Count)</c>).</summary>
    public int? Offset { get; set; }

    /// <summary>Initial uncontrolled offset (default 0).</summary>
    public int DefaultOffset { get; set; }

    /// <summary>Invoked when the leading item index changes.</summary>
    public Action<int>? OffsetChanged { get; set; }

    /// <summary>Shows compact previous/next wrap-around controls (default true).</summary>
    public bool ShowControls { get; set; } = true;

    /// <summary>Allows pointer drag/swipe gestures across the track (default true).</summary>
    public bool EnableSwipe { get; set; } = true;

    /// <summary>Allows mouse wheel stepping over the track (default false).</summary>
    public bool EnableWheel { get; set; }

    /// <summary>Enables smooth spring slide animation on transitions (default true).</summary>
    public bool AnimateTransitions { get; set; } = true;

    /// <summary>Additional Tailwind classes merged onto the root container.</summary>
    public string? Class { get; set; }

    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    /// <summary>Wraps any integer index into <c>[0, count)</c>.</summary>
    public static int WrapIndex(int index, int count)
    {
        if (count <= 0) return 0;
        int m = index % count;
        return m < 0 ? m + count : m;
    }

    protected override void OnUnmount()
    {
        ReleaseDragCapture();
        _slideOffset.Dispose();
    }

    private void ApplyTrackTransform(double offsetPx)
    {
        if (_trackRef.Current is not { IsAttached: true } trackEl)
        {
            return;
        }

        if (Math.Abs(offsetPx) > 0.05)
        {
            string transform = _lastHorizontal
                ? FormattableString.Invariant($"translate3d({offsetPx:0.##}px, 0, 0)")
                : FormattableString.Invariant($"translate3d(0, {offsetPx:0.##}px, 0)");
            trackEl.SetStyleOverride("transform", transform);
        }
        else
        {
            trackEl.SetStyleOverride("transform", null);
        }
    }

    protected override Node Build()
    {
        _buildCount++;
        var items = Items ?? Array.Empty<Node>();
        int count = items.Count;
        int visible = Math.Max(1, VisibleItemCount);
        float gap = MathF.Max(0f, Spacing);
        int rawOffset = _offset.Sync(Offset, DefaultOffset, OffsetChanged);
        int current = WrapIndex(rawOffset, count);
        bool horizontal = Orientation == CyclicOrientation.Horizontal;
        _lastHorizontal = horizontal;
        _slideOffset.OnUpdate ??= ApplyTrackTransform;

        var motion = AnimateTransitions ? ArcThemeManager.MotionLevel : ArcMotionLevel.Off;
        int slotCount = count == 0 ? 0 : Math.Min(visible, count);

        // Compute zero-frame-flash initial slide offset when stepping between offsets
        double startOffset = _slideOffset.Peek();
        bool offsetChanged = _lastCommittedOffset.HasValue && _lastCommittedOffset.Value != current && count > 1;
        if (offsetChanged && motion == ArcMotionLevel.Full)
        {
            int dir = ResolveStepDirection(_lastCommittedOffset!.Value, current, count, _pendingDirection);
            double pitch = MeasureSlotPitch(horizontal, slotCount, gap);
            if (_hasExplicitStartOffset)
            {
                startOffset = _pendingStartOffset;
            }
            else if (dir != 0)
            {
                // Stepping +1 moves items left, so start positively shifted by +pitch (or -pitch for -1)
                double baseOffset = _slideOffset.IsAnimating ? _slideOffset.Peek() : 0.0;
                startOffset = baseOffset + dir * pitch;
            }
        }

        UseEffect(() =>
        {
            int? prev = _lastCommittedOffset;
            _lastCommittedOffset = current;
            int pendingDir = _pendingDirection;
            bool explicitStart = _hasExplicitStartOffset;
            double explicitOffset = _pendingStartOffset;
            double releaseVel = _pendingReleaseVelocity;
            _pendingDirection = 0;
            _hasExplicitStartOffset = false;
            _pendingStartOffset = 0.0;
            _pendingReleaseVelocity = 0.0;

            if (prev is null || prev.Value == current || count <= 1 || motion != ArcMotionLevel.Full || Root?.Clock is not { } clock)
            {
                if (!_dragging && !_slideOffset.IsAnimating)
                {
                    _slideOffset.Jump(0.0);
                }
                return null;
            }

            int dir = ResolveStepDirection(prev.Value, current, count, pendingDir);
            double pitch = MeasureSlotPitch(horizontal, slotCount, gap);
            double fromPx = explicitStart
                ? explicitOffset
                : (_slideOffset.IsAnimating ? _slideOffset.Peek() : 0.0) + dir * pitch;

            if (Math.Abs(fromPx) <= 0.5 && Math.Abs(releaseVel) <= 1.0)
            {
                _slideOffset.Jump(0.0);
                return null;
            }

            double carryVel = explicitStart ? releaseVel : _slideOffset.Velocity;
            _slideOffset.Jump(fromPx);
            _slideOffset.AnimateTo(clock, 0.0, ArcSpring.Smooth, initialVelocity: carryVel);
            return null;
        }, current, count, slotCount, horizontal, motion);

        var slotNodes = new NodeList(slotCount + 2);
        for (int s = 0; s < slotCount; s++)
        {
            int itemIdx = WrapIndex(current + s, count);
            var slot = new Div
            {
                Key = "slot-" + s.ToString(CultureInfo.InvariantCulture) + "-item-" + itemIdx.ToString(CultureInfo.InvariantCulture),
                Class = horizontal ? "min-w-0 flex-1" : "w-full",
                Children = [items[itemIdx]],
            };
            slot.Attributes["data-slot"] = "arc-cyclic-slot";
            slot.Attributes["data-item-index"] = itemIdx.ToString(CultureInfo.InvariantCulture);
            slotNodes.Add(slot);
        }

        // Seamless off-edge buffer slots when extra distinct items exist (eliminates empty edge gaps during spring/swipe glide!)
        if (count > slotCount && slotCount > 0)
        {
            float totalGaps = MathF.Max(0f, (slotCount - 1) * gap);
            int leadingIdx = WrapIndex(current - 1, count);
            string leadingStyle = horizontal
                ? FormattableString.Invariant(
                    $"position: absolute; top: 0; bottom: 0; right: calc(100% + {gap:0.##}px); width: calc((100% - {totalGaps:0.##}px) / {slotCount});")
                : FormattableString.Invariant(
                    $"position: absolute; left: 0; right: 0; bottom: calc(100% + {gap:0.##}px); height: calc((100% - {totalGaps:0.##}px) / {slotCount});");
            var leadingBuf = new Div
            {
                Key = "buf-lead-" + leadingIdx.ToString(CultureInfo.InvariantCulture),
                Class = "pointer-events-none",
                Style = leadingStyle,
                Children = [items[leadingIdx]],
            };
            leadingBuf.Attributes["data-slot"] = "arc-cyclic-buffer";
            leadingBuf.Attributes["aria-hidden"] = "true";
            slotNodes.Add(leadingBuf);

            if (count > slotCount + 1)
            {
                int trailingIdx = WrapIndex(current + slotCount, count);
                string trailingStyle = horizontal
                    ? FormattableString.Invariant(
                        $"position: absolute; top: 0; bottom: 0; left: calc(100% + {gap:0.##}px); width: calc((100% - {totalGaps:0.##}px) / {slotCount});")
                    : FormattableString.Invariant(
                        $"position: absolute; left: 0; right: 0; top: calc(100% + {gap:0.##}px); height: calc((100% - {totalGaps:0.##}px) / {slotCount});");
                var trailingBuf = new Div
                {
                    Key = "buf-trail-" + trailingIdx.ToString(CultureInfo.InvariantCulture),
                    Class = "pointer-events-none",
                    Style = trailingStyle,
                    Children = [items[trailingIdx]],
                };
                trailingBuf.Attributes["data-slot"] = "arc-cyclic-buffer";
                trailingBuf.Attributes["aria-hidden"] = "true";
                slotNodes.Add(trailingBuf);
            }
        }

        string initialTransformClause = Math.Abs(startOffset) > 0.05
            ? (horizontal
                ? FormattableString.Invariant($" transform: translate3d({startOffset:0.##}px, 0, 0);")
                : FormattableString.Invariant($" transform: translate3d(0, {startOffset:0.##}px, 0);"))
            : "";

        var track = new Div
        {
            Ref = _trackRef,
            Class = horizontal ? "relative flex w-full items-stretch" : "relative flex w-full flex-col items-stretch",
            Style = FormattableString.Invariant($"gap: {gap:0.##}px;") + initialTransformClause,
            Children = slotNodes,
        };
        track.Attributes["data-slot"] = "arc-cyclic-track";

        var viewport = new Div
        {
            Ref = _viewportRef,
            Class = ArcParts.Cn(
                "min-w-0 flex-1 overflow-hidden",
                EnableSwipe && count > 1 ? "select-none cursor-grab active:cursor-grabbing" : null),
            Style = EnableSwipe && count > 1
                ? (horizontal ? "touch-action: pan-y;" : "touch-action: pan-x;")
                : null,
            OnPointerDown = EnableSwipe && count > 1 ? e => HandlePointerDown(e, horizontal) : null,
            OnPointerMove = EnableSwipe && count > 1 ? e => HandlePointerMove(e, horizontal, slotCount, gap) : null,
            OnPointerUp = EnableSwipe && count > 1 ? e => HandlePointerEnd(e, current, count, slotCount, gap, horizontal, cancelled: false) : null,
            OnPointerCancel = EnableSwipe && count > 1 ? e => HandlePointerEnd(e, current, count, slotCount, gap, horizontal, cancelled: true) : null,
            OnWheel = EnableWheel && count > 1 ? e => HandleWheel(e, current, count, horizontal) : null,
            Children = [track],
        };
        viewport.Attributes["data-slot"] = "arc-cyclic-viewport";

        var rootChildren = new NodeList(3);
        if (ShowControls && count > 1)
        {
            var prevBtn = ArcParts.IconButton(
                horizontal ? ArcIcons.ChevronLeft : ArcIcons.ChevronUp,
                "Previous item",
                _ => Step(current, -1, count),
                "size-8 rounded-pill border border-border bg-surface shadow-resting shrink-0 arc-press-96");
            prevBtn.Attributes["data-slot"] = "arc-cyclic-prev";

            var nextBtn = ArcParts.IconButton(
                horizontal ? ArcIcons.ChevronRight : ArcIcons.ChevronDown,
                "Next item",
                _ => Step(current, 1, count),
                "size-8 rounded-pill border border-border bg-surface shadow-resting shrink-0 arc-press-96");
            nextBtn.Attributes["data-slot"] = "arc-cyclic-next";

            rootChildren.Add(prevBtn);
            rootChildren.Add(viewport);
            rootChildren.Add(nextBtn);
        }
        else if (count == 0)
        {
            rootChildren.Add(new UIText("No items") { Class = "py-4 text-center text-xs text-muted w-full" });
        }
        else
        {
            rootChildren.Add(viewport);
        }

        var root = new Div
        {
            TabIndex = 0,
            Role = Role.Region,
            AriaLabel = "Cyclic panel",
            OnKeyDown = e =>
            {
                if (count <= 1) return;
                if ((horizontal && e.Key == "ArrowRight") || (!horizontal && e.Key == "ArrowDown"))
                {
                    e.PreventDefault();
                    Step(current, 1, count);
                }
                else if ((horizontal && e.Key == "ArrowLeft") || (!horizontal && e.Key == "ArrowUp"))
                {
                    e.PreventDefault();
                    Step(current, -1, count);
                }
            },
            Children = rootChildren,
        };
        root.Attributes["data-offset"] = current.ToString(CultureInfo.InvariantCulture);
        root.Attributes["data-orientation"] = Orientation.ToString().ToLowerInvariant();

        return ArcParts.Style(
            root,
            "arc-cyclic-panel",
            horizontal
                ? "flex w-full items-center gap-2 outline-none focus-visible:ring-2 focus-visible:ring-focus-ring rounded-panel"
                : "flex w-full flex-col items-center gap-2 outline-none focus-visible:ring-2 focus-visible:ring-focus-ring rounded-panel",
            Class,
            Rest);
    }

    private void Step(int current, int delta, int count)
    {
        if (count <= 0) return;
        _pendingDirection = Math.Sign(delta);
        _hasExplicitStartOffset = false;
        _offset.Set(WrapIndex(current + delta, count));
    }

    private void HandlePointerDown(PointerEvent e, bool horizontal)
    {
        if (e.DefaultPrevented || e.Button != PointerButtons.Left || e.CurrentTarget is not { } host)
        {
            return;
        }
        _slideOffset.Stop();
        _dragPointerId = e.PointerId;
        _dragCaptureEl = host;
        host.SetPointerCapture(e.PointerId);
        double coord = horizontal ? e.Position.X : e.Position.Y;
        _dragStartCoord = coord - _slideOffset.Peek();
        _lastDragCoord = coord;
        _lastDragTime = e.Timestamp;
        _dragVelocity = 0.0;
        _dragDelta = _slideOffset.Peek();
        _dragging = true;
    }

    private void HandlePointerMove(PointerEvent e, bool horizontal, int slotCount, float gap)
    {
        if (!_dragging || _dragPointerId != e.PointerId)
        {
            return;
        }

        double coord = horizontal ? e.Position.X : e.Position.Y;
        double dt = (e.Timestamp - _lastDragTime).TotalSeconds;
        if (dt > 0.001 && dt < 0.25)
        {
            double instVel = (coord - _lastDragCoord) / dt;
            _dragVelocity = _dragVelocity * 0.4 + instVel * 0.6;
        }
        _lastDragCoord = coord;
        _lastDragTime = e.Timestamp;

        double pitch = MeasureSlotPitch(horizontal, slotCount, gap);
        double rawDelta = coord - _dragStartCoord;
        // Clamp drag to slightly over one slot pitch for tactile control
        double maxDrag = Math.Max(48.0, pitch * 1.15);
        _dragDelta = Math.Clamp(rawDelta, -maxDrag, maxDrag);

        // Zero-rebuild imperative track translation
        _slideOffset.Jump(_dragDelta);
    }

    private void HandlePointerEnd(PointerEvent e, int current, int count, int slotCount, float gap, bool horizontal, bool cancelled)
    {
        if (!_dragging || _dragPointerId != e.PointerId)
        {
            return;
        }

        double delta = _dragDelta;
        double vel = _dragVelocity;
        ReleaseDragCapture();

        double pitch = MeasureSlotPitch(horizontal, slotCount, gap);
        double threshold = Math.Max(24.0, pitch * 0.24);
        int stepDelta = 0;

        if (!cancelled)
        {
            if (delta <= -threshold || vel <= -FlickVelocityThreshold)
            {
                stepDelta = 1;
            }
            else if (delta >= threshold || vel >= FlickVelocityThreshold)
            {
                stepDelta = -1;
            }
        }

        if (stepDelta != 0)
        {
            _pendingDirection = stepDelta;
            _hasExplicitStartOffset = true;
            _pendingStartOffset = delta + stepDelta * pitch;
            _pendingReleaseVelocity = vel;
            _offset.Set(WrapIndex(current + stepDelta, count));
            return;
        }

        // Snap smoothly back to 0 without rebuilding VDOM
        var motion = AnimateTransitions ? ArcThemeManager.MotionLevel : ArcMotionLevel.Off;
        if (motion == ArcMotionLevel.Full && Root?.Clock is { } clock && Math.Abs(delta) > 0.5)
        {
            _slideOffset.AnimateTo(clock, 0.0, ArcSpring.Smooth, initialVelocity: vel);
        }
        else
        {
            _slideOffset.Jump(0.0);
        }
    }

    private void HandleWheel(WheelEvent e, int current, int count, bool horizontal)
    {
        double primary = horizontal
            ? (Math.Abs(e.DeltaX) >= Math.Abs(e.DeltaY) ? e.DeltaX : e.DeltaY)
            : e.DeltaY;
        if (Math.Abs(primary) < 4.0) return;
        e.PreventDefault();
        Step(current, primary > 0 ? 1 : -1, count);
    }

    private void ReleaseDragCapture()
    {
        if (_dragPointerId is { } pid && _dragCaptureEl is { } el)
        {
            el.ReleasePointerCapture(pid);
        }
        _dragPointerId = null;
        _dragCaptureEl = null;
        _dragging = false;
    }

    private double MeasureSlotPitch(bool horizontal, int slotCount, float gap)
    {
        if (slotCount <= 0) return 160.0;
        if (_viewportRef.Current is { IsAttached: true } vp && vp.BoundingRect.IsFinite)
        {
            double extent = horizontal ? vp.BoundingRect.Width : vp.BoundingRect.Height;
            if (extent > 8.0)
            {
                return (extent + gap) / slotCount;
            }
        }
        return 160.0 + gap;
    }

    private static int ResolveStepDirection(int prev, int next, int count, int explicitDir)
    {
        if (explicitDir != 0) return Math.Sign(explicitDir);
        if (count <= 1 || prev == next) return 0;
        int forward = WrapIndex(next - prev, count);
        int backward = WrapIndex(prev - next, count);
        return forward <= backward ? 1 : -1;
    }
}
