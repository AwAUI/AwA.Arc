namespace AwA.Arc.GradientMesh;

/// <summary>Registration helper for AwA.Arc.GradientMesh controls.</summary>
public static class ArcGradientMeshControls
{
    private static bool s_registered;

    public static void Register()
    {
        if (s_registered) return;
        s_registered = true;
        ArcControls.Register();
        ArcGradientMeshTailwind.Register();
    }
}
