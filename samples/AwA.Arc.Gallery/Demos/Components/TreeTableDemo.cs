using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text;
using AwA.Arc.Gallery.Catalog;
using AwAUI;
using AwAUI.UI;
using ArcButton = AwA.Arc.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Gallery.Demos.Components;

/// <summary>
/// Dedicated 1:1 ArcGallery showcase and interactive Playground for <see cref="TreeTable"/>,
/// overriding <c>"tree-table"</c> via <see cref="ModuleInitializerAttribute"/>.
/// </summary>
public static partial class TreeTableDemo
{
#pragma warning disable CA2255
    [ModuleInitializer]
#pragma warning restore CA2255
    internal static void Register()
    {
        ComponentDemoRegistry.RegisterComponent("tree-table", BuildSpec);
    }

    // Official Arc uiarc.dev/components/tree-table showcase: "Cloud spend by team"
    private static readonly TreeTableColumn[] s_cloudSpendColumns =
    [
        new("name", "Name", Sortable: true),
        new("owner", "Owner", Sortable: true, Width: "118px"),
        new("resources", "Resources", AlignRight: true, Sortable: true, Width: "96px"),
        new("cost", "Monthly", AlignRight: true, Sortable: true, Width: "96px"),
    ];

    private static readonly TreeTableRow[] s_cloudSpendRows =
    [
        new("platform", new Dictionary<string, string> { ["name"] = "Platform", ["owner"] = "Emma", ["resources"] = "42", ["cost"] = "$2,640" },
            Children:
            [
                new("gateway", new Dictionary<string, string> { ["name"] = "API gateway", ["owner"] = "Noah", ["resources"] = "18", ["cost"] = "$1,520" },
                    Children:
                    [
                        new("edge-proxies", new Dictionary<string, string> { ["name"] = "Edge proxies · us-east-1", ["owner"] = "Noah", ["resources"] = "10", ["cost"] = "$840" }),
                        new("rate-limiter", new Dictionary<string, string> { ["name"] = "Rate limiter · us-east-1", ["owner"] = "Noah", ["resources"] = "6", ["cost"] = "$420" }),
                        new("session-cache", new Dictionary<string, string> { ["name"] = "Session cache · eu-west-1", ["owner"] = "Noah", ["resources"] = "2", ["cost"] = "$260" }),
                    ]),
                new("runners", new Dictionary<string, string> { ["name"] = "Build runners", ["owner"] = "Marcus", ["resources"] = "24", ["cost"] = "$1,120" }),
            ]),
        new("data", new Dictionary<string, string> { ["name"] = "Data", ["owner"] = "Chloe", ["resources"] = "16", ["cost"] = "$1,330" },
            Children:
            [
                new("warehouse", new Dictionary<string, string> { ["name"] = "Warehouse", ["owner"] = "Chloe", ["resources"] = "6", ["cost"] = "$480" }),
                new("pipelines", new Dictionary<string, string> { ["name"] = "Pipelines", ["owner"] = "Daniel", ["resources"] = "10", ["cost"] = "$850" },
                    Children:
                    [
                        new("ingest", new Dictionary<string, string> { ["name"] = "Ingest workers · us-east-1", ["owner"] = "Daniel", ["resources"] = "9", ["cost"] = "$710" }),
                        new("dbt", new Dictionary<string, string> { ["name"] = "dbt scheduler · us-east-1", ["owner"] = "Daniel", ["resources"] = "1", ["cost"] = "$140" }),
                    ]),
            ]),
        new("growth", new Dictionary<string, string> { ["name"] = "Growth", ["owner"] = "Ava", ["resources"] = "7", ["cost"] = "$600" },
            Children:
            [
                new("site", new Dictionary<string, string> { ["name"] = "Marketing site · Edge", ["owner"] = "Ava", ["resources"] = "3", ["cost"] = "$220" }),
                new("experiments", new Dictionary<string, string> { ["name"] = "Experiment service · us-west-2", ["owner"] = "Ava", ["resources"] = "4", ["cost"] = "$380" }),
            ]),
        new("legacy", new Dictionary<string, string> { ["name"] = "Legacy services", ["owner"] = "Nathan", ["resources"] = "5", ["cost"] = "$310" }),
    ];

    private static readonly Dictionary<string, (int Cost, int Resources, string? Parent)> s_cloudSpendMeta = BuildCloudSpendMeta();

