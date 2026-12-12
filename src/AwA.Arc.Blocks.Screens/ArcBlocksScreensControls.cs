namespace AwA.Arc.Blocks;

/// <summary>Registers all bundled Tailwind stylesheets across every <c>AwA.Arc.Blocks.Screens.*</c> package.</summary>
public static class ArcBlocksScreensControls
{
    public static void Register()
    {
        ArcBlocksScreensCommerceControls.Register();
        ArcBlocksScreensSupportControls.Register();
        ArcBlocksScreensWorkspaceControls.Register();
    }
}
