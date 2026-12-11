using System;
using System.Collections.Generic;
using System.Globalization;
using System.Runtime.CompilerServices;
using AwA.Arc.Gallery.Catalog;
using AwAUI;
using AwAUI.UI;
using ArcButton = AwA.Arc.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Gallery.Demos.Components;

/// <summary>
/// Dedicated 1:1 ArcGallery showcase for <see cref="BarChart"/>, registered via
/// <see cref="ComponentDemoRegistry.RegisterComponent"/> to take precedence over the Track 3 fallback.
/// Demonstrates official TKCode.Arc <c>BarChart</c> headline + average line + range zoom,
/// multi-series grouped and stacked modes with interactive legend, horizontal bars, and an interactive Playground.
/// </summary>
public static partial class BarChartDemo
{
    private static readonly DateTime s_today = new(2026, 9, 21);
    private static readonly CultureInfo s_enUs = global::AwA.Arc.ArcCulture.Get("en-US");

    private static readonly string[] s_months = ["Jan", "Feb", "Mar", "Apr", "May", "Jun"];

    private static readonly BarSeries[] s_revenueSeries =
    [
        new("enterprise", "Enterprise", [68, 74, 82, 91, 98, 112]),
        new("growth", "Growth", [44, 52, 56, 61, 67, 74]),
        new("self-serve", "Self-serve", [28, 31, 34, 38, 41, 46]),
    ];

    private static readonly ChartDatum[] s_endpointLatency =
    [
        new("Auth Token", 18),
        new("Search Index", 42),
        new("Feed Rank", 64),
        new("PDF Export", 118),
        new("Image Resize", 86),
        new("Webhook Fanout", 54),
    ];

    private static readonly ChartDatum[] s_quarterlyQuick =
    [
        new("Q1", 120),
        new("Q2", 185),
        new("Q3", 162),
        new("Q4", 240),
    ];

    private static readonly PlaygroundChoice[] s_orientationChoices =
    [
        new("Vertical", "Vertical"),
        new("Horizontal", "Horizontal"),
    ];

    private static readonly PlaygroundChoice[] s_modeChoices =
    [
        new("Grouped", "Grouped"),
        new("Stacked", "Stacked"),
    ];

    #pragma warning disable CA2255
    [ModuleInitializer]
    #pragma warning restore CA2255
    internal static void Register()
    {
        ComponentDemoRegistry.RegisterComponent("bar-chart", BuildSpec);
    }

    /// <summary>Builds deterministic daily active-minute records for 7, 14, or 30 days.</summary>
    public static (string Period, string[] Keys, ChartDatum[] Data) BuildActiveMinutesData(int days)
    {
        var start = s_today.AddDays(-(days - 1));
        string period = $"{start.ToString("MMM d", s_enUs)}–{s_today.ToString("MMM d, yyyy", s_enUs)}";
        var keys = new string[days];
        var data = new ChartDatum[days];
        var rng = new Random(days * 17 + 42);

        for (int i = 0; i < days; i++)
        {
            var day = start.AddDays(i);
            keys[i] = day.ToString("yyyy-MM-dd", s_enUs);
            string label = days <= 7
                ? day.ToString("ddd", s_enUs)
                : day.ToString("MMM d", s_enUs);
            double wave = Math.Sin(i / 7.0 * Math.PI * 2.0) * 14.0;
            double value = Math.Round(Math.Clamp(46.0 + wave + (rng.NextDouble() - 0.5) * 28.0, 12.0, 96.0));
            data[i] = new ChartDatum(label, value);
        }
        return (period, keys, data);
    }

    public static (string[] Labels, BarSeries[] Series) BuildQuarterlyRevenueData() => (s_months, s_revenueSeries);

    public static ChartDatum[] BuildLatencyData() => s_endpointLatency;

