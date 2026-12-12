using System.Runtime.CompilerServices;

namespace AwA.Arc;

/// <summary>Registers all bundled stylesheets across AwA.Arc.Primitives, Charts, Tables, and Extras.</summary>
public static class ArcBundleControls
{
    #pragma warning disable CA2255
    [ModuleInitializer]
    #pragma warning restore CA2255
    internal static void Initialize()
    {
        ArcThemeManager.AddStyleRegistrar(Register);
    }

    public static void Register()
    {
        ArcControls.RegisterPrimitives();
        ArcChartsControls.Register();
        ArcTablesControls.Register();
        ArcExtrasControls.Register();
    }
}
