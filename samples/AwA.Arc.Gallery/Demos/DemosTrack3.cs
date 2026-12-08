using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using AwA.Arc.AdvancedCharts;
using AwA.Arc.GradientMesh;
using AwA.Arc.Qr;
using AwA.Arc.QrCode;
using AwA.Arc.Themes.Pixel;
using AwAUI;
using AwAUI.UI;
using ArcButton = AwA.Arc.Button;
using ArcInput = AwA.Arc.Input;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Gallery.Catalog;

public static partial class ComponentDemoRegistry
{
    private static readonly PlaygroundChoice[] s_streamOffsetChoices =
    [
        new("Wiggle", "Wiggle"),
        new("Silhouette", "Silhouette"),
        new("Zero", "Zero"),
    ];

    private static readonly PlaygroundChoice[] s_qrModuleShapeChoices =
    [
        new("Square", "Square"),
        new("Rounded", "Rounded"),
        new("Dots", "Dots"),
    ];

    private static readonly PlaygroundChoice[] s_qrFinderShapeChoices =
    [
        new("Auto", "Auto"),
        new("Square", "Square"),
        new("Rounded", "Rounded"),
        new("Circle", "Circle"),
    ];

    private static readonly PlaygroundChoice[] s_qrEccChoices =
    [
        new("Low", "Low (7%)"),
        new("Medium", "Medium (15%)"),
        new("Quartile", "Quartile (25%)"),
        new("High", "High (30%)"),
    ];

    private static readonly PlaygroundChoice[] s_qrStatusChoices =
    [
        new("Active", "Active"),
        new("Loading", "Loading"),
        new("Expired", "Expired"),
        new("Scanned", "Scanned"),
    ];

    private static readonly PlaygroundChoice[] s_meshModeChoices =
    [
        new("Editor", "Editor"),
        new("Background", "Background"),
    ];

    static partial void RegisterTrack3(Dictionary<string, ComponentPageSpec> map)
    {
        RegisterTrack3CoreCharts(map);
        RegisterTrack3AdvancedCharts(map);
        RegisterTrack3PackagesAndThemes(map);
    }

    // -------------------------------------------------------------------------
    // 1. Core Charts (7): ActivityHeatmap, BrushChart, Ridgeline, SlopeChart, Streamgraph, Treemap, WaffleChart
    // -------------------------------------------------------------------------

