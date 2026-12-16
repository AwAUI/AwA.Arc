namespace AwA.Arc.Blocks;

/// <summary>Registers the <c>AwA.Arc.Blocks.Analytics</c> Tailwind stylesheet.</summary>
public static class ArcBlocksAnalyticsControls
{
    public static void Register()
    {
        ArcControls.RegisterPrimitives();
        ArcChartsControls.Register();
        ArcTablesControls.Register();
        ArcExtrasControls.Register();
        AdvancedCharts.ArcAdvancedChartsControls.Register();
        ArcBlocksCoreControls.Register();
        ArcBlocksAnalyticsTailwind.Register();
    }
}
