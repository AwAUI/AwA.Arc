using System;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using AwA.Arc.Motion;
using AwAUI.Controls.Primitives;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc;

/// <summary>
/// Reusable line/height clamp primitive shared by <see cref="ExpandableContent"/> and rich disclosure containers:
/// clamps arbitrary child content to <c>Lines × LineHeight</c> with a soft bottom fade mask, smooth spring height
/// transitions, and a Show more / Show less toggle.
/// </summary>
[SuppressMessage("Design", "CA1001:Types that own disposable fields should be disposable", Justification = "MotionValue is disposed in Component.OnUnmount.")]
public partial class ExpandableClamp : Component
{
    private ControllableState<bool> _expanded => field ??= new();
    private MotionValue _height => field ??= new(0);
    private State<bool> _animating => field ??= new(false);
    private State<double> _measuredHeight => field ??= new(0);
    private Ref<Element> _bodyRef => field ??= new();
    private Ref<Element> _viewportRef => field ??= new();
    private bool? _lastOpen;
    private int _buildCount;

    internal int BuildCount => _buildCount;
    internal bool IsAnimating => _height.IsAnimating;

    /// <summary>Number of visible lines when collapsed (default 3).</summary>
    public int Lines { get; set; } = 3;

    /// <summary>Height of one line in logical pixels (default 24).</summary>
    public double LineHeight { get; set; } = 24.0;

    /// <summary>Optional explicit collapsed height override in logical pixels.</summary>
    public double? CollapsedHeight { get; set; }

    /// <summary>Shows a gradient fade mask over the bottom edge while collapsed (default true).</summary>
    public bool IsFadeEnabled { get; set; } = true;

    /// <summary>Always displays the toggle button even when layout height has not been measured yet (default true).</summary>
    public bool AlwaysShowToggle { get; set; } = true;

    /// <summary>Toggle label when collapsed.</summary>
    public string MoreLabel { get; set; } = "Read more";

    /// <summary>Toggle label when expanded.</summary>
    public string LessLabel { get; set; } = "Show less";

    /// <summary>Controlled expanded state.</summary>
    public bool? Expanded { get; set; }

    /// <summary>Initial uncontrolled expanded state.</summary>
    public bool DefaultExpanded { get; set; }

    /// <summary>Invoked when expanded state toggles.</summary>
    public Action<bool>? ExpandedChanged { get; set; }

    /// <summary>Arbitrary child nodes to clamp.</summary>
    public NodeList? Children { get; set; }

    /// <summary>Additional Tailwind classes merged onto the outer container.</summary>
    public string? Class { get; set; }

    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override void OnUnmount() => _height.Dispose();

    private void ApplyHeightOverride(double h)
    {
        _viewportRef.Current?.SetStyleOverride("height", FormattableString.Invariant($"{Math.Max(0.0, h):0.##}px"));
    }

    private void ClearHeightOverride()
    {
        _viewportRef.Current?.SetStyleOverride("height", null);
    }

    protected virtual string SlotName => "arc-expandable-clamp";

    protected virtual NodeList ResolveContentNodes() => Children ?? new NodeList();

