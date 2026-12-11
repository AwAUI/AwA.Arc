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
/// Dedicated 1:1 ArcGallery showcase for <see cref="Streamgraph"/>, registered via
/// <see cref="ComponentDemoRegistry.RegisterComponent"/> to take precedence over the Track 3 fallback.
/// Reproduces official <c>TopicsOverTime.axaml</c> / <c>ChartsADemoData.cs</c> plus baseline comparisons
/// and an interactive Playground.
/// </summary>
public static partial class StreamgraphDemo
{
    private static readonly DateTime s_today = new(2026, 9, 30);
    private static readonly CultureInfo s_enUs = global::AwA.Arc.ArcCulture.Get("en-US");

    private static readonly (string Key, string Name)[] s_topics =
    [
        ("billing", "Billing"),
        ("login", "Login"),
        ("performance", "Performance"),
        ("integrations", "Integrations"),
        ("mobile", "Mobile"),
    ];

    private static readonly string[] s_quarters =
        ["Jan", "Feb", "Mar", "Apr", "May", "Jun", "Jul", "Aug", "Sep", "Oct", "Nov", "Dec"];

    private static readonly StreamSeries[] s_revenueSeries =
    [
        new("enterprise", "Enterprise", [42, 46, 51, 56, 62, 68, 72, 78, 86, 94, 102, 114]),
        new("growth", "Growth", [34, 38, 41, 44, 48, 52, 55, 58, 61, 64, 68, 72]),
        new("starter", "Starter", [26, 28, 30, 29, 32, 34, 33, 35, 34, 36, 35, 38]),
        new("addons", "Add-ons", [12, 14, 15, 18, 22, 25, 24, 28, 31, 35, 38, 41]),
    ];

    private static readonly PlaygroundChoice[] s_offsetChoices =
    [
        new("Wiggle", "Wiggle"),
        new("Silhouette", "Silhouette"),
        new("Zero", "Zero"),
    ];

    private static readonly PlaygroundChoice[] s_weekChoices =
    [
        new("12", "12 weeks"),
        new("26", "26 weeks"),
        new("52", "52 weeks"),
    ];

    #pragma warning disable CA2255
    [ModuleInitializer]
    #pragma warning restore CA2255
    internal static void Register()
    {
        ComponentDemoRegistry.RegisterComponent("streamgraph", BuildSpec);
    }

    /// <summary>Deterministic sample generator matching official ArcGallery <c>ChartsADemoData.Daily</c>.</summary>
    public static double[] GenerateDaily(int days, double baseline, double swing, int seed, double trend = 0)
    {
        var random = new Random(seed);
        var values = new double[days];
        for (int i = 0; i < days; i++)
        {
            double weekly = Math.Sin(i / 7.0 * Math.PI * 2.0) * swing * 0.4;
            double drift = trend * i;
            values[i] = Math.Round(Math.Max(0.0, baseline + weekly + drift + (random.NextDouble() - 0.5) * swing));
        }
        return values;
    }

    /// <summary>Builds the exact official <c>TopicsOverTime</c> weekly labels and 5 topic series.</summary>
    public static (string[] Labels, StreamSeries[] Series) BuildTopicsData(int weeks)
    {
        var start = s_today.AddDays(-7 * (weeks - 1));
        var labels = new string[weeks];
        for (int w = 0; w < weeks; w++)
        {
            labels[w] = start.AddDays(7 * w).ToString("MMM d", s_enUs);
        }

        var series = new StreamSeries[s_topics.Length];
        for (int i = 0; i < s_topics.Length; i++)
        {
            var (key, name) = s_topics[i];
            double[] values = GenerateDaily(weeks, 60 - i * 9, 40, weeks * 7 + i, i % 2 == 0 ? 0.8 : -0.3);
            series[i] = new StreamSeries(key, name, values);
        }
        return (labels, series);
    }

