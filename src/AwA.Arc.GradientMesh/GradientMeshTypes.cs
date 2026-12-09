using System;
using System.Collections.Generic;
using System.Globalization;
using System.Threading;
using AwAUI;

namespace AwA.Arc.GradientMesh;

/// <summary>Display and interaction mode of a <see cref="GradientMesh"/> control.</summary>
public enum GradientMeshMode
{
    /// <summary>Interactive editor with draggable point handles, floating frosted-glass inspector, canvas hint, and CSS/PNG export.</summary>
    Editor,
    /// <summary>Pure live ambient mesh gradient filling its surface edge-to-edge without handles, inspector, or chrome.</summary>
    Background,
}

/// <summary>Output format emitted by <see cref="GradientMesh"/> export actions.</summary>
public enum GradientMeshExportFormat
{
    Css,
    Png,
}

/// <summary>A single normalized color lobe on a <see cref="GradientMesh"/> canvas.</summary>
public sealed class GradientMeshPoint
{
    private static int s_nextId;
    private string _id;

    public GradientMeshPoint()
    {
        _id = NextId();
        Color = Color.Parse("#FF5F3A");
        X = 0.5;
        Y = 0.5;
        Spread = 0.65;
    }

    public GradientMeshPoint(Color color, double x, double y, double spread = 0.65, string? name = null, string? id = null)
    {
        _id = string.IsNullOrWhiteSpace(id) ? NextId() : id;
        Color = color;
        X = ClampCoordinate(x);
        Y = ClampCoordinate(y);
        Spread = ClampSpread(spread);
        Name = name;
    }

    public string Id
    {
        get => _id;
        set => _id = string.IsNullOrWhiteSpace(value) ? NextId() : value;
    }

    public string? Name { get; set; }
    public Color Color { get; set; }
    public double X { get; set; }
    public double Y { get; set; }
    public double Spread { get; set; }
    public string Hex => GradientMeshDefaults.ToHex(Color);

    public GradientMeshPoint Clone() => new(Color, ClampCoordinate(X), ClampCoordinate(Y), ClampSpread(Spread), Name, Id);

    internal static string NextId() => $"pt-{Interlocked.Increment(ref s_nextId)}";
    internal static double ClampCoordinate(double value) => double.IsFinite(value) ? Math.Clamp(value, 0.0, 1.0) : 0.5;
    internal static double ClampSpread(double value) => double.IsFinite(value) ? Math.Clamp(value, GradientMeshDefaults.MinSpread, GradientMeshDefaults.MaxSpread) : 0.65;
}

/// <summary>Named color swatch offered in the <see cref="GradientMesh"/> floating glass inspector.</summary>
public sealed record GradientMeshSwatch(string Name, Color Color)
{
    public string Hex => GradientMeshDefaults.ToHex(Color);
}

/// <summary>A curated mesh gradient preset with base color, grain intensity, and ordered color points.</summary>
public sealed record GradientMeshPreset(
    string Id,
    string Name,
    Color BaseColor,
    double Grain,
    IReadOnlyList<GradientMeshPoint> Points)
{
    public IReadOnlyList<GradientMeshPoint> ClonePoints()
    {
        var list = new GradientMeshPoint[Points.Count];
        for (int i = 0; i < Points.Count; i++) list[i] = Points[i].Clone();
        return list;
    }
}

/// <summary>Immutable snapshot of a <see cref="GradientMesh"/> configuration.</summary>
public sealed class GradientMeshValue
{
    public GradientMeshValue(Color baseColor, double grain, bool isAnimated, IReadOnlyList<GradientMeshPoint> points)
    {
        ArgumentNullException.ThrowIfNull(points);
        BaseColor = baseColor;
        Grain = double.IsFinite(grain) ? Math.Clamp(grain, 0.0, 1.0) : 0.0;
        IsAnimated = isAnimated;
        Points = points;
    }

    public Color BaseColor { get; }
    public string BaseHex => GradientMeshDefaults.ToHex(BaseColor);
    public double Grain { get; }
    public bool IsAnimated { get; }
    public IReadOnlyList<GradientMeshPoint> Points { get; }
}

