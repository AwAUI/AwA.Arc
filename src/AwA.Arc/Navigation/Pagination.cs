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
    private readonly ControllableState<int> _page = new();

    public int? Page { get; set; }
    public int DefaultPage { get; set; } = 1;
    public Action<int>? PageChanged { get; set; }
    public int TotalPages { get; set; } = 1;
    public int SiblingCount { get; set; } = 1;
    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override Node Build()
    {
        int total = Math.Max(1, TotalPages);
        int siblings = Math.Max(0, SiblingCount);
        int raw = _page.Sync(Page, Math.Clamp(DefaultPage, 1, total), PageChanged);
        int current = Math.Clamp(raw, 1, total);

        var items = new NodeList();

        var prev = new UIButton
        {
            Disabled = current <= 1,
            Class = "inline-flex size-9 items-center justify-center rounded-pill border border-border bg-surface text-secondary " +
                    "transition-colors hover:bg-surface-muted hover:text-foreground outline-none focus-visible:ring-2 focus-visible:ring-focus-ring " +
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
                    Class = "inline-flex size-9 items-center justify-center text-muted select-none",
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
                    Class = active
                        ? "inline-flex min-w-9 h-9 items-center justify-center rounded-pill bg-accent px-3 text-sm font-semibold text-accent-foreground shadow-resting outline-none focus-visible:ring-2 focus-visible:ring-focus-ring cursor-pointer"
                        : "inline-flex min-w-9 h-9 items-center justify-center rounded-pill px-3 text-sm font-medium text-secondary transition-colors hover:bg-surface-muted hover:text-foreground outline-none focus-visible:ring-2 focus-visible:ring-focus-ring cursor-pointer",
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
            Class = "inline-flex size-9 items-center justify-center rounded-pill border border-border bg-surface text-secondary " +
                    "transition-colors hover:bg-surface-muted hover:text-foreground outline-none focus-visible:ring-2 focus-visible:ring-focus-ring " +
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

        var nav = ArcParts.Style(
            new Div
            {
                Role = Role.Navigation,
                Children = items,
            },
            "arc-pagination",
            "inline-flex items-center gap-1.5",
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
