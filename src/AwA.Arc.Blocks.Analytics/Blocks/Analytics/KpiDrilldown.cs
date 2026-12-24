using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using AwAUI;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Blocks;

/// <summary>Breakdown bar item shown in the expanded drilldown of <see cref="KpiDrilldown"/>.</summary>
public sealed record KpiDimensionItem(string Label, double Value, double ShareFraction, double DeltaPct);

/// <summary>Expandable KPI card dataset used by <see cref="KpiDrilldown"/>.</summary>
public sealed record KpiDrilldownMetric(
    string Id,
    string Label,
    string FormattedValue,
    double DeltaPct,
    string UnitPrefix,
    string UnitSuffix,
    IReadOnlyList<string> PeriodLabels,
    IReadOnlyList<double> CurrentSeries,
    IReadOnlyList<double> PriorSeries,
    IReadOnlyList<KpiDimensionItem> Breakdown);

/// <summary>
/// Row of KPI cards with inline <see cref="Sparkline"/> and period deltas. Clicking any card expands
/// its in-place detail panel with a trend <see cref="LineChart"/>, prior-period overlay toggle,
/// steppable cursor readout, and dimension breakdown bars.
/// </summary>
public sealed partial class KpiDrilldown : Component
{
    private readonly State<string> _selectedId = new("mrr");
    private readonly State<bool> _showPrior = new(true);
    private readonly State<int> _cursorIdx = new(11);
    private readonly State<string> _announcement = new("");

