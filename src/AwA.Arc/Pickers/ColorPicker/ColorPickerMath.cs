using System;
using System.Collections.Generic;
using System.Globalization;
using UiColor = AwAUI.Color;

namespace AwA.Arc;

/// <summary>Text format of a <see cref="ColorPicker"/> value field (1:1 TKCode.Arc).</summary>
public enum ColorPickerFormat
{
    /// <summary>#RRGGBB, or #RRGGBBAA when translucent (CSS order).</summary>
    Hex,

    /// <summary>rgb(47 107 255 / 80%).</summary>
    Rgb,

    /// <summary>hsl(223 100% 59%).</summary>
    Hsl,

    /// <summary>oklch(56.2% 0.214 263.5).</summary>
    Oklch,
}

/// <summary>A saved swatch. <see cref="Id"/> keeps its identity while the row is reordered (1:1 TKCode.Arc).</summary>
public sealed record ColorSwatch(string Id, UiColor Color)
{
    private static int s_count;

    /// <summary>Creates a swatch with a fresh unique identifier.</summary>
    public static ColorSwatch Create(UiColor color) =>
        new($"swatch-{DateTime.UtcNow.Ticks:x}-{System.Threading.Interlocked.Increment(ref s_count)}", color);
}

/// <summary>Hue (degrees 0..360), saturation (0..1), value (0..1) and alpha (0..1). Hue is preserved when S or V reach zero.</summary>
internal readonly record struct ColorPickerHsva(double H, double S, double V, double A);

/// <summary>sRGB channels and alpha, 0..1.</summary>
internal readonly record struct ColorPickerRgba(double R, double G, double B, double A);

/// <summary>
/// 1:1 port of TKCode.Arc's <c>ColorPickerMath</c>: HSV, HSL and OKLCH conversions, the four text formats,
/// the tolerant parser (hex, rgb(), hsl(), oklch() in modern or comma syntax) and alpha-composited WCAG contrast.
/// </summary>
internal static class ColorPickerMath
{
    private static readonly char[] s_commaSeparators = [' ', ',', '\t'];
    private static readonly char[] s_spaceSeparators = [' ', '\t'];

    public static double Clamp01(double value) => Math.Min(1.0, Math.Max(0.0, value));

    private static double Round(double value, int digits = 0)
    {
        double f = Math.Pow(10, digits);
        return Math.Round(value * f, MidpointRounding.AwayFromZero) / f;
    }

    public static ColorPickerRgba HsvToRgb(ColorPickerHsva c)
    {
        double F(double n)
        {
            double k = (n + c.H / 60.0) % 6.0;
            if (k < 0.0) k += 6.0;
            return c.V - c.V * c.S * Math.Max(0.0, Math.Min(k, Math.Min(4.0 - k, 1.0)));
        }
        return new ColorPickerRgba(F(5), F(3), F(1), c.A);
    }

    public static ColorPickerHsva RgbToHsv(ColorPickerRgba c, double hue = 0.0)
    {
        double max = Math.Max(c.R, Math.Max(c.G, c.B));
        double min = Math.Min(c.R, Math.Min(c.G, c.B));
        double d = max - min;
        double h = hue;
        if (d > 1e-6)
        {
            if (max == c.R)
            {
                h = 60.0 * (((c.G - c.B) / d) % 6.0);
            }
            else if (max == c.G)
            {
                h = 60.0 * ((c.B - c.R) / d + 2.0);
            }
            else
            {
                h = 60.0 * ((c.R - c.G) / d + 4.0);
            }
            if (h < 0.0)
            {
                h += 360.0;
            }
        }
        return new ColorPickerHsva(h, max == 0.0 ? 0.0 : d / max, max, c.A);
    }

    public static ColorPickerRgba HslToRgb(double h, double s, double l, double a)
    {
        double K(double n)
        {
            double k = (n + h / 30.0) % 12.0;
            return k < 0.0 ? k + 12.0 : k;
        }
        double chroma = s * Math.Min(l, 1.0 - l);
        double F(double n) => l - chroma * Math.Max(-1.0, Math.Min(K(n) - 3.0, Math.Min(9.0 - K(n), 1.0)));
        return new ColorPickerRgba(F(0), F(8), F(4), a);
    }

    public static (double H, double S, double L) RgbToHsl(ColorPickerRgba c, double hue)
    {
        double max = Math.Max(c.R, Math.Max(c.G, c.B));
        double min = Math.Min(c.R, Math.Min(c.G, c.B));
        double l = (max + min) / 2.0;
        double d = max - min;
        double s = d < 1e-6 ? 0.0 : d / (1.0 - Math.Abs(2.0 * l - 1.0));
        return (d < 1e-6 ? hue : RgbToHsv(c with { A = 1.0 }).H, s, l);
    }

