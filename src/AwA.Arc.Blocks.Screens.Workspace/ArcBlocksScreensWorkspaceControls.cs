namespace AwA.Arc.Blocks;

/// <summary>Registers the <c>AwA.Arc.Blocks.Screens.Workspace</c> Tailwind stylesheet.</summary>
public static class ArcBlocksScreensWorkspaceControls
{
    public static void Register()
    {
        ArcControls.RegisterPrimitives();
        ArcChartsControls.Register();
        ArcTablesControls.Register();
        ArcExtrasControls.Register();
        ArcBlocksCoreControls.Register();
        ArcBlocksScreensWorkspaceTailwind.Register();
    }
}
