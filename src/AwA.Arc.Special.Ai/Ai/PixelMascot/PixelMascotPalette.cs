using System;
using AwAUI;

namespace AwA.Arc.Special.Ai;

/// <summary>
/// Resolved 12-entry sprite palette for <see cref="PixelMascot"/> matching official <c>TKCode.Arc.PixelMascotToken</c>
/// and <c>PixelMascot.BuildPalette</c> (OKLCH eye glow lift to L &gt;= 0.84, OKLab eye dim and danger screen tints,
/// and theme-derived light/dark neutrals).
/// </summary>
public readonly record struct PixelMascotPalette(
    Color Outline,
    Color Shell,
    Color Shade,
    Color Screen,
    Color Eye,
    Color Accent,
    Color Shadow,
    Color Danger,
    Color EyeDim,
    Color ScreenTintHalf,
    Color ScreenTintFull)
{
    /// <summary>Resolves the palette from <paramref name="tokens"/> and optional color overrides.</summary>
    public static PixelMascotPalette Resolve(
        ArcDesignTokens tokens,
        Color? accentOverride = null,
        Color? outlineOverride = null,
        Color? shellOverride = null,
        Color? shadeOverride = null,
        Color? screenOverride = null,
        Color? shadowOverride = null,
        Color? dangerOverride = null)
    {
        var n = ArcPalette.Neutrals(tokens.IsDark);

        Color outline;
        Color shell;
        Color shade;
        Color screen;
        Color shadow;

        if (tokens.IsDark)
        {
            outline = outlineOverride ?? Oklch.MixOklab(n.Background, Color.Black, 0.55);
            shell = shellOverride ?? Oklch.MixOklab(n.Foreground, n.Background, 0.2);
            shade = shadeOverride ?? Oklch.MixOklab(n.Foreground, n.Background, 0.45);
            screen = screenOverride ?? Oklch.MixOklab(n.Background, Color.Black, 0.35);
            shadow = shadowOverride ?? n.Border;
        }
        else
        {
            outline = outlineOverride ?? n.Foreground;
            shell = shellOverride ?? n.SurfaceRaised;
            shade = shadeOverride ?? n.ControlTrack;
            screen = screenOverride ?? Oklch.MixOklab(n.Foreground, n.Surface, 0.08);
            shadow = shadowOverride ?? n.Border;
        }

        var accent = accentOverride ?? tokens.Accent;
        var danger = dangerOverride ?? tokens.Danger;

        // The eyes glow in the accent's hue on the dark screen: the accent lifted to at least 0.84 lightness (OKLCH).
        var (l, c, h) = Oklch.FromColor(accent);
        var eye = Oklch.ToColor(Math.Max(l, 0.84), c, h);
        var eyeDim = Oklch.MixOklab(screen, eye, 0.4);
        var screenTintHalf = Oklch.MixOklab(screen, danger, 0.14);
        var screenTintFull = Oklch.MixOklab(screen, danger, 0.28);

        return new PixelMascotPalette(
            outline,
            shell,
            shade,
            screen,
            eye,
            accent,
            shadow,
            danger,
            eyeDim,
            screenTintHalf,
            screenTintFull);
    }

    /// <summary>
    /// Writes all 12 premultiplied RGBA8888 entries into <paramref name="rgbaBytes"/> (length &gt;= 48) with zero allocations.
    /// </summary>
    public void WritePremultipliedRgba(Span<byte> rgbaBytes)
    {
        rgbaBytes[0] = 0;
        rgbaBytes[1] = 0;
        rgbaBytes[2] = 0;
        rgbaBytes[3] = 0;
        Write(rgbaBytes, PixelMascotSprite.Outline, Outline);
        Write(rgbaBytes, PixelMascotSprite.Shell, Shell);
        Write(rgbaBytes, PixelMascotSprite.Shade, Shade);
        Write(rgbaBytes, PixelMascotSprite.Screen, Screen);
        Write(rgbaBytes, PixelMascotSprite.Eye, Eye);
        Write(rgbaBytes, PixelMascotSprite.Accent, Accent);
        Write(rgbaBytes, PixelMascotSprite.Shadow, Shadow);
        Write(rgbaBytes, PixelMascotSprite.Danger, Danger);
        Write(rgbaBytes, PixelMascotSprite.EyeDim, EyeDim);
        Write(rgbaBytes, PixelMascotSprite.ScreenTintHalf, ScreenTintHalf);
        Write(rgbaBytes, PixelMascotSprite.ScreenTintFull, ScreenTintFull);
    }

    private static void Write(Span<byte> dst, byte index, Color color)
    {
        int offset = index << 2;
        float a = Math.Clamp(color.A, 0f, 1f);
        dst[offset] = ToByte(color.R * a);
        dst[offset + 1] = ToByte(color.G * a);
        dst[offset + 2] = ToByte(color.B * a);
        dst[offset + 3] = ToByte(a);
    }

    private static byte ToByte(float v) => (byte)(Math.Clamp(v, 0f, 1f) * 255f + 0.5f);
}
