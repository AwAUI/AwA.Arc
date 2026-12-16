namespace AwA.Arc.Blocks;

/// <summary>Registers the <c>AwA.Arc.Blocks.Screens.Support</c> Tailwind stylesheet.</summary>
public static class ArcBlocksScreensSupportControls
{
    public static void Register()
    {
        ArcControls.RegisterPrimitives();
        ArcChartsControls.Register();
        ArcTablesControls.Register();
        ArcExtrasControls.Register();
        ArcBlocksCoreControls.Register();
        ArcBlocksScreensSupportTailwind.Register();
    }
}