/// <summary>HSV color conversions matching TKCode.Arc's <c>GradientMeshHsv</c>.</summary>
public static class GradientMeshHsv
{
    public static Color ToColor(double hue, double sat, double val)
    {
        double h = ((hue % 360.0) + 360.0) % 360.0;
        double s = Math.Clamp(sat, 0.0, 1.0);
        double v = Math.Clamp(val, 0.0, 1.0);
        double F(double n)
        {
            double k = (n + h / 60.0) % 6.0;
            return v - v * s * Math.Max(0.0, Math.Min(k, Math.Min(4.0 - k, 1.0)));
        }
        return new Color(
            (float)Math.Clamp(F(5.0), 0.0, 1.0),
            (float)Math.Clamp(F(3.0), 0.0, 1.0),
            (float)Math.Clamp(F(1.0), 0.0, 1.0),
            1f);
    }

    public static (double H, double S, double V) FromColor(Color color, double fallbackHue = 0.0)
    {
        double r = GradientMeshDefaults.ChannelByte(color.R) / 255.0;
        double g = GradientMeshDefaults.ChannelByte(color.G) / 255.0;
        double b = GradientMeshDefaults.ChannelByte(color.B) / 255.0;
        double max = Math.Max(r, Math.Max(g, b));
        double min = Math.Min(r, Math.Min(g, b));
        double delta = max - min;
        double h = fallbackHue;
        if (delta > 1e-6)
        {
            if (Math.Abs(max - r) < 1e-6)
            {
                h = 60.0 * (((g - b) / delta) % 6.0);
            }
            else if (Math.Abs(max - g) < 1e-6)
            {
                h = 60.0 * ((b - r) / delta + 2.0);
            }
            else
            {
                h = 60.0 * ((r - g) / delta + 4.0);
            }
            if (h < 0.0) h += 360.0;
        }
        double s = max <= 1e-6 ? 0.0 : delta / max;
        return (h, s, max);
    }
}

/// <summary>Curated palettes, presets, defaults, hex helpers, and OKLCH randomizer for <see cref="GradientMesh"/>.</summary>
public static class GradientMeshDefaults
{
    public const int MinPoints = 2;
    public const int DefaultMaxPoints = 8;
    public const double MinSpread = 0.15;
    public const double MaxSpread = 1.2;
    public const double DefaultGrain = 0.3;
    public const double DefaultSpeed = 1.0;
    public const double LoopSeconds = 20.0;
    public const string DefaultHint = "Drag a point to move it. Double click to add one.";
    public const string DefaultLabel = "Gradient mesh";

    public static readonly Color DefaultBaseColor = Color.Parse("#F8EFE4");

    public static readonly IReadOnlyList<GradientMeshSwatch> DefaultPalette =
    [
        new("Vermillion", Color.Parse("#FF5F3A")),
        new("Apricot", Color.Parse("#FFB259")),
        new("Rose", Color.Parse("#F472B6")),
        new("Violet", Color.Parse("#8B5CF6")),
        new("Iris", Color.Parse("#5B6CFF")),
        new("Teal", Color.Parse("#14B8A6")),
        new("Sage", Color.Parse("#6EE7B7")),
        new("Ink", Color.Parse("#1B2150")),
        new("Cream", Color.Parse("#F8EFE4")),
    ];

    public static IReadOnlyList<GradientMeshPoint> CreateDefaultPoints() =>
    [
        new(Color.Parse("#1B2150"), 0.10, 0.92, 0.78, "Ink", "pt-ink"),
        new(Color.Parse("#5B6CFF"), 0.86, 0.16, 0.72, "Iris", "pt-iris"),
        new(Color.Parse("#FF5F3A"), 0.20, 0.20, 0.62, "Vermillion", "pt-vermillion"),
        new(Color.Parse("#FFB259"), 0.60, 0.64, 0.50, "Apricot", "pt-apricot"),
        new(Color.Parse("#F472B6"), 0.82, 0.80, 0.54, "Rose", "pt-rose"),
    ];

