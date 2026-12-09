using System;
using System.Collections.Generic;
using System.Globalization;
using System.Runtime.CompilerServices;
using AwA.Arc.AdvancedCharts;
using AwA.Arc.Gallery.Catalog;
using AwAUI;
using AwAUI.UI;
using ArcButton = AwA.Arc.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Gallery.Demos.Components;

/// <summary>
/// Dedicated 1:1 ArcGallery showcase for <see cref="SunburstChart"/>, porting all three official
/// <c>Demos/AdvancedCharts/Sunburst/</c> demos (<c>CostBreakdown</c>, <c>ControlledFocus</c>, <c>CustomDepth</c>),
/// plus an empty-state example, interactive playground, and complete API reference.
/// </summary>
public static partial class SunburstChartDemo
{
    /// <summary>Official <c>CostBreakdown.axaml.cs</c> dataset: Larkspur Ferries annual costs ($K).</summary>
    public static readonly SunburstNode CostBreakdownRoot = new("all", "All costs", children:
    [
        new SunburstNode("fleet", "Fleet", children:
        [
            new SunburstNode("fuel", "Fuel", children: [Leaf("Diesel", 1240), Leaf("Shore power", 180)]),
            new SunburstNode("upkeep", "Upkeep", children: [Leaf("Dry dock", 640), Leaf("Engine overhaul", 410), Leaf("Spare parts", 155)]),
            new SunburstNode("cover", "Insurance", children: [Leaf("Hull", 220), Leaf("Liability", 130)]),
        ]),
        new SunburstNode("people", "People", children:
        [
            new SunburstNode("crew", "Crew", children: [Leaf("Deck officers", 880), Leaf("Engineers", 720), Leaf("Stewards", 460)]),
            new SunburstNode("shore", "Shore staff", children: [Leaf("Ticketing", 240), Leaf("Dispatch", 190)]),
            new SunburstNode("training", "Training", children: [Leaf("Safety drills", 75), Leaf("Certification", 60)]),
        ]),
        new SunburstNode("terminals", "Terminals", children:
        [
            new SunburstNode("harbour", "Harbour fees", children: [Leaf("Berthing", 340), Leaf("Pilotage", 120)]),
            new SunburstNode("buildings", "Buildings", children: [Leaf("Rent", 280), Leaf("Utilities", 95)]),
        ]),
        new SunburstNode("digital", "Digital", children:
        [
            new SunburstNode("booking", "Booking system", children: [Leaf("Licences", 130), Leaf("Support", 70)]),
            new SunburstNode("network", "Network", children: [Leaf("Onboard Wi-Fi", 85), Leaf("Radio", 40)]),
        ]),
    ]);

    /// <summary>Official <c>ControlledFocus.axaml.cs</c> dataset: Library loans this month.</summary>
    public static readonly SunburstNode LibraryLoansRoot = new("city", "All branches", children:
    [
        new SunburstNode("riverside", "Riverside", children:
        [
            new SunburstNode("riverside-fiction", "Fiction", children:
            [
                new SunburstNode("riverside-mystery", "Mystery", 1840),
                new SunburstNode("riverside-fantasy", "Fantasy", 1260),
                new SunburstNode("riverside-romance", "Romance", 730),
            ]),
            new SunburstNode("riverside-kids", "Children", 2150),
            new SunburstNode("riverside-reference", "Reference", 410),
        ]),
        new SunburstNode("old-town", "Old Town", children:
        [
            new SunburstNode("old-town-history", "Local history", 980),
            new SunburstNode("old-town-maps", "Maps", 260),
            new SunburstNode("old-town-kids", "Children", 640),
        ]),
        new SunburstNode("harbour", "Harbour", children:
        [
            new SunburstNode("harbour-audio", "Audiobooks", 1120),
            new SunburstNode("harbour-film", "Film", 870),
        ]),
    ]);

    /// <summary>Official <c>CustomDepth.axaml</c> inline dataset: Storage by folder (GB).</summary>
    public static readonly IReadOnlyList<SunburstNode> StorageByFolderItems =
    [
        new SunburstNode("media", "Media", children:
        [
            new SunburstNode("video", "Video", children:
            [
                new SunburstNode("raw", "Raw footage", 412),
                new SunburstNode("edits", "Edits", 138),
            ]),
            new SunburstNode("photos", "Photos", 96),
        ]),
        new SunburstNode("projects", "Projects", children:
        [
            new SunburstNode("active", "Active", 184),
            new SunburstNode("archive", "Archive", children:
            [
                new SunburstNode("y2024", "2024", 75),
                new SunburstNode("y2025", "2025", 121),
            ]),
        ]),
        new SunburstNode("system", "System", 64),
    ];

