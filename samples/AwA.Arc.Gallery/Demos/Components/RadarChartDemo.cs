using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Runtime.CompilerServices;
using AwA.Arc.AdvancedCharts;
using AwA.Arc.Gallery.Catalog;
using AwAUI.UI;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Gallery.Demos.Components;

/// <summary>
/// Dedicated 1:1 ArcGallery showcase for <see cref="RadarChart"/>, porting all official
/// <c>ArcGallery/Demos/AdvancedCharts/RadarChart/</c> examples (<c>TeamSkills</c>, <c>PolygonGrid</c>,
/// and <c>ProductCompare</c>), plus compact/empty state showcases, an interactive playground, and full API reference.
/// </summary>
public static partial class RadarChartDemo
{
    public static readonly IReadOnlyList<RadarAxis> TeamSkillAxes =
    [
        new("design", "System design"),
        new("delivery", "Delivery"),
        new("debugging", "Debugging"),
        new("mentoring", "Mentoring"),
        new("writing", "Writing"),
        new("product", "Product sense"),
    ];

    public static readonly RadarSeries MayaSeries = Candidate("maya", "Maya", 88, 72, 91, 64, 70, 58);

    public static readonly IReadOnlyDictionary<string, RadarSeries> CandidateProfiles = new Dictionary<string, RadarSeries>(StringComparer.Ordinal)
    {
        ["theo"] = Candidate("theo", "Theo", 62, 90, 68, 83, 55, 76),
        ["ines"] = Candidate("ines", "Ines", 75, 58, 52, 92, 88, 84),
        ["kofi"] = Candidate("kofi", "Kofi", 94, 81, 40, 47, 66, 90),
    };

    private static readonly SegmentedOption[] s_candidateOptions =
    [
        new("theo", "Theo"),
        new("ines", "Ines"),
        new("kofi", "Kofi"),
    ];

    public static readonly IReadOnlyList<RadarAxis> HikingAxes =
    [
        new("views", "Views"),
        new("shade", "Shade"),
        new("water", "Water stops"),
        new("quiet", "Quiet"),
        new("access", "Easy access"),
    ];

    public static readonly IReadOnlyList<RadarSeries> HikingSeries =
    [
        new("ridge", "Ridge loop", new Dictionary<string, double>
        {
            ["views"] = 9,
            ["shade"] = 3,
            ["water"] = 4,
            ["quiet"] = 7,
            ["access"] = 5,
        }),
        new("valley", "Valley path", new Dictionary<string, double>
        {
            ["views"] = 5,
            ["shade"] = 8,
            ["water"] = 9,
            ["quiet"] = 4,
            ["access"] = 8,
        }),
    ];

    public static readonly IReadOnlyList<RadarAxis> TabletAxes =
    [
        new("battery", "Battery life", 30),
        new("storage", "Storage", 256),
        new("screen", "Screen sharpness", 300),
        new("pen", "Pen response", 100),
        new("value", "Value for money", 10),
    ];

    public static readonly IReadOnlyList<RadarSeries> TabletSeries =
    [
        Tablet("fernpad", "Fernpad 2", 26, 64, 226, 82, 8.1),
        Tablet("quillbox", "Quillbox Air", 14, 128, 264, 94, 6.4),
        Tablet("marlo", "Marlo Note", 21, 256, 187, 68, 7.2),
    ];

    public static string FormatTabletValue(double value, RadarAxis axis) => axis.Key switch
    {
        "battery" => string.Create(CultureInfo.InvariantCulture, $"{value:0} h"),
        "storage" => string.Create(CultureInfo.InvariantCulture, $"{value:0} GB"),
        "screen" => string.Create(CultureInfo.InvariantCulture, $"{value:0} ppi"),
        "pen" => string.Create(CultureInfo.InvariantCulture, $"{value:0} / 100"),
        _ => string.Create(CultureInfo.InvariantCulture, $"{value:0.0} / 10"),
    };