    /// <summary>Eight curated presets matching official TKCode.Arc schemes.</summary>
    public static readonly IReadOnlyList<GradientMeshPreset> Presets =
    [
        new("editorial", "Warm Editorial", Color.Parse("#F8EFE4"), 0.30,
        [
            new(Color.Parse("#1B2150"), 0.10, 0.92, 0.78, "Ink", "pt-ink"),
            new(Color.Parse("#5B6CFF"), 0.86, 0.16, 0.72, "Iris", "pt-iris"),
            new(Color.Parse("#FF5F3A"), 0.20, 0.20, 0.62, "Vermillion", "pt-vermillion"),
            new(Color.Parse("#FFB259"), 0.60, 0.64, 0.50, "Apricot", "pt-apricot"),
            new(Color.Parse("#F472B6"), 0.82, 0.80, 0.54, "Rose", "pt-rose"),
        ]),
        new("aurora", "Aurora", Color.Parse("#0B1026"), 0.32,
        [
            new(Color.Parse("#1D4ED8"), 0.14, 0.20, 0.76, "Cobalt", "pt-au-1"),
            new(Color.Parse("#14B8A6"), 0.84, 0.20, 0.70, "Teal", "pt-au-2"),
            new(Color.Parse("#8B5CF6"), 0.78, 0.82, 0.66, "Violet", "pt-au-3"),
            new(Color.Parse("#6EE7B7"), 0.24, 0.80, 0.58, "Sage", "pt-au-4"),
            new(Color.Parse("#38BDF8"), 0.52, 0.44, 0.52, "Sky", "pt-au-5"),
        ]),
        new("sunset", "Sunset", Color.Parse("#FBF1E6"), 0.30,
        [
            new(Color.Parse("#431407"), 0.12, 0.88, 0.76, "Espresso", "pt-su-1"),
            new(Color.Parse("#EA580C"), 0.22, 0.24, 0.70, "Rust", "pt-su-2"),
            new(Color.Parse("#FF5F3A"), 0.78, 0.22, 0.66, "Vermillion", "pt-su-3"),
            new(Color.Parse("#FBBF24"), 0.60, 0.56, 0.56, "Marigold", "pt-su-4"),
            new(Color.Parse("#FB7185"), 0.84, 0.80, 0.58, "Coral", "pt-su-5"),
        ]),
        new("ocean", "Ocean", Color.Parse("#EEF4FA"), 0.22,
        [
            new(Color.Parse("#1E3A8A"), 0.12, 0.86, 0.76, "Slate", "pt-oc-1"),
            new(Color.Parse("#5B6CFF"), 0.84, 0.18, 0.70, "Iris", "pt-oc-2"),
            new(Color.Parse("#38BDF8"), 0.22, 0.24, 0.66, "Sky", "pt-oc-3"),
            new(Color.Parse("#2DD4BF"), 0.78, 0.78, 0.60, "Teal", "pt-oc-4"),
            new(Color.Parse("#8B5CF6"), 0.54, 0.54, 0.50, "Lavender", "pt-oc-5"),
        ]),
        new("velvet", "Velvet", Color.Parse("#171123"), 0.34,
        [
            new(Color.Parse("#7C3AED"), 0.16, 0.22, 0.74, "Violet", "pt-ve-1"),
            new(Color.Parse("#EC4899"), 0.84, 0.26, 0.68, "Rose", "pt-ve-2"),
            new(Color.Parse("#FF5F3A"), 0.76, 0.82, 0.62, "Vermillion", "pt-ve-3"),
            new(Color.Parse("#FFB259"), 0.52, 0.52, 0.52, "Apricot", "pt-ve-4"),
            new(Color.Parse("#5B6CFF"), 0.18, 0.82, 0.64, "Iris", "pt-ve-5"),
        ]),
        new("botanical", "Botanical Silk", Color.Parse("#F2F7F4"), 0.24,
        [
            new(Color.Parse("#0F766E"), 0.16, 0.22, 0.72, "Emerald", "pt-bo-1"),
            new(Color.Parse("#34D399"), 0.82, 0.20, 0.66, "Sage", "pt-bo-2"),
            new(Color.Parse("#14B8A6"), 0.78, 0.80, 0.62, "Teal", "pt-bo-3"),
            new(Color.Parse("#F59E0B"), 0.54, 0.56, 0.50, "Gold", "pt-bo-4"),
            new(Color.Parse("#1B2150"), 0.14, 0.86, 0.64, "Ink", "pt-bo-5"),
        ]),
        new("kyoto", "Kyoto Dawn", Color.Parse("#FAF5F0"), 0.24,
        [
            new(Color.Parse("#FF5F3A"), 0.18, 0.22, 0.68, "Vermillion", "pt-ky-1"),
            new(Color.Parse("#F472B6"), 0.84, 0.24, 0.64, "Rose", "pt-ky-2"),
            new(Color.Parse("#FFB259"), 0.56, 0.66, 0.58, "Apricot", "pt-ky-3"),
            new(Color.Parse("#A78BFA"), 0.82, 0.82, 0.60, "Lilac", "pt-ky-4"),
            new(Color.Parse("#312E81"), 0.14, 0.86, 0.68, "Indigo", "pt-ky-5"),
        ]),
        new("cobalt", "Cobalt Atelier", Color.Parse("#0F172A"), 0.28,
        [
            new(Color.Parse("#3B82F6"), 0.18, 0.22, 0.74, "Blue", "pt-co-1"),
            new(Color.Parse("#6366F1"), 0.82, 0.20, 0.70, "Indigo", "pt-co-2"),
            new(Color.Parse("#06B6D4"), 0.78, 0.80, 0.66, "Cyan", "pt-co-3"),
            new(Color.Parse("#F43F5E"), 0.22, 0.82, 0.58, "Coral", "pt-co-4"),
            new(Color.Parse("#A855F7"), 0.52, 0.50, 0.54, "Purple", "pt-co-5"),
        ]),
    ];

