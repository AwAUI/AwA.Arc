using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Runtime.CompilerServices;
using AwA.Arc.AdvancedCharts;
using AwA.Arc.Gallery.Catalog;
using AwAUI;
using AwAUI.UI;
using ArcButton = AwA.Arc.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Gallery.Demos.Components;

/// <summary>
/// Dedicated 1:1 ArcGallery showcase for <see cref="RaceBarChart"/>, porting all three official
/// <c>Demos/AdvancedCharts/RaceBarChart/</c> demos (<c>TopRegions</c>, <c>RisingAndFalling</c>,
/// <c>ControlledTimeline</c>), plus responsive narrow/empty states, an interactive playground, and the full API reference.
/// </summary>
public static partial class RaceBarChartDemo
{
    // ---- Official TopRegions.axaml.cs dataset (12 districts × 12 months cumulative) ----------------------------

    private static readonly (string Id, string Label, string Group, double[] Monthly)[] s_districts =
    [
        ("marrow", "Marrow Bay", "north", [120, 140, 150, 130, 90, 70, 60, 50, 60, 70, 80, 90]),
        ("kestrel", "Kestrel Point", "north", [60, 70, 90, 110, 130, 150, 140, 120, 90, 70, 60, 50]),
        ("pinehollow", "Pinehollow", "inland", [40, 40, 60, 80, 120, 180, 220, 240, 200, 150, 110, 80]),
        ("sandgate", "Sandgate", "south", [150, 120, 100, 90, 80, 80, 90, 100, 110, 120, 130, 140]),
        ("ironvale", "Ironvale", "inland", [90, 100, 110, 100, 100, 90, 90, 80, 90, 100, 110, 110]),
        ("larkfield", "Larkfield", "inland", [20, 30, 50, 90, 140, 190, 230, 250, 260, 240, 210, 190]),
        ("copper", "Copper Ridge", "inland", [70, 60, 60, 70, 70, 60, 60, 70, 60, 60, 50, 50]),
        ("fenwick", "Fenwick Downs", "south", [100, 110, 120, 140, 150, 130, 100, 80, 70, 60, 60, 60]),
        ("aster", "Aster Isle", "islands", [30, 50, 80, 120, 110, 90, 150, 200, 170, 130, 90, 60]),
        ("tallowmere", "Tallowmere", "north", [80, 70, 60, 50, 50, 60, 70, 80, 90, 100, 120, 140]),
        ("greywater", "Greywater", "south", [50, 60, 70, 60, 50, 60, 70, 60, 50, 40, 40, 30]),
        ("holloway", "Holloway Reach", "islands", [10, 20, 40, 60, 90, 120, 130, 120, 140, 170, 200, 230]),
    ];

    private static readonly string[] s_months =
        ["Jan", "Feb", "Mar", "Apr", "May", "Jun", "Jul", "Aug", "Sep", "Oct", "Nov", "Dec"];

    public static readonly IReadOnlyList<RaceBarGroup> TopRegionGroups =
    [
        new RaceBarGroup("north", "North coast"),
        new RaceBarGroup("inland", "Inland"),
        new RaceBarGroup("south", "South coast"),
        new RaceBarGroup("islands", "Islands"),
    ];

    public static readonly IReadOnlyList<RaceBarItem> TopRegionItems =
        s_districts.Select(d => new RaceBarItem(d.Id, d.Label, d.Group)).ToArray();

    public static readonly IReadOnlyList<RaceBarFrame> TopRegionFrames = BuildTopRegionFrames();

    private static RaceBarFrame[] BuildTopRegionFrames()
    {
        var totals = new Dictionary<string, double>(StringComparer.Ordinal);
        var frames = new RaceBarFrame[s_months.Length];
        for (int month = 0; month < s_months.Length; month++)
        {
            foreach (var d in s_districts)
            {
                totals[d.Id] = totals.GetValueOrDefault(d.Id) + d.Monthly[month];
            }
            frames[month] = new RaceBarFrame(s_months[month], totals);
        }
        return frames;
    }