    public static string FormatCostK(double v) => string.Create(CultureInfo.InvariantCulture, $"${v:#,0}K");
    public static string FormatLoans(double v) => string.Create(CultureInfo.InvariantCulture, $"{v:#,0} loans");

    private static SunburstNode Leaf(string label, double thousands)
        => new(label.ToLowerInvariant().Replace(' ', '-'), label, thousands);

    #pragma warning disable CA2255
    [ModuleInitializer]
    #pragma warning restore CA2255
    internal static void Register()
    {
        ComponentDemoRegistry.RegisterComponent("sunburst-chart", BuildSpec);
    }

    public static ComponentPageSpec BuildSpec() => new(
        [
            new ComponentDemoSection(
                "Annual cost breakdown",
                "Official Arc CostBreakdown preview: three concentric rings showing Larkspur Ferries annual costs. Click any branch segment or legend row to zoom smoothly on a shared spring, click the centre or breadcrumb to zoom back out, and hover any segment to spotlight its root-to-leaf ancestor chain.",
                _ => new CostBreakdownDemo(),
                """
                new SunburstChart
                {
                    Label = "Larkspur Ferries annual costs",
                    ValueFormatter = v => $"${v:#,0}K",
                    Root = new SunburstNode("all", "All costs", children:
                    [
                        new SunburstNode("fleet", "Fleet", children:
                        [
                            new SunburstNode("fuel", "Fuel", children:
                            [
                                new SunburstNode("diesel", "Diesel", 1240),
                                new SunburstNode("shore-power", "Shore power", 180),
                            ]),
                            new SunburstNode("upkeep", "Upkeep", children:
                            [
                                new SunburstNode("dry-dock", "Dry dock", 640),
                                new SunburstNode("engine-overhaul", "Engine overhaul", 410),
                                new SunburstNode("spare-parts", "Spare parts", 155),
                            ]),
                        ]),
                        // ... People, Terminals, Digital
                    ]),
                };
                """,
                IsHero: true,
                Playground: BuildPlayground()),

            new ComponentDemoSection(
                "Controlled focus",
                "Official Arc ControlledFocus demo: bind FocusedId and listen to FocusedIdChanged to jump between branches from external buttons while staying synced with segment, centre, breadcrumb, and legend clicks.",
                _ => new ControlledFocusDemo(),
                """
                new SunburstChart
                {
                    Label = "Library loans this month",
                    Size = 300,
                    ValueFormatter = v => $"{v:#,0} loans",
                    Root = libraryLoansRoot,
                    FocusedId = focusedId,
                    FocusedIdChanged = e => status = $"Centre: {e.Node.Label} (from {e.ChangeSource}, was {e.PreviousId})",
                };
                """),

            new ComponentDemoSection(
                "Custom depth, inline nodes & empty state",
                "Official Arc CustomDepth demo: Depth=2 shows two rings at a time and grows them to fill the circle when drilling deeper; IsLegendVisible=false gives full width to the ring. When total is zero, the chart renders a muted empty ring centered on EmptyLabel.",
                _ => new Div
                {
                    Class = "flex flex-wrap items-start justify-center gap-6 w-full",
                    Children =
                    [
                        new Div
                        {
                            Class = "flex flex-col items-center",
                            Children =
                            [
                                new SunburstChart
                                {
                                    Title = "Storage by folder, GB",
                                    Label = "Storage by folder, GB",
                                    Depth = 2,
                                    Size = 280,
                                    IsLegendVisible = false,
                                    Items = StorageByFolderItems,
                                },
                            ],
                        },
                        new Div
                        {
                            Class = "flex flex-col items-center",
                            Children =
                            [
                                new SunburstChart
                                {
                                    Title = "Pending dataset",
                                    Label = "Pending dataset",
                                    Size = 280,
                                    EmptyLabel = "No data yet",
                                    Items = Array.Empty<SunburstNode>(),
                                },
                            ],
                        },
                    ],
                },
                """
                new SunburstChart
                {
                    Label = "Storage by folder, GB",
                    Depth = 2,
                    Size = 280,
                    IsLegendVisible = false,
                    Items = storageByFolderItems,
                };
                """),
        ],
        [
            new("Root", "SunburstNode?", "null", "Root of the hierarchy tree; its Label names the first breadcrumb. Wins over Items."),
            new("Items", "IReadOnlyList<SunburstNode>", "[]", "Top-level nodes wrapped under a synthetic root named by Label/RootLabel when Root is null."),
            new("Label", "string?", "null", "Accessible chart name and first breadcrumb label when using inline Items."),
            new("ValueFormatter / FormatValue", "Func<double, string>?", "Grouped", "Formats values in the rolling centre total, legend, tooltip, and accessible reading."),
            new("Depth", "int", "3", "Maximum number of concentric rings visible at once (at least 1)."),
            new("Size", "float", "340", "Ring diameter in logical pixels (clamped to [120, 640])."),
            new("FocusedId", "string?", "null", "Controlled centre node id (null = root; leaf resolves to parent; unknown resolves to root)."),
            new("IsLegendVisible / ShowLegend", "bool? / bool", "true", "Shows the synchronized legend of the centre's children with values and shares."),
            new("EmptyLabel", "string", "\"No data yet\"", "Message centered inside the empty ring when the total value is zero."),
            new("HoleRatio", "double", "0.30", "Centre hole radius as a fraction of the outer ring radius."),
            new("SegmentGap", "double", "2.0", "Parallel pixel gap between neighbouring segments radially and angularly."),
            new("SegmentCorner", "double", "3.0", "Corner fillet radius in pixels for every annular sector."),
            new("FocusedIdChanged", "Action<SunburstFocusedIdChangedEventArgs>?", "null", "Raised on every centre change with Id, PreviousId, Node, and ChangeSource."),
            new("OnNodeClick", "Action<SunburstNode>?", "null", "Callback raised when a segment or legend row is clicked."),
        ],
        Guidance: "Use SunburstChart when a total divides across 2 to 4 hierarchical levels and both top-level groups and nested sub-parts matter on one circle (budget breakdowns, storage trees, cloud spend). Use DonutChart for a single level, Treemap when many small leaves all need visible labels, and BarChart when close values must be compared precisely.");

