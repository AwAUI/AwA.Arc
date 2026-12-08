namespace AwA.Arc.Video;

/// <summary>Registration helper for AwA.Arc.Video controls.</summary>
public static class ArcVideoControls
{
    private static bool s_registered;

    public static void Register()
    {
        if (s_registered) return;
        s_registered = true;
        ArcControls.Register();
        ArcVideoTailwind.Register();
    }
}
