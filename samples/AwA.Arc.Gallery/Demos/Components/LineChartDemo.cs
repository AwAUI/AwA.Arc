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
/// Dedicated 1:1 ArcGallery showcase for <see cref="LineChart"/>, registered via
/// <see cref="ComponentDemoRegistry.RegisterComponent"/> to take precedence over the fallback demo.
/// Showcases Fritsch–Carlson monotone cubic / linear / step curves, vertical gradient area washes,
/// 840 ms pen-stroke reveal, 241-point shared-grid spring range morphing, springing nice-tick Y axis,
/// legend toggling &amp; hover spotlighting, crosshair with glowing focus-ring dots, floating tooltip,
/// loading breath, and an interactive Playground.
/// </summary>
public static partial class LineChartDemo
{
    private static readonly DateTime s_today = new(2026, 9, 30);
    private static readonly CultureInfo s_enUs = global::AwA.Arc.ArcCulture.Get("en-US");

    private static readonly string[] s_months =
        ["Jan", "Feb", "Mar", "Apr", "May", "Jun", "Jul", "Aug", "Sep", "Oct", "Nov", "Dec"];

    private static readonly LineSeries[] s_trafficSeries =
    [
        new("Desktop", [340, 420, 395, 510, 490, 610, 680, 650, 740, 820, 790, 910]) { Key = "desktop" },
        new("Mobile", [210, 265, 290, 340, 385, 430, 470, 515, 560, 610, 655, 720]) { Key = "mobile" },
        new("API", [120, 145, 160, 195, 210, 245, 270, 260, 310, 345, 390, 430]) { Key = "api", HasArea = false },
    ];

    private static readonly string[] s_releaseLabels =
        ["v1.0", "v1.2", "v1.4", "v1.6", "v2.0", "v2.2", "v2.4", "v2.6", "v3.0"];

    private static readonly LineSeries[] s_slaSeries =
    [
        new("Uptime %", [99.1, 99.1, 99.4, 99.6, 99.6, 99.8, 99.85, 99.9, 99.95]) { Key = "uptime" },
        new("SLA Target", [99.5, 99.5, 99.5, 99.5, 99.5, 99.5, 99.5, 99.5, 99.5]) { Key = "sla", IsDashed = true, HasArea = false },
    ];

    private static readonly PlaygroundChoice[] s_curveChoices =
    [
        new("Smooth", "Smooth"),
        new("Linear", "Linear"),
        new("Step", "Step"),
    ];

    private static readonly PlaygroundChoice[] s_rangeChoices =
    [
        new("7", "7 days"),
        new("30", "30 days"),
        new("90", "90 days"),
    ];

    #pragma warning disable CA2255
    [ModuleInitializer]
    #pragma warning restore CA2255
    internal static void Register()
    {
        ComponentDemoRegistry.RegisterComponent("line-chart", BuildSpec);
    }

    /// <summary>Deterministic daily signal generator matching official ArcGallery <c>ChartsADemoData</c>.</summary>
    public static double[] GenerateDaily(int days, double baseline, double swing, int seed, double trend = 0.0)
    {
        var random = new Random(seed);
        var values = new double[days];
        for (int i = 0; i < days; i++)
        {
            double weekly = Math.Sin(i / 7.0 * Math.PI * 2.0) * swing * 0.42;
            double drift = trend * i;
            values[i] = Math.Round(Math.Max(0.0, baseline + weekly + drift + (random.NextDouble() - 0.5) * swing));
        }
        return values;
    }

    /// <summary>Builds deterministic Signups dataset (This period + dashed Previous comparison) for 7 / 30 / 90 days.</summary>
    public static (string[] Labels, LineSeries[] Series) BuildSignupsData(int days)
    {
        days = Math.Max(2, days);
        var start = s_today.AddDays(-(days - 1));
        var labels = new string[days];
        for (int i = 0; i < days; i++)
        {
            labels[i] = start.AddDays(i).ToString("MMM d", s_enUs);
        }

        double scale = days >= 90 ? 1.85 : (days >= 30 ? 1.25 : 1.0);
        double[] current = GenerateDaily(days, 240.0 * scale, 110.0 * scale, days * 13 + 7, 2.4);
        double[] previous = GenerateDaily(days, 185.0 * scale, 85.0 * scale, days * 13 + 29, 0.9);

        LineSeries[] series =
        [
            new("This period", current) { Key = "current" },
            new("Previous", previous) { Key = "previous", IsDashed = true },
        ];
        return (labels, series);
    }

