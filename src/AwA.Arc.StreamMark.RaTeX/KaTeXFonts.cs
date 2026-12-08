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

    private static readonly Lock Gate = new();
    private static readonly Dictionary<string, FontFace?> Faces = new(StringComparer.Ordinal);
    private static readonly ConcurrentDictionary<int, ResolvedGlyph?> SystemFallback = new();
    private static readonly Lazy<FontCollection> SystemCollection = new(SystemFonts.CreateCollection);
    private static readonly FontQuery DefaultFallbackQuery = new(
        ["-apple-system", "SF Pro Text", "Segoe UI", "PingFang SC", "Microsoft YaHei", "sans-serif"],
        FontWeight.Normal,
        FontStyle.Normal,
        FontStretch.Normal);

    public static ResolvedGlyph? Resolve(string? font, uint charCode)
    {
        var codePoint = (int)charCode;
        var fontId = font ?? "Main-Regular";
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
        return SystemFallback.GetOrAdd(codePoint, static cp =>
        {
            var col = SystemCollection.Value;
            var primary = col.Match(DefaultFallbackQuery);
            if (primary is not null && TryGlyph(primary, cp, out var g)) return g;
            var fb = col.Fallback(cp, DefaultFallbackQuery, null);
            if (fb is not null && TryGlyph(fb, cp, out g)) return g;
            return null;
        });
    }

    public static FontFace? GetKaTeX(string fontId)
    {
        lock (Gate)
        {
            if (Faces.TryGetValue(fontId, out var cached)) return cached;

            FontFace? face = null;
            using var stream = typeof(KaTeXFonts).Assembly.GetManifestResourceStream(ResourcePrefix + fontId + ".ttf");
            if (stream is not null)
            {
                var bytes = new byte[stream.Length];
                stream.ReadExactly(bytes);
                if (OpenTypeFace.TryLoad(bytes, 0, out var otf))
                {
                    face = otf;
                }
            }

            Faces[fontId] = face;
            return face;
        }
    }
}

internal static class MathAlphanumeric
{
    private static readonly (uint Base, string Font)[] Letters =
    [
        (0x1D400, "Main-Bold"),
        (0x1D434, "Math-Italic"),
        (0x1D468, "Math-BoldItalic"),
        (0x1D504, "Fraktur-Regular"),
        (0x1D56C, "Fraktur-Bold"),
        (0x1D5A0, "SansSerif-Regular"),
        (0x1D5D4, "SansSerif-Bold"),
        (0x1D608, "SansSerif-Italic"),
        (0x1D670, "Typewriter-Regular"),
    ];

    private static readonly (uint Base, string Font)[] Digits =
    [
        (0x1D7CE, "Main-Bold"),
        (0x1D7E2, "SansSerif-Regular"),
        (0x1D7EC, "SansSerif-Bold"),
        (0x1D7F6, "Typewriter-Regular"),
    ];

    public static uint KaTeXGlyphCodePoint(string fontId, uint cp)
    {
        if (cp < 0x1D400 || cp > 0x1D7FF) return cp;
        return Map(cp) is { } m && m.Font == fontId ? m.Metric : cp;
    }

    private static (string Font, uint Metric)? Map(uint cp)
    {
        foreach (var (b, font) in Letters)
        {
            if (cp >= b && cp < b + 52)
            {
                var i = cp - b;
                return (font, i < 26 ? 0x41 + i : 0x61 + (i - 26));
            }
        }
        if (cp >= 0x1D538 && cp < 0x1D538 + 26) return ("AMS-Regular", 0x41 + (cp - 0x1D538));
        if (cp >= 0x1D49C && cp < 0x1D49C + 26) return ("Script-Regular", 0x41 + (cp - 0x1D49C));
        if (cp == 0x1D55C) return ("AMS-Regular", 'k');
        foreach (var (b, font) in Digits)
        {
            if (cp >= b && cp < b + 10) return (font, 0x30 + (cp - b));
        }
        return null;
    }
}
