using System.Collections.Concurrent;
using System.Runtime.CompilerServices;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Graphics.Text;
using AwAUI.Text;

namespace AwA.Arc;

/// <summary>
/// Resolved monospace font metrics for <see cref="CodeEditorShapedLine"/> and <see cref="CodeEditorSurface"/>:
/// single-cell half-width advance, line height, baseline offset, and O(1) ASCII glyph ID table for zero-shaping fast path.
/// Shared across editors with identical <c>(fontFamilies, fontSize, lineHeightRatio)</c> via <see cref="GetOrCreate"/>.
/// </summary>
internal sealed class CodeEditorTextMetrics
{
    internal const int MaxMetricsEntriesPerEngine = 64;
    private static readonly Lazy<FontCollection> s_fonts = new(SystemFonts.CreateCollection);
    private static readonly Lazy<TextEngine> s_engine = new(() => new DefaultTextEngine(s_fonts.Value));
    private static readonly ConditionalWeakTable<TextEngine, EngineMetricsCache> s_sharedByEngine = new();

    private readonly record struct MetricsKey(
        string FamiliesJoined,
        double FontSize,
        double LineHeightRatio,
        double ExplicitLineHeight);

    private sealed class EngineMetricsCache
    {
        public ConcurrentDictionary<MetricsKey, CodeEditorTextMetrics> Entries { get; } = new();
    }

    internal static TextEngine DefaultEngine => s_engine.Value;

    internal static int GetCachedMetricsCountForEngine(TextEngine engine) =>
        s_sharedByEngine.TryGetValue(engine, out var bucket) ? bucket.Entries.Count : 0;

    public static CodeEditorTextMetrics GetOrCreate(
        IReadOnlyList<string> fontFamilies,
        double fontSize,
        double lineHeightRatio = 1.35,
        TextEngine? engine = null,
        double explicitLineHeight = 0)
    {
        var resolvedEngine = engine ?? DefaultEngine;
        var normalizedLineHeight = explicitLineHeight > 0 ? Math.Clamp(explicitLineHeight, 10, 120) : 0;
        var key = new MetricsKey(string.Join('|', fontFamilies), Math.Max(8, fontSize), lineHeightRatio, normalizedLineHeight);
        var bucket = s_sharedByEngine.GetOrCreateValue(resolvedEngine);
        if (bucket.Entries.TryGetValue(key, out var cached)) return cached;

        var created = new CodeEditorTextMetrics(fontFamilies, fontSize, lineHeightRatio, resolvedEngine, normalizedLineHeight);
        lock (bucket)
        {
            if (bucket.Entries.TryGetValue(key, out var existing)) return existing;
            if (bucket.Entries.Count >= MaxMetricsEntriesPerEngine)
            {
                bucket.Entries.Clear();
            }
            bucket.Entries[key] = created;
        }
        return created;
    }

    public static CodeEditorTextMetrics CreatePlaceholder(
        IReadOnlyList<string> fontFamilies,
        double fontSize,
        double lineHeightRatio = 1.35,
        double explicitLineHeight = 0) =>
        new(fontFamilies, fontSize, lineHeightRatio, explicitLineHeight > 0 ? Math.Clamp(explicitLineHeight, 10, 120) : 0);

    private readonly TextEngine? _engine;

    private CodeEditorTextMetrics(IReadOnlyList<string> fontFamilies, double fontSize, double lineHeightRatio, double explicitLineHeight)
    {
        _engine = null;
        IsPlaceholder = true;
        IsMonospace = true;
        FontFamilies = fontFamilies;
        FontSize = Math.Max(8, fontSize);
        ExplicitLineHeight = explicitLineHeight;
        LineHeight = explicitLineHeight > 0 ? explicitLineHeight : Math.Max(10, Math.Ceiling(FontSize * lineHeightRatio));
        CharWidth = FontSize * 0.6;
        FullwidthCharWidth = CharWidth * 2;
        Baseline = LineHeight * 0.78;
    }

    public CodeEditorTextMetrics(
        IReadOnlyList<string> fontFamilies,
        double fontSize,
        double lineHeightRatio = 1.35,
        TextEngine? engine = null,
        double explicitLineHeight = 0)
    {
        _engine = engine ?? DefaultEngine;
        IsPlaceholder = false;
        FontFamilies = fontFamilies;
        FontSize = Math.Max(8, fontSize);
        ExplicitLineHeight = explicitLineHeight > 0 ? Math.Clamp(explicitLineHeight, 10, 120) : 0;
        LineHeight = ExplicitLineHeight > 0 ? ExplicitLineHeight : Math.Max(10, Math.Ceiling(FontSize * lineHeightRatio));

        var query = new FontQuery(fontFamilies, FontWeight.Normal, FontStyle.Normal, FontStretch.Normal);
        Face = _engine.Fonts.Match(query);

        if (Face is not null)
        {
            var m = Face.Metrics;
            var scale = m.GetScale((float)FontSize);
            var ascent = m.Ascender * scale;
            var descent = Math.Abs(m.Descender) * scale;
            var textH = ascent + descent;
            Baseline = (LineHeight - textH) * 0.5 + ascent;

            ushort[] ascii = new ushort[128];
            var allAsciiPresent = true;
            var uniformAsciiAdvances = true;
            double? referenceAdvance = null;
            double totalWidth = 0;
            int samples = 0;
            for (var c = 32; c <= 126; c++)
            {
                if (Face.TryGetGlyph(c, out var g) && g != 0)
                {
                    ascii[c] = g;
                    var adv = Face.GetAdvance(g) * scale;
                    if (adv <= 0)
                    {
                        uniformAsciiAdvances = false;
                    }
                    else if (referenceAdvance is null)
                    {
                        referenceAdvance = adv;
                    }
                    else if (Math.Abs(adv - referenceAdvance.Value) > Math.Max(0.05, referenceAdvance.Value * 0.01))
                    {
                        uniformAsciiAdvances = false;
                    }

                    if (c is '0' or 'M' or 'a' or ' ')
                    {
                        totalWidth += adv;
                        samples++;
                    }
                }
                else
                {
                    allAsciiPresent = false;
                }
            }
            IsMonospace = allAsciiPresent && uniformAsciiAdvances && referenceAdvance is > 0;
            if (IsMonospace)
            {
                AsciiGlyphs = ascii;
                CharWidth = Math.Max(4, referenceAdvance!.Value);
            }
            else
            {
                CharWidth = samples > 0 ? Math.Max(4, totalWidth / samples) : FontSize * 0.6;
            }
        }
        else
        {
            IsMonospace = false;
            CharWidth = FontSize * 0.6;
            Baseline = LineHeight * 0.78;
        }

        FullwidthCharWidth = CharWidth * 2;
    }

