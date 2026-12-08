using System;
using System.Collections.Generic;
using System.Globalization;
using AwAUI.Controls.Primitives;
using AwAUI.Svg;
using AwAUI.UI;
using PopoverPrimitive = AwAUI.Controls.Primitives.Popover;
using UIButton = AwAUI.UI.Button;
using UIInput = AwAUI.UI.Input;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc;

/// <summary>The edge an <see cref="ExpandingSearch"/> trigger button sits on; the field grows away from it.</summary>
public enum ExpandingSearchAnchor
{
    Start,
    End,
}

/// <summary>One searchable entry of an <see cref="ExpandingSearch"/>.</summary>
public sealed record ExpandingSearchItem(
    string Id,
    string Title,
    string? Meta = null,
    string? Group = null,
    SvgDocument? Icon = null,
    IReadOnlyList<string>? Keywords = null,
    object? Tag = null);

/// <summary>
/// Arc expanding search: waits as a compact circular icon button until activated, expands into a search field,
/// displays <see cref="Suggestions"/> when empty and ranked, grouped results with highlighted match spans while typing.
/// ArrowUp/ArrowDown navigate, Enter invokes, Escape collapses back into the trigger.
/// </summary>
public sealed partial class ExpandingSearch : Component
{
    private const string PanelClass =
        "z-50 min-w-[var(--aw-popper-anchor-width,280px)] max-w-[var(--aw-popper-available-width,100vw)] " +
        "overflow-hidden rounded-[20px] border border-border bg-surface-raised p-1.5 text-foreground shadow-floating outline-none " +
        "origin-(--aw-popper-transform-origin) data-[state=open]:animate-arc-menu-in data-[state=closed]:animate-arc-menu-out " +
        "data-[state=closed]:pointer-events-none";

    private readonly ControllableState<bool> _expanded = new();
    private readonly ControllableState<string> _query = new(StringComparer.Ordinal);
    private readonly State<int> _activeIndex = new(0);
    private readonly Ref<Element> _inputRef = new();
    private readonly Ref<Element> _fieldRef = new();

    /// <summary>Accessible name of the trigger button and search field.</summary>
    public string Label { get; set; } = "Search";

    /// <summary>Items to search.</summary>
    public IReadOnlyList<ExpandingSearchItem> Items { get; set; } = Array.Empty<ExpandingSearchItem>();

    /// <summary>Suggestions shown when expanded and query is empty (e.g. recent items).</summary>
    public IReadOnlyList<ExpandingSearchItem>? Suggestions { get; set; }

    /// <summary>Heading shown above <see cref="Suggestions"/> (default "Recent").</summary>
    public string SuggestionsLabel { get; set; } = "Recent";

    /// <summary>Placeholder inside the expanded search field; defaults to <see cref="Label"/>.</summary>
    public string? Placeholder { get; set; }

    /// <summary>Target width in pixels when expanded (default 340).</summary>
    public double ExpandedWidth { get; set; } = 340;

    /// <summary>Maximum number of ranked results shown (default 6).</summary>
    public int MaxResults { get; set; } = 6;

    /// <summary>Edge where the collapsed trigger rests.</summary>
    public ExpandingSearchAnchor Anchor { get; set; } = ExpandingSearchAnchor.End;

    /// <summary>Helper copy shown beneath the empty state.</summary>
    public string EmptyHint { get; set; } = "Try a shorter word or check the spelling.";

    /// <summary>Controlled expanded state.</summary>
    public bool? Expanded { get; set; }

    /// <summary>Initial expanded state when uncontrolled.</summary>
    public bool DefaultExpanded { get; set; }

    /// <summary>Callback invoked when expanded state changes.</summary>
    public Action<bool>? ExpandedChanged { get; set; }

    /// <summary>Controlled query text.</summary>
    public string? Query { get; set; }

    /// <summary>Initial query text when uncontrolled.</summary>
    public string DefaultQuery { get; set; } = "";

    /// <summary>Callback invoked when query text changes.</summary>
    public Action<string>? QueryChanged { get; set; }

    /// <summary>Callback invoked when a suggestion or search result is chosen.</summary>
    public Action<ExpandingSearchItem>? OnSelect { get; set; }

    /// <summary>Disables interaction.</summary>
    public bool Disabled { get; set; }

