namespace AwA.Arc.Graphics3D;

/// <summary>Registration helper for AwA.Arc.Graphics3D controls.</summary>
public static class ArcGraphics3DControls
{
    private static bool s_registered;

    public static void Register()
    {
        if (s_registered) return;
        s_registered = true;
        ArcControls.Register();
        ArcGraphics3DTailwind.Register();
    }
}