    public static ComponentPageSpec BuildSpec() => new(
        [
            new ComponentDemoSection(
                "Active minutes & range zoom",
                "Official Arc single-series bar chart: staggered spring entrance, live headline reading the daily average at rest and the scrubbed bar while exploring, dashed average reference line with automatic tick avoidance, and 1–2–5 nice value ticks. Switch between 7, 14, and 30 days or use arrow keys to scrub.",
                _ => new ActiveMinutesDemo(),
                """
                new BarChart
                {
                    Label = "Active minutes",
                    Period = "Sep 15–Sep 21, 2026",
                    Unit = "min",
                    ShowHeadline = true,
                    ShowAverage = true,
                    ShowGrid = true,
                    ShowLabels = true,
                    Data = weekData,
                };
                """,
                IsHero: true,
                Playground: BuildPlayground()),
            new ComponentDemoSection(
                "Multi-series grouped & stacked",
                "Compare multiple series side-by-side or stacked cumulatively. Hover legend pills to spotlight a series, or click pills to collapse and rescale the axis smoothly on springs.",
                _ => new MultiSeriesDemo(),
                """
                new BarChart
                {
                    Title = "Monthly revenue by tier ($K)",
                    Unit = "k",
                    Mode = BarChartMode.Grouped,
                    Labels = ["Jan", "Feb", "Mar", "Apr", "May", "Jun"],
                    Series =
                    [
                        new BarSeries("enterprise", "Enterprise", [68, 74, 82, 91, 98, 112]),
                        new BarSeries("growth", "Growth", [44, 52, 56, 61, 67, 74]),
                        new BarSeries("self-serve", "Self-serve", [28, 31, 34, 38, 41, 46]),
                    ],
                };
                """),
            new ComponentDemoSection(
                "Horizontal bar chart",
                "Flip to horizontal orientation for ranked category comparisons where longer labels read naturally along the left gutter, paired with right-end value labels and a vertical average reference line.",
                _ => new HorizontalBarsDemo(),
                """
                new BarChart
                {
                    Title = "P95 API latency by endpoint",
                    Unit = "ms",
                    Orientation = BarChartOrientation.Horizontal,
                    ShowValueLabels = true,
                    ShowAverage = true,
                    DashedGrid = true,
                    Data = latencyData,
                };
                """),
            new ComponentDemoSection(
                "Compact single-series card",
                "Drop-in backward-compatible ChartDatum API with optional per-category Series1–4 palette cycling and gridless compact styling.",
                _ => new BarChart
                {
                    Data = s_quarterlyQuick,
                    Width = 360f,
                    Height = 160f,
                    ShowGrid = false,
                    ShowLabels = true,
                    ColorByCategory = true,
                    ShowValueLabels = true,
                },
                """
                new BarChart
                {
                    Data = [new("Q1", 120), new("Q2", 185), new("Q3", 162), new("Q4", 240)],
                    Width = 360f,
                    Height = 160f,
                    ShowGrid = false,
                    ColorByCategory = true,
                    ShowValueLabels = true,
                };
                """),
        ],
        [
            new("Data", "IReadOnlyList<ChartDatum>", "[]", "Single-series labeled numeric data (convenience mode)."),
            new("Series", "IReadOnlyList<BarSeries>?", "null", "Multi-series dataset (Key, Name, Values, optional Color)."),
            new("Labels", "IReadOnlyList<string>?", "null", "Category labels aligned with Series indices."),
            new("Mode", "BarChartMode", "Grouped", "Multi-series bar layout: Grouped (side-by-side) or Stacked (cumulative)."),
            new("Orientation", "BarChartOrientation", "Vertical", "Chart orientation: Vertical columns or Horizontal bars."),
            new("ShowGrid / DashedGrid", "bool", "true / false", "Shows subtle horizontal/vertical gridlines, optionally dashed (3px)."),
            new("ShowLabels / ShowXAxis", "bool", "true", "Shows smart non-overlapping category axis labels."),
            new("ShowYAxis", "bool", "true", "Shows nice-number 1–2–5 value axis ticks."),
            new("ShowHeadline / Period", "bool? / string?", "auto / null", "Shows official Arc average/active-bar headline readout."),
            new("ShowAverage", "bool?", "auto", "Draws dashed average reference line and \"Avg ...\" gutter label."),
            new("ShowValueLabels", "bool", "false", "Draws formatted numeric labels above vertical bars or beside horizontal bars."),
            new("ShowLegend", "bool?", "auto", "Shows interactive series toggle pills in multi-series mode."),
            new("CornerRadius / MaxBarWidth", "float", "4 / 28", "Leading-end corner radius and maximum bar width in logical pixels."),
            new("AnimateOnMount", "bool", "true", "Plays staggered left-to-right spring bar growth under Full motion."),
            new("Width / Height", "float", "auto / 220", "Optional fixed width (0 fills container) and plot height in logical pixels."),
            new("OnActiveChanged", "Action<int?, string?>?", "null", "Invoked when pointer hover or keyboard navigation changes active bar."),
        ],
        Guidance: "Use BarChart to compare discrete quantities across categories or time periods. Use single-series mode with ShowHeadline and ShowAverage for daily/weekly metric tracking, multi-series Grouped or Stacked for tier breakdowns, and Horizontal orientation when category labels are long.");

