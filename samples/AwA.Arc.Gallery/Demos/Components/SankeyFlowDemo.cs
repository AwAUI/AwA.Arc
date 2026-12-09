using System;
using System.Collections.Generic;
using System.Globalization;
using System.Runtime.CompilerServices;
using AwA.Arc.AdvancedCharts;
using AwA.Arc.Gallery.Catalog;
using AwAUI.UI;
using ArcButton = AwA.Arc.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Gallery.Demos.Components;

/// <summary>
/// Dedicated 1:1 ArcGallery showcase for <see cref="SankeyFlow"/>, porting every official
/// <c>TKCode.Arc.Gallery/Demos/AdvancedCharts/SankeyFlow/</c> example (<c>TrialJourney</c>,
/// <c>CityBudget</c>, <c>ParticlesOff</c>) plus interactive period morphing, empty state, playground,
/// and complete API reference.
/// </summary>
public static partial class SankeyFlowDemo
{
    public static readonly IReadOnlyList<string> TrialColumns = ["Channel", "Onboarding", "Outcome"];

    public static readonly IReadOnlyList<SankeyNode> TrialNodes =
    [
        new("search", "Search ads"),
        new("forum", "Community forum"),
        new("newsletter", "Partner newsletter"),
        new("podcast", "Podcast sponsor"),
        new("setup", "Finished setup"),
        new("invited", "Invited a teammate"),
        new("stalled", "Stalled"),
        new("starter", "Starter plan"),
        new("pro", "Pro plan"),
        new("team", "Team plan"),
        new("lapsed", "Lapsed"),
    ];

    public static readonly IReadOnlyList<SankeyLink> TrialQ3Links =
    [
        new("search", "setup", 610),
        new("search", "invited", 280),
        new("search", "stalled", 360),
        new("forum", "setup", 380),
        new("forum", "invited", 300),
        new("forum", "stalled", 140),
        new("newsletter", "setup", 300),
        new("newsletter", "invited", 120),
        new("newsletter", "stalled", 220),
        new("podcast", "setup", 210),
        new("podcast", "invited", 80),
        new("podcast", "stalled", 200),
        new("setup", "starter", 690),
        new("setup", "pro", 360),
        new("setup", "lapsed", 450),
        new("invited", "pro", 290),
        new("invited", "team", 410),
        new("invited", "lapsed", 80),
        new("stalled", "starter", 60),
        new("stalled", "lapsed", 860),
    ];

    public static readonly IReadOnlyList<SankeyLink> TrialQ2Links =
    [
        new("search", "setup", 480),
        new("search", "invited", 190),
        new("search", "stalled", 430),
        new("forum", "setup", 310),
        new("forum", "invited", 220),
        new("forum", "stalled", 180),
        new("newsletter", "setup", 340),
        new("newsletter", "invited", 150),
        new("newsletter", "stalled", 190),
        new("podcast", "setup", 160),
        new("podcast", "invited", 70),
        new("podcast", "stalled", 240),
        new("setup", "starter", 620),
        new("setup", "pro", 290),
        new("setup", "lapsed", 380),
        new("invited", "pro", 240),
        new("invited", "team", 300),
        new("invited", "lapsed", 90),
        new("stalled", "starter", 50),
        new("stalled", "lapsed", 990),
    ];

    public static readonly IReadOnlyList<string> CityBudgetColumns = ["Revenue", "Department", "Spent on"];