    // ---- Official RisingAndFalling.axaml.cs dataset (8 radio shows × 10 weeks, non-cumulative) -----------------

    private static readonly (string Id, string Label, double[] Weekly)[] s_shows =
    [
        ("dawn", "Dawn Shift", [8200, 8000, 7600, 7100, 6900, 6400, 6800, 7300, 7900, 8400]),
        ("static", "Pleasant Static", [5100, 5600, 6300, 7400, 8800, 9600, 9100, 8200, 7000, 6100]),
        ("low-tide", "Low Tide Hour", [6600, 6200, 5900, 5500, 5300, 5600, 6200, 7100, 8300, 9400]),
        ("night", "Night Ferry", [4300, 4900, 5200, 6100, 6000, 5200, 4700, 4400, 4100, 3900]),
        ("garden", "The Quiet Garden", [3900, 3700, 4200, 4100, 4800, 5400, 5900, 5700, 5300, 5000]),
        ("market", "Market Square", [7000, 7300, 6900, 6300, 5500, 4900, 4300, 3900, 3700, 3500]),
        ("relay", "Relay Station", [2100, 2600, 3300, 3900, 4600, 6200, 7500, 6900, 5800, 4700]),
        ("almanac", "Tin Almanac", [3000, 2800, 2600, 2900, 3400, 3200, 3000, 3300, 3600, 4300]),
    ];

    public static readonly IReadOnlyList<RaceBarItem> RadioShowItems =
        s_shows.Select(s => new RaceBarItem(s.Id, s.Label)).ToArray();

    public static readonly IReadOnlyList<RaceBarFrame> RadioShowFrames = Enumerable.Range(0, 10)
        .Select(week => new RaceBarFrame(
            $"Week {week + 1}",
            s_shows.ToDictionary(s => s.Id, s => s.Weekly[week])))
        .ToArray();

    // ---- Official ControlledTimeline.axaml.cs dataset (6 library branches × 8 quarters) -----------------------

    private static readonly (string Id, string Label, double[] Totals)[] s_branches =
    [
        ("mill", "Mill Street", [310, 520, 760, 930, 1120, 1290, 1480, 1610]),
        ("orchard", "Orchard Lane", [280, 610, 840, 1180, 1400, 1520, 1590, 1660]),
        ("harbour", "Harbour Road", [190, 340, 610, 800, 1080, 1370, 1630, 1910]),
        ("station", "Station Hill", [400, 560, 690, 810, 900, 980, 1040, 1100]),
        ("foundry", "Foundry Yard", [120, 260, 380, 560, 830, 1010, 1190, 1450]),
        ("meadow", "Meadow Gate", [90, 150, 240, 300, 410, 590, 720, 840]),
    ];

    public static readonly string[] BranchQuarters =
        ["Q1 2025", "Q2 2025", "Q3 2025", "Q4 2025", "Q1 2026", "Q2 2026", "Q3 2026", "Q4 2026"];

    public static readonly IReadOnlyList<RaceBarItem> BranchItems =
        s_branches.Select(b => new RaceBarItem(b.Id, b.Label)).ToArray();

    public static readonly IReadOnlyList<RaceBarFrame> BranchFrames = BranchQuarters
        .Select((quarter, q) => new RaceBarFrame(
            quarter,
            s_branches.ToDictionary(b => b.Id, b => b.Totals[q])))
        .ToArray();

    public static string FormatExact(double v) => v.ToString("N0", CultureInfo.InvariantCulture);
    public static string FormatCompact(double v) => ArcFormatting.Compact(v, CultureInfo.InvariantCulture);

    #pragma warning disable CA2255
    [ModuleInitializer]
    #pragma warning restore CA2255
    internal static void Register()
    {
        ComponentDemoRegistry.RegisterComponent("race-bar-chart", BuildSpec);
    }

