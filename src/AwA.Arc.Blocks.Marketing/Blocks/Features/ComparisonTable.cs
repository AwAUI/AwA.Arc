using System;
using System.Collections.Generic;
using AwAUI;
using AwAUI.UI;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Blocks;

/// <summary>Support level for a comparison cell in <see cref="ComparisonTable"/>.</summary>
public enum ComparisonCellKind
{
    Included,
    Partial,
    Missing,
}

/// <summary>A feature row in <see cref="ComparisonTable"/>.</summary>
public sealed record ComparisonRow(
    string Category,
    string Feature,
    ComparisonCellKind Arc,
    ComparisonCellKind LegacyKit,
    ComparisonCellKind HandRolled,
    string? Note = null);

/// <summary>
/// Us-vs-them comparison matrix with highlighted Arc column, category sections,
/// Desktop Table / Compact Stacked view toggle, and check/cross/partial badges.
/// </summary>
public sealed partial class ComparisonTable : Component
{
    private static readonly ComparisonRow[] DefaultRows =
    [
        new("Architecture", "NativeAOT & IL trimming compatible", ComparisonCellKind.Included, ComparisonCellKind.Missing, ComparisonCellKind.Partial, "Zero reflection at runtime"),
        new("Architecture", "Compile-time Tailwind CSS v4 tokens", ComparisonCellKind.Included, ComparisonCellKind.Missing, ComparisonCellKind.Missing),
        new("Architecture", "Cross-platform desktop + web parity", ComparisonCellKind.Included, ComparisonCellKind.Partial, ComparisonCellKind.Partial),
        new("Craft & Motion", "Critically damped spring presets", ComparisonCellKind.Included, ComparisonCellKind.Partial, ComparisonCellKind.Missing),
        new("Craft & Motion", "Automatic reduced-motion fallbacks", ComparisonCellKind.Included, ComparisonCellKind.Partial, ComparisonCellKind.Partial),
        new("Accessibility", "Roving keyboard focus & ARIA roles", ComparisonCellKind.Included, ComparisonCellKind.Partial, ComparisonCellKind.Missing),
        new("Accessibility", "Live-region BlockAnnouncer support", ComparisonCellKind.Included, ComparisonCellKind.Missing, ComparisonCellKind.Missing),
    ];

    private readonly State<bool> _stacked = new(false);
    private readonly State<string> _category = new("All");