    /// <summary>Official CityBudget links with zero explicit nodes — link endpoints become nodes named after their id.</summary>
    public static readonly IReadOnlyList<SankeyLink> CityBudgetLinks =
    [
        new("Property tax", "Public safety", 18),
        new("Property tax", "Schools", 20),
        new("Property tax", "Streets and transit", 6),
        new("Property tax", "Parks and libraries", 2),
        new("Sales tax", "Public safety", 9),
        new("Sales tax", "Schools", 4),
        new("Sales tax", "Streets and transit", 6),
        new("Sales tax", "Parks and libraries", 3),
        new("State grants", "Public safety", 2),
        new("State grants", "Schools", 3),
        new("State grants", "Streets and transit", 7),
        new("State grants", "Parks and libraries", 2),
        new("State grants", "Water works", 4),
        new("Utility fees", "Public safety", 2),
        new("Utility fees", "Parks and libraries", 2),
        new("Utility fees", "Water works", 10),
        new("Public safety", "Salaries", 24),
        new("Public safety", "Equipment", 5),
        new("Public safety", "Contracts", 2),
        new("Schools", "Salaries", 21),
        new("Schools", "Equipment", 2),
        new("Schools", "Contracts", 4),
        new("Streets and transit", "Salaries", 5),
        new("Streets and transit", "Equipment", 3),
        new("Streets and transit", "Contracts", 11),
        new("Parks and libraries", "Salaries", 6),
        new("Parks and libraries", "Contracts", 3),
        new("Water works", "Salaries", 5),
        new("Water works", "Equipment", 4),
        new("Water works", "Contracts", 2),
        new("Water works", "Debt service", 3),
    ];

    public static readonly IReadOnlyList<SankeyNode> EnergyNodes =
    [
        new("solar", "Rooftop solar", Column: 0),
        new("grid", "Grid", Column: 0),
        new("battery", "Home battery", Column: 1),
        new("house", "House", Column: 2),
        new("car", "Car charger", Column: 2),
        new("export", "Sold back", Column: 2),
    ];

    public static readonly IReadOnlyList<SankeyLink> EnergyLinks =
    [
        new("solar", "house", 19),
        new("solar", "battery", 8),
        new("solar", "export", 4),
        new("grid", "house", 6),
        new("grid", "car", 4),
        new("battery", "house", 5.5),
        new("battery", "car", 2.5),
    ];

    private static readonly SegmentedOption[] s_quarterOptions =
    [
        new("q2", "Q2 · Spring"),
        new("q3", "Q3 · Autumn"),
    ];

    public static string FormatMillions(double millions)
        => string.Create(CultureInfo.InvariantCulture, $"${millions:0.#}M");

    #pragma warning disable CA2255
    [ModuleInitializer]
    #pragma warning restore CA2255
    internal static void Register()
    {
        ComponentDemoRegistry.RegisterComponent("sankey-flow", BuildSpec);
    }

