using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using AwAUI;
using AwAUI.Graphics.Text;
using AwAUI.Text;

namespace AwA.Arc.Terminal;

/// <summary>
/// Resolved native/GPU monospace font metrics and ASCII glyph tables for <see cref="TerminalView"/>
/// and custom AwAUI terminal hosts, weakly cached per <see cref="TextEngine"/> (bounded at
/// <see cref="MaxEntriesPerEngine"/> entries) so disposed engines are never pinned.
/// </summary>
public sealed class TerminalTextMetrics
{
    internal const int MaxEntriesPerEngine = 64;

    private static readonly string[] s_macFallbacks = ["SF Mono", "Menlo", "Monaco", "JetBrains Mono", "monospace"];
    private static readonly string[] s_winFallbacks = ["Cascadia Code", "Consolas", "Courier New", "monospace"];
    private static readonly string[] s_linuxFallbacks = ["JetBrains Mono", "DejaVu Sans Mono", "Liberation Mono", "Ubuntu Mono", "monospace"];

    private static readonly ConditionalWeakTable<TextEngine, EngineMetricsCache> s_sharedByEngine = new();

    private readonly record struct MetricsKey(string FamiliesJoined, float FontSize, double LineHeight);

    private sealed class EngineMetricsCache
    {
        public ConcurrentDictionary<MetricsKey, TerminalTextMetrics> Entries { get; } = new();
    }

    internal static int GetCachedCountForEngine(TextEngine engine) =>
        s_sharedByEngine.TryGetValue(engine, out var bucket) ? bucket.Entries.Count : 0;

    /// <summary>
    /// Parses a CSS comma-separated <c>font-family</c> string into an ordered fallback family array,
    /// stripping quotes/whitespace and expanding generic aliases (<c>ui-monospace</c>, <c>SFMono-Regular</c>,
    /// <c>monospace</c>) to platform-native monospace fonts.
    /// </summary>
    public static string[] ParseFontFamilies(string? fontFamily) =>
        ParseFontFamilies(fontFamily, OperatingSystem.IsMacOS(), OperatingSystem.IsWindows());

    internal static string[] ParseFontFamilies(string? fontFamily, bool isMacOs, bool isWindows)
    {
        var platformDefaults = isMacOs
            ? s_macFallbacks
            : isWindows
                ? s_winFallbacks
                : s_linuxFallbacks;

        var result = new List<string>(platformDefaults.Length + 4);
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        void AddUnique(string name)
        {
            if (name.Length > 0 && seen.Add(name))
            {
                result.Add(name);
            }
        }

        void AddPlatformDefaults()
        {
            for (int i = 0; i < platformDefaults.Length; i++)
            {
                AddUnique(platformDefaults[i]);
            }
        }

        if (!string.IsNullOrWhiteSpace(fontFamily))
        {
            var span = fontFamily.AsSpan();
            while (!span.IsEmpty)
            {
                int comma = span.IndexOf(',');
                ReadOnlySpan<char> part;
                if (comma >= 0)
                {
                    part = span[..comma];
                    span = span[(comma + 1)..];
                }
                else
                {
                    part = span;
                    span = default;
                }

                part = part.Trim();
                if (part.Length >= 2 && ((part[0] == '"' && part[^1] == '"') || (part[0] == '\'' && part[^1] == '\'')))
                {
                    part = part[1..^1].Trim();
                }

                if (part.IsEmpty) continue;

                if (part.Equals("ui-monospace", StringComparison.OrdinalIgnoreCase)
                    || part.Equals("SFMono-Regular", StringComparison.OrdinalIgnoreCase)
                    || part.Equals("monospace", StringComparison.OrdinalIgnoreCase))
                {
                    AddPlatformDefaults();
                }
                else
                {
                    AddUnique(part.ToString());
                }
            }
        }

        // Always append platform defaults at the tail so TextEngine resolves a real monospace face on every OS.
        AddPlatformDefaults();
        return result.ToArray();
    }

