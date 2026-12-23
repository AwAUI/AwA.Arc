using AwA.Arc.DataGrid;
using AwAUI;
using AwAUI.UI;

namespace AwA.Arc.Productivity.Tests.Issue24DataGrid;

[Collection("ProductivityTheme")]
public sealed class Issue24FilteringAndGroupingTests
{
    private static DataGridStore CreateStore()
    {
        var cols = new List<DataGridColumn>
        {
            new("name", "Name", DataGridColumnType.Text) { Width = 140 },
            new("region", "Region", DataGridColumnType.Select) { Width = 100, SelectOptions = ["NA", "EMEA", "APAC"] },
            new("amount", "Amount", DataGridColumnType.Currency)
            {
                Width = 120,
                Aggregate = DataGridAggregate.Sum,
                AdditionalAggregates =
                [
                    new DataGridAggregateDefinition(DataGridAggregate.Avg, "Avg"),
                    new DataGridAggregateDefinition(
                        DataGridAggregate.Custom,
                        "Median",
                        customDelegate: vals =>
                        {
                            var nums = vals.OfType<decimal>().OrderBy(x => x).ToList();
                            if (nums.Count == 0) return null;
                            int mid = nums.Count / 2;
                            return nums.Count % 2 == 1 ? nums[mid] : (nums[mid - 1] + nums[mid]) / 2m;
                        }),
                ],
            },
            new("active", "Active", DataGridColumnType.Boolean) { Width = 80 },
            new("date", "Date", DataGridColumnType.Date) { Width = 110 },
            new("note", "Note", DataGridColumnType.Text) { Width = 140, Filterable = false },
        };

        var rows = new List<DataGridRow>
        {
            new("r1", new Dictionary<string, object?> { ["name"] = "Alpha Corp", ["region"] = "NA", ["amount"] = 100m, ["active"] = true, ["date"] = new DateOnly(2026, 1, 10), ["note"] = "VIP" }),
            new("r2", new Dictionary<string, object?> { ["name"] = "Alpine Labs", ["region"] = "NA", ["amount"] = 300m, ["active"] = false, ["date"] = new DateOnly(2026, 2, 15), ["note"] = "" }),
            new("r3", new Dictionary<string, object?> { ["name"] = "Beta Systems", ["region"] = "EMEA", ["amount"] = 200m, ["active"] = true, ["date"] = new DateOnly(2026, 3, 20), ["note"] = null }),
            new("r4", new Dictionary<string, object?> { ["name"] = "Gamma Group", ["region"] = "APAC", ["amount"] = 500m, ["active"] = true, ["date"] = new DateOnly(2026, 4, 5), ["note"] = "Renewal" }),
            new("r5", new Dictionary<string, object?> { ["name"] = "", ["region"] = "EMEA", ["amount"] = 400m, ["active"] = false, ["date"] = new DateOnly(2026, 5, 1), ["note"] = "Hold" }),
        };

        return new DataGridStore(cols, rows);
    }

