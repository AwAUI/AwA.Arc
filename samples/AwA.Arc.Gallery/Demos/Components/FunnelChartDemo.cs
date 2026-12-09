using System;
using System.Collections.Generic;
using System.Globalization;
using System.Runtime.CompilerServices;
using AwA.Arc.AdvancedCharts;
using AwA.Arc.Gallery.Catalog;
using AwAUI;
using AwAUI.UI;

namespace AwA.Arc.Gallery.Demos.Components;

/// <summary>
/// Dedicated 1:1 ArcGallery showcase for <see cref="FunnelChart"/>, registered via
/// <see cref="ComponentDemoRegistry.RegisterComponent"/> to take precedence over the fallback in <c>DemosPro</c>.
/// Reproduces all three official <c>ArcGallery</c> FunnelChart demos (<c>SignupFunnel.axaml</c>,
/// <c>SingleSeries.axaml</c>, <c>Vertical.axaml</c>) plus an interactive Playground.
/// </summary>
public static partial class FunnelChartDemo
{
    public static readonly FunnelSegment[] SignupSegments =
    [
        new("search", "Search"),
        new("ads", "Ads"),
        new("friends", "Friends"),
    ];

    public static readonly FunnelStage[] SignupStages =
    [
        new("landing", "Opened the landing page", 5200, 3100, 1540),
        new("account", "Created an account", 3120, 1420, 1110),
        new("verified", "Verified their email", 1690, 640, 790),
        new("notebook", "Wrote a first note", 860, 260, 520),
        new("invite", "Invited a teammate", 410, 96, 332),
    ];

    public static readonly FunnelStage[] HelpChatStages =
    [
        new("opened", "Opened the chat", 4200),
        new("asked", "Asked a question", 2980),
        new("agent", "Reached an agent", 1640),
        new("solved", "Problem solved", 1210),
        new("rated", "Left a rating", 380),
    ];

    public static readonly FunnelStage[] PotteryCourseStages =
    [
        new("enrolled", "Enrolled", 1280),
        new("first", "Finished the first lesson", 1010),
        new("midway", "Fired a first bowl", 640),
        new("final", "Handed in the final piece", 430),
        new("certificate", "Collected the certificate", 355),
    ];

    private static readonly SegmentedOption[] s_viewOptions =
    [
        new("total", "Total"),
        new("split", "Split"),
        new("search", "Search"),
        new("ads", "Ads"),
        new("friends", "Friends"),
    ];

    private static readonly PlaygroundChoice[] s_viewChoices =
    [
        new("total", "Total"),
        new("split", "Split"),
        new("search", "Search"),
        new("ads", "Ads"),
        new("friends", "Friends"),
    ];

    private static readonly PlaygroundChoice[] s_orientationChoices =
    [
        new("Auto", "Auto"),
        new("Horizontal", "Horizontal"),
        new("Vertical", "Vertical"),
    ];

    #pragma warning disable CA2255
    [ModuleInitializer]
    #pragma warning restore CA2255
    internal static void Register()
    {
        ComponentDemoRegistry.RegisterComponent("funnel-chart", BuildSpec);
    }

