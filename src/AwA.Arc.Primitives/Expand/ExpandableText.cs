using System;
using System.Diagnostics.CodeAnalysis;
using AwA.Arc.Motion;
using AwAUI.Controls.Primitives;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc;

/// <summary>
/// Long-copy disclosure block that clamps smoothly to <see cref="Lines"/> lines with a soft bottom fade mask,
/// springs cleanly to full height on <see cref="ArcSpring.Smooth"/> (interruptible mid-flight), and morphs its
/// Show more / Show less toggle with <see cref="ArcBlurSwap"/> and a spring-rotated chevron.
/// </summary>
[SuppressMessage("Design", "CA1001:Types that own disposable fields should be disposable", Justification = "MotionValue is disposed in Component.OnUnmount.")]
public sealed partial class ExpandableText : Component
{
    // text-sm (14px) * leading-relaxed (1.625) = 22.75px per line
    private const double LineHeightPx = 22.75;

    private ControllableState<bool> _expanded => field ??= new();
    private MotionValue _height => field ??= new(0);
    private State<bool> _animating => field ??= new(false);
    private State<double> _measuredFullHeight => field ??= new(0);
    private Ref<Element> _textRef => field ??= new();
    private Ref<Element> _viewportRef => field ??= new();

    private bool? _lastOpen;
    private int _buildCount;

    internal int BuildCount => _buildCount;
    internal bool IsAnimating => _height.IsAnimating;

    public string Text { get; set; } = "";
    public int Lines { get; set; } = 3;
    public int PreviewLength { get; set; } = 160;
    public bool IsFadeEnabled { get; set; } = true;
    public string MoreLabel { get; set; } = "Show more";
    public string LessLabel { get; set; } = "Show less";
    public bool? Expanded { get; set; }
    public bool DefaultExpanded { get; set; }
    public Action<bool>? ExpandedChanged { get; set; }
    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override void OnUnmount()
    {
        _height.Dispose();
    }

    private void ApplyHeightOverride(double h)
    {
        _viewportRef.Current?.SetStyleOverride("height", FormattableString.Invariant($"{Math.Max(0.0, h):0.##}px"));
    }

    private void ClearHeightOverride()
    {
        _viewportRef.Current?.SetStyleOverride("height", null);
    }

