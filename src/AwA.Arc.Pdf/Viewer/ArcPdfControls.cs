namespace AwA.Arc.Pdf;

/// <summary>Registration helper for AwA.Arc.Pdf controls.</summary>
public static class ArcPdfControls
{
    private static bool s_registered;

    public static void Register()
    {
        if (s_registered) return;
        s_registered = true;
        ArcControls.Register();
        ArcPdfTailwind.Register();
    }
}