    private static Dictionary<string, (int Cost, int Resources, string? Parent)> BuildCloudSpendMeta()
    {
        var map = new Dictionary<string, (int Cost, int Resources, string? Parent)>(StringComparer.Ordinal);
        void Walk(IReadOnlyList<TreeTableRow> list, string? parent)
        {
            for (int i = 0; i < list.Count; i++)
            {
                var r = list[i];
                int cost = TableValues.TryParseNumeric(r.Cells.GetValueOrDefault("cost"), out double c) ? (int)Math.Round(c) : 0;
                int res = TableValues.TryParseNumeric(r.Cells.GetValueOrDefault("resources"), out double n) ? (int)Math.Round(n) : 0;
                map[r.Id] = (cost, res, parent);
                if (r.Children is { Count: > 0 } kids) Walk(kids, r.Id);
            }
        }
        Walk(s_cloudSpendRows, null);
        return map;
    }

    private static readonly TreeTableColumn[] s_repoColumns =
    [
        new("name", "Path", Sortable: true),
        new("owner", "Owner", Sortable: true, Width: "112px"),
        new("files", "Files", AlignRight: true, Sortable: true, Width: "72px"),
        new("loc", "LOC", AlignRight: true, Sortable: true, Width: "86px"),
    ];

    private static readonly TreeTableRow[] s_repoRows =
    [
        new("src", new Dictionary<string, string> { ["name"] = "src/", ["owner"] = "Core Team", ["files"] = "184", ["loc"] = "42,800" },
            Icon: ArcIcons.Folder, Badge: "3",
            Children:
            [
                new("src-arc", new Dictionary<string, string> { ["name"] = "AwA.Arc", ["owner"] = "UI Systems", ["files"] = "112", ["loc"] = "26,400" },
                    Icon: ArcIcons.Folder, Badge: "3",
                    Children:
                    [
                        new("src-tables", new Dictionary<string, string> { ["name"] = "Tables/TreeTable.cs", ["owner"] = "Grace", ["files"] = "6", ["loc"] = "1,420" }, Icon: ArcIcons.FileCode),
                        new("src-inputs", new Dictionary<string, string> { ["name"] = "SpecialInputs/", ["owner"] = "Ada", ["files"] = "14", ["loc"] = "4,920" }, Icon: ArcIcons.FileCode),
                        new("src-motion", new Dictionary<string, string> { ["name"] = "Motion/Springs.cs", ["owner"] = "Lin", ["files"] = "4", ["loc"] = "980" }, Icon: ArcIcons.FileCode),
                    ]),
                new("src-charts", new Dictionary<string, string> { ["name"] = "AwA.Arc.AdvancedCharts", ["owner"] = "Data Viz", ["files"] = "18", ["loc"] = "6,150" }, Icon: ArcIcons.ChartBar),
                new("src-qr", new Dictionary<string, string> { ["name"] = "AwA.Arc.QrCode", ["owner"] = "Graphics", ["files"] = "8", ["loc"] = "2,410" }, Icon: ArcIcons.LayoutGrid),
            ]),
        new("tests", new Dictionary<string, string> { ["name"] = "tests/", ["owner"] = "Quality", ["files"] = "32", ["loc"] = "11,400" },
            Icon: ArcIcons.ShieldCheck, Badge: "2",
            Children:
            [
                new("t-core", new Dictionary<string, string> { ["name"] = "AwA.Arc.Tests", ["owner"] = "CI Bot", ["files"] = "24", ["loc"] = "8,900" }, Icon: ArcIcons.Check),
                new("t-fidelity", new Dictionary<string, string> { ["name"] = "Fidelity/TreeTableFidelityTests.cs", ["owner"] = "CI Bot", ["files"] = "8", ["loc"] = "2,500" }, Icon: ArcIcons.Check),
            ]),
    ];

    private static readonly TreeTableColumn[] s_budgetColumns =
    [
        new("dept", "Department", Sortable: true),
        new("headcount", "Headcount", AlignRight: true, Sortable: true, Width: "96px"),
        new("q1", "Q1 ($K)", AlignRight: true, Sortable: true, Width: "96px"),
        new("q2", "Q2 ($K)", AlignRight: true, Sortable: true, Width: "96px"),
    ];