    [Fact]
    public void FilterOperators_StartsWithEndsWith_AllOperators_AndOrCombinators()
    {
        var store = CreateStore();
        var nameCol = store.GetColumn("name")!;
        var amtCol = store.GetColumn("amount")!;

        // Expression ^prefix and suffix$
        Assert.True(DataGridFilterExpression.Evaluate("Alpha Corp", nameCol, "^alp"));
        Assert.False(DataGridFilterExpression.Evaluate("Beta Systems", nameCol, "^alp"));
        Assert.True(DataGridFilterExpression.Evaluate("Alpha Corp", nameCol, "corp$"));
        Assert.False(DataGridFilterExpression.Evaluate("Alpha Corp", nameCol, "labs$"));

        // Structured operators
        Assert.True(DataGridFilterExpression.EvaluateOperator("Alpha Corp", nameCol, DataGridFilterOperator.Equals, "alpha corp"));
        Assert.True(DataGridFilterExpression.EvaluateOperator("Alpha Corp", nameCol, DataGridFilterOperator.NotEquals, "Beta"));
        Assert.True(DataGridFilterExpression.EvaluateOperator("Alpha Corp", nameCol, DataGridFilterOperator.Contains, "pha"));
        Assert.True(DataGridFilterExpression.EvaluateOperator("Alpha Corp", nameCol, DataGridFilterOperator.NotContains, "xyz"));
        Assert.True(DataGridFilterExpression.EvaluateOperator("Alpha Corp", nameCol, DataGridFilterOperator.StartsWith, "Al"));
        Assert.True(DataGridFilterExpression.EvaluateOperator("Alpha Corp", nameCol, DataGridFilterOperator.EndsWith, "orp"));
        Assert.True(DataGridFilterExpression.EvaluateOperator(200m, amtCol, DataGridFilterOperator.GreaterThan, "150"));
        Assert.True(DataGridFilterExpression.EvaluateOperator(200m, amtCol, DataGridFilterOperator.GreaterThanOrEqual, "200"));
        Assert.True(DataGridFilterExpression.EvaluateOperator(200m, amtCol, DataGridFilterOperator.LessThan, "250"));
        Assert.True(DataGridFilterExpression.EvaluateOperator(200m, amtCol, DataGridFilterOperator.LessThanOrEqual, "200"));
        Assert.True(DataGridFilterExpression.EvaluateOperator(200m, amtCol, DataGridFilterOperator.Between, "100", "300"));
        Assert.True(DataGridFilterExpression.EvaluateOperator("", nameCol, DataGridFilterOperator.IsEmpty, null));
        Assert.True(DataGridFilterExpression.EvaluateOperator("x", nameCol, DataGridFilterOperator.IsNotEmpty, null));

        // Per-column OR rule combinator
        var orView = DataGridView.Build(store, new DataGridViewQuery
        {
            Filters = new Dictionary<string, DataGridFilter>
            {
                ["name"] = new DataGridFilter
                {
                    Combinator = DataGridFilterCombinator.Or,
                    Rules =
                    [
                        new DataGridFilterRule { ColumnKey = "name", Operator = DataGridFilterOperator.StartsWith, Value = "Alp" },
                        new DataGridFilterRule { ColumnKey = "name", Operator = DataGridFilterOperator.EndsWith, Value = "Group" },
                    ],
                },
            },
        });
        Assert.Equal(3, orView.FilteredRows.Count);

        // Nested DataGridFilterGroup (AND containing OR subgroup)
        var group = new DataGridFilterGroup
        {
            Combinator = DataGridFilterCombinator.And,
            Rules = [new DataGridFilterRule { ColumnKey = "amount", Operator = DataGridFilterOperator.GreaterThanOrEqual, Value = "200" }],
            Groups =
            [
                new DataGridFilterGroup
                {
                    Combinator = DataGridFilterCombinator.Or,
                    Rules =
                    [
                        new DataGridFilterRule { ColumnKey = "region", Operator = DataGridFilterOperator.Equals, Value = "NA" },
                        new DataGridFilterRule { ColumnKey = "region", Operator = DataGridFilterOperator.Equals, Value = "APAC" },
                    ],
                },
            ],
        };
        var grpView = DataGridView.Build(store, new DataGridViewQuery { FilterGroup = group });
        Assert.Equal(2, grpView.FilteredRows.Count);
        Assert.Contains(grpView.FilteredRows, r => r.Id == "r2");
        Assert.Contains(grpView.FilteredRows, r => r.Id == "r4");
    }

    [Fact]
    public void RegexSearch_FindController_AndSubstringHighlight()
    {
        var store = CreateStore();
        var view = DataGridView.Build(store, new DataGridViewQuery
        {
            SearchQuery = "^(Alpha|Gamma)",
            SearchRegex = true,
        });
        Assert.Equal(2, view.FilteredRows.Count);

        // Find controller regex search + invalid regex handling + replace
        var fullView = DataGridView.Build(store);
        var find = new DataGridFindController { Query = "Alp\\w+", UseRegex = true };
        Assert.Equal(2, find.Search(store, fullView));
        Assert.Null(find.RegexError);

        find.Query = "[unclosed";
        Assert.Equal(0, find.Search(store, fullView));
        Assert.NotNull(find.RegexError);

        // Substring highlight segments
        var segs = DataGridSearchHighlighter.SplitSegments("Alpha Corp Alpha", "Alpha", matchCase: true);
        Assert.Equal(3, segs.Count);
        Assert.True(segs[0].Highlighted);
        Assert.False(segs[1].Highlighted);
        Assert.True(segs[2].Highlighted);
    }

