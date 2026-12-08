using System;
using System.Globalization;
using AwAUI;
using AwAUI.UI;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Blocks;

/// <summary>
/// Interactive zoom walkthrough (Workspace → Dashboard → Metric → Data Point) with
/// zoom level selector/slider, callout annotations, and a live nested preview frame.
/// </summary>
public sealed partial class ZoomIntoUi : Component
{
    private static readonly string[] LevelNames = ["Workspace", "Dashboard", "Metric", "Data Point"];
    private static readonly string[] LevelCaptions =
    [
        "1.0× · Full workspace shell with sidebar navigation, live status header, and multi-team KPIs.",
        "1.6× · Focused analytics canvas comparing Net Revenue Retention across enterprise cohorts.",
        "2.4× · Isolated MRR Expansion card with rolling delta, sparkline trend, and anomaly marker.",
        "3.5× · Individual Oct 18 expansion event: Acme Corp upgraded +42 seats (+$3,780/mo).",
    ];
    private static readonly double[] RevenueSeries = [42, 46, 49, 53, 58, 62, 74, 79, 86];

    private readonly State<int> _level = new(1);

    public string Heading { get; set; } = "Zoom into every layer of the product";
    public string Subheading { get; set; } = "Move from the whole workspace down to a single revenue event.";
    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override Node Build()
    {
        int level = Math.Clamp(_level.Value, 0, LevelNames.Length - 1);

        var levelPills = new NodeList();
        for (int i = 0; i < LevelNames.Length; i++)
        {
            int captured = i;
            levelPills.Add(BlockParts.PillButton(LevelNames[i], i == level, () => _level.Value = captured));
        }

        // Nested live UI frame that reveals progressively deeper detail at each zoom level
        var dataPointCallout = new Div
        {
            Class = BlockParts.Cn(
                "rounded-control border px-3 py-2 flex items-center justify-between gap-2 text-xs transition-colors",
                level == 3 ? "border-accent bg-accent-subtle/40 shadow-resting" : "border-border-subtle bg-surface"),
            Children =
            [
                new Div
                {
                    Class = "flex items-center gap-2",
                    Children =
                    [
                        new Span { Class = "size-2.5 rounded-pill bg-accent inline-block shrink-0" },
                        new Span { Class = "font-medium text-foreground", Children = [new UIText("Oct 18 · Acme Corp (+42 seats)")] },
                    ],
                },
                new Badge { Variant = BadgeVariant.Success, Children = [new UIText("+$3,780/mo")] },
            ],
        };

        var metricFrame = new Div
        {
            Class = BlockParts.Cn(
                "rounded-panel border p-4 flex flex-col gap-3 transition-colors",
                level == 2 ? "border-accent bg-surface shadow-raised" : "border-border bg-surface-raised"),
            Children =
            [
                new Div
                {
                    Class = "flex items-baseline justify-between gap-2",
                    Children =
                    [
                        new Div
                        {
                            Class = "flex flex-col",
                            Children =
                            [
                                new Span { Class = "text-[11px] uppercase tracking-wider text-muted", Children = [new UIText("Expansion MRR")] },
                                new Span { Class = "text-2xl font-semibold tracking-tight text-foreground tabular-nums", Children = [new UIText("$86,400")] },
                            ],
                        },
                        new Badge { Variant = BadgeVariant.Success, Children = [new UIText("+18.4% MoM")] },
                    ],
                },
                new Sparkline { Values = RevenueSeries, Width = 320f, Height = 56f, ShowArea = true, ShowEndDot = true },
                dataPointCallout,
            ],
        };

        var dashboardFrame = new Div
        {
            Class = BlockParts.Cn(
                "rounded-panel border p-4 flex flex-col gap-3 transition-colors",
                level == 1 ? "border-accent bg-surface-raised shadow-raised" : "border-border-subtle bg-surface-muted/40"),
            Children =
            [
                new Div
                {
                    Class = "flex items-center justify-between text-xs",
                    Children =
                    [
                        new Span { Class = "font-semibold text-foreground", Children = [new UIText("Revenue & Retention Dashboard")] },
                        new Badge { Variant = BadgeVariant.Outline, Children = [new UIText("Last 30 days")] },
                    ],
                },
                level <= 1
                    ? new Div
                    {
                        Class = "grid grid-cols-1 md:grid-cols-3 gap-3",
                        Children =
                        [
                            BlockParts.KpiTile("Net Retention", "124%", "+4.2%", true),
                            BlockParts.KpiTile("Active Orgs", "1,482", "+92", true),
                            BlockParts.KpiTile("Churn Rate", "0.8%", "-0.3%", true),
                        ],
                    }
                    : new Div(),
                metricFrame,
            ],
        };

        var workspaceFrame = new Div
        {
            Class = BlockParts.Cn(
                "rounded-panel border p-4 flex flex-col gap-3 transition-colors",
                level == 0 ? "border-accent bg-surface shadow-raised" : "border-border-subtle bg-background/60"),
            Children =
            [
                new Div
                {
                    Class = "flex items-center justify-between pb-2 border-b border-border-subtle text-xs",
                    Children =
                    [
                        new Div
                        {
                            Class = "flex items-center gap-2",
                            Children =
                            [
                                BlockParts.Glyph(ArcIcons.Layers, "size-3.5 text-accent"),
                                new Span { Class = "font-semibold text-foreground", Children = [new UIText("Arc Cloud Workspace")] },
                                new Span { Class = "text-muted", Children = [new UIText("/ Analytics / " + LevelNames[level])] },
                            ],
                        },
                        new Badge { Variant = BadgeVariant.Accent, Children = [new UIText("Depth " + (level + 1).ToString(CultureInfo.InvariantCulture) + "/4")] },
                    ],
                },
                dashboardFrame,
            ],
        };

        var controls = new Div
        {
            Class = "rounded-panel border border-border-subtle bg-surface-muted/40 px-4 py-3 flex flex-wrap items-center justify-between gap-4",
            Children =
            [
                new Div { Class = "flex flex-wrap items-center gap-1.5", Children = levelPills },
                new Div
                {
                    Class = "flex items-center gap-3 min-w-[200px]",
                    Children =
                    [
                        BlockParts.Glyph(ArcIcons.ZoomOut, "size-4 text-muted"),
                        new Div
                        {
                            Class = "flex-1",
                            Children =
                            [
                                new Slider
                                {
                                    Min = 0,
                                    Max = LevelNames.Length - 1,
                                    Step = 1,
                                    Value = level,
                                    ValueChanged = v => _level.Value = Math.Clamp((int)Math.Round(v), 0, LevelNames.Length - 1),
                                },
                            ],
                        },
                        BlockParts.Glyph(ArcIcons.ZoomIn, "size-4 text-accent"),
                    ],
                },
            ],
        };

        return BlockParts.Shell(
            "arc-block-zoom-into-ui",
            Class,
            Rest,
            [
                BlockParts.HeaderBar(Heading, Subheading, new Badge { Variant = BadgeVariant.Accent, Children = [new UIText(LevelNames[level])] }, ArcIcons.ZoomIn),
                new Div
                {
                    Class = "p-5 flex flex-col gap-4",
                    Children =
                    [
                        controls,
                        new Div
                        {
                            Class = "rounded-control border border-accent/30 bg-accent-subtle/20 px-4 py-2.5 text-xs text-foreground font-medium",
                            Children = [new UIText(LevelCaptions[level])],
                        },
                        workspaceFrame,
                    ],
                },
            ]);
    }
}