    public static ComponentPageSpec BuildSpec() => new(
        [
            new ComponentDemoSection(
                "Signups over time",
                "Multi-series monotone-cubic curves with a vertical gradient area wash, springing nice-tick Y axis, and 241-point shared-grid spring morphing across 7, 30, and 90-day windows. Hover or use keyboard arrows to scrub with glowing focus-ring dots and a spring-gliding tooltip card.",
                _ => new SignupsOverTimeDemo(),
                """
                new LineChart
                {
                    Label = "Signups",
                    Unit = "users",
                    Curve = ChartCurve.Smooth,
                    Labels = dateLabels,
                    Series =
                    [
                        new LineSeries("This period", current) { Key = "current" },
                        new LineSeries("Previous", previous) { Key = "previous", IsDashed = true },
                    ],
                };
                """,
                IsHero: true,
                Playground: BuildPlayground()),
            new ComponentDemoSection(
                "Multi-series comparison & legend spotlight",
                "Hover or focus any legend pill to spotlight its trajectory while dimming peers with zero DOM rebuilds. Click any pill to smoothly flatten that series into the baseline while the value axis rescales.",
                _ => new MultiSeriesComparisonDemo(),
                """
                new LineChart
                {
                    Title = "Monthly active traffic",
                    Description = "Hover legend pills to spotlight · click to toggle visibility",
                    Unit = "k visits",
                    Labels = months,
                    Series =
                    [
                        new LineSeries("Desktop", desktop) { Key = "desktop" },
                        new LineSeries("Mobile", mobile) { Key = "mobile" },
                        new LineSeries("API", api) { Key = "api", HasArea = false },
                    ],
                };
                """),
            new ComponentDemoSection(
                "Curve modes & fixed domain",
                "Switch between Fritsch–Carlson monotone Smooth curves (zero overshoot), crisp Linear polylines, and horizontal-then-vertical Step trajectories with explicit YMinimum/YMaximum bounds and resting vertex dots.",
                _ => new CurveModesDemo(),
                """
                new LineChart
                {
                    Label = "Service availability",
                    Curve = ChartCurve.Step,
                    YMinimum = 98.5,
                    YMaximum = 100.0,
                    ShowDots = true,
                    TickFormatter = v => $"{v:0.0}%",
                    FormatValue = v => $"{v:0.00}%",
                    Labels = releaseLabels,
                    Series = slaSeries,
                };
                """),
        ],
        [
            new("Series", "IReadOnlyList<LineSeries>", "[]", "Named numeric series (Name, Values, optional Color, Key, IsDashed, HasArea)."),
            new("Labels", "IReadOnlyList<string>?", "null", "Category or date labels aligned with each point index."),
            new("Curve", "ChartCurve", "Smooth", "Interpolation mode: Smooth (Fritsch–Carlson monotone cubic), Linear, or Step."),
            new("ShowArea", "bool", "true", "Fills a vertical gradient area wash beneath solid series (dashed comparison series omit area by default)."),
            new("ShowDots", "bool", "false", "Draws subtle resting dots on data vertices in addition to glowing crosshair hover dots."),
            new("ShowLegend", "bool", "true", "Displays interactive series toggle pills above the plot with hover spotlighting and click hide/show."),
            new("ShowGrid", "bool", "true", "Draws pixel-snapped horizontal gridlines aligned with nice value ticks."),
            new("ShowXAxis", "bool", "true", "Shows right-anchored non-overlapping category labels beneath the plot (26 px row)."),
            new("ShowYAxis", "bool", "true", "Shows compact numeric tick labels in the right-hand 48 px gutter."),
            new("YMinimum / YMaximum", "double?", "null", "Optional fixed lower/upper bounds for the Y value axis."),
            new("TickFormatter", "Func<double, string>?", "null", "Custom formatter for value-axis tick labels (defaults to compact 1.2K / 3.4M notation)."),
            new("FormatValue", "Func<double, string>?", "null", "Custom formatter for floating tooltip values and screen-reader announcements."),
            new("HiddenSeries", "IReadOnlyList<string>?", "null", "Optional controlled list of hidden series keys; hidden series flatten smoothly to the baseline."),
            new("IsLoading", "bool", "false", "Dims and breathes current lines (or renders a breathing skeleton when empty) while data loads."),
            new("AnimateReveal", "bool", "true", "Plays the 840 ms pen-stroke left-to-right reveal on mount under Full motion."),
            new("Width", "float", "0 (auto)", "Optional fixed width in logical pixels; 0 fills container width responsively."),
            new("Height / PlotHeight", "float", "220", "Plot area height in logical pixels."),
            new("Unit", "string?", "null", "Optional unit appended in tooltip rows and announcements (e.g. \"users\", \"ms\")."),
            new("Title / Description", "string?", "null", "Optional visible heading and subtitle rendered above the legend."),
            new("OnActiveIndexChanged", "Action<int?>?", "null", "Invoked when pointer or keyboard scrubbing changes the active index (null on release)."),
            new("OnHiddenSeriesChanged", "Action<IReadOnlyList<string>>?", "null", "Invoked when legend toggles update the set of hidden series keys."),
        ],
        Guidance: "Use LineChart to show how 1 to 4 continuous measures evolve over time. Pair the primary metric with a dashed previous-period comparison series, keep series Keys stable across range switches so lines spring-morph seamlessly, and choose Step curves for discrete SLA targets or configuration changes.");