    private static ComponentPlaygroundSpec BuildPlayground() => new(
        "SunburstChart",
        [
            new PlaygroundKnob("Depth", PlaygroundKnobKind.Number, 3.0, Group: "Layout", Min: 1, Max: 4, Step: 1, IsInteger: true),
            new PlaygroundKnob("Size", PlaygroundKnobKind.Number, 340.0, Group: "Layout", Min: 220, Max: 420, Step: 20, IsInteger: true),
            new PlaygroundKnob("HoleRatio", PlaygroundKnobKind.Number, 0.30, Group: "Geometry", Min: 0.20, Max: 0.48, Step: 0.02),
            new PlaygroundKnob("SegmentGap", PlaygroundKnobKind.Number, 2.0, Group: "Geometry", Min: 0.0, Max: 6.0, Step: 0.5),
            new PlaygroundKnob("SegmentCorner", PlaygroundKnobKind.Number, 3.0, Group: "Geometry", Min: 0.0, Max: 8.0, Step: 1.0),
            new PlaygroundKnob("IsLegendVisible", PlaygroundKnobKind.Switch, true, Group: "Layout"),
        ],
        (knobs, _) =>
        {
            int depth = knobs.TryGetValue("Depth", out var d) ? Convert.ToInt32(d, CultureInfo.InvariantCulture) : 3;
            float size = knobs.TryGetValue("Size", out var s) ? Convert.ToSingle(s, CultureInfo.InvariantCulture) : 340f;
            double hole = knobs.TryGetValue("HoleRatio", out var h) ? Convert.ToDouble(h, CultureInfo.InvariantCulture) : 0.30;
            double gap = knobs.TryGetValue("SegmentGap", out var g) ? Convert.ToDouble(g, CultureInfo.InvariantCulture) : 2.0;
            double corner = knobs.TryGetValue("SegmentCorner", out var c) ? Convert.ToDouble(c, CultureInfo.InvariantCulture) : 3.0;
            bool legend = !knobs.TryGetValue("IsLegendVisible", out var l) || Convert.ToBoolean(l, CultureInfo.InvariantCulture);

            return new SunburstChart
            {
                Title = "Larkspur Ferries annual costs",
                Label = "Larkspur Ferries annual costs",
                Depth = depth,
                Size = size,
                HoleRatio = hole,
                SegmentGap = gap,
                SegmentCorner = corner,
                IsLegendVisible = legend,
                ValueFormatter = FormatCostK,
                Root = CostBreakdownRoot,
            };
        },
        knobs =>
        {
            int depth = knobs.TryGetValue("Depth", out var d) ? Convert.ToInt32(d, CultureInfo.InvariantCulture) : 3;
            float size = knobs.TryGetValue("Size", out var s) ? Convert.ToSingle(s, CultureInfo.InvariantCulture) : 340f;
            double hole = knobs.TryGetValue("HoleRatio", out var h) ? Convert.ToDouble(h, CultureInfo.InvariantCulture) : 0.30;
            double gap = knobs.TryGetValue("SegmentGap", out var g) ? Convert.ToDouble(g, CultureInfo.InvariantCulture) : 2.0;
            double corner = knobs.TryGetValue("SegmentCorner", out var c) ? Convert.ToDouble(c, CultureInfo.InvariantCulture) : 3.0;
            bool legend = !knobs.TryGetValue("IsLegendVisible", out var l) || Convert.ToBoolean(l, CultureInfo.InvariantCulture);
            return string.Create(
                CultureInfo.InvariantCulture,
                $"<SunburstChart Label=\"Larkspur Ferries annual costs\" Depth=\"{depth}\" Size=\"{size:0}\" HoleRatio=\"{hole:0.00}\" SegmentGap=\"{gap:0.#}\" SegmentCorner=\"{corner:0.#}\" IsLegendVisible=\"{(legend ? "true" : "false")}\" />");
        },
        knobs =>
        {
            int depth = knobs.TryGetValue("Depth", out var d) ? Convert.ToInt32(d, CultureInfo.InvariantCulture) : 3;
            float size = knobs.TryGetValue("Size", out var s) ? Convert.ToSingle(s, CultureInfo.InvariantCulture) : 340f;
            double hole = knobs.TryGetValue("HoleRatio", out var h) ? Convert.ToDouble(h, CultureInfo.InvariantCulture) : 0.30;
            double gap = knobs.TryGetValue("SegmentGap", out var g) ? Convert.ToDouble(g, CultureInfo.InvariantCulture) : 2.0;
            double corner = knobs.TryGetValue("SegmentCorner", out var c) ? Convert.ToDouble(c, CultureInfo.InvariantCulture) : 3.0;
            bool legend = !knobs.TryGetValue("IsLegendVisible", out var l) || Convert.ToBoolean(l, CultureInfo.InvariantCulture);
            return string.Create(
                CultureInfo.InvariantCulture,
                $$"""
                new SunburstChart
                {
                    Label = "Larkspur Ferries annual costs",
                    Depth = {{depth}},
                    Size = {{size:0}},
                    HoleRatio = {{hole:0.00}},
                    SegmentGap = {{gap:0.#}},
                    SegmentCorner = {{corner:0.#}},
                    IsLegendVisible = {{(legend ? "true" : "false")}},
                    ValueFormatter = v => $"${v:#,0}K",
                    Root = costBreakdownRoot,
                };
                """);
        });