    private static ComponentPlaygroundSpec BuildPlayground() => new(
        "BarChart",
        [
            new PlaygroundKnob("Orientation", PlaygroundKnobKind.Choice, "Vertical", Group: "Layout", Choices: s_orientationChoices),
            new PlaygroundKnob("Mode", PlaygroundKnobKind.Choice, "Grouped", Group: "Layout", Choices: s_modeChoices),
            new PlaygroundKnob("ShowGrid", PlaygroundKnobKind.Switch, true, Group: "Appearance"),
            new PlaygroundKnob("DashedGrid", PlaygroundKnobKind.Switch, false, Group: "Appearance"),
            new PlaygroundKnob("ShowValueLabels", PlaygroundKnobKind.Switch, false, Group: "Appearance"),
            new PlaygroundKnob("ShowLegend", PlaygroundKnobKind.Switch, true, Group: "Appearance"),
            new PlaygroundKnob("ShowAverage", PlaygroundKnobKind.Switch, false, Group: "Appearance"),
        ],
        (knobs, _) =>
        {
            string orientStr = knobs.TryGetValue("Orientation", out var ov) ? Convert.ToString(ov, CultureInfo.InvariantCulture) ?? "Vertical" : "Vertical";
            var orient = orientStr == "Horizontal" ? BarChartOrientation.Horizontal : BarChartOrientation.Vertical;
            string modeStr = knobs.TryGetValue("Mode", out var mv) ? Convert.ToString(mv, CultureInfo.InvariantCulture) ?? "Grouped" : "Grouped";
            var mode = modeStr == "Stacked" ? BarChartMode.Stacked : BarChartMode.Grouped;
            bool showGrid = !knobs.TryGetValue("ShowGrid", out var sg) || Convert.ToBoolean(sg, CultureInfo.InvariantCulture);
            bool dashedGrid = knobs.TryGetValue("DashedGrid", out var dg) && Convert.ToBoolean(dg, CultureInfo.InvariantCulture);
            bool showValues = knobs.TryGetValue("ShowValueLabels", out var sv) && Convert.ToBoolean(sv, CultureInfo.InvariantCulture);
            bool showLegend = !knobs.TryGetValue("ShowLegend", out var sl) || Convert.ToBoolean(sl, CultureInfo.InvariantCulture);
            bool showAvg = knobs.TryGetValue("ShowAverage", out var sa) && Convert.ToBoolean(sa, CultureInfo.InvariantCulture);

            return new BarChart
            {
                Label = "Monthly revenue by tier",
                Unit = "k",
                Orientation = orient,
                Mode = mode,
                ShowGrid = showGrid,
                DashedGrid = dashedGrid,
                ShowValueLabels = showValues,
                ShowLegend = showLegend,
                ShowAverage = showAvg,
                Height = orient == BarChartOrientation.Horizontal ? 250f : 220f,
                Labels = s_months,
                Series = s_revenueSeries,
            };
        },
        knobs =>
        {
            string orientStr = knobs.TryGetValue("Orientation", out var ov) ? Convert.ToString(ov, CultureInfo.InvariantCulture) ?? "Vertical" : "Vertical";
            string modeStr = knobs.TryGetValue("Mode", out var mv) ? Convert.ToString(mv, CultureInfo.InvariantCulture) ?? "Grouped" : "Grouped";
            bool showGrid = !knobs.TryGetValue("ShowGrid", out var sg) || Convert.ToBoolean(sg, CultureInfo.InvariantCulture);
            bool dashedGrid = knobs.TryGetValue("DashedGrid", out var dg) && Convert.ToBoolean(dg, CultureInfo.InvariantCulture);
            return $"<BarChart Orientation=\"BarChartOrientation.{orientStr}\" Mode=\"BarChartMode.{modeStr}\" ShowGrid=\"{(showGrid ? "true" : "false")}\" DashedGrid=\"{(dashedGrid ? "true" : "false")}\" />";
        },
        knobs =>
        {
            string orientStr = knobs.TryGetValue("Orientation", out var ov) ? Convert.ToString(ov, CultureInfo.InvariantCulture) ?? "Vertical" : "Vertical";
            string modeStr = knobs.TryGetValue("Mode", out var mv) ? Convert.ToString(mv, CultureInfo.InvariantCulture) ?? "Grouped" : "Grouped";
            bool showGrid = !knobs.TryGetValue("ShowGrid", out var sg) || Convert.ToBoolean(sg, CultureInfo.InvariantCulture);
            bool dashedGrid = knobs.TryGetValue("DashedGrid", out var dg) && Convert.ToBoolean(dg, CultureInfo.InvariantCulture);
            return $$"""
                new BarChart
                {
                    Label = "Monthly revenue by tier",
                    Unit = "k",
                    Orientation = BarChartOrientation.{{orientStr}},
                    Mode = BarChartMode.{{modeStr}},
                    ShowGrid = {{(showGrid ? "true" : "false")}},
                    DashedGrid = {{(dashedGrid ? "true" : "false")}},
                    Labels = months,
                    Series = revenueSeries,
                };
                """;
        });

