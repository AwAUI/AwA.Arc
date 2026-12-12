using System;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using AwA.Arc.Gestures;
using AwA.Arc.Motion;
using AwAUI.Platform;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;

namespace AwA.Arc;

/// <summary>
/// Interactive Arc slide carousel with a continuous horizontal spring track (<see cref="ArcMotionPresets.Smooth"/>),
/// zero-rebuild imperative <c>translate3d</c> glides, pointer drag-to-swipe with <see cref="RubberBand"/> edge
/// overscroll, circular previous/next navigation arrows, keyboard arrow support, and morphing pill dot indicators.
/// </summary>
[SuppressMessage("Design", "CA1001:Types that own disposable fields should be disposable", Justification = "MotionValue is disposed in Component.OnUnmount.")]
public sealed partial class Carousel : Component
{
    private const double DragThresholdPx = 5.0;
    private const double FlickVelocityPxPerSec = 320.0;

    private readonly State<int?> _uncontrolledIndex = new((int?)null);
    private readonly MotionValue _trackX = new(0.0);
    private readonly Ref<Element> _viewportRef = new();
    private readonly Ref<Element> _trackRef = new();

    private int _prevIndex = -1;
    private double _viewportWidth;
    private long _dragPointerId = -1;
    private bool _dragging;
    private double _dragStartX;
    private double _dragBaseTrackX;
    private double _lastPointerX;
    private TimeSpan _lastPointerTime;
    private double _dragVelocityX;
    private double _pendingReleaseVelocity;
    private int _buildCount;

    public NodeList? Slides { get; set; }
    public int? CurrentIndex { get; set; }
    public int DefaultIndex { get; set; }
    public Action<int>? CurrentIndexChanged { get; set; }
    public bool ShowArrows { get; set; } = true;
    public bool ShowDots { get; set; } = true;
    public string? Class { get; set; }
    public AttributeDictionary? Rest { get; set; }

    internal int BuildCount => _buildCount;
    internal bool IsAnimating => _trackX.IsAnimating;

    protected override void OnUnmount()
    {
        if (_dragPointerId >= 0)
        {
            _viewportRef.Current?.ReleasePointerCapture(_dragPointerId);
        }
        _dragPointerId = -1;
        _dragging = false;
        _trackX.Dispose();
    }

    private void ApplyTrackTransform(double x)
    {
        if (_trackRef.Current is { IsAttached: true } trackEl)
        {
            trackEl.SetStyleOverride("transform", FormattableString.Invariant($"translate3d({x:0.##}px, 0, 0)"));
        }
    }

    private double MeasureViewportWidth()
    {
        if (_viewportRef.Current is { IsAttached: true } vp)
        {
            var rect = vp.BoundingRect;
            if (!rect.IsFinite || rect.Width <= 1f) rect = vp.GetBoundingClientRect();
            if (rect.IsFinite && rect.Width > 1f)
            {
                _viewportWidth = rect.Width;
                return rect.Width;
            }
        }
        return _viewportWidth;
    }