    public static double ToLinear(double c) => c <= 0.04045 ? c / 12.92 : Math.Pow((c + 0.055) / 1.055, 2.4);

    private static double FromLinear(double c) => c <= 0.0031308 ? 12.92 * c : 1.055 * Math.Pow(c, 1.0 / 2.4) - 0.055;

    public static (double L, double C, double H) RgbToOklch(ColorPickerRgba c, double hue)
    {
        double lr = ToLinear(c.R), lg = ToLinear(c.G), lb = ToLinear(c.B);
        double l = Math.Cbrt(0.4122214708 * lr + 0.5363325363 * lg + 0.0514459929 * lb);
        double m = Math.Cbrt(0.2119034982 * lr + 0.6806995451 * lg + 0.1073969566 * lb);
        double s = Math.Cbrt(0.0883024619 * lr + 0.2817188376 * lg + 0.6299787005 * lb);
        double bigL = 0.2104542553 * l + 0.793617785 * m - 0.0040720468 * s;
        double bigA = 1.9779984951 * l - 2.428592205 * m + 0.4505937099 * s;
        double bigB = 0.0259040371 * l + 0.7827717662 * m - 0.808675766 * s;
        double chroma = Math.Sqrt(bigA * bigA + bigB * bigB);
        double h = Math.Atan2(bigB, bigA) * 180.0 / Math.PI;
        if (h < 0.0)
        {
            h += 360.0;
        }
        return (bigL, chroma, chroma < 0.0005 ? hue : h);
    }

    public static ColorPickerRgba OklchToRgb(double bigL, double chroma, double hue, double alpha)
    {
        double a = chroma * Math.Cos(hue * Math.PI / 180.0);
        double b = chroma * Math.Sin(hue * Math.PI / 180.0);
        double l = Math.Pow(bigL + 0.3963377774 * a + 0.2158037573 * b, 3);
        double m = Math.Pow(bigL - 0.1055613458 * a - 0.0638541728 * b, 3);
        double s = Math.Pow(bigL - 0.0894841775 * a - 1.291485548 * b, 3);
        return new ColorPickerRgba(
            Clamp01(FromLinear(4.0767416621 * l - 3.3077115913 * m + 0.2309699292 * s)),
            Clamp01(FromLinear(-1.2684380046 * l + 2.6097574011 * m - 0.3413193965 * s)),
            Clamp01(FromLinear(-0.0041960863 * l - 0.7034186147 * m + 1.707614701 * s)),
            alpha);
    }

    public static byte Byte(double c) => (byte)Math.Round(Clamp01(c) * 255.0, MidpointRounding.AwayFromZero);

    private static string Hex2(double c) => Byte(c).ToString("X2", CultureInfo.InvariantCulture);

    /// <summary>Upper-case CSS hex (#RRGGBB, or #RRGGBBAA when translucent).</summary>
    public static string ToHex(ColorPickerHsva c)
    {
        var rgb = HsvToRgb(c);
        return $"#{Hex2(rgb.R)}{Hex2(rgb.G)}{Hex2(rgb.B)}{(c.A < 0.999 ? Hex2(c.A) : string.Empty)}";
    }

    /// <summary>Upper-case CSS hex for an <see cref="UiColor"/>.</summary>
    public static string ToHex(UiColor color)
    {
        byte r = Byte(color.R);
        byte g = Byte(color.G);
        byte b = Byte(color.B);
        byte a = Byte(color.A);
        return a < 255
            ? $"#{r:X2}{g:X2}{b:X2}{a:X2}"
            : $"#{r:X2}{g:X2}{b:X2}";
    }

    public static UiColor ToColor(ColorPickerHsva c)
    {
        var rgb = HsvToRgb(c);
        return new UiColor(
            Byte(rgb.R) / 255f,
            Byte(rgb.G) / 255f,
            Byte(rgb.B) / 255f,
            Byte(c.A) / 255f);
    }

    public static UiColor Opaque(ColorPickerHsva c) => ToColor(c with { A = 1.0 });

    /// <summary>The fully saturated, full-value hue (the area's base and the hue thumb's fill).</summary>
    public static UiColor PureHue(double hue) => ToColor(new ColorPickerHsva(hue, 1.0, 1.0, 1.0));

    public static ColorPickerHsva FromColor(UiColor color, double hue = 0.0) =>
        RgbToHsv(new ColorPickerRgba(color.R, color.G, color.B, color.A), hue);