    public static TerminalTextMetrics GetOrCreate(TextEngine engine, string? fontFamily, float fontSize, double lineHeight)
    {
        ArgumentNullException.ThrowIfNull(engine);
        float fs = Math.Clamp(fontSize, 8f, 48f);
        double lh = Math.Clamp(lineHeight, 0.9, 2.5);
        var families = ParseFontFamilies(fontFamily);
        var key = new MetricsKey(string.Join('|', families), fs, lh);

        var bucket = s_sharedByEngine.GetOrCreateValue(engine);
        if (bucket.Entries.TryGetValue(key, out var cached)) return cached;

        var created = new TerminalTextMetrics(engine, families, fs, lh);
        lock (bucket)
        {
            if (bucket.Entries.TryGetValue(key, out var existing)) return existing;
            if (bucket.Entries.Count >= MaxEntriesPerEngine)
            {
                bucket.Entries.Clear();
            }
            bucket.Entries[key] = created;
        }
        return created;
    }

    private TerminalTextMetrics(TextEngine engine, string[] fontFamilies, float fontSize, double lineHeight)
    {
        Engine = engine;
        FontFamilies = fontFamilies;
        FontSize = fontSize;
        LineHeightRatio = lineHeight;

        RegularFace = engine.Fonts.Match(new FontQuery(fontFamilies, FontWeight.Normal, FontStyle.Normal, FontStretch.Normal));
        BoldFace = engine.Fonts.Match(new FontQuery(fontFamilies, FontWeight.Bold, FontStyle.Normal, FontStretch.Normal)) ?? RegularFace;
        ItalicFace = engine.Fonts.Match(new FontQuery(fontFamilies, FontWeight.Normal, FontStyle.Italic, FontStretch.Normal)) ?? RegularFace;
        BoldItalicFace = engine.Fonts.Match(new FontQuery(fontFamilies, FontWeight.Bold, FontStyle.Italic, FontStretch.Normal))
            ?? BoldFace
            ?? ItalicFace
            ?? RegularFace;

        RegularAsciiGlyphs = BuildAsciiTable(RegularFace);
        BoldAsciiGlyphs = ReferenceEquals(BoldFace, RegularFace) ? RegularAsciiGlyphs : BuildAsciiTable(BoldFace);
        ItalicAsciiGlyphs = ReferenceEquals(ItalicFace, RegularFace) ? RegularAsciiGlyphs : BuildAsciiTable(ItalicFace);
        BoldItalicAsciiGlyphs = ReferenceEquals(BoldItalicFace, RegularFace)
            ? RegularAsciiGlyphs
            : ReferenceEquals(BoldItalicFace, BoldFace)
                ? BoldAsciiGlyphs
                : ReferenceEquals(BoldItalicFace, ItalicFace)
                    ? ItalicAsciiGlyphs
                    : BuildAsciiTable(BoldItalicFace);

        CellMetrics = ComputeCellMetrics(RegularFace, fontSize, lineHeight);
    }

    public TextEngine Engine { get; }
    public string[] FontFamilies { get; }
    public float FontSize { get; }
    public double LineHeightRatio { get; }
    public CellMetrics CellMetrics { get; }

    public FontFace? RegularFace { get; }
    public FontFace? BoldFace { get; }
    public FontFace? ItalicFace { get; }
    public FontFace? BoldItalicFace { get; }

    public ushort[]? RegularAsciiGlyphs { get; }
    public ushort[]? BoldAsciiGlyphs { get; }
    public ushort[]? ItalicAsciiGlyphs { get; }
    public ushort[]? BoldItalicAsciiGlyphs { get; }

    public bool SupportsAsciiFastPath => RegularFace is not null && RegularAsciiGlyphs is not null;

    public bool TryGetFaceAndAsciiTable(bool bold, bool italic, out FontFace? face, out ushort[]? asciiTable)
    {
        if (bold && italic)
        {
            face = BoldItalicFace;
            asciiTable = BoldItalicAsciiGlyphs;
        }
        else if (bold)
        {
            face = BoldFace;
            asciiTable = BoldAsciiGlyphs;
        }
        else if (italic)
        {
            face = ItalicFace;
            asciiTable = ItalicAsciiGlyphs;
        }
        else
        {
            face = RegularFace;
            asciiTable = RegularAsciiGlyphs;
        }
        return face is not null && asciiTable is not null;
    }

    private static ushort[]? BuildAsciiTable(FontFace? face)
    {
        if (face is null) return null;
        var table = new ushort[128];
        bool anyPresent = false;
        for (int c = 32; c <= 126; c++)
        {
            if (face.TryGetGlyph(c, out var gid) && gid != 0)
            {
                table[c] = gid;
                anyPresent = true;
            }
        }
        return anyPresent ? table : null;
    }