    protected override Node Build()
    {
        _buildCount++;
        _trackX.OnUpdate ??= ApplyTrackTransform;

        var slides = Slides;
        int count = slides?.Count ?? 0;
        int rawIndex = CurrentIndex ?? _uncontrolledIndex.Value ?? DefaultIndex;
        int activeIndex = count > 0 ? Math.Clamp(rawIndex, 0, count - 1) : 0;

        var motion = ArcThemeManager.MotionLevel;

        UseEffect(() =>
        {
            void SyncPosition(bool animate)
            {
                if (!IsMounted || _dragging) return;
                double w = MeasureViewportWidth();
                if (w <= 1.0) return;

                double targetX = -activeIndex * w;
                double releaseVel = _pendingReleaseVelocity;
                _pendingReleaseVelocity = 0.0;

                if (!animate || motion != ArcMotionLevel.Full || Root?.Clock is not { } clock)
                {
                    _trackX.Jump(targetX);
                }
                else
                {
                    _trackX.AnimateTo(clock, targetX, ArcSpring.Smooth, initialVelocity: Math.Abs(releaseVel) > 1.0 ? releaseVel : null);
                }
            }

            bool indexChanged = _prevIndex >= 0 && _prevIndex != activeIndex;
            _prevIndex = activeIndex;

            if (Root is { } root)
            {
                Action<UIRoot> onLayout = _ =>
                {
                    if (_dragging || _trackX.IsAnimating) return;
                    double prevW = _viewportWidth;
                    double w = MeasureViewportWidth();
                    if (w > 1.0 && Math.Abs(w - prevW) > 0.5)
                    {
                        _trackX.Jump(-activeIndex * w);
                    }
                };
                root.LayoutCompleted += onLayout;
                root.RequestAfterLayout(() => SyncPosition(animate: indexChanged));
                if (_viewportWidth > 1.0)
                {
                    SyncPosition(animate: indexChanged);
                }
                return () => root.LayoutCompleted -= onLayout;
            }

            SyncPosition(animate: indexChanged);
            return null;
        }, activeIndex, count, motion);

        var viewportChildren = new NodeList(3);
        if (count > 0 && slides is not null)
        {
            var slideNodes = new NodeList(count);
            for (int i = 0; i < count; i++)
            {
                bool isActive = i == activeIndex;
                var slideHost = new Div
                {
                    Key = i,
                    Class = "w-full shrink-0",
                    Children = [slides[i]],
                };
                // Keep FindBySlot("arc-carousel-slide") resolving to the active slide for backward compatibility
                slideHost.Attributes["data-slot"] = isActive ? "arc-carousel-slide" : "arc-carousel-slide-item";
                slideHost.Attributes["data-active"] = isActive ? "true" : "false";
                if (!isActive)
                {
                    slideHost.Attributes["aria-hidden"] = "true";
                }
                slideNodes.Add(slideHost);
            }

            string initialTransform = _viewportWidth > 1.0
                ? FormattableString.Invariant($"transform: translate3d({_trackX.Peek():0.##}px, 0, 0);")
                : FormattableString.Invariant($"transform: translate3d({-activeIndex * 100}%, 0, 0);");

            var track = new Div
            {
                Ref = _trackRef,
                Class = "flex w-full",
                Style = initialTransform,
                Children = slideNodes,
            };
            track.Attributes["data-slot"] = "arc-carousel-track";
            viewportChildren.Add(track);
        }

        if (ShowArrows && count > 1)
        {
            var prevBtn = new UIButton
            {
                Class = "absolute left-3 top-1/2 -translate-y-1/2 z-10 inline-flex size-9 items-center justify-center rounded-pill border border-border bg-surface-raised/90 text-foreground shadow-raised arc-press-96 hover:bg-surface-raised cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
                OnPointerDown = e => e.StopPropagation(),
                OnClick = _ => GoTo(activeIndex - 1, count),
                Children = [ArcParts.Glyph(ArcIcons.ChevronLeft, "size-4 pointer-events-none")],
            };
            prevBtn.Attributes["type"] = "button";
            prevBtn.Attributes["aria-label"] = "Previous slide";

            var nextBtn = new UIButton
            {
                Class = "absolute right-3 top-1/2 -translate-y-1/2 z-10 inline-flex size-9 items-center justify-center rounded-pill border border-border bg-surface-raised/90 text-foreground shadow-raised arc-press-96 hover:bg-surface-raised cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
                OnPointerDown = e => e.StopPropagation(),
                OnClick = _ => GoTo(activeIndex + 1, count),
                Children = [ArcParts.Glyph(ArcIcons.ChevronRight, "size-4 pointer-events-none")],
            };
            nextBtn.Attributes["type"] = "button";
            nextBtn.Attributes["aria-label"] = "Next slide";

            viewportChildren.Add(prevBtn);
            viewportChildren.Add(nextBtn);
        }

        var viewport = new Div
        {
            Ref = _viewportRef,
            Class = "relative w-full overflow-hidden rounded-panel border border-border bg-surface shadow-resting select-none",
            OnPointerDown = e => HandlePointerDown(e, count),
            OnPointerMove = e => HandlePointerMove(e, count),
            OnPointerUp = e => HandlePointerUp(e, activeIndex, count),
            OnPointerCancel = e => CancelPointerDrag(e, activeIndex),
            Children = viewportChildren,
        };
        viewport.Attributes["data-slot"] = "arc-carousel-viewport";

        var rootChildren = new NodeList(2);
        rootChildren.Add(viewport);

        if (ShowDots && count > 1)
        {
            var dots = new NodeList(count);
            for (int i = 0; i < count; i++)
            {
                int target = i;
                bool active = i == activeIndex;
                var dot = new UIButton
                {
                    Class = ArcParts.Cn(
                        "h-2 rounded-pill transition-[width,background-color] duration-[467ms] ease-[var(--ease-arc-snappy)] cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
                        active
                            ? "w-6 bg-control-on"
                            : "w-2 bg-control-track hover:bg-control-track-hover"),
                    OnClick = _ => GoTo(target, count),
                };
                dot.Attributes["type"] = "button";
                dot.Attributes["aria-label"] = "Go to slide " + (i + 1).ToString(CultureInfo.InvariantCulture);
                dot.Attributes["aria-current"] = active ? "true" : "false";
                dots.Add(dot);
            }

            var dotBar = new Div
            {
                Class = "flex items-center justify-center gap-2 mt-3",
                Children = dots,
            };
            dotBar.Attributes["data-slot"] = "arc-carousel-dots";
            rootChildren.Add(dotBar);
        }

        var root = new Div
        {
            TabIndex = 0,
            OnKeyDown = e =>
            {
                if (count <= 1) return;
                if (string.Equals(e.Key, "ArrowLeft", StringComparison.Ordinal))
                {
                    e.PreventDefault();
                    GoTo(activeIndex - 1, count);
                }
                else if (string.Equals(e.Key, "ArrowRight", StringComparison.Ordinal))
                {
                    e.PreventDefault();
                    GoTo(activeIndex + 1, count);
                }
            },
            Children = rootChildren,
        };

        return ArcParts.Style(
            root,
            "arc-carousel",
            "flex flex-col outline-none",
            Class,
            Rest);
    }