    protected override Node Build()
    {
        _buildCount++;
        _height.OnUpdate ??= ApplyHeightOverride;
        bool open = _expanded.Sync(Expanded, DefaultExpanded, ExpandedChanged);
        var motion = ArcThemeManager.MotionLevel;
        string text = Text ?? "";
        int lines = Math.Max(1, Lines);
        double collapsedHeight = lines * LineHeightPx;

        UseEffect(() =>
        {
            double MeasureFull()
            {
                if (!IsMounted || _textRef.Current is not { IsAttached: true } el) return 0;
                var rect = el.BoundingRect;
                if (!rect.IsFinite || rect.Height <= 0f) rect = el.GetBoundingClientRect();
                return rect.IsFinite ? rect.Height : 0;
            }

            if (_lastOpen is null)
            {
                _lastOpen = open;
                Root?.RequestAfterLayout(() =>
                {
                    if (!IsMounted) return;
                    double h = MeasureFull();
                    if (h > 0.5 && Math.Abs(_measuredFullHeight.Peek() - h) > 0.5)
                    {
                        _measuredFullHeight.Value = h;
                    }
                });
                return null;
            }

            bool prevOpen = _lastOpen.Value;
            _lastOpen = open;

            if (prevOpen == open)
            {
                Root?.RequestAfterLayout(() =>
                {
                    if (!IsMounted) return;
                    double h = MeasureFull();
                    if (h > 0.5 && Math.Abs(_measuredFullHeight.Peek() - h) > 0.5)
                    {
                        _measuredFullHeight.Value = h;
                    }
                });
                return null;
            }

            var clock = Root?.Clock;
            double fullH = MeasureFull();
            if (fullH <= 0.5) fullH = _measuredFullHeight.Peek();
            if (fullH > 0.5 && Math.Abs(_measuredFullHeight.Peek() - fullH) > 0.5)
            {
                _measuredFullHeight.Value = fullH;
            }

            if (motion != ArcMotionLevel.Full || clock is null || fullH <= collapsedHeight + 1.0)
            {
                _height.Stop();
                ClearHeightOverride();
                _animating.Value = false;
                return null;
            }

            double fromH = _animating.Peek()
                ? _height.Peek()
                : (open ? collapsedHeight : fullH);
            double targetH = open ? fullH : collapsedHeight;

            if (!_animating.Peek())
            {
                _height.Jump(fromH);
            }
            _animating.Value = true;

            bool cancelled = false;
            _height.AnimateTo(clock, targetH, ArcSpring.Smooth, onSettled: () =>
            {
                if (!cancelled && IsMounted)
                {
                    ClearHeightOverride();
                    _animating.Value = false;
                }
            });

            return () => { cancelled = true; };
        }, open, text, lines, motion);

        double fullHeight = _measuredFullHeight.Value;
        bool overflowsByMeasure = fullHeight > collapsedHeight + 2.0;
        bool overflowsByLength = PreviewLength > 0 && text.Length > PreviewLength;
        bool canExpand = fullHeight > 0.5 ? (overflowsByMeasure || overflowsByLength) : overflowsByLength;

        bool animating = _animating.Value;
        double animatedHeight = _height.Peek();

        // Zero-frame-flash height lock on the exact toggle frame before UseEffect starts the spring
        bool isStartingToggle = _lastOpen.HasValue && _lastOpen.Value != open && motion == ArcMotionLevel.Full && fullHeight > collapsedHeight + 1.0;
        double startHoldHeight = open ? collapsedHeight : fullHeight;

        string? viewportStyle = null;
        if (canExpand)
        {
            if (animating)
            {
                viewportStyle = FormattableString.Invariant($"height: {Math.Max(0.0, animatedHeight):0.##}px;");
            }
            else if (isStartingToggle)
            {
                viewportStyle = FormattableString.Invariant($"height: {Math.Max(0.0, startHoldHeight):0.##}px;");
            }
            else if (!open)
            {
                viewportStyle = FormattableString.Invariant($"max-height: {collapsedHeight:0.##}px;");
            }
        }

        var textNode = new UIText
        {
            Ref = _textRef,
            Class = "block w-full text-sm leading-relaxed text-foreground",
            Children = [text],
        };

        var viewportChildren = new NodeList { textNode };
        if (canExpand && IsFadeEnabled)
        {
            var fadeMask = new Div
            {
                Key = "__arc-expandable-fade",
                Class = ArcParts.Cn(
                    "pointer-events-none absolute inset-x-0 bottom-0 h-8 transition-opacity duration-[240ms]",
                    open ? "opacity-0" : "opacity-100"),
                Style = "background: linear-gradient(180deg, transparent 0%, var(--arc-surface) 92%);",
            };
            fadeMask.Attributes["aria-hidden"] = "true";
            fadeMask.Attributes["data-slot"] = "arc-expandable-text-fade";
            viewportChildren.Add(fadeMask);
        }

        var viewport = new Div
        {
            Ref = _viewportRef,
            Class = "relative w-full overflow-hidden",
            Style = viewportStyle,
            Children = viewportChildren,
        };
        viewport.Attributes["data-slot"] = "arc-expandable-text-viewport";

        var children = new NodeList { viewport };

        if (canExpand)
        {
            var chevron = ArcParts.Glyph(
                ArcIcons.ChevronDown,
                open
                    ? "size-3.5 shrink-0 pointer-events-none arc-chevron rotate-180"
                    : "size-3.5 shrink-0 pointer-events-none arc-chevron");

            var labelSwap = new ArcBlurSwap
            {
                ContentKey = open ? "less" : "more",
                Mode = ArcSwapMode.BlurSwap,
                Content = new UIText(open ? LessLabel : MoreLabel),
            };

            var toggle = new UIButton
            {
                Class = "mt-1.5 inline-flex w-fit items-center gap-1 rounded-control text-sm font-medium text-accent arc-press-97 " +
                        "transition-colors hover:text-accent-strong outline-none focus-visible:ring-2 focus-visible:ring-focus-ring cursor-pointer",
                Children = [labelSwap, chevron],
                OnClick = e =>
                {
                    if (!e.DefaultPrevented)
                    {
                        _expanded.Set(!open);
                    }
                },
            };
            toggle.Attributes["type"] = "button";
            toggle.Attributes["aria-expanded"] = open ? "true" : "false";
            toggle.Attributes["data-slot"] = "arc-expandable-text-toggle";
            children.Add(toggle);
        }

        var container = ArcParts.Style(
            new Div { Children = children },
            "arc-expandable-text",
            "flex w-full flex-col items-start",
            Class,
            Rest);
        container.Attributes["data-state"] = open ? "open" : "closed";
        return container;
    }
}
