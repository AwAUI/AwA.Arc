using System;
using System.Collections.Generic;
using System.Globalization;
using AwAUI;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Blocks;

/// <summary>A release entry displayed in <see cref="ChangelogFeed"/>.</summary>
public sealed record ChangelogEntry(
    string Id,
    string Version,
    string Month,
    string Date,
    string Category,
    string Title,
    string Summary,
    IReadOnlyList<string> Highlights);

/// <summary>
/// Release notes timeline with category filter pills (All, Feature, Improvement, Fix),
/// live search, month groups, and expandable entry details.
/// </summary>
public sealed partial class ChangelogFeed : Component
{
    private static readonly string[] Categories = ["All", "Feature", "Improvement", "Fix"];

    private static readonly ChangelogEntry[] DefaultEntries =
    [
        new(
            "v2-8",
            "v2.8.0",
            "October 2026",
            "Oct 19",
            "Feature",
            "GradientMesh ambient hero engine & OKLCH randomizer",
            "Hardware-friendly linear-light mesh surfaces with film grain and CSS/PNG export.",
            ["Interactive lobe editor with drag handles and swatch presets", "Zero-chrome Background mode for full-bleed hero headers", "Respects ArcMotionLevel.Reduced and Off automatically"]),
        new(
            "v2-7-4",
            "v2.7.4",
            "October 2026",
            "Oct 11",
            "Improvement",
            "34% faster Tailwind utility sheet compilation",
            "Incremental hashing in the stylesheet source generator trims rebuild latency on large block libraries.",
            ["Deduplicates shared semantic color variables across packages", "Cuts cold build memory footprint by 48 MB"]),
        new(
            "v2-7-2",
            "v2.7.2",
            "October 2026",
            "Oct 04",
            "Fix",
            "Keyboard focus ring alignment inside scrolled containers",
            "Resolved a subpixel clipping issue on focus rings in nested sticky headers.",
            ["Preserves 2px focus ring clearance inside overflow-hidden cards", "Fixes Escape dismissal inside stacked mega menus"]),
        new(
            "v2-7-0",
            "v2.7.0",
            "September 2026",
            "Sep 26",
            "Feature",
            "Interactive Pricing & Commerce blocks suite",
            "Shipped SeatMap, WalletCard, DeliveryTracker, and eight live pricing calculators.",
            ["Rolling AnimatedCounter totals with tabular numeral alignment", "Built-in accessible announcements via BlockAnnouncer"]),
        new(
            "v2-6-3",
            "v2.6.3",
            "September 2026",
            "Sep 14",
            "Fix",
            "HiDPI SVG crispness on fractional display scaling",
            "Snaps 1px borders and Lucide glyph strokes cleanly at 125% and 150% DPI.",
            ["Eliminates blurred icon strokes on mixed-monitor setups"]),
    ];

    private readonly State<string> _category = new("All");
    private readonly State<string> _query = new("");
    private readonly State<HashSet<string>> _expanded = new(() => new HashSet<string>(StringComparer.Ordinal) { "v2-8" });