    public static ComponentPageSpec BuildSpec() => new(
        [
            new ComponentDemoSection(
                "Support tickets by topic",
                "Layered streams on a Byron & Wattenberg wiggle baseline that spring-morph smoothly between 12, 26, and 52 weeks on a shared 161-point monotone cubic grid. Hover or use arrow keys to isolate a layer and read every topic week by week.",
                _ => new TopicsOverTimeDemo(),
                """
                new Streamgraph
                {
                    Label = "Support tickets by topic",
                    Unit = "tickets",
                    CategoryLabel = "Week",
                    Offset = StreamOffset.Wiggle,
                    ShowDirectLabels = true,
                    Labels = weekLabels,
                    Series =
                    [
                        new StreamSeries("billing", "Billing", billing),
                        new StreamSeries("login", "Login", login),
                        new StreamSeries("performance", "Performance", performance),
                        new StreamSeries("integrations", "Integrations", integrations),
                        new StreamSeries("mobile", "Mobile", mobile),
                    ],
                };
                """,
                IsHero: true,
                Playground: BuildPlayground()),
            new ComponentDemoSection(
                "Baseline stacking modes",
                "Compare Byron & Wattenberg Wiggle (minimum slope variance, leveled), Silhouette (centered symmetry around the midpoint), and Zero (flat bottom stacked area in declaration order).",
                _ => new BaselineModesDemo(),
                """
                new Streamgraph
                {
                    Label = "Revenue mix ($K)",
                    Unit = "k",
                    Offset = StreamOffset.Silhouette,
                    Labels = months,
                    Series = revenueSeries,
                };
                """),
            new ComponentDemoSection(
                "Direct labels, custom formatting & reveal swell",
                "Inline labels sit on each layer's thickest stretch with a crisp surface halo whenever room permits. Replay the 0.9 s hairline-center swell animation or format values with a custom lambda.",
                _ => new RevealAndFormatDemo(),
                """
                new Streamgraph
                {
                    Title = "SaaS MRR by plan tier",
                    Description = "Hover to spotlight a tier · click legend pills to hide layers",
                    Offset = StreamOffset.Wiggle,
                    ShowDirectLabels = true,
                    FormatValue = v => $"${v:0}k",
                    Labels = months,
                    Series = revenueSeries,
                };
                """),
        ],
        [
            new("Series", "IReadOnlyList<StreamSeries>", "[]", "Layered numeric series (Key, Name, Values, optional Color) stacked along the horizontal axis."),
            new("Labels", "IReadOnlyList<string>?", "null", "Category / time axis labels aligned with each index in Series."),
            new("Offset", "StreamOffset", "Wiggle", "Stacking baseline solver: Wiggle (Byron & Wattenberg, leveled), Silhouette (centered), or Zero (flat bottom)."),
            new("ShowLegend", "bool", "true", "Displays interactive square-swatch layer toggles above the plot with hover preview and click hide/show."),
            new("ShowDirectLabels", "bool", "true", "Draws each layer's name with a surface halo at its thickest stretch when >= 19 px thick."),
            new("ShowXAxis", "bool", "true", "Shows non-overlapping category labels beneath the plot (26 px row, newest label always visible)."),
            new("PlotHeight / Height", "float", "260", "Plot area height in logical pixels."),
            new("Width", "float", "0 (auto)", "Optional fixed plot width in logical pixels; 0 fills the container width responsively."),
            new("Unit", "string?", "null", "Optional unit appended in the floating tooltip and screen-reader announcements (e.g. \"tickets\")."),
            new("Label", "string?", "null", "Accessible chart name announced to assistive technology."),
            new("Title / Description", "string?", "null", "Optional visible heading and subtitle rendered above the legend."),
            new("HiddenSeries", "IReadOnlyList<string>?", "null", "Optional controlled hidden layer keys; hidden layers thin smoothly to zero while neighbors close over them."),
            new("FormatValue", "Func<double, string>?", "null", "Optional custom value formatter for tooltip rows and announcements."),
            new("AnimateReveal", "bool", "false", "When true, swells the stream out of a center hairline on mount (0.9 s spring)."),
            new("OnActiveIndexChanged", "Action<int?, string?>?", "null", "Invoked when the scrubbed time index or isolated layer key changes."),
            new("OnHiddenSeriesChanged", "Action<IReadOnlyList<string>>?", "null", "Invoked when legend toggles change the set of hidden series keys."),
        ],
        Guidance: "Use Streamgraph when showing how parts of a total evolve over time — such as support tickets by topic, traffic by acquisition channel, or MRR by plan tier. Keep 3 to 8 non-negative series, keep series Keys stable across range changes so layers morph seamlessly, and pair with a clear Unit.");