    public static GradientMeshPreset? FindPreset(string? id)
    {
        if (string.IsNullOrWhiteSpace(id)) return null;
        for (int i = 0; i < Presets.Count; i++)
        {
            if (string.Equals(Presets[i].Id, id, StringComparison.OrdinalIgnoreCase)
                || string.Equals(Presets[i].Name, id, StringComparison.OrdinalIgnoreCase))
            {
                return Presets[i];
            }
        }
        return null;
    }

    public static byte ChannelByte(float c) => (byte)Math.Clamp((int)MathF.Round(c * 255f), 0, 255);

    public static string ToHex(Color color)
        => string.Create(CultureInfo.InvariantCulture, $"#{ChannelByte(color.R):X2}{ChannelByte(color.G):X2}{ChannelByte(color.B):X2}");

    public static bool SameRgb(Color a, Color b)
        => ChannelByte(a.R) == ChannelByte(b.R) && ChannelByte(a.G) == ChannelByte(b.G) && ChannelByte(a.B) == ChannelByte(b.B);

    public static bool TryParseHex(string? text, out Color color)
    {
        color = default;
        if (string.IsNullOrWhiteSpace(text)) return false;
        var span = text.AsSpan().Trim();
        if (span.Length > 0 && span[0] == '#') span = span[1..];

        if (span.Length == 3)
        {
            if (TryHexNibble(span[0], out int r) && TryHexNibble(span[1], out int g) && TryHexNibble(span[2], out int b))
            {
                color = new Color((r * 17) / 255f, (g * 17) / 255f, (b * 17) / 255f, 1f);
                return true;
            }
            return false;
        }
        if (span.Length == 6)
        {
            if (byte.TryParse(span[0..2], NumberStyles.HexNumber, CultureInfo.InvariantCulture, out byte r) &&
                byte.TryParse(span[2..4], NumberStyles.HexNumber, CultureInfo.InvariantCulture, out byte g) &&
                byte.TryParse(span[4..6], NumberStyles.HexNumber, CultureInfo.InvariantCulture, out byte b))
            {
                color = new Color(r / 255f, g / 255f, b / 255f, 1f);
                return true;
            }
        }
        return false;
    }

    private static bool TryHexNibble(char ch, out int value)
    {
        if (ch is >= '0' and <= '9') { value = ch - '0'; return true; }
        if (ch is >= 'a' and <= 'f') { value = 10 + (ch - 'a'); return true; }
        if (ch is >= 'A' and <= 'F') { value = 10 + (ch - 'A'); return true; }
        value = 0;
        return false;
    }

    public static string ResolveName(Color color, IReadOnlyList<GradientMeshSwatch>? palette = null)
    {
        if (palette is not null)
        {
            for (int i = 0; i < palette.Count; i++)
            {
                if (SameRgb(palette[i].Color, color) && !string.IsNullOrWhiteSpace(palette[i].Name))
                    return palette[i].Name;
            }
        }
        for (int i = 0; i < DefaultPalette.Count; i++)
        {
            if (SameRgb(DefaultPalette[i].Color, color)) return DefaultPalette[i].Name;
        }
        return ToHex(color);
    }

    private readonly record struct RandomScheme(Color Base, Color[] Colors, double MinGrain, double MaxGrain);