    private static void RegisterTrack3CoreCharts(Dictionary<string, ComponentPageSpec> map)
    {
        // 1. ActivityHeatmap
        map["activity-heatmap"] = new ComponentPageSpec(
            [
                new ComponentDemoSection(
                    "Contribution calendar with weekday toggle & selection",
                    "7-row 26-week contribution calendar with 5 intensity levels, interactive legend level filter, and live day selection.",
                    toasts => new Track3ActivityHeatmapHeroDemo { Toasts = toasts },
                    """
                    new ActivityHeatmap
                    {
                        Title = "Repository commits",
                        Description = "26-week rolling contribution calendar",
                        FirstDayOfWeek = DayOfWeek.Monday,
                        Days = days,
                        OnDateSelected = sel => Console.WriteLine($"{sel.Date}: {sel.Count}"),
                    };
                    """,
                    IsHero: true),
                new ComponentDemoSection(
                    "Custom thresholds, emerald tint & unit formatter",
                    "Provide custom Thresholds, AccentColor, and FormatTooltip for deployment calendars or habit trackers.",
                    _ =>
                    {
                        var start = new DateOnly(2026, 5, 4);
                        var days = new List<ActivityDay>(126);
                        for (int i = 0; i < 126; i++)
                        {
                            int dow = (int)start.AddDays(i).DayOfWeek;
                            double v = (dow == 0 || dow == 6) ? (i % 5 == 0 ? 1 : 0) : ((i * 5 + (i % 7) * 2) % 14);
                            days.Add(new ActivityDay(start.AddDays(i), v));
                        }
                        return new ActivityHeatmap
                        {
                            Title = "Production deployments",
                            Description = "Emerald ramp with custom [2, 5, 10] thresholds",
                            Days = days,
                            Thresholds = [2, 5, 10],
                            AccentColor = Color.Parse("#10B981"),
                            FormatTooltip = (date, count) => $"{count:0} deploy(s) on {date:MMM d, yyyy}",
                        };
                    },
                    """
                    new ActivityHeatmap
                    {
                        Title = "Production deployments",
                        Thresholds = [2, 5, 10],
                        AccentColor = Color.Parse("#10B981"),
                        FormatTooltip = (date, count) => $"{count:0} deploy(s) on {date:MMM d}",
                    };
                    """),
            ],
            [
                new("Days", "IReadOnlyList<ActivityDay>", "[]", "Calendar day counts mapped into a 7-row week grid."),
                new("FirstDayOfWeek", "DayOfWeek", "Monday", "First weekday row at the top of the calendar."),
                new("Thresholds", "IReadOnlyList<double>?", "null", "Optional 3 custom breakpoints separating intensity levels 1–4."),
                new("AccentColor", "Color?", "Theme accent", "Custom tint for intensity cells."),
                new("FormatTooltip / OnDateSelected", "Delegates", "null", "Custom cell tooltip copy and day click callback."),
            ]);

        // 2. BrushChart
        map["brush-chart"] = new ComponentPageSpec(
            [
                new ComponentDemoSection(
                    "Overview + focus time series with event annotations",
                    "Drag or resize the overview brush strip to zoom into a time window while keeping event markers aligned.",
                    _ => new Track3BrushChartHeroDemo(),
                    """
                    new BrushChart
                    {
                        Title = "Edge request throughput (req/s)",
                        Series = [new BrushSeries("API", apiPoints), new BrushSeries("Edge Cache", edgePoints)],
                        Annotations = [new ChartAnnotation(launchDate, "v2.0 launch")],
                        OnRangeChanged = range => UpdateWindow(range),
                    };
                    """,
                    IsHero: true),
                new ComponentDemoSection(
                    "Line-only zoomed focus strip",
                    "Set ShowArea = false for crisp multi-series line overlays with a narrow initial brush window.",
                    _ =>
                    {
                        var origin = new DateTimeOffset(2026, 6, 1, 0, 0, 0, TimeSpan.Zero);
                        var p50 = new List<BrushPoint>(45);
                        var p99 = new List<BrushPoint>(45);
                        for (int i = 0; i < 45; i++)
                        {
                            var d = origin.AddDays(i);
                            p50.Add(new BrushPoint(d, 14 + Math.Sin(i * 0.25) * 3.5));
                            p99.Add(new BrushPoint(d, 38 + Math.Cos(i * 0.3) * 11 + (i == 28 ? 22 : 0)));
                        }
                        return new BrushChart
                        {
                            Title = "Latency percentiles (ms)",
                            Description = "ShowArea = false · focused on days 18–40",
                            Series = [new BrushSeries("P99", p99), new BrushSeries("P50", p50)],
                            Annotations = [new ChartAnnotation(origin.AddDays(28), "Failover drill")],
                            ShowArea = false,
                            InitialStartFraction = 0.40,
                            InitialEndFraction = 0.90,
                        };
                    },
                    """
                    new BrushChart
                    {
                        Title = "Latency percentiles (ms)",
                        ShowArea = false,
                        InitialStartFraction = 0.40,
                        InitialEndFraction = 0.90,
                        Series = [new BrushSeries("P99", p99), new BrushSeries("P50", p50)],
                    };
                    """),
            ],
            [
                new("Series", "IReadOnlyList<BrushSeries>", "[]", "Timestamped numeric series plotted in focus and overview panes."),
                new("Annotations", "IReadOnlyList<ChartAnnotation>?", "null", "Vertical event markers rendered over the focus plot."),
                new("InitialStartFraction / InitialEndFraction", "double", "0.0 / 1.0", "Initial normalized brush window [0..1]."),
                new("ShowArea", "bool", "true", "Toggles translucent area fills under series curves."),
                new("OnRangeChanged", "Action<ChartTimeRange>?", "null", "Raised as the user drags or resizes the overview brush."),
            ]);

        // 3. Ridgeline
        map["ridgeline"] = new ComponentPageSpec(
            [
                new ComponentDemoSection(
                    "Regional API latency distributions (KDE)",
                    "Overlapping Gaussian KDE curves with Silverman bandwidth, adjustable ridge overlap, median markers, and click-to-pin quartiles.",
                    _ => new Track3RidgelineHeroDemo(),
                    """
                    new Ridgeline
                    {
                        Title = "API latency distributions (ms)",
                        Overlap = 1.65,
                        ShowMedian = true,
                        Series = regionSeries,
                        OnActiveChanged = (id, series) => InspectQuartiles(series),
                    };
                    """,
                    IsHero: true),
                new ComponentDemoSection(
                    "Monochrome temperature distributions",
                    "Pass uniform tint colors and disable medians for minimalist print-inspired joyplots.",
                    _ => new Ridgeline
                    {
                        Title = "Seasonal daily highs (°C)",
                        Description = "Uniform slate tint · ShowMedian = false",
                        Overlap = 1.85,
                        ShowMedian = false,
                        FormatValue = v => $"{v:0}°C",
                        Series =
                        [
                            new RidgelineSeries("jan", "January", [2, 3, 4, 4, 5, 6, 7, 7, 8, 9, 5, 6, 4, 5, 7, 6], Color.Parse("#64748B")),
                            new RidgelineSeries("apr", "April", [11, 13, 14, 15, 15, 16, 17, 18, 19, 14, 15, 16, 17, 13, 16], Color.Parse("#64748B")),
                            new RidgelineSeries("jul", "July", [22, 24, 25, 26, 27, 28, 29, 30, 31, 26, 27, 28, 25, 29, 27], Color.Parse("#64748B")),
                            new RidgelineSeries("oct", "October", [12, 13, 14, 15, 16, 17, 18, 15, 14, 16, 13, 15, 17, 14], Color.Parse("#64748B")),
                        ],
                    },
                    """
                    new Ridgeline
                    {
                        Title = "Seasonal daily highs (°C)",
                        Overlap = 1.85,
                        ShowMedian = false,
                        FormatValue = v => $"{v:0}°C",
                        Series = seasonalSeries,
                    };
                    """),
            ],
            [
                new("Series", "IReadOnlyList<RidgelineSeries>", "[]", "Observation groups rendered as Gaussian KDE curves."),
                new("Overlap", "double", "1.65", "Vertical height multiplier controlling ridge overlap."),
                new("Bandwidth", "double?", "Auto (Silverman)", "Optional manual Gaussian kernel bandwidth."),
                new("ShowMedian", "bool", "true", "Draws each ridge's median vertical tick."),
                new("OnActiveChanged", "Action<string?, RidgelineSeries?>?", "null", "Raised when pinning or clearing a ridge."),
            ]);

        // 4. SlopeChart
        map["slope-chart"] = new ComponentPageSpec(
            [
                new ComponentDemoSection(
                    "Quarterly package adoption (Q1 → Q4)",
                    "Compare two periods with directional delta tinting and interactive row pinning.",
                    _ => new Track3SlopeChartHeroDemo(),
                    """
                    new SlopeChart
                    {
                        Title = "Quarterly adoption share (%)",
                        StartLabel = "Q1 2026",
                        EndLabel = "Q4 2026",
                        Items = adoptionItems,
                        OnActiveChanged = (key, item) => InspectDelta(item),
                    };
                    """,
                    IsHero: true),
                new ComponentDemoSection(
                    "Automatic label collision relaxation",
                    "Even when several series start or terminate at nearly identical values, SlopeLabelLayout.Relax keeps every label legible.",
                    _ => new SlopeChart
                    {
                        Title = "Lighthouse performance score",
                        Description = "Clustered scores automatically spaced without overlap",
                        StartLabel = "Before",
                        EndLabel = "After",
                        FormatValue = v => $"{v:0}",
                        Items =
                        [
                            new SlopeItem("home", "Landing", 82, 99),
                            new SlopeItem("docs", "Docs", 84, 98),
                            new SlopeItem("atlas", "Atlas", 81, 97),
                            new SlopeItem("charts", "Charts", 78, 96),
                            new SlopeItem("legacy", "Legacy", 83, 76),
                        ],
                    },
                    """
                    new SlopeChart
                    {
                        Title = "Lighthouse performance score",
                        StartLabel = "Before",
                        EndLabel = "After",
                        Items = clusteredScores,
                    };
                    """),
            ],
            [
                new("Items", "IReadOnlyList<SlopeItem>", "[]", "Start and end values for each compared item."),
                new("StartLabel / EndLabel", "string", "Before / After", "Column headings for the two periods."),
                new("FormatValue", "Func<double, string>?", "null", "Formats displayed numeric endpoint labels."),
                new("OnActiveChanged", "Action<string?, SlopeItem?>?", "null", "Raised when an item is pinned or released."),
            ]);

        // 5. Streamgraph (+ Playground!)
        var streamgraphPlayground = new ComponentPlaygroundSpec(
            "Streamgraph",
            [
                new PlaygroundKnob("Offset", PlaygroundKnobKind.Choice, "Wiggle", Group: "Layout", Choices: s_streamOffsetChoices),
                new PlaygroundKnob("ShowLegend", PlaygroundKnobKind.Switch, true, Group: "Appearance"),
            ],
            (values, _) =>
            {
                string offsetName = GetKnobString(values, "Offset", "Wiggle");
                var offset = offsetName switch
                {
                    "Silhouette" => StreamOffset.Silhouette,
                    "Zero" => StreamOffset.Zero,
                    _ => StreamOffset.Wiggle,
                };
                bool legend = GetKnobBool(values, "ShowLegend", true);
                return new Streamgraph
                {
                    Title = "Community topics over 12 months",
                    Description = $"Offset = {offsetName} · click legend pills to isolate or hide layers",
                    Offset = offset,
                    ShowLegend = legend,
                    Labels = ["Jan", "Feb", "Mar", "Apr", "May", "Jun", "Jul", "Aug", "Sep", "Oct", "Nov", "Dec"],
                    Series =
                    [
                        new StreamSeries("ui", "Core UI", [22, 26, 29, 34, 38, 35, 31, 36, 42, 46, 44, 50]),
                        new StreamSeries("charts", "Charts", [12, 15, 18, 22, 28, 32, 29, 27, 34, 39, 41, 45]),
                        new StreamSeries("motion", "Motion", [14, 18, 24, 21, 19, 25, 31, 28, 24, 29, 33, 30]),
                        new StreamSeries("aot", "NativeAOT", [8, 10, 12, 16, 22, 26, 24, 28, 31, 35, 38, 42]),
                        new StreamSeries("docs", "Docs", [9, 11, 13, 15, 14, 17, 16, 19, 21, 20, 23, 25]),
                    ],
                };
            },
            values =>
            {
                var attrs = new List<(string, string)> { ("Offset", "StreamOffset." + GetKnobString(values, "Offset", "Wiggle")) };
                if (!GetKnobBool(values, "ShowLegend", true)) attrs.Add(("ShowLegend", "false"));
                return "@using AwA.Arc\n\n" + FormatAwauiElement("Streamgraph", attrs);
            },
            values =>
            {
                var props = new List<(string, string)>
                {
                    ("Offset", "StreamOffset." + GetKnobString(values, "Offset", "Wiggle")),
                    ("Labels", "months"),
                    ("Series", "topicSeries"),
                };
                if (!GetKnobBool(values, "ShowLegend", true)) props.Add(("ShowLegend", "false"));
                return FormatCSharpInitializer("Streamgraph", props);
            });

        map["streamgraph"] = new ComponentPageSpec(
            [
                new ComponentDemoSection(
                    "Playground",
                    "Byron-Wattenberg streamgraph with Wiggle, Silhouette, and Zero baseline modes, smooth splines, and interactive legend filtering.",
                    _ => new Streamgraph
                    {
                        Title = "Community topics over 12 months",
                        Offset = StreamOffset.Wiggle,
                        Labels = ["Jan", "Feb", "Mar", "Apr", "May", "Jun", "Jul", "Aug", "Sep", "Oct", "Nov", "Dec"],
                        Series =
                        [
                            new StreamSeries("ui", "Core UI", [22, 26, 29, 34, 38, 35, 31, 36, 42, 46, 44, 50]),
                            new StreamSeries("charts", "Charts", [12, 15, 18, 22, 28, 32, 29, 27, 34, 39, 41, 45]),
                            new StreamSeries("motion", "Motion", [14, 18, 24, 21, 19, 25, 31, 28, 24, 29, 33, 30]),
                        ],
                    },
                    """
                    new Streamgraph
                    {
                        Offset = StreamOffset.Wiggle,
                        Labels = months,
                        Series = topicSeries,
                    };
                    """,
                    IsHero: true,
                    Playground: streamgraphPlayground),
                new ComponentDemoSection(
                    "Baseline mode comparison (Wiggle / Silhouette / Zero)",
                    "Switch stacking baselines inline to compare organic river flow (Wiggle), centered symmetry (Silhouette), and traditional stacked area (Zero).",
                    _ => new Track3StreamgraphBaselineDemo(),
                    """
                    new Streamgraph { Offset = StreamOffset.Silhouette, Labels = quarters, Series = trafficSeries };
                    """),
            ],
            [
                new("Series", "IReadOnlyList<StreamSeries>", "[]", "Layered numeric series stacked along the horizontal axis."),
                new("Labels", "IReadOnlyList<string>?", "null", "Optional X-axis period labels."),
                new("Offset", "StreamOffset", "Wiggle", "Stacking baseline: Wiggle, Silhouette, or Zero."),
                new("ShowLegend", "bool", "true", "Displays interactive toggle pills to show/hide individual layers."),
            ]);

        // 6. Treemap
        map["treemap"] = new ComponentPageSpec(
            [
                new ComponentDemoSection(
                    "Hierarchical drill-down treemap",
                    "Click any category tile to drill down into sub-packages, use the breadcrumb bar to climb back up, and observe the focused node readout.",
                    _ => new Track3TreemapHeroDemo(),
                    """
                    new Treemap
                    {
                        Title = "Annual Revenue by Region & Product ($K)",
                        RootNode = revenueTree,
                        OnFocusedNodeChanged = (id, node) => TrackFocus(id, node),
                    };
                    """,
                    IsHero: true),
                new ComponentDemoSection(
                    "Single-level infrastructure breakdown",
                    "Works equally cleanly for flat one-level compositions without drill-down depth.",
                    _ => new Treemap
                    {
                        Title = "Monthly Cloud Spend ($)",
                        Description = "Single-level squarified proportion breakdown",
                        FormatValue = v => $"${v:N0}",
                        RootNode = new TreemapNode("cloud", "Cloud Spend", Children:
                        [
                            new TreemapNode("compute", "Kubernetes Compute", 18400),
                            new TreemapNode("db", "Managed Postgres", 9200),
                            new TreemapNode("cdn", "Global Edge CDN", 6400),
                            new TreemapNode("obs", "Tracing & Logs", 4800),
                            new TreemapNode("ai", "Inference GPUs", 12100),
                            new TreemapNode("bak", "Cold Snapshots", 2100),
                        ]),
                    },
                    """
                    new Treemap
                    {
                        Title = "Monthly Cloud Spend ($)",
                        FormatValue = v => $"${v:N0}",
                        RootNode = cloudRoot,
                    };
                    """),
            ],
            [
                new("RootNode", "TreemapNode?", "null", "Hierarchical tree of branches and valued leaf nodes."),
                new("FormatValue", "Func<double, string>?", "null", "Formats node values in tiles and breadcrumbs."),
                new("OnFocusedNodeChanged", "Action<string, TreemapNode?>?", "null", "Raised when drilling into or out of a branch."),
            ]);

        // 7. WaffleChart
        map["waffle-chart"] = new ComponentPageSpec(
            [
                new ComponentDemoSection(
                    "Interactive 10×10 unit-grid proportions",
                    "Switch datasets (Deployment Targets, Clean Energy Mix, Cloud Spend) and click any legend item or tile to isolate its share.",
                    _ => new Track3WaffleChartHeroDemo(),
                    """
                    new WaffleChart
                    {
                        Title = "Deployment targets",
                        Categories =
                        [
                            new WaffleCategory("desktop", "Desktop", 48),
                            new WaffleCategory("web", "WebAssembly", 29),
                            new WaffleCategory("mobile", "Mobile", 16),
                            new WaffleCategory("embedded", "Embedded", 7),
                        ],
                    };
                    """,
                    IsHero: true),
                new ComponentDemoSection(
                    "Compact 5×10 strip grid",
                    "Adjust Columns and Rows for compact 50-unit cards in executive dashboards.",
                    _ => new WaffleChart
                    {
                        Title = "Test suite distribution (50 tiles = 2% each)",
                        Columns = 10,
                        Rows = 5,
                        CellSize = 16f,
                        CellGap = 3f,
                        Categories =
                        [
                            new WaffleCategory("unit", "Unit tests", 64),
                            new WaffleCategory("integ", "Integration", 24),
                            new WaffleCategory("smoke", "Gallery smoke", 12),
                        ],
                    },
                    """
                    new WaffleChart { Columns = 10, Rows = 5, CellSize = 16f, Categories = testMix };
                    """),
            ],
            [
                new("Categories", "IReadOnlyList<WaffleCategory>", "[]", "Named category values allocated via largest-remainder rounding."),
                new("Columns / Rows", "int", "10 / 10", "Grid dimensions determining total discrete unit tiles."),
                new("CellSize / CellGap", "float", "18 / 4", "Individual tile size and spacing in pixels."),
                new("OnActiveChanged", "Action<string?, WaffleCategory?>?", "null", "Raised when isolating or releasing a category."),
            ]);
    }