    private static RadarSeries Candidate(string key, string label, params double[] scores)
        => new(key, label, TeamSkillAxes.Select((axis, i) => KeyValuePair.Create(axis.Key, scores[i])));

    private static RadarSeries Tablet(string key, string label, double battery, double storage, double screen, double pen, double value)
        => new(key, label, new Dictionary<string, double>
        {
            ["battery"] = battery,
            ["storage"] = storage,
            ["screen"] = screen,
            ["pen"] = pen,
            ["value"] = value,
        });

    #pragma warning disable CA2255
    [ModuleInitializer]
    #pragma warning restore CA2255
    internal static void Register()
    {
        ComponentDemoRegistry.RegisterComponent("radar-chart", BuildSpec);
    }

    public static ComponentPageSpec BuildSpec() => new(
        [
            new ComponentDemoSection(
                "Staff engineer panel scores",
                "Official Arc preview (TeamSkills): switch between Theo, Ines, and Kofi to morph the second profile on a gently bouncing spring, sweep the web or use arrow keys to read each axis with gliding markers and a non-occluding comparison tooltip, hover a legend entry to isolate a profile, or click to toggle visibility.",
                _ => new TeamSkillsDemo(),
                """
                new RadarChart
                {
                    Label = "Staff engineer panel scores",
                    AxisDefinitions =
                    [
                        new RadarAxis("design", "System design"),
                        new RadarAxis("delivery", "Delivery"),
                        new RadarAxis("debugging", "Debugging"),
                        new RadarAxis("mentoring", "Mentoring"),
                        new RadarAxis("writing", "Writing"),
                        new RadarAxis("product", "Product sense"),
                    ],
                    Series = [maya, selectedCandidate],
                };
                """,
                IsHero: true,
                Playground: BuildPlayground()),
            new ComponentDemoSection(
                "Polygonal grid & stronger fills",
                "Official Arc PolygonGrid demo: GridShape = RadarGridShape.Polygon draws concentric pentagons with corners on each axis, paired with 5 rings, FillOpacity = 0.32, Maximum = 10, and distinct solid/dashed line keys.",
                _ => new RadarChart
                {
                    Title = "Two hiking routes",
                    Description = "Scored out of 10 · GridShape = Polygon · Rings = 5 · FillOpacity = 0.32",
                    Label = "Two hiking routes, scored out of ten",
                    GridShape = RadarGridShape.Polygon,
                    Rings = 5,
                    FillOpacity = 0.32,
                    Maximum = 10,
                    Size = 280,
                    AxisDefinitions = HikingAxes,
                    Series = HikingSeries,
                },
                """
                new RadarChart
                {
                    Label = "Two hiking routes, scored out of ten",
                    GridShape = RadarGridShape.Polygon,
                    Rings = 5,
                    FillOpacity = 0.32,
                    Maximum = 10,
                    Size = 280,
                    AxisDefinitions = hikingAxes,
                    Series = [ridgeLoop, valleyPath],
                };
                """),
            new ComponentDemoSection(
                "Per-axis scales & custom units",
                "Official Arc ProductCompare demo: each axis defines its own Maximum (30 h, 256 GB, 300 ppi, 100, 10) and ValueFormatter attaches the matching unit in the comparative tooltip across three profiles with solid, dashed, and dotted line keys.",
                _ => new RadarChart
                {
                    Title = "Note-taking tablets compared",
                    Description = "Independent per-axis scales (hours, GB, ppi, score, rating) with 3 distinct line-key patterns",
                    Label = "Note-taking tablets compared",
                    AxisDefinitions = TabletAxes,
                    Series = TabletSeries,
                    ValueFormatter = FormatTabletValue,
                },
                """
                new RadarChart
                {
                    Label = "Note-taking tablets compared",
                    AxisDefinitions =
                    [
                        new RadarAxis("battery", "Battery life", 30),
                        new RadarAxis("storage", "Storage", 256),
                        new RadarAxis("screen", "Screen sharpness", 300),
                        new RadarAxis("pen", "Pen response", 100),
                        new RadarAxis("value", "Value for money", 10),
                    ],
                    Series = [fernpad2, quillboxAir, marloNote],
                    ValueFormatter = (value, axis) => axis.Key switch
                    {
                        "battery" => $"{value:0} h",
                        "storage" => $"{value:0} GB",
                        "screen" => $"{value:0} ppi",
                        "pen" => $"{value:0} / 100",
                        _ => $"{value:0.0} / 10",
                    },
                };
                """),
            new ComponentDemoSection(
                "Compact & empty states",
                "Below 360px wide, RadarChart automatically tightens its label gap to 6px and wraps exterior axis labels onto two lines. With fewer than three axes or no series, it centers EmptyLabel and hides the legend.",
                _ => new Div
                {
                    Class = "flex flex-wrap items-start justify-center gap-6",
                    Children =
                    [
                        new Div
                        {
                            Class = "w-[310px]",
                            Children =
                            [
                                new RadarChart
                                {
                                    Title = "Compact (< 360px)",
                                    Description = "Tighter label ring with 2-line wrapping",
                                    Size = 240,
                                    AxisDefinitions = TeamSkillAxes,
                                    Series = [MayaSeries, CandidateProfiles["theo"]],
                                },
                            ],
                        },
                        new Div
                        {
                            Class = "w-[280px]",
                            Children =
                            [
                                new RadarChart
                                {
                                    Title = "Awaiting scores",
                                    Description = "Empty series renders EmptyLabel cleanly",
                                    EmptyLabel = "No data",
                                    AxisDefinitions = TeamSkillAxes,
                                    Series = Array.Empty<RadarSeries>(),
                                },
                            ],
                        },
                    ],
                },
                """
                new RadarChart
                {
                    Title = "Awaiting scores",
                    EmptyLabel = "No data",
                    AxisDefinitions = teamSkillAxes,
                    Series = [],
                };
                """),
        ],
        [
            new("AxisDefinitions / Axes", "IReadOnlyList<RadarAxis>? / IReadOnlyList<string>", "[]", "Measures clockwise from top. RadarAxis supports stable Key, Label, and per-axis Maximum."),
            new("Series", "IReadOnlyList<RadarSeries>", "[]", "Profiles in drawing, color, and line-key order. Replacing a slot morphs its vertices on a bouncing spring."),
            new("GridShape", "RadarGridShape", "Circle", "Concentric Circle rings (default) or Polygon rings with corners on each axis."),
            new("Rings", "int", "4", "Number of concentric rings in the web."),
            new("Maximum / MaxValue", "double? / double", "100", "Value at the outer ring when an axis does not specify its own Maximum."),
            new("FillOpacity", "double", "0.18", "Fill opacity of each series polygon in [0, 1]."),
            new("Size", "float", "320", "Largest diameter of the web in logical pixels; automatically shrinks so exterior labels never clip."),
            new("ValueFormatter / FormatValue", "Func<double, RadarAxis, string>?", "null", "Formats values in the comparative tooltip and accessible readings (default: en-US grouped with true minus)."),
            new("ActiveAxis", "string?", "null", "Controlled active axis key being read, or null."),
            new("ActiveAxisChanged / OnActiveAxisChanged", "Action<...>?", "null", "Raised whenever pointer sweep or keyboard navigation changes the active axis."),
            new("IsLegendVisible / ShowLegend", "bool", "true", "Shows the interactive legend with series line keys below the web."),
            new("EmptyLabel", "string", "\"No data\"", "Message centered when fewer than 3 axes or no series are present."),
            new("Label", "string?", "null", "Accessible chart title announced by assistive technology."),
            new("Frameless", "bool", "false", "Omits the outer card chrome for embedding inside custom containers."),
        ],
        Guidance: "Use RadarChart to compare 2–3 profiles across 5–8 independent measures (skill assessments, product comparisons, before/after reviews). For exact ranking on one measure use BarChart; for change over time use LineChart; for parts of a whole use DonutChart.");