    private static readonly TreeTableRow[] s_budgetRows =
    [
        new("eng", new Dictionary<string, string> { ["dept"] = "Engineering", ["headcount"] = "42", ["q1"] = "1,480", ["q2"] = "1,620" },
            Icon: ArcIcons.Cpu, Badge: "2",
            Children:
            [
                new("eng-core", new Dictionary<string, string> { ["dept"] = "Core Runtime", ["headcount"] = "18", ["q1"] = "690", ["q2"] = "740" }, Icon: ArcIcons.Layers),
                new("eng-ui", new Dictionary<string, string> { ["dept"] = "Arc Components", ["headcount"] = "24", ["q1"] = "790", ["q2"] = "880" }, Icon: ArcIcons.Palette),
            ]),
        new("prod", new Dictionary<string, string> { ["dept"] = "Product & Design", ["headcount"] = "14", ["q1"] = "460", ["q2"] = "510" },
            Icon: ArcIcons.Sparkles, Badge: "2",
            Children:
            [
                new("prod-ux", new Dictionary<string, string> { ["dept"] = "Design Systems", ["headcount"] = "8", ["q1"] = "260", ["q2"] = "290" }, Icon: ArcIcons.Palette),
                new("prod-pm", new Dictionary<string, string> { ["dept"] = "Product Strategy", ["headcount"] = "6", ["q1"] = "200", ["q2"] = "220" }, Icon: ArcIcons.Globe),
            ]),
    ];

    private static readonly Lazy<(TreeTableRow[] Rows, string[] AllExpandable)> s_scale2000 = new(BuildScale2000Tree);

    private static (TreeTableRow[] Rows, string[] AllExpandable) BuildScale2000Tree()
    {
        // 20 roots * (1 root + 9 groups * (1 group + 10 leaves)) = 20 * (1 + 99) = 2,000 nodes
        var roots = new TreeTableRow[20];
        var expandable = new List<string>(200);
        for (int r = 0; r < 20; r++)
        {
            string rootId = FormattableString.Invariant($"pkg-{r + 1:D2}");
            expandable.Add(rootId);
            var groups = new TreeTableRow[9];
            for (int g = 0; g < 9; g++)
            {
                string groupId = FormattableString.Invariant($"{rootId}-mod-{g + 1:D2}");
                expandable.Add(groupId);
                var leaves = new TreeTableRow[10];
                for (int l = 0; l < 10; l++)
                {
                    string leafId = FormattableString.Invariant($"{groupId}-file-{l + 1:D2}");
                    int loc = 120 + ((r * 37 + g * 19 + l * 13) % 880);
                    leaves[l] = new TreeTableRow(
                        leafId,
                        new Dictionary<string, string>
                        {
                            ["name"] = FormattableString.Invariant($"Module{g + 1}File{l + 1}.cs"),
                            ["owner"] = (l % 3) switch { 0 => "Ada", 1 => "Grace", _ => "Lin" },
                            ["files"] = "1",
                            ["loc"] = loc.ToString("N0", CultureInfo.InvariantCulture),
                        },
                        Icon: ArcIcons.FileCode);
                }

                groups[g] = new TreeTableRow(
                    groupId,
                    new Dictionary<string, string>
                    {
                        ["name"] = FormattableString.Invariant($"Module{g + 1}/"),
                        ["owner"] = (g % 2 == 0) ? "UI Systems" : "Core Team",
                        ["files"] = "10",
                        ["loc"] = (4200 + g * 310).ToString("N0", CultureInfo.InvariantCulture),
                    },
                    Children: leaves,
                    Icon: ArcIcons.Folder,
                    Badge: "10");
            }

            roots[r] = new TreeTableRow(
                rootId,
                new Dictionary<string, string>
                {
                    ["name"] = FormattableString.Invariant($"Package-{r + 1:D2}/"),
                    ["owner"] = "Platform",
                    ["files"] = "90",
                    ["loc"] = (39000 + r * 1250).ToString("N0", CultureInfo.InvariantCulture),
                },
                Children: groups,
                Icon: ArcIcons.Folder,
                Badge: "9");
        }
        return (roots, expandable.ToArray());
    }