    public static ComponentPageSpec BuildSpec() => new(
        [
            new ComponentDemoSection(
                "Trial journey",
                "Official Arc preview: Lumen Notes trials flowing from acquisition channel through onboarding to plan outcome. Hover any node bar or ribbon to pour its proportional share upstream and downstream in the accent color, switch quarters to morph every ribbon on a single spring, or toggle drifting particles below.",
                _ => new TrialJourneyDemo(),
                """
                new SankeyFlow
                {
                    Label = "Lumen Notes trials, third quarter",
                    Columns = ["Channel", "Onboarding", "Outcome"],
                    Unit = " trials",
                    TotalLabel = "all trials",
                    Nodes = TrialNodes,
                    Links = TrialQ3Links,
                };
                """,
                IsHero: true,
                Playground: BuildPlayground()),
            new ComponentDemoSection(
                "City budget (implicit nodes & formatter)",
                "Official CityBudget demo: omit Nodes entirely and supply only weighted Links — every endpoint automatically becomes a node named after its id, ordered by Sugiyama barycenter sweeps and 8-pass value-weighted relaxation, with custom ValueFormatter currency output.",
                _ => new SankeyFlow
                {
                    Label = "Harbor Falls city budget",
                    Title = "Harbor Falls city budget",
                    Description = "Revenue sources allocated across city departments and expenditure categories ($M)",
                    Columns = CityBudgetColumns,
                    TotalLabel = "the city budget",
                    PlotHeight = 320,
                    ValueFormatter = FormatMillions,
                    Nodes = null,
                    Links = CityBudgetLinks,
                },
                """
                new SankeyFlow
                {
                    Label = "Harbor Falls city budget",
                    Columns = ["Revenue", "Department", "Spent on"],
                    TotalLabel = "the city budget",
                    PlotHeight = 320,
                    ValueFormatter = millions => $"${millions:0.#}M",
                    Links = cityBudgetLinks,
                };
                """),
            new ComponentDemoSection(
                "Home energy (particles off & explicit columns)",
                "Official ParticlesOff demo: pin explicit column indices so cross-column flows (Rooftop solar → House) span smoothly over intermediate stages (Home battery), with drifting particles and the toggle switch disabled.",
                _ => new SankeyFlow
                {
                    Label = "Home energy on a clear day",
                    Title = "Home energy on a clear day",
                    Description = "IsParticlesEnabled = false · IsParticleToggleVisible = false · explicit Column pinning",
                    Unit = " kWh",
                    TotalLabel = "all energy",
                    PlotHeight = 260,
                    IsParticlesEnabled = false,
                    IsParticleToggleVisible = false,
                    Nodes = EnergyNodes,
                    Links = EnergyLinks,
                },
                """
                new SankeyFlow
                {
                    Label = "Home energy on a clear day",
                    Unit = " kWh",
                    TotalLabel = "all energy",
                    PlotHeight = 260,
                    IsParticlesEnabled = false,
                    IsParticleToggleVisible = false,
                    Nodes = energyNodes,
                    Links = energyLinks,
                };
                """),
            new ComponentDemoSection(
                "Empty state",
                "When no positive flows are provided, SankeyFlow renders a calm centered EmptyLabel and automatically hides the particle toggle switch.",
                _ => new SankeyFlow
                {
                    Label = "Pending cohort",
                    Title = "Pending cohort",
                    Description = "Empty dataset hides the particle toggle automatically",
                    PlotHeight = 200,
                    EmptyLabel = "No flows yet",
                    Nodes = [],
                    Links = [],
                },
                """
                new SankeyFlow
                {
                    Label = "Pending cohort",
                    PlotHeight = 200,
                    EmptyLabel = "No flows yet",
                    Links = [],
                };
                """),
        ],
        [
            new("Nodes", "IReadOnlyList<SankeyNode>?", "[]", "Stage nodes with stable Id, Label, optional explicit Column (null = longest-path auto-column), and optional Color."),
            new("Links", "IReadOnlyList<SankeyLink>?", "[]", "Directed weighted flows. Unknown endpoints become implicit nodes; duplicate pairs sum; non-positive values and self-loops are ignored."),
            new("Columns", "IReadOnlyList<string>?", "null", "Stage headers printed above each column (or above each row in upright layout below 420 px)."),
            new("Label", "string?", "null", "Accessible chart name for assistive technology (falls back to Title or \"Flow chart\")."),
            new("Unit", "string?", "null", "Suffix appended after formatted values, such as \" trials\", \" kWh\", or \"k\"."),
            new("TotalLabel", "string", "\"the total\"", "Names the whole in tooltip & accessible share readouts (e.g. \"42% of all trials\")."),
            new("ValueFormatter", "Func<double, string>?", "null", "Custom numeric formatter overriding grouped en-US numbers + Unit."),
            new("PlotHeight / Height", "double? / float", "340", "Plot height in logical pixels (upright layout grows automatically when rows need more space)."),
            new("IsParticlesEnabled / Particles", "bool? / bool", "true", "Enables drifting particles along ribbons. Reduced/Off motion never draws particles."),
            new("IsParticleToggleVisible / ShowParticleToggle", "bool? / bool", "true", "Displays the right-aligned particle switch beneath the plot (hidden in Reduced/Off motion or empty state)."),
            new("ParticleToggleLabel", "string", "\"Particles\"", "Accessible label text for the particle switch."),
            new("EmptyLabel", "string", "\"No flows yet\"", "Centered message shown when there are no positive flows."),
            new("NodeThickness / NodeGap / NodeRadius", "double", "12 / 14 / 3", "Geometry tokens controlling node bar width, vertical column gap, and corner radius."),
            new("OnNodeClick / ParticlesChanged", "Action<...>?", "null", "Callbacks raised when a node bar is clicked/activated or the particle switch toggles."),
        ],
        Guidance: "Use SankeyFlow to trace how a conserved quantity splits and merges across 2 to 5 ordered stages (acquisition funnels, budgets, energy flows). For two-way bilateral transfers inside a closed group use ChordDiagram; for nested part-to-whole hierarchies use SunburstChart.");

