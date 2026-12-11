using System;
using System.Collections.Generic;
using System.Globalization;
using System.Runtime.CompilerServices;
using System.Text;
using AwA.Arc.Gallery.Catalog;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Gallery.Demos.Components;

/// <summary>
/// Dedicated 1:1 ArcGallery showcase and interactive Playground for <see cref="Table"/>,
/// overriding <c>"table"</c> via <see cref="ModuleInitializerAttribute"/>.
/// </summary>
public static partial class TableDemo
{
#pragma warning disable CA2255
    [ModuleInitializer]
#pragma warning restore CA2255
    internal static void Register()
    {
        ComponentDemoRegistry.RegisterComponent("table", BuildSpec);
    }

    private static readonly TableColumn[] s_projectColumns =
    [
        new("Project", "name", MinWidth: 155, Resizable: true),
        new("Owner", "owner", MinWidth: 125, Resizable: true),
        new("Status", "status", Width: "108px"),
        new("Due", "due", Width: "88px"),
        new("Score", "score", AlignRight: true, Width: "88px", IsNumeric: true),
    ];

    private static TableRow[] CreateProjectRows() =>
    [
        BuildProjectRow("aurora", "Aurora redesign", "Emma Collins", "In review", "2026-10-02", "Oct 2", "92", BadgeVariant.Accent),
        BuildProjectRow("billing", "Billing migration", "Noah Williams", "On track", "2026-10-14", "Oct 14", "86", BadgeVariant.Success),
        BuildProjectRow("cinder", "Cinder analytics", "Inez Park", "At risk", "2026-09-28", "Sep 28", "64", BadgeVariant.Warning),
        BuildProjectRow("docs", "Docs refresh", "Marcus Johnson", "Done", "2026-09-18", "Sep 18", "97", BadgeVariant.Secondary),
        BuildProjectRow("mobile", "Mobile onboarding", "Ari Singh", "On track", "2026-11-06", "Nov 6", "78", BadgeVariant.Success),
    ];

    private static readonly TableColumn[] s_virtualColumns =
    [
        new("ID", "id", Width: "96px", IsNumeric: true),
        new("Service", "service"),
        new("Region", "region", Width: "110px"),
        new("P99 (ms)", "p99", AlignRight: true, Width: "105px", IsNumeric: true),
        new("Req / s", "rps", AlignRight: true, Width: "105px", IsNumeric: true),
    ];

    private static TableRow[]? s_virtual5000Rows;

    private static TableRow[] GetVirtual5000Rows()
    {
        if (s_virtual5000Rows is not null)
        {
            return s_virtual5000Rows;
        }

        string[] services = ["api-gateway", "auth-edge", "billing-core", "search-idx", "media-cdn", "stream-ingest", "telemetry-hub", "vector-db"];
        string[] regions = ["us-east-1", "us-west-2", "eu-west-1", "ap-northeast-1", "ap-southeast-1"];
        var rows = new TableRow[5000];
        for (int i = 0; i < rows.Length; i++)
        {
            int idNum = i + 1;
            string svc = services[i % services.Length] + "-" + ((i / services.Length) % 40 + 1).ToString(CultureInfo.InvariantCulture);
            string reg = regions[i % regions.Length];
            double p99 = 1.2 + ((i * 37) % 180) * 0.45;
            int rps = 120 + ((i * 97) % 14800);
            rows[i] = new TableRow(
                FormattableString.Invariant($"row-{idNum}"),
                new Dictionary<string, string>(StringComparer.Ordinal)
                {
                    ["id"] = idNum.ToString(CultureInfo.InvariantCulture),
                    ["service"] = svc,
                    ["region"] = reg,
                    ["p99"] = p99.ToString("F1", CultureInfo.InvariantCulture),
                    ["rps"] = rps.ToString("N0", CultureInfo.InvariantCulture),
                });
        }
        s_virtual5000Rows = rows;
        return rows;
    }

