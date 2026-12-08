namespace AwA.Arc.Audio;

/// <summary>Registration helper for AwA.Arc.Audio controls.</summary>
public static class ArcAudioControls
{
    private static bool s_registered;

    public static void Register()
    {
        if (s_registered) return;
        s_registered = true;
        ArcControls.Register();
        ArcAudioTailwind.Register();
    }
}