    protected override Node Build()
    {
        _buildCount++;
        _height.OnUpdate ??= ApplyHeightOverride;
        bool open = _expanded.Sync(Expanded, DefaultExpanded, ExpandedChanged);
        var motion = ArcThemeManager.MotionLevel;
        int lines = Math.Max(1, Lines);
        double lineH = Math.Max(12.0, LineHeight);
        double collapsedH = CollapsedHeight is > 0 ? CollapsedHeight.Value : lines * lineH;

        UseEffect(() =>
        {
            double Measure()
            {
                if (!IsMounted || _bodyRef.Current is not { IsAttached: true } el) return 0;
                var rect = el.GetBoundingClientRect();
                return rect.IsFinite ? rect.Height : 0;
            }

            if (_lastOpen is null)
            {
                _lastOpen = open;
                Root?.RequestAfterLayout(() =>
                {
                    if (!IsMounted) return;
                    double h = Measure();
                    if (h > 0.5 && Math.Abs(_measuredHeight.Peek() - h) > 0.5)
                    {
                        _measuredHeight.Value = h;
                    }
                });
                return null;
            }

            bool prevOpen = _lastOpen.Value;
            _lastOpen = open;
            if (prevOpen == open) return null;

            double fullH = Measure();
            if (fullH <= 0.5) fullH = _measuredHeight.Peek();
            if (fullH > 0.5 && Math.Abs(_measuredHeight.Peek() - fullH) > 0.5)
            {
                _measuredHeight.Value = fullH;
            }

            if (motion != ArcMotionLevel.Full || Root?.Clock is not { } clock || fullH <= collapsedH + 1.0)
            {
                _height.Stop();
                ClearHeightOverride();
                _animating.Value = false;
                return null;
            }

            double fromH = _animating.Peek() ? _height.Peek() : (open ? collapsedH : fullH);
            double targetH = open ? fullH : collapsedH;
            if (!_animating.Peek()) _height.Jump(fromH);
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
        }, open, lines, collapsedH, motion);

        double measured = _measuredHeight.Value;
        bool overflows = measured > collapsedH + 2.0;
        bool showToggle = AlwaysShowToggle || overflows;
        bool animating = _animating.Value;
        double animatedH = _height.Peek();

        // Zero-frame-flash height lock on the exact toggle frame before UseEffect starts the spring
        bool isStartingToggle = _lastOpen.HasValue && _lastOpen.Value != open && motion == ArcMotionLevel.Full && measured > collapsedH + 1.0;
        double startHoldH = open ? collapsedH : measured;

        string? viewportStyle = null;
        if (animating)
        {
            viewportStyle = FormattableString.Invariant($"height: {Math.Max(0.0, animatedH):0.##}px;");
        }
        else if (isStartingToggle)
        {
            viewportStyle = FormattableString.Invariant($"height: {Math.Max(0.0, startHoldH):0.##}px;");
        }
        else if (!open)
        {
            viewportStyle = FormattableString.Invariant($"max-height: {collapsedH:0.##}px;");
        }

        var body = new Div
        {
            Ref = _bodyRef,
            Class = "w-full text-sm leading-relaxed text-foreground",
            Children = ResolveContentNodes(),
        };

        var viewportChildren = new NodeList(2) { body };
        if (IsFadeEnabled)
        {
            var fade = new Div
            {
                Key = "__arc-expandable-clamp-fade",
                Class = ArcParts.Cn(
                    "pointer-events-none absolute inset-x-0 bottom-0 h-8 transition-opacity duration-[240ms]",
                    open ? "opacity-0" : "opacity-100"),
                Style = "background: linear-gradient(180deg, transparent 0%, var(--arc-surface) 92%);",
            };
            fade.Attributes["aria-hidden"] = "true";
            fade.Attributes["data-slot"] = SlotName + "-fade";
            viewportChildren.Add(fade);
        }

        var viewport = new Div
        {
            Ref = _viewportRef,
            Class = "relative w-full overflow-hidden",
            Style = viewportStyle,
            Children = viewportChildren,
        };
        viewport.Attributes["data-slot"] = SlotName + "-viewport";

        var rootChildren = new NodeList(2) { viewport };
        if (showToggle)
        {
            var toggle = new UIButton
            {
                Class = "mt-2 inline-flex w-fit items-center gap-1 rounded-control text-xs font-medium text-accent hover:text-accent-strong arc-press-97 transition-colors outline-none focus-visible:ring-2 focus-visible:ring-focus-ring cursor-pointer",
                OnClick = _ => _expanded.Set(!open),
                Children =
                [
                    new ArcBlurSwap
                    {
                        ContentKey = open ? "less" : "more",
                        Mode = ArcSwapMode.BlurSwap,
                        Content = new UIText(open ? LessLabel : MoreLabel),
                    },
                    ArcParts.Glyph(ArcIcons.ChevronDown, ArcParts.Cn("size-3.5 arc-chevron pointer-events-none", open ? "rotate-180" : null)),
                ],
            };
            toggle.Attributes["type"] = "button";
            toggle.Attributes["aria-expanded"] = open ? "true" : "false";
            toggle.Attributes["data-slot"] = SlotName + "-toggle";
            rootChildren.Add(toggle);
        }

        var root = ArcParts.Style(
            new Div { Children = rootChildren },
            SlotName,
            "flex w-full flex-col items-start",
            Class,
            Rest);
        root.Attributes["data-state"] = open ? "open" : "closed";
        root.Attributes["data-lines"] = lines.ToString(CultureInfo.InvariantCulture);
        return root;
    }
}

/// <summary>
/// Rich-content expandable container wrapping arbitrary UI <see cref="Content"/> or <see cref="ExpandableClamp.Children"/>
/// with <see cref="ExpandableClamp"/>'s line clamping, bottom fade mask, and Read more / Show less toggle.
/// </summary>
public sealed partial class ExpandableContent : ExpandableClamp
{
    /// <summary>Single rich content node to clamp (takes precedence over <see cref="ExpandableClamp.Children"/> when set).</summary>
    public Node? Content { get; set; }

    protected override string SlotName => "arc-expandable-content";

    protected override NodeList ResolveContentNodes()
        => Content is not null ? [Content] : base.ResolveContentNodes();
}
