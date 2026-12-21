using AwAUI;

namespace AwA.Arc.Planning.Tests;

[Collection("PlanningTheme")]
public sealed class PivotGridTests
{
    private sealed record SaleRow(string Region, string Country, string Quarter, string Segment, double Revenue);

    private static readonly SaleRow[] s_sales =
    [
        new("Americas", "US", "Q1", "Enterprise", 100),
        new("Americas", "US", "Q2", "Enterprise", 150),
        new("Americas", "Canada", "Q1", "SMB", 40),
        new("EMEA", "UK", "Q1", "Enterprise", 90),
        new("EMEA", "Germany", "Q2", "SMB", 120),
        new("APAC", "Japan", "Q1", "Enterprise", 60),
    ];

    [Fact]
    public void PivotEngine_SupportsNestedDimsSubtotalsTopNAndDrillDownWithTypedAndDictRows()
    {
        var fields = new List<PivotField>
        {
            PivotField.Dimension<SaleRow>("region", "Region", r => r.Region, PivotZone.Rows),
            PivotField.Dimension<SaleRow>("country", "Country", r => r.Country, PivotZone.Rows),
            PivotField.Dimension<SaleRow>("quarter", "Quarter", r => r.Quarter, PivotZone.Columns),
            PivotField.Measure<SaleRow>("revenue", "Revenue", r => r.Revenue, PivotAggregate.Sum, "N0"),
        };

        var res = PivotEngine.Compute(s_sales, fields);
        // Grand total = 560
        Assert.Equal(560, res.Values[res.Rows.Count - 1, res.Columns.Count - 1]);
        Assert.Contains(res.Rows, r => r.Label == "Americas" && r.IsSubtotal);
        Assert.Contains(res.Rows, r => r.Label == "US" && r.Depth == 1);

        // Top 1 region by revenue => Americas only (290 > 210 > 60)
        var top1 = PivotEngine.Compute(s_sales, fields, new PivotTopNFilter("region", "revenue", 1));
        Assert.Equal(290, top1.Values[top1.Rows.Count - 1, top1.Columns.Count - 1]);

        // Drill-down on Americas/US, Q1 returns exact 1 fact row
        var drilled = PivotEngine.DrillDown(s_sales, fields, ["Americas", "US"], ["Q1"]);
        Assert.Single(drilled);
        Assert.Equal(100, ((SaleRow)drilled[0]).Revenue);

        // Dictionary row support (zero reflection)
        var dictRows = new List<object>
        {
            new Dictionary<string, object?> { ["region"] = "EMEA", ["rev"] = 42.5 },
            new Dictionary<string, object?> { ["region"] = "EMEA", ["rev"] = 57.5 },
        };
        var dictFields = new List<PivotField>
        {
            new("region", "Region", PivotZone.Rows),
            new("rev", "Revenue", PivotZone.Values, PivotAggregate.Sum),
        };
        var dictRes = PivotEngine.Compute(dictRows, dictFields);
        Assert.Equal(100.0, dictRes.Values[dictRes.Rows.Count - 1, 0]);
    }

    [Fact]
    public async Task PivotGrid_HandlesConfiguratorAndRemoteErrorRetry()
    {
        var remote = new FakeRemoteSource();
        var fields = new List<PivotField>
        {
            PivotField.Dimension<SaleRow>("region", "Region", r => r.Region, PivotZone.Rows),
            PivotField.Measure<SaleRow>("revenue", "Revenue", r => r.Revenue, PivotAggregate.Sum),
        };

        var grid = new PivotGrid { Fields = fields, RemoteSource = remote };
        using var host = new PlanningHost();
        host.Mount(grid);
        await Task.Delay(30);
        host.Frame();

        // First call fails -> error banner visible
        Assert.NotNull(grid.ErrorMessage);
        Assert.NotNull(host.FindBySlot("arc-pivot-error"));

        // Retry succeeds!
        remote.ShouldFail = false;
        await grid.RefreshRemoteAsync();
        host.Frame();
        Assert.Null(grid.ErrorMessage);
        Assert.NotNull(grid.CurrentResult);
        Assert.Equal(42.0, grid.CurrentResult!.Values[0, 0]);
    }

    private sealed class FakeRemoteSource : IPivotRemoteSource
    {
        public bool ShouldFail { get; set; } = true;

        public Task<PivotResult> QueryAsync(PivotRemoteRequest request, CancellationToken cancellationToken)
        {
            if (ShouldFail) throw new InvalidOperationException("Remote OLAP offline");
            var rowNode = new PivotAxisNode("GT", "Grand Total", [], 0, false, true, false, false);
            var colNode = new PivotAxisNode("GT", "Total", [], 0, false, true, false, false);
            var res = new PivotResult([rowNode], [colNode], request.Fields.Where(f => f.Zone == PivotZone.Values).ToList(),
                new double?[,] { { 42.0 } }, new string?[,] { { "42" } }, 1, 1);
            return Task.FromResult(res);
        }
    }
}