    public static ComponentPageSpec BuildSpec() => new(
        [
            new ComponentDemoSection(
                "Rooftop solar installations by district",
                "Official Arc TopRegions preview: cumulative monthly installations across twelve districts grouped into four coastal and inland regions, showing the top 8 with Larkfield emphasized, dynamic nice-tick grid gliding, a large faded rolling period watermark behind the bars, hover row spotlighting & tooltip, and a continuous scrubber timeline.",
                _ => new TopRegionsDemo(),
                """
                new RaceBarChart
                {
                    Label = "Rooftop solar installations by district, cumulative",
                    BarCount = 8,
                    HighlightId = "larkfield",
                    IsAutoPlay = true,
                    Groups =
                    [
                        new RaceBarGroup("north", "North coast"),
                        new RaceBarGroup("inland", "Inland"),
                        new RaceBarGroup("south", "South coast"),
                        new RaceBarGroup("islands", "Islands"),
                    ],
                    Items = districts.Select(d => new RaceBarItem(d.Id, d.Label, d.Group)).ToList(),
                    Frames = monthlyCumulativeFrames,
                };
                """,
                IsHero: true,
                Playground: BuildPlayground()),

            new ComponentDemoSection(
                "Rising and falling values",
                "Official Arc RisingAndFalling demo: non-cumulative weekly radio show listeners across 10 weeks. Shows climb and fall freely through the top 6 cutoff while looping continuously; without Groups, every bar uses Series1.",
                _ => new RisingAndFallingDemo(),
                """
                new RaceBarChart
                {
                    Label = "Weekly listeners by radio show",
                    BarCount = 6,
                    IsLooping = true,
                    IsAutoPlay = true,
                    FrameDuration = TimeSpan.FromMilliseconds(1100),
                    Items = radioShows,
                    Frames = weeklyFrames,
                };
                """),

            new ComponentDemoSection(
                "Controlled timeline",
                "Official Arc ControlledTimeline demo: drive FrameIndex from external First / Previous / Next / Last quarter buttons while listening to FrameChanged to track the leader, with exact N0 bar values and compact axis ticks.",
                _ => new ControlledTimelineDemo(),
                """
                new RaceBarChart
                {
                    Label = "Library card sign-ups by branch",
                    BarCount = 5,
                    IsAutoPlay = false,
                    FrameIndex = frameIndex,
                    ValueFormatter = v => v.ToString("N0"),
                    TickFormatter = v => ArcFormatting.Compact(v),
                    Items = branches,
                    Frames = quarterFrames,
                    FrameChanged = e => log = $"{e.Period}: {e.Leader?.Label} leads",
                };
                """),

            new ComponentDemoSection(
                "Narrow layout & empty state",
                "Below NarrowWidth (400 px), item labels automatically move inside the bars with luminance-checked dark/white contrast (and step past short bars), the period watermark shrinks one type step, and timeline endpoints hide. When items or frames are empty, EmptyLabel centers cleanly in the stage.",
                _ => new Div
                {
                    Class = "flex flex-wrap items-start justify-center gap-6 w-full",
                    Children =
                    [
                        new Div
                        {
                            Class = "w-[340px] max-w-full",
                            Children =
                            [
                                new RaceBarChart
                                {
                                    Title = "Narrow card (340 px)",
                                    Description = "Names move inside bars with automatic contrast",
                                    Label = "Rooftop solar installations by district",
                                    BarCount = 5,
                                    DefaultFrameIndex = 7,
                                    HighlightId = "larkfield",
                                    Groups = TopRegionGroups,
                                    Items = TopRegionItems,
                                    Frames = TopRegionFrames,
                                },
                            ],
                        },
                        new Div
                        {
                            Class = "w-[340px] max-w-full",
                            Children =
                            [
                                new RaceBarChart
                                {
                                    Title = "Empty state",
                                    Description = "Play and timeline disable gracefully",
                                    Label = "Pending rankings",
                                    BarCount = 5,
                                    EmptyLabel = "No data yet",
                                    Frames = Array.Empty<RaceBarFrame>(),
                                },
                            ],
                        },
                    ],
                },
                """
                new RaceBarChart
                {
                    Label = "Pending rankings",
                    EmptyLabel = "No data yet",
                    Frames = Array.Empty<RaceBarFrame>(),
                };
                """),
        ],
        [
            new("Items", "IReadOnlyList<RaceBarItem>?", "null", "Competitors (one per bar). When null, derived from Frames entries."),
            new("Frames", "IReadOnlyList<RaceBarFrame>", "[]", "Ordered periods with PeriodLabel and values per item id."),
            new("Groups", "IReadOnlyList<RaceBarGroup>?", "null", "Optional categories: first 4 take Series1..Series4 hues and show a legend."),
            new("Label", "string?", "null", "Accessible chart name describing what is being ranked."),
            new("BarCount / MaxBars", "int? / int", "8", "Maximum bars shown on screen; items ranked below slide and fade out."),
            new("FrameIndex", "int?", "null", "Controlled period index; changing it glides smoothly through intermediate values."),
            new("IsPlaying", "bool?", "null", "Controlled playback flag; starting on the last period replays from the first."),
            new("IsAutoPlay / AutoPlay", "bool? / bool", "false", "Starts playing automatically under Full motion (ignored under Reduced/Off)."),
            new("FrameDuration / StepIntervalMs", "TimeSpan? / int", "1400 ms", "How long each period takes while playing."),
            new("IsLooping / Loop", "bool? / bool", "false", "Holds briefly on the last period, then glides back to period 0 and restarts."),
            new("SpeedMultiplier / ShowSpeedControl", "double / bool", "1.0 / false", "Playback speed scale and optional 0.5×–2× speed pill control."),
            new("HighlightId", "string?", "null", "Item id whose name and value are emphasized in bold foreground ink."),
            new("ValueFormatter / FormatValue", "Func<double, string>?", "Compact", "Formats bar value counters and floating tooltip readouts."),
            new("TickFormatter / FormatTick", "Func<double, string>?", "ValueFormatter", "Formats X-axis tick labels."),
            new("EmptyLabel", "string", "\"No data yet\"", "Centered placeholder message shown when Items or Frames are empty."),
            new("FrameChanged / PlayingChanged", "Action<EventArgs>?", "null", "Raised on period transitions (with leader) and play/pause changes."),
        ],
        Guidance: "Use RaceBarChart when the story is who pulled ahead and when across 4 to 20 ordered periods (cumulative regional totals, rising/falling rankings, product leaderboards). Use BarChart for a single snapshot, LineChart to compare full trajectories simultaneously, Streamgraph for parts of a total over time, and DataGrid for exact lookup.");