    private static ComponentPlaygroundSpec BuildPlayground() => new(
        "LineChart",
        [
            new PlaygroundKnob("Curve", PlaygroundKnobKind.Choice, "Smooth", Group: "Display", Choices: s_curveChoices),
            new PlaygroundKnob("Range", PlaygroundKnobKind.Choice, "30", Group: "Data", Choices: s_rangeChoices),
            new PlaygroundKnob("ShowArea", PlaygroundKnobKind.Switch, true, Group: "Display"),
            new PlaygroundKnob("ShowDots", PlaygroundKnobKind.Switch, false, Group: "Display"),
            new PlaygroundKnob("ShowGrid", PlaygroundKnobKind.Switch, true, Group: "Axes"),
            new PlaygroundKnob("ShowYAxis", PlaygroundKnobKind.Switch, true, Group: "Axes"),
            new PlaygroundKnob("ShowXAxis", PlaygroundKnobKind.Switch, true, Group: "Axes"),
            new PlaygroundKnob("ShowLegend", PlaygroundKnobKind.Switch, true, Group: "Display"),
            new PlaygroundKnob("IsLoading", PlaygroundKnobKind.Switch, false, Group: "State"),
            new PlaygroundKnob("Height", PlaygroundKnobKind.Number, 220, Group: "Dimensions", Min: 140, Max: 320, Step: 10, IsInteger: true),
        ],
        (knobs, _) =>
        {
            string curveStr = knobs.TryGetValue("Curve", out var cv) ? Convert.ToString(cv, CultureInfo.InvariantCulture) ?? "Smooth" : "Smooth";
            var curve = curveStr switch
            {
                "Linear" => ChartCurve.Linear,
                "Step" => ChartCurve.Step,
                _ => ChartCurve.Smooth,
            };
            int days = knobs.TryGetValue("Range", out var rv) && int.TryParse(Convert.ToString(rv, CultureInfo.InvariantCulture), out int parsedD)
                ? parsedD
                : 30;
            bool showArea = !knobs.TryGetValue("ShowArea", out var sa) || Convert.ToBoolean(sa, CultureInfo.InvariantCulture);
            bool showDots = knobs.TryGetValue("ShowDots", out var sd) && Convert.ToBoolean(sd, CultureInfo.InvariantCulture);
            bool showGrid = !knobs.TryGetValue("ShowGrid", out var sg) || Convert.ToBoolean(sg, CultureInfo.InvariantCulture);
            bool showYAxis = !knobs.TryGetValue("ShowYAxis", out var sy) || Convert.ToBoolean(sy, CultureInfo.InvariantCulture);
            bool showXAxis = !knobs.TryGetValue("ShowXAxis", out var sx) || Convert.ToBoolean(sx, CultureInfo.InvariantCulture);
            bool showLegend = !knobs.TryGetValue("ShowLegend", out var sl) || Convert.ToBoolean(sl, CultureInfo.InvariantCulture);
            bool isLoading = knobs.TryGetValue("IsLoading", out var il) && Convert.ToBoolean(il, CultureInfo.InvariantCulture);
            float height = knobs.TryGetValue("Height", out var hv) && float.TryParse(Convert.ToString(hv, CultureInfo.InvariantCulture), NumberStyles.Float, CultureInfo.InvariantCulture, out float parsedH)
                ? parsedH
                : 220f;

            var (labels, series) = BuildSignupsData(days);
            return new Div
            {
                Class = "w-full rounded-panel border border-border bg-surface p-5",
                Children =
                [
                    new LineChart
                    {
                        Label = "Signups",
                        Unit = "users",
                        Curve = curve,
                        ShowArea = showArea,
                        ShowDots = showDots,
                        ShowGrid = showGrid,
                        ShowYAxis = showYAxis,
                        ShowXAxis = showXAxis,
                        ShowLegend = showLegend,
                        IsLoading = isLoading,
                        Height = height,
                        Labels = labels,
                        Series = series,
                    },
                ],
            };
        },
        knobs =>
        {
            string curveStr = knobs.TryGetValue("Curve", out var cv) ? Convert.ToString(cv, CultureInfo.InvariantCulture) ?? "Smooth" : "Smooth";
            bool showArea = !knobs.TryGetValue("ShowArea", out var sa) || Convert.ToBoolean(sa, CultureInfo.InvariantCulture);
            bool showDots = knobs.TryGetValue("ShowDots", out var sd) && Convert.ToBoolean(sd, CultureInfo.InvariantCulture);
            bool showGrid = !knobs.TryGetValue("ShowGrid", out var sg) || Convert.ToBoolean(sg, CultureInfo.InvariantCulture);
            bool showLegend = !knobs.TryGetValue("ShowLegend", out var sl) || Convert.ToBoolean(sl, CultureInfo.InvariantCulture);
            return $"<LineChart Label=\"Signups\" Unit=\"users\" Curve=\"ChartCurve.{curveStr}\" ShowArea=\"{(showArea ? "true" : "false")}\" ShowDots=\"{(showDots ? "true" : "false")}\" ShowGrid=\"{(showGrid ? "true" : "false")}\" ShowLegend=\"{(showLegend ? "true" : "false")}\" />";
        },
        knobs =>
        {
            string curveStr = knobs.TryGetValue("Curve", out var cv) ? Convert.ToString(cv, CultureInfo.InvariantCulture) ?? "Smooth" : "Smooth";
            bool showArea = !knobs.TryGetValue("ShowArea", out var sa) || Convert.ToBoolean(sa, CultureInfo.InvariantCulture);
            bool showDots = knobs.TryGetValue("ShowDots", out var sd) && Convert.ToBoolean(sd, CultureInfo.InvariantCulture);
            bool showGrid = !knobs.TryGetValue("ShowGrid", out var sg) || Convert.ToBoolean(sg, CultureInfo.InvariantCulture);
            bool showLegend = !knobs.TryGetValue("ShowLegend", out var sl) || Convert.ToBoolean(sl, CultureInfo.InvariantCulture);
            return $$"""
                new LineChart
                {
                    Label = "Signups",
                    Unit = "users",
                    Curve = ChartCurve.{{curveStr}},
                    ShowArea = {{(showArea ? "true" : "false")}},
                    ShowDots = {{(showDots ? "true" : "false")}},
                    ShowGrid = {{(showGrid ? "true" : "false")}},
                    ShowLegend = {{(showLegend ? "true" : "false")}},
                    Labels = dateLabels,
                    Series = signupSeries,
                };
                """;
        });