    /// <summary>Additional classes merged onto the outer lane container.</summary>
    public string? Class { get; set; }

    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override Node Build()
    {
        bool isExpanded = !Disabled && _expanded.Sync(Expanded, DefaultExpanded, ExpandedChanged);
        string query = _query.Sync(Query is not null, Query ?? "", DefaultQuery, QueryChanged);
        string trimmed = query.Trim();

        var items = Items ?? Array.Empty<ExpandingSearchItem>();
        var suggestions = Suggestions;
        int limit = Math.Max(1, MaxResults);

        List<ExpandingSearchItem> visible;
        bool showingSuggestions = false;
        if (trimmed.Length == 0)
        {
            showingSuggestions = suggestions is { Count: > 0 };
            visible = showingSuggestions ? new List<ExpandingSearchItem>(suggestions!) : new List<ExpandingSearchItem>();
        }
        else
        {
            visible = Rank(items, trimmed, limit);
        }

        bool showPanel = isExpanded && (showingSuggestions || trimmed.Length > 0);
        int activeIndex = visible.Count == 0 ? -1 : Math.Clamp(_activeIndex.Value, 0, visible.Count - 1);

        UseEffect(() =>
        {
            if (isExpanded)
            {
                _inputRef.Current?.Focus();
            }
            return null;
        }, isExpanded);

        Node shell;
        if (!isExpanded)
        {
            var trigger = new UIButton
            {
                Disabled = Disabled,
                AriaLabel = Label,
                Class = "inline-flex size-[var(--arc-control-md)] items-center justify-center rounded-pill border border-border bg-surface text-secondary shadow-resting " +
                        "transition-[border-color,background-color,color,transform] hover:border-border-strong hover:bg-surface-muted hover:text-foreground active:scale-95 " +
                        "outline-none focus-visible:ring-2 focus-visible:ring-focus-ring disabled:pointer-events-none disabled:opacity-50 cursor-pointer",
                OnClick = _ =>
                {
                    if (!Disabled)
                    {
                        _activeIndex.Value = 0;
                        _expanded.Set(true);
                    }
                },
                Children = [ArcParts.Glyph(ArcIcons.Search, "size-4 pointer-events-none")],
            };
            trigger.Attributes["type"] = "button";
            trigger.Attributes["data-slot"] = "arc-expanding-search-trigger";
            shell = trigger;
        }
        else
        {
            var input = new UIInput
            {
                Ref = _inputRef,
                Value = query,
                Placeholder = Placeholder ?? Label,
                InputType = "search",
                Disabled = Disabled,
                Class = "h-full w-full min-w-0 flex-1 border-0 bg-transparent text-sm text-foreground placeholder:text-muted outline-none",
                OnInput = e =>
                {
                    _query.Set(e.Value);
                    _activeIndex.Value = 0;
                },
                OnKeyDown = e => HandleKeyDown(e, visible, activeIndex),
            };
            input.Attributes["data-slot"] = "arc-expanding-search-input";
            input.Attributes["aria-label"] = Label;

            var trailing = new NodeList();
            if (query.Length > 0)
            {
                var clearBtn = ArcParts.IconButton(
                    ArcIcons.X,
                    "Clear search",
                    e =>
                    {
                        e.StopPropagation();
                        _query.Set("");
                        _activeIndex.Value = 0;
                        _inputRef.Current?.Focus();
                    },
                    "size-6 rounded-pill");
                clearBtn.Attributes["data-slot"] = "arc-expanding-search-clear";
                trailing.Add(clearBtn);
            }
            else
            {
                var collapseBtn = ArcParts.IconButton(
                    ArcIcons.X,
                    "Close search",
                    e =>
                    {
                        e.StopPropagation();
                        Collapse();
                    },
                    "size-6 rounded-pill");
                collapseBtn.Attributes["data-slot"] = "arc-expanding-search-close";
                trailing.Add(collapseBtn);
            }

            double width = double.IsFinite(ExpandedWidth) && ExpandedWidth > 140 ? ExpandedWidth : 340;
            var field = new Div
            {
                Ref = _fieldRef,
                Class = "inline-flex h-[var(--arc-control-md)] max-w-full items-center gap-2 rounded-control border border-border-strong bg-surface px-3.5 shadow-resting " +
                        "transition-[width,border-color] focus-within:border-foreground",
                Style = "width: " + width.ToString("0.##", CultureInfo.InvariantCulture) + "px;",
                Children =
                [
                    ArcParts.Glyph(ArcIcons.Search, "size-4 shrink-0 text-muted pointer-events-none"),
                    input,
                    new Div { Class = "flex shrink-0 items-center", Children = trailing },
                ],
            };
            field.Attributes["data-slot"] = "arc-expanding-search-field";
            shell = field;
        }

        var panelChildren = BuildPanelChildren(visible, trimmed, showingSuggestions, activeIndex);
        var panelAttrs = new AttributeDictionary
        {
            ["data-slot"] = "arc-expanding-search-panel",
        };

        var popover = new PopoverPrimitive.Root
        {
            Open = showPanel,
            OnOpenChange = next =>
            {
                if (!next && isExpanded)
                {
                    Collapse();
                }
            },
            Children =
            [
                new PopoverPrimitive.Anchor { Children = [shell] },
                new PopoverPrimitive.Portal
                {
                    Children =
                    [
                        new PopoverPrimitive.Content
                        {
                            Side = Side.Bottom,
                            Align = Anchor == ExpandingSearchAnchor.End ? PopperAlign.End : PopperAlign.Start,
                            SideOffset = 6,
                            Class = PanelClass,
                            Attributes = panelAttrs,
                            OnOpenAutoFocus = e => e.PreventDefault(),
                            OnCloseAutoFocus = e => e.PreventDefault(),
                            OnFocusOutside = e =>
                            {
                                if (e.Target is not null && (_fieldRef.Current?.IsInclusiveAncestorOf(e.Target) == true || _inputRef.Current?.IsInclusiveAncestorOf(e.Target) == true))
                                {
                                    e.PreventDefault();
                                }
                            },
                            OnPointerDownOutside = e =>
                            {
                                if (e.Target is not null && _fieldRef.Current?.IsInclusiveAncestorOf(e.Target) == true)
                                {
                                    e.PreventDefault();
                                }
                            },
                            Children = panelChildren,
                        },
                    ],
                },
            ],
        };

        var lane = ArcParts.Style(
            new Div { Children = [popover] },
            "arc-expanding-search",
            ArcParts.Cn(
                "relative flex w-full items-center",
                Anchor == ExpandingSearchAnchor.End ? "justify-end" : "justify-start"),
            Class,
            Rest);
        lane.Attributes["data-state"] = isExpanded ? "expanded" : "collapsed";
        lane.Attributes["data-anchor"] = Anchor == ExpandingSearchAnchor.End ? "end" : "start";
        return lane;
    }

