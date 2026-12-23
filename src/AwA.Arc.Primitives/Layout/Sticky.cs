using System;
using System.Globalization;
using AwAUI.UI;

namespace AwA.Arc;

/// <summary>Scroll edge to which <see cref="Sticky"/> pins its content.</summary>
public enum StickyEdge
{
    Top,
    Bottom,
}

/// <summary>
/// Sticky positioning container that pins its content to the top or bottom edge of its scrolling ancestor
/// at a configurable <see cref="Offset"/> and <see cref="ZIndex"/>, with automatic scroll-driven stuck
/// detection (zero rebuilds between threshold crossings) and smooth Arc surface elevation.
/// </summary>
public sealed partial class Sticky : Component
{
    private Ref<Element> _wrapperRef => field ??= new();
    private State<bool> _autoStuck => field ??= new(false);
    private int _buildCount;

    internal int BuildCount => _buildCount;
    internal bool EffectiveIsStuck => Enabled && (IsStuck || _autoStuck.Peek());

    /// <summary>Enables sticky positioning (default true).</summary>
    public bool Enabled { get; set; } = true;

    /// <summary>Edge to pin against (default <see cref="StickyEdge.Top"/>).</summary>
    public StickyEdge Edge { get; set; } = StickyEdge.Top;

    /// <summary>Pin offset in logical pixels from the viewport or scroll container edge (default 0).</summary>
    public float Offset { get; set; }

    /// <summary>Stacking z-index applied while sticky (default 20).</summary>
    public int ZIndex { get; set; } = 20;

    /// <summary>External stuck override controlling elevated styling (OR'd with automatic scroll detection).</summary>
    public bool IsStuck { get; set; }

    /// <summary>Adds subtle frosted surface backdrop and shadow when stuck (default true).</summary>
    public bool ElevateWhenStuck { get; set; } = true;

    /// <summary>Optional scroll container controller to observe directly for automatic stuck detection.</summary>
    public ScrollController? ScrollController { get; set; }

    /// <summary>Automatically observes the nearest scrollable ancestor when <see cref="ScrollController"/> is null (default true).</summary>
    public bool AutoObserveScroll { get; set; } = true;

    /// <summary>Invoked when the automatically observed stuck state changes.</summary>
    public Action<bool>? StuckChanged { get; set; }

    /// <summary>Content rendered inside the sticky wrapper.</summary>
    public NodeList? Children { get; set; }

    /// <summary>Additional Tailwind classes merged onto the wrapper.</summary>
    public string? Class { get; set; }

    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override Node Build()
    {
        _buildCount++;
        bool enabled = Enabled;
        var edge = Edge;
        float offset = Offset;
        var explicitScroller = ScrollController;
        bool autoObserve = AutoObserveScroll;

        UseEffect(() =>
        {
            if (!enabled || (explicitScroller is null && !autoObserve))
            {
                if (_autoStuck.Peek())
                {
                    _autoStuck.Value = false;
                    StuckChanged?.Invoke(false);
                }
                return null;
            }

            ScrollController? activeController = null;
            Action<ScrollEvent>? onScrolled = null;

            void Evaluate()
            {
                if (!IsMounted || activeController is null || _wrapperRef.Current is not { IsAttached: true } stickyEl)
                {
                    return;
                }

                Element? scrollerEl = activeController.Element;
                bool stuck = false;
                if (scrollerEl is { IsAttached: true } && stickyEl.BoundingRect.IsFinite && scrollerEl.BoundingRect.IsFinite)
                {
                    var sRect = stickyEl.BoundingRect;
                    var cRect = scrollerEl.BoundingRect;
                    if (edge == StickyEdge.Top)
                    {
                        stuck = activeController.OffsetY > 0.5 && sRect.Top <= cRect.Top + offset + 1.5f;
                    }
                    else
                    {
                        double remaining = Math.Max(0.0, activeController.MaxOffset.Y - activeController.OffsetY);
                        stuck = remaining > 0.5 && sRect.Bottom >= cRect.Bottom - offset - 1.5f;
                    }
                }

                if (stuck != _autoStuck.Peek())
                {
                    _autoStuck.Value = stuck;
                    StuckChanged?.Invoke(stuck);
                }
            }

            void Attach()
            {
                if (!IsMounted || activeController is not null) return;
                ScrollController? resolved = explicitScroller ?? FindAncestorScrollController(_wrapperRef.Current);
                if (resolved is null) return;

                activeController = resolved;
                onScrolled = _ => Evaluate();
                activeController.Scrolled += onScrolled;
                Evaluate();
            }

            Attach();
            if (activeController is null)
            {
                Root?.RequestAfterLayout(Attach);
            }
            else
            {
                Root?.RequestAfterLayout(Evaluate);
            }

            return () =>
            {
                if (activeController is not null && onScrolled is not null)
                {
                    activeController.Scrolled -= onScrolled;
                }
            };
        }, enabled, edge, offset, explicitScroller, autoObserve);

        bool effectiveStuck = enabled && (IsStuck || _autoStuck.Value);
        bool elevated = effectiveStuck && ElevateWhenStuck;

        string? stickyStyle = null;
        if (enabled)
        {
            string edgeProp = edge == StickyEdge.Bottom ? "bottom" : "top";
            stickyStyle = elevated
                ? FormattableString.Invariant($"position: sticky; {edgeProp}: {offset:0.##}px; z-index: {ZIndex}; backdrop-filter: blur(10px);")
                : FormattableString.Invariant($"position: sticky; {edgeProp}: {offset:0.##}px; z-index: {ZIndex};");
        }

        string elevatedClass = elevated
            ? (edge == StickyEdge.Bottom
                ? "bg-surface/92 shadow-raised border-t border-border"
                : "bg-surface/92 shadow-raised border-b border-border")
            : "border-transparent";

        string defaults = ArcParts.Cn(
            "w-full transition-[box-shadow,background-color,border-color] duration-[240ms]",
            elevatedClass);

        var wrapper = new Div
        {
            Ref = _wrapperRef,
            Style = stickyStyle,
            Children = Children ?? new NodeList(),
        };
        wrapper.Attributes["data-sticky"] = enabled ? "true" : "false";
        wrapper.Attributes["data-stuck"] = effectiveStuck ? "true" : "false";
        wrapper.Attributes["data-edge"] = edge.ToString().ToLowerInvariant();
        wrapper.Attributes["data-offset"] = offset.ToString("0.##", CultureInfo.InvariantCulture);

        return ArcParts.Style(wrapper, "arc-sticky", defaults, Class, Rest);
    }

    private static ScrollController? FindAncestorScrollController(Element? start)
    {
        Element? cur = start?.Parent;
        while (cur is not null)
        {
            if (cur.ScrollController is { } sc)
            {
                return sc;
            }
            cur = cur.Parent;
        }
        return null;
    }
}
