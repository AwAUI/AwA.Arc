using System;
using System.Collections.Generic;
using AwA.Arc.AdvancedCharts;
using AwA.Arc.GradientMesh;
using AwA.Arc.Qr;
using AwA.Arc.QrCode;
using AwA.Arc.Themes.Pixel;
using AwAUI;
using AwAUI.UI;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Gallery.Catalog;

public static partial class ComponentDemoRegistry
{
    static partial void RegisterTrack3(Dictionary<string, ComponentPageSpec> map)
    {
        // 1. ActivityHeatmap
        map["activity-heatmap"] = new ComponentPageSpec(
            [
                new ComponentDemoSection(
                    "Preview",
                    "7-row contribution calendar with 5 intensity levels, interactive legend level filter, and day selection.",
                    _ =>
                    {
                        var start = new DateOnly(2025, 1, 6);
                        var days = new List<ActivityDay>(140);
                        for (int i = 0; i < 140; i++)
                        {
                            double v = (i * 7 + (i % 5) * 3) % 13;
                            if (i % 6 == 0) v = 0;
                            days.Add(new ActivityDay(start.AddDays(i), v));
                        }
                        return new ActivityHeatmap
                        {
                            Title = "Repository commits",
                            Description = "20-week rolling contribution calendar",
                            Days = days,
                        };
                    },
                    """
                    new ActivityHeatmap
                    {
                        Title = "Repository commits",
                        Days = days,
                        OnDateSelected = sel => Console.WriteLine($"{sel.Date}: {sel.Count}"),
                    };
                    """,
                    IsHero: true),
            ],
            [
                new("Days", "IReadOnlyList<ActivityDay>", "[]", "Calendar day counts mapped into a 7-row week grid."),
                new("FirstDayOfWeek", "DayOfWeek", "Monday", "First weekday row at the top of the calendar."),
                new("Thresholds", "IReadOnlyList<double>?", "null", "Optional 3 custom breakpoints separating levels 1–4."),
                new("OnDateSelected", "Action<ActivityHeatmapSelection>?", "null", "Raised when the user clicks a day cell."),
            ]);

        // 2. BrushChart
        map["brush-chart"] = new ComponentPageSpec(
            [
                new ComponentDemoSection(
                    "Preview",
                    "Focus time-series plot synced to a draggable overview brush strip with event annotations.",
                    _ =>
                    {
                        var origin = new DateTimeOffset(2025, 1, 1, 0, 0, 0, TimeSpan.Zero);
                        var ptsA = new List<BrushPoint>(40);
                        var ptsB = new List<BrushPoint>(40);
                        for (int i = 0; i < 40; i++)
                        {
                            var d = origin.AddDays(i * 3);
                            ptsA.Add(new BrushPoint(d, 48 + Math.Sin(i * 0.35) * 24 + i * 0.6));
                            ptsB.Add(new BrushPoint(d, 32 + Math.Cos(i * 0.28) * 16 + i * 0.4));
                        }
                        return new BrushChart
                        {
                            Title = "Request throughput",
                            Description = "Drag the overview window to zoom into a time range",
                            Series = [new BrushSeries("API", ptsA), new BrushSeries("Edge", ptsB)],
                            Annotations = [new ChartAnnotation(origin.AddDays(45), "v2.0 launch")],
                            InitialStartFraction = 0.2,
                            InitialEndFraction = 0.85,
                        };
                    },
                    """
                    new BrushChart
                    {
                        Title = "Request throughput",
                        Series = [new BrushSeries("API", points)],
                        Annotations = [new ChartAnnotation(launchDate, "v2.0 launch")],
                    };
                    """,
                    IsHero: true),
            ],
            [
                new("Series", "IReadOnlyList<BrushSeries>", "[]", "Timestamped numeric series plotted in focus and overview panes."),
                new("Annotations", "IReadOnlyList<ChartAnnotation>?", "null", "Optional vertical event markers on the focus plot."),
                new("OnRangeChanged", "Action<ChartTimeRange>?", "null", "Raised as the user drags, resizes, or resets the brush window."),
            ]);

        // 3. Ridgeline
        map["ridgeline"] = new ComponentPageSpec(
            [
                new ComponentDemoSection(
                    "Preview",
                    "Overlapping Gaussian KDE ridgeline distributions with Silverman bandwidth and median indicators.",
                    _ => new Ridgeline
                    {
                        Title = "API latency distributions (ms)",
                        Description = "Click a ridge to pin its quartile summary",
                        Series =
                        [
                            new RidgelineSeries("us", "us-east", [18, 21, 22, 24, 25, 27, 29, 31, 33, 36, 41, 45, 24, 26, 28, 30, 23, 25, 27, 32]),
                            new RidgelineSeries("eu", "eu-west", [28, 31, 34, 36, 38, 40, 42, 44, 47, 52, 58, 35, 37, 39, 41, 43, 33, 36, 40, 45]),
                            new RidgelineSeries("ap", "ap-south", [42, 46, 49, 52, 55, 58, 62, 66, 71, 78, 84, 51, 54, 57, 60, 64, 48, 53, 59, 68]),
                        ],
                    },
                    """
                    new Ridgeline
                    {
                        Title = "API latency distributions (ms)",
                        Series = [new RidgelineSeries("us", "us-east", samples)],
                    };
                    """,
                    IsHero: true),
            ],
            [
                new("Series", "IReadOnlyList<RidgelineSeries>", "[]", "Observation groups rendered as smoothed KDE curves."),
                new("Overlap", "double", "1.65", "Vertical height multiplier controlling ridge overlap."),
                new("ShowMedian", "bool", "true", "Draws each distribution's median vertical tick."),
            ]);

        // 4. SlopeChart
        map["slope-chart"] = new ComponentPageSpec(
            [
                new ComponentDemoSection(
                    "Preview",
                    "Two-period comparison slopegraph with collision-relaxed labels and directional delta tinting.",
                    _ => new SlopeChart
                    {
                        Title = "Quarterly adoption share (%)",
                        StartLabel = "Q1",
                        EndLabel = "Q4",
                        Items =
                        [
                            new SlopeItem("core", "Core UI", 42, 68),
                            new SlopeItem("charts", "Charts", 31, 54),
                            new SlopeItem("editor", "Editor", 58, 49),
                            new SlopeItem("mobile", "Mobile", 22, 44),
                        ],
                    },
                    """
                    new SlopeChart
                    {
                        StartLabel = "Q1",
                        EndLabel = "Q4",
                        Items = [new SlopeItem("core", "Core UI", 42, 68)],
                    };
                    """,
                    IsHero: true),
            ],
            [
                new("Items", "IReadOnlyList<SlopeItem>", "[]", "Start and end values for each compared item."),
                new("StartLabel / EndLabel", "string", "Before / After", "Column headings for the two periods."),
                new("OnActiveChanged", "Action<string?, SlopeItem?>?", "null", "Raised when an item is pinned or cleared."),
            ]);

        // 5. Streamgraph
        map["streamgraph"] = new ComponentPageSpec(
            [
                new ComponentDemoSection(
                    "Preview",
                    "Byron-Wattenberg wiggle streamgraph with smooth splines, hover layer isolation, and toggleable legend.",
                    _ => new Streamgraph
                    {
                        Title = "Support volume by topic",
                        Labels = ["Jan", "Feb", "Mar", "Apr", "May", "Jun", "Jul", "Aug"],
                        Offset = StreamOffset.Wiggle,
                        Series =
                        [
                            new StreamSeries("billing", "Billing", [18, 24, 21, 29, 34, 26, 22, 27]),
                            new StreamSeries("auth", "Auth", [14, 19, 26, 22, 18, 25, 31, 24]),
                            new StreamSeries("perf", "Performance", [10, 12, 16, 24, 29, 23, 19, 17]),
                            new StreamSeries("docs", "Docs", [8, 11, 13, 15, 14, 18, 16, 20]),
                        ],
                    },
                    """
                    new Streamgraph
                    {
                        Offset = StreamOffset.Wiggle,
                        Labels = months,
                        Series = [new StreamSeries("billing", "Billing", values)],
                    };
                    """,
                    IsHero: true),
            ],
            [
                new("Series", "IReadOnlyList<StreamSeries>", "[]", "Layered numeric series stacked along the stream."),
                new("Offset", "StreamOffset", "Wiggle", "Stacking baseline mode: Wiggle, Silhouette, or Zero."),
                new("ShowLegend", "bool", "true", "Displays interactive toggle pills to show/hide layers."),
            ]);

        // 6. Treemap
        map["treemap"] = new ComponentPageSpec(
            [
                new ComponentDemoSection(
                    "Preview",
                    "Squarified hierarchical treemap with drill-down clicks and breadcrumb navigation.",
                    _ => new Treemap
                    {
                        Title = "Bundle footprint (KB)",
                        Description = "Click any group to drill in; use breadcrumbs to step back out",
                        RootNode = new TreemapNode("root", "Workspace", Children:
                        [
                            new TreemapNode("ui", "UI Core", Children:
                            [
                                new TreemapNode("layout", "Layout", 140),
                                new TreemapNode("render", "Render", 210),
                                new TreemapNode("text", "Text", 95),
                            ]),
                            new TreemapNode("charts", "Charts", Children:
                            [
                                new TreemapNode("basic", "Core Charts", 120),
                                new TreemapNode("adv", "Advanced", 165),
                            ]),
                            new TreemapNode("tools", "Tooling", Children:
                            [
                                new TreemapNode("qr", "QrCode", 42),
                                new TreemapNode("mesh", "GradientMesh", 58),
                            ]),
                        ]),
                    },
                    """
                    new Treemap
                    {
                        Title = "Bundle footprint (KB)",
                        RootNode = rootNode,
                    };
                    """,
                    IsHero: true),
            ],
            [
                new("RootNode", "TreemapNode?", "null", "Hierarchical tree of branches and valued leaf nodes."),
                new("OnFocusedNodeChanged", "Action<string, TreemapNode?>?", "null", "Raised when drilling into or out of a branch."),
            ]);

        // 7. WaffleChart
        map["waffle-chart"] = new ComponentPageSpec(
            [
                new ComponentDemoSection(
                    "Preview",
                    "10×10 unit-grid proportion chart using largest-remainder allocation and interactive legend isolation.",
                    _ => new WaffleChart
                    {
                        Title = "Deployment targets",
                        Description = "Each tile represents 1% of active installs",
                        Categories =
                        [
                            new WaffleCategory("desktop", "Desktop", 48),
                            new WaffleCategory("web", "WebAssembly", 29),
                            new WaffleCategory("mobile", "Mobile", 16),
                            new WaffleCategory("embedded", "Embedded", 7),
                        ],
                    },
                    """
                    new WaffleChart
                    {
                        Title = "Deployment targets",
                        Categories = [new WaffleCategory("desktop", "Desktop", 48)],
                    };
                    """,
                    IsHero: true),
            ],
            [
                new("Categories", "IReadOnlyList<WaffleCategory>", "[]", "Named category amounts allocated across the grid."),
                new("Columns / Rows", "int", "10 / 10", "Grid dimensions determining total discrete unit tiles."),
                new("OnActiveChanged", "Action<string?, WaffleCategory?>?", "null", "Raised when a category is isolated or cleared."),
            ]);

        // 8. Beeswarm
        map["beeswarm"] = new ComponentPageSpec(
            [
                new ComponentDemoSection(
                    "Preview",
                    "Deterministic collision-free circle-packed beeswarm plot with row grouping, category toggles, and drag brushing.",
                    _ => new Beeswarm
                    {
                        Title = "Build durations by pipeline (sec)",
                        Description = "Drag horizontally to brush a range; click dots or legend pills to inspect",
                        Categories =
                        [
                            new BeeswarmCategory("pass", "Passed"),
                            new BeeswarmCategory("retry", "Retried"),
                        ],
                        Items =
                        [
                            new BeeswarmItem("b1", "linux-x64 #101", "pass", 32, "CI"),
                            new BeeswarmItem("b2", "linux-x64 #102", "pass", 35, "CI"),
                            new BeeswarmItem("b3", "macos-arm64 #103", "pass", 38, "CI"),
                            new BeeswarmItem("b4", "win-x64 #104", "retry", 54, "CI"),
                            new BeeswarmItem("b5", "wasm #105", "pass", 41, "Release"),
                            new BeeswarmItem("b6", "aot #106", "pass", 62, "Release"),
                            new BeeswarmItem("b7", "docker #107", "retry", 74, "Release"),
                            new BeeswarmItem("b8", "nuget #108", "pass", 44, "Release"),
                        ],
                    },
                    """
                    new Beeswarm
                    {
                        Title = "Build durations (sec)",
                        Items = items,
                        Categories = categories,
                    };
                    """,
                    IsHero: true),
            ],
            [
                new("Items", "IReadOnlyList<BeeswarmItem>", "[]", "Items packed along the horizontal value axis without overlap."),
                new("Scale", "BeeswarmScale", "Linear", "Linear or base-10 Logarithmic horizontal axis."),
                new("OnBrushChanged", "Action<BeeswarmRange?, IReadOnlyList<BeeswarmItem>>?", "null", "Raised when brushing a value interval."),
            ]);

        // 9. ChordDiagram
        map["chord-diagram"] = new ComponentPageSpec(
            [
                new ComponentDemoSection(
                    "Preview",
                    "Circular bilateral matrix flow diagram with quadratic-Bézier ribbons, spotlighting, and click group isolation.",
                    _ => new ChordDiagram
                    {
                        Title = "Cross-team service calls",
                        Groups =
                        [
                            new ChordGroup("auth", "Auth"),
                            new ChordGroup("billing", "Billing"),
                            new ChordGroup("search", "Search"),
                            new ChordGroup("notify", "Notify"),
                        ],
                        Matrix =
                        [
                            [0, 32, 18, 24],
                            [14, 0, 12, 38],
                            [22, 8, 0, 15],
                            [10, 19, 11, 0],
                        ],
                    },
                    """
                    new ChordDiagram
                    {
                        Title = "Cross-team service calls",
                        Groups = groups,
                        Matrix = matrix,
                    };
                    """,
                    IsHero: true),
            ],
            [
                new("Groups", "IReadOnlyList<ChordGroup>", "[]", "Groups arranged around the circular perimeter."),
                new("Matrix", "IReadOnlyList<IReadOnlyList<double>>", "[]", "N×N directed flow matrix between groups."),
                new("OnActiveGroupChanged", "Action<string?, ChordGroup?>?", "null", "Raised when isolating or releasing a group."),
            ]);

        // 10. WindRoseChart
        map["wind-rose-chart"] = new ComponentPageSpec(
            [
                new ComponentDemoSection(
                    "Preview",
                    "Meteorological polar wind rose with 16 compass sectors, stacked speed bins, calm center, and interactive bin toggles.",
                    _ =>
                    {
                        var observations = new List<WindObservation>();
                        double[] dirs = [0, 22.5, 45, 90, 180, 225, 247.5, 270, 292.5, 315, 337.5];
                        for (int i = 0; i < 120; i++)
                        {
                            double dir = dirs[i % dirs.Length];
                            double spd = i % 15 == 0 ? 0.2 : 1.0 + (i % 11);
                            observations.Add(new WindObservation(dir, spd));
                        }
                        var binned = WindRoseBinning.Bin(observations, sectorCount: 16);
                        return new WindRoseChart
                        {
                            Title = "Coastal station wind rose",
                            Description = "16-sector frequency distribution (%)",
                            Rows = binned.Rows,
                            Calm = binned.Calm,
                            SectorCount = 16,
                        };
                    },
                    """
                    var binned = WindRoseBinning.Bin(observations, sectorCount: 16);
                    new WindRoseChart
                    {
                        Rows = binned.Rows,
                        Calm = binned.Calm,
                        SectorCount = 16,
                    };
                    """,
                    IsHero: true),
            ],
            [
                new("Rows", "IReadOnlyList<WindRoseRow>", "[]", "Per-direction amounts across speed bins."),
                new("SectorCount", "int", "16", "Number of compass sectors (4, 8, 16, or 32 for compass names)."),
                new("RadialAxis", "WindRoseRadialAxis", "Percent", "Percent of total (including calm) or raw Count."),
            ]);

        // 11. QrCode
        map["qr-code"] = new ComponentPageSpec(
            [
                new ComponentDemoSection(
                    "Preview",
                    "Zero-dependency ISO/IEC 18004 QR Code (Versions 1–40) with Square, Rounded, and Dots modules and SVG export.",
                    _ => new Div
                    {
                        Class = "flex flex-wrap items-center gap-4",
                        Children =
                        [
                            new QrCode.QrCode
                            {
                                Value = "https://awaui.com",
                                Size = 164f,
                                ModuleShape = QrModuleShape.Square,
                            },
                            new QrCode.QrCode
                            {
                                Value = QrPayload.WiFi("AwA-Studio", "arc-design-2026"),
                                Size = 164f,
                                ModuleShape = QrModuleShape.Rounded,
                                FinderShape = QrFinderShape.Rounded,
                                FinderColor = Color.Parse("#3B5DC9"),
                            },
                            new QrCode.QrCode
                            {
                                Value = "https://awaui.com/docs",
                                Size = 164f,
                                ModuleShape = QrModuleShape.Dots,
                                FinderShape = QrFinderShape.Circle,
                            },
                        ],
                    },
                    """
                    using AwA.Arc.Qr;
                    using AwA.Arc.QrCode;

                    new QrCode
                    {
                        Value = QrPayload.WiFi("AwA-Studio", "arc-design-2026"),
                        ModuleShape = QrModuleShape.Rounded,
                        FinderShape = QrFinderShape.Rounded,
                    };
                    """,
                    IsHero: true),
            ],
            [
                new("Value", "string?", "null", "Text, URI, or QrPayload string to encode."),
                new("ErrorCorrectionLevel", "QrErrorCorrectionLevel", "Medium", "ISO/IEC 18004 ECC level (Low, Medium, Quartile, High)."),
                new("ModuleShape / FinderShape", "QrModuleShape / QrFinderShape", "Square / Auto", "Geometry for data modules and corner finder patterns."),
                new("Status", "QrCodeStatus", "Active", "Lifecycle overlay: Active, Loading, Expired, Scanned, or Error."),
            ]);

        // 12. GradientMesh
        map["gradient-mesh"] = new ComponentPageSpec(
            [
                new ComponentDemoSection(
                    "Preview",
                    "Pure-managed linear-light mesh gradient surface with draggable color handles, palette swatches, randomize, drift animation, and CSS/PNG export.",
                    _ => new GradientMesh.GradientMesh
                    {
                        Mode = GradientMeshMode.Editor,
                        Width = 480f,
                        Height = 260f,
                        Grain = 0.28,
                    },
                    """
                    using AwA.Arc.GradientMesh;

                    new GradientMesh
                    {
                        Mode = GradientMeshMode.Editor,
                        Grain = 0.28,
                        IsAnimated = true,
                    };
                    """,
                    IsHero: true),
            ],
            [
                new("Mode", "GradientMeshMode", "Editor", "Interactive Editor with handles & inspector, or pure Background."),
                new("Points", "IReadOnlyList<GradientMeshPoint>?", "Default 5-point", "Ordered color lobes blended in linear light."),
                new("Grain", "double", "0.3", "Deterministic film grain intensity (0–1)."),
                new("ExportCss() / ExportPngBytes()", "string / byte[]", "—", "Pure-managed CSS and RFC 2083 24-bit RGB PNG exporters."),
            ]);

        // 13. Pixel Theme doc page
        map["pixel-theme"] = new ComponentPageSpec(
            [
                new ComponentDemoSection(
                    "Preview",
                    "Sweetie-16 inspired light & dark pixel palettes with square corners, zero-blur hard offset shadows, and crisp pixel rendering flags.",
                    _ =>
                    {
                        var light = ArcPixelPresets.Light;
                        var dark = ArcPixelPresets.Dark;
                        Node SwatchRow(string title, ArcPixelPalette pal) => new Div
                        {
                            Class = "flex flex-col gap-2 p-3 border-2",
                            Style = $"background-color: {Oklch.ToCssHex(pal.Surface)}; border-color: {Oklch.ToCssHex(pal.Border)}; box-shadow: {pal.ShadowRaised}; color: {Oklch.ToCssHex(pal.Foreground)};",
                            Children =
                            [
                                new UIText(title) { Class = "text-xs font-bold uppercase tracking-wider" },
                                new Div
                                {
                                    Class = "flex items-center gap-1.5",
                                    Children =
                                    [
                                        new Div { Class = "size-6 border", Style = $"background-color: {Oklch.ToCssHex(pal.Accent)}; border-color: {Oklch.ToCssHex(pal.Border)};" },
                                        new Div { Class = "size-6 border", Style = $"background-color: {Oklch.ToCssHex(pal.Series1)}; border-color: {Oklch.ToCssHex(pal.Border)};" },
                                        new Div { Class = "size-6 border", Style = $"background-color: {Oklch.ToCssHex(pal.Series2)}; border-color: {Oklch.ToCssHex(pal.Border)};" },
                                        new Div { Class = "size-6 border", Style = $"background-color: {Oklch.ToCssHex(pal.Series3)}; border-color: {Oklch.ToCssHex(pal.Border)};" },
                                        new Div { Class = "size-6 border", Style = $"background-color: {Oklch.ToCssHex(pal.Series4)}; border-color: {Oklch.ToCssHex(pal.Border)};" },
                                    ],
                                },
                            ],
                        };
                        return new Div
                        {
                            Class = "flex flex-wrap items-center gap-5",
                            Children = [SwatchRow("Pixel Light", light), SwatchRow("Pixel Dark", dark)],
                        };
                    },
                    """
                    using AwA.Arc.Themes.Pixel;

                    ArcThemeManager.Apply(t => t.Pixel());
                    ArcPixelRendering.Apply(root, on: true);
                    """,
                    IsHero: true),
            ],
            [
                new("ArcPixelPresets.Light / Dark", "ArcPixelPalette", "—", "Sweetie-16 inspired light and dark token palettes."),
                new("builder.Pixel(appearance?)", "ArcThemeBuilder", "—", "Applies square corners, zero-blur shadows, and pixel CSS variables."),
                new("ArcPixelRendering.Apply(root, on)", "void", "—", "Applies data-arc-style=\"pixel\" and image-rendering: pixelated."),
            ]);
    }
}