    private NodeList BuildPanelChildren(
        List<ExpandingSearchItem> visible,
        string query,
        bool showingSuggestions,
        int activeIndex)
    {
        var nodes = new NodeList();
        if (visible.Count == 0)
        {
            var empty = new Div
            {
                Class = "flex flex-col items-center gap-1 px-4 py-6 text-center",
                Children =
                [
                    new UIText($"No matches for \"{query}\"") { Class = "text-sm font-medium text-foreground" },
                    new UIText(EmptyHint) { Class = "text-xs text-muted" },
                ],
            };
            empty.Attributes["data-slot"] = "arc-expanding-search-empty";
            nodes.Add(empty);
            return nodes;
        }

        if (showingSuggestions)
        {
            var heading = new UIText(SuggestionsLabel)
            {
                Class = "px-2.5 pt-1.5 pb-1 text-[11px] font-medium uppercase tracking-wider text-muted select-none",
            };
            heading.Attributes["data-slot"] = "arc-expanding-search-group";
            nodes.Add(heading);
            for (int i = 0; i < visible.Count; i++)
            {
                nodes.Add(BuildResultRow(visible[i], i, i == activeIndex, query));
            }
            return nodes;
        }

        // Group results in order of first appearance
        var groupOrder = new List<string>();
        var grouped = new Dictionary<string, List<(ExpandingSearchItem Item, int FlatIndex)>>(StringComparer.Ordinal);
        for (int i = 0; i < visible.Count; i++)
        {
            string grp = visible[i].Group ?? "";
            if (!grouped.TryGetValue(grp, out var bucket))
            {
                bucket = new List<(ExpandingSearchItem, int)>();
                grouped[grp] = bucket;
                groupOrder.Add(grp);
            }
            bucket.Add((visible[i], i));
        }

        for (int g = 0; g < groupOrder.Count; g++)
        {
            string groupName = groupOrder[g];
            if (groupName.Length > 0)
            {
                var heading = new UIText(groupName)
                {
                    Class = ArcParts.Cn(
                        "px-2.5 pb-1 text-[11px] font-medium uppercase tracking-wider text-muted select-none",
                        g > 0 ? "pt-2.5" : "pt-1.5"),
                };
                heading.Attributes["data-slot"] = "arc-expanding-search-group";
                nodes.Add(heading);
            }

            var bucket = grouped[groupName];
            for (int j = 0; j < bucket.Count; j++)
            {
                var (item, flatIdx) = bucket[j];
                nodes.Add(BuildResultRow(item, flatIdx, flatIdx == activeIndex, query));
            }
        }

        return nodes;
    }