    [Fact]
    public void Grouping_CustomAndMultipleAggregates_AndGroupFooters()
    {
        var store = CreateStore();
        var view = DataGridView.Build(store, new DataGridViewQuery
        {
            GroupBy = ["region"],
            ShowGroupFooters = true,
        });

        Assert.True(view.IsGrouped);
        Assert.Equal(3, view.Groups!.Count);
        Assert.Contains(view.BodyLines, l => l.IsGroupFooter);

        // Totals include Sum, Avg, and custom Median (values: 100,200,300,400,500 -> Sum=1500, Avg=300, Median=300)
        var amtTotals = view.AllTotals["amount"];
        Assert.Equal(3, amtTotals.Count);
        Assert.Equal(1500m, amtTotals[0].Value);
        Assert.Equal(300m, amtTotals[1].Value);
        Assert.Equal("Median", amtTotals[2].Label);
        Assert.Equal(300m, amtTotals[2].Value);

        // Expand/collapse IDs helper
        var groupIds = view.GetAllGroupIds();
        Assert.Equal(3, groupIds.Count);
    }

    [Fact]
    public void FilterPanel_HeaderFilterPopup_GroupPanel_AndConditionBuilder_MountWithoutDiagnostics()
    {
        using var host = new ProductivityHost(1280, 720);
        var diagnostics = new List<UIDiagnostic>();
        host.Root.Diagnostic += diagnostics.Add;

        var store = CreateStore();
        var grid = new AwA.Arc.DataGrid.DataGrid
        {
            Store = store,
            Title = "Sales",
            ShowGroupPanel = true,
            ShowGroupFooters = true,
            Height = 560f,
        };
        host.Mount(grid);

        Assert.Empty(diagnostics);
        // Active filter panel auto-hides when no filter is active
        Assert.Empty(host.FindAll(e => e.GetAttribute("data-slot") == "arc-datagrid-active-filters"));
        // Group panel is visible
        Assert.NotEmpty(host.FindAll(e => e.GetAttribute("data-slot") == "arc-datagrid-group-panel"));

        // Apply filter via layout state -> active filter panel shows chips
        var state = grid.GetLayoutState();
        state.Filters["region"] = new DataGridFilterState { Values = ["NA"] };
        state.FilterGroup = new DataGridFilterGroupState
        {
            Combinator = DataGridFilterCombinator.And,
            Rules = [new DataGridFilterRuleState { ColumnKey = "amount", Operator = DataGridFilterOperator.GreaterThanOrEqual, Value = "100" }],
        };
        state.GroupBy = ["region"];
        grid.SetLayoutState(state);
        host.Frame();

        Assert.NotEmpty(host.FindAll(e => e.GetAttribute("data-slot") == "arc-datagrid-active-filters"));
        Assert.NotEmpty(host.FindAll(e => e.GetAttribute("data-slot") == "arc-datagrid-group-footer"));
        Assert.Empty(diagnostics);

        // Save preset and clear filters -> panel auto-hides again
        grid.SaveFilterPreset("NA High");
        grid.ClearAllFilters();
        host.Frame();
        Assert.Empty(host.FindAll(e => e.GetAttribute("data-slot") == "arc-datagrid-active-filters"));

        // Open condition editor dialog
        grid.OpenConditionEditor();
        host.Frame();
        Assert.NotEmpty(host.FindAll(e => e.GetAttribute("data-slot") == "arc-datagrid-condition-editor"));
        Assert.Empty(diagnostics);
    }

