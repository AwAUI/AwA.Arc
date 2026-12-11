using System;
using AwAUI;
using AwAUI.Graphics;

namespace AwA.Arc.Special.Ai;

/// <summary>
/// A cell color of <see cref="ContextWindow"/> in OKLab with straight alpha plus reserve outline alpha
/// (1:1 port of official <c>TKCode.Arc.ContextWindowCellInk</c>). Premultiplied OKLab interpolation ensures
/// filled cells transition smoothly into outlined reserve cells without passing through black.
/// </summary>
internal struct ContextWindowCellInk
{
    public float L;
    public float A;
    public float B;

    /// <summary>Fill alpha (0 for outlined reserve cells).</summary>
    public float Alpha;

    /// <summary>Outline alpha (1 for reserve cells, 0 otherwise).</summary>
    public float Outline;

    public static ContextWindowCellInk Fill(Color color)
    {
        var (l, a, b) = ContextWindowOklab.FromColor(color);
        return new ContextWindowCellInk
        {
            L = (float)l,
            A = (float)a,
            B = (float)b,
            Alpha = Math.Clamp(color.A, 0f, 1f),
            Outline = 0f,
        };
    }

    public static ContextWindowCellInk Outlined(Color hiddenFill)
        => Fill(hiddenFill) with { Alpha = 0f, Outline = 1f };

    /// <summary>Premultiplied OKLab interpolation at progress <paramref name="t"/>.</summary>
    public static ContextWindowCellInk Lerp(in ContextWindowCellInk from, in ContextWindowCellInk to, double t)
    {
        double u = 1.0 - t;
        double alpha = from.Alpha * u + to.Alpha * t;
        var result = new ContextWindowCellInk
        {
            Alpha = (float)alpha,
            Outline = (float)(from.Outline * u + to.Outline * t),
        };
        if (alpha <= 1e-6)
        {
            result.L = to.L;
            result.A = to.A;
            result.B = to.B;
            return result;
        }
        double wa = from.Alpha * u / alpha;
        double wb = to.Alpha * t / alpha;
        result.L = (float)(from.L * wa + to.L * wb);
        result.A = (float)(from.A * wa + to.A * wb);
        result.B = (float)(from.B * wa + to.B * wb);
        return result;
    }

    /// <summary>Converts to an opaque sRGB <see cref="Color"/> (alpha applied separately by caller).</summary>
    public readonly Color ToRgb() => ContextWindowOklab.ToColor(L, A, B);
}

/// <summary>Allocation-free sRGB ↔ OKLab conversion (Björn Ottosson's matrices, 1:1 TKCode.Arc).</summary>
internal static class ContextWindowOklab
{
    public static (double L, double A, double B) FromColor(Color color)
    {
        double r = Decode(Math.Clamp(color.R, 0f, 1f));
        double g = Decode(Math.Clamp(color.G, 0f, 1f));
        double b = Decode(Math.Clamp(color.B, 0f, 1f));
        double l = Math.Cbrt(0.4122214708 * r + 0.5363325363 * g + 0.0514459929 * b);
        double m = Math.Cbrt(0.2119034982 * r + 0.6806995451 * g + 0.1073969566 * b);
        double s = Math.Cbrt(0.0883024619 * r + 0.2817188376 * g + 0.6299787005 * b);
        return (
            0.2104542553 * l + 0.7936177850 * m - 0.0040720468 * s,
            1.9779984951 * l - 2.4285922050 * m + 0.4505937099 * s,
            0.0259040371 * l + 0.7827717662 * m - 0.8086757660 * s);
    }

    public static Color ToColor(double lightness, double a, double b, float alpha = 1f)
    {
        double l = lightness + 0.3963377774 * a + 0.2158037573 * b;
        double m = lightness - 0.1055613458 * a - 0.0638541728 * b;
        double s = lightness - 0.0894841775 * a - 1.2914855480 * b;
        l = l * l * l;
        m = m * m * m;
        s = s * s * s;
        double red = 4.0767416621 * l - 3.3077115913 * m + 0.2309699292 * s;
        double green = -1.2684380046 * l + 2.6097574011 * m - 0.3413193965 * s;
        double blue = -0.0041960863 * l - 0.7034186147 * m + 1.7076147010 * s;
        return new Color(Encode(red), Encode(green), Encode(blue), Math.Clamp(alpha, 0f, 1f));
    }

    /// <summary>Perceptual OKLab mix of <paramref name="from"/> toward <paramref name="to"/> by <paramref name="amount"/>.</summary>
    public static Color MixOklab(Color from, Color to, double amount)
    {
        double t = Math.Clamp(amount, 0.0, 1.0);
        var (l1, a1, b1) = FromColor(from);
        var (l2, a2, b2) = FromColor(to);
        double u = 1.0 - t;
        float alpha = (float)(from.A * u + to.A * t);
        return ToColor(l1 * u + l2 * t, a1 * u + a2 * t, b1 * u + b2 * t, alpha);
    }

    private static double Decode(double c) => c <= 0.04045 ? c / 12.92 : Math.Pow((c + 0.055) / 1.055, 2.4);

    private static float Encode(double c)
    {
        c = Math.Clamp(c, 0.0, 1.0);
        double v = c <= 0.0031308 ? 12.92 * c : 1.055 * Math.Pow(c, 1.0 / 2.4) - 0.055;
        return (float)Math.Clamp(v, 0.0, 1.0);
    }
}