    public string Title { get; set; } = "KPI drilldown";
    public string Subtitle { get; set; } = "Select any headline KPI to inspect its trend, prior-period overlay, and dimension breakdown.";
    public IReadOnlyList<KpiDrilldownMetric> Metrics { get; set; } = DefaultMetrics;
    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override Node Build()
    {
        var tokens = ArcThemeManager.Tokens;
        var metrics = Metrics ?? Array.Empty<KpiDrilldownMetric>();
        if (metrics.Count == 0)
        {
            return BlockParts.Shell("arc-block-kpi-drilldown", Class, Rest, [BlockParts.HeaderBar(Title, Subtitle)]);
        }

        string selId = _selectedId.Value;
        var active = metrics.FirstOrDefault(m => string.Equals(m.Id, selId, StringComparison.Ordinal)) ?? metrics[0];
        bool showPrior = _showPrior.Value;
        int maxIdx = Math.Max(0, active.CurrentSeries.Count - 1);
        int cursor = Math.Clamp(_cursorIdx.Value, 0, maxIdx);

        // KPI Cards row
        var cards = new NodeList(metrics.Count);
        for (int i = 0; i < metrics.Count; i++)
        {
            var m = metrics[i];
            bool isSelected = string.Equals(m.Id, active.Id, StringComparison.Ordinal);
            bool positive = IsLowerBetter(m) ? m.DeltaPct <= 0 : m.DeltaPct >= 0;
            Color stroke = positive ? tokens.Series1 : tokens.Danger;

            var cardBtn = new UIButton
            {
                Key = m.Id,
                Class = BlockParts.Cn(
                    "arc-analytics-surface flex flex-col gap-2.5 rounded-panel border p-4 text-left cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
                    isSelected
                        ? "border-accent bg-accent-subtle/35 shadow-resting"
                        : "border-border bg-surface-raised hover:border-border-strong"),
                OnClick = _ =>
                {
                    _selectedId.Value = m.Id;
                    _cursorIdx.Value = Math.Max(0, m.CurrentSeries.Count - 1);
                    _announcement.Value = "Expanded " + m.Label + " drilldown.";
                },
                Children =
                [
                    new Div
                    {
                        Class = "flex items-center justify-between gap-2",
                        Children =
                        [
                            new UIText(m.Label) { Class = "text-xs font-medium text-secondary truncate" },
                            new Badge
                            {
                                Key = "badge-" + m.Id,
                                Variant = positive ? BadgeVariant.Success : BadgeVariant.Danger,
                                Children = [new UIText(BlockParts.FormatSignedPercent(m.DeltaPct))],
                            },
                        ],
                    },
                    new Div
                    {
                        Class = "flex items-end justify-between gap-3",
                        Children =
                        [
                            new UIText(m.FormattedValue) { Class = "text-xl font-semibold tracking-tight text-foreground tabular-nums" },
                            new Sparkline
                            {
                                Key = "spark-" + m.Id,
                                Values = m.CurrentSeries,
                                Width = 92f,
                                Height = 30f,
                                StrokeColor = stroke,
                                ShowArea = true,
                                ShowEndDot = true,
                            },
                        ],
                    },
                ],
            };
            cardBtn.Attributes["type"] = "button";
            cardBtn.Attributes["aria-pressed"] = isSelected ? "true" : "false";
            cards.Add(cardBtn);
        }

        // Trend chart series
        var chartSeries = new List<LineSeries>
        {
            new("Current period", active.CurrentSeries, tokens.Series1),
        };
        if (showPrior && active.PriorSeries.Count > 0)
        {
            chartSeries.Add(new("Prior period", active.PriorSeries, tokens.TextMuted));
        }

        double curPt = active.CurrentSeries[cursor];
        double priorPt = cursor < active.PriorSeries.Count ? active.PriorSeries[cursor] : curPt;
        double ptDiffPct = Math.Abs(priorPt) > 1e-6 ? ((curPt - priorPt) / priorPt) * 100.0 : 0;
        string ptLabel = cursor < active.PeriodLabels.Count ? active.PeriodLabels[cursor] : ("P" + (cursor + 1).ToString(CultureInfo.InvariantCulture));

        // Breakdown bars
        bool lowerBetterActive = IsLowerBetter(active);
        var breakdownRows = new NodeList(active.Breakdown.Count);
        for (int i = 0; i < active.Breakdown.Count; i++)
        {
            var b = active.Breakdown[i];
            bool deltaGood = lowerBetterActive ? b.DeltaPct <= 0 : b.DeltaPct >= 0;
            breakdownRows.Add(new Div
            {
                Class = "flex flex-col gap-1",
                Children =
                [
                    new Div
                    {
                        Class = "flex items-center justify-between text-xs gap-2",
                        Children =
                        [
                            new UIText(b.Label) { Class = "font-medium text-foreground truncate" },
                            new Div
                            {
                                Class = "flex items-center gap-2 shrink-0 tabular-nums",
                                Children =
                                [
                                    new UIText(active.UnitPrefix + BlockParts.FormatCompact(b.Value) + active.UnitSuffix) { Class = "font-semibold text-foreground" },
                                    new UIText(BlockParts.FormatSignedPercent(b.DeltaPct)) { Class = deltaGood ? "text-success font-medium" : "text-danger font-medium" },
                                ],
                            },
                        ],
                    },
                    BlockParts.ProgressBar(b.ShareFraction, i == 0 ? "bg-accent" : "bg-series-2", "h-2"),
                ],
            });
        }

        var detailPanel = new Div
        {
            Class = "grid grid-cols-1 lg:grid-cols-[1.45fr_1fr] gap-4 rounded-panel border border-border bg-surface-raised p-4",
            Children =
            [
                new Div
                {
                    Class = "flex flex-col gap-3 min-w-0",
                    Children =
                    [
                        new Div
                        {
                            Class = "flex items-center justify-between gap-2 flex-wrap",
                            Children =
                            [
                                new Div
                                {
                                    Class = "flex flex-col gap-0.5",
                                    Children =
                                    [
                                        new UIText(active.Label + " trend") { Class = "text-sm font-semibold text-foreground" },
                                        new UIText(string.Format(
                                            CultureInfo.InvariantCulture,
                                            "{0}: {1}{2}{3} ({4} vs prior)",
                                            ptLabel,
                                            active.UnitPrefix,
                                            curPt.ToString("N1", CultureInfo.InvariantCulture),
                                            active.UnitSuffix,
                                            BlockParts.FormatSignedPercent(ptDiffPct)))
                                        { Class = "text-xs text-secondary tabular-nums" },
                                    ],
                                },
                                new Switch
                                {
                                    Checked = showPrior,
                                    Label = "Prior period",
                                    OnCheckedChange = c => _showPrior.Value = c,
                                },
                            ],
                        },
                        new Div
                        {
                            Class = "overflow-x-auto",
                            Children =
                            [
                                new LineChart
                                {
                                    Series = chartSeries,
                                    Labels = active.PeriodLabels,
                                    Width = 480f,
                                    Height = 200f,
                                    ShowArea = true,
                                    ShowDots = true,
                                    ShowLegend = true,
                                    OnActiveIndexChanged = idx =>
                                    {
                                        if (idx.HasValue)
                                        {
                                            int clamped = Math.Clamp(idx.Value, 0, maxIdx);
                                            if (_cursorIdx.Peek() != clamped) _cursorIdx.Value = clamped;
                                        }
                                    },
                                },
                            ],
                        },
                        new Div
                        {
                            Class = "flex items-center gap-2 pt-1",
                            Children =
                            [
                                new UIText("Cursor") { Class = "text-xs font-medium text-secondary shrink-0" },
                                new Div
                                {
                                    Class = "flex-1",
                                    Children =
                                    [
                                        new Slider
                                        {
                                            Min = 0,
                                            Max = maxIdx,
                                            Step = 1,
                                            Value = cursor,
                                            ValueChanged = v => _cursorIdx.Value = Math.Clamp((int)Math.Round(v), 0, maxIdx),
                                        },
                                    ],
                                },
                                BlockParts.PillButton("←", false, () => { if (cursor > 0) _cursorIdx.Value = cursor - 1; }),
                                BlockParts.PillButton("→", false, () => { if (cursor < maxIdx) _cursorIdx.Value = cursor + 1; }),
                            ],
                        },
                    ],
                },
                new Div
                {
                    Class = "flex flex-col gap-3 border-t lg:border-t-0 lg:border-l border-border-subtle pt-4 lg:pt-0 lg:pl-4",
                    Children =
                    [
                        new Div
                        {
                            Class = "flex items-center justify-between",
                            Children =
                            [
                                new UIText("Dimension breakdown") { Class = "text-xs font-semibold uppercase tracking-wide text-secondary" },
                                new UIText("Share & YoY") { Class = "text-[11px] text-muted" },
                            ],
                        },
                        new Div { Class = "flex flex-col gap-3", Children = breakdownRows },
                    ],
                },
            ],
        };

        return BlockParts.Shell(
            "arc-block-kpi-drilldown",
            Class,
            Rest,
            [
                BlockParts.HeaderBar(Title, Subtitle, null, ArcIcons.ChartBar),
                new Div
                {
                    Class = "flex flex-col gap-4 p-5",
                    Children =
                    [
                        new Div { Class = "grid grid-cols-1 sm:grid-cols-2 lg:grid-cols-4 gap-3", Children = cards },
                        detailPanel,
                    ],
                },
                new BlockAnnouncer { Message = _announcement.Value },
            ]);
    }

