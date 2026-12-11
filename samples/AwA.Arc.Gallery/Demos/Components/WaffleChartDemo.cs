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
/// Dedicated 1:1 ArcGallery showcase for <see cref="WaffleChart"/>, featuring the official TKCode.Arc
/// electricity generation dataset (Coal / Gas / Wind / Other in TWh) with persistent cell-flight morphs
/// across years, AccentKey vs neutral shape channel comparison, compact 5×10 strip grids, empty state,
/// and interactive Playground.
/// </summary>
public static partial class WaffleChartDemo
{
    public static readonly WaffleCategory[] Electricity2023 =
    [
        new("coal", "Coal", 35),
        new("gas", "Gas", 22),
        new("wind", "Wind", 13),
        new("other", "Other", 30),
    ];

    public static readonly WaffleCategory[] Electricity2030 =
    [
        new("coal", "Coal", 14),
        new("gas", "Gas", 19),
        new("wind", "Wind", 38),
        new("other", "Other", 29),
    ];

    public static readonly WaffleCategory[] DeploymentTargets =
    [
        new("desktop", "Desktop", 48),
        new("web", "WebAssembly", 29),
        new("mobile", "Mobile", 16),
        new("embedded", "Embedded", 7),
    ];

    public static readonly WaffleCategory[] EngineeringMix =
    [
        new("feat", "Product features", 42),
        new("perf", "Performance & AOT", 24),
        new("docs", "Docs & Gallery", 16),
        new("ops", "CI & Infra", 11),
        new("research", "R&D Prototyping", 7),
    ];

    #pragma warning disable CA2255
    [ModuleInitializer]
    #pragma warning restore CA2255
    internal static void Register()
    {
        ComponentDemoRegistry.RegisterComponent("waffle-chart", BuildSpec);
    }