    private static ComponentPlaygroundSpec BuildPlayground() => new(
        "SankeyFlow",
        [
            new PlaygroundKnob("PlotHeight", PlaygroundKnobKind.Number, 340.0, Group: "Layout", Min: 220, Max: 440, Step: 20, IsInteger: true),
            new PlaygroundKnob("NodeThickness", PlaygroundKnobKind.Number, 12.0, Group: "Geometry", Min: 8, Max: 20, Step: 2, IsInteger: true),
            new PlaygroundKnob("NodeGap", PlaygroundKnobKind.Number, 14.0, Group: "Geometry", Min: 6, Max: 24, Step: 2, IsInteger: true),
            new PlaygroundKnob("ShowColumns", PlaygroundKnobKind.Switch, true, Group: "Appearance"),
            new PlaygroundKnob("IsParticlesEnabled", PlaygroundKnobKind.Switch, true, Group: "Motion"),
            new PlaygroundKnob("IsParticleToggleVisible", PlaygroundKnobKind.Switch, true, Group: "Motion"),
        ],
        (knobs, _) =>
        {
            double plotHeight = knobs.TryGetValue("PlotHeight", out var ph) ? Convert.ToDouble(ph, CultureInfo.InvariantCulture) : 340.0;
            double nodeThickness = knobs.TryGetValue("NodeThickness", out var nt) ? Convert.ToDouble(nt, CultureInfo.InvariantCulture) : 12.0;
            double nodeGap = knobs.TryGetValue("NodeGap", out var ng) ? Convert.ToDouble(ng, CultureInfo.InvariantCulture) : 14.0;
            bool showColumns = !knobs.TryGetValue("ShowColumns", out var sc) || Convert.ToBoolean(sc, CultureInfo.InvariantCulture);
            bool particles = !knobs.TryGetValue("IsParticlesEnabled", out var pe) || Convert.ToBoolean(pe, CultureInfo.InvariantCulture);
            bool showToggle = !knobs.TryGetValue("IsParticleToggleVisible", out var pt) || Convert.ToBoolean(pt, CultureInfo.InvariantCulture);

            return new TrialJourneyDemo
            {
                PlotHeight = plotHeight,
                NodeThickness = nodeThickness,
                NodeGap = nodeGap,
                ShowColumns = showColumns,
                ParticlesEnabled = particles,
                ParticleToggleVisible = showToggle,
            };
        },
        knobs =>
        {
            double plotHeight = knobs.TryGetValue("PlotHeight", out var ph) ? Convert.ToDouble(ph, CultureInfo.InvariantCulture) : 340.0;
            double nodeThickness = knobs.TryGetValue("NodeThickness", out var nt) ? Convert.ToDouble(nt, CultureInfo.InvariantCulture) : 12.0;
            double nodeGap = knobs.TryGetValue("NodeGap", out var ng) ? Convert.ToDouble(ng, CultureInfo.InvariantCulture) : 14.0;
            bool particles = !knobs.TryGetValue("IsParticlesEnabled", out var pe) || Convert.ToBoolean(pe, CultureInfo.InvariantCulture);
            bool showToggle = !knobs.TryGetValue("IsParticleToggleVisible", out var pt) || Convert.ToBoolean(pt, CultureInfo.InvariantCulture);
            return string.Create(
                CultureInfo.InvariantCulture,
                $"<SankeyFlow Label=\"Lumen Notes trials\" PlotHeight=\"{plotHeight:0}\" NodeThickness=\"{nodeThickness:0}\" NodeGap=\"{nodeGap:0}\" IsParticlesEnabled=\"{(particles ? "true" : "false")}\" IsParticleToggleVisible=\"{(showToggle ? "true" : "false")}\" />");
        },
        knobs =>
        {
            double plotHeight = knobs.TryGetValue("PlotHeight", out var ph) ? Convert.ToDouble(ph, CultureInfo.InvariantCulture) : 340.0;
            double nodeThickness = knobs.TryGetValue("NodeThickness", out var nt) ? Convert.ToDouble(nt, CultureInfo.InvariantCulture) : 12.0;
            double nodeGap = knobs.TryGetValue("NodeGap", out var ng) ? Convert.ToDouble(ng, CultureInfo.InvariantCulture) : 14.0;
            bool particles = !knobs.TryGetValue("IsParticlesEnabled", out var pe) || Convert.ToBoolean(pe, CultureInfo.InvariantCulture);
            bool showToggle = !knobs.TryGetValue("IsParticleToggleVisible", out var pt) || Convert.ToBoolean(pt, CultureInfo.InvariantCulture);
            return string.Create(
                CultureInfo.InvariantCulture,
                $$"""
                new SankeyFlow
                {
                    Label = "Lumen Notes trials, third quarter",
                    Columns = ["Channel", "Onboarding", "Outcome"],
                    Unit = " trials",
                    TotalLabel = "all trials",
                    PlotHeight = {{plotHeight:0}},
                    NodeThickness = {{nodeThickness:0}},
                    NodeGap = {{nodeGap:0}},
                    IsParticlesEnabled = {{(particles ? "true" : "false")}},
                    IsParticleToggleVisible = {{(showToggle ? "true" : "false")}},
                    Nodes = trialNodes,
                    Links = trialQ3Links,
                };
                """);
        });

