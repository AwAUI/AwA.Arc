using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Runtime.CompilerServices;
using AwA.Arc.Gallery.Catalog;
using AwAUI;
using AwAUI.UI;
using ArcButton = AwA.Arc.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Gallery.Demos.Components;

/// <summary>
/// Dedicated 1:1 ArcGallery showcase for <see cref="Treemap"/>, registered via
/// <see cref="ComponentDemoRegistry.RegisterComponent"/> to take precedence over the Track 3 fallback.
/// Reproduces official <c>RevenueByRegion.axaml</c> / <c>RevenueByRegion.axaml.cs</c>,
/// <c>OneLevel.axaml</c>, and the <c>en-US.md</c> Q2 2026 finance review example plus an interactive Playground.
/// </summary>
public static partial class TreemapDemo
{
    private sealed record Plan(string Name, double Revenue, double Seats, double Growth);
    private sealed record Country(string Code, string Name, Plan[] Plans);
    private sealed record Region(string Code, string Name, Country[] Countries);

    private static readonly Region[] s_regions =
    [
        new("amer", "Americas",
        [
            new("us", "United States", [new("Enterprise", 420, 3100, 18), new("Team", 310, 5200, 9), new("Starter", 120, 9100, -4)]),
            new("ca", "Canada", [new("Enterprise", 80, 640, 12), new("Team", 55, 980, 6)]),
            new("br", "Brazil", [new("Team", 40, 820, 31), new("Starter", 25, 1900, 22)]),
        ]),
        new("emea", "Europe",
        [
            new("de", "Germany", [new("Enterprise", 190, 1400, 7), new("Team", 120, 2100, 3)]),
            new("uk", "United Kingdom", [new("Enterprise", 150, 1200, -2), new("Team", 90, 1700, 1), new("Starter", 30, 2600, -9)]),
            new("fr", "France", [new("Team", 70, 1300, 5), new("Starter", 20, 1500, 2)]),
        ]),
        new("apac", "Asia Pacific",
        [
            new("jp", "Japan", [new("Enterprise", 130, 900, 14), new("Team", 60, 1100, 10)]),
            new("au", "Australia", [new("Team", 50, 860, 4), new("Starter", 15, 1200, 0)]),
            new("in", "India", [new("Team", 35, 1600, 44), new("Starter", 30, 5200, 38)]),
        ]),
    ];

    private static readonly CultureInfo s_enUs = global::AwA.Arc.ArcCulture.Get("en-US");

    private static readonly PlaygroundChoice[] s_measureChoices =
    [
        new("Revenue", "Revenue ($K)"),
        new("Seats", "Seats"),
    ];

    private static readonly PlaygroundChoice[] s_focusChoices =
    [
        new("all", "All regions"),
        new("amer", "Americas"),
        new("emea", "Europe"),
        new("apac", "Asia Pacific"),
    ];

    private static readonly PlaygroundChoice[] s_heightChoices =
    [
        new("260", "260 px"),
        new("340", "340 px"),
        new("420", "420 px"),
    ];

    #pragma warning disable CA2255
    [ModuleInitializer]
    #pragma warning restore CA2255
    internal static void Register()
    {
        ComponentDemoRegistry.RegisterComponent("treemap", BuildSpec);
    }

    /// <summary>Builds the exact official <c>RevenueByRegion</c> 3-level hierarchy (Revenue or Seats).</summary>
    public static TreemapNode BuildRevenueByRegionTree(bool seats) => new(
        "all",
        "All regions",
        Children: s_regions.Select(region => new TreemapNode(
            region.Code,
            region.Name,
            Children: region.Countries.Select(country => new TreemapNode(
                country.Code,
                country.Name,
                Children: country.Plans.Select(plan => new TreemapNode(
                    $"{country.Code}-{plan.Name.ToLowerInvariant()}",
                    plan.Name,
                    seats ? plan.Seats : plan.Revenue,
                    plan.Growth)).ToArray())).ToArray())).ToArray());

    /// <summary>Builds the exact official <c>OneLevel.axaml</c> flat storage folder list.</summary>
    public static TreemapNode[] BuildOneLevelItems() =>
    [
        new("photos", "Photos", 48),
        new("video", "Video", 112),
        new("docs", "Documents", 12),
        new("music", "Music", 26),
        new("apps", "Applications", 64),
        new("other", "Other", 9),
    ];