    public static ComponentPageSpec BuildSpec()
    {
        var playground = new ComponentPlaygroundSpec(
            "WaffleChart",
            [
                new PlaygroundKnob(
                    "Dataset",
                    PlaygroundKnobKind.Choice,
                    "Energy2023",
                    Group: "Data",
                    Choices:
                    [
                        new("Energy2023", "Energy 2023"),
                        new("Energy2030", "Energy 2030"),
                        new("Deployments", "Deployments"),
                        new("Engineering", "Engineering"),
                    ]),
                new PlaygroundKnob(
                    "Orientation",
                    PlaygroundKnobKind.Choice,
                    "ColumnBottomUp",
                    Group: "Grid",
                    Choices:
                    [
                        new("ColumnBottomUp", "Column bottom-up"),
                        new("RowBottomUp", "Row bottom-up"),
                        new("RowTopDown", "Row top-down"),
                        new("ColumnTopDown", "Column top-down"),
                    ]),
                new PlaygroundKnob("Columns", PlaygroundKnobKind.Number, 10, Group: "Grid", Min: 4, Max: 16, Step: 1, IsInteger: true),
                new PlaygroundKnob("Rows", PlaygroundKnobKind.Number, 10, Group: "Grid", Min: 4, Max: 12, Step: 1, IsInteger: true),
                new PlaygroundKnob("ShowShapeChannel", PlaygroundKnobKind.Switch, true, Group: "Visual"),
                new PlaygroundKnob("ShowLegend", PlaygroundKnobKind.Switch, true, Group: "Visual"),
                new PlaygroundKnob("Decimals", PlaygroundKnobKind.Number, 0, Group: "Visual", Min: 0, Max: 2, Step: 1, IsInteger: true),
            ],
            (values, _) =>
            {
                string dataset = KnobString(values, "Dataset", "Energy2023");
                string orientName = KnobString(values, "Orientation", "ColumnBottomUp");
                int cols = KnobInt(values, "Columns", 10);
                int rows = KnobInt(values, "Rows", 10);
                bool showShapes = KnobBool(values, "ShowShapeChannel", true);
                bool showLegend = KnobBool(values, "ShowLegend", true);
                int decimals = KnobInt(values, "Decimals", 0);

                var (cats, label, unit) = ResolveDataset(dataset);
                var orientation = ParseOrientation(orientName);

                return new WaffleChart
                {
                    Label = label,
                    Title = label,
                    Unit = unit,
                    Categories = cats,
                    Columns = cols,
                    Rows = rows,
                    FillOrientation = orientation,
                    ShowShapeChannel = showShapes,
                    ShowLegend = showLegend,
                    Decimals = decimals,
                };
            },
            values =>
            {
                string dataset = KnobString(values, "Dataset", "Energy2023");
                string orientName = KnobString(values, "Orientation", "ColumnBottomUp");
                int cols = KnobInt(values, "Columns", 10);
                int rows = KnobInt(values, "Rows", 10);
                bool showShapes = KnobBool(values, "ShowShapeChannel", true);
                bool showLegend = KnobBool(values, "ShowLegend", true);
                int decimals = KnobInt(values, "Decimals", 0);
                var (_, label, unit) = ResolveDataset(dataset);

                return string.Format(
                    CultureInfo.InvariantCulture,
                    """
                    @using AwA.Arc

                    <WaffleChart Label="{0}"
                                 Unit="{1}"
                                 Categories="@_categories"
                                 Columns="{2}"
                                 Rows="{3}"
                                 FillOrientation="WaffleFillOrientation.{4}"
                                 ShowShapeChannel="{5}"
                                 ShowLegend="{6}"
                                 Decimals="{7}" />
                    """,
                    label,
                    unit ?? string.Empty,
                    cols,
                    rows,
                    orientName,
                    showShapes ? "true" : "false",
                    showLegend ? "true" : "false",
                    decimals);
            },
            values =>
            {
                string dataset = KnobString(values, "Dataset", "Energy2023");
                string orientName = KnobString(values, "Orientation", "ColumnBottomUp");
                int cols = KnobInt(values, "Columns", 10);
                int rows = KnobInt(values, "Rows", 10);
                bool showShapes = KnobBool(values, "ShowShapeChannel", true);
                bool showLegend = KnobBool(values, "ShowLegend", true);
                int decimals = KnobInt(values, "Decimals", 0);
                var (_, label, unit) = ResolveDataset(dataset);

                return string.Format(
                    CultureInfo.InvariantCulture,
                    """
                    new WaffleChart
                    {{
                        Label = "{0}",
                        Unit = "{1}",
                        Categories = WaffleChartDemo.Electricity2023,
                        Columns = {2},
                        Rows = {3},
                        FillOrientation = WaffleFillOrientation.{4},
                        ShowShapeChannel = {5},
                        ShowLegend = {6},
                        Decimals = {7},
                    }};
                    """,
                    label,
                    unit ?? string.Empty,
                    cols,
                    rows,
                    orientName,
                    showShapes ? "true" : "false",
                    showLegend ? "true" : "false",
                    decimals);
            });

        return new ComponentPageSpec(
            [
                new ComponentDemoSection(
                    "Electricity generation mix",
                    "10×10 unit grid filled column-by-column from bottom-left using Hamilton largest-remainder allocation. Switch datasets to watch persistent cells stay in place while changed cells fly staggered with a subtle mid-flight dip and rolling legend shares; hover any cell or legend row to spotlight and click to pin.",
                    _ => new InteractiveWaffleHeroDemo(),
                    """
                    new WaffleChart
                    {
                        Label = "Electricity generation, 2023",
                        Title = "Electricity generation",
                        Unit = "TWh",
                        Categories =
                        [
                            new("coal", "Coal", 35),
                            new("gas", "Gas", 22),
                            new("wind", "Wind", 13),
                            new("other", "Other", 30),
                        ],
                    };
                    """,
                    IsHero: true,
                    AwauiCode: """
                    @using AwA.Arc

                    <WaffleChart Label="Electricity generation, 2023"
                                 Title="Electricity generation"
                                 Unit="TWh"
                                 Categories="@_mix" />
                    """,
                    Playground: playground),
                new ComponentDemoSection(
                    "Accent spotlight vs. neutral shape channel",
                    "Pin AccentKey to spotlight a single category in Series1 (Square) while non-accent categories cycle through Square, Round, and Framed shapes as a color-free second channel. Pass WaffleChart.NoAccent to keep every category on the secondary/neutral ramp.",
                    _ => new Div
                    {
                        Class = "flex flex-wrap items-start justify-center gap-6",
                        Children =
                        [
                            new WaffleChart
                            {
                                Title = "Accent on Wind",
                                Description = "AccentKey = \"wind\"",
                                Unit = "TWh",
                                AccentKey = "wind",
                                CellSize = 16f,
                                Categories = Electricity2030,
                            },
                            new WaffleChart
                            {
                                Title = "NoAccent (all neutral)",
                                Description = "AccentKey = WaffleChart.NoAccent",
                                Unit = "%",
                                AccentKey = WaffleChart.NoAccent,
                                CellSize = 16f,
                                Categories = EngineeringMix,
                            },
                        ],
                    },
                    """
                    new WaffleChart
                    {
                        Title = "Accent on Wind",
                        AccentKey = "wind",
                        Categories = WaffleChartDemo.Electricity2030,
                    };
                    """),
                new ComponentDemoSection(
                    "Compact 5×10 strip grid",
                    "Adjust Columns, Rows, and FillOrientation for compact 50-unit cards (2% per cell) in executive dashboards.",
                    _ => new WaffleChart
                    {
                        Title = "Test suite distribution",
                        Description = "50 tiles (2% per cell), row-bottom-up orientation",
                        Columns = 10,
                        Rows = 5,
                        CellSize = 18f,
                        CellGap = 3f,
                        FillOrientation = WaffleFillOrientation.RowBottomUp,
                        Categories =
                        [
                            new("unit", "Unit tests", 64),
                            new("integ", "Integration", 24),
                            new("smoke", "Gallery smoke", 12),
                        ],
                    },
                    """
                    new WaffleChart
                    {
                        Title = "Test suite distribution",
                        Columns = 10,
                        Rows = 5,
                        CellSize = 18f,
                        FillOrientation = WaffleFillOrientation.RowBottomUp,
                        Categories = testMix,
                    };
                    """),
                new ComponentDemoSection(
                    "Empty state",
                    "When no positive values are present, WaffleChart displays EmptyLabel centered inside the grid and disables keyboard focus.",
                    _ => new WaffleChart
                    {
                        Title = "Survey responses",
                        Label = "Survey responses",
                        EmptyLabel = "No data",
                        Categories = Array.Empty<WaffleCategory>(),
                    },
                    """
                    new WaffleChart
                    {
                        Label = "Survey responses",
                        EmptyLabel = "No data",
                        Categories = Array.Empty<WaffleCategory>(),
                    };
                    """),
            ],
            [
                new("Categories", "IReadOnlyList<WaffleCategory>", "[]", "Named category values allocated via Hamilton largest-remainder rounding."),
                new("Columns / Rows", "int", "10 / 10", "Grid dimensions determining total discrete unit cells (default 100)."),
                new("CellSize / CellGap", "float", "20 / 3", "Individual cell size and inter-cell gap in logical pixels."),
                new("FillOrientation", "WaffleFillOrientation", "ColumnBottomUp", "Cell fill order: ColumnBottomUp (default), RowBottomUp, RowTopDown, or ColumnTopDown."),
                new("AccentKey", "string?", "null", "Category painted in Series1 (null = first category; WaffleChart.NoAccent keeps all neutral)."),
                new("ActiveKey", "string?", "null", "Controlled/initial pinned category key; others dim to 0.26 opacity."),
                new("ShowShapeChannel", "bool", "true", "Enables Square / Round / Framed color-free second visual channel."),
                new("ShowLegend / IsLegendVisible", "bool", "true", "Displays the interactive legend with rolling Smooth-spring percentages."),
                new("Unit / Decimals", "string? / int", "null / 0", "Optional unit suffix in tooltips/readings and decimal precision for percentages."),
                new("OnActiveChanged", "Action<string?, WaffleCategory?>?", "null", "Raised when isolating or releasing a category."),
            ],
            Guidance: "Use WaffleChart to communicate parts-of-a-whole as countable discrete units (10×10 = 1% per cell). Keep category counts to 2–6 and use AccentKey to spotlight the primary story while the Square/Round/Framed shape channel preserves legibility without relying on hue alone.");
    }

