using System.Globalization;
using AwA.Arc.Reporting;

namespace AwA.Arc.Reporting.Tests;

public sealed class ReportExpressionTests
{
    private sealed record SaleItem(string Customer, string Region, decimal Amount, int Qty);

    [Fact]
    public void EvaluatesNestedDictionaryFields_AndTypedGettersWithoutReflection()
    {
        var dictRow = new DictionaryReportRow(new Dictionary<string, object?>
        {
            ["Customer"] = new Dictionary<string, object?> { ["Name"] = "Northwind" },
            ["Amount"] = 125.50m,
        });
        var ctx = new ReportExpressionContext { CurrentRow = dictRow };

        Assert.Equal("Northwind", ReportExpressionEvaluator.Evaluate("[Customer.Name]", ctx));
        Assert.Equal("Northwind", ReportExpressionEvaluator.Evaluate("Customer.Name", ctx));
        Assert.Equal(251.00m, ReportExpressionEvaluator.Evaluate("[Amount] * 2", ctx));

        var items = new[]
        {
            new SaleItem("Alpha", "East", 100m, 2),
            new SaleItem("Beta", "West", 250m, 5),
        };
        var getters = new Dictionary<string, Func<SaleItem, object?>>
        {
            ["Customer"] = static x => x.Customer,
            ["Region"] = static x => x.Region,
            ["Amount"] = static x => x.Amount,
            ["Qty"] = static x => x.Qty,
        };
        ReportDataSource ds = ReportDataSource.FromTyped(items, getters);
        var typedCtx = new ReportExpressionContext { CurrentRow = ds.Rows[1], ReportRows = ds.Rows };
        Assert.Equal("Beta", ReportExpressionEvaluator.Evaluate("Customer", typedCtx));
        Assert.Equal(350m, ReportExpressionEvaluator.Evaluate("Sum([Amount], \"Report\")", typedCtx));
    }

    [Fact]
    public void EvaluatesAggregates_BuiltIns_Conditionals_Strings_AndFormat()
    {
        var rows = new List<IReportRow>
        {
            new DictionaryReportRow(new Dictionary<string, object?> { ["Amount"] = 10m }),
            new DictionaryReportRow(new Dictionary<string, object?> { ["Amount"] = 20m }),
            new DictionaryReportRow(new Dictionary<string, object?> { ["Amount"] = 30m }),
        };
        var groupRows = new List<IReportRow> { rows[0], rows[1] };
        var pageRows = new List<IReportRow> { rows[2] };
        var now = new DateTimeOffset(2026, 5, 10, 9, 30, 0, TimeSpan.Zero);

        var ctx = new ReportExpressionContext
        {
            CurrentRow = rows[1],
            GroupRows = groupRows,
            ReportRows = rows,
            PageRows = pageRows,
            PageNumber = 2,
            TotalPages = 5,
            RowNumber = 2,
            PrintDate = now,
            DefaultAggregateScope = "Group",
            Culture = CultureInfo.InvariantCulture,
        };

        Assert.Equal(30m, ReportExpressionEvaluator.Evaluate("Sum([Amount])", ctx));
        Assert.Equal(60m, ReportExpressionEvaluator.Evaluate("Sum([Amount], \"Report\")", ctx));
        Assert.Equal(30m, ReportExpressionEvaluator.Evaluate("Sum([Amount], \"Page\")", ctx));
        Assert.Equal(15m, ReportExpressionEvaluator.Evaluate("Avg([Amount])", ctx));
        Assert.Equal(2, ReportExpressionEvaluator.Evaluate("Count()", ctx));
        Assert.Equal(3, ReportExpressionEvaluator.Evaluate("Count([Amount], \"Report\")", ctx));
        Assert.Equal(10m, ReportExpressionEvaluator.Evaluate("Min([Amount])", ctx));
        Assert.Equal(30m, ReportExpressionEvaluator.Evaluate("Max([Amount], \"Report\")", ctx));

        Assert.Equal("Page 2 of 5", ReportExpressionEvaluator.Evaluate("\"Page \" + PageNumber + \" of \" + TotalPages", ctx));
        Assert.Equal("2026-05-10", ReportExpressionEvaluator.Evaluate("Format(PrintDate, \"yyyy-MM-dd\")", ctx));
        Assert.Equal("20.00", ReportExpressionEvaluator.Evaluate("Format([Amount], \"N2\")", ctx));
        Assert.Equal("HIGH", ReportExpressionEvaluator.Evaluate("IIF([Amount] >= 20, Upper(\"high\"), \"low\")", ctx));
        Assert.Equal("abc", ReportExpressionEvaluator.Evaluate("Trim(Lower(\"  ABC  \"))", ctx));
        Assert.Equal("He", ReportExpressionEvaluator.Evaluate("Left(\"Hello\", 2)", ctx));
        Assert.Equal("lo", ReportExpressionEvaluator.Evaluate("Right(\"Hello\", 2)", ctx));
        Assert.Equal("ell", ReportExpressionEvaluator.Evaluate("Substr(\"Hello\", 1, 3)", ctx));
        Assert.Equal("Row #2: 20", ReportExpressionEvaluator.EvaluateTemplate("Row #{{RowNumber}}: {{Amount}}", ctx));
        Assert.Equal(12.35m, ReportExpressionEvaluator.Evaluate("Round(12.345, 2)", ctx));
        Assert.Equal(true, ReportExpressionEvaluator.Evaluate("Contains(\"AwA.Arc.Reporting\", \"report\")", ctx));
    }

    [Fact]
    public void RequiresSecondPass_DetectsTotalPagesAndPageAggregates()
    {
        Assert.True(ReportExpressionEvaluator.RequiresSecondPass("\"Page \" + PageNumber + \" of \" + TotalPages"));
        Assert.True(ReportExpressionEvaluator.RequiresSecondPass("IIF(PageNumber == TotalPages, \"End\", \"Cont\")"));
        Assert.True(ReportExpressionEvaluator.RequiresSecondPass("Sum([Amount], \"Page\")"));
        Assert.True(ReportExpressionEvaluator.TemplateRequiresSecondPass("Total: {{TotalPages}}"));
        Assert.False(ReportExpressionEvaluator.RequiresSecondPass("Sum([Amount], \"Group\")"));
        Assert.False(ReportExpressionEvaluator.RequiresSecondPass("[Customer.Name]"));
    }

    [Fact]
    public void InvalidExpression_RecordsWarningWithoutThrowing()
    {
        var warnings = new List<string>();
        var ctx = new ReportExpressionContext();
        object? value = ReportExpressionEvaluator.Evaluate("UnknownFn(123", ctx, warnings);
        Assert.Null(value);
        Assert.Single(warnings);
    }
}