    public static bool ColorsClose(UiColor a, UiColor b)
        => Byte(a.R) == Byte(b.R) && Byte(a.G) == Byte(b.G) && Byte(a.B) == Byte(b.B) && Byte(a.A) == Byte(b.A);

    /// <summary>Formats <paramref name="c"/> in <paramref name="kind"/> (1:1 TKCode.Arc).</summary>
    public static string Format(ColorPickerHsva c, ColorPickerFormat kind)
    {
        var rgb = HsvToRgb(c);
        var inv = CultureInfo.InvariantCulture;
        string alpha = c.A < 0.999 ? $" / {Math.Round(c.A * 100.0, MidpointRounding.AwayFromZero).ToString(inv)}%" : string.Empty;
        switch (kind)
        {
            case ColorPickerFormat.Hex:
                return ToHex(c);
            case ColorPickerFormat.Rgb:
                return $"rgb({Byte(rgb.R)} {Byte(rgb.G)} {Byte(rgb.B)}{alpha})";
            case ColorPickerFormat.Hsl:
            {
                var (h, s, l) = RgbToHsl(rgb, c.H);
                double hue = Math.Round(h, MidpointRounding.AwayFromZero) % 360.0;
                return $"hsl({hue.ToString(inv)} {Math.Round(s * 100.0, MidpointRounding.AwayFromZero).ToString(inv)}% {Math.Round(l * 100.0, MidpointRounding.AwayFromZero).ToString(inv)}%{alpha})";
            }
            default:
            {
                var (l, chroma, h) = RgbToOklch(rgb, c.H);
                return $"oklch({Round(l * 100.0, 1).ToString(inv)}% {Round(chroma, 3).ToString(inv)} {(Round(h, 1) % 360.0).ToString(inv)}{alpha})";
            }
        }
    }

    private static double ReadAlpha(string? text)
    {
        if (string.IsNullOrEmpty(text))
        {
            return 1.0;
        }
        return text.EndsWith('%') ? Clamp01(ParseNumber(text[..^1]) / 100.0) : Clamp01(ParseNumber(text));
    }

