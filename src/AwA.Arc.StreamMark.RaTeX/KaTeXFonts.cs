using System.Collections.Concurrent;
using AwAUI.Graphics.Text;
using AwAUI.Text;
using AwAUI.Text.OpenType;

namespace StreamMark.RaTeX;

internal readonly record struct ResolvedGlyph(FontFace Face, ushort GlyphIndex);

/// <summary>
/// KaTeX 字体加载与字符 → 字形映射：直接用 <see cref="OpenTypeFace.Load(ReadOnlyMemory{byte}, int)"/>
/// 加载嵌入的 20 个 KaTeX TTF（纯托管、线程安全、无需 UI 线程、零 Skia），
/// 缺字（CJK / Emoji 等）回退到 <see cref="SystemFonts"/>。
/// </summary>
internal static class KaTeXFonts
{
    private const string ResourcePrefix = "StreamMark.RaTeX.Fonts.KaTeX_";

    private const int MaxResolvedCache = 4096;
    private const int MaxSystemFallbackCache = 2048;

    private static readonly ConcurrentDictionary<string, FontFace?> Faces = new(StringComparer.Ordinal);
    private static readonly ConcurrentDictionary<(string FontId, uint CharCode), ResolvedGlyph?> ResolvedCache = new();
    private static int s_resolvedCacheCount;
    private static readonly ConcurrentDictionary<int, ResolvedGlyph?> SystemFallback = new();
    private static int s_systemFallbackCount;
    private static readonly Lazy<FontCollection> SystemCollection = new(SystemFonts.CreateCollection);
    private static readonly FontQuery DefaultFallbackQuery = new(
        ["-apple-system", "SF Pro Text", "Segoe UI", "PingFang SC", "Microsoft YaHei", "sans-serif"],
        FontWeight.Normal,
        FontStyle.Normal,
        FontStretch.Normal);

    public static ResolvedGlyph? Resolve(string? font, uint charCode)
    {
        var fontId = font ?? "Main-Regular";
        var key = (fontId, charCode);
        if (ResolvedCache.TryGetValue(key, out var cached))
        {
            return cached;
        }

        var resolved = ResolveUncached(fontId, charCode);
        if (Volatile.Read(ref s_resolvedCacheCount) < MaxResolvedCache && ResolvedCache.TryAdd(key, resolved))
        {
            Interlocked.Increment(ref s_resolvedCacheCount);
        }
        return resolved;
    }

    private static ResolvedGlyph? ResolveUncached(string fontId, uint charCode)
    {
        var codePoint = (int)charCode;
        if (!IsSystemFallbackFont(fontId))
        {
            var face = GetKaTeX(fontId) ?? GetKaTeX("Main-Regular");
            if (face is not null)
            {
                var mapped = (int)MathAlphanumeric.KaTeXGlyphCodePoint(fontId, charCode);
                if (TryGlyph(face, mapped, out var resolved))
                {
                    return resolved;
                }
            }
            if (fontId != "Main-Regular" && GetKaTeX("Main-Regular") is { } main && TryGlyph(main, codePoint, out var fromMain))
            {
                return fromMain;
            }
        }
        return ResolveSystem(codePoint);
    }

    private static bool IsSystemFallbackFont(string fontId) =>
        fontId is "CJK-Regular" or "CJK-Fallback" or "Emoji-Fallback";

    private static bool TryGlyph(FontFace face, int codePoint, out ResolvedGlyph glyph)
    {
        if (face.TryGetGlyph(codePoint, out var index) && index != 0)
        {
            glyph = new ResolvedGlyph(face, index);
            return true;
        }
        glyph = default;
        return false;
    }

