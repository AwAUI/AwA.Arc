using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using AwAUI.Svg;
using AwAUI.UI;
using ArcButton = AwA.Arc.Button;
using ArcSelect = AwA.Arc.Select;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Blocks;

/// <summary>Workspace search page with suggestions, counted facet filters, date/sort controls, removable chips, highlighted results, and detail inspector.</summary>
public sealed partial class SearchResults : Component
{
    public sealed record SearchHit(
        string Id,
        string Title,
        string Snippet,
        string Category,
        string Author,
        int DaysAgo,
        int RelevanceScore,
        string Location,
        SvgDocument Icon);

    private readonly State<string> _query = new("token");
    private readonly State<string> _category = new("All");
    private readonly State<string> _dateRange = new("30d");
    private readonly State<string> _sortBy = new("relevance");
    private readonly State<string?> _selectedId = new("s1");

    public IReadOnlyList<SearchHit> Items { get; set; } = DefaultHits();
    public IReadOnlyList<string> Suggestions { get; set; } = ["token", "webhook", "release", "billing", "onboarding"];
    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    private static IReadOnlyList<SearchHit> DefaultHits() =>
    [
        new("s1", "Auth token rotation runbook", "Step-by-step guide for rotating OAuth signing keys and refresh tokens without downtime.", "Docs", "Alex Rivera", 2, 98, "docs/security/tokens.md", ArcIcons.BookOpen),
        new("s2", "PR #418: Refresh token grace window", "Allows a 30-second leeway when rotating concurrent mobile refresh tokens across edge POPs.", "Code", "Maya Lin", 1, 95, "src/Auth/TokenStore.cs", ArcIcons.Code),
        new("s3", "Design token contrast audit", "Verified AA/AAA contrast ratios for accent, warning, and danger semantic tokens in dark mode.", "Docs", "Devon Brooks", 5, 89, "design/tokens-v4.md", ArcIcons.Palette),
        new("s4", "Webhook signing secret header spec", "Every webhook event is signed with HMAC-SHA256 using the endpoint token in X-Arc-Signature.", "API", "Sam Okafor", 9, 84, "api/webhooks/signing", ArcIcons.Zap),
        new("s5", "Q3 release readiness checklist", "Automated gates, security sign-off, and billing smoke tests for the v2.4 launch.", "Tasks", "Priya Nair", 4, 76, "projects/q3-release", ArcIcons.ListChecks),
        new("s6", "Usage billing meter overage alert", "Notify workspace owners when token or API request consumption crosses 80% of monthly quota.", "Tasks", "Claire Zhou", 18, 71, "billing/spend-alerts", ArcIcons.CreditCard),
    ];