    public static ComponentPageSpec BuildSpec() => new(
        [
            new ComponentDemoSection(
                "Signup funnel",
                "Switch between Total, Split, and individual acquisition channels (Search, Ads, Friends) to morph the tapered band on physical springs while numbers roll and dots exit at each step's real drop-off rate. Hover or use arrow keys to inspect every stage.",
                _ => new SignupFunnelShowcase(),
                """
                using AwA.Arc;
                using AwA.Arc.AdvancedCharts;

                new FunnelChart
                {
                    Label = "Quillpad signups this quarter",
                    View = view,
                    Segments =
                    [
                        new FunnelSegment("search", "Search"),
                        new FunnelSegment("ads", "Ads"),
                        new FunnelSegment("friends", "Friends"),
                    ],
                    Stages =
                    [
                        new FunnelStage("landing", "Opened the landing page", 5200, 3100, 1540),
                        new FunnelStage("account", "Created an account", 3120, 1420, 1110),
                        new FunnelStage("verified", "Verified their email", 1690, 640, 790),
                        new FunnelStage("notebook", "Wrote a first note", 860, 260, 520),
                        new FunnelStage("invite", "Invited a teammate", 410, 96, 332),
                    ],
                };
                """,
                IsHero: true,
                Playground: BuildPlayground()),
            new ComponentDemoSection(
                "Single series",
                "A single-series funnel with a unit suffix (\"chats\") and a more compact 160 px band height.",
                _ => new Div
                {
                    Class = "w-full rounded-panel border border-border bg-surface p-6",
                    Children =
                    [
                        new FunnelChart
                        {
                            Label = "Help chat outcomes in June",
                            Unit = "chats",
                            BandHeight = 160f,
                            Stages = HelpChatStages,
                        },
                    ],
                },
                """
                new FunnelChart
                {
                    Label = "Help chat outcomes in June",
                    Unit = "chats",
                    BandHeight = 160f,
                    Stages =
                    [
                        new FunnelStage("opened", "Opened the chat", 4200),
                        new FunnelStage("asked", "Asked a question", 2980),
                        new FunnelStage("agent", "Reached an agent", 1640),
                        new FunnelStage("solved", "Problem solved", 1210),
                        new FunnelStage("rated", "Left a rating", 380),
                    ],
                };
                """),
            new ComponentDemoSection(
                "Vertical orientation",
                "Runs top to bottom with stage labels, counts, retention percentages, and drop-off readouts aligned beside each band row. Auto orientation switches to this layout automatically below 420 px.",
                _ => new Div
                {
                    Class = "flex w-full justify-center rounded-panel border border-border bg-surface p-6",
                    Children =
                    [
                        new FunnelChart
                        {
                            Label = "Pottery course completion",
                            Orientation = FunnelOrientation.Vertical,
                            IsFlowEnabled = false,
                            Width = 440f,
                            Stages = PotteryCourseStages,
                        },
                    ],
                },
                """
                new FunnelChart
                {
                    Label = "Pottery course completion",
                    Orientation = FunnelOrientation.Vertical,
                    IsFlowEnabled = false,
                    Width = 440f,
                    Stages =
                    [
                        new FunnelStage("enrolled", "Enrolled", 1280),
                        new FunnelStage("first", "Finished the first lesson", 1010),
                        new FunnelStage("midway", "Fired a first bowl", 640),
                        new FunnelStage("final", "Handed in the final piece", 430),
                        new FunnelStage("certificate", "Collected the certificate", 355),
                    ],
                };
                """),
        ],
        [
            new("Stages", "IReadOnlyList<FunnelStage>", "[]", "Ordered steps from first to last, each with a stable Key/Id, Label, Value, and optional per-segment Values or SegmentValues."),
            new("Segments", "IReadOnlyList<FunnelSegment>?", "null", "Optional audience parts (e.g. Search, Ads, Friends) that can be split into gapped bands or isolated."),
            new("View", "string?", "\"total\"", "\"total\", \"split\" for gapped segment bands, or a segment key to isolate and rescale that segment."),
            new("IsFlowEnabled / Flow", "bool", "true", "Streams proportional dots through the band that exit at each step with its real drop-off rate. Automatically off under reduced motion."),
            new("Orientation", "FunnelOrientation", "Auto", "Auto (vertical below 420 px), Horizontal (labels above band), or Vertical (labels beside band)."),
            new("BandHeight / Height", "float", "200", "Thickness of the band at the first step when running horizontally."),
            new("Unit", "string?", "null", "Optional unit appended after formatted counts (e.g. \"chats\" or \"sessions\")."),
            new("ValueFormatter", "Func<double, string>?", "null", "Optional custom count formatter overriding grouped en-US formatting."),
            new("ActiveIndex", "int?", "null", "Controlled active step index, or null for uncontrolled hover and keyboard scrubbing."),
            new("Label", "string?", "null", "Accessible chart name describing what the funnel measures."),
            new("EmptyLabel", "string", "\"No data\"", "Message displayed when there are no stages or the first stage count is zero."),
            new("SplitGap", "float", "6", "Pixel gap separating adjacent segment bands in split view."),
            new("VerticalRowHeight", "float", "100", "Height of each step row in vertical orientation."),
            new("AnimateReveal", "bool", "false", "When true, swells the band out of its centerline on initial mount (0.9 s physical spring)."),
            new("OnActiveIndexChanged / ActiveIndexChanged", "Action / Event", "null", "Raised whenever the active step changes with count, step-to-step retention, and cumulative retention."),
            new("OnStageClick", "Action<FunnelStage>?", "null", "Invoked when a stage is clicked or activated via Enter/Space."),
        ],
        Guidance: "Use FunnelChart to show sequential conversion drop-off from start to finish — such as signup flows, checkout steps, or support outcomes. Keep 3 to 6 ordered steps with stable Keys, add Segments when comparing channels or devices, and let Orientation.Auto switch cleanly to vertical on narrow viewports.");