    /// <summary>Official CostBreakdown preview component.</summary>
    public sealed partial class CostBreakdownDemo : Component
    {
        protected override Node Build()
        {
            return new SunburstChart
            {
                Title = "Larkspur Ferries annual costs",
                Description = "Click any branch segment or legend row to zoom in; click the centre or breadcrumb to zoom out.",
                Label = "Larkspur Ferries annual costs",
                Size = 340,
                Depth = 3,
                ValueFormatter = FormatCostK,
                Root = CostBreakdownRoot,
            };
        }
    }

    /// <summary>Official ControlledFocus preview component with external branch jump buttons and live status line.</summary>
    public sealed partial class ControlledFocusDemo : Component
    {
        private readonly State<string?> _focusedId = new((string?)null);
        private readonly State<string> _status = new("Use the buttons, or click a segment, the centre, a breadcrumb or a legend row.");

        protected override Node Build()
        {
            string? focusedId = _focusedId.Value;
            string status = _status.Value;

            return new Div
            {
                Class = "flex w-full flex-col items-center gap-4",
                Children =
                [
                    new Div
                    {
                        Class = "flex flex-wrap items-center justify-center gap-2",
                        Children =
                        [
                            JumpButton("All branches", "city", focusedId is null || focusedId == "city"),
                            JumpButton("Riverside", "riverside", focusedId == "riverside"),
                            JumpButton("Old Town", "old-town", focusedId == "old-town"),
                            JumpButton("Riverside fiction", "riverside-fiction", focusedId == "riverside-fiction"),
                        ],
                    },
                    new SunburstChart
                    {
                        Label = "Library loans this month",
                        Size = 300,
                        ValueFormatter = FormatLoans,
                        Root = LibraryLoansRoot,
                        FocusedId = focusedId,
                        FocusedIdChanged = e =>
                        {
                            string? next = e.Id == "city" ? null : e.Id;
                            if (!string.Equals(_focusedId.Peek(), next, StringComparison.Ordinal))
                            {
                                _focusedId.Value = next;
                            }
                            _status.Value = $"Centre: {e.Node.Label} (from {e.ChangeSource}, was {e.PreviousId})";
                        },
                    },
                    new UIText(status)
                    {
                        Class = "text-center text-[13px] text-muted",
                    },
                ],
            };
        }

        private ArcButton JumpButton(string label, string id, bool active) => new()
        {
            Variant = active ? ButtonVariant.Primary : ButtonVariant.Secondary,
            Size = ControlSize.Small,
            OnClick = _ => _focusedId.Value = id == "city" ? null : id,
            Children = [new UIText(label)],
        };
    }
}
