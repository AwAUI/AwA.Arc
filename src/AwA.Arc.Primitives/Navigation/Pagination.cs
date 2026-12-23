using System;
using System.Collections.Generic;
using System.Globalization;
using AwAUI.Controls.Primitives;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;

namespace AwA.Arc;

/// <summary>Page navigation control with previous/next buttons, smart ellipsis page numbers, and active accent pill.</summary>
public sealed partial class Pagination : Component
{
    private ControllableState<int> _page => field ??= new();
    private Ref<Element> _navRef => field ??= new();
    private Ref<Element> _indicatorRef => field ??= new();
    private State<bool> _pillReady => field ??= new(false);
    private Dictionary<int, Ref<Element>>? _pageRefs;
    private float _pillLeft;
    private float _pillWidth;
    private float _lastNavWidth = float.NaN;
    private float _lastRelLeft = float.NaN;
    private float _lastPillWidth = float.NaN;
    private int _lastMeasuredPage = -1;
    private int _buildCount;

    internal int BuildCount => _buildCount;

    public int? Page { get; set; }
    public int DefaultPage { get; set; } = 1;
    public Action<int>? PageChanged { get; set; }
    public int TotalPages { get; set; } = 1;
    public int SiblingCount { get; set; } = 1;
    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override void OnUnmount()
    {
        _pageRefs?.Clear();
        _pageRefs = null;
    }

    private Ref<Element> GetPageRef(int pageNumber)
    {
        _pageRefs ??= new Dictionary<int, Ref<Element>>();
        if (!_pageRefs.TryGetValue(pageNumber, out var r))
        {
            r = new Ref<Element>();
            _pageRefs[pageNumber] = r;
        }
        return r;
    }

