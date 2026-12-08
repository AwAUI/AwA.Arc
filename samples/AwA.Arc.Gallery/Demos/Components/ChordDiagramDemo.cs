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
/// Dedicated 1:1 ArcGallery showcase for <see cref="ChordDiagram"/>, porting the official
/// <c>Demos/AdvancedCharts/ChordDiagram/Preview.axaml</c> interactive quarter-morphing demo plus gradient ribbon,
/// regional trade, and empty-state examples, an interactive playground, and complete API reference.
/// </summary>
public static partial class ChordDiagramDemo
{
    public static readonly IReadOnlyList<ChordCategory> TeamCategories =
    [
        new("product", "Product"),
        new("engineering", "Engineering"),
        new("customer", "Customer"),
    ];

    public static readonly IReadOnlyList<ChordGroup> TeamGroups =
    [
        new("product", "Product", "product"),
        new("design", "Design", "product"),
        new("frontend", "Frontend", "engineering"),
        new("backend", "Backend", "engineering"),
        new("platform", "Platform", "engineering"),
        new("support", "Support", "customer"),
    ];

    public static readonly IReadOnlyList<IReadOnlyList<double>> Q1Handoffs =
    [
        [0, 42, 18, 22, 8, 12],
        [26, 0, 58, 10, 4, 6],
        [12, 34, 0, 38, 14, 10],
        [14, 6, 44, 0, 48, 16],
        [4, 2, 16, 36, 0, 8],
        [20, 8, 10, 14, 6, 0],
    ];

    public static readonly IReadOnlyList<IReadOnlyList<double>> Q2Handoffs =
    [
        [0, 24, 30, 28, 12, 34],
        [18, 0, 32, 12, 6, 14],
        [16, 18, 0, 52, 20, 22],
        [18, 8, 56, 0, 34, 30],
        [8, 4, 18, 26, 0, 18],
        [46, 16, 20, 38, 14, 0],
    ];

    private static readonly SegmentedOption[] s_quarterOptions =
    [
        new("q1", "Q1 · Redesign"),
        new("q2", "Q2 · Launch"),
    ];

    private static readonly ChordGroup[] s_serviceGroups =
    [
        new("gateway", "Gateway"),
        new("auth", "Auth"),
        new("billing", "Billing"),
        new("search", "Search"),
        new("notify", "Notify"),
    ];

    private static readonly IReadOnlyList<IReadOnlyList<double>> s_rpcMatrix =
    [
        [0, 48, 36, 54, 18],
        [14, 0, 22, 12, 28],
        [10, 18, 0, 8, 42],
        [22, 10, 6, 0, 14],
        [8, 16, 20, 9, 0],
    ];

    private static readonly ChordGroup[] s_regionGroups =
    [
        new("na", "N. America"),
        new("eu", "Europe"),
        new("ap", "Asia-Pacific"),
        new("sa", "S. America"),
    ];

    private static readonly IReadOnlyList<IReadOnlyList<double>> s_tradeMatrix =
    [
        [0, 46, 38, 19],
        [42, 0, 29, 11],
        [35, 24, 0, 8],
        [16, 9, 6, 0],
    ];

    private static string FormatHandoffs(double value)
        => string.Create(CultureInfo.InvariantCulture, $"{value:N0} handoffs");

    #pragma warning disable CA2255
    [ModuleInitializer]
    #pragma warning restore CA2255
    internal static void Register()
    {
        ComponentDemoRegistry.RegisterComponent("chord-diagram", BuildSpec);
    }

