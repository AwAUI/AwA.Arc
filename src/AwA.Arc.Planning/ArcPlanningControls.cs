using System.Runtime.CompilerServices;

namespace AwA.Arc.Planning;

/// <summary>Registers the bundled <c>AwA.Arc.Planning</c> Tailwind stylesheet.</summary>
public static class ArcPlanningControls
{
    #pragma warning disable CA2255
    [ModuleInitializer]
    #pragma warning restore CA2255
    internal static void Initialize()
    {
        ArcThemeManager.AddStyleRegistrar(Register);
    }

    public static void Register() => ArcPlanningTailwind.Register();
}