    protected override Node Build()
    {
        _buildCount++;
        int total = Math.Max(1, TotalPages);
        int siblings = Math.Max(0, SiblingCount);
        int raw = _page.Sync(Page, Math.Clamp(DefaultPage, 1, total), PageChanged);
        int current = Math.Clamp(raw, 1, total);
        bool pillReady = _pillReady.Value;

        var items = new NodeList();

        if (pillReady)
        {
            var indicator = new Span
            {
                Key = "__arc-pagination-indicator",
                Ref = _indicatorRef,
                Class = "pointer-events-none absolute top-0 bottom-0 left-0 z-0 rounded-pill bg-accent shadow-resting transition-[transform,width] duration-[733ms] ease-[var(--ease-arc-morph)]",
                Style = string.Concat(
                    "transform: translateX(",
                    _pillLeft.ToString("0.##", CultureInfo.InvariantCulture),
                    "px) translateY(0px); width: ",
                    _pillWidth.ToString("0.##", CultureInfo.InvariantCulture),
                    "px;"),
            };
            indicator.Attributes["aria-hidden"] = "true";
            indicator.Attributes["data-slot"] = "arc-pagination-indicator";
            items.Add(indicator);
        }

        var prev = new UIButton
        {
            Disabled = current <= 1,
            Class = "relative z-10 inline-flex size-9 items-center justify-center rounded-pill border border-border bg-surface text-secondary " +
                    "transition-colors arc-press-96 hover:bg-surface-muted hover:text-foreground outline-none focus-visible:ring-2 focus-visible:ring-focus-ring " +
                    "disabled:pointer-events-none disabled:opacity-40 cursor-pointer",
            Children = [ArcParts.Glyph(ArcIcons.ChevronLeft, "size-4 pointer-events-none")],
            OnClick = e =>
            {
                if (!e.DefaultPrevented && current > 1)
                    _page.Set(current - 1);
            },
        };
        prev.Attributes["type"] = "button";
        prev.Attributes["aria-label"] = "Previous page";
        prev.Attributes["data-slot"] = "arc-pagination-prev";
        items.Add(prev);

        var tokens = BuildPageTokens(current, total, siblings);
        for (int i = 0; i < tokens.Count; i++)
        {
            int token = tokens[i];
            if (token < 0)
            {
                var ellipsis = new Span
                {
                    Key = "ellipsis-" + i.ToString(CultureInfo.InvariantCulture),
                    Class = "relative z-10 inline-flex size-9 items-center justify-center text-muted select-none",
                    Children = [ArcParts.Glyph(ArcIcons.Ellipsis, "size-4 pointer-events-none")],
                };
                ellipsis.Attributes["aria-hidden"] = "true";
                ellipsis.Attributes["data-slot"] = "arc-pagination-ellipsis";
                items.Add(ellipsis);
            }
            else
            {
                int pageNumber = token;
                bool active = pageNumber == current;
                string label = pageNumber.ToString(CultureInfo.InvariantCulture);

                var button = new UIButton
                {
                    Key = "page-" + label,
                    Ref = GetPageRef(pageNumber),
                    Class = active
                        ? ArcParts.Cn(
                            "relative z-10 inline-flex min-w-9 h-9 items-center justify-center rounded-pill px-3 text-sm font-semibold text-accent-foreground transition-colors arc-press-96 outline-none focus-visible:ring-2 focus-visible:ring-focus-ring cursor-pointer",
                            pillReady ? null : "bg-accent shadow-resting")
                        : "relative z-10 inline-flex min-w-9 h-9 items-center justify-center rounded-pill px-3 text-sm font-medium text-secondary transition-colors arc-press-96 hover:bg-surface-muted hover:text-foreground outline-none focus-visible:ring-2 focus-visible:ring-focus-ring cursor-pointer",
                    Children = [label],
                    OnClick = e =>
                    {
                        if (!e.DefaultPrevented && pageNumber != current)
                            _page.Set(pageNumber);
                    },
                };
                button.Attributes["type"] = "button";
                button.Attributes["data-slot"] = "arc-pagination-page";
                button.Attributes["data-active"] = active ? "true" : "false";
                if (active) button.Attributes["aria-current"] = "page";
                items.Add(button);
            }
        }

        var next = new UIButton
        {
            Disabled = current >= total,
            Class = "relative z-10 inline-flex size-9 items-center justify-center rounded-pill border border-border bg-surface text-secondary " +
                    "transition-colors arc-press-96 hover:bg-surface-muted hover:text-foreground outline-none focus-visible:ring-2 focus-visible:ring-focus-ring " +
                    "disabled:pointer-events-none disabled:opacity-40 cursor-pointer",
            Children = [ArcParts.Glyph(ArcIcons.ChevronRight, "size-4 pointer-events-none")],
            OnClick = e =>
            {
                if (!e.DefaultPrevented && current < total)
                    _page.Set(current + 1);
            },
        };
        next.Attributes["type"] = "button";
        next.Attributes["aria-label"] = "Next page";
        next.Attributes["data-slot"] = "arc-pagination-next";
        items.Add(next);

        UseEffect(() =>
        {
            void Measure()
            {
                if (!IsMounted) return;
                if (_navRef.Current is not { IsAttached: true } navEl) return;
                if (_pageRefs is null || !_pageRefs.TryGetValue(current, out var activeRef) || activeRef.Current is not { IsAttached: true } pageEl)
                {
                    if (_pillReady.Peek()) _pillReady.Value = false;
                    return;
                }

                var navRect = navEl.BoundingRect;
                var pageRect = pageEl.BoundingRect;
                if (!navRect.IsFinite || !pageRect.IsFinite || pageRect.Width <= 0f) return;

                float relLeft = pageRect.Left - navRect.Left;
                if (_lastMeasuredPage == current
                    && _pillReady.Peek()
                    && Math.Abs(_lastNavWidth - navRect.Width) <= 0.25f
                    && Math.Abs(_lastRelLeft - relLeft) <= 0.25f
                    && Math.Abs(_lastPillWidth - pageRect.Width) <= 0.25f)
                {
                    return;
                }

                _lastMeasuredPage = current;
                _lastNavWidth = navRect.Width;
                _lastRelLeft = relLeft;
                _lastPillWidth = pageRect.Width;

                bool wasReady = _pillReady.Peek();
                bool changed = !wasReady
                    || Math.Abs(_pillLeft - relLeft) > 0.5f
                    || Math.Abs(_pillWidth - pageRect.Width) > 0.5f;
                if (!changed) return;

                _pillLeft = relLeft;
                _pillWidth = pageRect.Width;
                if (wasReady && _indicatorRef.Current is { IsAttached: true } indicatorEl)
                {
                    string transformVal = FormattableString.Invariant($"translateX({relLeft:0.##}px) translateY(0px)");
                    string widthVal = FormattableString.Invariant($"{pageRect.Width:0.##}px");
                    indicatorEl.SetStyleOverrides(
                    [
                        new("transform", transformVal),
                        new("width", widthVal),
                    ]);
                    indicatorEl.SetAttributeOverride("style", string.Concat("transform: ", transformVal, "; width: ", widthVal, ";"));
                }
                else
                {
                    _pillReady.Value = true;
                }
            }

            if (Root is { } root)
            {
                Action<UIRoot> onLayout = _ => Measure();
                root.LayoutCompleted += onLayout;
                root.RequestAfterLayout(Measure);
                Measure();
                return () => root.LayoutCompleted -= onLayout;
            }

            Measure();
            return null;
        }, current, total, siblings);

        var nav = ArcParts.Style(
            new Div
            {
                Ref = _navRef,
                Role = Role.Navigation,
                Children = items,
            },
            "arc-pagination",
            "relative isolate inline-flex items-center gap-1.5",
            Class,
            Rest);
        nav.Attributes["aria-label"] ??= "Pagination";
        return nav;
    }

    private static List<int> BuildPageTokens(int current, int total, int siblings)
    {
        var result = new List<int>();
        if (total <= 1)
        {
            result.Add(1);
            return result;
        }

        int windowSpan = 2 * siblings;
        int left = Math.Max(2, Math.Min(current - siblings, total - windowSpan - 1));
        int right = Math.Min(total - 1, Math.Max(current + siblings, 2 + windowSpan));

        result.Add(1);

        if (left > 2)
        {
            result.Add(left == 3 ? 2 : -1);
        }

        for (int p = left; p <= right; p++)
        {
            result.Add(p);
        }

        if (right < total - 1)
        {
            result.Add(right == total - 2 ? total - 1 : -1);
        }

        result.Add(total);
        return result;
    }
}