    private static ComponentPlaygroundSpec BuildPlayground() => new(
        "RaceBarChart",
        [
            new PlaygroundKnob("BarCount", PlaygroundKnobKind.Number, 8.0, Group: "Layout", Min: 3, Max: 12, Step: 1, IsInteger: true),
            new PlaygroundKnob("FrameDurationMs", PlaygroundKnobKind.Number, 1400.0, Group: "Timing", Min: 400, Max: 3000, Step: 200, IsInteger: true),
            new PlaygroundKnob("BarHeight", PlaygroundKnobKind.Number, 28.0, Group: "Geometry", Min: 20, Max: 38, Step: 2, IsInteger: true),
            new PlaygroundKnob("IsLooping", PlaygroundKnobKind.Switch, true, Group: "Playback"),
            new PlaygroundKnob("ShowSpeedControl", PlaygroundKnobKind.Switch, true, Group: "Playback"),
            new PlaygroundKnob(
                "HighlightId",
                PlaygroundKnobKind.Choice,
                "larkfield",
                Group: "Emphasis",
                Choices:
                [
                    new PlaygroundChoice("larkfield", "Larkfield"),
                    new PlaygroundChoice("pinehollow", "Pinehollow"),
                    new PlaygroundChoice("marrow", "Marrow Bay"),
                    new PlaygroundChoice("holloway", "Holloway Reach"),
                    new PlaygroundChoice("none", "None"),
                ]),
        ],
        (knobs, _) =>
        {
            int barCount = knobs.TryGetValue("BarCount", out var bc) ? Convert.ToInt32(bc, CultureInfo.InvariantCulture) : 8;
            int durMs = knobs.TryGetValue("FrameDurationMs", out var dm) ? Convert.ToInt32(dm, CultureInfo.InvariantCulture) : 1400;
            double barH = knobs.TryGetValue("BarHeight", out var bh) ? Convert.ToDouble(bh, CultureInfo.InvariantCulture) : 28.0;
            bool looping = knobs.TryGetValue("IsLooping", out var lp) && Convert.ToBoolean(lp, CultureInfo.InvariantCulture);
            bool showSpeed = !knobs.TryGetValue("ShowSpeedControl", out var sp) || Convert.ToBoolean(sp, CultureInfo.InvariantCulture);
            string hl = knobs.TryGetValue("HighlightId", out var h) ? Convert.ToString(h, CultureInfo.InvariantCulture) ?? "larkfield" : "larkfield";

            return new RaceBarChart
            {
                Label = "Rooftop solar installations by district, cumulative",
                BarCount = barCount,
                FrameDuration = TimeSpan.FromMilliseconds(durMs),
                BarHeight = barH,
                IsLooping = looping,
                ShowSpeedControl = showSpeed,
                HighlightId = hl == "none" ? null : hl,
                IsAutoPlay = true,
                Groups = TopRegionGroups,
                Items = TopRegionItems,
                Frames = TopRegionFrames,
            };
        },
        knobs =>
        {
            int barCount = knobs.TryGetValue("BarCount", out var bc) ? Convert.ToInt32(bc, CultureInfo.InvariantCulture) : 8;
            int durMs = knobs.TryGetValue("FrameDurationMs", out var dm) ? Convert.ToInt32(dm, CultureInfo.InvariantCulture) : 1400;
            bool looping = knobs.TryGetValue("IsLooping", out var lp) && Convert.ToBoolean(lp, CultureInfo.InvariantCulture);
            bool showSpeed = !knobs.TryGetValue("ShowSpeedControl", out var sp) || Convert.ToBoolean(sp, CultureInfo.InvariantCulture);
            string hl = knobs.TryGetValue("HighlightId", out var h) ? Convert.ToString(h, CultureInfo.InvariantCulture) ?? "larkfield" : "larkfield";
            return string.Create(
                CultureInfo.InvariantCulture,
                $"<RaceBarChart Label=\"Rooftop solar installations by district, cumulative\" BarCount=\"{barCount}\" StepIntervalMs=\"{durMs}\" IsLooping=\"{(looping ? "true" : "false")}\" ShowSpeedControl=\"{(showSpeed ? "true" : "false")}\" HighlightId=\"{(hl == "none" ? "" : hl)}\" />");
        },
        knobs =>
        {
            int barCount = knobs.TryGetValue("BarCount", out var bc) ? Convert.ToInt32(bc, CultureInfo.InvariantCulture) : 8;
            int durMs = knobs.TryGetValue("FrameDurationMs", out var dm) ? Convert.ToInt32(dm, CultureInfo.InvariantCulture) : 1400;
            double barH = knobs.TryGetValue("BarHeight", out var bh) ? Convert.ToDouble(bh, CultureInfo.InvariantCulture) : 28.0;
            bool looping = knobs.TryGetValue("IsLooping", out var lp) && Convert.ToBoolean(lp, CultureInfo.InvariantCulture);
            bool showSpeed = !knobs.TryGetValue("ShowSpeedControl", out var sp) || Convert.ToBoolean(sp, CultureInfo.InvariantCulture);
            string hl = knobs.TryGetValue("HighlightId", out var h) ? Convert.ToString(h, CultureInfo.InvariantCulture) ?? "larkfield" : "larkfield";
            string hlExpr = hl == "none" ? "null" : $"\"{hl}\"";
            return string.Create(
                CultureInfo.InvariantCulture,
                $$"""
                new RaceBarChart
                {
                    Label = "Rooftop solar installations by district, cumulative",
                    BarCount = {{barCount}},
                    FrameDuration = TimeSpan.FromMilliseconds({{durMs}}),
                    BarHeight = {{barH:0}},
                    IsLooping = {{(looping ? "true" : "false")}},
                    ShowSpeedControl = {{(showSpeed ? "true" : "false")}},
                    HighlightId = {{hlExpr}},
                    Groups = topRegionGroups,
                    Items = topRegionItems,
                    Frames = topRegionFrames,
                };
                """);
        });