    public static ComponentPageSpec BuildSpec()
    {
        var playground = new ComponentPlaygroundSpec(
            "TreeTable",
            [
                new PlaygroundKnob(
                    "Dataset",
                    PlaygroundKnobKind.Choice,
                    "CloudSpend",
                    Group: "Data",
                    Choices:
                    [
                        new("CloudSpend", "Cloud spend · 13 nodes"),
                        new("Repository", "Repository · 10 nodes"),
                        new("Budget", "Budget · 6 nodes"),
                        new("Scale2000", "Virtualized · 2,000 nodes"),
                    ]),
                new PlaygroundKnob("Selectable", PlaygroundKnobKind.Switch, true, Group: "Selection"),
                new PlaygroundKnob("CascadeSelection", PlaygroundKnobKind.Switch, true, Group: "Selection"),
                new PlaygroundKnob("Striped", PlaygroundKnobKind.Switch, false, Group: "Appearance"),
                new PlaygroundKnob("ShowGuides", PlaygroundKnobKind.Switch, true, Group: "Appearance"),
                new PlaygroundKnob("ShowSearch", PlaygroundKnobKind.Switch, false, Group: "Behavior"),
                new PlaygroundKnob(
                    "Density",
                    PlaygroundKnobKind.Choice,
                    "Regular",
                    Group: "Layout",
                    Choices:
                    [
                        new("Regular", "Regular (44 px rows)"),
                        new("Compact", "Compact (32 px rows)"),
                    ]),
                new PlaygroundKnob(
                    "Motion",
                    PlaygroundKnobKind.Choice,
                    "Full",
                    Group: "Motion",
                    Choices:
                    [
                        new("Full", "Full"),
                        new("Reduced", "Reduced"),
                        new("Off", "Off"),
                    ]),
            ],
            (values, _) =>
            {
                string dataset = KnobString(values, "Dataset", "CloudSpend");
                bool selectable = KnobBool(values, "Selectable", true);
                bool cascade = KnobBool(values, "CascadeSelection", true);
                bool striped = KnobBool(values, "Striped", false);
                bool showGuides = KnobBool(values, "ShowGuides", true);
                bool showSearch = KnobBool(values, "ShowSearch", false);
                var density = ParseDensity(KnobString(values, "Density", "Regular"));
                var motion = ParseMotion(KnobString(values, "Motion", "Full"));

                if (dataset == "CloudSpend")
                {
                    return new CloudSpendPlaygroundDemo
                    {
                        Key = FormattableString.Invariant($"tt-pg-cloud-{selectable}-{cascade}-{striped}-{showGuides}-{showSearch}-{density}-{motion}"),
                        Selectable = selectable,
                        CascadeSelection = cascade,
                        Striped = striped,
                        ShowGuides = showGuides,
                        ShowSearch = showSearch,
                        Density = density,
                        MotionLevelOverride = motion,
                    };
                }

                TreeTableColumn[] cols = dataset == "Budget" ? s_budgetColumns : s_repoColumns;
                TreeTableRow[] rows;
                IReadOnlyCollection<string> defaultExpanded;
                double? viewportHeight = null;

                if (dataset == "Budget")
                {
                    rows = s_budgetRows;
                    defaultExpanded = ["eng", "prod"];
                }
                else if (dataset == "Scale2000")
                {
                    var scale = s_scale2000.Value;
                    rows = scale.Rows;
                    defaultExpanded = scale.AllExpandable;
                    viewportHeight = 360.0;
                }
                else
                {
                    rows = s_repoRows;
                    defaultExpanded = ["src", "src-arc"];
                }

                return new TreeTable
                {
                    Key = FormattableString.Invariant($"tt-pg-{dataset}-{selectable}-{cascade}-{striped}-{showGuides}-{showSearch}-{density}-{motion}"),
                    Columns = cols,
                    Rows = rows,
                    DefaultExpandedIds = defaultExpanded,
                    Selectable = selectable,
                    CascadeSelection = cascade,
                    Striped = striped,
                    ShowGuides = showGuides,
                    ShowSearch = showSearch,
                    Density = density,
                    MotionLevelOverride = motion,
                    ViewportHeight = viewportHeight,
                    Class = "w-full max-w-[680px]",
                };
            },
            values =>
            {
                string dataset = KnobString(values, "Dataset", "CloudSpend");
                bool selectable = KnobBool(values, "Selectable", true);
                bool cascade = KnobBool(values, "CascadeSelection", true);
                bool striped = KnobBool(values, "Striped", false);
                bool showGuides = KnobBool(values, "ShowGuides", true);
                bool showSearch = KnobBool(values, "ShowSearch", false);
                string density = KnobString(values, "Density", "Regular");
                string motion = KnobString(values, "Motion", "Full");

                string colVar = dataset == "CloudSpend" ? "cloudSpendColumns" : dataset == "Budget" ? "budgetColumns" : "repositoryColumns";
                string rowVar = dataset == "CloudSpend" ? "cloudSpendRows" : dataset == "Budget" ? "budgetRows" : dataset == "Scale2000" ? "largeTreeRows" : "repositoryRows";

                var sb = new StringBuilder();
                sb.AppendLine("<TreeTable");
                sb.AppendLine($"    Columns=\"{colVar}\"");
                sb.AppendLine($"    Rows=\"{rowVar}\"");
                if (selectable) sb.AppendLine("    Selectable=\"true\"");
                if (!cascade) sb.AppendLine("    CascadeSelection=\"false\"");
                if (striped) sb.AppendLine("    Striped=\"true\"");
                if (!showGuides) sb.AppendLine("    ShowGuides=\"false\"");
                if (showSearch) sb.AppendLine("    ShowSearch=\"true\"");
                if (density != "Regular") sb.AppendLine($"    Density=\"TreeTableDensity.{density}\"");
                if (motion != "Full") sb.AppendLine($"    MotionLevelOverride=\"ArcMotionLevel.{motion}\"");
                if (dataset == "Scale2000") sb.AppendLine("    ViewportHeight=\"360\"");
                sb.Append("/>");
                return sb.ToString();
            },
            values =>
            {
                string dataset = KnobString(values, "Dataset", "CloudSpend");
                bool selectable = KnobBool(values, "Selectable", true);
                bool cascade = KnobBool(values, "CascadeSelection", true);
                bool striped = KnobBool(values, "Striped", false);
                bool showGuides = KnobBool(values, "ShowGuides", true);
                bool showSearch = KnobBool(values, "ShowSearch", false);
                string density = KnobString(values, "Density", "Regular");
                string motion = KnobString(values, "Motion", "Full");

                string colVar = dataset == "CloudSpend" ? "cloudSpendColumns" : dataset == "Budget" ? "budgetColumns" : "repositoryColumns";
                string rowVar = dataset == "CloudSpend" ? "cloudSpendRows" : dataset == "Budget" ? "budgetRows" : dataset == "Scale2000" ? "largeTreeRows" : "repositoryRows";

                var sb = new StringBuilder();
                sb.AppendLine("new TreeTable");
                sb.AppendLine("{");
                sb.AppendLine($"    Columns = {colVar},");
                sb.AppendLine($"    Rows = {rowVar},");
                if (selectable) sb.AppendLine("    Selectable = true,");
                if (!cascade) sb.AppendLine("    CascadeSelection = false,");
                if (striped) sb.AppendLine("    Striped = true,");
                if (!showGuides) sb.AppendLine("    ShowGuides = false,");
                if (showSearch) sb.AppendLine("    ShowSearch = true,");
                if (density != "Regular") sb.AppendLine($"    Density = TreeTableDensity.{density},");
                if (motion != "Full") sb.AppendLine($"    MotionLevelOverride = ArcMotionLevel.{motion},");
                if (dataset == "Scale2000") sb.AppendLine("    ViewportHeight = 360,");
                sb.Append("};");
                return sb.ToString();
            });

        return new ComponentPageSpec(
            [
                new ComponentDemoSection(
                    "Hierarchical tree-grid with guides, tri-state selection & search",
                    "1:1 Arc TreeTable featuring sticky sortable column headers, crisp per-level vertical indent guides with active-branch highlighting, rotating chevrons, Expand All / Collapse All toggle, cascading tri-state checkboxes, ancestor-preserving search, and full treegrid keyboard navigation.",
                    toasts => new TreeTableHeroDemo { Toasts = toasts },
                    """
                    new TreeTable
                    {
                        Selectable = true,
                        ShowSearch = true,
                        ShowGuides = true,
                        DefaultExpandedIds = ["src", "src-arc"],
                        Columns = repositoryColumns,
                        Rows = repositoryRows,
                        SelectedIdsChanged = ids => selected = ids,
                    };
                    """,
                    IsHero: true,
                    Playground: playground),
                new ComponentDemoSection(
                    "2,000-node virtualized viewport (c5af74c8 windowing)",
                    "Expands all 2,000 nodes across 3 levels while materializing only the visible viewport band (~16 DOM rows) with cached flat projection and zero tree re-walks during scrolling.",
                    _ => new TreeTableVirtualizedDemo(),
                    """
                    new TreeTable
                    {
                        Selectable = true,
                        ShowSearch = true,
                        Virtualized = true,
                        ViewportHeight = 340,
                        DefaultExpandedIds = allExpandableIds,
                        Columns = columns,
                        Rows = twoThousandNodeTree,
                    };
                    """),
                new ComponentDemoSection(
                    "Striped quarterly budget rollup (Compact density)",
                    "OKLCH 2% stripe tint with right-aligned tabular numerals, Compact 32 px row geometry, and numeric-aware comma-formatted sorting.",
                    _ => new TreeTable
                    {
                        Striped = true,
                        Density = TreeTableDensity.Compact,
                        Caption = "FY26 Operating Budget by Division ($K)",
                        DefaultExpandedIds = ["eng", "prod"],
                        Columns = s_budgetColumns,
                        Rows = s_budgetRows,
                        Class = "w-full max-w-[660px]",
                    },
                    """
                    new TreeTable
                    {
                        Striped = true,
                        Density = TreeTableDensity.Compact,
                        Caption = "FY26 Operating Budget by Division ($K)",
                        DefaultExpandedIds = ["eng", "prod"],
                        Columns = budgetColumns,
                        Rows = budgetRows,
                    };
                    """),
            ],
            [
                new ApiPropSpec("Columns", "IReadOnlyList<TreeTableColumn>", "[]", "Column definitions with optional sorting, fixed width, and right alignment."),
                new ApiPropSpec("Rows", "IReadOnlyList<TreeTableRow>", "[]", "Hierarchical root rows with optional Children, Icon, Badge, and Disabled."),
                new ApiPropSpec("Selectable", "bool", "false", "Displays tri-state selection checkboxes in the header and every row."),
                new ApiPropSpec("CascadeSelection", "bool", "true", "Cascades parent check state to descendants and computes indeterminate ancestors."),
                new ApiPropSpec("ShowGuides", "bool", "true", "Renders 1 px per-level vertical indent guides with active-branch highlighting."),
                new ApiPropSpec("ShowSearch", "bool", "false", "Displays a built-in ancestor-preserving filter bar above the sticky header."),
                new ApiPropSpec("FilterQuery", "string?", "null", "Controlled search query preserving matching descendants and their ancestor paths."),
                new ApiPropSpec("ExpandedIds / DefaultExpandedIds", "IReadOnlyCollection<string>?", "null", "Controlled or initial expanded branch IDs."),
                new ApiPropSpec("SortKey / SortDirection", "string? / TreeTableSortDirection?", "null", "Controlled hierarchy-preserving column sort state."),
                new ApiPropSpec("Striped", "bool", "false", "Alternates OKLCH-mixed subtle row striping."),
                new ApiPropSpec("Density", "TreeTableDensity?", "null", "Regular (44 px rows) or Compact (32 px rows); defaults to theme density."),
                new ApiPropSpec("Virtualized", "bool", "true", "Enables viewport row windowing so large trees materialize only visible rows."),
                new ApiPropSpec("ViewportHeight", "double?", "null", "Explicit scroll viewport height in px (auto 440 px above VirtualizationThreshold)."),
                new ApiPropSpec("MotionLevelOverride", "ArcMotionLevel?", "null", "Overrides theme motion level (Full, Reduced, Off)."),
            ]);
    }

