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
/// Dedicated 1:1 ArcGallery showcase for <see cref="DonutChart"/> and <see cref="DonutChartLegend"/>,
/// featuring the official TKCode.Arc "Visits by source" dataset (with automatic "Other" grouping),
/// dataset morph switching, Toggle vs Select legend actions, compact ring-only indicator, empty state,
/// and interactive Playground.
/// </summary>
public static partial class DonutChartDemo
{
    public static readonly ChartDatum[] VisitsBySource =
    [
        new("Search", 50),
        new("Direct", 30),
        new("Social", 14),
        new("Email", 3),
        new("Podcasts", 2),
        new("Print", 1),
    ];

    public static readonly ChartDatum[] MonthlyTraffic =
    [
        new("Search", 4820),
        new("Direct", 2960),
        new("Social", 1840),
        new("Referral", 1210),
        new("Email", 260),
        new("Podcasts", 140),
    ];

    public static readonly ChartDatum[] TeamSeats =
    [
        new("Engineering", 420),
        new("Design", 185),
        new("Product", 140),
        new("Operations", 95),
        new("Support", 48),
    ];

    public static readonly ChartDatum[] StorageBreakdown =
    [
        new("Media Assets", 540),
        new("Vector Builds", 230),
        new("Snapshots", 160),
        new("Logs", 70),
    ];

    #pragma warning disable CA2255
    [ModuleInitializer]
    #pragma warning restore CA2255
    internal static void Register()
    {
        ComponentDemoRegistry.RegisterComponent("donut-chart", BuildSpec);
    }