    // -------------------------------------------------------------------------
    // 2. Advanced Charts (3): Beeswarm, ChordDiagram, WindRoseChart
    // -------------------------------------------------------------------------

    private static void RegisterTrack3AdvancedCharts(Dictionary<string, ComponentPageSpec> map)
    {
        // 8. Beeswarm
        map["beeswarm"] = new ComponentPageSpec(
            [
                new ComponentDemoSection(
                    "CI build durations with Linear / Log scale & drag brushing",
                    "Toggle Linear vs Logarithmic horizontal scale, show/hide medians, and drag horizontally to brush a duration interval.",
                    toasts => new Track3BeeswarmHeroDemo { Toasts = toasts },
                    """
                    new Beeswarm
                    {
                        Title = "Build durations by pipeline (sec)",
                        Scale = BeeswarmScale.Linear,
                        Categories = categories,
                        Items = buildItems,
                        OnBrushChanged = (range, matched) => UpdateBrush(range, matched),
                    };
                    """,
                    IsHero: true),
                new ComponentDemoSection(
                    "Logarithmic outlier inspection (single row)",
                    "Use BeeswarmScale.Log when values span multiple orders of magnitude (e.g., 4 ms to 2,400 ms request times).",
                    _ => new Beeswarm
                    {
                        Title = "Tail latency outliers (log₁₀ ms)",
                        Description = "Logarithmic scale separates fast cache hits from cold-start spikes",
                        Scale = BeeswarmScale.Log,
                        FormatValue = v => $"{v:0} ms",
                        Categories =
                        [
                            new BeeswarmCategory("hit", "Cache hit"),
                            new BeeswarmCategory("miss", "Origin fetch"),
                            new BeeswarmCategory("cold", "Cold start"),
                        ],
                        Items =
                        [
                            new BeeswarmItem("l1", "GET /tokens", "hit", 4),
                            new BeeswarmItem("l2", "GET /meta", "hit", 6),
                            new BeeswarmItem("l3", "GET /docs/en", "hit", 9),
                            new BeeswarmItem("l4", "GET /docs/zh", "hit", 11),
                            new BeeswarmItem("l5", "POST /search", "miss", 42),
                            new BeeswarmItem("l6", "POST /render", "miss", 68),
                            new BeeswarmItem("l7", "GET /export", "miss", 115),
                            new BeeswarmItem("l8", "POST /bundle", "miss", 190),
                            new BeeswarmItem("l9", "POST /pdf", "cold", 640),
                            new BeeswarmItem("l10", "POST /video", "cold", 1450),
                            new BeeswarmItem("l11", "POST /archive", "cold", 2300),
                        ],
                    },
                    """
                    new Beeswarm
                    {
                        Title = "Tail latency outliers (log10 ms)",
                        Scale = BeeswarmScale.Log,
                        FormatValue = v => $"{v:0} ms",
                        Items = latencyItems,
                    };
                    """),
            ],
            [
                new("Items", "IReadOnlyList<BeeswarmItem>", "[]", "Items circle-packed along the X axis without overlap."),
                new("Categories", "IReadOnlyList<BeeswarmCategory>?", "null", "Color-coded category legend with interactive toggle filtering."),
                new("Scale", "BeeswarmScale", "Linear", "Linear or base-10 Logarithmic horizontal axis."),
                new("ShowMedian", "bool", "true", "Draws each row's median indicator line."),
                new("OnBrushChanged / OnItemInvoked", "Delegates", "null", "Callbacks for drag-brush selection and dot clicks."),
            ]);

        // 9. ChordDiagram
        map["chord-diagram"] = new ComponentPageSpec(
            [
                new ComponentDemoSection(
                    "Bilateral microservice RPC traffic matrix",
                    "Click any service arc or legend pill to spotlight its inbound and outbound Bézier ribbons with live active group telemetry.",
                    _ => new Track3ChordDiagramHeroDemo(),
                    """
                    new ChordDiagram
                    {
                        Title = "Cross-service RPC calls (k/min)",
                        Groups = serviceGroups,
                        Matrix = rpcMatrix,
                        OnActiveGroupChanged = (id, group) => InspectService(group),
                    };
                    """,
                    IsHero: true),
                new ComponentDemoSection(
                    "Inter-region replication with wider arc padding",
                    "Increase PadAngle to emphasize distinct regional clusters.",
                    _ => new ChordDiagram
                    {
                        Title = "Cross-region replication (TB/day)",
                        Description = "PadAngle = 0.085 · click a region to isolate flows",
                        PadAngle = 0.085,
                        FormatValue = v => $"{v:0.0} TB",
                        Groups =
                        [
                            new ChordGroup("na", "N. America"),
                            new ChordGroup("eu", "Europe"),
                            new ChordGroup("ap", "Asia-Pacific"),
                            new ChordGroup("sa", "S. America"),
                        ],
                        Matrix =
                        [
                            [0, 46, 38, 19],
                            [42, 0, 29, 11],
                            [35, 24, 0, 8],
                            [16, 9, 6, 0],
                        ],
                    },
                    """
                    new ChordDiagram
                    {
                        Title = "Cross-region replication (TB/day)",
                        PadAngle = 0.085,
                        Groups = regions,
                        Matrix = replicationMatrix,
                    };
                    """),
            ],
            [
                new("Groups", "IReadOnlyList<ChordGroup>", "[]", "Named groups arranged around the perimeter ring."),
                new("Matrix", "IReadOnlyList<IReadOnlyList<double>>", "[]", "N×N directed bilateral flow matrix."),
                new("PadAngle", "double", "0.045", "Angular gap in radians separating perimeter arcs."),
                new("OnActiveGroupChanged", "Action<string?, ChordGroup?>?", "null", "Raised when isolating or releasing a group."),
            ]);

        // 10. WindRoseChart
        map["wind-rose-chart"] = new ComponentPageSpec(
            [
                new ComponentDemoSection(
                    "Coastal station wind rose with sector & axis toggles",
                    "Switch between 8 and 16 compass sectors and toggle Percent vs Count radial rings; click any petal to inspect its speed breakdown.",
                    _ => new Track3WindRoseHeroDemo(),
                    """
                    var binned = WindRoseBinning.Bin(observations, sectorCount: 16);
                    new WindRoseChart
                    {
                        Title = "Coastal meteorological station",
                        Rows = binned.Rows,
                        Calm = binned.Calm,
                        SectorCount = 16,
                        RadialAxis = WindRoseRadialAxis.Percent,
                    };
                    """,
                    IsHero: true),
                new ComponentDemoSection(
                    "Custom knots speed bins",
                    "Supply custom WindRoseBin definitions and Unit = \"kt\" for maritime and aviation telemetry.",
                    _ =>
                    {
                        var obs = BuildCoastalWindObservations();
                        double[] knotMins = [1, 4, 8, 12];
                        var binned = WindRoseBinning.Bin(obs, sectorCount: 8, binMinimums: knotMins);
                        return new WindRoseChart
                        {
                            Title = "Harbor anemometer (knots)",
                            Description = "8 sectors · custom maritime speed bins",
                            Rows = binned.Rows,
                            Calm = binned.Calm,
                            SectorCount = 8,
                            Unit = "kt",
                            Bins =
                            [
                                new WindRoseBin(1, "1–4 kt"),
                                new WindRoseBin(4, "4–8 kt"),
                                new WindRoseBin(8, "8–12 kt"),
                                new WindRoseBin(12, "12+ kt"),
                            ],
                        };
                    },
                    """
                    var binned = WindRoseBinning.Bin(observations, sectorCount: 8, binMinimums: [1, 4, 8, 12]);
                    new WindRoseChart { Rows = binned.Rows, Calm = binned.Calm, SectorCount = 8, Unit = "kt", Bins = customBins };
                    """),
            ],
            [
                new("Rows / Calm", "IReadOnlyList<WindRoseRow> / double", "[] / 0", "Per-direction stacked speed bin amounts and calm count."),
                new("SectorCount", "int", "16", "Compass sector count (4, 8, 16, or 32)."),
                new("RadialAxis", "WindRoseRadialAxis", "Percent", "Percent of total (including calm) or raw Count."),
                new("Bins / Unit", "IReadOnlyList<WindRoseBin>? / string", "Default / \"m/s\"", "Custom speed thresholds, labels, and unit string."),
                new("OnSectorSelected", "Action<WindRoseSector?>?", "null", "Raised when clicking a compass sector petal."),
            ]);
    }

    // -------------------------------------------------------------------------
    // 3. Standalone Packages & Pixel Theme (3): QrCode, GradientMesh, Themes.Pixel
    // -------------------------------------------------------------------------