    private UIButton BuildResultRow(ExpandingSearchItem item, int index, bool active, string query)
    {
        var titleNode = BuildHighlightedTitle(item.Title, query);
        var textCol = new Div { Class = "flex min-w-0 flex-1 flex-col text-left", Children = [titleNode] };
        if (!string.IsNullOrEmpty(item.Meta))
        {
            textCol.Children.Add(new UIText(item.Meta) { Class = "truncate text-xs text-secondary" });
        }

        var row = new UIButton
        {
            Key = item.Id.Length > 0 ? item.Id : item.Title,
            Role = Role.Option,
            Class = ArcParts.Cn(
                "flex w-full items-center gap-2.5 rounded-[12px] px-2.5 py-2 text-left transition-colors outline-none select-none cursor-pointer hover:bg-surface-muted",
                active ? "bg-surface-muted" : null),
            OnPointerEnter = _ => _activeIndex.Value = index,
            OnClick = _ => Choose(item),
        };
        row.Attributes["type"] = "button";
        row.Attributes["data-slot"] = "arc-expanding-search-item";
        row.Attributes["aria-selected"] = active ? "true" : "false";
        if (active) row.Attributes["data-highlighted"] = "true";

        if (item.Icon is not null)
        {
            row.Children.Add(ArcParts.Glyph(item.Icon, "size-4 shrink-0 text-secondary pointer-events-none"));
        }
        row.Children.Add(textCol);
        return row;
    }

    private static Node BuildHighlightedTitle(string title, string query)
    {
        if (query.Length == 0)
        {
            return new UIText(title) { Class = "truncate text-sm text-foreground" };
        }

        int at = title.IndexOf(query, StringComparison.OrdinalIgnoreCase);
        if (at < 0)
        {
            return new UIText(title) { Class = "truncate text-sm text-foreground" };
        }

        var parts = new NodeList(3);
        if (at > 0)
        {
            parts.Add(new Span(title.Substring(0, at)) { Class = "text-secondary" });
        }
        parts.Add(new Span(title.Substring(at, query.Length)) { Class = "font-semibold text-foreground" });
        if (at + query.Length < title.Length)
        {
            parts.Add(new Span(title.Substring(at + query.Length)) { Class = "text-secondary" });
        }
        return new Div { Class = "flex min-w-0 items-baseline truncate text-sm", Children = parts };
    }

    private void HandleKeyDown(KeyEvent e, List<ExpandingSearchItem> visible, int activeIndex)
    {
        switch (e.Key)
        {
            case "ArrowDown":
                e.PreventDefault();
                if (visible.Count > 0)
                {
                    _activeIndex.Value = (activeIndex + 1) % visible.Count;
                }
                break;
            case "ArrowUp":
                e.PreventDefault();
                if (visible.Count > 0)
                {
                    _activeIndex.Value = (activeIndex - 1 + visible.Count) % visible.Count;
                }
                break;
            case "Enter":
                e.PreventDefault();
                if ((uint)activeIndex < (uint)visible.Count)
                {
                    Choose(visible[activeIndex]);
                }
                break;
            case "Escape":
                e.PreventDefault();
                Collapse();
                break;
        }
    }

    private void Choose(ExpandingSearchItem item)
    {
        Collapse();
        OnSelect?.Invoke(item);
    }

    private void Collapse()
    {
        _query.Set("");
        _activeIndex.Value = 0;
        _expanded.Set(false);
    }

    /// <summary>Ranks items: title prefix (0) &gt; word start (1) &gt; title substring (2) &gt; meta/keywords (3).</summary>
    internal static List<ExpandingSearchItem> Rank(IReadOnlyList<ExpandingSearchItem> items, string query, int limit)
    {
        var scored = new List<(ExpandingSearchItem Item, int Score, int Order)>();
        for (int order = 0; order < items.Count; order++)
        {
            var item = items[order];
            int at = item.Title.IndexOf(query, StringComparison.OrdinalIgnoreCase);
            bool extra = item.Meta is not null && item.Meta.Contains(query, StringComparison.OrdinalIgnoreCase);
            if (!extra && item.Keywords is { } keywords)
            {
                for (int k = 0; k < keywords.Count; k++)
                {
                    if (keywords[k].Contains(query, StringComparison.OrdinalIgnoreCase))
                    {
                        extra = true;
                        break;
                    }
                }
            }

            int score = at == 0 ? 0
                : at > 0 && IsWordBoundary(item.Title[at - 1]) ? 1
                : at > 0 ? 2
                : extra ? 3
                : -1;

            if (score >= 0)
            {
                scored.Add((item, score, order));
            }
        }

        scored.Sort(static (a, b) => a.Score != b.Score ? a.Score.CompareTo(b.Score) : a.Order.CompareTo(b.Order));
        var result = new List<ExpandingSearchItem>(Math.Min(limit, scored.Count));
        for (int i = 0; i < scored.Count && i < limit; i++)
        {
            result.Add(scored[i].Item);
        }
        return result;
    }

    private static bool IsWordBoundary(char c) => !char.IsLetterOrDigit(c);
}