    public static ComponentPageSpec BuildSpec()
    {
        var playground = new ComponentPlaygroundSpec(
            "Table",
            [
                new PlaygroundKnob(
                    "Density",
                    PlaygroundKnobKind.Choice,
                    "Default",
                    Group: "Layout",
                    Choices:
                    [
                        new("Default", "Default (52px)"),
                        new("Compact", "Compact (36px)"),
                        new("Comfortable", "Comfortable (56px)"),
                    ]),
                new PlaygroundKnob(
                    "Selection",
                    PlaygroundKnobKind.Choice,
                    "Multiple",
                    Group: "Behavior",
                    Choices:
                    [
                        new("Multiple", "Multi-Select (Checkboxes)"),
                        new("Single", "Single Row"),
                        new("None", "None"),
                    ]),
                new PlaygroundKnob(
                    "Style",
                    PlaygroundKnobKind.Choice,
                    "Plain",
                    Group: "Surface",
                    Choices:
                    [
                        new("Plain", "Plain"),
                        new("Striped", "Striped"),
                        new("Bordered", "Bordered"),
                        new("StripedBordered", "Striped + Bordered"),
                    ]),
                new PlaygroundKnob(
                    "State",
                    PlaygroundKnobKind.Choice,
                    "Ready",
                    Group: "Data",
                    Choices:
                    [
                        new("Ready", "Ready (5 rows)"),
                        new("Loading", "Loading Overlay"),
                        new("Skeleton", "Loading Skeleton"),
                        new("Empty", "Empty"),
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
                var density = ParseDensity(KnobString(values, "Density", "Default"));
                string selection = KnobString(values, "Selection", "Multiple");
                string style = KnobString(values, "Style", "Plain");
                string state = KnobString(values, "State", "Ready");
                var motion = ParseMotion(KnobString(values, "Motion", "Full"));

                bool striped = style is "Striped" or "StripedBordered";
                bool bordered = style is "Bordered" or "StripedBordered";
                bool selectable = selection == "Multiple";
                var selectionMode = selection switch
                {
                    "Single" => TableSelectionMode.Single,
                    "None" => TableSelectionMode.None,
                    _ => TableSelectionMode.Multiple,
                };
                bool isLoading = state is "Loading" or "Skeleton";
                IReadOnlyList<TableRow> rows = state is "Empty" or "Skeleton" ? Array.Empty<TableRow>() : CreateProjectRows();

                return new Table
                {
                    Key = FormattableString.Invariant($"tbl-pg-{density}-{selection}-{style}-{state}-{motion}"),
                    Caption = "Project health",
                    Columns = s_projectColumns,
                    Rows = rows,
                    DefaultSortKey = "score",
                    DefaultSortDirection = TableSortDirection.Descending,
                    Density = density,
                    Selectable = selectable,
                    SelectionMode = selectionMode,
                    Striped = striped,
                    Bordered = bordered,
                    Hoverable = true,
                    ResizableColumns = true,
                    IsLoading = isLoading,
                    ItemNameOne = "project",
                    ItemNameOther = "projects",
                    MotionLevelOverride = motion,
                };
            },
            values => BuildCodeSnippet(values, isMarkup: false),
            values => BuildCodeSnippet(values, isMarkup: true));

        return new ComponentPageSpec(
            [
                new ComponentDemoSection(
                    "Interactive Playground",
                    "Click any sortable header to smoothly glide rows with Arc Smooth FLIP spring physics, use Select-All or Shift-click for range selection, drag column edges to resize, or navigate with Arrow/Home/End/PageUp/PageDown/Space/Escape.",
                    _ => new Table
                    {
                        Caption = "Project health",
                        Columns = s_projectColumns,
                        Rows = CreateProjectRows(),
                        DefaultSortKey = "score",
                        DefaultSortDirection = TableSortDirection.Descending,
                        Selectable = true,
                        Hoverable = true,
                        ResizableColumns = true,
                        ItemNameOne = "project",
                        ItemNameOther = "projects",
                    },
                    """
                    new Table
                    {
                        Caption = "Project health",
                        Columns = columns,
                        Rows = rows,
                        DefaultSortKey = "score",
                        DefaultSortDirection = TableSortDirection.Descending,
                        Selectable = true,
                        ResizableColumns = true,
                        ItemNameOne = "project",
                        ItemNameOther = "projects",
                    };
                    """,
                    IsHero: true,
                    Playground: playground),
                new ComponentDemoSection(
                    "5,000-Row Virtualized Dataset",
                    "Automatically activates O(1) viewport windowing above 60 rows so 5,000+ records mount and scroll smoothly without materializing 5,000 DOM rows. Includes memoized natural/numeric sorting and live search.",
                    _ => new VirtualizedTableShowcase(),
                    """
                    new Table
                    {
                        Columns = columns,
                        Rows = fiveThousandRows,
                        MaxHeight = 320,
                        Density = TableDensity.Compact,
                        Selectable = true,
                        Striped = true,
                    };
                    """),
            ],
            [
                new("Columns", "IReadOnlyList<TableColumn>", "[]", "Column definitions supporting Alignment, Width, MinWidth, Sortable, Resizable, IsNumeric, and custom Comparer."),
                new("Rows", "IReadOnlyList<TableRow>", "[]", "Row records with stable Id, string Cells, optional custom Node CellNodes, and Disabled flag."),
                new("Selectable / SelectionMode", "bool / TableSelectionMode?", "false / auto", "Enables multi-select checkbox column, header Select-All/Indeterminate, Shift-click range selection, and footer count/Clear bar."),
                new("SelectedIndex / SelectedIndexChanged", "int? / Action<int>?", "null", "Controlled or uncontrolled single-row selection by original source index."),
                new("SelectedIds / SelectedIdsChanged", "IReadOnlyCollection<string>? / Action<IReadOnlyList<string>>?", "null", "Controlled or uncontrolled multi-row selection by stable row IDs in display order."),
                new("SortKey / SortDirection / SortChanged", "string? / TableSortDirection? / Action?", "null / None", "Tri-state sorting (Asc/Desc/None) with numeric + natural text collation and empty-values-last."),
                new("Density / Striped / Bordered / Hoverable", "TableDensity / bool", "Default / false / false / true", "Visual density (Compact/Default/Comfortable), OKLCH zebra striping, vertical cell borders, and hover highlight."),
                new("StickyHeader / ResizableColumns", "bool", "true / false", "Pins the header above scrollable viewports and enables pointer-drag column resizing."),
                new("Virtualize / MaxHeight / OverscanRows", "bool? / double? / int", "auto (>60) / 420 / 6", "O(1) windowed row virtualization so 5,000+ rows materialize only visible rows + overscan."),
                new("IsLoading / EmptyText / Footer", "bool / string / Node?", "false / \"No rows...\" / null", "Loading skeleton & translucent veil, empty state message, and optional custom footer/pagination slot."),
                new("MotionLevelOverride", "ArcMotionLevel?", "Theme MotionLevel", "Per-instance Full / Reduced / Off motion compliance with zero idle timers."),
            ]);
    }

    private sealed partial class VirtualizedTableShowcase : Component
    {
        private readonly State<string> _query = new("");
        private Table? _table;

        protected override Node Build()
        {
            string q = _query.Value;
            return new Div
            {
                Class = "flex flex-col gap-3 w-full",
                Children =
                [
                    new Div
                    {
                        Class = "flex flex-wrap items-center justify-between gap-2",
                        Children =
                        [
                            new AwAUI.UI.Input
                            {
                                Value = q,
                                OnInput = e => _query.Value = e.Value,
                                Placeholder = "Filter 5,000 services by name, region, or ID...",
                                Class = "h-8 w-72 rounded-control border border-border bg-surface px-3 text-xs text-foreground placeholder:text-muted outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
                            },
                            new Div
                            {
                                Class = "flex items-center gap-2",
                                Children =
                                [
                                    new UIButton
                                    {
                                        Class = "rounded-control border border-border bg-surface px-2.5 py-1 text-xs font-medium text-secondary hover:bg-surface-muted cursor-pointer",
                                        OnClick = _ => _table?.ScrollToRow(0),
                                        Children = [new UIText("Jump to #1")],
                                    },
                                    new UIButton
                                    {
                                        Class = "rounded-control border border-border bg-surface px-2.5 py-1 text-xs font-medium text-secondary hover:bg-surface-muted cursor-pointer",
                                        OnClick = _ => _table?.ScrollToRow(2499),
                                        Children = [new UIText("Jump to #2,500")],
                                    },
                                    new UIButton
                                    {
                                        Class = "rounded-control border border-border bg-surface px-2.5 py-1 text-xs font-medium text-secondary hover:bg-surface-muted cursor-pointer",
                                        OnClick = _ => _table?.ScrollToRow(4999),
                                        Children = [new UIText("Jump to #5,000")],
                                    },
                                ],
                            },
                        ],
                    },
                    new Table
                    {
                        Columns = s_virtualColumns,
                        Rows = GetVirtual5000Rows(),
                        FilterQuery = q,
                        MaxHeight = 320,
                        Density = TableDensity.Compact,
                        Selectable = true,
                        Striped = true,
                        ItemNameOne = "service",
                        ItemNameOther = "services",
                        OnReady = t => _table = t,
                    },
                ],
            };
        }
    }

    private static TableRow BuildProjectRow(
        string id,
        string project,
        string owner,
        string status,
        string dueIso,
        string dueLabel,
        string score,
        BadgeVariant variant)
    {
        return new TableRow(
            id,
            new Dictionary<string, string>(StringComparer.Ordinal)
            {
                ["name"] = project,
                ["owner"] = owner,
                ["status"] = status,
                ["due"] = dueIso,
                ["score"] = score,
            },
            new Dictionary<string, Node>(StringComparer.Ordinal)
            {
                ["status"] = new Badge { Variant = variant, Children = [new UIText(status)] },
                ["due"] = new UIText(dueLabel) { Class = "truncate text-sm text-foreground" },
            });
    }

    private static string BuildCodeSnippet(IReadOnlyDictionary<string, object> values, bool isMarkup)
    {
        string density = KnobString(values, "Density", "Default");
        string selection = KnobString(values, "Selection", "Multiple");
        string style = KnobString(values, "Style", "Plain");
        string state = KnobString(values, "State", "Ready");
        string motion = KnobString(values, "Motion", "Full");

        bool striped = style is "Striped" or "StripedBordered";
        bool bordered = style is "Bordered" or "StripedBordered";

        var sb = new StringBuilder();
        if (isMarkup)
        {
            sb.AppendLine("@using AwA.Arc");
            sb.AppendLine();
            sb.AppendLine("<Table Caption=\"Project health\"");
            sb.AppendLine("       Columns=\"@_columns\"");
            sb.AppendLine(state is "Empty" or "Skeleton" ? "       Rows=\"@Array.Empty<TableRow>()\"" : "       Rows=\"@_rows\"");
            sb.AppendLine("       DefaultSortKey=\"score\"");
            sb.AppendLine("       DefaultSortDirection=\"TableSortDirection.Descending\"");
            if (density != "Default") sb.AppendLine($"       Density=\"TableDensity.{density}\"");
            if (selection == "Multiple") sb.AppendLine("       Selectable=\"true\"");
            if (striped) sb.AppendLine("       Striped=\"true\"");
            if (bordered) sb.AppendLine("       Bordered=\"true\"");
            if (state is "Loading" or "Skeleton") sb.AppendLine("       IsLoading=\"true\"");
            if (motion != "Full") sb.AppendLine($"       MotionLevelOverride=\"ArcMotionLevel.{motion}\"");
            sb.Append("       ResizableColumns=\"true\" />");
            return sb.ToString();
        }

        sb.AppendLine("new Table");
        sb.AppendLine("{");
        sb.AppendLine("    Caption = \"Project health\",");
        sb.AppendLine("    Columns = columns,");
        sb.AppendLine(state is "Empty" or "Skeleton" ? "    Rows = []," : "    Rows = rows,");
        sb.AppendLine("    DefaultSortKey = \"score\",");
        sb.AppendLine("    DefaultSortDirection = TableSortDirection.Descending,");
        if (density != "Default") sb.AppendLine($"    Density = TableDensity.{density},");
        if (selection == "Multiple") sb.AppendLine("    Selectable = true,");
        else if (selection == "Single") sb.AppendLine("    SelectionMode = TableSelectionMode.Single,");
        if (striped) sb.AppendLine("    Striped = true,");
        if (bordered) sb.AppendLine("    Bordered = true,");
        if (state is "Loading" or "Skeleton") sb.AppendLine("    IsLoading = true,");
        if (motion != "Full") sb.AppendLine($"    MotionLevelOverride = ArcMotionLevel.{motion},");
        sb.AppendLine("    ResizableColumns = true,");
        sb.Append("};");
        return sb.ToString();
    }

    private static string KnobString(IReadOnlyDictionary<string, object> values, string key, string fallback)
        => values.TryGetValue(key, out var raw) && raw is string s && !string.IsNullOrEmpty(s) ? s : fallback;

    private static TableDensity ParseDensity(string value) => value switch
    {
        "Compact" => TableDensity.Compact,
        "Comfortable" => TableDensity.Comfortable,
        _ => TableDensity.Default,
    };

    private static ArcMotionLevel ParseMotion(string value) => value switch
    {
        "Reduced" => ArcMotionLevel.Reduced,
        "Off" => ArcMotionLevel.Off,
        _ => ArcMotionLevel.Full,
    };
}