    private static (WaffleCategory[] Categories, string Label, string? Unit) ResolveDataset(string key) => key switch
    {
        "Energy2030" => (Electricity2030, "Electricity generation, 2030 target", "TWh"),
        "Deployments" => (DeploymentTargets, "Active deployment targets", "nodes"),
        "Engineering" => (EngineeringMix, "Engineering time allocation", "hrs"),
        _ => (Electricity2023, "Electricity generation, 2023", "TWh"),
    };

    private static WaffleFillOrientation ParseOrientation(string name) => name switch
    {
        "RowBottomUp" => WaffleFillOrientation.RowBottomUp,
        "RowTopDown" => WaffleFillOrientation.RowTopDown,
        "ColumnTopDown" => WaffleFillOrientation.ColumnTopDown,
        _ => WaffleFillOrientation.ColumnBottomUp,
    };

    private static string KnobString(IReadOnlyDictionary<string, object> values, string name, string fallback)
        => values.TryGetValue(name, out var v) && v is string s ? s : fallback;

    private static int KnobInt(IReadOnlyDictionary<string, object> values, string name, int fallback)
        => values.TryGetValue(name, out var v) ? Convert.ToInt32(v, CultureInfo.InvariantCulture) : fallback;

    private static bool KnobBool(IReadOnlyDictionary<string, object> values, string name, bool fallback)
        => values.TryGetValue(name, out var v) && v is bool b ? b : fallback;

