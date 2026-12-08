namespace AwA.Arc.QrCode;

/// <summary>Registration helper for AwA.Arc.QrCode controls.</summary>
public static class ArcQrCodeControls
{
    private static bool s_registered;

    public static void Register()
    {
        if (s_registered) return;
        s_registered = true;
        ArcControls.Register();
        ArcQrCodeTailwind.Register();
    }
}