    private static CellMetrics ComputeCellMetrics(FontFace? face, float fontSize, double lineHeight)
    {
        if (face is null)
        {
            return CellMetrics.FromFont(fontSize, lineHeight);
        }

        var m = face.Metrics;
        float scale = m.GetScale(fontSize);
        float ascent = m.Ascender * scale;
        float descent = MathF.Abs(m.Descender * scale);
        float textH = ascent + descent;

        float totalWidth = 0f;
        int samples = 0;
        ReadOnlySpan<char> probes = ['M', '0', 'a', ' '];
        for (int i = 0; i < probes.Length; i++)
        {
            if (face.TryGetGlyph(probes[i], out var g) && g != 0)
            {
                float adv = face.GetAdvance(g) * scale;
                if (adv > 0f)
                {
                    totalWidth += adv;
                    samples++;
                }
            }
        }

        float cellWidth = samples > 0
            ? MathF.Max(4f, totalWidth / samples)
            : MathF.Max(6f, MathF.Round(fontSize * 0.6f));
        float cellHeight = MathF.Max(
            MathF.Ceiling(textH > 0f ? textH : fontSize),
            MathF.Max(10f, MathF.Ceiling(fontSize * (float)lineHeight)));
        float baseline = textH > 0f
            ? (cellHeight - textH) * 0.5f + ascent
            : MathF.Round(cellHeight * 0.78f);
        float underlineY = MathF.Min(cellHeight - 1f, baseline + MathF.Max(1.5f, descent * 0.55f));
        float strikeY = ascent > 0f
            ? MathF.Max(1f, baseline - ascent * 0.34f)
            : MathF.Round(cellHeight * 0.52f);
        float stroke = MathF.Max(1f, MathF.Round(fontSize / 13f));

        return new CellMetrics(cellWidth, cellHeight, baseline, underlineY, strikeY, stroke);
    }
}

/// <summary>
/// Bounded per-terminal cache of shaped <see cref="TextLayout"/> instances for non-ASCII, CJK wide,
/// combining grapheme, emoji, and fallback glyphs so repeat frames avoid re-shaping.
/// </summary>
public sealed class TerminalGlyphLayoutCache
{
    internal const int MaxEntries = 1024;

    private readonly record struct LayoutKey(string Text, bool Bold, bool Italic, uint Rgba);

    private readonly Dictionary<LayoutKey, TextLayout> _entries = new(64);
    private TerminalTextMetrics? _ownerMetrics;

    public int Count => _entries.Count;

    public void Clear()
    {
        _entries.Clear();
        _ownerMetrics = null;
    }

    public TextLayout GetOrBuild(TerminalTextMetrics metrics, string text, bool bold, bool italic, Color color)
    {
        if (!ReferenceEquals(_ownerMetrics, metrics))
        {
            _entries.Clear();
            _ownerMetrics = metrics;
        }

        var key = new LayoutKey(text, bold, italic, PackRgba(color));
        if (_entries.TryGetValue(key, out var cached))
        {
            return cached;
        }

        var lineHeight = LineHeight.Pixels(metrics.CellMetrics.CellHeight);
        var style = new TextStyle
        {
            FontFamilies = metrics.FontFamilies,
            FontSize = metrics.FontSize,
            FontWeight = bold ? FontWeight.Bold : FontWeight.Normal,
            FontStyle = italic ? FontStyle.Italic : FontStyle.Normal,
            LineHeight = lineHeight,
            Color = color,
        };
        var pb = new ParagraphBuilder(new ParagraphStyle
        {
            TextStyle = style,
            TextAlign = TextAlign.Left,
            LineHeight = lineHeight,
            WhiteSpace = WhiteSpace.Pre,
        }, metrics.Engine);
        pb.PushStyle(style);
        pb.AddText(text);
        pb.Pop();

        var layout = pb.Build();
        layout.Layout(float.PositiveInfinity);

        if (_entries.Count >= MaxEntries)
        {
            _entries.Clear();
        }
        _entries[key] = layout;
        return layout;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static uint PackRgba(Color c)
    {
        uint r = (uint)Math.Clamp((int)MathF.Round(c.R * 255f), 0, 255);
        uint g = (uint)Math.Clamp((int)MathF.Round(c.G * 255f), 0, 255);
        uint b = (uint)Math.Clamp((int)MathF.Round(c.B * 255f), 0, 255);
        uint a = (uint)Math.Clamp((int)MathF.Round(c.A * 255f), 0, 255);
        return (a << 24) | (r << 16) | (g << 8) | b;
    }
}