    private sealed partial class CloudSpendPlaygroundDemo : Component
    {
        private static readonly string[] s_defaultExpanded = ["platform", "gateway"];

        private readonly State<IReadOnlyList<string>> _expanded = new(s_defaultExpanded);
        private readonly State<IReadOnlyList<string>> _selected = new(Array.Empty<string>());
        private readonly State<string?> _sortKey = new((string?)null);
        private readonly State<TreeTableSortDirection> _sortDir = new(TreeTableSortDirection.None);
        private readonly State<string?> _opened = new((string?)null);

        public bool Selectable { get; set; } = true;
        public bool CascadeSelection { get; set; } = true;
        public bool Striped { get; set; }
        public bool ShowGuides { get; set; } = true;
        public bool ShowSearch { get; set; }
        public TreeTableDensity Density { get; set; } = TreeTableDensity.Regular;
        public ArcMotionLevel MotionLevelOverride { get; set; } = ArcMotionLevel.Full;

        protected override Node Build()
        {
            var selected = _selected.Value;
            var expanded = _expanded.Value;
            var sortKey = _sortKey.Value;
            var sortDir = _sortDir.Value;
            var opened = _opened.Value;

            // Compute top-most selected rows (matching official Arc uiarc.dev/components/tree-table spend rollup)
            var selSet = new HashSet<string>(selected, StringComparer.Ordinal);
            int totalCost = 0;
            int totalResources = 0;
            for (int i = 0; i < selected.Count; i++)
            {
                string id = selected[i];
                if (!s_cloudSpendMeta.TryGetValue(id, out var meta)) continue;
                bool ancestorSelected = false;
                string? p = meta.Parent;
                while (p is not null)
                {
                    if (selSet.Contains(p))
                    {
                        ancestorSelected = true;
                        break;
                    }
                    p = s_cloudSpendMeta.TryGetValue(p, out var pm) ? pm.Parent : null;
                }
                if (!ancestorSelected)
                {
                    totalCost += meta.Cost;
                    totalResources += meta.Resources;
                }
            }

            bool isPristine = selected.Count == 0
                && sortKey is null
                && opened is null
                && expanded.Count == s_defaultExpanded.Length
                && expanded.Contains("platform")
                && expanded.Contains("gateway");

            Node summaryNode = selected.Count > 0
                ? new Div
                {
                    Class = "flex flex-wrap items-baseline gap-2.5 text-xs",
                    Children =
                    [
                        new UIText(FormattableString.Invariant($"{totalResources} {(totalResources == 1 ? "resource" : "resources")}"))
                        {
                            Class = "font-medium text-secondary tabular-nums",
                        },
                        new UIText(FormattableString.Invariant($"${totalCost:N0}"))
                        {
                            Class = "text-sm font-semibold text-foreground tabular-nums",
                        },
                        new UIText("per month") { Class = "text-muted" },
                    ],
                }
                : opened is not null
                    ? new UIText($"Opened {opened}") { Class = "text-xs text-secondary" }
                    : new UIText("Select rows to total their spend") { Class = "text-xs text-muted" };

            return new Div
            {
                Class = "flex w-full flex-col gap-3",
                Children =
                [
                    new TreeTable
                    {
                        Caption = "Cloud spend by team",
                        Columns = s_cloudSpendColumns,
                        Rows = s_cloudSpendRows,
                        Selectable = Selectable,
                        CascadeSelection = CascadeSelection,
                        Striped = Striped,
                        ShowGuides = ShowGuides,
                        ShowSearch = ShowSearch,
                        Density = Density,
                        MotionLevelOverride = MotionLevelOverride,
                        ExpandedIds = expanded,
                        ExpandedIdsChanged = ids => _expanded.Value = ids,
                        SelectedIds = selected,
                        SelectedIdsChanged = ids => _selected.Value = ids,
                        SortKey = sortKey,
                        SortDirection = sortDir,
                        SortChanged = (k, d) =>
                        {
                            _sortKey.Value = k;
                            _sortDir.Value = d;
                        },
                        OnRowActivated = r => _opened.Value = r.Cells.GetValueOrDefault("name", r.Id),
                    },
                    new Div
                    {
                        Class = "flex flex-wrap items-center justify-between gap-2 px-1",
                        Children =
                        [
                            summaryNode,
                            new Div
                            {
                                Class = "flex items-center gap-1.5",
                                Children =
                                [
                                    new ArcButton
                                    {
                                        Size = ControlSize.Small,
                                        Variant = ButtonVariant.Ghost,
                                        Disabled = selected.Count == 0,
                                        OnClick = _ => _selected.Value = Array.Empty<string>(),
                                        Children = [new UIText("Clear")],
                                    },
                                    new ArcButton
                                    {
                                        Size = ControlSize.Small,
                                        Variant = ButtonVariant.Secondary,
                                        Disabled = isPristine,
                                        OnClick = _ =>
                                        {
                                            _expanded.Value = s_defaultExpanded;
                                            _selected.Value = Array.Empty<string>();
                                            _sortKey.Value = null;
                                            _sortDir.Value = TreeTableSortDirection.None;
                                            _opened.Value = null;
                                        },
                                        Children = [new UIText("Reset")],
                                    },
                                ],
                            },
                        ],
                    },
                ],
            };
        }
    }