    private static void RegisterTrack3PackagesAndThemes(Dictionary<string, ComponentPageSpec> map)
    {
        // 11. QrCode (+ Playground!)
        var qrPlayground = new ComponentPlaygroundSpec(
            "QrCode",
            [
                new PlaygroundKnob("Value", PlaygroundKnobKind.Text, "https://awaui.com/docs", Group: "Payload", Presets: ["https://awaui.com/docs", "https://github.com/AwAUI", "AwA.Arc v2.4"]),
                new PlaygroundKnob("ModuleShape", PlaygroundKnobKind.Choice, "Rounded", Group: "Style", Choices: s_qrModuleShapeChoices),
                new PlaygroundKnob("FinderShape", PlaygroundKnobKind.Choice, "Rounded", Group: "Style", Choices: s_qrFinderShapeChoices),
                new PlaygroundKnob("ErrorCorrectionLevel", PlaygroundKnobKind.Choice, "Medium", Group: "Encoding", Choices: s_qrEccChoices),
                new PlaygroundKnob("Status", PlaygroundKnobKind.Choice, "Active", Group: "State", Choices: s_qrStatusChoices),
            ],
            (values, toasts) =>
            {
                string val = GetKnobString(values, "Value", "https://awaui.com/docs");
                var modShape = GetKnobString(values, "ModuleShape", "Rounded") switch
                {
                    "Square" => QrModuleShape.Square,
                    "Dots" => QrModuleShape.Dots,
                    _ => QrModuleShape.Rounded,
                };
                var finderShape = GetKnobString(values, "FinderShape", "Rounded") switch
                {
                    "Square" => QrFinderShape.Square,
                    "Rounded" => QrFinderShape.Rounded,
                    "Circle" => QrFinderShape.Circle,
                    _ => QrFinderShape.Auto,
                };
                var ecc = GetKnobString(values, "ErrorCorrectionLevel", "Medium") switch
                {
                    "Low" => QrErrorCorrectionLevel.Low,
                    "Quartile" => QrErrorCorrectionLevel.Quartile,
                    "High" => QrErrorCorrectionLevel.High,
                    _ => QrErrorCorrectionLevel.Medium,
                };
                var status = GetKnobString(values, "Status", "Active") switch
                {
                    "Loading" => QrCodeStatus.Loading,
                    "Expired" => QrCodeStatus.Expired,
                    "Scanned" => QrCodeStatus.Scanned,
                    _ => QrCodeStatus.Active,
                };

                return new QrCode.QrCode
                {
                    Value = val,
                    Size = 188f,
                    ModuleShape = modShape,
                    FinderShape = finderShape,
                    ErrorCorrectionLevel = ecc,
                    Status = status,
                    OnRefresh = () => toasts.Show("QR refreshed", "Generated new sign-in token", ToastTone.Info, 1600),
                };
            },
            values =>
            {
                var attrs = new List<(string, string)>
                {
                    ("Value", GetKnobString(values, "Value", "https://awaui.com/docs")),
                    ("ModuleShape", "QrModuleShape." + GetKnobString(values, "ModuleShape", "Rounded")),
                    ("FinderShape", "QrFinderShape." + GetKnobString(values, "FinderShape", "Rounded")),
                };
                string ecc = GetKnobString(values, "ErrorCorrectionLevel", "Medium");
                if (ecc != "Medium") attrs.Add(("ErrorCorrectionLevel", "QrErrorCorrectionLevel." + ecc));
                string st = GetKnobString(values, "Status", "Active");
                if (st != "Active") attrs.Add(("Status", "QrCodeStatus." + st));
                return "@using AwA.Arc.QrCode\n\n" + FormatAwauiElement("QrCode", attrs);
            },
            values =>
            {
                var props = new List<(string, string)>
                {
                    ("Value", "\"" + EscapeCSharp(GetKnobString(values, "Value", "https://awaui.com/docs")) + "\""),
                    ("ModuleShape", "QrModuleShape." + GetKnobString(values, "ModuleShape", "Rounded")),
                    ("FinderShape", "QrFinderShape." + GetKnobString(values, "FinderShape", "Rounded")),
                };
                string ecc = GetKnobString(values, "ErrorCorrectionLevel", "Medium");
                if (ecc != "Medium") props.Add(("ErrorCorrectionLevel", "QrErrorCorrectionLevel." + ecc));
                string st = GetKnobString(values, "Status", "Active");
                if (st != "Active") props.Add(("Status", "QrCodeStatus." + st));
                return FormatCSharpInitializer("QrCode", props);
            });

        map["qr-code"] = new ComponentPageSpec(
            [
                new ComponentDemoSection(
                    "Playground",
                    "Zero-dependency ISO/IEC 18004 QR Code (Versions 1–40) with Square, Rounded, and Dots modules, finder geometry, and status overlays.",
                    _ => new QrCode.QrCode { Value = "https://awaui.com/docs", Size = 188f, ModuleShape = QrModuleShape.Rounded, FinderShape = QrFinderShape.Rounded },
                    """
                    using AwA.Arc.Qr;
                    using AwA.Arc.QrCode;

                    new QrCode
                    {
                        Value = "https://awaui.com/docs",
                        ModuleShape = QrModuleShape.Rounded,
                        FinderShape = QrFinderShape.Rounded,
                    };
                    """,
                    IsHero: true,
                    Playground: qrPlayground),
                new ComponentDemoSection(
                    "Interactive Payload Builder, Center Icon & SVG Export",
                    "Switch between URL, Wi-Fi, TOTP 2FA, vCard, and Geo payloads, toggle a branded center icon (ECC High), and generate pure SVG markup.",
                    toasts => new Track3QrCodeStudioDemo { Toasts = toasts },
                    """
                    string wifi = QrPayload.WiFi("AwA-Studio", "arc-design-2026");
                    var matrix = QrEncoder.Encode(wifi, QrErrorCorrectionLevel.High);
                    string svg = matrix.ToSvg(new QrSvgOptions { ModuleShape = QrModuleShape.Rounded });
                    """),
                new ComponentDemoSection(
                    "Shapes, custom finder tint & lifecycle status overlays",
                    "Brand corner finder patterns with FinderColor or display Expired / Scanned overlays during sign-in flows.",
                    toasts => new Div
                    {
                        Class = "flex flex-wrap items-center justify-center gap-5",
                        Children =
                        [
                            new QrCode.QrCode
                            {
                                Value = "https://awaui.com",
                                Size = 148f,
                                ModuleShape = QrModuleShape.Dots,
                                FinderShape = QrFinderShape.Circle,
                                FinderColor = Color.Parse("#3B5DC9"),
                            },
                            new QrCode.QrCode
                            {
                                Value = "https://awaui.com/login/session-expired",
                                Size = 148f,
                                Status = QrCodeStatus.Expired,
                                OnRefresh = () => toasts.Show("Session refreshed", "Issued fresh QR token", ToastTone.Info, 1500),
                            },
                            new QrCode.QrCode
                            {
                                Value = "https://awaui.com/login/verified",
                                Size = 148f,
                                Status = QrCodeStatus.Scanned,
                            },
                        ],
                    },
                    """
                    new QrCode { Value = url, ModuleShape = QrModuleShape.Dots, FinderShape = QrFinderShape.Circle, FinderColor = Color.Parse("#3B5DC9") };
                    new QrCode { Value = url, Status = QrCodeStatus.Expired, OnRefresh = () => RefreshToken() };
                    """),
            ],
            [
                new("Value", "string?", "null", "Text, URI, or structured QrPayload string to encode."),
                new("ErrorCorrectionLevel", "QrErrorCorrectionLevel", "Medium", "ISO/IEC 18004 ECC level (Low, Medium, Quartile, High)."),
                new("ModuleShape / FinderShape", "Enums", "Square / Auto", "Geometry for data modules and corner finder patterns."),
                new("CenterContent / IconScale", "Node? / double", "null / 0.22", "Centered logo badge (use High ECC when overlaying icons)."),
                new("Status / OnRefresh", "QrCodeStatus / Action?", "Active / null", "Lifecycle overlays: Active, Loading, Expired, Scanned, Error."),
            ]);

        // 12. GradientMesh (+ Playground!)
        var meshPlayground = new ComponentPlaygroundSpec(
            "GradientMesh",
            [
                new PlaygroundKnob("Mode", PlaygroundKnobKind.Choice, "Editor", Group: "Layout", Choices: s_meshModeChoices),
                new PlaygroundKnob("Grain", PlaygroundKnobKind.Number, 0.28d, Group: "Appearance", Min: 0.0, Max: 0.8, Step: 0.05),
                new PlaygroundKnob("IsAnimated", PlaygroundKnobKind.Switch, false, Group: "Motion"),
            ],
            (values, _) => new GradientMesh.GradientMesh
            {
                Mode = GetKnobString(values, "Mode", "Editor") == "Background" ? GradientMeshMode.Background : GradientMeshMode.Editor,
                Grain = GetKnobDouble(values, "Grain", 0.28d),
                IsAnimated = GetKnobBool(values, "IsAnimated", false),
                Width = 480f,
                Height = 250f,
            },
            values =>
            {
                var attrs = new List<(string, string)>
                {
                    ("Mode", "GradientMeshMode." + GetKnobString(values, "Mode", "Editor")),
                    ("Grain", FormatNumber(GetKnobDouble(values, "Grain", 0.28d))),
                };
                if (GetKnobBool(values, "IsAnimated", false)) attrs.Add(("IsAnimated", "true"));
                return "@using AwA.Arc.GradientMesh\n\n" + FormatAwauiElement("GradientMesh", attrs);
            },
            values =>
            {
                var props = new List<(string, string)>
                {
                    ("Mode", "GradientMeshMode." + GetKnobString(values, "Mode", "Editor")),
                    ("Grain", FormatNumber(GetKnobDouble(values, "Grain", 0.28d))),
                };
                if (GetKnobBool(values, "IsAnimated", false)) props.Add(("IsAnimated", "true"));
                return FormatCSharpInitializer("GradientMesh", props);
            });

        map["gradient-mesh"] = new ComponentPageSpec(
            [
                new ComponentDemoSection(
                    "Playground",
                    "Pure-managed linear-light mesh gradient surface with draggable color handles, film grain, optional drift animation, and CSS/PNG export.",
                    _ => new GradientMesh.GradientMesh { Mode = GradientMeshMode.Editor, Width = 480f, Height = 250f, Grain = 0.28, IsAnimated = false },
                    """
                    using AwA.Arc.GradientMesh;

                    new GradientMesh
                    {
                        Mode = GradientMeshMode.Editor,
                        Grain = 0.28,
                        IsAnimated = false,
                    };
                    """,
                    IsHero: true,
                    Playground: meshPlayground),
                new ComponentDemoSection(
                    "Curated Presets, Drift Toggle & CSS/PNG Export",
                    "Switch curated color palettes, toggle subtle organic drift, or export standalone CSS and 24-bit RGB PNG bytes.",
                    toasts => new Track3GradientMeshStudioDemo { Toasts = toasts },
                    """
                    string css = GradientMeshExporter.GenerateCss(baseColor, points);
                    byte[] png = GradientMeshExporter.EncodePng(320, 180, baseColor, points, grain: 0.22);
                    """),
            ],
            [
                new("Mode", "GradientMeshMode", "Editor", "Interactive Editor with handles & inspector, or pure Background."),
                new("BaseColor / Points", "Color / IReadOnlyList<GradientMeshPoint>?", "Default 5-point", "Base fill and color lobes blended in linear light."),
                new("Grain", "double", "0.3", "Deterministic film grain intensity (0–1)."),
                new("IsAnimated / Speed", "bool / double", "false / 1.0", "Optional gentle orbital drift (off by default for zero idle CPU)."),
                new("OnExported", "Action<GradientMeshExportFormat, string?, byte[]?>?", "null", "Raised when exporting CSS or PNG."),
            ]);

        // 13. Pixel Theme
        map["pixel-theme"] = new ComponentPageSpec(
            [
                new ComponentDemoSection(
                    "Interactive Pixel Theme Preview & Live Toggle",
                    "Preview Sweetie-16 Light and Dark pixel styling side by side with square corners and hard offset shadows — or apply Pixel theme live to the gallery with one-click revert.",
                    toasts => new Track3PixelThemeHeroDemo { Toasts = toasts },
                    """
                    using AwA.Arc.Themes.Pixel;

                    // Enable Sweetie-16 pixel styling
                    ArcThemeManager.Apply(t => t.Pixel(ArcAppearance.Dark));
                    ArcPixelRendering.Apply(root, on: true);

                    // Restore default Arc theme
                    ArcThemeManager.Apply(t => t.ClearPixel());
                    """,
                    IsHero: true),
                new ComponentDemoSection(
                    "Sweetie-16 Light & Dark semantic token matrix",
                    "Inspect every semantic surface, accent, status, and data-visualization series token across both Pixel appearances.",
                    _ =>
                    {
                        Node PaletteCard(string title, ArcPixelPalette pal) => new Div
                        {
                            Class = "flex flex-col gap-3 p-4 border-2",
                            Style = $"background-color:{Oklch.ToCssHex(pal.Surface)};border-color:{Oklch.ToCssHex(pal.Border)};box-shadow:{pal.ShadowRaised};color:{Oklch.ToCssHex(pal.Foreground)};",
                            Children =
                            [
                                new UIText(title) { Class = "text-xs font-bold uppercase tracking-wider" },
                                new Div
                                {
                                    Class = "flex flex-wrap items-center gap-1.5",
                                    Children =
                                    [
                                        MakePixelSwatch("Accent", pal.Accent, pal.Border),
                                        MakePixelSwatch("Success", pal.Success, pal.Border),
                                        MakePixelSwatch("Warning", pal.Warning, pal.Border),
                                        MakePixelSwatch("Danger", pal.Danger, pal.Border),
                                        MakePixelSwatch("S1", pal.Series1, pal.Border),
                                        MakePixelSwatch("S2", pal.Series2, pal.Border),
                                        MakePixelSwatch("S3", pal.Series3, pal.Border),
                                        MakePixelSwatch("S4", pal.Series4, pal.Border),
                                    ],
                                },
                            ],
                        };

                        return new Div
                        {
                            Class = "grid w-full max-w-[640px] grid-cols-1 md:grid-cols-2 gap-5",
                            Children = [PaletteCard("Pixel Light (Sweetie-16)", ArcPixelPresets.Light), PaletteCard("Pixel Dark (Sweetie-16)", ArcPixelPresets.Dark)],
                        };
                    },
                    """
                    var light = ArcPixelPresets.Light;
                    var dark = ArcPixelPresets.Dark;
                    """),
            ],
            [
                new("ArcPixelPresets.Light / Dark", "ArcPixelPalette", "—", "Sweetie-16 inspired light and dark token palettes."),
                new("builder.Pixel(appearance?)", "ArcThemeBuilder", "—", "Applies 0px corners, hard offset shadows, and pixel CSS variables."),
                new("builder.ClearPixel()", "ArcThemeBuilder", "—", "Restores standard Arc rounded theme tokens."),
                new("ArcPixelRendering.Apply(root, on)", "void", "—", "Toggles data-arc-style=\"pixel\" and image-rendering: pixelated."),
            ]);
    }

