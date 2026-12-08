using System;

namespace AwA.Arc.Themes.Corners;

/// <summary>
/// How round the corners of Arc controls are. Only corners change; colors, borders, shadows and motion do not.
/// Directly reused from TKCode.Arc.Themes.Corners/ArcCornerStyle.cs.
/// </summary>
public readonly record struct ArcCornerStyle
{
    // Stored as the distance from 1, so default(ArcCornerStyle) is the default style and not a square one.
    private readonly double _delta;

    private ArcCornerStyle(double factor) => _delta = factor - 1;

    /// <summary>The corner radii of Arc as shipped (factor = 1).</summary>
    public static ArcCornerStyle Default { get; } = new(1);

    /// <summary>Every corner is square, including pills and circles (factor = 0).</summary>
    public static ArcCornerStyle Square { get; } = new(0);

    /// <summary>Every radius halved; pills stay round (factor = 0.5).</summary>
    public static ArcCornerStyle Half { get; } = new(0.5);

    /// <summary>
    /// Every radius is multiplied by <paramref name="factor"/>: 1 is <see cref="Default"/>, 0 is <see cref="Square"/>,
    /// 0.5 halves the corners, 2 doubles them. Pill radii keep their value unless the factor is 0.
    /// </summary>
    public static ArcCornerStyle Scale(double factor)
    {
        if (!double.IsFinite(factor) || factor < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(factor), factor, "The factor must be a finite number, zero or more.");
        }
        return new ArcCornerStyle(factor);
    }

    /// <summary>The multiplier of every radius: 1 is <see cref="Default"/>, 0 is <see cref="Square"/>.</summary>
    public double Factor => 1 + _delta;

    public bool IsDefault => Factor == 1;

    public bool IsSquare => Factor == 0;
}

/// <summary>Theme builder extensions for applying <see cref="ArcCornerStyle"/> presets.</summary>
public static class ArcCornersThemeExtensions
{
    /// <summary>Applies a global <see cref="ArcCornerStyle"/> to the Arc theme.</summary>
    public static ArcThemeBuilder Corners(this ArcThemeBuilder builder, ArcCornerStyle style)
    {
        ArgumentNullException.ThrowIfNull(builder);
        return builder.CornerScale(style.IsDefault ? null : style.Factor);
    }

    /// <summary>Applies square corners across every Arc control (including pills).</summary>
    public static ArcThemeBuilder SquareCorners(this ArcThemeBuilder builder)
        => builder.Corners(ArcCornerStyle.Square);

    /// <summary>Applies halved corners across every Arc control (pills remain round).</summary>
    public static ArcThemeBuilder HalfCorners(this ArcThemeBuilder builder)
        => builder.Corners(ArcCornerStyle.Half);
}