    private sealed partial class InteractiveWaffleHeroDemo : Component
    {
        private static readonly SegmentedOption[] s_datasets =
        [
            new("2023", "2023 Mix"),
            new("2030", "2030 Target"),
            new("deploy", "Deployments"),
        ];

        private readonly State<string> _dataset = new("2023");
        private readonly State<int> _replaySeed = new(0);
        private readonly State<string> _status = new("Hover any cell or click a legend row to isolate a category.");

        protected override Node Build()
        {
            string key = _dataset.Value;
            int seed = _replaySeed.Value;
            var (cats, title, unit) = key switch
            {
                "2030" => (Electricity2030, "Electricity generation (2030)", "TWh"),
                "deploy" => (DeploymentTargets, "Active deployment targets", "nodes"),
                _ => (Electricity2023, "Electricity generation (2023)", "TWh"),
            };

            return new Div
            {
                Class = "flex flex-col items-center gap-4",
                Children =
                [
                    new Div
                    {
                        Class = "flex flex-wrap items-center justify-center gap-2",
                        Children =
                        [
                            new SegmentedControl
                            {
                                Size = ControlSize.Small,
                                Options = s_datasets,
                                Value = key,
                                ValueChanged = v => _dataset.Value = v,
                            },
                            new ArcButton
                            {
                                Size = ControlSize.Small,
                                Variant = ButtonVariant.Ghost,
                                OnClick = _ => _replaySeed.Value = _replaySeed.Peek() + 1,
                                Children = [new UIText("Replay wave")],
                            },
                        ],
                    },
                    new WaffleChart
                    {
                        Key = $"hero-waffle-{seed}",
                        Title = title,
                        Description = "Each unit tile represents 1% via Hamilton largest-remainder allocation",
                        Label = title,
                        Unit = unit,
                        Categories = cats,
                        OnActiveChanged = (_, cat) =>
                        {
                            _status.Value = cat is null
                                ? "Hover any cell or click a legend row to isolate a category."
                                : $"Pinned: {cat.Label} ({WaffleChartMath.Grouped(cat.Value)} {unit})";
                        },
                    },
                    new UIText(_status.Value) { Class = "text-xs text-secondary" },
                ],
            };
        }
    }
}