    // -------------------------------------------------------------------------
    // Track 3 Shared Data & Interactive Demo Components
    // -------------------------------------------------------------------------

    private static Node MakePixelSwatch(string name, Color color, Color border) => new Div
    {
        Class = "flex flex-col items-center gap-1",
        Children =
        [
            new Div
            {
                Class = "size-7 border-2",
                Style = $"background-color:{Oklch.ToCssHex(color)};border-color:{Oklch.ToCssHex(border)};",
            },
            new UIText(name) { Class = "text-[9px] font-mono opacity-80" },
        ],
    };

    private static List<WindObservation> BuildCoastalWindObservations()
    {
        var observations = new List<WindObservation>(240);
        double[] dirs = [0, 22.5, 45, 67.5, 90, 135, 180, 202.5, 225, 247.5, 270, 270, 292.5, 292.5, 315, 337.5];
        for (int i = 0; i < 240; i++)
        {
            double dir = dirs[(i * 3 + (i / 7)) % dirs.Length];
            double spd = i % 16 == 0 ? 0.2 : 1.0 + ((i * 7 + (i % 5) * 2) % 12);
            observations.Add(new WindObservation(dir, spd));
        }
        return observations;
    }

    private sealed partial class Track3ActivityHeatmapHeroDemo : Component
    {
        private static readonly IReadOnlyList<ActivityDay> s_days = BuildDays();
        private readonly State<string> _weekStart = new("monday");
        private readonly State<string> _selected = new("Click any day cell or intensity legend swatch to filter.");

        public ToastStore? Toasts { get; set; }

        private static IReadOnlyList<ActivityDay> BuildDays()
        {
            var start = new DateOnly(2026, 4, 6);
            var list = new List<ActivityDay>(182);
            for (int i = 0; i < 182; i++)
            {
                var date = start.AddDays(i);
                int dow = (int)date.DayOfWeek;
                double v = (dow == 0 || dow == 6)
                    ? (i % 4 == 0 ? 2 : 0)
                    : ((i * 7 + (i % 5) * 3) % 15);
                if (i % 13 == 0) v = 0;
                list.Add(new ActivityDay(date, v));
            }
            return list;
        }

        protected override Node Build()
        {
            return new Div
            {
                Class = "flex flex-col items-center gap-3",
                Children =
                [
                    new Div
                    {
                        Class = "flex w-full items-center justify-between gap-2",
                        Children =
                        [
                            new UIText(_selected.Value) { Class = "text-xs text-secondary" },
                            new SegmentedControl
                            {
                                Size = ControlSize.Small,
                                Value = _weekStart.Value,
                                ValueChanged = v => _weekStart.Value = v,
                                Options = [new("monday", "Mon start"), new("sunday", "Sun start")],
                            },
                        ],
                    },
                    new ActivityHeatmap
                    {
                        Title = "Repository commits",
                        Description = "26-week rolling contribution calendar",
                        FirstDayOfWeek = _weekStart.Value == "sunday" ? DayOfWeek.Sunday : DayOfWeek.Monday,
                        Days = s_days,
                        OnDateSelected = sel =>
                        {
                            _selected.Value = $"{sel.Date:MMM d, yyyy}: {sel.Count:0} commit(s) · intensity L{sel.Level}";
                            Toasts?.Show($"{sel.Date:MMM d}", $"{sel.Count:0} commit(s)", ToastTone.Info, 1400);
                        },
                    },
                ],
            };
        }
    }

    private sealed partial class Track3BrushChartHeroDemo : Component
    {
        private static readonly DateTimeOffset s_origin = new(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);
        private static readonly BrushSeries[] s_series = BuildSeries();
        private readonly State<bool> _showArea = new(true);
        private readonly State<string> _windowText = new("Drag or resize the overview brush strip below to zoom.");

        private static BrushSeries[] BuildSeries()
        {
            var api = new List<BrushPoint>(60);
            var edge = new List<BrushPoint>(60);
            for (int i = 0; i < 60; i++)
            {
                var d = s_origin.AddDays(i * 2);
                api.Add(new BrushPoint(d, 52 + Math.Sin(i * 0.28) * 22 + i * 0.65));
                edge.Add(new BrushPoint(d, 34 + Math.Cos(i * 0.22) * 14 + i * 0.45));
            }
            return [new BrushSeries("API Gateway", api), new BrushSeries("Edge Cache", edge)];
        }

        protected override Node Build()
        {
            return new Div
            {
                Class = "flex flex-col items-center gap-3",
                Children =
                [
                    new Div
                    {
                        Class = "flex w-full items-center justify-between gap-2 text-xs",
                        Children =
                        [
                            new UIText(_windowText.Value) { Class = "text-secondary" },
                            new ArcButton
                            {
                                Size = ControlSize.Small,
                                Variant = ButtonVariant.Ghost,
                                OnClick = _ => _showArea.Value = !_showArea.Value,
                                Children = [new UIText(_showArea.Value ? "Area: On" : "Area: Off")],
                            },
                        ],
                    },
                    new BrushChart
                    {
                        Title = "Request throughput (k req/min)",
                        Series = s_series,
                        Annotations =
                        [
                            new ChartAnnotation(s_origin.AddDays(34), "v2.0 launch"),
                            new ChartAnnotation(s_origin.AddDays(76), "EU PoP cutover"),
                        ],
                        ShowArea = _showArea.Value,
                        InitialStartFraction = 0.18,
                        InitialEndFraction = 0.82,
                        OnRangeChanged = range => _windowText.Value = $"Window: {range.Start:MMM d} → {range.End:MMM d, yyyy} ({(int)range.Span.TotalDays} days)",
                    },
                ],
            };
        }
    }

