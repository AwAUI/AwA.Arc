namespace AwA.Arc.Special.Ai;

/// <summary>Registers all bundled Tailwind stylesheets across every <c>AwA.Arc.Special.Ai.*</c> (and <c>AwA.Arc.Special.Growth</c>) package.</summary>
public static class ArcSpecialAiControls
{
    public static void Register()
    {
        ArcSpecialAiAgentsControls.Register();
        ArcSpecialAiWritingControls.Register();
        ArcSpecialAiOpsControls.Register();
        ArcSpecialAiMultimodalControls.Register();
        ArcSpecialAiMascotsControls.Register();
        ArcSpecialGrowthControls.Register();
    }
}
