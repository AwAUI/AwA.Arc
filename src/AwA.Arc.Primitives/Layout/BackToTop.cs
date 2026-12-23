using System;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using AwA.Arc.Motion;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Tailwind;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc;

/// <summary>Corner of a scroll container or viewport where <see cref="BackToTop"/> sits.</summary>
public enum BackToTopPlacement
{
    BottomRight,
    BottomLeft,
    TopRight,
    TopLeft,
}

/// <summary>
/// Floating action button that appears once scroll offset passes <see cref="Threshold"/>
/// and smoothly springs back to top when clicked. Supports direct <see cref="ScrollController"/>
/// attachment (zero parent rebuilds while scrolling), optional circular scroll-progress ring,
/// and smooth interruptible spring return.
/// </summary>
[SuppressMessage("Design", "CA1001:Types that own disposable fields should be disposable", Justification = "MotionValue is disposed in Component.OnUnmount.")]
public sealed partial class BackToTop : Component
{
    private static readonly Cva<BackToTopPlacement> s_placement = new(
        "z-30",
        new System.Collections.Generic.Dictionary<BackToTopPlacement, string>
        {
            [BackToTopPlacement.BottomRight] = "bottom-4 right-4",
            [BackToTopPlacement.BottomLeft] = "bottom-4 left-4",
            [BackToTopPlacement.TopRight] = "top-4 right-4",
            [BackToTopPlacement.TopLeft] = "top-4 left-4",
        });

    private State<bool> _scrollShown => field ??= new(false);
    private MotionValue _scrollMotion => field ??= new(0.0);
    private Ref<Element> _progressSurfaceRef => field ??= new();
    private PathBuilder _arcPath => field ??= new();
    private Action<DrawingSurfacePaintContext>? _paintProgressDelegate;
    private ScrollController? _activeScroller;
    private double _progressFraction;
    private double _expectedScrollY = double.NaN;
    private int _buildCount;

    internal int BuildCount => _buildCount;
    internal bool IsScrollingToTop => _scrollMotion.IsAnimating;
    internal double ProgressFraction => _progressFraction;

    /// <summary>Current vertical scroll offset in logical pixels (used when <see cref="ScrollController"/> is null).</summary>
    public double ScrollOffset { get; set; }

    /// <summary>
    /// Optional <see cref="ScrollController"/> to observe directly. Eliminates per-pixel parent rebuilds during
    /// scrolling, drives the optional progress ring at 60fps via <see cref="DrawingSurfaceElement.InvalidatePaint"/>,
    /// and enables built-in smooth spring scroll-to-top.
    /// </summary>
    public ScrollController? ScrollController { get; set; }

    /// <summary>Scroll threshold in logical pixels above which the button becomes visible (default 200).</summary>
    public double Threshold { get; set; } = 200.0;

    /// <summary>Optional explicit visibility override. When null, computed from scroll offset vs <see cref="Threshold"/>.</summary>
    public bool? Visible { get; set; }

    /// <summary>Corner placement inside the positioning host (default <see cref="BackToTopPlacement.BottomRight"/>).</summary>
    public BackToTopPlacement Placement { get; set; } = BackToTopPlacement.BottomRight;

    /// <summary>Uses viewport-fixed positioning when true; container-absolute positioning when false (default false).</summary>
    public bool Fixed { get; set; }

    /// <summary>Optional short label rendered next to the upward arrow (turns the circle into a pill).</summary>
    public string? Label { get; set; }

    /// <summary>Displays a subtle circular accent scroll-progress ring around icon-only buttons when bound to <see cref="ScrollController"/> (default false).</summary>
    public bool ShowProgress { get; set; }

    /// <summary>Uses smooth spring physics when scrolling <see cref="ScrollController"/> back to top (default true).</summary>
    public bool SmoothScroll { get; set; } = true;

    /// <summary>Control size scale (default <see cref="ControlSize.Medium"/>).</summary>
    public ControlSize Size { get; set; } = ControlSize.Medium;

    /// <summary>Invoked when the user clicks the button to scroll back to top.</summary>
    public Action? OnScrollToTop { get; set; }

    /// <summary>Additional Tailwind classes merged onto the button.</summary>
    public string? Class { get; set; }

    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override void OnUnmount()
    {
        _scrollMotion.Dispose();
        _activeScroller = null;
    }

    private void ApplyProgrammaticScroll(double y)
    {
        if (_activeScroller is not { } sc || !IsMounted) return;
        double maxY = Math.Max(0.0, sc.MaxOffset.Y);
        double clamped = Math.Clamp(y, 0.0, maxY);
        _expectedScrollY = clamped;
        sc.JumpTo(sc.OffsetX, clamped);
    }