    /// <summary>Builds the exact official <c>en-US.md</c> Q2 2026 two-level finance review tree.</summary>
    public static TreemapNode[] BuildFinanceQ2Items() =>
    [
        new("amer", "Americas", Children:
        [
            new("us", "United States", 420, 18),
            new("ca", "Canada", 80, 12),
            new("br", "Brazil", 65, 31),
        ]),
        new("emea", "Europe", Children:
        [
            new("de", "Germany", 310, 7),
            new("uk", "United Kingdom", 240, -2),
            new("fr", "France", 90, 5),
        ]),
        new("apac", "Asia Pacific", Children:
        [
            new("jp", "Japan", 190, 14),
            new("in", "India", 65, 44),
            new("au", "Australia", 65, 4),
        ]),
    ];

    public static string FormatRevenue(double v) => string.Format(s_enUs, "${0:#,0}K", v);
    public static string FormatSeats(double v) => string.Format(s_enUs, "{0:#,0}", v);
    public static string FormatGrowth(double v) => string.Format(s_enUs, "{0}{1:0}%", v >= 0 ? "+" : "\u2212", Math.Abs(v));

    public static ComponentPageSpec BuildSpec() => new(
        [
            new ComponentDemoSection(
                "Revenue by region",
                "Click a region or country to drill down on a single 0.62 s affine spring; use the breadcrumb, Escape, or Backspace to zoom back out. Switch between Revenue and Seats to watch tiles with matching IDs morph smoothly in place while Growth deepens each tile across 5 OKLab steps.",
                _ => new RevenueByRegionDemo(),
                """
                new Treemap
                {
                    Label = "Revenue",
                    ColorLabel = "Growth",
                    ValueFormatter = v => $"${v:#,0}K",
                    ColorFormatter = v => $"{(v >= 0 ? "+" : "−")}{Math.Abs(v):0}%",
                    Root = revenueTree,
                    OnFocusedNodeChanged = (id, node) => status = $"In view: {node?.Label}",
                };
                """,
                IsHero: true,
                Playground: BuildPlayground()),
            new ComponentDemoSection(
                "One-level flat items",
                "Without ColorLabel, every leaf renders at a uniform 34% OKLab mix into Surface. The first four items take Series 1–4 in order while a fifth and sixth stay neutral rather than reusing a hue.",
                _ => new OneLevelDemo(),
                """
                new Treemap
                {
                    Label = "Storage by folder",
                    PlotHeight = 260,
                    Items =
                    [
                        new TreemapNode("photos", "Photos", 48),
                        new TreemapNode("video", "Video", 112),
                        new TreemapNode("docs", "Documents", 12),
                        new TreemapNode("music", "Music", 26),
                        new TreemapNode("apps", "Applications", 64),
                        new TreemapNode("other", "Other", 9),
                    ],
                };
                """),
            new ComponentDemoSection(
                "Q2 2026 finance review",
                "A two-level quarterly review sized by revenue ($K) and shaded by year-over-year growth (%). Negative growth (United Kingdom, −2%) reads cleanly at the light end of the scale, while narrow tiles hide their inline label and stay inspectable in the floating tabular tooltip.",
                _ => new FinanceQ2Demo(),
                """
                new Treemap
                {
                    Label = "Revenue, $K, Q2 2026",
                    ColorLabel = "Growth, %",
                    PlotHeight = 320,
                    Items = financeQ2Regions,
                };
                """),
        ],
        [
            new("Root / RootNode", "TreemapNode?", "null", "Root node of the hierarchy; its label names the first breadcrumb. Wins over Items."),
            new("Items", "IReadOnlyList<TreemapNode>?", "null", "Inline top-level nodes wrapped in a synthetic root labeled by Label when Root is unset."),
            new("Label", "string?", "null", "Measure name announced to assistive technology and used as the first breadcrumb with Items."),
            new("ColorLabel", "string?", "null", "Enables the 5-step OKLab shading channel and stepped swatch scale beneath the stage."),
            new("ValueFormatter / FormatValue", "Func<double, string>?", "null", "Formats tile sizes in labels, totals, and tooltips (default: en-US grouped, max 1 decimal)."),
            new("ColorFormatter", "Func<double, string>?", "null", "Formats the shading measure in the tooltip and footer scale."),
            new("ColorDomainMinimum / Maximum", "double", "NaN", "Optional fixed lower/upper bounds for the shading scale (NaN derives from leaves)."),
            new("FocusedNodeId", "string?", "null", "Id of the branch currently filling the view (null = root)."),
            new("PlotHeight / Height", "float", "420", "Height of the clipped tile stage in logical pixels."),
            new("Width", "float", "0 (auto)", "Optional fixed stage width in logical pixels; 0 fills the container responsively."),
            new("EmptyLabel", "string", "\"No data yet\"", "Centered prompt rendered when the tree has no positive leaf values."),
            new("AnimateReveal", "bool", "false", "When true, plays the 0.9 s largest-first wave reveal on initial mount."),
            new("OnFocusedNodeChanged", "Action<string, TreemapNode?>?", "null", "Invoked whenever drill-down or breadcrumb/keyboard zoom changes the node in view."),
            new("Title / Description", "string?", "null", "Optional visible card heading and subtitle rendered above the breadcrumb bar."),
        ],
        Guidance: "Use Treemap to show how a whole divides across a 2–3 level hierarchy where many leaves would overwhelm a bar chart, and optionally pair tile area with a directional second measure (such as YoY growth) via ColorLabel. Keep top-level branches to 4 or fewer so Series 1–4 hues stay distinct, and preserve stable node IDs across data updates so tiles morph smoothly in place.");