    private static ComponentPlaygroundSpec BuildPlayground() => new(
        "RadarChart",
        [
            new PlaygroundKnob(
                "GridShape",
                PlaygroundKnobKind.Choice,
                "Circle",
                Group: "Appearance",
                Choices: [new("Circle", "Circle"), new("Polygon", "Polygon")]),
            new PlaygroundKnob("Rings", PlaygroundKnobKind.Number, 4.0, Group: "Appearance", Min: 2, Max: 6, Step: 1, IsInteger: true),
            new PlaygroundKnob("FillOpacity", PlaygroundKnobKind.Number, 0.18, Group: "Appearance", Min: 0.0, Max: 0.5, Step: 0.04),
            new PlaygroundKnob("Size", PlaygroundKnobKind.Number, 320.0, Group: "Layout", Min: 220, Max: 380, Step: 20, IsInteger: true),
            new PlaygroundKnob("IsLegendVisible", PlaygroundKnobKind.Switch, true, Group: "Layout"),
        ],
        (knobs, _) =>
        {
            string shapeStr = knobs.TryGetValue("GridShape", out var gs) ? Convert.ToString(gs, CultureInfo.InvariantCulture) ?? "Circle" : "Circle";
            int rings = knobs.TryGetValue("Rings", out var rg) ? Convert.ToInt32(rg, CultureInfo.InvariantCulture) : 4;
            double fillOpacity = knobs.TryGetValue("FillOpacity", out var fo) ? Convert.ToDouble(fo, CultureInfo.InvariantCulture) : 0.18;
            float size = knobs.TryGetValue("Size", out var sz) ? Convert.ToSingle(sz, CultureInfo.InvariantCulture) : 320f;
            bool showLegend = !knobs.TryGetValue("IsLegendVisible", out var sl) || Convert.ToBoolean(sl, CultureInfo.InvariantCulture);

            return new TeamSkillsDemo
            {
                GridShape = string.Equals(shapeStr, "Polygon", StringComparison.Ordinal) ? RadarGridShape.Polygon : RadarGridShape.Circle,
                Rings = rings,
                FillOpacity = fillOpacity,
                Size = size,
                IsLegendVisible = showLegend,
            };
        },
        knobs =>
        {
            string shapeStr = knobs.TryGetValue("GridShape", out var gs) ? Convert.ToString(gs, CultureInfo.InvariantCulture) ?? "Circle" : "Circle";
            int rings = knobs.TryGetValue("Rings", out var rg) ? Convert.ToInt32(rg, CultureInfo.InvariantCulture) : 4;
            double fillOpacity = knobs.TryGetValue("FillOpacity", out var fo) ? Convert.ToDouble(fo, CultureInfo.InvariantCulture) : 0.18;
            float size = knobs.TryGetValue("Size", out var sz) ? Convert.ToSingle(sz, CultureInfo.InvariantCulture) : 320f;
            bool showLegend = !knobs.TryGetValue("IsLegendVisible", out var sl) || Convert.ToBoolean(sl, CultureInfo.InvariantCulture);
            return string.Create(
                CultureInfo.InvariantCulture,
                $"<RadarChart Label=\"Staff engineer panel scores\" GridShape=\"{shapeStr}\" Rings=\"{rings}\" FillOpacity=\"{fillOpacity:0.00}\" Size=\"{size:0}\" IsLegendVisible=\"{(showLegend ? "true" : "false")}\" />");
        },
        knobs =>
        {
            string shapeStr = knobs.TryGetValue("GridShape", out var gs) ? Convert.ToString(gs, CultureInfo.InvariantCulture) ?? "Circle" : "Circle";
            int rings = knobs.TryGetValue("Rings", out var rg) ? Convert.ToInt32(rg, CultureInfo.InvariantCulture) : 4;
            double fillOpacity = knobs.TryGetValue("FillOpacity", out var fo) ? Convert.ToDouble(fo, CultureInfo.InvariantCulture) : 0.18;
            float size = knobs.TryGetValue("Size", out var sz) ? Convert.ToSingle(sz, CultureInfo.InvariantCulture) : 320f;
            bool showLegend = !knobs.TryGetValue("IsLegendVisible", out var sl) || Convert.ToBoolean(sl, CultureInfo.InvariantCulture);
            return string.Create(
                CultureInfo.InvariantCulture,
                $$"""
                new RadarChart
                {
                    Label = "Staff engineer panel scores",
                    GridShape = RadarGridShape.{{shapeStr}},
                    Rings = {{rings}},
                    FillOpacity = {{fillOpacity:0.00}},
                    Size = {{size:0}},
                    IsLegendVisible = {{(showLegend ? "true" : "false")}},
                    AxisDefinitions = teamSkillAxes,
                    Series = [maya, theo],
                };
                """);
        });

