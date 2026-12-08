using System;
using System.Collections.Generic;
using System.Globalization;
using System.Threading;
using AwAUI;

namespace AwA.Arc.GradientMesh;

/// <summary>Display and interaction mode of a <see cref="GradientMesh"/> control.</summary>
public enum GradientMeshMode
{
    /// <summary>Interactive editor with draggable point handles, floating inspector, and CSS/PNG export.</summary>
    Editor,
    /// <summary>Pure live ambient mesh gradient filling its surface without handles or chrome.</summary>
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

/// <summary>Named color swatch offered in the <see cref="GradientMesh"/> inspector.</summary>
public sealed record GradientMeshSwatch(string Name, Color Color)
{
    public string Hex => GradientMeshDefaults.ToHex(Color);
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

/// <summary>Curated palettes, defaults, hex helpers, and OKLCH randomizer for <see cref="GradientMesh"/>.</summary>
public static class GradientMeshDefaults
{
    public const int MinPoints = 2;
    public const int DefaultMaxPoints = 8;
    public const double MinSpread = 0.15;
    public const double MaxSpread = 1.2;
    public const double DefaultGrain = 0.3;
    public const double DefaultSpeed = 1.0;
    public const double LoopSeconds = 20.0;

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

    public static byte ChannelByte(float c) => (byte)Math.Clamp((int)MathF.Round(c * 255f), 0, 255);

    public static string ToHex(Color color)
        => string.Create(CultureInfo.InvariantCulture, $"#{ChannelByte(color.R):X2}{ChannelByte(color.G):X2}{ChannelByte(color.B):X2}");

    public static bool SameRgb(Color a, Color b)
        => ChannelByte(a.R) == ChannelByte(b.R) && ChannelByte(a.G) == ChannelByte(b.G) && ChannelByte(a.B) == ChannelByte(b.B);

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
