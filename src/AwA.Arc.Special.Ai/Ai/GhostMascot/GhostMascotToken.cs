namespace AwA.Arc.Special.Ai;

/// <summary>
/// Geometry and accent-independent mixes of <see cref="GhostMascot"/>, matching official <c>TKCode.Arc</c>'s
/// <c>GhostMascotToken</c> 1:1: below <see cref="CompactSize"/> (56px) the compact drawing takes over; the form shade,
/// floating ground shadow, and sheet tone hairline are drawn at these strengths.
/// </summary>
internal readonly struct GhostMascotToken
{
    /// <summary>The size (px) under which the compact drawing is used (56).</summary>
    public const double CompactSize = 56.0;

    /// <summary>The width in px of the sheet tone's hairline edge (1).</summary>
    public const double HairlineWidth = 1.0;

    /// <summary>How far a custom sheet color is mixed toward black for its eyes (0.72).</summary>
    public const double EyeDarkMix = 0.72;

    /// <summary>The opacity of the form shade, a darker tone of the sheet clipped to it (0.16 light, 0.2 dark).</summary>
    public double ShadeOpacity { get; init; }

    /// <summary>The opacity of the ground shadow at rest (0.14 light, 0.32 dark).</summary>
    public double GroundOpacity { get; init; }

    /// <summary>Resolves light or dark mode token values.</summary>
    public static GhostMascotToken Resolve(bool isDarkMode) => new()
    {
        ShadeOpacity = isDarkMode ? 0.20 : 0.16,
        GroundOpacity = isDarkMode ? 0.32 : 0.14,
    };
}
