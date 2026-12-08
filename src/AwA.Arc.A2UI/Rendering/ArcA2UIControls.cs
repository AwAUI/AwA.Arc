namespace AwA.Arc.A2UI;

/// <summary>Registration helper for AwA.Arc.A2UI controls.</summary>
public static class ArcA2UIControls
{
    private static bool s_registered;

    public static void Register()
    {
        if (s_registered) return;
        s_registered = true;
        ArcControls.Register();
        ArcA2UITailwind.Register();
    }
}
