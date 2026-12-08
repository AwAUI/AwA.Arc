using System;
using System.Collections.Generic;
using System.Globalization;
using AwAUI.UI;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Blocks;

/// <summary>Ranked breakdown item for <see cref="MetricsDashboard"/>.</summary>
public sealed record MetricsBreakdownRow(string Name, string Subtitle, double Value, double DeltaPercent);

/// <summary>
/// One-screen analytics overview with range selector (7D/30D/90D), selectable KPI metric tabs with rolling
/// <see cref="AnimatedCounter"/> totals, area <see cref="LineChart"/> with previous-period overlay toggle,
/// and two ranked breakdown lists (Top Pages and Top Referrers).
/// </summary>
public sealed partial class MetricsDashboard : Component
{
    private static readonly SegmentedOption[] RangeOptions =
    [
        new("7D", "7D"),
        new("30D", "30D"),
        new("90D", "90D"),
    ];

    private static readonly string[] Labels7D = ["Mon", "Tue", "Wed", "Thu", "Fri", "Sat", "Sun"];
    private static readonly string[] Labels30D = ["W1", "W2", "W3", "W4", "W5", "W6", "W7"];
    private static readonly string[] Labels90D = ["Jul", "Aug 1", "Aug 15", "Sep 1", "Sep 15", "Oct 1", "Oct 15"];

    private readonly State<string> _range = new("30D");
    private readonly State<string> _activeMetric = new("visitors");
    private readonly State<bool> _comparePrevious = new(true);
    private readonly State<string> _announcement = new("");