    public static ComponentPageSpec BuildSpec() => new(
        [
            new ComponentDemoSection(
                "Product team handoffs",
                "Official Arc preview: switch between Q1 · Redesign and Q2 · Launch to morph every outer arc and bilateral ribbon on a single spring, hover arcs or ribbons for a gliding in-ring tooltip, and click any arc, ribbon, or legend row to isolate a team.",
                _ => new ProductTeamHandoffsDemo(),
                """
                new ChordDiagram
                {
                    Label = "Product team handoffs",
                    RingSize = 340,
                    Categories =
                    [
                        new ChordCategory("product", "Product"),
                        new ChordCategory("engineering", "Engineering"),
                        new ChordCategory("customer", "Customer"),
                    ],
                    Groups =
                    [
                        new ChordGroup("product", "Product", "product"),
                        new ChordGroup("design", "Design", "product"),
                        new ChordGroup("frontend", "Frontend", "engineering"),
                        new ChordGroup("backend", "Backend", "engineering"),
                        new ChordGroup("platform", "Platform", "engineering"),
                        new ChordGroup("support", "Support", "customer"),
                    ],
                    Matrix = period == "q2" ? Q2Handoffs : Q1Handoffs,
                    ValueFormatter = v => $"{v:N0} handoffs",
                    ActiveGroupId = selectedTeamId,
                    ActiveGroupChanged = e => OnTeamIsolated(e),
                };
                """,
                IsHero: true,
                Playground: BuildPlayground()),
            new ComponentDemoSection(
                "Microservice RPC traffic (gradient ribbons)",
                "Enable ChordRibbonColorMode.Gradient to smoothly blend each bilateral ribbon from its source service hue to its target service hue, with wider arc padding to emphasize cluster separation.",
                _ => new ChordDiagram
                {
                    Title = "Cross-service RPC calls (k/min)",
                    Description = "RibbonColorMode = Gradient · PadAngle = 0.065 · click any service or ribbon to inspect flows",
                    RingSize = 320,
                    PadAngle = 0.065,
                    RibbonColorMode = ChordRibbonColorMode.Gradient,
                    ValueFormatter = v => string.Create(CultureInfo.InvariantCulture, $"{v:0}k/min"),
                    Groups = s_serviceGroups,
                    Matrix = s_rpcMatrix,
                },
                """
                new ChordDiagram
                {
                    Title = "Cross-service RPC calls (k/min)",
                    RingSize = 320,
                    PadAngle = 0.065,
                    RibbonColorMode = ChordRibbonColorMode.Gradient,
                    ValueFormatter = v => $"{v:0}k/min",
                    Groups = serviceGroups,
                    Matrix = rpcMatrix,
                };
                """),
            new ComponentDemoSection(
                "Regional trade & empty state",
                "Without categories, groups cycle through Series1..4 hues automatically. When every flow is zero, ChordDiagram renders a calm empty ring centered on EmptyLabel and hides the legend.",
                _ => new Div
                {
                    Class = "flex flex-wrap items-center justify-center gap-6",
                    Children =
                    [
                        new ChordDiagram
                        {
                            Title = "Regional trade ($B)",
                            Description = "PadAngle = 0.08 · bilateral merchandise volume",
                            RingSize = 270,
                            PadAngle = 0.08,
                            ValueFormatter = v => string.Create(CultureInfo.InvariantCulture, $"${v:0}B"),
                            Groups = s_regionGroups,
                            Matrix = s_tradeMatrix,
                        },
                        new ChordDiagram
                        {
                            Title = "Pending period",
                            Description = "Empty matrix collapses legend automatically",
                            RingSize = 240,
                            EmptyLabel = "No flows yet",
                            Groups = s_regionGroups,
                            Matrix = Array.Empty<IReadOnlyList<double>>(),
                        },
                    ],
                },
                """
                new ChordDiagram
                {
                    Title = "Pending period",
                    RingSize = 240,
                    EmptyLabel = "No flows yet",
                    Groups = regionGroups,
                    Matrix = [],
                };
                """),
        ],
        [
            new("Groups", "IReadOnlyList<ChordGroup>", "[]", "Groups arranged clockwise around the outer ring. Stable Ids preserve spring morphing across datasets."),
            new("Matrix", "IReadOnlyList<IReadOnlyList<double>>", "[]", "Square N×N matrix where Matrix[i][j] is directed flow from Groups[i] to Groups[j]. Diagonal is ignored."),
            new("Categories", "IReadOnlyList<ChordCategory>?", "null", "Optional categories mapping related groups to shared Series1..4 hues and rendering a category strip."),
            new("Label", "string?", "null", "Accessible chart name for assistive technology (falls back to Title or \"Chord diagram\")."),
            new("RingSize / Size", "double? / float", "340", "Ring diameter in logical pixels (clamped to [140, 640])."),
            new("ActiveGroupId", "string?", "null", "Controlled isolated group id; null clears isolation. Uncontrolled when omitted."),
            new("IsLegendVisible / ShowLegend", "bool? / bool", "true", "Shows the interactive group legend (with optional category strip) beside or below the ring."),
            new("ValueFormatter / FormatValue", "Func<double, string>?", "null", "Formats flows and totals in the gliding tooltip, legend rows, and accessible summary."),
            new("PadAngle", "double", "0.04", "Angular gap in radians between neighbouring outer group arcs."),
            new("RibbonColorMode", "ChordRibbonColorMode", "Dominant", "Dominant (official Arc sender hue) or Gradient (smooth source-to-target linear gradient)."),
            new("ArcThickness", "double", "14", "Radial thickness of each outer group arc in logical pixels."),
            new("ArcCornerRadius", "double", "3", "Corner fillet radius of each outer group arc in logical pixels."),
            new("RibbonInset", "double", "3", "Radial gap between the inner edge of the outer ring and the chord ribbons."),
            new("EmptyLabel", "string", "\"No flows yet\"", "Message centered inside the muted ring when every flow is zero."),
            new("ActiveGroupChanged / OnActiveGroupChanged", "Action<...>?", "null", "Raised when a group is isolated or cleared via Arc, Ribbon, Legend, Keyboard, or Code."),
        ],
        Guidance: "Use ChordDiagram to map mutual, two-way flows inside a closed set of 4 to 12 groups (team handoffs, microservice RPC traffic, regional trade, account switching). For one-way progression across stages use SankeyFlow; for nested hierarchies use SunburstChart.");