    /// <summary>Official TopRegions preview component.</summary>
    public sealed partial class TopRegionsDemo : Component
    {
        protected override Node Build() => new RaceBarChart
        {
            Title = "Rooftop solar installations by district",
            Description = "Cumulative monthly totals · Larkfield emphasized · 4 regional groups",
            Label = "Rooftop solar installations by district, cumulative",
            BarCount = 8,
            HighlightId = "larkfield",
            IsAutoPlay = true,
            Groups = TopRegionGroups,
            Items = TopRegionItems,
            Frames = TopRegionFrames,
        };
    }

    /// <summary>Official RisingAndFalling preview component.</summary>
    public sealed partial class RisingAndFallingDemo : Component
    {
        protected override Node Build() => new RaceBarChart
        {
            Title = "Weekly listeners by radio show",
            Description = "Non-cumulative weekly audience · shows climb and fall past the top-6 cutoff",
            Label = "Weekly listeners by radio show",
            BarCount = 6,
            IsLooping = true,
            IsAutoPlay = true,
            FrameDuration = TimeSpan.FromMilliseconds(1100),
            Items = RadioShowItems,
            Frames = RadioShowFrames,
        };
    }

    /// <summary>Official ControlledTimeline preview component with First/Previous/Next/Last buttons and leader log.</summary>
    public sealed partial class ControlledTimelineDemo : Component
    {
        private readonly State<int> _frameIndex = new(0);
        private readonly State<string> _log = new("Q1 2025: Station Hill leads");