    private sealed partial class Track3RidgelineHeroDemo : Component
    {
        private static readonly RidgelineSeries[] s_series =
        [
            new RidgelineSeries("us-east", "us-east", [14, 16, 18, 19, 20, 21, 22, 24, 25, 27, 29, 31, 33, 36, 20, 22, 23, 25, 21, 24]),
            new RidgelineSeries("us-west", "us-west", [20, 22, 24, 25, 27, 28, 30, 32, 34, 37, 40, 44, 26, 28, 29, 31, 27, 30, 33, 35]),
            new RidgelineSeries("eu-west", "eu-west", [28, 31, 34, 36, 38, 40, 42, 44, 47, 52, 58, 35, 37, 39, 41, 43, 33, 36, 40, 45]),
            new RidgelineSeries("ap-south", "ap-south", [42, 46, 49, 52, 55, 58, 62, 66, 71, 78, 84, 51, 54, 57, 60, 64, 48, 53, 59, 68]),
        ];

        private readonly State<string> _overlap = new("1.65");
        private readonly State<bool> _showMedian = new(true);
        private readonly State<string> _pinned = new("Click a ridge to pin its median and quartile range.");

        protected override Node Build()
        {
            double ov = double.TryParse(_overlap.Value, NumberStyles.Float, CultureInfo.InvariantCulture, out double d) ? d : 1.65;
            return new Div
            {
                Class = "flex flex-col items-center gap-3",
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
                                Value = _overlap.Value,
                                ValueChanged = v => _overlap.Value = v,
                                Options = [new("1.1", "Low overlap"), new("1.65", "Balanced"), new("2.2", "Dense")],
                            },
                            new ArcButton
                            {
                                Size = ControlSize.Small,
                                Variant = ButtonVariant.Ghost,
                                OnClick = _ => _showMedian.Value = !_showMedian.Value,
                                Children = [new UIText(_showMedian.Value ? "Medians: On" : "Medians: Off")],
                            },
                        ],
                    },
                    new Ridgeline
                    {
                        Title = "API latency distributions (ms)",
                        Overlap = ov,
                        ShowMedian = _showMedian.Value,
                        FormatValue = v => $"{v:0} ms",
                        Series = s_series,
                        OnActiveChanged = (_, series) =>
                        {
                            if (series is null)
                            {
                                _pinned.Value = "Click a ridge to pin its median and quartile range.";
                            }
                            else
                            {
                                var st = RidgelineStats.Of(series.Values);
                                _pinned.Value = $"{series.Label}: Q1={st.Q1:0}ms · Median={st.Median:0}ms · Q3={st.Q3:0}ms (n={st.Count})";
                            }
                        },
                    },
                    new UIText(_pinned.Value) { Class = "font-mono text-xs text-secondary" },
                ],
            };
        }
    }

    private sealed partial class Track3SlopeChartHeroDemo : Component
    {
        private readonly State<string> _pinned = new("Click any line or label to pin its Q1 → Q4 change.");

        protected override Node Build()
        {
            return new Div
            {
                Class = "flex flex-col items-center gap-3",
                Children =
                [
                    new SlopeChart
                    {
                        Title = "Quarterly package adoption (%)",
                        StartLabel = "Q1 2026",
                        EndLabel = "Q4 2026",
                        FormatValue = v => $"{v:0}%",
                        Items =
                        [
                            new SlopeItem("core", "Core UI", 42, 74),
                            new SlopeItem("charts", "Charts", 31, 58),
                            new SlopeItem("editor", "Code Editor", 58, 49),
                            new SlopeItem("mobile", "Mobile Kit", 22, 46),
                            new SlopeItem("qr", "QrCode", 16, 38),
                        ],
                        OnActiveChanged = (_, item) =>
                        {
                            if (item is null) _pinned.Value = "Click any line or label to pin its Q1 → Q4 change.";
                            else
                            {
                                double delta = item.End - item.Start;
                                _pinned.Value = $"{item.Label}: {item.Start:0}% → {item.End:0}% ({(delta >= 0 ? "+" : "")}{delta:0} pts)";
                            }
                        },
                    },
                    new UIText(_pinned.Value) { Class = "text-xs text-secondary" },
                ],
            };
        }
    }

    private sealed partial class Track3StreamgraphBaselineDemo : Component
    {
        private readonly State<string> _mode = new("Silhouette");

        protected override Node Build()
        {
            var offset = _mode.Value switch
            {
                "Wiggle" => StreamOffset.Wiggle,
                "Zero" => StreamOffset.Zero,
                _ => StreamOffset.Silhouette,
            };

            return new Div
            {
                Class = "flex flex-col items-center gap-3",
                Children =
                [
                    new SegmentedControl
                    {
                        Size = ControlSize.Small,
                        Value = _mode.Value,
                        ValueChanged = v => _mode.Value = v,
                        Options = [new("Wiggle", "Wiggle"), new("Silhouette", "Silhouette"), new("Zero", "Zero")],
                    },
                    new Streamgraph
                    {
                        Title = "Support volume by category",
                        Offset = offset,
                        Labels = ["Q1", "Q2", "Q3", "Q4", "Q5", "Q6", "Q7", "Q8"],
                        Series =
                        [
                            new StreamSeries("billing", "Billing", [18, 24, 21, 29, 34, 26, 22, 27]),
                            new StreamSeries("auth", "Auth & SSO", [14, 19, 26, 22, 18, 25, 31, 24]),
                            new StreamSeries("perf", "Performance", [10, 12, 16, 24, 29, 23, 19, 17]),
                            new StreamSeries("docs", "Docs", [8, 11, 13, 15, 14, 18, 16, 20]),
                        ],
                    },
                ],
            };
        }
    }

    private sealed partial class Track3TreemapHeroDemo : Component
    {
        private static readonly TreemapNode s_root = new("root", "AwA.Arc Ecosystem", Children:
        [
            new TreemapNode("ui", "UI Core (KB)", Children:
            [
                new TreemapNode("layout", "Layout & Panels", 142),
                new TreemapNode("inputs", "Forms & Pickers", 198),
                new TreemapNode("tables", "Tables & Grids", 164),
                new TreemapNode("overlays", "Overlays & Motion", 118),
            ]),
            new TreemapNode("charts", "Data Visualization", Children:
            [
                new TreemapNode("core-charts", "Core 7 Charts", 136),
                new TreemapNode("adv-charts", "Advanced Charts", 184),
                new TreemapNode("illustrations", "Illustrations", 78),
            ]),
            new TreemapNode("packages", "Standalone Packages", Children:
            [
                new TreemapNode("qr", "AwA.Arc.QrCode", 46),
                new TreemapNode("mesh", "GradientMesh", 62),
                new TreemapNode("pixel", "Themes.Pixel", 24),
            ]),
        ]);

        private readonly State<string> _focus = new("Focused: AwA.Arc Ecosystem (click any group to drill in)");

        protected override Node Build()
        {
            return new Div
            {
                Class = "flex flex-col items-center gap-3",
                Children =
                [
                    new Treemap
                    {
                        Title = "Package bundle footprint (KB)",
                        Description = "Click a branch tile to drill down; click breadcrumbs to climb back",
                        RootNode = s_root,
                        FormatValue = v => $"{v:0} KB",
                        OnFocusedNodeChanged = (id, node) =>
                        {
                            _focus.Value = node is null
                                ? $"Focused: {id}"
                                : $"Focused: {node.Label} ({id})";
                        },
                    },
                    new UIText(_focus.Value) { Class = "text-xs text-secondary" },
                ],
            };
        }
    }

    private sealed partial class Track3WaffleChartHeroDemo : Component
    {
        private readonly State<string> _dataset = new("deploy");
        private readonly State<string> _isolated = new("Click a legend chip or tile to isolate a category.");

        protected override Node Build()
        {
            (string title, WaffleCategory[] cats) = _dataset.Value switch
            {
                "energy" => ("Grid Electricity Mix (%)", new WaffleCategory[]
                {
                    new("solar", "Solar", 34),
                    new("wind", "Wind", 28),
                    new("hydro", "Hydro", 21),
                    new("nuclear", "Nuclear", 12),
                    new("storage", "Battery", 5),
                }),
                "spend" => ("Engineering Time Allocation (%)", new WaffleCategory[]
                {
                    new("feat", "Product features", 46),
                    new("perf", "Performance & AOT", 22),
                    new("docs", "Docs & Gallery", 18),
                    new("ops", "CI & Infra", 14),
                }),
                _ => ("Active Deployment Targets (%)", new WaffleCategory[]
                {
                    new("desktop", "Desktop", 48),
                    new("web", "WebAssembly", 29),
                    new("mobile", "Mobile", 16),
                    new("embedded", "Embedded", 7),
                }),
            };

            return new Div
            {
                Class = "flex flex-col items-center gap-3",
                Children =
                [
                    new SegmentedControl
                    {
                        Size = ControlSize.Small,
                        Value = _dataset.Value,
                        ValueChanged = v => _dataset.Value = v,
                        Options = [new("deploy", "Deployments"), new("energy", "Clean Energy"), new("spend", "Time Mix")],
                    },
                    new WaffleChart
                    {
                        Title = title,
                        Description = "Each tile equals 1% via largest-remainder allocation",
                        Categories = cats,
                        OnActiveChanged = (_, cat) =>
                        {
                            _isolated.Value = cat is null
                                ? "Click a legend chip or tile to isolate a category."
                                : $"Isolated: {cat.Label} ({cat.Value:0}%)";
                        },
                    },
                    new UIText(_isolated.Value) { Class = "text-xs text-secondary" },
                ],
            };
        }
    }

    private sealed partial class Track3BeeswarmHeroDemo : Component
    {
        private static readonly BeeswarmCategory[] s_cats =
        [
            new BeeswarmCategory("pass", "Passed"),
            new BeeswarmCategory("retry", "Retried"),
            new BeeswarmCategory("cached", "Cache Hit"),
        ];

        private static readonly BeeswarmItem[] s_items =
        [
            new BeeswarmItem("b01", "linux-x64 #101", "cached", 14, "CI"),
            new BeeswarmItem("b02", "linux-x64 #102", "pass", 28, "CI"),
            new BeeswarmItem("b03", "linux-arm64 #103", "pass", 31, "CI"),
            new BeeswarmItem("b04", "macos-arm64 #104", "pass", 35, "CI"),
            new BeeswarmItem("b05", "macos-arm64 #105", "pass", 37, "CI"),
            new BeeswarmItem("b06", "win-x64 #106", "retry", 56, "CI"),
            new BeeswarmItem("b07", "win-x64 #107", "pass", 42, "CI"),
            new BeeswarmItem("b08", "wasm #201", "pass", 41, "Release"),
            new BeeswarmItem("b09", "aot-linux #202", "pass", 62, "Release"),
            new BeeswarmItem("b10", "aot-macos #203", "pass", 68, "Release"),
            new BeeswarmItem("b11", "docker #204", "retry", 84, "Release"),
            new BeeswarmItem("b12", "nuget #205", "cached", 22, "Release"),
            new BeeswarmItem("b13", "bench-full #301", "pass", 95, "Nightly"),
            new BeeswarmItem("b14", "fuzz-suite #302", "pass", 118, "Nightly"),
            new BeeswarmItem("b15", "e2e-gallery #303", "retry", 142, "Nightly"),
            new BeeswarmItem("b16", "smoke-fast #304", "cached", 19, "Nightly"),
        ];

        private readonly State<string> _scale = new("linear");
        private readonly State<bool> _showMedian = new(true);
        private readonly State<string> _brushInfo = new("Drag horizontally across the plot to brush a duration range.");

        public ToastStore? Toasts { get; set; }

        protected override Node Build()
        {
            return new Div
            {
                Class = "flex flex-col items-center gap-3",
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
                                Value = _scale.Value,
                                ValueChanged = v => _scale.Value = v,
                                Options = [new("linear", "Linear"), new("log", "Logarithmic")],
                            },
                            new ArcButton
                            {
                                Size = ControlSize.Small,
                                Variant = ButtonVariant.Ghost,
                                OnClick = _ => _showMedian.Value = !_showMedian.Value,
                                Children = [new UIText(_showMedian.Value ? "Medians: On" : "Medians: Off")],
                            },
                        ],
                    },
                    new Beeswarm
                    {
                        Title = "Pipeline build durations (sec)",
                        Scale = _scale.Value == "log" ? BeeswarmScale.Log : BeeswarmScale.Linear,
                        ShowMedian = _showMedian.Value,
                        FormatValue = v => $"{v:0}s",
                        Categories = s_cats,
                        Items = s_items,
                        OnItemInvoked = item =>
                        {
                            if (item is not null)
                            {
                                Toasts?.Show(item.Label, $"{item.Value:0}s ({item.Category})", ToastTone.Info, 1500);
                            }
                        },
                        OnBrushChanged = (range, matched) =>
                        {
                            _brushInfo.Value = range is { } r
                                ? $"Brushed [{r.Start:0}s – {r.End:0}s]: {matched.Count} build(s)"
                                : "Drag horizontally across the plot to brush a duration range.";
                        },
                    },
                    new UIText(_brushInfo.Value) { Class = "font-mono text-xs text-secondary" },
                ],
            };
        }
    }

    private sealed partial class Track3ChordDiagramHeroDemo : Component
    {
        private readonly State<string> _active = new("Click any service arc or legend pill to spotlight its bilateral flows.");

        protected override Node Build()
        {
            return new Div
            {
                Class = "flex flex-col items-center gap-3",
                Children =
                [
                    new ChordDiagram
                    {
                        Title = "Cross-service RPC calls (k/min)",
                        FormatValue = v => $"{v:0}k",
                        Groups =
                        [
                            new ChordGroup("gateway", "Gateway"),
                            new ChordGroup("auth", "Auth"),
                            new ChordGroup("billing", "Billing"),
                            new ChordGroup("search", "Search"),
                            new ChordGroup("notify", "Notify"),
                        ],
                        Matrix =
                        [
                            [0, 48, 36, 54, 18],
                            [14, 0, 22, 12, 28],
                            [10, 18, 0, 8, 42],
                            [22, 10, 6, 0, 14],
                            [8, 16, 20, 9, 0],
                        ],
                        OnActiveGroupChanged = (_, grp) =>
                        {
                            _active.Value = grp is null
                                ? "Click any service arc or legend pill to spotlight its bilateral flows."
                                : $"Spotlighted service: {grp.Label}";
                        },
                    },
                    new UIText(_active.Value) { Class = "text-xs text-secondary" },
                ],
            };
        }
    }

    private sealed partial class Track3WindRoseHeroDemo : Component
    {
        private static readonly List<WindObservation> s_obs = BuildCoastalWindObservations();
        private readonly State<string> _sectors = new("16");
        private readonly State<string> _axis = new("percent");
        private readonly State<string> _picked = new("Click any compass petal to inspect direction share.");

        protected override Node Build()
        {
            int sectorCount = _sectors.Value == "8" ? 8 : 16;
            var axisMode = _axis.Value == "count" ? WindRoseRadialAxis.Count : WindRoseRadialAxis.Percent;
            var binned = WindRoseBinning.Bin(s_obs, sectorCount: sectorCount);

            return new Div
            {
                Class = "flex flex-col items-center gap-3",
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
                                Value = _sectors.Value,
                                ValueChanged = v => _sectors.Value = v,
                                Options = [new("8", "8 sectors"), new("16", "16 sectors")],
                            },
                            new SegmentedControl
                            {
                                Size = ControlSize.Small,
                                Value = _axis.Value,
                                ValueChanged = v => _axis.Value = v,
                                Options = [new("percent", "Percent (%)"), new("count", "Count (n)")],
                            },
                        ],
                    },
                    new WindRoseChart
                    {
                        Title = "Coastal station wind rose",
                        Description = $"{sectorCount}-sector distribution · {binned.Total} observations ({binned.Calm:0} calm)",
                        Rows = binned.Rows,
                        Calm = binned.Calm,
                        SectorCount = sectorCount,
                        RadialAxis = axisMode,
                        OnSectorSelected = sec =>
                        {
                            _picked.Value = sec is null
                                ? "Click any compass petal to inspect direction share."
                                : $"{sec.Label} ({sec.Direction:0.#}°): {sec.Total:0} obs ({sec.Share * 100.0:0.0}% share)";
                        },
                    },
                    new UIText(_picked.Value) { Class = "font-mono text-xs text-secondary" },
                ],
            };
        }
    }

    private sealed partial class Track3QrCodeStudioDemo : Component
    {
        private readonly State<string> _kind = new("wifi");
        private readonly State<string> _customUrl = new("https://awaui.com/components/qr-code");
        private readonly State<bool> _centerBadge = new(true);
        private readonly State<string> _svgInfo = new("");

        public ToastStore? Toasts { get; set; }

        private string ResolvePayload() => _kind.Value switch
        {
            "url" => string.IsNullOrWhiteSpace(_customUrl.Value) ? "https://awaui.com" : _customUrl.Value,
            "totp" => QrPayload.Totp("AwA.Arc", "ada@awaui.com", "JBSWY3DPEHPK3PXP"),
            "vcard" => QrPayload.VCard("Ada Lovelace", phone: "+41445550199", email: "ada@awaui.com", organization: "Arc Labs", title: "Maintainer"),
            "geo" => QrPayload.Geo(47.3769, 8.5417),
            _ => QrPayload.WiFi("AwA-Studio", "arc-design-2026"),
        };

        protected override Node Build()
        {
            string payload = ResolvePayload();
            return new Div
            {
                Class = "grid w-full max-w-[640px] grid-cols-1 md:grid-cols-[minmax(0,1fr)_210px] gap-5 items-center",
                Children =
                [
                    new Div
                    {
                        Class = "flex flex-col gap-3",
                        Children =
                        [
                            new SegmentedControl
                            {
                                Size = ControlSize.Small,
                                Value = _kind.Value,
                                ValueChanged = v => _kind.Value = v,
                                Options =
                                [
                                    new("wifi", "Wi-Fi"),
                                    new("url", "URL"),
                                    new("totp", "TOTP"),
                                    new("vcard", "vCard"),
                                    new("geo", "Geo"),
                                ],
                            },
                            _kind.Value == "url"
                                ? new ArcInput
                                {
                                    Value = _customUrl.Value,
                                    ValueChanged = v => _customUrl.Value = v,
                                    Placeholder = "Enter any URL or text...",
                                }
                                : new Div
                                {
                                    Class = "rounded-control border border-border-subtle bg-surface px-3 py-2 font-mono text-[11px] text-secondary break-all",
                                    Children = [new UIText(payload)],
                                },
                            new Div
                            {
                                Class = "flex flex-wrap items-center gap-2",
                                Children =
                                [
                                    new ArcButton
                                    {
                                        Size = ControlSize.Small,
                                        Variant = ButtonVariant.Secondary,
                                        OnClick = _ => _centerBadge.Value = !_centerBadge.Value,
                                        Children = [new UIText(_centerBadge.Value ? "Center icon: On" : "Center icon: Off")],
                                    },
                                    new ArcButton
                                    {
                                        Size = ControlSize.Small,
                                        Variant = ButtonVariant.Primary,
                                        OnClick = _ =>
                                        {
                                            var matrix = QrEncoder.Encode(payload, QrErrorCorrectionLevel.High);
                                            string svg = matrix.ToSvg(new QrSvgOptions
                                            {
                                                ModuleShape = QrModuleShape.Rounded,
                                                FinderShape = QrFinderShape.Rounded,
                                                FinderColor = "#3B5DC9",
                                            });
                                            _svgInfo.Value = $"Exported SVG: Version {matrix.Version} ({matrix.Size}×{matrix.Size} modules) · {svg.Length:N0} chars";
                                            Toasts?.Show("SVG exported", $"{svg.Length:N0} characters generated", ToastTone.Success, 1600);
                                        },
                                        Children = [new UIText("Export SVG")],
                                    },
                                ],
                            },
                            string.IsNullOrEmpty(_svgInfo.Value)
                                ? new Fragment([])
                                : new UIText(_svgInfo.Value) { Class = "font-mono text-[11px] text-accent" },
                        ],
                    },
                    new Div
                    {
                        Class = "flex justify-center",
                        Children =
                        [
                            new QrCode.QrCode
                            {
                                Value = payload,
                                Size = 188f,
                                ErrorCorrectionLevel = QrErrorCorrectionLevel.High,
                                ModuleShape = QrModuleShape.Rounded,
                                FinderShape = QrFinderShape.Rounded,
                                FinderColor = Color.Parse("#3B5DC9"),
                                CenterContent = _centerBadge.Value
                                    ? new Div
                                    {
                                        Class = "flex size-8 items-center justify-center rounded-lg bg-accent text-xs font-bold text-white shadow-resting",
                                        Children = [new UIText("A")],
                                    }
                                    : null,
                            },
                        ],
                    },
                ],
            };
        }
    }

    private sealed partial class Track3GradientMeshStudioDemo : Component
    {
        private readonly State<string> _preset = new("aurora");
        private readonly State<bool> _animated = new(false);
        private readonly State<string> _exportSummary = new("");

        public ToastStore? Toasts { get; set; }

        private (Color Base, GradientMeshPoint[] Points, double Grain) ResolvePreset() => _preset.Value switch
        {
            "sunrise" => (
                Color.Parse("#FFF4E6"),
                [
                    new GradientMeshPoint(Color.Parse("#FF6B6B"), 0.22, 0.28, 0.72, "Coral"),
                    new GradientMeshPoint(Color.Parse("#FFD166"), 0.78, 0.24, 0.68, "Amber"),
                    new GradientMeshPoint(Color.Parse("#F78C6B"), 0.55, 0.78, 0.70, "Peach"),
                    new GradientMeshPoint(Color.Parse("#EF476F"), 0.18, 0.80, 0.62, "Rose"),
                ],
                0.24),
            "indigo" => (
                Color.Parse("#0F172A"),
                [
                    new GradientMeshPoint(Color.Parse("#3B82F6"), 0.20, 0.30, 0.75, "Cobalt"),
                    new GradientMeshPoint(Color.Parse("#8B5CF6"), 0.76, 0.26, 0.70, "Violet"),
                    new GradientMeshPoint(Color.Parse("#06B6D4"), 0.68, 0.78, 0.68, "Cyan"),
                    new GradientMeshPoint(Color.Parse("#EC4899"), 0.25, 0.82, 0.60, "Magenta"),
                ],
                0.32),
            _ => (
                Color.Parse("#EEF6FF"),
                [
                    new GradientMeshPoint(Color.Parse("#38BDF8"), 0.18, 0.25, 0.74, "Sky"),
                    new GradientMeshPoint(Color.Parse("#34D399"), 0.80, 0.30, 0.70, "Mint"),
                    new GradientMeshPoint(Color.Parse("#818CF8"), 0.52, 0.78, 0.72, "Periwinkle"),
                    new GradientMeshPoint(Color.Parse("#A78BFA"), 0.16, 0.76, 0.64, "Lavender"),
                ],
                0.20),
        };

        protected override Node Build()
        {
            var (baseColor, points, grain) = ResolvePreset();
            return new Div
            {
                Class = "flex w-full max-w-[560px] flex-col items-center gap-3",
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
                                Value = _preset.Value,
                                ValueChanged = v => _preset.Value = v,
                                Options = [new("aurora", "Aurora"), new("sunrise", "Sunrise"), new("indigo", "Midnight")],
                            },
                            new ArcButton
                            {
                                Size = ControlSize.Small,
                                Variant = ButtonVariant.Secondary,
                                OnClick = _ => _animated.Value = !_animated.Value,
                                Children = [new UIText(_animated.Value ? "Drift: On" : "Drift: Off")],
                            },
                            new ArcButton
                            {
                                Size = ControlSize.Small,
                                Variant = ButtonVariant.Ghost,
                                OnClick = _ =>
                                {
                                    string css = GradientMeshExporter.GenerateCss(baseColor, points);
                                    var renderPts = points.Select(p => GradientMeshRenderPoint.Create(p.X, p.Y, p.Spread, 1.0, p.Color)).ToArray();
                                    byte[] png = GradientMeshExporter.EncodePng(240, 140, baseColor, renderPts, (float)grain);
                                    _exportSummary.Value = $"CSS: {css.Length} chars · 240×140 PNG: {png.Length:N0} bytes";
                                    Toasts?.Show("Mesh exported", _exportSummary.Value, ToastTone.Success, 1800);
                                },
                                Children = [new UIText("Export CSS & PNG")],
                            },
                        ],
                    },
                    new GradientMesh.GradientMesh
                    {
                        Mode = GradientMeshMode.Background,
                        BaseColor = baseColor,
                        Points = points,
                        Grain = grain,
                        IsAnimated = _animated.Value,
                        Width = 520f,
                        Height = 220f,
                    },
                    string.IsNullOrEmpty(_exportSummary.Value)
                        ? new Fragment([])
                        : new UIText(_exportSummary.Value) { Class = "font-mono text-xs text-secondary" },
                ],
            };
        }
    }

    private sealed partial class Track3PixelThemeHeroDemo : Component
    {
        private readonly State<string> _previewMode = new("dark");
        private readonly State<bool> _globalApplied = new(false);

        public ToastStore? Toasts { get; set; }

        protected override Node Build()
        {
            var pal = _previewMode.Value == "light" ? ArcPixelPresets.Light : ArcPixelPresets.Dark;

            return new Div
            {
                Class = "flex w-full max-w-[600px] flex-col gap-4",
                Children =
                [
                    new Div
                    {
                        Class = "flex flex-wrap items-center justify-between gap-2",
                        Children =
                        [
                            new SegmentedControl
                            {
                                Size = ControlSize.Small,
                                Value = _previewMode.Value,
                                ValueChanged = v => _previewMode.Value = v,
                                Options = [new("light", "Pixel Light"), new("dark", "Pixel Dark")],
                            },
                            new ArcButton
                            {
                                Size = ControlSize.Small,
                                Variant = _globalApplied.Value ? ButtonVariant.Danger : ButtonVariant.Primary,
                                OnClick = _ =>
                                {
                                    if (_globalApplied.Value)
                                    {
                                        ArcThemeManager.Apply(t => t.ClearPixel());
                                        _globalApplied.Value = false;
                                        Toasts?.Show("Restored default theme", "ClearPixel() applied", ToastTone.Info, 1600);
                                    }
                                    else
                                    {
                                        var app = _previewMode.Value == "light" ? ArcAppearance.Light : ArcAppearance.Dark;
                                        ArcThemeManager.Apply(t => t.Pixel(app));
                                        _globalApplied.Value = true;
                                        Toasts?.Show("Pixel theme active", $"Sweetie-16 ({app}) applied globally", ToastTone.Success, 1800);
                                    }
                                },
                                Children = [new UIText(_globalApplied.Value ? "Restore default Arc theme" : "Apply Pixel theme live")],
                            },
                        ],
                    },
                    new Div
                    {
                        Class = "flex flex-col gap-3 border-2 p-5",
                        Style = $"background-color:{Oklch.ToCssHex(pal.Background)};border-color:{Oklch.ToCssHex(pal.Border)};box-shadow:{pal.ShadowRaised};color:{Oklch.ToCssHex(pal.Foreground)};border-radius:0px;",
                        Children =
                        [
                            new Div
                            {
                                Class = "flex items-center justify-between border-b-2 pb-2",
                                Style = $"border-color:{Oklch.ToCssHex(pal.BorderSubtle)};",
                                Children =
                                [
                                    new UIText("ARC PIXEL WORKBENCH") { Class = "font-mono text-xs font-bold tracking-widest" },
                                    new Span("0PX · HARD SHADOW")
                                    {
                                        Class = "px-2 py-0.5 font-mono text-[10px] font-bold border-2",
                                        Style = $"background-color:{Oklch.ToCssHex(pal.Accent)};color:{Oklch.ToCssHex(pal.AccentForeground)};border-color:{Oklch.ToCssHex(pal.Border)};",
                                    },
                                ],
                            },
                            new UIText("Square corners, zero-blur offset shadows, crisp 1-bit pixel edges, and Sweetie-16 contrast ramps.")
                            {
                                Class = "font-mono text-xs leading-relaxed",
                                Style = $"color:{Oklch.ToCssHex(pal.TextSecondary)};",
                            },
                            new Div
                            {
                                Class = "flex flex-wrap items-center gap-3 pt-1",
                                Children =
                                [
                                    new Div
                                    {
                                        Class = "px-3 py-1.5 font-mono text-xs font-bold border-2",
                                        Style = $"background-color:{Oklch.ToCssHex(pal.Accent)};color:{Oklch.ToCssHex(pal.AccentForeground)};border-color:{Oklch.ToCssHex(pal.Border)};box-shadow:{pal.ShadowResting};",
                                        Children = [new UIText("PLAY DEMO")],
                                    },
                                    new Div
                                    {
                                        Class = "px-3 py-1.5 font-mono text-xs font-bold border-2",
                                        Style = $"background-color:{Oklch.ToCssHex(pal.SurfaceRaised)};color:{Oklch.ToCssHex(pal.Foreground)};border-color:{Oklch.ToCssHex(pal.Border)};box-shadow:{pal.ShadowResting};",
                                        Children = [new UIText("INSPECT TOKENS")],
                                    },
                                    new Div
                                    {
                                        Class = "px-2.5 py-1 font-mono text-[11px] font-bold border-2",
                                        Style = $"background-color:{Oklch.ToCssHex(pal.SuccessSubtle)};color:{Oklch.ToCssHex(pal.Success)};border-color:{Oklch.ToCssHex(pal.Success)};",
                                        Children = [new UIText("PASS 100%")],
                                    },
                                ],
                            },
                        ],
                    },
                ],
            };
        }
    }
}