    private static ResolvedGlyph? ResolveSystem(int codePoint)
    {
        if (codePoint is < 0 or > 0x10FFFF or (>= 0xD800 and <= 0xDFFF)) return null;
        if (SystemFallback.TryGetValue(codePoint, out var cached)) return cached;

        var col = SystemCollection.Value;
        ResolvedGlyph? result = null;
        var primary = col.Match(DefaultFallbackQuery);
        if (primary is not null && TryGlyph(primary, codePoint, out var g))
        {
            result = g;
        }
        else
        {
            var fb = col.Fallback(codePoint, DefaultFallbackQuery, null);
            if (fb is not null && TryGlyph(fb, codePoint, out g)) result = g;
        }

        if (Volatile.Read(ref s_systemFallbackCount) < MaxSystemFallbackCache && SystemFallback.TryAdd(codePoint, result))
        {
            Interlocked.Increment(ref s_systemFallbackCount);
        }
        return result;
    }

    public static FontFace? GetKaTeX(string fontId)
    {
        if (Faces.TryGetValue(fontId, out var cached)) return cached;
        return Faces.GetOrAdd(fontId, static id =>
        {
            using var stream = typeof(KaTeXFonts).Assembly.GetManifestResourceStream(ResourcePrefix + id + ".ttf");
            if (stream is null) return null;
            var bytes = new byte[stream.Length];
            stream.ReadExactly(bytes);
            return OpenTypeFace.TryLoad(bytes, 0, out var otf) ? otf : null;
        });
    }
}

internal static class MathAlphanumeric
{
    public static uint KaTeXGlyphCodePoint(string fontId, uint cp)
    {
        if (cp < 0x1D400 || cp > 0x1D7FF) return cp;
        return Map(cp) is { } m && m.Font == fontId ? m.Metric : cp;
    }

    // O(1) direct arithmetic range mapping over Mathematical Alphanumeric Symbols (U+1D400..U+1D7FF)
    private static (string Font, uint Metric)? Map(uint cp) => cp switch
    {
        >= 0x1D400 and < 0x1D434 => ("Main-Bold", Letter(cp - 0x1D400)),
        >= 0x1D434 and < 0x1D468 => ("Math-Italic", Letter(cp - 0x1D434)),
        >= 0x1D468 and < 0x1D49C => ("Math-BoldItalic", Letter(cp - 0x1D468)),
        >= 0x1D49C and < 0x1D4B6 => ("Script-Regular", 0x41 + (cp - 0x1D49C)),
        >= 0x1D504 and < 0x1D538 => ("Fraktur-Regular", Letter(cp - 0x1D504)),
        >= 0x1D538 and < 0x1D552 => ("AMS-Regular", 0x41 + (cp - 0x1D538)),
        0x1D55C => ("AMS-Regular", 'k'),
        >= 0x1D56C and < 0x1D5A0 => ("Fraktur-Bold", Letter(cp - 0x1D56C)),
        >= 0x1D5A0 and < 0x1D5D4 => ("SansSerif-Regular", Letter(cp - 0x1D5A0)),
        >= 0x1D5D4 and < 0x1D608 => ("SansSerif-Bold", Letter(cp - 0x1D5D4)),
        >= 0x1D608 and < 0x1D63C => ("SansSerif-Italic", Letter(cp - 0x1D608)),
        >= 0x1D670 and < 0x1D6A4 => ("Typewriter-Regular", Letter(cp - 0x1D670)),
        >= 0x1D7CE and < 0x1D7D8 => ("Main-Bold", 0x30 + (cp - 0x1D7CE)),
        >= 0x1D7E2 and < 0x1D7EC => ("SansSerif-Regular", 0x30 + (cp - 0x1D7E2)),
        >= 0x1D7EC and < 0x1D7F6 => ("SansSerif-Bold", 0x30 + (cp - 0x1D7EC)),
        >= 0x1D7F6 and < 0x1D800 => ("Typewriter-Regular", 0x30 + (cp - 0x1D7F6)),
        _ => null,
    };

    private static uint Letter(uint i) => i < 26 ? 0x41 + i : 0x61 + (i - 26);
}
