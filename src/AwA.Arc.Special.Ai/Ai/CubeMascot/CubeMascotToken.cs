using AwAUI;

namespace AwA.Arc.Special.Ai;

/// <summary>
/// Geometry and OKLab shading tokens of <see cref="CubeMascot"/> matching official <c>TKCode.Arc.CubeMascotToken</c>:
/// below 56px the compact drawing takes over; the top face is mixed toward white and the shaded side toward black by
/// accent-independent amounts; the contact shadow and printed lines are drawn at theme-calibrated opacities.
/// </summary>
internal readonly record struct CubeMascotTokens(
    double CompactBelow,
    double TopLift,
    double FrontShade,
    double SideShade,
    Color ShadowColor,
    double ShadowOpacity,
    double LineOpacity)
{
    public static CubeMascotTokens Resolve(ArcDesignTokens tokens)
    {
        bool isDark = tokens.IsDark;
        return new CubeMascotTokens(
            CompactBelow: 56.0,
            TopLift: isDark ? 0.14 : 0.2,
            FrontShade: isDark ? 0.1 : 0.0,
            SideShade: isDark ? 0.4 : 0.26,
            ShadowColor: isDark ? Oklch.MixOklab(tokens.Background, Color.Black, 0.7) : tokens.Foreground,
            ShadowOpacity: isDark ? 0.55 : 0.12,
            LineOpacity: 0.7);
    }
}