        protected override Node Build()
        {
            int frameIndex = _frameIndex.Value;
            string log = _log.Value;

            return new Div
            {
                Class = "flex w-full flex-col gap-4",
                Children =
                [
                    new RaceBarChart
                    {
                        Title = "Library card sign-ups by branch",
                        Description = "Controlled FrameIndex with exact N0 bar counters and compact axis ticks",
                        Label = "Library card sign-ups by branch",
                        BarCount = 5,
                        IsAutoPlay = false,
                        FrameIndex = frameIndex,
                        ValueFormatter = FormatExact,
                        TickFormatter = FormatCompact,
                        Items = BranchItems,
                        Frames = BranchFrames,
                        FrameChanged = e =>
                        {
                            if (_frameIndex.Peek() != e.Index)
                            {
                                _frameIndex.Value = e.Index;
                            }
                            _log.Value = $"{e.Period}: {e.Leader?.Label} leads";
                        },
                    },
                    new Div
                    {
                        Class = "flex flex-wrap items-center justify-center gap-2",
                        Children =
                        [
                            StepButton("First quarter", () => _frameIndex.Value = 0, frameIndex == 0),
                            StepButton("Previous", () => _frameIndex.Value = Math.Max(0, _frameIndex.Peek() - 1), false),
                            StepButton("Next", () => _frameIndex.Value = Math.Min(BranchQuarters.Length - 1, _frameIndex.Peek() + 1), false),
                            StepButton("Last quarter", () => _frameIndex.Value = BranchQuarters.Length - 1, frameIndex == BranchQuarters.Length - 1),
                        ],
                    },
                    new UIText(log)
                    {
                        Class = "text-center text-[13px] tabular-nums text-muted",
                    },
                ],
            };
        }

        private static ArcButton StepButton(string label, Action onClick, bool active) => new()
        {
            Variant = active ? ButtonVariant.Primary : ButtonVariant.Secondary,
            Size = ControlSize.Small,
            OnClick = _ => onClick(),
            Children = [new UIText(label)],
        };
    }
}