    /// <summary>
    /// 1:1 port of official <c>ArcGallery/Demos/AdvancedCharts/RadarChart/TeamSkills.axaml</c>:
    /// SegmentedControl switching Theo / Ines / Kofi against Maya, morphing the rival polygon smoothly.
    /// </summary>
    public sealed partial class TeamSkillsDemo : Component
    {
        private readonly State<string> _selected = new("theo");
        private readonly State<string> _readout = new("Sweep the web or use arrow keys to compare scores by axis.");

        public RadarGridShape GridShape { get; set; } = RadarGridShape.Circle;
        public int Rings { get; set; } = 4;
        public double FillOpacity { get; set; } = 0.18;
        public float Size { get; set; } = 320f;
        public bool IsLegendVisible { get; set; } = true;
        public bool AnimateOnMount { get; set; } = true;

        protected override Node Build()
        {
            string selectedKey = _selected.Value;
            var rival = CandidateProfiles.TryGetValue(selectedKey, out var found) ? found : CandidateProfiles["theo"];

            return new Div
            {
                Class = "flex w-full flex-col items-center gap-4 rounded-surface border border-border bg-surface p-5 shadow-resting",
                Children =
                [
                    new Div
                    {
                        Class = "flex flex-wrap items-center justify-between w-full gap-3",
                        Children =
                        [
                            new Div
                            {
                                Class = "flex flex-col gap-0.5",
                                Children =
                                [
                                    new UIText("Staff engineer panel scores") { Class = "text-sm font-semibold text-foreground" },
                                    new UIText($"Comparing Maya with {rival.Label} · swap candidate to morph on a bouncing spring") { Class = "text-xs text-secondary" },
                                ],
                            },
                            new SegmentedControl
                            {
                                Options = s_candidateOptions,
                                Value = selectedKey,
                                ValueChanged = v => _selected.Value = v,
                            },
                        ],
                    },
                    new RadarChart
                    {
                        Label = "Staff engineer panel scores",
                        Frameless = true,
                        GridShape = GridShape,
                        Rings = Rings,
                        FillOpacity = FillOpacity,
                        Size = Size,
                        IsLegendVisible = IsLegendVisible,
                        AnimateOnMount = AnimateOnMount,
                        AxisDefinitions = TeamSkillAxes,
                        Series = [MayaSeries, rival],
                        ActiveAxisChanged = e =>
                        {
                            _readout.Value = e.Axis is { } axis
                                ? $"{axis.Label}: Maya {MayaSeries.ValueOf(axis.Key):0} · {rival.Label} {rival.ValueOf(axis.Key):0}"
                                : "Sweep the web or use arrow keys to compare scores by axis.";
                        },
                    },
                    new UIText(_readout.Value)
                    {
                        Class = "text-center text-xs text-muted",
                    },
                ],
            };
        }
    }
}