    private static readonly RandomScheme[] s_schemes =
    [
        new(Color.Parse("#F8EFE4"), [Color.Parse("#1B2150"), Color.Parse("#5B6CFF"), Color.Parse("#FF5F3A"), Color.Parse("#FFB259"), Color.Parse("#F472B6")], 0.20, 0.38),
        new(Color.Parse("#0B1026"), [Color.Parse("#1D4ED8"), Color.Parse("#14B8A6"), Color.Parse("#8B5CF6"), Color.Parse("#6EE7B7"), Color.Parse("#38BDF8"), Color.Parse("#F472B6")], 0.22, 0.44),
        new(Color.Parse("#FAF5F0"), [Color.Parse("#FF5F3A"), Color.Parse("#F472B6"), Color.Parse("#FFB259"), Color.Parse("#A78BFA"), Color.Parse("#312E81")], 0.16, 0.34),
        new(Color.Parse("#F2F7F4"), [Color.Parse("#0F766E"), Color.Parse("#34D399"), Color.Parse("#14B8A6"), Color.Parse("#F59E0B"), Color.Parse("#1B2150")], 0.18, 0.36),
        new(Color.Parse("#171123"), [Color.Parse("#7C3AED"), Color.Parse("#EC4899"), Color.Parse("#FF5F3A"), Color.Parse("#FFB259"), Color.Parse("#5B6CFF")], 0.24, 0.46),
        new(Color.Parse("#EEF4FA"), [Color.Parse("#1E3A8A"), Color.Parse("#5B6CFF"), Color.Parse("#38BDF8"), Color.Parse("#8B5CF6"), Color.Parse("#2DD4BF")], 0.14, 0.30),
        new(Color.Parse("#FBF1E6"), [Color.Parse("#431407"), Color.Parse("#EA580C"), Color.Parse("#FF5F3A"), Color.Parse("#FBBF24"), Color.Parse("#FB7185")], 0.25, 0.45),
        new(Color.Parse("#0F172A"), [Color.Parse("#3B82F6"), Color.Parse("#6366F1"), Color.Parse("#06B6D4"), Color.Parse("#F43F5E"), Color.Parse("#A855F7")], 0.20, 0.40),
    ];

    public static (Color BaseColor, List<GradientMeshPoint> Points, double Grain, int SchemeIndex) GenerateRandomDesign(
        int maxPoints = DefaultMaxPoints,
        int previousSchemeIndex = -1,
        IReadOnlyList<GradientMeshSwatch>? palette = null,
        Random? random = null)
    {
        var rng = random ?? Random.Shared;
        int schemeIndex = rng.Next(s_schemes.Length);
        if (s_schemes.Length > 1 && schemeIndex == previousSchemeIndex)
        {
            schemeIndex = (schemeIndex + 1 + rng.Next(s_schemes.Length - 1)) % s_schemes.Length;
        }
        var scheme = s_schemes[schemeIndex];

        int clampedMax = Math.Clamp(maxPoints, MinPoints, DefaultMaxPoints);
        int minCount = Math.Min(3, clampedMax);
        int maxCount = Math.Min(6, clampedMax);
        int count = minCount == maxCount ? minCount : rng.Next(minCount, maxCount + 1);

        var colorPool = new List<Color>(scheme.Colors);
        for (int i = colorPool.Count - 1; i > 0; i--)
        {
            int j = rng.Next(i + 1);
            (colorPool[i], colorPool[j]) = (colorPool[j], colorPool[i]);
        }

        double angleOffset = rng.NextDouble() * Math.PI * 2.0;
        var points = new List<GradientMeshPoint>(count);
        for (int i = 0; i < count; i++)
        {
            var baseColor = colorPool[i % colorPool.Count];
            var (l, c, h) = Oklch.FromColor(baseColor);
            var jittered = c > 0.02
                ? Oklch.ToColor(
                    Math.Clamp(l + (rng.NextDouble() - 0.5) * 0.06, 0.14, 0.92),
                    Math.Clamp(c + (rng.NextDouble() - 0.5) * 0.03, 0.02, 0.32),
                    (h + (rng.NextDouble() - 0.5) * 14.0 + 360.0) % 360.0)
                : baseColor;

            double angle = angleOffset + (i + (rng.NextDouble() - 0.5) * 0.45) * (Math.PI * 2.0 / count);
            double radial = i == count - 1 && count >= 5 ? 0.14 + rng.NextDouble() * 0.20 : 0.30 + rng.NextDouble() * 0.22;
            double x = Math.Clamp(0.5 + Math.Cos(angle) * radial, 0.08, 0.92);
            double y = Math.Clamp(0.5 + Math.Sin(angle) * radial, 0.08, 0.92);
            double spread = Math.Round(0.46 + rng.NextDouble() * 0.38, 2);
            string name = ResolveName(jittered, palette);
            points.Add(new GradientMeshPoint(jittered, Math.Round(x, 3), Math.Round(y, 3), spread, name));
        }

        double grain = Math.Round(scheme.MinGrain + rng.NextDouble() * (scheme.MaxGrain - scheme.MinGrain), 2);
        return (scheme.Base, points, grain, schemeIndex);
    }
}