    protected override Node Build()
    {
        _buildCount++;
        var scroller = ScrollController;
        _activeScroller = scroller;
        _scrollMotion.OnUpdate ??= ApplyProgrammaticScroll;
        double threshold = Threshold;
        bool showProgress = ShowProgress;

        UseEffect(() =>
        {
            if (scroller is null)
            {
                if (_scrollShown.Peek()) _scrollShown.Value = false;
                return null;
            }

            void SyncFromScroller()
            {
                if (!IsMounted) return;
                if (_scrollMotion.IsAnimating && !double.IsNaN(_expectedScrollY)
                    && Math.Abs(scroller.OffsetY - _expectedScrollY) > 2.5)
                {
                    _expectedScrollY = double.NaN;
                    _scrollMotion.Stop();
                }
                else if (!_scrollMotion.IsAnimating)
                {
                    _expectedScrollY = double.NaN;
                }

                double y = scroller.OffsetY;
                double maxY = scroller.MaxOffset.Y;
                double frac = maxY > 0.5 ? Math.Clamp(y / maxY, 0.0, 1.0) : (y >= threshold ? 1.0 : 0.0);
                if (Math.Abs(frac - _progressFraction) > 0.002)
                {
                    _progressFraction = frac;
                    if (showProgress)
                    {
                        (_progressSurfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
                    }
                }

                bool shouldShow = y >= threshold;
                if (shouldShow != _scrollShown.Peek())
                {
                    _scrollShown.Value = shouldShow;
                }
            }

            Action<ScrollEvent> onScrolled = _ => SyncFromScroller();
            scroller.Scrolled += onScrolled;
            SyncFromScroller();
            Root?.RequestAfterLayout(SyncFromScroller);

            return () => scroller.Scrolled -= onScrolled;
        }, scroller, threshold, showProgress);

        bool shown = Visible ?? (scroller is not null ? _scrollShown.Value : ScrollOffset >= threshold);
        bool hasLabel = !string.IsNullOrEmpty(Label);

        string sizeClass = (Size, hasLabel) switch
        {
            (ControlSize.Small, false) => "size-8",
            (ControlSize.Large, false) => "size-11",
            (_, false) => "size-10",
            (ControlSize.Small, true) => "h-8 px-3 text-xs",
            (ControlSize.Large, true) => "h-11 px-4 text-sm",
            (_, true) => "h-10 px-3.5 text-xs",
        };

        var children = new NodeList(3);
        if (showProgress && !hasLabel)
        {
            _paintProgressDelegate ??= PaintProgressRing;
            var ring = new DrawingSurface(_paintProgressDelegate)
            {
                Ref = _progressSurfaceRef,
                Class = "pointer-events-none absolute inset-0 block size-full",
                ClipToBounds = false,
            };
            ring.Attributes["aria-hidden"] = "true";
            ring.Attributes["data-slot"] = "arc-back-to-top-progress";
            children.Add(ring);
        }

        children.Add(ArcParts.Glyph(ArcIcons.ArrowUp, "relative z-10 size-4 shrink-0 pointer-events-none"));
        if (hasLabel)
        {
            children.Add(new UIText(Label!) { Class = "relative z-10 font-medium" });
        }

        var btn = new UIButton
        {
            Disabled = !shown,
            OnClick = _ => HandleClick(scroller),
            Children = children,
        };
        btn.Attributes["type"] = "button";
        btn.Attributes["aria-label"] = hasLabel ? Label! : "Back to top";
        btn.Attributes["data-shown"] = shown ? "true" : "false";
        btn.Attributes["data-placement"] = Placement.ToString().ToLowerInvariant();
        btn.Attributes["data-threshold"] = threshold.ToString("0.##", CultureInfo.InvariantCulture);

        string defaults = ArcParts.Cn(
            Fixed ? "fixed" : "absolute",
            s_placement.Of(Placement),
            sizeClass,
            "inline-flex items-center justify-center gap-1.5 rounded-pill border border-border bg-surface-raised text-foreground shadow-floating hover:border-border-strong hover:bg-surface-muted arc-press-96 outline-none focus-visible:ring-2 focus-visible:ring-focus-ring cursor-pointer");

        string visibilityClass = shown
            ? "opacity-100 translate-y-0 scale-100 pointer-events-auto"
            : "opacity-0 translate-y-2 scale-95 pointer-events-none";

        return ArcParts.Style(
            btn,
            "arc-back-to-top",
            ArcParts.Cn(defaults, visibilityClass),
            Class,
            Rest);
    }

    private void HandleClick(ScrollController? scroller)
    {
        if (scroller is not null)
        {
            double startY = scroller.OffsetY;
            if (SmoothScroll &&
                ArcThemeManager.Peek().MotionLevel == ArcMotionLevel.Full &&
                Root?.Clock is { } clock &&
                startY > 0.5)
            {
                _expectedScrollY = startY;
                _scrollMotion.Jump(startY);
                _scrollMotion.AnimateTo(clock, 0.0, ArcSpring.Smooth);
            }
            else
            {
                _expectedScrollY = double.NaN;
                _scrollMotion.Stop();
                scroller.JumpTo(scroller.OffsetX, 0.0);
            }
        }

        OnScrollToTop?.Invoke();
    }

    private void PaintProgressRing(DrawingSurfacePaintContext ctx)
    {
        double frac = Math.Clamp(_progressFraction, 0.0, 1.0);
        if (frac <= 0.005) return;

        var box = ctx.ContentBox;
        float r = MathF.Min(box.Width, box.Height) * 0.5f - 1.25f;
        if (r <= 4f) return;

        float cx = box.Center.X;
        float cy = box.Center.Y;
        const int segments = 48;
        int steps = Math.Max(2, (int)MathF.Ceiling((float)frac * segments));
        float totalSweep = (float)(frac * Math.PI * 2.0);
        float startAngle = -MathF.PI * 0.5f;

        _arcPath.Clear();
        for (int i = 0; i <= steps; i++)
        {
            float angle = startAngle + totalSweep * (i / (float)steps);
            float x = cx + MathF.Cos(angle) * r;
            float y = cy + MathF.Sin(angle) * r;
            if (i == 0) _arcPath.MoveTo(x, y);
            else _arcPath.LineTo(x, y);
        }

        var tokens = ArcThemeManager.PeekTokens();
        ctx.DrawingContext.StrokePath(_arcPath.ToPathShared(), tokens.Accent, new Stroke(2f, StrokeCap.Round));
    }
}
