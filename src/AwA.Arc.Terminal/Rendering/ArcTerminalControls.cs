namespace AwA.Arc.Terminal;

/// <summary>Registration helper for AwA.Arc.Terminal controls.</summary>
public static class ArcTerminalControls
{
    private static bool s_registered;

    public static void Register()
    {
        if (s_registered) return;
        s_registered = true;
        ArcControls.Register();
        ArcTerminalTailwind.Register();
    }
}