    public TextEngine Engine => _engine ?? DefaultEngine;
    public bool IsPlaceholder { get; }
    public bool IsMonospace { get; }
    public IReadOnlyList<string> FontFamilies { get; }
    public double FontSize { get; }
    public double ExplicitLineHeight { get; }
    public double LineHeight { get; }
    public double CharWidth { get; }
    public double FullwidthCharWidth { get; }
    public double Baseline { get; }
    public FontFace? Face { get; }
    public ushort[]? AsciiGlyphs { get; }
    public bool SupportsFastPath => IsMonospace && Face is not null && AsciiGlyphs is not null;
}

/// <summary>
/// Bounded LRU cache of <see cref="CodeEditorShapedLine"/> keyed by <c>(content, tabSize, CodeEditorLineColors)</c>,
/// holding the active token color palette.
/// </summary>
internal sealed class CodeEditorTextCache : IDisposable
{
    public const int LongLineLength = 2000;
    public const int ChunkLength = 512;
    internal const int MaxCapacity = 512;
    internal const long ByteBudget = 4L * 1024 * 1024;
    internal long EstimatedBytes { get; private set; }
    internal int Count => _map.Count;

    private readonly Dictionary<CacheKey, LinkedListNode<CacheEntry>> _map = new();
    private readonly LinkedList<CacheEntry> _lru = new();
    private Color[]? _palette;

    public CodeEditorTextCache(CodeEditorTextMetrics metrics)
    {
        Metrics = metrics;
    }

    public CodeEditorTextMetrics Metrics { get; }
    public Color[]? Palette => _palette;
    public Color DefaultForeground { get; set; } = Color.White;

    public void SetPalette(Color[]? palette, Color defaultForeground = default)
    {
        _palette = palette;
        if (defaultForeground != default) DefaultForeground = defaultForeground;
        Clear();
    }

    /// <summary>Replaces the palette array after appending new custom foreground entries without invalidating existing color IDs.</summary>
    internal void AppendPaletteEntries(Color[] palette)
    {
        _palette = palette;
    }

    public Color ResolveColor(int colorId, Color defaultForeground)
    {
        if (_palette is not null && colorId > 1 && colorId < _palette.Length)
        {
            return _palette[colorId];
        }
        return defaultForeground;
    }

    public CodeEditorShapedLine GetLine(string content, int tabSize, CodeEditorLineColors? colors)
    {
        // The view already holds the current shaped line. Do not retain older
        // versions of a chunked line in the content-keyed history as well.
        if (content.Length > LongLineLength)
            return new CodeEditorShapedLine(this, content, tabSize, colors);

        var key = new CacheKey(content, tabSize, colors);
        if (_map.TryGetValue(key, out var node))
        {
            _lru.Remove(node);
            _lru.AddFirst(node);
            return node.Value.Line;
        }

        var line = new CodeEditorShapedLine(this, content, tabSize, colors);
        // Include a reserve for lazily constructed glyph runs or fallback layouts.
        long bytes = 512L + 6L * content.Length + (line.IsFastPath ? 16L : 64L) * line.Text.Length
            + 96L * line.PieceCount + 160L * (colors?.Count ?? 0);
        if (bytes > ByteBudget) return line;
        line.IsOwnedByCache = true;
        var entry = new CacheEntry(key, line, bytes);
        var added = _lru.AddFirst(entry);
        _map[key] = added;
        EstimatedBytes += bytes;
        while ((_map.Count > MaxCapacity || EstimatedBytes > ByteBudget) && _lru.Last is { } last)
        {
            _lru.RemoveLast();
            _map.Remove(last.Value.Key);
            EstimatedBytes -= last.Value.Bytes;
            last.Value.Line.IsOwnedByCache = false;
            last.Value.Line.Dispose();
        }
        return line;
    }

    public void Clear()
    {
        foreach (var entry in _lru)
        {
            entry.Line.IsOwnedByCache = false;
            entry.Line.Dispose();
        }
        _lru.Clear();
        _map.Clear();
        EstimatedBytes = 0;
    }

    public void Dispose() => Clear();

    private readonly record struct CacheKey(string Content, int TabSize, CodeEditorLineColors? Colors);
    private sealed record CacheEntry(CacheKey Key, CodeEditorShapedLine Line, long Bytes);
}