    private static ComponentPlaygroundSpec BuildPlayground() => new(
        "FunnelChart",
        [
            new PlaygroundKnob("View", PlaygroundKnobKind.Choice, "total", Group: "Data", Choices: s_viewChoices),
            new PlaygroundKnob("Orientation", PlaygroundKnobKind.Choice, "Auto", Group: "Layout", Choices: s_orientationChoices),
            new PlaygroundKnob("IsFlowEnabled", PlaygroundKnobKind.Switch, true, Group: "Motion"),
            new PlaygroundKnob("BandHeight", PlaygroundKnobKind.Number, 200.0, Group: "Layout", Min: 120.0, Max: 260.0, Step: 20.0),
        ],
        (knobs, _) =>
        {
            string view = knobs.TryGetValue("View", out var vv) ? Convert.ToString(vv, CultureInfo.InvariantCulture) ?? "total" : "total";
            string orientStr = knobs.TryGetValue("Orientation", out var ov) ? Convert.ToString(ov, CultureInfo.InvariantCulture) ?? "Auto" : "Auto";
            var orientation = orientStr switch
            {
                "Horizontal" => FunnelOrientation.Horizontal,
                "Vertical" => FunnelOrientation.Vertical,
                _ => FunnelOrientation.Auto,
            };
            bool flow = !knobs.TryGetValue("IsFlowEnabled", out var fv) || Convert.ToBoolean(fv, CultureInfo.InvariantCulture);
            float bandH = knobs.TryGetValue("BandHeight", out var bv) ? Convert.ToSingle(bv, CultureInfo.InvariantCulture) : 200f;

            return new Div
            {
                Class = "w-full rounded-panel border border-border bg-surface p-6",
                Children =
                [
                    new FunnelChart
                    {
                        Label = "Quillpad signups this quarter",
                        View = view,
                        Orientation = orientation,
                        IsFlowEnabled = flow,
                        BandHeight = bandH,
                        Segments = SignupSegments,
                        Stages = SignupStages,
                    },
                ],
            };
        },
        knobs =>
        {
            string view = knobs.TryGetValue("View", out var vv) ? Convert.ToString(vv, CultureInfo.InvariantCulture) ?? "total" : "total";
            string orientStr = knobs.TryGetValue("Orientation", out var ov) ? Convert.ToString(ov, CultureInfo.InvariantCulture) ?? "Auto" : "Auto";
            bool flow = !knobs.TryGetValue("IsFlowEnabled", out var fv) || Convert.ToBoolean(fv, CultureInfo.InvariantCulture);
            float bandH = knobs.TryGetValue("BandHeight", out var bv) ? Convert.ToSingle(bv, CultureInfo.InvariantCulture) : 200f;
            return FormattableString.Invariant(
                $"<FunnelChart Label=\"Quillpad signups this quarter\" View=\"{view}\" Orientation=\"FunnelOrientation.{orientStr}\" IsFlowEnabled=\"{(flow ? "true" : "false")}\" BandHeight=\"{bandH:0}\" Segments=\"@_segments\" Stages=\"@_stages\" />");
        },
        knobs =>
        {
            string view = knobs.TryGetValue("View", out var vv) ? Convert.ToString(vv, CultureInfo.InvariantCulture) ?? "total" : "total";
            string orientStr = knobs.TryGetValue("Orientation", out var ov) ? Convert.ToString(ov, CultureInfo.InvariantCulture) ?? "Auto" : "Auto";
            bool flow = !knobs.TryGetValue("IsFlowEnabled", out var fv) || Convert.ToBoolean(fv, CultureInfo.InvariantCulture);
            float bandH = knobs.TryGetValue("BandHeight", out var bv) ? Convert.ToSingle(bv, CultureInfo.InvariantCulture) : 200f;
            return $$"""
                new FunnelChart
                {
                    Label = "Quillpad signups this quarter",
                    View = "{{view}}",
                    Orientation = FunnelOrientation.{{orientStr}},
                    IsFlowEnabled = {{(flow ? "true" : "false")}},
                    BandHeight = {{bandH.ToString("0", CultureInfo.InvariantCulture)}}f,
                    Segments = FunnelChartDemo.SignupSegments,
                    Stages = FunnelChartDemo.SignupStages,
                };
                """;
        });

    /// <summary>Official ArcGallery <c>SignupFunnel.axaml</c> interactive showcase with view SegmentedControl.</summary>
    public sealed partial class SignupFunnelShowcase : Component
    {
        private readonly State<string> _view = new("total");

        public string InitialView
        {
            get => _view.Peek();
            set => _view.Value = value;
        }

        public bool? FlowOverride { get; set; }

        protected override Node Build()
        {
            string view = _view.Value;
            return new Div
            {
                Class = "flex w-full flex-col gap-4 rounded-panel border border-border bg-surface p-6",
                Children =
                [
                    new Div
                    {
                        Class = "flex w-full justify-center",
                        Children =
                        [
                            new SegmentedControl
                            {
                                Options = s_viewOptions,
                                Value = view,
                                OnValueChange = v => _view.Value = string.IsNullOrEmpty(v) ? "total" : v,
                            },
                        ],
                    },
                    new FunnelChart
                    {
                        Label = "Quillpad signups this quarter",
                        View = view,
                        IsFlowEnabled = FlowOverride ?? true,
                        Segments = SignupSegments,
                        Stages = SignupStages,
                    },
                ],
            };
        }
    }
}