    private static ComponentPlaygroundSpec BuildPlayground() => new(
        "ChordDiagram",
        [
            new PlaygroundKnob("RingSize", PlaygroundKnobKind.Number, 340.0, Group: "Layout", Min: 220, Max: 440, Step: 20, IsInteger: true),
            new PlaygroundKnob("PadAngle", PlaygroundKnobKind.Number, 0.04, Group: "Layout", Min: 0.0, Max: 0.12, Step: 0.01),
            new PlaygroundKnob(
                "RibbonColorMode",
                PlaygroundKnobKind.Choice,
                "Dominant",
                Group: "Appearance",
                Choices: [new("Dominant", "Dominant"), new("Gradient", "Gradient")]),
            new PlaygroundKnob("IsLegendVisible", PlaygroundKnobKind.Switch, true, Group: "Layout"),
            new PlaygroundKnob("ShowCategories", PlaygroundKnobKind.Switch, true, Group: "Appearance"),
        ],
        (knobs, _) =>
        {
            double ringSize = knobs.TryGetValue("RingSize", out var rs) ? Convert.ToDouble(rs, CultureInfo.InvariantCulture) : 340.0;
            double padAngle = knobs.TryGetValue("PadAngle", out var pa) ? Convert.ToDouble(pa, CultureInfo.InvariantCulture) : 0.04;
            string modeStr = knobs.TryGetValue("RibbonColorMode", out var rm) ? Convert.ToString(rm, CultureInfo.InvariantCulture) ?? "Dominant" : "Dominant";
            bool showLegend = !knobs.TryGetValue("IsLegendVisible", out var sl) || Convert.ToBoolean(sl, CultureInfo.InvariantCulture);
            bool showCategories = !knobs.TryGetValue("ShowCategories", out var sc) || Convert.ToBoolean(sc, CultureInfo.InvariantCulture);

            return new ProductTeamHandoffsDemo
            {
                RingSize = ringSize,
                PadAngle = padAngle,
                RibbonColorMode = string.Equals(modeStr, "Gradient", StringComparison.Ordinal)
                    ? ChordRibbonColorMode.Gradient
                    : ChordRibbonColorMode.Dominant,
                IsLegendVisible = showLegend,
                ShowCategories = showCategories,
            };
        },
        knobs =>
        {
            double ringSize = knobs.TryGetValue("RingSize", out var rs) ? Convert.ToDouble(rs, CultureInfo.InvariantCulture) : 340.0;
            double padAngle = knobs.TryGetValue("PadAngle", out var pa) ? Convert.ToDouble(pa, CultureInfo.InvariantCulture) : 0.04;
            string modeStr = knobs.TryGetValue("RibbonColorMode", out var rm) ? Convert.ToString(rm, CultureInfo.InvariantCulture) ?? "Dominant" : "Dominant";
            bool showLegend = !knobs.TryGetValue("IsLegendVisible", out var sl) || Convert.ToBoolean(sl, CultureInfo.InvariantCulture);
            return string.Create(
                CultureInfo.InvariantCulture,
                $"<ChordDiagram Label=\"Product team handoffs\" RingSize=\"{ringSize:0}\" PadAngle=\"{padAngle:0.00}\" RibbonColorMode=\"{modeStr}\" IsLegendVisible=\"{(showLegend ? "true" : "false")}\" />");
        },
        knobs =>
        {
            double ringSize = knobs.TryGetValue("RingSize", out var rs) ? Convert.ToDouble(rs, CultureInfo.InvariantCulture) : 340.0;
            double padAngle = knobs.TryGetValue("PadAngle", out var pa) ? Convert.ToDouble(pa, CultureInfo.InvariantCulture) : 0.04;
            string modeStr = knobs.TryGetValue("RibbonColorMode", out var rm) ? Convert.ToString(rm, CultureInfo.InvariantCulture) ?? "Dominant" : "Dominant";
            bool showLegend = !knobs.TryGetValue("IsLegendVisible", out var sl) || Convert.ToBoolean(sl, CultureInfo.InvariantCulture);
            return string.Create(
                CultureInfo.InvariantCulture,
                $$"""
                new ChordDiagram
                {
                    Label = "Product team handoffs",
                    RingSize = {{ringSize:0}},
                    PadAngle = {{padAngle:0.00}},
                    RibbonColorMode = ChordRibbonColorMode.{{modeStr}},
                    IsLegendVisible = {{(showLegend ? "true" : "false")}},
                    Categories = teamCategories,
                    Groups = teamGroups,
                    Matrix = q1Handoffs,
                    ValueFormatter = v => $"{v:N0} handoffs",
                };
                """);
        });

