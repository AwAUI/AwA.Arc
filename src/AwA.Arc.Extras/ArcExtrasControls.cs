using System.Runtime.CompilerServices;

namespace AwA.Arc;

/// <summary>Registers the bundled <c>AwA.Arc.Extras</c> Tailwind stylesheet.</summary>
public static class ArcExtrasControls
{
    #pragma warning disable CA2255
    [ModuleInitializer]
    #pragma warning restore CA2255
    internal static void Initialize()
    {
        ArcThemeManager.AddStyleRegistrar(Register);
    }

    public static void Register() => ArcExtrasTailwind.Register();
}