    private static ComponentPlaygroundSpec BuildPlayground() => new(
        "Streamgraph",
        [
            new PlaygroundKnob("Offset", PlaygroundKnobKind.Choice, "Wiggle", Group: "Layout", Choices: s_offsetChoices),
            new PlaygroundKnob("Weeks", PlaygroundKnobKind.Choice, "26", Group: "Data", Choices: s_weekChoices),
            new PlaygroundKnob("ShowLegend", PlaygroundKnobKind.Switch, true, Group: "Appearance"),
            new PlaygroundKnob("ShowDirectLabels", PlaygroundKnobKind.Switch, true, Group: "Appearance"),
            new PlaygroundKnob("ShowXAxis", PlaygroundKnobKind.Switch, true, Group: "Appearance"),
        ],
        (knobs, _) =>
        {
            string offsetStr = knobs.TryGetValue("Offset", out var ov) ? Convert.ToString(ov, CultureInfo.InvariantCulture) ?? "Wiggle" : "Wiggle";
            var offset = offsetStr switch
            {
                "Silhouette" => StreamOffset.Silhouette,
                "Zero" => StreamOffset.Zero,
                _ => StreamOffset.Wiggle,
            };
            int weeks = knobs.TryGetValue("Weeks", out var wv) && int.TryParse(Convert.ToString(wv, CultureInfo.InvariantCulture), out int parsedW)
                ? parsedW
                : 26;
            bool showLegend = !knobs.TryGetValue("ShowLegend", out var sl) || Convert.ToBoolean(sl, CultureInfo.InvariantCulture);
            bool showDirect = !knobs.TryGetValue("ShowDirectLabels", out var sd) || Convert.ToBoolean(sd, CultureInfo.InvariantCulture);
            bool showXAxis = !knobs.TryGetValue("ShowXAxis", out var sx) || Convert.ToBoolean(sx, CultureInfo.InvariantCulture);

            var (labels, series) = BuildTopicsData(weeks);
            return new Div
            {
                Class = "w-full rounded-panel border border-border bg-surface p-5",
                Children =
                [
                    new Streamgraph
                    {
                        Label = "Support tickets by topic",
                        Unit = "tickets",
                        CategoryLabel = "Week",
                        Offset = offset,
                        ShowLegend = showLegend,
                        ShowDirectLabels = showDirect,
                        ShowXAxis = showXAxis,
                        Labels = labels,
                        Series = series,
                    },
                ],
            };
        },
        knobs =>
        {
            string offsetStr = knobs.TryGetValue("Offset", out var ov) ? Convert.ToString(ov, CultureInfo.InvariantCulture) ?? "Wiggle" : "Wiggle";
            bool showLegend = !knobs.TryGetValue("ShowLegend", out var sl) || Convert.ToBoolean(sl, CultureInfo.InvariantCulture);
            bool showDirect = !knobs.TryGetValue("ShowDirectLabels", out var sd) || Convert.ToBoolean(sd, CultureInfo.InvariantCulture);
            bool showXAxis = !knobs.TryGetValue("ShowXAxis", out var sx) || Convert.ToBoolean(sx, CultureInfo.InvariantCulture);
            return $"<Streamgraph Label=\"Support tickets by topic\" Unit=\"tickets\" Offset=\"StreamOffset.{offsetStr}\" ShowLegend=\"{(showLegend ? "true" : "false")}\" ShowDirectLabels=\"{(showDirect ? "true" : "false")}\" ShowXAxis=\"{(showXAxis ? "true" : "false")}\" />";
        },
        knobs =>
        {
            string offsetStr = knobs.TryGetValue("Offset", out var ov) ? Convert.ToString(ov, CultureInfo.InvariantCulture) ?? "Wiggle" : "Wiggle";
            bool showLegend = !knobs.TryGetValue("ShowLegend", out var sl) || Convert.ToBoolean(sl, CultureInfo.InvariantCulture);
            bool showDirect = !knobs.TryGetValue("ShowDirectLabels", out var sd) || Convert.ToBoolean(sd, CultureInfo.InvariantCulture);
            bool showXAxis = !knobs.TryGetValue("ShowXAxis", out var sx) || Convert.ToBoolean(sx, CultureInfo.InvariantCulture);
            return $$"""
                new Streamgraph
                {
                    Label = "Support tickets by topic",
                    Unit = "tickets",
                    CategoryLabel = "Week",
                    Offset = StreamOffset.{{offsetStr}},
                    ShowLegend = {{(showLegend ? "true" : "false")}},
                    ShowDirectLabels = {{(showDirect ? "true" : "false")}},
                    ShowXAxis = {{(showXAxis ? "true" : "false")}},
                    Labels = weekLabels,
                    Series = topicSeries,
                };
                """;
        });

    /// <summary>Official ArcGallery <c>TopicsOverTime</c> interactive showcase.</summary>
    public sealed partial class TopicsOverTimeDemo : Component
    {
        private readonly State<int> _weeks = new(26);
        private readonly State<StreamOffset> _offset = new(StreamOffset.Wiggle);

        public int InitialWeeks
        {
            get => _weeks.Peek();
            set => _weeks.Value = value;
        }

        public StreamOffset InitialOffset
        {
            get => _offset.Peek();
            set => _offset.Value = value;
        }