    private static ComponentPlaygroundSpec BuildPlayground() => new(
        "Treemap",
        [
            new PlaygroundKnob("Measure", PlaygroundKnobKind.Choice, "Revenue", Group: "Data", Choices: s_measureChoices),
            new PlaygroundKnob("ShowGrowthScale", PlaygroundKnobKind.Switch, true, Group: "Appearance"),
            new PlaygroundKnob("FocusedRegion", PlaygroundKnobKind.Choice, "all", Group: "Navigation", Choices: s_focusChoices),
            new PlaygroundKnob("PlotHeight", PlaygroundKnobKind.Choice, "340", Group: "Layout", Choices: s_heightChoices),
        ],
        (knobs, _) =>
        {
            string measure = knobs.TryGetValue("Measure", out var mv) ? Convert.ToString(mv, CultureInfo.InvariantCulture) ?? "Revenue" : "Revenue";
            bool seats = string.Equals(measure, "Seats", StringComparison.Ordinal);
            bool showColor = !knobs.TryGetValue("ShowGrowthScale", out var sc) || Convert.ToBoolean(sc, CultureInfo.InvariantCulture);
            string focus = knobs.TryGetValue("FocusedRegion", out var fv) ? Convert.ToString(fv, CultureInfo.InvariantCulture) ?? "all" : "all";
            float plotH = knobs.TryGetValue("PlotHeight", out var hv) && float.TryParse(Convert.ToString(hv, CultureInfo.InvariantCulture), NumberStyles.Float, CultureInfo.InvariantCulture, out float parsedH)
                ? parsedH
                : 340f;

            return new Div
            {
                Class = "w-full rounded-panel border border-border bg-surface p-5",
                Children =
                [
                    new Treemap
                    {
                        Label = seats ? "Seats" : "Revenue",
                        ColorLabel = showColor ? "Growth" : null,
                        ValueFormatter = seats ? FormatSeats : FormatRevenue,
                        ColorFormatter = FormatGrowth,
                        FocusedNodeId = string.Equals(focus, "all", StringComparison.Ordinal) ? null : focus,
                        PlotHeight = plotH,
                        Root = BuildRevenueByRegionTree(seats),
                    },
                ],
            };
        },
        knobs =>
        {
            string measure = knobs.TryGetValue("Measure", out var mv) ? Convert.ToString(mv, CultureInfo.InvariantCulture) ?? "Revenue" : "Revenue";
            bool showColor = !knobs.TryGetValue("ShowGrowthScale", out var sc) || Convert.ToBoolean(sc, CultureInfo.InvariantCulture);
            string focus = knobs.TryGetValue("FocusedRegion", out var fv) ? Convert.ToString(fv, CultureInfo.InvariantCulture) ?? "all" : "all";
            string plotH = knobs.TryGetValue("PlotHeight", out var hv) ? Convert.ToString(hv, CultureInfo.InvariantCulture) ?? "340" : "340";
            string colorAttr = showColor ? " ColorLabel=\"Growth\"" : "";
            string focusAttr = string.Equals(focus, "all", StringComparison.Ordinal) ? "" : $" FocusedNodeId=\"{focus}\"";
            return $"<Treemap Label=\"{measure}\"{colorAttr}{focusAttr} PlotHeight=\"{plotH}\" />";
        },
        knobs =>
        {
            string measure = knobs.TryGetValue("Measure", out var mv) ? Convert.ToString(mv, CultureInfo.InvariantCulture) ?? "Revenue" : "Revenue";
            bool seats = string.Equals(measure, "Seats", StringComparison.Ordinal);
            bool showColor = !knobs.TryGetValue("ShowGrowthScale", out var sc) || Convert.ToBoolean(sc, CultureInfo.InvariantCulture);
            string focus = knobs.TryGetValue("FocusedRegion", out var fv) ? Convert.ToString(fv, CultureInfo.InvariantCulture) ?? "all" : "all";
            string plotH = knobs.TryGetValue("PlotHeight", out var hv) ? Convert.ToString(hv, CultureInfo.InvariantCulture) ?? "340" : "340";
            return $$"""
                new Treemap
                {
                    Label = "{{measure}}",
                    ColorLabel = {{(showColor ? "\"Growth\"" : "null")}},
                    ValueFormatter = {{(seats ? "v => $\"{v:#,0}\"" : "v => $\"${v:#,0}K\"")}},
                    ColorFormatter = v => $"{(v >= 0 ? "+" : "−")}{Math.Abs(v):0}%",
                    FocusedNodeId = {{(focus == "all" ? "null" : $"\"{focus}\"")}},
                    PlotHeight = {{plotH}}f,
                    Root = tree,
                };
                """;
        });