    public string Heading { get; set; } = "Why teams switch to AwA.Arc";
    public string Subheading { get; set; } = "Compare production readiness across architecture, motion, and accessibility.";
    public IReadOnlyList<ComparisonRow>? Rows { get; set; }
    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override Node Build()
    {
        var rows = Rows is { Count: > 0 } ? Rows : DefaultRows;
        bool stacked = _stacked.Value;
        string activeCat = _category.Value;

        var categories = new List<string> { "All" };
        for (int i = 0; i < rows.Count; i++)
        {
            if (!categories.Contains(rows[i].Category)) categories.Add(rows[i].Category);
        }

        var visible = new List<ComparisonRow>();
        for (int i = 0; i < rows.Count; i++)
        {
            if (activeCat == "All" || rows[i].Category == activeCat) visible.Add(rows[i]);
        }

        var viewToggle = new Div
        {
            Class = "flex items-center gap-1.5",
            Children =
            [
                BlockParts.PillButton("Table", !stacked, () => _stacked.Value = false, null, ArcIcons.Table),
                BlockParts.PillButton("Stacked", stacked, () => _stacked.Value = true, null, ArcIcons.Rows2),
            ],
        };

        var catPills = new NodeList();
        for (int i = 0; i < categories.Count; i++)
        {
            string c = categories[i];
            catPills.Add(BlockParts.PillButton(c, c == activeCat, () => _category.Value = c));
        }

        Node matrix;
        if (stacked)
        {
            var stackCards = new NodeList();
            for (int i = 0; i < visible.Count; i++)
            {
                var r = visible[i];
                stackCards.Add(new Div
                {
                    Class = "rounded-panel border border-border bg-surface-raised p-4 flex flex-col gap-3",
                    Children =
                    [
                        new Div
                        {
                            Class = "flex items-center justify-between gap-2",
                            Children =
                            [
                                new Div { Class = "text-sm font-semibold text-foreground", Children = [new UIText(r.Feature)] },
                                new Badge { Variant = BadgeVariant.Outline, Children = [new UIText(r.Category)] },
                            ],
                        },
                        new Div
                        {
                            Class = "grid grid-cols-3 gap-2 text-xs",
                            Children =
                            [
                                StackedCell("AwA.Arc", r.Arc, highlight: true),
                                StackedCell("Legacy UI Kit", r.LegacyKit, highlight: false),
                                StackedCell("Hand-rolled", r.HandRolled, highlight: false),
                            ],
                        },
                    ],
                });
            }
            matrix = new Div { Class = "grid grid-cols-1 md:grid-cols-2 gap-3", Children = stackCards };
        }
        else
        {
            var tableRows = new NodeList
            {
                new Div
                {
                    Class = "grid grid-cols-12 items-center border-b border-border bg-surface-muted/50 px-4 py-3 text-xs font-semibold",
                    Children =
                    [
                        new Div { Class = "col-span-6 text-secondary", Children = [new UIText("Capability")] },
                        new Div { Class = "col-span-2 text-center text-accent", Children = [new UIText("AwA.Arc")] },
                        new Div { Class = "col-span-2 text-center text-secondary", Children = [new UIText("Legacy Kit")] },
                        new Div { Class = "col-span-2 text-center text-secondary", Children = [new UIText("Hand-rolled")] },
                    ],
                },
            };

            string? lastCat = null;
            for (int i = 0; i < visible.Count; i++)
            {
                var r = visible[i];
                if (r.Category != lastCat)
                {
                    lastCat = r.Category;
                    tableRows.Add(new Div
                    {
                        Class = "bg-surface-muted/30 px-4 py-1.5 text-[11px] font-semibold uppercase tracking-wider text-muted border-b border-border-subtle",
                        Children = [new UIText(r.Category)],
                    });
                }

                tableRows.Add(new Div
                {
                    Class = "grid grid-cols-12 items-center border-b border-border-subtle last:border-b-0 px-4 py-3 text-xs",
                    Children =
                    [
                        new Div
                        {
                            Class = "col-span-6 pr-3 flex flex-col gap-0.5",
                            Children =
                            [
                                new Span { Class = "font-medium text-foreground", Children = [new UIText(r.Feature)] },
                                !string.IsNullOrEmpty(r.Note)
                                    ? new Span { Class = "text-[11px] text-muted", Children = [new UIText(r.Note)] }
                                    : new Span(),
                            ],
                        },
                        new Div { Class = "col-span-2 flex justify-center rounded-control bg-accent-subtle/40 py-1", Children = [CellBadge(r.Arc)] },
                        new Div { Class = "col-span-2 flex justify-center", Children = [CellBadge(r.LegacyKit)] },
                        new Div { Class = "col-span-2 flex justify-center", Children = [CellBadge(r.HandRolled)] },
                    ],
                });
            }

            matrix = new Div
            {
                Class = "rounded-panel border border-border overflow-hidden bg-surface",
                Children = tableRows,
            };
        }

        return BlockParts.Shell(
            "arc-block-comparison-table",
            Class,
            Rest,
            [
                BlockParts.HeaderBar(Heading, Subheading, viewToggle, ArcIcons.Table),
                new Div
                {
                    Class = "p-5 flex flex-col gap-4",
                    Children =
                    [
                        new Div { Class = "flex flex-wrap items-center gap-1.5", Children = catPills },
                        matrix,
                    ],
                },
            ]);
    }

    private static Div StackedCell(string name, ComparisonCellKind kind, bool highlight) => new()
    {
        Class = BlockParts.Cn(
            "rounded-control border px-2.5 py-2 flex flex-col items-center gap-1.5",
            highlight ? "border-accent/50 bg-accent-subtle/35" : "border-border-subtle bg-surface"),
        Children =
        [
            new Span { Class = highlight ? "text-[11px] font-semibold text-accent" : "text-[11px] text-muted", Children = [new UIText(name)] },
            CellBadge(kind),
        ],
    };

    private static Badge CellBadge(ComparisonCellKind kind) => kind switch
    {
        ComparisonCellKind.Included => new Badge
        {
            Variant = BadgeVariant.Success,
            Children = [BlockParts.Glyph(ArcIcons.Check, "size-3"), new UIText("Yes")],
        },
        ComparisonCellKind.Partial => new Badge
        {
            Variant = BadgeVariant.Warning,
            Children = [BlockParts.Glyph(ArcIcons.Minus, "size-3"), new UIText("Partial")],
        },
        _ => new Badge
        {
            Variant = BadgeVariant.Outline,
            Children = [BlockParts.Glyph(ArcIcons.X, "size-3"), new UIText("No")],
        },
    };
}