    private sealed partial class TreeTableHeroDemo : Component
    {
        private readonly State<IReadOnlyList<string>> _expanded = new(["src", "src-arc"]);
        private readonly State<IReadOnlyList<string>> _selected = new(["src-tables"]);
        private readonly State<string> _status = new("Click column headers to sort, hover rows to highlight indent guides, or use Arrow keys.");

        public ToastStore? Toasts { get; set; }

        protected override Node Build()
        {
            return new Div
            {
                Class = "flex w-full max-w-[680px] flex-col gap-3",
                Children =
                [
                    new Div
                    {
                        Class = "flex flex-wrap items-center justify-between gap-2",
                        Children =
                        [
                            new UIText($"{_selected.Value.Count} selected · {_expanded.Value.Count} branches expanded") { Class = "text-xs text-secondary" },
                            new Div
                            {
                                Class = "flex items-center gap-1.5",
                                Children =
                                [
                                    new ArcButton
                                    {
                                        Size = ControlSize.Small,
                                        Variant = ButtonVariant.Ghost,
                                        OnClick = _ => _expanded.Value = ["src", "src-arc", "tests"],
                                        Children = [new UIText("Expand all")],
                                    },
                                    new ArcButton
                                    {
                                        Size = ControlSize.Small,
                                        Variant = ButtonVariant.Ghost,
                                        OnClick = _ => _expanded.Value = [],
                                        Children = [new UIText("Collapse all")],
                                    },
                                ],
                            },
                        ],
                    },
                    new TreeTable
                    {
                        Selectable = true,
                        ShowSearch = true,
                        ShowGuides = true,
                        Columns = s_repoColumns,
                        Rows = s_repoRows,
                        ExpandedIds = _expanded.Value,
                        ExpandedIdsChanged = ids => _expanded.Value = ids,
                        SelectedIds = _selected.Value,
                        SelectedIdsChanged = ids => _selected.Value = ids,
                        OnRowActivated = row =>
                        {
                            string name = row.Cells.TryGetValue("name", out var n) ? n : row.Id;
                            _status.Value = $"Activated row: {name}";
                            Toasts?.Show("Opened", name, ToastTone.Info, 1500);
                        },
                    },
                    new UIText(_status.Value) { Class = "text-xs text-muted" },
                ],
            };
        }
    }