    private void HandlePointerDown(PointerEvent e, int count)
    {
        if (count <= 1 || e.DefaultPrevented) return;
        if (e.Button != PointerButtons.Left && e.PointerType == PointerType.Mouse) return;
        if (_viewportRef.Current is not { IsAttached: true } vp) return;

        double w = MeasureViewportWidth();
        if (w <= 1.0) return;

        vp.SetPointerCapture(e.PointerId);
        _dragPointerId = e.PointerId;
        _dragging = false;
        _dragStartX = e.Position.X;
        _lastPointerX = e.Position.X;
        _lastPointerTime = Root?.Clock?.Now ?? TimeSpan.Zero;
        _dragVelocityX = 0.0;
        _trackX.Stop();
        _dragBaseTrackX = _trackX.Peek();
    }

    private void HandlePointerMove(PointerEvent e, int count)
    {
        if (_dragPointerId != e.PointerId || count <= 1) return;
        double w = _viewportWidth > 1.0 ? _viewportWidth : MeasureViewportWidth();
        if (w <= 1.0) return;

        double dx = e.Position.X - _dragStartX;
        if (!_dragging)
        {
            if (Math.Abs(dx) < DragThresholdPx) return;
            _dragging = true;
        }

        var now = Root?.Clock?.Now ?? TimeSpan.Zero;
        double dt = (now - _lastPointerTime).TotalSeconds;
        if (dt <= 0.001) dt = 0.016;
        double instantV = (e.Position.X - _lastPointerX) / dt;
        _dragVelocityX = _dragVelocityX * 0.4 + instantV * 0.6;
        _lastPointerX = e.Position.X;
        _lastPointerTime = now;

        double rawX = _dragBaseTrackX + dx;
        double minX = -(count - 1) * w;
        double maxX = 0.0;
        double clampedX = rawX > maxX
            ? maxX + RubberBand.Apply(rawX - maxX, w)
            : rawX < minX
                ? minX - RubberBand.Apply(minX - rawX, w)
                : rawX;

        // Zero-rebuild imperative track update while dragging
        _trackX.Jump(clampedX);
    }

    private void HandlePointerUp(PointerEvent e, int activeIndex, int count)
    {
        if (_dragPointerId != e.PointerId) return;
        bool wasDragging = _dragging;
        ReleasePointerDrag(e);
        if (!wasDragging || count <= 1) return;

        double w = _viewportWidth > 1.0 ? _viewportWidth : MeasureViewportWidth();
        if (w <= 1.0) return;

        double currentX = _trackX.Peek();
        double vel = _dragVelocityX;
        int target = activeIndex;

        double deltaFromActive = currentX - (-activeIndex * w);
        if (vel < -FlickVelocityPxPerSec || deltaFromActive < -w * 0.22)
        {
            target = Math.Min(count - 1, activeIndex + 1);
        }
        else if (vel > FlickVelocityPxPerSec || deltaFromActive > w * 0.22)
        {
            target = Math.Max(0, activeIndex - 1);
        }

        if (target != activeIndex)
        {
            _pendingReleaseVelocity = vel;
            GoTo(target, count);
        }
        else
        {
            if (ArcThemeManager.Peek().MotionLevel == ArcMotionLevel.Full && Root?.Clock is { } clock)
            {
                _trackX.AnimateTo(clock, -activeIndex * w, ArcSpring.Smooth, initialVelocity: vel);
            }
            else
            {
                _trackX.Jump(-activeIndex * w);
            }
        }
    }

    private void CancelPointerDrag(PointerEvent e, int activeIndex)
    {
        if (_dragPointerId != e.PointerId) return;
        bool wasDragging = _dragging;
        ReleasePointerDrag(e);
        if (!wasDragging) return;

        double w = _viewportWidth > 1.0 ? _viewportWidth : MeasureViewportWidth();
        if (w <= 1.0) return;
        if (ArcThemeManager.Peek().MotionLevel == ArcMotionLevel.Full && Root?.Clock is { } clock)
        {
            _trackX.AnimateTo(clock, -activeIndex * w, ArcSpring.Smooth);
        }
        else
        {
            _trackX.Jump(-activeIndex * w);
        }
    }

    private void ReleasePointerDrag(PointerEvent e)
    {
        long id = _dragPointerId;
        _dragPointerId = -1;
        _dragging = false;
        if (_viewportRef.Current is { } vp && vp.HasPointerCapture(id))
        {
            vp.ReleasePointerCapture(id);
        }
    }

    private void GoTo(int target, int count)
    {
        if (count <= 0) return;
        int wrapped = ((target % count) + count) % count;
        if (CurrentIndex is null)
        {
            _uncontrolledIndex.Value = wrapped;
        }
        CurrentIndexChanged?.Invoke(wrapped);
    }
}
