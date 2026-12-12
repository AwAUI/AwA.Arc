namespace AwA.Arc.Special;

/// <summary>Registers all bundled Tailwind stylesheets across every <c>AwA.Arc.Special.*</c> package.</summary>
public static class ArcSpecialControls
{
    public static void Register()
    {
        ArcSpecialMotionControls.Register();
        ArcSpecialSurfacesControls.Register();
        ArcSpecialVisualsControls.Register();
    }
}