    /// <summary>Hero interactive demo: range spring morphing (7d / 30d / 90d), curve modes, reveal replay, and loading breath.</summary>
    public sealed partial class SignupsOverTimeDemo : Component
    {
        private readonly State<int> _days = new(30);
        private readonly State<ChartCurve> _curve = new(ChartCurve.Smooth);
        private readonly State<bool> _loading = new(false);
        private readonly State<int> _replayKey = new(0);

        protected override Node Build()
        {
            int days = _days.Value;
            ChartCurve curve = _curve.Value;
            bool loading = _loading.Value;
            int replay = _replayKey.Value;
            var (labels, series) = BuildSignupsData(days);

            return new Div
            {
                Class = "w-full rounded-panel border border-border bg-surface p-5 flex flex-col gap-4",
                Children =
                [
                    new Div
                    {
                        Class = "flex flex-wrap items-center justify-between gap-2",
                        Children =
                        [
                            new Div
                            {
                                Class = "flex flex-wrap items-center gap-1.5",
                                Children =
                                [
                                    RangeButton(7, "7 days", days),
                                    RangeButton(30, "30 days", days),
                                    RangeButton(90, "90 days", days),
                                ],
                            },
                            new Div
                            {
                                Class = "flex flex-wrap items-center gap-1.5",
                                Children =
                                [
                                    CurveButton(ChartCurve.Smooth, "Smooth", curve),
                                    CurveButton(ChartCurve.Linear, "Linear", curve),
                                    CurveButton(ChartCurve.Step, "Step", curve),
                                    new ArcButton
                                    {
                                        Variant = loading ? ButtonVariant.Primary : ButtonVariant.Ghost,
                                        Size = ControlSize.Small,
                                        OnClick = _ => _loading.Value = !_loading.Peek(),
                                        Children = [new UIText(loading ? "Loading..." : "Loading")],
                                    },
                                    new ArcButton
                                    {
                                        Variant = ButtonVariant.Ghost,
                                        Size = ControlSize.Small,
                                        OnClick = _ => _replayKey.Value = _replayKey.Peek() + 1,
                                        Children = [new UIText("Replay")],
                                    },
                                ],
                            },
                        ],
                    },
                    new LineChart
                    {
                        Key = "signups-" + replay.ToString(CultureInfo.InvariantCulture),
                        Label = "Signups",
                        Unit = "users",
                        Curve = curve,
                        IsLoading = loading,
                        ShowArea = true,
                        ShowGrid = true,
                        ShowXAxis = true,
                        ShowYAxis = true,
                        ShowLegend = true,
                        Labels = labels,
                        Series = series,
                    },
                ],
            };
        }

