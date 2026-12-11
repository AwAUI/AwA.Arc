using System;
using AwAUI;

namespace AwA.Arc.Special.Ai;

/// <summary>
/// Geometry, timing and the accent-independent derived colors of <see cref="AiMascot"/> (1:1 with official
/// <c>TKCode.Arc.AiMascotToken</c>). Body, eye and dot colors follow the active accent and <see cref="AiMascotTone"/>.
/// </summary>
public readonly record struct AiMascotTokens(
    double CompactBelow,
    TimeSpan BlendDuration,
    Color ShadeColor,
    Color GroundColor,
    Color LineColor)
{
    /// <summary>Default threshold (px) below which the compact drawing takes over.</summary>
    public const double DefaultCompactBelow = 56.0;

    /// <summary>Default duration of the critically damped spring blend between statuses.</summary>
    public static readonly TimeSpan DefaultBlendDuration = TimeSpan.FromMilliseconds(420);

    /// <summary>Computes light/dark mascot tokens from <paramref name="tokens"/>.</summary>
    public static AiMascotTokens Resolve(ArcDesignTokens tokens)
    {
        bool isDark = tokens.IsDark;
        return new AiMascotTokens(
            CompactBelow: DefaultCompactBelow,
            BlendDuration: DefaultBlendDuration,
            ShadeColor: Oklch.WithAlpha(tokens.Scrim, isDark ? 0.24 : 0.14),
            GroundColor: Oklch.WithAlpha(tokens.Foreground, isDark ? 0.16 : 0.10),
            LineColor: tokens.BorderStrong);
    }
}