    [Fact]
    public void HeaderFilterPopup_CheckboxAndLabelClick_ToggleDraftSelectionExactlyOnce()
    {
        using var host = new ProductivityHost(1100, 620);
        var store = new DataGridStore(
        [
            new DataGridColumn("status", "Status", DataGridColumnType.Text) { Width = 200 },
        ],
        [
            new DataGridRow("r1", new Dictionary<string, object?> { ["status"] = "Active" }),
            new DataGridRow("r2", new Dictionary<string, object?> { ["status"] = "Closed" }),
            new DataGridRow("r3", new Dictionary<string, object?> { ["status"] = "Failed" }),
            new DataGridRow("r4", new Dictionary<string, object?> { ["status"] = "Pending" }),
        ]);

        var grid = new AwA.Arc.DataGrid.DataGrid { Store = store, Height = 520f };
        host.Mount(grid);

        // Open header filter popup for "status"
        var filterBtn = Assert.Single(host.FindAll(e => e.GetAttribute("data-slot") == "arc-datagrid-header-filter-btn"));
        host.Click(filterBtn);
        host.Frame();

        var popup = Assert.Single(host.FindAll(e => e.GetAttribute("data-slot") == "arc-datagrid-filter-popup"));
        List<Element> GetPopupCheckboxes()
        {
            var found = new List<Element>();
            void Walk(Element el)
            {
                if (el.GetAttribute("role") == "checkbox") found.Add(el);
                for (int i = 0; i < el.Children.Count; i++) Walk(el.Children[i]);
            }
            Walk(popup);
            return found;
        }

        // Initially all 4 value checkboxes are unchecked
        var checkboxes = GetPopupCheckboxes();
        Assert.Equal(4, checkboxes.Count);
        Assert.All(checkboxes, cb => Assert.Equal("false", cb.GetAttribute("aria-checked")));

        // 1. Click directly on the first checkbox square ("Active") -> must toggle ONCE to checked
        var activeCbRect = checkboxes[0].GetBoundingClientRect();
        host.ClickPoint(new Point(activeCbRect.Left + activeCbRect.Width * 0.5f, activeCbRect.Top + activeCbRect.Height * 0.5f));
        popup = Assert.Single(host.FindAll(e => e.GetAttribute("data-slot") == "arc-datagrid-filter-popup"));
        checkboxes = GetPopupCheckboxes();
        Assert.Equal("true", checkboxes[0].GetAttribute("aria-checked"));
        Assert.Equal("false", checkboxes[1].GetAttribute("aria-checked"));

        // 2. Click directly on the "Active" checkbox square again -> must toggle ONCE back to unchecked
        activeCbRect = checkboxes[0].GetBoundingClientRect();
        host.ClickPoint(new Point(activeCbRect.Left + activeCbRect.Width * 0.5f, activeCbRect.Top + activeCbRect.Height * 0.5f));
        popup = Assert.Single(host.FindAll(e => e.GetAttribute("data-slot") == "arc-datagrid-filter-popup"));
        checkboxes = GetPopupCheckboxes();
        Assert.Equal("false", checkboxes[0].GetAttribute("aria-checked"));

        // 3. Re-check "Active" via checkbox square and check "Closed" via clicking its row right edge (outside checkbox)
        activeCbRect = checkboxes[0].GetBoundingClientRect();
        host.ClickPoint(new Point(activeCbRect.Left + activeCbRect.Width * 0.5f, activeCbRect.Top + activeCbRect.Height * 0.5f));
        popup = Assert.Single(host.FindAll(e => e.GetAttribute("data-slot") == "arc-datagrid-filter-popup"));
        checkboxes = GetPopupCheckboxes();
        var closedCbRect = checkboxes[1].GetBoundingClientRect();
        host.ClickPoint(new Point(closedCbRect.Right + 16f, closedCbRect.Top + closedCbRect.Height * 0.5f));

        popup = Assert.Single(host.FindAll(e => e.GetAttribute("data-slot") == "arc-datagrid-filter-popup"));
        checkboxes = GetPopupCheckboxes();
        Assert.Equal("true", checkboxes[0].GetAttribute("aria-checked"));
        Assert.Equal("true", checkboxes[1].GetAttribute("aria-checked"));
        Assert.Equal("false", checkboxes[2].GetAttribute("aria-checked"));
        Assert.Equal("false", checkboxes[3].GetAttribute("aria-checked"));
    }
}