    public string Title { get; set; } = "Metrics dashboard";
    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override Node Build()
    {
        string range = _range.Value;
        string metric = _activeMetric.Value;
        bool compare = _comparePrevious.Value;
        double scale = range switch
        {
            "7D" => 0.25,
            "90D" => 2.85,
            _ => 1.0,
        };

        var actions = new Div
        {
            Class = "flex items-center gap-3 flex-wrap",
            Children =
            [
                new Switch
                {
                    Checked = compare,
                    CheckedChanged = v =>
                    {
                        _comparePrevious.Value = v;
                        _announcement.Value = v ? "Enabled previous period comparison" : "Disabled previous period comparison";
                    },
                    Label = "Previous period",
                },
                new SegmentedControl
                {
                    Options = RangeOptions,
                    Value = range,
                    ValueChanged = r =>
                    {
                        _range.Value = r;
                        _announcement.Value = "Switched analytics range to " + r;
                    },
                    Size = ControlSize.Small,
                },
            ],
        };

        var kpiRow = new Div
        {
            Class = "grid grid-cols-1 sm:grid-cols-2 lg:grid-cols-4 gap-3",
            Children =
            [
                BuildMetricTab("visitors", "Unique visitors", Math.Round(48200 * scale), "", "", 12.4, metric),
                BuildMetricTab("views", "Page views", Math.Round(186400 * scale), "", "", 8.7, metric),
                BuildMetricTab("conversion", "Conversion rate", range == "7D" ? 4.6 : range == "90D" ? 4.1 : 4.4, "", "%", 0.6, metric, "0.0"),
                BuildMetricTab("revenue", "Net revenue", Math.Round(94800 * scale), "$", "", 15.2, metric),
            ],
        };

        var (metricLabel, currentSeries, previousSeries) = GetSeries(metric, scale);
        string[] labels = range switch
        {
            "7D" => Labels7D,
            "90D" => Labels90D,
            _ => Labels30D,
        };

        var tokens = ArcThemeManager.Tokens;
        var seriesList = new List<LineSeries>
        {
            new(metricLabel + " (" + range + ")", currentSeries, tokens.Series1),
        };
        if (compare)
        {
            seriesList.Add(new LineSeries("Previous " + range, previousSeries, tokens.Series3));
        }

        var chartCard = new Div
        {
            Class = "flex flex-col gap-3 rounded-panel border border-border bg-surface-raised p-4",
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
                                new Span { Class = "text-sm font-semibold text-foreground", Children = [new UIText(metricLabel + " trend")] },
                                new Span { Class = "text-xs text-secondary", Children = [new UIText(compare ? "Overlaying current window against previous " + range : "Showing current " + range + " window")] },
                            ],
                        },
                        new Badge { Variant = BadgeVariant.Success, Children = [new UIText("Hover chart to inspect")] },
                    ],
                },
                new LineChart
                {
                    Series = seriesList,
                    Labels = labels,
                    Width = 680f,
                    Height = 230f,
                    ShowArea = true,
                    ShowDots = true,
                    ShowLegend = true,
                    Class = "w-full border-0 shadow-none p-0 bg-transparent",
                },
            ],
        };

        var breakdowns = new Div
        {
            Class = "grid grid-cols-1 lg:grid-cols-2 gap-4",
            Children =
            [
                BuildRankedList("Top pages", BuildTopPages(scale)),
                BuildRankedList("Top referrers", BuildTopReferrers(scale)),
            ],
        };

        var shell = new ScreenShell
        {
            Title = Title,
            Subtitle = "Real-time traffic, conversion, and attribution overview",
            Icon = ArcIcons.ChartLine,
            Actions = actions,
            Children =
            [
                new Div
                {
                    Class = "flex flex-col gap-5",
                    Children = [kpiRow, chartCard, breakdowns],
                },
            ],
        };

        var root = new Div
        {
            Children =
            [
                shell,
                new BlockAnnouncer { Message = _announcement.Value },
            ],
        };

        return BlockParts.Style(root, "arc-screen-metrics-dashboard", "w-full", Class, Rest);
    }

    private Div BuildMetricTab(
        string id,
        string label,
        double value,
        string prefix,
        string suffix,
        double delta,
        string activeMetric,
        string format = "N0")
    {
        bool active = string.Equals(id, activeMetric, StringComparison.Ordinal);
        bool positive = delta >= 0;
        return new Div
        {
            Class = BlockParts.Cn(
                "arc-screen-tile flex flex-col gap-1 rounded-panel border px-4 py-3 cursor-pointer",
                active ? "border-accent bg-accent-subtle/35 shadow-resting" : "border-border bg-surface-raised hover:border-border-strong"),
            OnClick = _ =>
            {
                _activeMetric.Value = id;
                _announcement.Value = "Inspecting " + label;
            },
            Children =
            [
                new Div
                {
                    Class = "flex items-center justify-between gap-2",
                    Children =
                    [
                        new Span { Class = "text-xs font-medium text-secondary", Children = [new UIText(label)] },
                        new Span
                        {
                            Class = BlockParts.Cn("text-[11px] font-semibold tabular-nums", positive ? "text-success" : "text-danger"),
                            Children = [new UIText(BlockParts.FormatSignedPercent(delta))],
                        },
                    ],
                },
                new AnimatedCounter
                {
                    Value = value,
                    Prefix = string.IsNullOrEmpty(prefix) ? null : prefix,
                    Suffix = string.IsNullOrEmpty(suffix) ? null : suffix,
                    Format = format,
                    Class = "text-2xl font-semibold tracking-tight text-foreground tabular-nums",
                },
            ],
        };
    }

    private static Div BuildRankedList(string heading, IReadOnlyList<MetricsBreakdownRow> rows)
    {
        double maxVal = 1;
        for (int i = 0; i < rows.Count; i++)
        {
            if (rows[i].Value > maxVal) maxVal = rows[i].Value;
        }

        var items = new NodeList();
        for (int i = 0; i < rows.Count; i++)
        {
            var r = rows[i];
            bool positive = r.DeltaPercent >= 0;
            items.Add(new Div
            {
                Class = "flex flex-col gap-1.5 py-2 border-b border-border-subtle last:border-b-0",
                Children =
                [
                    new Div
                    {
                        Class = "flex items-center justify-between gap-2 text-xs",
                        Children =
                        [
                            new Div
                            {
                                Class = "flex items-center gap-2 min-w-0",
                                Children =
                                [
                                    new Span { Class = "font-semibold text-foreground truncate", Children = [new UIText(r.Name)] },
                                    new Span { Class = "text-[11px] text-muted truncate", Children = [new UIText(r.Subtitle)] },
                                ],
                            },
                            new Div
                            {
                                Class = "flex items-center gap-2 shrink-0 tabular-nums",
                                Children =
                                [
                                    new Span { Class = "font-semibold text-foreground", Children = [new UIText(BlockParts.FormatCompact(r.Value))] },
                                    new Span
                                    {
                                        Class = BlockParts.Cn("text-[11px] font-medium", positive ? "text-success" : "text-danger"),
                                        Children = [new UIText(BlockParts.FormatSignedPercent(r.DeltaPercent))],
                                    },
                                ],
                            },
                        ],
                    },
                    BlockParts.ProgressBar(r.Value / maxVal, "bg-accent", "h-1.5"),
                ],
            });
        }

        return new Div
        {
            Class = "flex flex-col gap-2 rounded-panel border border-border bg-surface-raised p-4",
            Children =
            [
                new Span { Class = "text-sm font-semibold text-foreground", Children = [new UIText(heading)] },
                new Div { Class = "flex flex-col", Children = items },
            ],
        };
    }

    private static (string Label, double[] Current, double[] Previous) GetSeries(string metric, double scale) => metric switch
    {
        "views" => (
            "Page views",
            ScaleValues([22400, 25100, 24800, 27900, 29300, 26100, 30800], scale),
            ScaleValues([19800, 21400, 22100, 23600, 24900, 22800, 26200], scale)),
        "conversion" => (
            "Conversion rate (%)",
            [3.9, 4.1, 4.3, 4.2, 4.6, 4.5, 4.8],
            [3.5, 3.6, 3.7, 3.8, 3.9, 3.8, 4.1]),
        "revenue" => (
            "Net revenue ($)",
            ScaleValues([11200, 12600, 13400, 12900, 14800, 14100, 15800], scale),
            ScaleValues([9600, 10200, 11100, 10900, 11800, 11500, 12900], scale)),
        _ => (
            "Unique visitors",
            ScaleValues([5800, 6400, 6900, 6700, 7600, 7100, 8200], scale),
            ScaleValues([5100, 5400, 5700, 5900, 6200, 6000, 6800], scale)),
    };

    private static double[] ScaleValues(double[] values, double scale)
    {
        var result = new double[values.Length];
        for (int i = 0; i < values.Length; i++)
        {
            result[i] = Math.Round(values[i] * scale);
        }
        return result;
    }

    private static MetricsBreakdownRow[] BuildTopPages(double scale) =>
    [
        new("/docs/getting-started", "Quickstart guide", Math.Round(42600 * scale), 14.2),
        new("/components", "Component showcase", Math.Round(31900 * scale), 9.6),
        new("/pricing", "Plans & billing", Math.Round(24100 * scale), 6.1),
        new("/changelog", "Release notes", Math.Round(16800 * scale), -2.4),
        new("/blog/arc-design-system", "Engineering blog", Math.Round(12400 * scale), 18.5),
    ];

    private static MetricsBreakdownRow[] BuildTopReferrers(double scale) =>
    [
        new("github.com", "Open-source repositories", Math.Round(28400 * scale), 19.3),
        new("google.com", "Organic search", Math.Round(22900 * scale), 7.8),
        new("news.ycombinator.com", "Community discussions", Math.Round(11600 * scale), 31.0),
        new("x.com", "Product launches", Math.Round(8900 * scale), -4.1),
        new("direct", "Bookmarks & typed URL", Math.Round(15200 * scale), 5.4),
    ];
}
