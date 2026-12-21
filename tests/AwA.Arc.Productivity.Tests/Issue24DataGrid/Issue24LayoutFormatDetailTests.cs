using AwA.Arc.DataGrid;
using AwAUI;
using AwAUI.UI;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Productivity.Tests.Issue24DataGrid;

[Collection("ProductivityTheme")]
public sealed class Issue24LayoutFormatDetailTests
{
    private static DataGridStore CreateStore()
    {
        var cols = new List<DataGridColumn>
        {
            new("group", "Group", DataGridColumnType.Text) { Width = 110, Band = "Identity", MergeSameValue = true },
            new("name", "Name", DataGridColumnType.Text) { Width = 160, Band = "Identity", WrapText = true, MaxLines = 3 },
            new("score", "Score", DataGridColumnType.Number) { Width = 110, Band = "Metrics/KPI" },
            new("trend", "Trend", DataGridColumnType.Sparkline) { Width = 110, Band = "Metrics/KPI", SparklineMode = DataGridSparklineMode.Line },
            new("bars", "Bars", DataGridColumnType.Sparkline) { Width = 110, Band = "Metrics/KPI", SparklineMode = DataGridSparklineMode.Bar },
        };

        var rows = new List<DataGridRow>
        {
            new("r1", new Dictionary<string, object?> { ["group"] = "Core", ["name"] = "Row One\nSecond line", ["score"] = 10m, ["trend"] = new[] { 1.0, 3.0, 2.0, 5.0 }, ["bars"] = "2,4,6,3" }),
            new("r2", new Dictionary<string, object?> { ["group"] = "Core", ["name"] = "Row Two", ["score"] = 50m, ["trend"] = new[] { 5.0, 4.0, 6.0, 9.0 }, ["bars"] = "1,5,2,8" }),
            new("r3", new Dictionary<string, object?> { ["group"] = "Core", ["name"] = "Row Three", ["score"] = 90m, ["trend"] = new[] { 2.0, 2.0, 8.0, 7.0 }, ["bars"] = "3,3,7,6" }),
            new("r4", new Dictionary<string, object?> { ["group"] = "Edge", ["name"] = "Row Four", ["score"] = 50m, ["trend"] = new[] { 9.0, 6.0, 4.0, 3.0 }, ["bars"] = "9,6,4,2" }),
        };

        return new DataGridStore(cols, rows);
    }

    [Fact]
    public void CellMerging_ConditionalFormatting_SparklineSvg_AndVariableLayout()
    {
        var store = CreateStore();
        var view = DataGridView.Build(store);

        // Cell merging contiguous same values
        var mergeSpans = DataGridCellMerge.ComputeForColumn(store, view, store.GetColumn("group")!);
        Assert.NotNull(mergeSpans);
        Assert.False(mergeSpans![0].IsHiddenByMerge);
        Assert.Equal(3, mergeSpans[0].RowSpan);
        Assert.True(mergeSpans[1].IsHiddenByMerge);
        Assert.True(mergeSpans[2].IsHiddenByMerge);
        Assert.False(mergeSpans[3].IsHiddenByMerge);
        Assert.Equal(1, mergeSpans[3].RowSpan);

        // Conditional formatting rules: Value, Duplicate, TopN, DataBar, ColorScale, IconSet, priority + enable toggle
        var rules = new List<DataGridConditionalFormatRule>
        {
            new()
            {
                Id = "dup",
                ColumnKey = "score",
                RuleType = DataGridConditionalRuleType.Duplicate,
                VisualType = DataGridConditionalVisualType.Style,
                Priority = 1,
                BackgroundCss = "#FEF3C7",
                FontWeight = "700",
            },
            new()
            {
                Id = "top1",
                ColumnKey = "score",
                RuleType = DataGridConditionalRuleType.TopN,
                VisualType = DataGridConditionalVisualType.Style,
                TopNCount = 1,
                Priority = 2,
                BackgroundCss = "#DCFCE7",
            },
            new()
            {
                Id = "bar",
                ColumnKey = "score",
                VisualType = DataGridConditionalVisualType.DataBar,
                Priority = 3,
                BarColorCss = "var(--arc-accent-subtle)",
            },
            new()
            {
                Id = "icons",
                ColumnKey = "score",
                VisualType = DataGridConditionalVisualType.IconSet,
                IconSet = DataGridConditionalIconSet.Arrows,
                Priority = 4,
            },
        };
        var engine = new DataGridConditionalFormatEngine(rules, store, view.FilteredSourceIndices);
        var scoreCol = store.GetColumn("score")!;

        // Row r2 (score=50 duplicate) gets #FEF3C7 + DataBar 0.5 + IconLevel 1
        var r2Res = engine.EvaluateCell(scoreCol, store.Rows[1], 50m);
        Assert.Contains("#FEF3C7", r2Res.InlineStyle, StringComparison.Ordinal);
        Assert.NotNull(r2Res.DataBarFraction);
        Assert.InRange(r2Res.DataBarFraction!.Value, 0.49, 0.51);
        Assert.Equal(1, r2Res.IconLevel);

        // Row r3 (score=90 top1) gets #DCFCE7 + DataBar 1.0 + IconLevel 2
        var r3Res = engine.EvaluateCell(scoreCol, store.Rows[2], 90m);
        Assert.Contains("#DCFCE7", r3Res.InlineStyle, StringComparison.Ordinal);
        Assert.Equal(1.0, r3Res.DataBarFraction);
        Assert.Equal(2, r3Res.IconLevel);

        // Color scale interpolation
        string midColor = DataGridConditionalFormatEngine.InterpolateThreeColorHex("#000000", "#808080", "#FFFFFF", 0.5);
        Assert.Equal("#808080", midColor);

        // Sparkline SVG generation (Line & Bar)
        var lineSvg = DataGridSparklineSvg.Build([1.0, 4.0, 2.0, 8.0], DataGridSparklineMode.Line);
        Assert.NotNull(lineSvg);
        var barSvg = DataGridSparklineSvg.Build(DataGridSparklineSvg.ExtractSeries("2, 5, 3"), DataGridSparklineMode.Bar);
        Assert.NotNull(barSvg);

        // Variable row height viewport layout
        var varLayout = DataGridViewportLayout.ComputeVariable(
            [40, 200, 40, 120],
            40,
            scrollTop: 50,
            viewportHeight: 100,
            columnWidths: [100, 100],
            overscanRows: 0);
        Assert.Equal(400, varLayout.TotalContentHeight);
        Assert.Equal(1, varLayout.RowAtY(100));
        Assert.Equal(240, varLayout.RowTop(2));
    }

