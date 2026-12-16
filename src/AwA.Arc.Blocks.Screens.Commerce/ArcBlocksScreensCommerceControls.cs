namespace AwA.Arc.Blocks;

/// <summary>Registers the <c>AwA.Arc.Blocks.Screens.Commerce</c> Tailwind stylesheet.</summary>
public static class ArcBlocksScreensCommerceControls
{
    public static void Register()
    {
        ArcControls.RegisterPrimitives();
        ArcChartsControls.Register();
        ArcTablesControls.Register();
        ArcExtrasControls.Register();
        ArcBlocksCoreControls.Register();
        ArcBlocksScreensCommerceTailwind.Register();
    }
}
