namespace AwA.Arc.Blocks;

/// <summary>Registers the <c>AwA.Arc.Blocks.Marketing</c> Tailwind stylesheet.</summary>
public static class ArcBlocksMarketingControls
{
    public static void Register()
    {
        ArcControls.RegisterPrimitives();
        ArcChartsControls.Register();
        ArcTablesControls.Register();
        ArcExtrasControls.Register();
        GradientMesh.ArcGradientMeshControls.Register();
        ArcBlocksCoreControls.Register();
        ArcBlocksMarketingTailwind.Register();
    }
}