    private static bool IsLowerBetter(KpiDrilldownMetric m)
        => string.Equals(m.Id, "churn", StringComparison.OrdinalIgnoreCase)
            || m.Label.Contains("churn", StringComparison.OrdinalIgnoreCase);

    private static readonly string[] Months = ["Aug", "Sep", "Oct", "Nov", "Dec", "Jan", "Feb", "Mar", "Apr", "May", "Jun", "Jul"];

    private static readonly KpiDrilldownMetric[] DefaultMetrics =
    [
        new("mrr", "Net MRR", "$418.2K", 14.8, "$", "K", Months,
            [312, 324, 336, 349, 362, 371, 380, 389, 396, 405, 412, 418.2],
            [274, 281, 290, 298, 309, 318, 327, 336, 344, 352, 358, 364.3],
            [
                new("Enterprise", 214_000, 0.51, 21.4),
                new("Mid-Market", 132_000, 0.32, 12.8),
                new("Self-Serve Pro", 54_200, 0.13, 6.4),
                new("Add-ons & Usage", 18_000, 0.04, 18.2),
            ]),
        new("active", "Weekly Active Teams", "6,840", 9.6, "", "", Months,
            [5210, 5380, 5510, 5690, 5820, 5940, 6120, 6280, 6410, 6580, 6710, 6840],
            [4780, 4890, 5020, 5140, 5260, 5390, 5510, 5640, 5780, 5920, 6080, 6240],
            [
                new("North America", 3490, 0.51, 11.2),
                new("Europe (EMEA)", 1980, 0.29, 10.4),
                new("Asia-Pacific", 960, 0.14, 7.8),
                new("LATAM", 410, 0.06, 4.1),
            ]),
        new("conv", "Trial → Paid", "24.6%", 3.2, "", "%", Months,
            [19.8, 20.1, 20.6, 21.2, 21.8, 22.1, 22.7, 23.0, 23.5, 23.9, 24.2, 24.6],
            [18.9, 19.1, 19.4, 19.8, 20.1, 20.3, 20.5, 20.8, 21.0, 21.2, 21.3, 21.4],
            [
                new("Product-Led Docs", 29.4, 0.44, 4.8),
                new("Template Gallery", 26.8, 0.29, 3.6),
                new("Sales-Assisted", 21.2, 0.18, 1.9),
                new("Partner Marketplace", 17.5, 0.09, -0.8),
            ]),
        new("churn", "Gross Churn", "1.4%", -0.6, "", "%", Months,
            [2.4, 2.3, 2.2, 2.1, 2.0, 1.9, 1.8, 1.7, 1.6, 1.5, 1.5, 1.4],
            [2.6, 2.5, 2.5, 2.4, 2.3, 2.3, 2.2, 2.2, 2.1, 2.1, 2.0, 2.0],
            [
                new("Starter Monthly", 2.9, 0.48, -0.9),
                new("Pro Monthly", 1.3, 0.28, -0.5),
                new("Business Annual", 0.7, 0.16, -0.3),
                new("Enterprise", 0.3, 0.08, -0.1),
            ]),
    ];
}