    /// <summary>
    /// Interactive Trial Journey hero demo with Q2/Q3 spring morphing, node click status readout,
    /// and a Replay entrance button.
    /// </summary>
    public sealed partial class TrialJourneyDemo : Component
    {
        private readonly State<string> _quarter = new("q3");
        private readonly State<string> _status = new("Hover any node or ribbon to pour its proportional share upstream and downstream.");

        public double PlotHeight { get; set; } = 340.0;
        public double NodeThickness { get; set; } = 12.0;
        public double NodeGap { get; set; } = 14.0;
        public bool ShowColumns { get; set; } = true;
        public bool ParticlesEnabled { get; set; } = true;
        public bool ParticleToggleVisible { get; set; } = true;

        protected override Node Build()
        {
            string quarter = _quarter.Value;
            bool isQ3 = quarter == "q3";
            var links = isQ3 ? TrialQ3Links : TrialQ2Links;

            var toolbar = new Div
            {
                Class = "flex flex-wrap items-center justify-between gap-3",
                Children =
                [
                    new Div
                    {
                        Class = "flex flex-col gap-0.5",
                        Children =
                        [
                            new UIText("Lumen Notes trials") { Class = "text-sm font-semibold text-foreground" },
                            new UIText(isQ3 ? "3,200 trials · third quarter" : "2,950 trials · second quarter")
                            {
                                Class = "text-xs text-secondary tabular-nums",
                            },
                        ],
                    },
                    new SegmentedControl
                    {
                        Options = s_quarterOptions,
                        Value = quarter,
                        Size = ControlSize.Small,
                        OnValueChange = q =>
                        {
                            _quarter.Value = q;
                            _status.Value = q == "q3"
                                ? "Morphed to Q3 · Autumn (3,200 trials)."
                                : "Morphed to Q2 · Spring (2,950 trials).";
                        },
                    },
                ],
            };

            var chart = new SankeyFlow
            {
                Frameless = true,
                Label = isQ3 ? "Lumen Notes trials, third quarter" : "Lumen Notes trials, second quarter",
                Columns = ShowColumns ? TrialColumns : null,
                Unit = " trials",
                TotalLabel = "all trials",
                PlotHeight = PlotHeight,
                NodeThickness = NodeThickness,
                NodeGap = NodeGap,
                IsParticlesEnabled = ParticlesEnabled,
                IsParticleToggleVisible = ParticleToggleVisible,
                Nodes = TrialNodes,
                Links = links,
                OnNodeClick = node => _status.Value = $"Selected stage: {node.Label}",
                ParticlesChanged = e => _status.Value = e.IsEnabled ? "Flow particles enabled." : "Flow particles paused.",
            };

            return new Div
            {
                Class = "flex w-full flex-col gap-4 rounded-panel border border-border bg-surface p-5 shadow-resting",
                Children =
                [
                    toolbar,
                    chart,
                    new UIText(_status.Value) { Class = "text-xs text-muted" },
                ],
            };
        }
    }
}
