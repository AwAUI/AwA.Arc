using System.Runtime.CompilerServices;

namespace AwA.Arc;

/// <summary>Registers the bundled <c>AwA.Arc.Editor.Controls</c> Tailwind stylesheet.</summary>
public static class ArcEditorControls
{
    private static bool s_registered;

    #pragma warning disable CA2255
    [ModuleInitializer]
    #pragma warning restore CA2255
    internal static void Initialize()
    {
        ArcThemeManager.AddStyleRegistrar(Register);
    }

    public static void Register()
    {
        if (s_registered) return;
        s_registered = true;
        ArcControls.RegisterPrimitives();
        ArcEditorControlsTailwind.Register();
    }
}