        protected override Node Build()
        {
            int weeks = _weeks.Value;
            var offset = _offset.Value;
            var (labels, series) = BuildTopicsData(weeks);

            return new Div
            {
                Class = "flex w-full flex-col gap-4 rounded-panel border border-border bg-surface p-6",
                Children =
                [
                    new Div
                    {
                        Class = "flex flex-wrap items-center justify-center gap-2",
                        Children =
                        [
                            RangeBtn("12 weeks", 12, weeks),
                            RangeBtn("26 weeks", 26, weeks),
                            RangeBtn("52 weeks", 52, weeks),
                            new Div { Class = "mx-1 h-4 w-px bg-border" },
                            OffsetBtn("Wiggle", StreamOffset.Wiggle, offset),
                            OffsetBtn("Silhouette", StreamOffset.Silhouette, offset),
                            OffsetBtn("Zero", StreamOffset.Zero, offset),
                        ],
                    },
                    new Streamgraph
                    {
                        Label = "Support tickets by topic",
                        Unit = "tickets",
                        CategoryLabel = "Week",
                        Offset = offset,
                        ShowDirectLabels = true,
                        ShowLegend = true,
                        ShowXAxis = true,
                        Labels = labels,
                        Series = series,
                    },
                ],
            };
        }

        private Node RangeBtn(string text, int value, int current) => new ArcButton
        {
            Variant = current == value ? ButtonVariant.Primary : ButtonVariant.Secondary,
            Size = ControlSize.Small,
            OnClick = _ => _weeks.Value = value,
            Children = [new UIText(text)],
        };

        private Node OffsetBtn(string text, StreamOffset value, StreamOffset current) => new ArcButton
        {
            Variant = current == value ? ButtonVariant.Primary : ButtonVariant.Secondary,
            Size = ControlSize.Small,
            OnClick = _ => _offset.Value = value,
            Children = [new UIText(text)],
        };
    }

    /// <summary>Baseline comparison demo displaying Wiggle, Silhouette, and Zero side by side / stacked.</summary>
    public sealed partial class BaselineModesDemo : Component
    {
        protected override Node Build()
        {
            var (labels, series) = BuildTopicsData(26);
            return new Div
            {
                Class = "flex w-full flex-col gap-4",
                Children =
                [
                    BuildModeCard("Wiggle (Byron & Wattenberg)", "Minimizes layer slope variance and levels the center so the band flows horizontally.", StreamOffset.Wiggle, labels, series),
                    BuildModeCard("Silhouette", "Centers the total stack symmetrically around the horizontal midpoint.", StreamOffset.Silhouette, labels, series),
                    BuildModeCard("Zero", "Stacks layers in declaration order upwards from a flat zero baseline.", StreamOffset.Zero, labels, series),
                ],
            };
        }

        private static Node BuildModeCard(string title, string desc, StreamOffset offset, string[] labels, StreamSeries[] series) => new Div
        {
            Class = "flex w-full flex-col rounded-panel border border-border bg-surface p-5",
            Children =
            [
                new Streamgraph
                {
                    Title = title,
                    Description = desc,
                    ShowFrame = false,
                    Unit = "tickets",
                    Offset = offset,
                    Height = 180f,
                    ShowLegend = false,
                    ShowDirectLabels = true,
                    ShowXAxis = true,
                    Labels = labels,
                    Series = series,
                },
            ],
        };
    }

    /// <summary>Custom currency formatter and replayable hairline-center swell reveal.</summary>
    public sealed partial class RevealAndFormatDemo : Component
    {
        private Streamgraph? _chart;

        protected override Node Build()
        {
            _chart ??= new Streamgraph
            {
                Label = "SaaS MRR by plan tier",
                Offset = StreamOffset.Wiggle,
                ShowDirectLabels = true,
                ShowLegend = true,
                ShowXAxis = true,
                FormatValue = v => string.Create(s_enUs, $"${v:0}k"),
                Labels = s_quarters,
                Series = s_revenueSeries,
            };

            return new Div
            {
                Class = "flex w-full flex-col gap-4 rounded-panel border border-border bg-surface p-6",
                Children =
                [
                    new Div
                    {
                        Class = "flex items-center justify-between gap-3",
                        Children =
                        [
                            new Div
                            {
                                Class = "flex flex-col gap-0.5",
                                Children =
                                [
                                    new UIText("SaaS MRR by plan tier") { Class = "text-sm font-semibold text-foreground" },
                                    new UIText("Custom $k formatter · hover to spotlight a tier · click legend to filter") { Class = "text-xs text-muted" },
                                ],
                            },
                            new ArcButton
                            {
                                Variant = ButtonVariant.Secondary,
                                Size = ControlSize.Small,
                                OnClick = _ => _chart?.PlayReveal(),
                                Children = [new UIText("Replay reveal")],
                            },
                        ],
                    },
                    _chart,
                ],
            };
        }
    }
}
