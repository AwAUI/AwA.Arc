using System;
using System.Globalization;
using AwAUI;
using AwAUI.Graphics;

namespace AwA.Arc.Reporting;

internal static class ReportColorParser
{
    internal static (byte R, byte G, byte B, byte A) ParseRgba(string? hex, byte defaultR = 15, byte defaultG = 23, byte defaultB = 42, byte defaultA = 255)
    {
        if (string.IsNullOrWhiteSpace(hex))
        {
            return (defaultR, defaultG, defaultB, defaultA);
        }

        ReadOnlySpan<char> span = hex.AsSpan().Trim();
        if (span.Length > 0 && span[0] == '#') span = span[1..];

        if (span.Length == 3
            && TryHexNibble(span[0], out byte r3)
            && TryHexNibble(span[1], out byte g3)
            && TryHexNibble(span[2], out byte b3))
        {
            return ((byte)(r3 * 17), (byte)(g3 * 17), (byte)(b3 * 17), 255);
        }
        if (span.Length == 6
            && byte.TryParse(span[0..2], NumberStyles.HexNumber, CultureInfo.InvariantCulture, out byte r6)
            && byte.TryParse(span[2..4], NumberStyles.HexNumber, CultureInfo.InvariantCulture, out byte g6)
            && byte.TryParse(span[4..6], NumberStyles.HexNumber, CultureInfo.InvariantCulture, out byte b6))
        {
            return (r6, g6, b6, 255);
        }
        if (span.Length == 8
            && byte.TryParse(span[0..2], NumberStyles.HexNumber, CultureInfo.InvariantCulture, out byte r8)
            && byte.TryParse(span[2..4], NumberStyles.HexNumber, CultureInfo.InvariantCulture, out byte g8)
            && byte.TryParse(span[4..6], NumberStyles.HexNumber, CultureInfo.InvariantCulture, out byte b8)
            && byte.TryParse(span[6..8], NumberStyles.HexNumber, CultureInfo.InvariantCulture, out byte a8))
        {
            return (r8, g8, b8, a8);
        }

        return (defaultR, defaultG, defaultB, defaultA);
    }

    internal static Color ParseColor(string? hex, Color fallback)
    {
        if (string.IsNullOrWhiteSpace(hex)) return fallback;
        (byte r, byte g, byte b, byte a) = ParseRgba(hex,
            (byte)Math.Clamp((int)MathF.Round(fallback.R * 255f), 0, 255),
            (byte)Math.Clamp((int)MathF.Round(fallback.G * 255f), 0, 255),
            (byte)Math.Clamp((int)MathF.Round(fallback.B * 255f), 0, 255),
            (byte)Math.Clamp((int)MathF.Round(fallback.A * 255f), 0, 255));
        return new Color(r / 255f, g / 255f, b / 255f, a / 255f);
    }

    internal static (double R, double G, double B) ParseRgbUnit(string? hex, double dr = 0.06, double dg = 0.09, double db = 0.16)
    {
        if (string.IsNullOrWhiteSpace(hex)) return (dr, dg, db);
        (byte r, byte g, byte b, _) = ParseRgba(hex,
            (byte)Math.Clamp((int)Math.Round(dr * 255.0), 0, 255),
            (byte)Math.Clamp((int)Math.Round(dg * 255.0), 0, 255),
            (byte)Math.Clamp((int)Math.Round(db * 255.0), 0, 255));
        return (r / 255.0, g / 255.0, b / 255.0);
    }

    private static bool TryHexNibble(char ch, out byte value)
    {
        if (ch is >= '0' and <= '9') { value = (byte)(ch - '0'); return true; }
        if (ch is >= 'a' and <= 'f') { value = (byte)(10 + ch - 'a'); return true; }
        if (ch is >= 'A' and <= 'F') { value = (byte)(10 + ch - 'A'); return true; }
        value = 0;
        return false;
    }
}