    public static ComponentPageSpec BuildSpec()
    {
        var playground = new ComponentPlaygroundSpec(
            "DonutChart",
            [
                new PlaygroundKnob(
                    "Dataset",
                    PlaygroundKnobKind.Choice,
                    "Visits",
                    Group: "Data",
                    Choices:
                    [
                        new("Visits", "Visits"),
                        new("Traffic", "Traffic"),
                        new("Teams", "Teams"),
                        new("Storage", "Storage"),
                    ]),
                new PlaygroundKnob(
                    "LegendAction",
                    PlaygroundKnobKind.Choice,
                    "Toggle",
                    Group: "Interaction",
                    Choices:
                    [
                        new("Toggle", "Toggle"),
                        new("Select", "Select"),
                    ]),
                new PlaygroundKnob("Size", PlaygroundKnobKind.Number, 208, Group: "Ring", Min: 140, Max: 248, Step: 8, IsInteger: true),
                new PlaygroundKnob("Thickness", PlaygroundKnobKind.Number, 24, Group: "Ring", Min: 10, Max: 36, Step: 2, IsInteger: true),
                new PlaygroundKnob("ShowLegend", PlaygroundKnobKind.Switch, true, Group: "Ring"),
            ],
            (values, _) =>
            {
                string dataset = KnobString(values, "Dataset", "Visits");
                string actionName = KnobString(values, "LegendAction", "Toggle");
                int size = KnobInt(values, "Size", 208);
                int thickness = KnobInt(values, "Thickness", 24);
                bool showLegend = KnobBool(values, "ShowLegend", true);

                var (data, label, unit) = ResolveDataset(dataset);
                var action = actionName == "Select" ? DonutLegendAction.Select : DonutLegendAction.Toggle;

                return new DonutChart
                {
                    Label = label,
                    TotalLabel = "Total",
                    Unit = unit,
                    Data = data,
                    Size = size,
                    Thickness = thickness,
                    LegendAction = action,
                    ShowLegend = showLegend,
                };
            },
            values =>
            {
                string dataset = KnobString(values, "Dataset", "Visits");
                string actionName = KnobString(values, "LegendAction", "Toggle");
                int size = KnobInt(values, "Size", 208);
                int thickness = KnobInt(values, "Thickness", 24);
                bool showLegend = KnobBool(values, "ShowLegend", true);
                var (_, label, unit) = ResolveDataset(dataset);

                return string.Format(
                    CultureInfo.InvariantCulture,
                    """
                    @using AwA.Arc

                    <DonutChart Label="{0}"
                                TotalLabel="Total"
                                Unit="{1}"
                                Data="@_segments"
                                Size="{2}"
                                Thickness="{3}"
                                LegendAction="DonutLegendAction.{4}"
                                ShowLegend="{5}" />
                    """,
                    label,
                    unit,
                    size,
                    thickness,
                    actionName,
                    showLegend ? "true" : "false");
            },
            values =>
            {
                string dataset = KnobString(values, "Dataset", "Visits");
                string actionName = KnobString(values, "LegendAction", "Toggle");
                int size = KnobInt(values, "Size", 208);
                int thickness = KnobInt(values, "Thickness", 24);
                bool showLegend = KnobBool(values, "ShowLegend", true);
                var (_, label, unit) = ResolveDataset(dataset);

                return string.Format(
                    CultureInfo.InvariantCulture,
                    """
                    new DonutChart
                    {{
                        Label = "{0}",
                        TotalLabel = "Total",
                        Unit = "{1}",
                        Data =
                        [
                            new("Search", 50),
                            new("Direct", 30),
                            new("Social", 14),
                            new("Email", 3),
                            new("Podcasts", 2),
                            new("Print", 1),
                        ],
                        Size = {2}f,
                        Thickness = {3}f,
                        LegendAction = DonutLegendAction.{4},
                        ShowLegend = {5},
                    }};
                    """,
                    label,
                    unit,
                    size,
                    thickness,
                    actionName,
                    showLegend ? "true" : "false");
            });

        return new ComponentPageSpec(
            [
                new ComponentDemoSection(
                    "Visits by source",
                    "Segmented ring with parallel 3px gaps, rounded fillets, staggered sweep entrance, radial pop-out (+4px lift & +2px growth) with sibling dimming, automatic \"Other\" grouping of small parts, rolling-drum center readout, and synchronized toggle legend.",
                    _ => new InteractiveDonutHeroDemo(),
                    """
                    new DonutChart
                    {
                        Label = "Visits by source",
                        TotalLabel = "Total",
                        Unit = "visits",
                        Data =
                        [
                            new("Search", 50),
                            new("Direct", 30),
                            new("Social", 14),
                            new("Email", 3),
                            new("Podcasts", 2),
                            new("Print", 1),
                        ],
                    };
                    """,
                    IsHero: true,
                    AwauiCode: """
                    @using AwA.Arc

                    <DonutChart Label="Visits by source"
                                TotalLabel="Total"
                                Unit="visits"
                                Data="@_sources" />
                    """,
                    Playground: playground),
                new ComponentDemoSection(
                    "Select mode (pinned slice)",
                    "Set LegendAction to Select so clicking a legend row or ring segment pins ActiveKey while hovering other rows previews them smoothly without clearing the pin.",
                    _ => new DonutChart
                    {
                        Label = "Team allocation",
                        TotalLabel = "Seats",
                        Unit = "seats",
                        Data = TeamSeats,
                        LegendAction = DonutLegendAction.Select,
                        ActiveKey = "Design",
                    },
                    """
                    new DonutChart
                    {
                        Label = "Team allocation",
                        TotalLabel = "Seats",
                        Unit = "seats",
                        Data = DonutChartDemo.TeamSeats,
                        LegendAction = DonutLegendAction.Select,
                        ActiveKey = "Design",
                    };
                    """,
                    AwauiCode: """
                    @using AwA.Arc

                    <DonutChart Label="Team allocation"
                                TotalLabel="Seats"
                                Unit="seats"
                                LegendAction="DonutLegendAction.Select"
                                ActiveKey="Design"
                                Data="@_teams" />
                    """),
                new ComponentDemoSection(
                    "Ring only",
                    "Hide the legend and override CenterValue / CenterLabel for compact quota gauges; the ring remains directly keyboard-navigable with arrow keys, Enter, and Escape.",
                    _ => new DonutChart
                    {
                        Label = "Storage quota",
                        Size = 156f,
                        Thickness = 16f,
                        CenterValue = "84%",
                        CenterLabel = "Allocated",
                        ShowLegend = false,
                        Data =
                        [
                            new("Used", 84),
                            new("Free", 16),
                        ],
                    },
                    """
                    new DonutChart
                    {
                        Label = "Storage quota",
                        Size = 156f,
                        Thickness = 16f,
                        CenterValue = "84%",
                        CenterLabel = "Allocated",
                        ShowLegend = false,
                        Data = [new("Used", 84), new("Free", 16)],
                    };
                    """,
                    AwauiCode: """
                    @using AwA.Arc

                    <DonutChart Label="Storage quota"
                                Size="156"
                                Thickness="16"
                                CenterValue="84%"
                                CenterLabel="Allocated"
                                ShowLegend="false"
                                Data="@_quota" />
                    """),
                new ComponentDemoSection(
                    "Empty state",
                    "When no positive values are present, DonutChart displays a calm muted track ring with the customizable EmptyLabel centered inside.",
                    _ => new DonutChart
                    {
                        Label = "Spend",
                        EmptyLabel = "No data yet",
                        Size = 176f,
                        Data = Array.Empty<ChartDatum>(),
                    },
                    """
                    new DonutChart
                    {
                        Label = "Spend",
                        EmptyLabel = "No data yet",
                        Data = Array.Empty<ChartDatum>(),
                    };
                    """),
            ],
            [
                new("Data", "IReadOnlyList<ChartDatum>", "Empty", "Ring segments with labels, numeric values, and optional color overrides."),
                new("Size / Diameter", "float / double", "208", "Outer square diameter in logical pixels."),
                new("Thickness / RingThickness", "float / double", "24", "Ring band thickness in logical pixels."),
                new("TotalLabel / CenterLabel", "string", "\"Total\"", "Center label displayed above the total at rest."),
                new("CenterValue", "string?", "null", "Optional override for the centered figure when no segment is active."),
                new("Unit", "string?", "null", "Unit word shown beneath the resting total and in screen-reader announcements."),
                new("GroupBelow", "double", "0.04", "Segments below this share fold into \"Other\" when at least two qualify."),
                new("MaxSegments", "int", "6", "Maximum number of drawn segments, counting \"Other\"."),
                new("OtherLabel", "string", "\"Other\"", "Label for the grouped small-parts segment."),
                new("ActiveKey", "string?", "null", "Controlled/initial pinned segment key."),
                new("HiddenKeys", "IReadOnlyList<string>?", "null", "Controlled/initial hidden segment keys."),
                new("LegendAction", "DonutLegendAction", "Toggle", "Clicking a legend row toggles visibility (Toggle) or pins selection (Select)."),
                new("ShowLegend", "bool", "true", "Displays the synchronized interactive DonutChartLegend."),
                new("ValueFormatter", "Func<double, string>?", "null", "Custom formatter for center and legend values (defaults to en-US grouped)."),
                new("AnimateOnMount", "bool", "true", "Plays the staggered spring sweep entrance animation on mount under Full motion."),
            ],
            Guidance: "Use DonutChart for 2–6 parts of a single whole where share comparisons and interactive slice filtering matter. Small parts below GroupBelow automatically fold into Other when two or more qualify.");
    }