    private sealed partial class TreeTableVirtualizedDemo : Component
    {
        private TreeTable? _tableRef;
        private readonly State<int> _tick = new(0);

        protected override Node Build()
        {
            _ = _tick.Value;
            var scale = s_scale2000.Value;
            int realized = _tableRef?.RealizedRowCount ?? 0;
            int total = _tableRef?.TotalVisibleRowCount ?? 2000;

            return new Div
            {
                Class = "flex w-full max-w-[680px] flex-col gap-2.5",
                Children =
                [
                    new Div
                    {
                        Class = "flex flex-wrap items-center justify-between gap-2 text-xs text-secondary",
                        Children =
                        [
                            new UIText(FormattableString.Invariant($"2,000-node tree · {total:N0} visible rows · {realized} DOM rows realized")),
                            new Div
                            {
                                Class = "flex items-center gap-1.5",
                                Children =
                                [
                                    new ArcButton
                                    {
                                        Size = ControlSize.Small,
                                        Variant = ButtonVariant.Ghost,
                                        OnClick = _ => { _tableRef?.ExpandAll(); _tick.Value++; },
                                        Children = [new UIText("Expand all")],
                                    },
                                    new ArcButton
                                    {
                                        Size = ControlSize.Small,
                                        Variant = ButtonVariant.Ghost,
                                        OnClick = _ => { _tableRef?.CollapseAll(); _tick.Value++; },
                                        Children = [new UIText("Collapse all")],
                                    },
                                ],
                            },
                        ],
                    },
                    new TreeTable
                    {
                        Selectable = true,
                        ShowSearch = true,
                        Virtualized = true,
                        ViewportHeight = 320.0,
                        DefaultExpandedIds = scale.AllExpandable,
                        Columns = s_repoColumns,
                        Rows = scale.Rows,
                        OnReady = t =>
                        {
                            _tableRef = t;
                            _tick.Value++;
                        },
                    },
                ],
            };
        }
    }

    private static string KnobString(IReadOnlyDictionary<string, object> values, string key, string fallback)
        => values.TryGetValue(key, out var v) && v is string s ? s : fallback;

    private static bool KnobBool(IReadOnlyDictionary<string, object> values, string key, bool fallback)
        => values.TryGetValue(key, out var v) && v is bool b ? b : fallback;

    private static ArcMotionLevel ParseMotion(string value) => value switch
    {
        "Reduced" => ArcMotionLevel.Reduced,
        "Off" => ArcMotionLevel.Off,
        _ => ArcMotionLevel.Full,
    };

    private static TreeTableDensity ParseDensity(string value) => value switch
    {
        "Compact" => TreeTableDensity.Compact,
        _ => TreeTableDensity.Regular,
    };
}