    /// <summary>Hero showcase with 7/14/30-day range zoom and staggered spring wave.</summary>
    public sealed partial class ActiveMinutesDemo : Component
    {
        private readonly State<int> _days = new(7);

        protected override Node Build()
        {
            int days = _days.Value;
            var (period, keys, data) = BuildActiveMinutesData(days);

            return new Div
            {
                Class = "flex w-full flex-col gap-3",
                Children =
                [
                    new Div
                    {
                        Class = "flex flex-wrap items-center justify-between gap-2",
                        Children =
                        [
                            new UIText("Active minutes") { Class = "text-sm font-semibold text-foreground" },
                            new Div
                            {
                                Class = "flex items-center gap-1.5",
                                Children =
                                [
                                    RangeButton(7, "7 days", days),
                                    RangeButton(14, "14 days", days),
                                    RangeButton(30, "30 days", days),
                                ],
                            },
                        ],
                    },
                    new BarChart
                    {
                        Label = "Active minutes",
                        Period = period,
                        Unit = "min",
                        ShowHeadline = true,
                        ShowAverage = true,
                        ShowGrid = true,
                        ShowLabels = true,
                        Height = 196f,
                        Keys = keys,
                        Data = data,
                    },
                ],
            };
        }

        private Node RangeButton(int targetDays, string label, int current) => new ArcButton
        {
            Variant = current == targetDays ? ButtonVariant.Primary : ButtonVariant.Ghost,
            Size = ControlSize.Small,
            OnClick = _ => _days.Value = targetDays,
            Children = [new UIText(label)],
        };
    }

    /// <summary>Multi-series Grouped vs Stacked switcher with interactive series toggle legend.</summary>
    public sealed partial class MultiSeriesDemo : Component
    {
        private readonly State<BarChartMode> _mode = new(BarChartMode.Grouped);

        protected override Node Build()
        {
            var mode = _mode.Value;
            return new Div
            {
                Class = "flex w-full flex-col gap-3",
                Children =
                [
                    new Div
                    {
                        Class = "flex flex-wrap items-center justify-between gap-2",
                        Children =
                        [
                            new UIText("Monthly revenue by tier ($K)") { Class = "text-sm font-semibold text-foreground" },
                            new Div
                            {
                                Class = "flex items-center gap-1.5",
                                Children =
                                [
                                    ModeButton(BarChartMode.Grouped, "Grouped", mode),
                                    ModeButton(BarChartMode.Stacked, "Stacked", mode),
                                ],
                            },
                        ],
                    },
                    new BarChart
                    {
                        Label = "Monthly revenue by tier",
                        Unit = "k",
                        Mode = mode,
                        ShowLegend = true,
                        ShowGrid = true,
                        ShowYAxis = true,
                        ShowLabels = true,
                        Height = 220f,
                        Labels = s_months,
                        Series = s_revenueSeries,
                    },
                ],
            };
        }

        private Node ModeButton(BarChartMode target, string label, BarChartMode current) => new ArcButton
        {
            Variant = current == target ? ButtonVariant.Primary : ButtonVariant.Ghost,
            Size = ControlSize.Small,
            OnClick = _ => _mode.Value = target,
            Children = [new UIText(label)],
        };
    }

    /// <summary>Horizontal bar chart demo with value labels and dashed average line.</summary>
    public sealed partial class HorizontalBarsDemo : Component
    {
        protected override Node Build() => new BarChart
        {
            Title = "P95 API latency by endpoint",
            Description = "Horizontal orientation with right-aligned category gutter and 1–2–5 value ticks",
            Unit = "ms",
            Orientation = BarChartOrientation.Horizontal,
            ShowValueLabels = true,
            ShowAverage = true,
            DashedGrid = true,
            Height = 230f,
            Data = s_endpointLatency,
        };
    }
}