    private static double ParseNumber(string text) =>
        double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out double value) ? value : double.NaN;

    /// <summary>Parses hex, rgb(), hsl() and oklch() in modern or comma syntax; null for anything else.</summary>
    public static ColorPickerHsva? Parse(string? input, double hue = 0.0)
    {
        if (input is null)
        {
            return null;
        }
        string text = input.Trim().ToLowerInvariant();
        if (TryHex(text, out var hex))
        {
            return RgbToHsv(hex, hue);
        }
        if (TryFunction(text, "rgb", out var args) && args.Count is 3 or 4)
        {
            double r = ParseNumber(args[0]), g = ParseNumber(args[1]), b = ParseNumber(args[2]);
            if (double.IsNaN(r) || double.IsNaN(g) || double.IsNaN(b))
            {
                return null;
            }
            return RgbToHsv(new ColorPickerRgba(Clamp01(r / 255.0), Clamp01(g / 255.0), Clamp01(b / 255.0), ReadAlpha(args.Count == 4 ? args[3] : null)), hue);
        }
        if (TryFunction(text, "hsl", out args) && args.Count is 3 or 4)
        {
            string hText = args[0].EndsWith("deg", StringComparison.Ordinal) ? args[0][..^3] : args[0];
            double h = ParseNumber(hText), s = ParseNumber(args[1].TrimEnd('%')), l = ParseNumber(args[2].TrimEnd('%'));
            if (double.IsNaN(h) || double.IsNaN(s) || double.IsNaN(l))
            {
                return null;
            }
            h %= 360.0;
            if (h < 0.0) h += 360.0;
            var next = RgbToHsv(HslToRgb(h, Clamp01(s / 100.0), Clamp01(l / 100.0), ReadAlpha(args.Count == 4 ? args[3] : null)), h);
            return next with { H = h };
        }
        if (TryFunction(text, "oklch", out args, commas: false) && args.Count is 3 or 4)
        {
            string lText = args[0];
            bool percent = lText.EndsWith('%');
            double l = ParseNumber(percent ? lText[..^1] : lText);
            string hText = args[2].EndsWith("deg", StringComparison.Ordinal) ? args[2][..^3] : args[2];
            double c = ParseNumber(args[1]), h = ParseNumber(hText);
            if (double.IsNaN(l) || double.IsNaN(c) || double.IsNaN(h))
            {
                return null;
            }
            return RgbToHsv(OklchToRgb(Clamp01(percent ? l / 100.0 : l), c, h, ReadAlpha(args.Count == 4 ? args[3] : null)), hue);
        }
        return null;
    }

    private static bool TryHex(string text, out ColorPickerRgba rgba)
    {
        rgba = default;
        ReadOnlySpan<char> digits = text.StartsWith('#') ? text.AsSpan(1) : text.AsSpan();
        if (digits.Length is not (3 or 4 or 6 or 8))
        {
            return false;
        }
        for (int i = 0; i < digits.Length; i++)
        {
            if (!Uri.IsHexDigit(digits[i]))
            {
                return false;
            }
        }
        if (digits.Length <= 4)
        {
            Span<char> expanded = stackalloc char[digits.Length * 2];
            for (int i = 0; i < digits.Length; i++)
            {
                expanded[i * 2] = digits[i];
                expanded[i * 2 + 1] = digits[i];
            }
            double r4 = int.Parse(expanded.Slice(0, 2), NumberStyles.HexNumber, CultureInfo.InvariantCulture) / 255.0;
            double g4 = int.Parse(expanded.Slice(2, 2), NumberStyles.HexNumber, CultureInfo.InvariantCulture) / 255.0;
            double b4 = int.Parse(expanded.Slice(4, 2), NumberStyles.HexNumber, CultureInfo.InvariantCulture) / 255.0;
            double a4 = expanded.Length == 8
                ? int.Parse(expanded.Slice(6, 2), NumberStyles.HexNumber, CultureInfo.InvariantCulture) / 255.0
                : 1.0;
            rgba = new ColorPickerRgba(r4, g4, b4, a4);
            return true;
        }

        double r = int.Parse(digits.Slice(0, 2), NumberStyles.HexNumber, CultureInfo.InvariantCulture) / 255.0;
        double g = int.Parse(digits.Slice(2, 2), NumberStyles.HexNumber, CultureInfo.InvariantCulture) / 255.0;
        double b = int.Parse(digits.Slice(4, 2), NumberStyles.HexNumber, CultureInfo.InvariantCulture) / 255.0;
        double a = digits.Length == 8
            ? int.Parse(digits.Slice(6, 2), NumberStyles.HexNumber, CultureInfo.InvariantCulture) / 255.0
            : 1.0;
        rgba = new ColorPickerRgba(r, g, b, a);
        return true;
    }

    private static bool TryFunction(string text, string name, out List<string> args, bool commas = true)
    {
        args = new List<string>(4);
        string body;
        if (commas && text.StartsWith(name + "a(", StringComparison.Ordinal))
        {
            body = text[(name.Length + 2)..];
        }
        else if (text.StartsWith(name + "(", StringComparison.Ordinal))
        {
            body = text[(name.Length + 1)..];
        }
        else
        {
            return false;
        }
        if (!body.EndsWith(')'))
        {
            return false;
        }
        body = body[..^1];
        int slash = body.IndexOf('/');
        string? alpha = null;
        if (slash >= 0)
        {
            alpha = body[(slash + 1)..].Trim();
            body = body[..slash];
        }
        string[] parts = body.Split(commas ? s_commaSeparators : s_spaceSeparators, StringSplitOptions.RemoveEmptyEntries);
        for (int i = 0; i < parts.Length; i++)
        {
            if (parts[i].StartsWith('-'))
            {
                return false;
            }
            args.Add(parts[i]);
        }
        if (alpha is not null)
        {
            if (alpha.Length == 0 || args.Count != 3)
            {
                return false;
            }
            args.Add(alpha);
        }
        return args.Count > 0;
    }

    /// <summary>WCAG 2.1 contrast ratio of the color composited over <paramref name="background"/>, against that background.</summary>
    public static double Contrast(ColorPickerHsva c, ColorPickerRgba background)
    {
        var fg = HsvToRgb(c);
        double Mix(double channel, double bg) => channel * fg.A + bg * (1.0 - fg.A);
        static double Luminance(double r, double g, double b) => 0.2126 * ToLinear(r) + 0.7152 * ToLinear(g) + 0.0722 * ToLinear(b);
        double a = Luminance(Mix(fg.R, background.R), Mix(fg.G, background.G), Mix(fg.B, background.B));
        double b = Luminance(background.R, background.G, background.B);
        return (Math.Max(a, b) + 0.05) / (Math.Min(a, b) + 0.05);
    }

    /// <summary>WCAG grade: AAA ≥ 7, AA ≥ 4.5, AA large ≥ 3, else Fails.</summary>
    public static string Level(double ratio) => ratio >= 7.0 ? "AAA" : ratio >= 4.5 ? "AA" : ratio >= 3.0 ? "AA large" : "Fails";

    public static ColorPickerRgba Rgba(UiColor color) => new(color.R, color.G, color.B, color.A);
}