    /// <summary>Official <c>RevenueByRegion.axaml</c> interactive demo with Revenue / Seats measure morphing.</summary>
    public sealed partial class RevenueByRegionDemo : Component
    {
        private static readonly TreemapNode s_revenue = BuildRevenueByRegionTree(seats: false);
        private static readonly TreemapNode s_seats = BuildRevenueByRegionTree(seats: true);

        private readonly State<bool> _showSeats = new(false);
        private readonly State<string> _status = new("Click a region to zoom in; Escape, Backspace or the breadcrumb zoom out.");

        protected override Node Build()
        {
            bool seats = _showSeats.Value;

            return new Div
            {
                Class = "flex w-full flex-col gap-4 rounded-panel border border-border bg-surface p-5",
                Children =
                [
                    new Treemap
                    {
                        Label = seats ? "Seats" : "Revenue",
                        ColorLabel = "Growth",
                        ValueFormatter = seats ? FormatSeats : FormatRevenue,
                        ColorFormatter = FormatGrowth,
                        PlotHeight = 420f,
                        Root = seats ? s_seats : s_revenue,
                        OnFocusedNodeChanged = (_, node) =>
                        {
                            _status.Value = $"In view: {node?.Label}";
                        },
                    },
                    new Div
                    {
                        Class = "flex flex-wrap items-center justify-center gap-3",
                        Children =
                        [
                            new ArcButton
                            {
                                Variant = !seats ? ButtonVariant.Primary : ButtonVariant.Secondary,
                                Size = ControlSize.Small,
                                Children = [new UIText("Revenue")],
                                OnClick = _ => _showSeats.Value = false,
                            },
                            new ArcButton
                            {
                                Variant = seats ? ButtonVariant.Primary : ButtonVariant.Secondary,
                                Size = ControlSize.Small,
                                Children = [new UIText("Seats")],
                                OnClick = _ => _showSeats.Value = true,
                            },
                        ],
                    },
                    new UIText(_status.Value)
                    {
                        Class = "text-[13px] text-muted",
                    },
                ],
            };
        }
    }

    /// <summary>Official <c>OneLevel.axaml</c> flat storage folder demo.</summary>
    public sealed partial class OneLevelDemo : Component
    {
        private static readonly TreemapNode[] s_items = BuildOneLevelItems();

        protected override Node Build() => new Div
        {
            Class = "w-full rounded-panel border border-border bg-surface p-5",
            Children =
            [
                new Treemap
                {
                    Label = "Storage by folder",
                    PlotHeight = 260f,
                    Items = s_items,
                },
            ],
        };
    }

    /// <summary>Official <c>en-US.md</c> Q2 2026 two-level revenue &amp; growth review demo.</summary>
    public sealed partial class FinanceQ2Demo : Component
    {
        private static readonly TreemapNode[] s_items = BuildFinanceQ2Items();

        protected override Node Build() => new Div
        {
            Class = "w-full rounded-panel border border-border bg-surface p-5",
            Children =
            [
                new Treemap
                {
                    Label = "Revenue, $K, Q2 2026",
                    ColorLabel = "Growth, %",
                    PlotHeight = 320f,
                    Items = s_items,
                },
            ],
        };
    }
}