        private Node RangeButton(int value, string label, int active) => new ArcButton
        {
            Variant = active == value ? ButtonVariant.Primary : ButtonVariant.Secondary,
            Size = ControlSize.Small,
            OnClick = _ => _days.Value = value,
            Children = [new UIText(label)],
        };

        private Node CurveButton(ChartCurve value, string label, ChartCurve active) => new ArcButton
        {
            Variant = active == value ? ButtonVariant.Primary : ButtonVariant.Ghost,
            Size = ControlSize.Small,
            OnClick = _ => _curve.Value = value,
            Children = [new UIText(label)],
        };
    }

    /// <summary>Multi-series comparison demo highlighting legend spotlighting and baseline flattening.</summary>
    public sealed partial class MultiSeriesComparisonDemo : Component
    {
        protected override Node Build() => new LineChart
        {
            Title = "Monthly active traffic",
            Description = "Hover legend pills to spotlight a channel · click to toggle visibility",
            Unit = "k",
            ShowFrame = true,
            ShowArea = true,
            ShowLegend = true,
            ShowGrid = true,
            ShowXAxis = true,
            ShowYAxis = true,
            Labels = s_months,
            Series = s_trafficSeries,
        };
    }

    /// <summary>Curve interpolation &amp; fixed-domain SLA demo.</summary>
    public sealed partial class CurveModesDemo : Component
    {
        private readonly State<ChartCurve> _curve = new(ChartCurve.Step);

        protected override Node Build()
        {
            var curve = _curve.Value;
            return new Div
            {
                Class = "w-full rounded-panel border border-border bg-surface p-5 flex flex-col gap-4",
                Children =
                [
                    new Div
                    {
                        Class = "flex flex-wrap items-center justify-between gap-2",
                        Children =
                        [
                            new UIText("Release availability vs 99.5% SLA target") { Class = "text-sm font-medium text-foreground" },
                            new Div
                            {
                                Class = "flex items-center gap-1.5",
                                Children =
                                [
                                    ModeBtn(ChartCurve.Step, "Step", curve),
                                    ModeBtn(ChartCurve.Smooth, "Smooth", curve),
                                    ModeBtn(ChartCurve.Linear, "Linear", curve),
                                ],
                            },
                        ],
                    },
                    new LineChart
                    {
                        Label = "Service availability",
                        Curve = curve,
                        YMinimum = 98.5,
                        YMaximum = 100.0,
                        ShowDots = true,
                        ShowArea = true,
                        ShowLegend = true,
                        TickFormatter = v => v.ToString("0.0", s_enUs) + "%",
                        FormatValue = v => v.ToString("0.00", s_enUs) + "%",
                        Labels = s_releaseLabels,
                        Series = s_slaSeries,
                    },
                ],
            };
        }

        private Node ModeBtn(ChartCurve value, string label, ChartCurve active) => new ArcButton
        {
            Variant = active == value ? ButtonVariant.Primary : ButtonVariant.Secondary,
            Size = ControlSize.Small,
            OnClick = _ => _curve.Value = value,
            Children = [new UIText(label)],
        };
    }
}