    public IReadOnlyList<ChangelogEntry>? Entries { get; set; }
    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override Node Build()
    {
        var entries = Entries is { Count: > 0 } ? Entries : DefaultEntries;
        string cat = _category.Value;
        string q = _query.Value.Trim();
        var expanded = _expanded.Value;

        var filtered = new List<ChangelogEntry>();
        for (int i = 0; i < entries.Count; i++)
        {
            var e = entries[i];
            if (cat != "All" && !string.Equals(e.Category, cat, StringComparison.OrdinalIgnoreCase)) continue;
            if (q.Length > 0 &&
                !e.Title.Contains(q, StringComparison.OrdinalIgnoreCase) &&
                !e.Summary.Contains(q, StringComparison.OrdinalIgnoreCase) &&
                !e.Version.Contains(q, StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }
            filtered.Add(e);
        }

        // Group by month preserving order
        var months = new List<string>();
        for (int i = 0; i < filtered.Count; i++)
        {
            if (!months.Contains(filtered[i].Month)) months.Add(filtered[i].Month);
        }

        var pills = new NodeList();
        for (int i = 0; i < Categories.Length; i++)
        {
            string c = Categories[i];
            pills.Add(BlockParts.PillButton(c, c == cat, () => _category.Value = c));
        }

        var toolbar = new Div
        {
            Class = "flex flex-wrap items-center justify-between gap-3",
            Children =
            [
                new Div { Class = "flex flex-wrap items-center gap-1.5", Children = pills },
                new SearchField
                {
                    Value = _query.Value,
                    ValueChanged = v => _query.Value = v,
                    Placeholder = "Filter releases...",
                    Size = ControlSize.Small,
                    Class = "w-56",
                },
            ],
        };

        var monthGroups = new NodeList();
        for (int m = 0; m < months.Count; m++)
        {
            string month = months[m];
            var itemsList = new NodeList();
            for (int i = 0; i < filtered.Count; i++)
            {
                var entry = filtered[i];
                if (entry.Month != month) continue;

                bool isOpen = expanded.Contains(entry.Id);
                string capturedId = entry.Id;
                BadgeVariant catVariant = entry.Category switch
                {
                    "Feature" => BadgeVariant.Accent,
                    "Improvement" => BadgeVariant.Success,
                    "Fix" => BadgeVariant.Warning,
                    _ => BadgeVariant.Default,
                };

                var cardChildren = new NodeList
                {
                    new Div
                    {
                        Class = "flex items-start justify-between gap-3",
                        Children =
                        [
                            new Div
                            {
                                Class = "flex flex-col gap-1.5 min-w-0",
                                Children =
                                [
                                    new Div
                                    {
                                        Class = "flex items-center gap-2 flex-wrap",
                                        Children =
                                        [
                                            new Badge { Variant = catVariant, Children = [new UIText(entry.Category)] },
                                            new Span { Class = "font-mono text-xs font-semibold text-foreground", Children = [new UIText(entry.Version)] },
                                            new Span { Class = "text-xs text-muted", Children = [new UIText(entry.Date)] },
                                        ],
                                    },
                                    new Div { Class = "text-sm font-semibold text-foreground", Children = [new UIText(entry.Title)] },
                                    new Div { Class = "text-xs text-secondary leading-relaxed", Children = [new UIText(entry.Summary)] },
                                ],
                            },
                            new UIButton
                            {
                                Class = "inline-flex items-center gap-1 rounded-control border border-border bg-surface-muted/60 px-2.5 py-1 text-xs font-medium text-secondary hover:text-foreground cursor-pointer shrink-0",
                                OnClick = _ => ToggleExpand(capturedId),
                                Children =
                                [
                                    new UIText(isOpen ? "Hide" : "Details"),
                                    BlockParts.Glyph(isOpen ? ArcIcons.ChevronUp : ArcIcons.ChevronDown, "size-3.5"),
                                ],
                            },
                        ],
                    },
                };

                if (isOpen && entry.Highlights.Count > 0)
                {
                    var bullets = new NodeList();
                    for (int h = 0; h < entry.Highlights.Count; h++)
                    {
                        bullets.Add(new Div
                        {
                            Class = "flex items-start gap-2 text-xs text-secondary",
                            Children =
                            [
                                BlockParts.Glyph(ArcIcons.Check, "size-3.5 text-accent mt-0.5 shrink-0"),
                                new UIText(entry.Highlights[h]),
                            ],
                        });
                    }
                    cardChildren.Add(new Div
                    {
                        Class = "mt-3 pt-3 border-t border-border-subtle flex flex-col gap-1.5",
                        Children = bullets,
                    });
                }

                itemsList.Add(new Div
                {
                    Class = "rounded-panel border border-border bg-surface-raised p-4 flex flex-col",
                    Children = cardChildren,
                });
            }

            monthGroups.Add(new Div
            {
                Class = "flex flex-col gap-3",
                Children =
                [
                    new Div
                    {
                        Class = "flex items-center gap-2",
                        Children =
                        [
                            BlockParts.Glyph(ArcIcons.Calendar, "size-3.5 text-muted"),
                            new Span { Class = "text-xs font-semibold uppercase tracking-wider text-muted", Children = [new UIText(month)] },
                        ],
                    },
                    new Div { Class = "flex flex-col gap-3 pl-3 border-l border-border-subtle", Children = itemsList },
                ],
            });
        }

        if (filtered.Count == 0)
        {
            monthGroups.Add(new Div
            {
                Class = "rounded-panel border border-dashed border-border p-8 text-center text-sm text-muted",
                Children = [new UIText("No release notes matched your filter.")],
            });
        }

        return BlockParts.Shell(
            "arc-block-changelog-feed",
            Class,
            Rest,
            [
                BlockParts.HeaderBar(
                    "Changelog",
                    "Product updates, performance wins, and bug fixes",
                    new Badge { Variant = BadgeVariant.Outline, Children = [new UIText(filtered.Count.ToString(CultureInfo.InvariantCulture) + " releases")] },
                    ArcIcons.Sparkles),
                new Div { Class = "p-5 flex flex-col gap-5", Children = [toolbar, new Div { Class = "flex flex-col gap-6", Children = monthGroups }] },
            ]);
    }

    private void ToggleExpand(string id)
    {
        var next = new HashSet<string>(_expanded.Peek(), StringComparer.Ordinal);
        if (!next.Add(id)) next.Remove(id);
        _expanded.Value = next;
    }
}
