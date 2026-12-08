using System;
using System.Globalization;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;

namespace AwA.Arc;

/// <summary>
/// Interactive slide carousel with a framed viewport, circular previous/next navigation arrows,
/// keyboard arrow support, and pill dot indicators.
/// </summary>
public sealed partial class Carousel : Component
{
    private readonly State<int?> _uncontrolledIndex = new((int?)null);
    private int _prevIndex = -1;
    private int _lastDirection = 1;

    public NodeList? Slides { get; set; }
    public int? CurrentIndex { get; set; }
    public int DefaultIndex { get; set; }
    public Action<int>? CurrentIndexChanged { get; set; }
    public bool ShowArrows { get; set; } = true;
    public bool ShowDots { get; set; } = true;
    public string? Class { get; set; }
    public AttributeDictionary? Rest { get; set; }

    protected override Node Build()
    {
        var slides = Slides;
        int count = slides?.Count ?? 0;
        int rawIndex = CurrentIndex ?? _uncontrolledIndex.Value ?? DefaultIndex;
        int activeIndex = count > 0 ? Math.Clamp(rawIndex, 0, count - 1) : 0;

        var motion = ArcThemeManager.MotionLevel;
        bool fullMotion = motion == ArcMotionLevel.Full;

        int direction = _lastDirection;
        bool animateSlide = false;
        if (_prevIndex >= 0 && _prevIndex != activeIndex)
        {
            // Wrap-aware direction detection
            int forwardDist = (activeIndex - _prevIndex + count) % count;
            int backwardDist = (_prevIndex - activeIndex + count) % count;
            direction = forwardDist <= backwardDist ? 1 : -1;
            animateSlide = motion != ArcMotionLevel.Off;
        }

        UseEffect(() =>
        {
            if (_prevIndex >= 0 && _prevIndex != activeIndex)
            {
                _lastDirection = direction;
            }
            _prevIndex = activeIndex;
            return null;
        }, activeIndex, direction);

        var viewportChildren = new NodeList(3);
        if (count > 0 && slides is not null)
        {
            string? slideAnim = !animateSlide
                ? null
                : fullMotion
                    ? (direction >= 0 ? "animate-arc-tab-next" : "animate-arc-tab-prev")
                    : "animate-arc-fade-in";

            var slideHost = new Div
            {
                Key = activeIndex,
                Class = ArcParts.Cn("w-full", slideAnim),
                Children = [slides[activeIndex]],
            };
            slideHost.Attributes["data-slot"] = "arc-carousel-slide";
            viewportChildren.Add(slideHost);
        }

        if (ShowArrows && count > 1)
        {
            var prevBtn = new UIButton
            {
                Class = "absolute left-3 top-1/2 -translate-y-1/2 inline-flex size-9 items-center justify-center rounded-pill border border-border bg-surface-raised/90 text-foreground shadow-raised arc-press-96 hover:bg-surface-raised cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
                OnClick = _ => GoTo(activeIndex - 1, count),
                Children = [ArcParts.Glyph(ArcIcons.ChevronLeft, "size-4 pointer-events-none")],
            };
            prevBtn.Attributes["type"] = "button";
            prevBtn.Attributes["aria-label"] = "Previous slide";

            var nextBtn = new UIButton
            {
                Class = "absolute right-3 top-1/2 -translate-y-1/2 inline-flex size-9 items-center justify-center rounded-pill border border-border bg-surface-raised/90 text-foreground shadow-raised arc-press-96 hover:bg-surface-raised cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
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
            Class = "relative w-full overflow-hidden rounded-panel border border-border bg-surface shadow-resting",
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