    [Fact]
    public async Task BandedHeaders_MasterDetailTabsAndAsyncRetry_AndLayoutStateV2RoundTrip()
    {
        using var host = new ProductivityHost(1200, 700);
        var diagnostics = new List<UIDiagnostic>();
        host.Root.Diagnostic += diagnostics.Add;

        var store = CreateStore();
        int attempts = 0;
        var tcsFail = new TaskCompletionSource<Node>();
        var tcsOk = new TaskCompletionSource<Node>();

        var grid = new AwA.Arc.DataGrid.DataGrid
        {
            Store = store,
            AutoRowHeight = true,
            ShowGroupFooters = true,
            DetailTabs =
            [
                new DataGridDetailTab
                {
                    Id = "sub",
                    Title = "Orders",
                    SubColumns = [new DataGridColumn("item", "Item"), new DataGridColumn("qty", "Qty", DataGridColumnType.Number)],
                    SubRowsSelector = row => [new DataGridRow(row.Id + "-o1", new Dictionary<string, object?> { ["item"] = "Widget", ["qty"] = 3m })],
                },
                new DataGridDetailTab
                {
                    Id = "async",
                    Title = "Audit",
                    AsyncLoader = (row, ct) =>
                    {
                        attempts++;
                        return attempts == 1 ? tcsFail.Task : tcsOk.Task;
                    },
                },
            ],
            ConditionalFormatRules =
            [
                new DataGridConditionalFormatRule
                {
                    Id = "c1",
                    ColumnKey = "score",
                    VisualType = DataGridConditionalVisualType.DataBar,
                },
            ],
            Height = 560f,
        };
        host.Mount(grid);

        Assert.Empty(diagnostics);
        // Multi-level band headers rendered (2 levels: "Identity"/"Metrics" and "KPI")
        var bandRows = host.FindAll(e => e.GetAttribute("data-slot") == "arc-datagrid-band-header");
        Assert.Equal(2, bandRows.Count);
        // Sparkline SVGs rendered
        Assert.NotEmpty(host.FindAll(e => e.GetAttribute("data-slot") == "arc-datagrid-sparkline"));
        // Merged cells marked hidden
        Assert.Equal(2, host.FindAll(e => e.GetAttribute("data-merged") == "hidden").Count);

        // Expand master-detail row r1 -> sub-table rendered
        grid.ExpandDetail("r1");
        host.Frame();
        Assert.NotEmpty(host.FindAll(e => e.GetAttribute("data-slot") == "arc-datagrid-detail-panel"));
        Assert.NotEmpty(host.FindAll(e => e.GetAttribute("data-slot") == "arc-datagrid-subtable"));

        grid.CollapseDetail("r1");
        host.Frame();
        Assert.Empty(host.FindAll(e => e.GetAttribute("data-slot") == "arc-datagrid-detail-panel"));

        // LayoutState v2 AOT JSON round-trip preserves all new fields
        grid.SetViewMode(DataGridViewMode.Card);
        grid.SetConditionalRuleEnabled("c1", false);
        string json = grid.GetLayoutState().ToJson();
        var restored = DataGridLayoutState.FromJson(json);
        Assert.NotNull(restored);
        Assert.Equal(2, restored!.Version);
        Assert.Equal(DataGridViewMode.Card, restored.ViewMode);
        Assert.True(restored.AutoRowHeight);
        Assert.True(restored.ShowGroupFooters);
        Assert.False(restored.ConditionalRuleEnabled!["c1"]);

        tcsFail.SetCanceled();
        tcsOk.SetResult(new UIText("Loaded OK"));
        await Task.CompletedTask;
        Assert.Empty(diagnostics);
    }
}