    protected override Node Build()
    {
        var all = Items ?? Array.Empty<SearchHit>();
        string query = _query.Value.Trim();
        string category = _category.Value;
        string dateRange = _dateRange.Value;
        string sortBy = _sortBy.Value;

        int maxDays = dateRange switch
        {
            "7d" => 7,
            "30d" => 30,
            _ => int.MaxValue,
        };

        var queryAndDateMatched = all.Where(h =>
            h.DaysAgo <= maxDays &&
            (string.IsNullOrEmpty(query) ||
             h.Title.Contains(query, StringComparison.OrdinalIgnoreCase) ||
             h.Snippet.Contains(query, StringComparison.OrdinalIgnoreCase) ||
             h.Category.Contains(query, StringComparison.OrdinalIgnoreCase) ||
             h.Author.Contains(query, StringComparison.OrdinalIgnoreCase))).ToList();

        var filtered = queryAndDateMatched
            .Where(h => string.Equals(category, "All", StringComparison.Ordinal) || string.Equals(h.Category, category, StringComparison.Ordinal))
            .ToList();

        if (string.Equals(sortBy, "newest", StringComparison.Ordinal))
        {
            filtered.Sort((a, b) => a.DaysAgo.CompareTo(b.DaysAgo));
        }
        else if (string.Equals(sortBy, "title", StringComparison.Ordinal))
        {
            filtered.Sort((a, b) => string.Compare(a.Title, b.Title, StringComparison.OrdinalIgnoreCase));
        }
        else
        {
            filtered.Sort((a, b) => b.RelevanceScore.CompareTo(a.RelevanceScore));
        }

        var selected = filtered.FirstOrDefault(h => string.Equals(h.Id, _selectedId.Value, StringComparison.Ordinal))
            ?? filtered.FirstOrDefault();

        // Top search bar + quick suggestions
        var suggestionNodes = new NodeList
        {
            new Span { Class = "text-[11px] font-medium text-muted", Children = [new UIText("Try:")] },
        };
        foreach (string s in Suggestions ?? Array.Empty<string>())
        {
            string term = s;
            suggestionNodes.Add(BlockParts.PillButton(term, string.Equals(query, term, StringComparison.OrdinalIgnoreCase), () => _query.Value = term));
        }

        var searchHeader = new Div
        {
            Class = "flex flex-col gap-3 border-b border-border-subtle p-5",
            Children =
            [
                new Div
                {
                    Class = "flex items-center gap-3 flex-wrap",
                    Children =
                    [
                        new SearchField
                        {
                            Value = _query.Value,
                            ValueChanged = v => _query.Value = v,
                            Placeholder = "Search docs, code, APIs, and tasks...",
                            Class = "flex-1 min-w-[220px]",
                        },
                        new ArcSelect
                        {
                            Value = dateRange,
                            ValueChanged = v => _dateRange.Value = v,
                            Size = ControlSize.Small,
                            Class = "w-36",
                            Options =
                            [
                                new("7d", "Past 7 days"),
                                new("30d", "Past 30 days"),
                                new("all", "Any time"),
                            ],
                        },
                        new ArcSelect
                        {
                            Value = sortBy,
                            ValueChanged = v => _sortBy.Value = v,
                            Size = ControlSize.Small,
                            Class = "w-36",
                            Options =
                            [
                                new("relevance", "Best match"),
                                new("newest", "Most recent"),
                                new("title", "Title A-Z"),
                            ],
                        },
                    ],
                },
                new Div { Class = "flex items-center gap-1.5 flex-wrap", Children = suggestionNodes },
            ],
        };

        // Facet pills + active removable filter chips
        string[] categories = ["All", "Docs", "Code", "API", "Tasks"];
        var facetPills = new NodeList();
        foreach (string cat in categories)
        {
            int count = string.Equals(cat, "All", StringComparison.Ordinal)
                ? queryAndDateMatched.Count
                : queryAndDateMatched.Count(h => string.Equals(h.Category, cat, StringComparison.Ordinal));
            string c = cat;
            facetPills.Add(BlockParts.PillButton(c, string.Equals(category, c, StringComparison.Ordinal), () => _category.Value = c, count.ToString(CultureInfo.InvariantCulture)));
        }

        var activeChips = new NodeList();
        if (!string.Equals(category, "All", StringComparison.Ordinal))
        {
            activeChips.Add(RemovableChip("Type: " + category, () => _category.Value = "All"));
        }
        if (!string.Equals(dateRange, "all", StringComparison.Ordinal))
        {
            activeChips.Add(RemovableChip("Date: " + dateRange, () => _dateRange.Value = "all"));
        }
        if (!string.IsNullOrEmpty(query))
        {
            activeChips.Add(RemovableChip("Query: " + query, () => _query.Value = ""));
        }

        var filterStrip = new Div
        {
            Class = "flex items-center justify-between gap-3 border-b border-border-subtle bg-surface-muted/30 px-5 py-3 flex-wrap",
            Children =
            [
                new Div { Class = "flex items-center gap-1.5 flex-wrap", Children = facetPills },
                new Div { Class = "flex items-center gap-1.5 flex-wrap", Children = activeChips },
            ],
        };

        // Results list + Detail panel
        var listCol = new NodeList();
        if (filtered.Count == 0)
        {
            listCol.Add(new EmptyState
            {
                Icon = ArcIcons.Search,
                Title = "No matching results",
                Description = "Remove a filter chip or try another search term.",
                ActionLabel = "Reset filters",
                OnAction = () =>
                {
                    _query.Value = "";
                    _category.Value = "All";
                    _dateRange.Value = "all";
                },
                Class = "py-8",
            });
        }
        else
        {
            foreach (var hit in filtered)
            {
                bool isSel = selected is not null && string.Equals(selected.Id, hit.Id, StringComparison.Ordinal);
                string hid = hit.Id;
                var row = new UIButton
                {
                    Class = BlockParts.Cn(
                        "arc-app-row flex w-full flex-col gap-1.5 rounded-panel border p-3.5 text-left cursor-pointer outline-none",
                        isSel ? "border-accent bg-accent-subtle/30" : "border-border bg-surface hover:bg-surface-muted/50"),
                    OnClick = _ => _selectedId.Value = hid,
                    Children =
                    [
                        new Div
                        {
                            Class = "flex items-center justify-between gap-2",
                            Children =
                            [
                                new Div
                                {
                                    Class = "flex items-center gap-2 min-w-0",
                                    Children =
                                    [
                                        BlockParts.Glyph(hit.Icon, "size-4 text-accent shrink-0"),
                                        new Span { Class = "text-sm font-semibold text-foreground truncate", Children = [AppBlockHelpers.HighlightText(hit.Title, query)] },
                                    ],
                                },
                                new Badge { Key = "cat-" + hid, Variant = BadgeVariant.Default, Children = [new UIText(hit.Category)] },
                            ],
                        },
                        new Div { Class = "text-xs text-secondary leading-relaxed", Children = [AppBlockHelpers.HighlightText(hit.Snippet, query)] },
                        new Div
                        {
                            Class = "flex items-center gap-3 text-[11px] text-muted pt-0.5",
                            Children =
                            [
                                new UIText(hit.Author),
                                new UIText("·"),
                                new UIText(hit.DaysAgo == 1 ? "1d ago" : hit.DaysAgo.ToString(CultureInfo.InvariantCulture) + "d ago"),
                                new UIText("·"),
                                new Span { Class = "font-mono truncate", Children = [new UIText(hit.Location)] },
                            ],
                        },
                    ],
                };
                row.Attributes["type"] = "button";
                listCol.Add(row);
            }
        }

        Node detailPanel = selected is null
            ? new Div
            {
                Class = "flex items-center justify-center rounded-panel border border-dashed border-border p-8 text-xs text-muted",
                Children = [new UIText("Select a result to inspect its details.")],
            }
            : new Div
            {
                Class = "flex flex-col gap-3 rounded-panel border border-border bg-surface-raised p-4",
                Children =
                [
                    new Div
                    {
                        Class = "flex items-center justify-between gap-2",
                        Children =
                        [
                            new Badge { Variant = BadgeVariant.Secondary, Children = [new UIText(selected.Category)] },
                            new Span { Class = "text-xs text-muted tabular-nums", Children = [new UIText(selected.RelevanceScore.ToString(CultureInfo.InvariantCulture) + "% match")] },
                        ],
                    },
                    new Div { Class = "text-base font-semibold text-foreground", Children = [new UIText(selected.Title)] },
                    new Div { Class = "text-xs text-secondary leading-relaxed", Children = [new UIText(selected.Snippet)] },
                    new Div
                    {
                        Class = "flex flex-col gap-1.5 rounded-control border border-border-subtle bg-surface-muted/40 p-3 text-xs",
                        Children =
                        [
                            new Div { Class = "flex justify-between gap-2", Children = [new Span { Class = "text-muted", Children = [new UIText("Author")] }, new Span { Class = "font-medium text-foreground", Children = [new UIText(selected.Author)] }] },
                            new Div { Class = "flex justify-between gap-2", Children = [new Span { Class = "text-muted", Children = [new UIText("Path")] }, new Span { Class = "font-mono text-foreground truncate", Children = [new UIText(selected.Location)] }] },
                            new Div { Class = "flex justify-between gap-2", Children = [new Span { Class = "text-muted", Children = [new UIText("Updated")] }, new Span { Class = "text-foreground", Children = [new UIText(selected.DaysAgo.ToString(CultureInfo.InvariantCulture) + " days ago")] }] },
                        ],
                    },
                    new Div
                    {
                        Class = "flex items-center gap-2 pt-1",
                        Children =
                        [
                            new CopyButton { Text = selected.Location, Label = "Copy path", CopiedLabel = "Copied" },
                        ],
                    },
                ],
            };

        var split = new Div
        {
            Class = "grid grid-cols-1 lg:grid-cols-5 gap-4 p-5",
            Children =
            [
                new Div { Class = "lg:col-span-3 flex flex-col gap-2.5", Children = listCol },
                new Div { Class = "lg:col-span-2", Children = [detailPanel] },
            ],
        };

        return BlockParts.Shell(
            "arc-block-search-results",
            Class,
            Rest,
            [searchHeader, filterStrip, split]);
    }

    private static UIButton RemovableChip(string label, Action onRemove)
    {
        var btn = new UIButton
        {
            Class = "inline-flex items-center gap-1 rounded-pill border border-accent/30 bg-accent-subtle px-2.5 py-1 text-[11px] font-medium text-accent hover:opacity-85 cursor-pointer",
            OnClick = _ => onRemove(),
            Children = [new UIText(label), BlockParts.Glyph(ArcIcons.X, "size-3")],
        };
        btn.Attributes["type"] = "button";
        return btn;
    }
}