    private static (ChartDatum[] Data, string Label, string Unit) ResolveDataset(string key) => key switch
    {
        "Traffic" => (MonthlyTraffic, "Monthly traffic", "visits"),
        "Teams" => (TeamSeats, "Team seats", "seats"),
        "Storage" => (StorageBreakdown, "Storage usage", "GB"),
        _ => (VisitsBySource, "Visits by source", "visits"),
    };

    private static string KnobString(IReadOnlyDictionary<string, object> values, string name, string fallback)
        => values.TryGetValue(name, out var v) && v is string s ? s : fallback;

    private static int KnobInt(IReadOnlyDictionary<string, object> values, string name, int fallback)
        => values.TryGetValue(name, out var v) ? Convert.ToInt32(v, CultureInfo.InvariantCulture) : fallback;

    private static bool KnobBool(IReadOnlyDictionary<string, object> values, string name, bool fallback)
        => values.TryGetValue(name, out var v) && v is bool b ? b : fallback;

    private sealed partial class InteractiveDonutHeroDemo : Component
    {
        private static readonly SegmentedOption[] s_datasets =
        [
            new("visits", "Visits"),
            new("traffic", "Traffic"),
            new("teams", "Team Seats"),
        ];

        private readonly State<string> _dataset = new("visits");
        private readonly State<int> _replaySeed = new(0);

        protected override Node Build()
        {
            string key = _dataset.Value;
            int seed = _replaySeed.Value;
            var (data, label, unit) = key switch
            {
                "traffic" => (MonthlyTraffic, "Monthly traffic", "visits"),
                "teams" => (TeamSeats, "Team seats", "seats"),
                _ => (VisitsBySource, "Visits by source", "visits"),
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
                                Children = [new UIText("Replay sweep")],
                            },
                        ],
                    },
                    new DonutChart
                    {
                        Key = $"hero-donut-{seed}",
                        Label = label,
                        TotalLabel = "Total",
                        Unit = unit,
                        Data = data,
                    },
                ],
            };
        }
    }
}