    /// <summary>
    /// 1:1 port of official <c>ArcGallery/Demos/AdvancedCharts/ChordDiagram/Preview.axaml</c>:
    /// Q1 · Redesign vs Q2 · Launch quarter switcher, Clear isolation ghost button, categorized 6-team ring, and status line.
    /// </summary>
    public sealed partial class ProductTeamHandoffsDemo : Component
    {
        private readonly State<string> _period = new("q1");
        private readonly State<string?> _activeGroupId = new((string?)null);
        private readonly State<string> _status = new("Switch quarters to morph handoffs, or click an arc, ribbon, or legend row to isolate a team.");

        public double RingSize { get; set; } = 340.0;
        public double PadAngle { get; set; } = 0.04;
        public ChordRibbonColorMode RibbonColorMode { get; set; } = ChordRibbonColorMode.Dominant;
        public bool IsLegendVisible { get; set; } = true;
        public bool ShowCategories { get; set; } = true;

        private static readonly ChordGroup[] s_uncategorizedTeamGroups =
        [
            new("product", "Product"),
            new("design", "Design"),
            new("frontend", "Frontend"),
            new("backend", "Backend"),
            new("platform", "Platform"),
            new("support", "Support"),
        ];

        protected override Node Build()
        {
            string period = _period.Value;
            string? activeId = _activeGroupId.Value;

            return new Div
            {
                Class = "flex w-full max-w-[720px] flex-col items-center gap-4 rounded-panel border border-border bg-surface p-5 shadow-resting",
                Children =
                [
                    new Div
                    {
                        Class = "flex flex-wrap items-center justify-center gap-3",
                        Children =
                        [
                            new SegmentedControl
                            {
                                Options = s_quarterOptions,
                                Value = period,
                                ValueChanged = v => _period.Value = v,
                            },
                            new ArcButton
                            {
                                Variant = ButtonVariant.Ghost,
                                Size = ControlSize.Small,
                                Disabled = activeId is null,
                                Children = [new UIText("Clear isolation")],
                                OnClick = _ =>
                                {
                                    _activeGroupId.Value = null;
                                    _status.Value = "Switch quarters to morph handoffs, or click an arc, ribbon, or legend row to isolate a team.";
                                },
                            },
                        ],
                    },
                    new ChordDiagram
                    {
                        Label = "Product team handoffs",
                        RingSize = RingSize,
                        PadAngle = PadAngle,
                        RibbonColorMode = RibbonColorMode,
                        IsLegendVisible = IsLegendVisible,
                        Frameless = true,
                        ValueFormatter = FormatHandoffs,
                        Categories = ShowCategories ? TeamCategories : null,
                        Groups = ShowCategories ? TeamGroups : s_uncategorizedTeamGroups,
                        Matrix = period == "q2" ? Q2Handoffs : Q1Handoffs,
                        ActiveGroupId = activeId,
                        ActiveGroupChanged = e =>
                        {
                            _activeGroupId.Value = e.GroupId;
                            _status.Value = e.Group is { } group
                                ? $"Isolated {group.Label} (via {e.ChangeSource}). Click again or press Escape to show all flows."
                                : "Switch quarters to morph handoffs, or click an arc, ribbon, or legend row to isolate a team.";
                        },
                    },
                    new UIText(_status.Value)
                    {
                        Class = "text-center text-xs text-muted",
                    },
                ],
            };
        }
    }
}
