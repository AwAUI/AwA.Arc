using System.Runtime.CompilerServices;
using AwA.Arc.Gallery.Catalog;
using AwA.Arc.Planning;

namespace AwA.Arc.Gallery.Demos.Components;

public static partial class PivotGridDemo
{
    #pragma warning disable CA2255
    [ModuleInitializer]
    #pragma warning restore CA2255
    internal static void Register() => ComponentDemoRegistry.RegisterComponent("pivot-grid", BuildSpec);

    private sealed record SaleRow(string Region, string Country, string Quarter, double Revenue);

    private static readonly SaleRow[] s_sales =
    [
        new("Americas", "US", "Q1", 120_000),
        new("Americas", "US", "Q2", 155_000),
        new("Americas", "Canada", "Q1", 42_000),
        new("EMEA", "UK", "Q1", 95_000),
        new("EMEA", "Germany", "Q2", 130_000),
        new("APAC", "Japan", "Q1", 68_000),
        new("APAC", "Singapore", "Q2", 84_000),
    ];

    private static readonly PivotField[] s_fields =
    [
        PivotField.Dimension<SaleRow>("region", "Region", r => r.Region, PivotZone.Rows),
        PivotField.Dimension<SaleRow>("country", "Country", r => r.Country, PivotZone.Rows),
        PivotField.Dimension<SaleRow>("quarter", "Quarter", r => r.Quarter, PivotZone.Columns),
        PivotField.Measure<SaleRow>("revenue", "Revenue", r => r.Revenue, PivotAggregate.Sum, "N0"),
    ];

    public static ComponentPageSpec BuildSpec()
    {
        ArcPlanningControls.Register();
        return new(
            [
                new(
                    "Multi-dimension pivot table",
                    "Reflection-free typed getters with nested row/column dimensions, subtotals, grand totals, field zone configurator, and drill-down callbacks.",
                    toasts => new PivotGrid
                    {
                        Class = "w-full",
                        Fields = s_fields,
                        Rows = s_sales,
                        ShowConfigurator = true,
                        OnDrillDown = args => toasts.Show(new ToastOptions
                        {
                            Title = "Drill down",
                            Description = $"{args.MatchingRows.Count} source row(s)",
                            DurationMs = 1800,
                        }),
                    },
                    """
                    using AwA.Arc.Planning;

                    ArcPlanningControls.Register();
                    new PivotGrid
                    {
                        Fields =
                        [
                            PivotField.Dimension<SaleRow>("region", "Region", r => r.Region, PivotZone.Rows),
                            PivotField.Dimension<SaleRow>("quarter", "Quarter", r => r.Quarter, PivotZone.Columns),
                            PivotField.Measure<SaleRow>("revenue", "Revenue", r => r.Revenue, PivotAggregate.Sum, "N0"),
                        ],
                        Rows = sales,
                        ShowConfigurator = true,
                    };
                    """,
                    IsHero: true),
            ],
            [
                new("Fields", "IReadOnlyList<PivotField>?", "null", "Dimension and measure descriptors assigned to Row/Column/Value zones."),
                new("Rows", "IReadOnlyList<object>?", "null", "Typed records or dictionary rows aggregated without reflection."),
                new("TopN", "PivotTopNFilter?", "null", "Optional Top N dimension filter."),
                new("RemoteSource", "IPivotRemoteSource?", "null", "Optional async OLAP source with cancellation and Retry."),
                new("ShowConfigurator", "bool", "true", "Displays the interactive field zone configurator."),
            ]);
    }
}
