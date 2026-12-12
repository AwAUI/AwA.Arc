using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Graphics.Text;
using AwAUI.Text;

namespace AwA.Arc.Special;

/// <summary>
/// Editorial album and book cover artwork for <see cref="CoverFlow"/>, ported 1:1 from official
/// ArcGallery <c>PhotosDemoArt.PaintCover</c> and <c>PhotosDemoData</c>. Renders crisp vector
/// motifs and shaped typography natively into any <see cref="DrawingContext"/>, so covers scale
/// sharply at Retina DPI and project cleanly through <see cref="DrawingContext.PushPerspectiveLayer"/>.
/// </summary>
internal static class CoverFlowArt
{
    private readonly record struct CoverPalette(Color Ground, Color Accent, Color Ink);

    private static readonly CoverPalette[] s_palettes =
    [
        new(Rgb(0x1D, 0x2B, 0x53), Rgb(0xFF, 0x77, 0xA8), Rgb(0xFF, 0xCC, 0xAA)),
        new(Rgb(0x0F, 0x4C, 0x5C), Rgb(0xE3, 0x64, 0x14), Rgb(0xFB, 0x8B, 0x24)),
        new(Rgb(0xF2, 0xE8, 0xCF), Rgb(0x38, 0x66, 0x41), Rgb(0xBC, 0x47, 0x49)),
        new(Rgb(0x22, 0x22, 0x3B), Rgb(0xC9, 0xAD, 0xA7), Rgb(0xF2, 0xE9, 0xE4)),
        new(Rgb(0x00, 0x30, 0x49), Rgb(0xFC, 0xBF, 0x49), Rgb(0xEA, 0xE2, 0xB7)),
        new(Rgb(0x2B, 0x2D, 0x42), Rgb(0xEF, 0x23, 0x3C), Rgb(0xED, 0xF2, 0xF4)),
        new(Rgb(0xFF, 0xE8, 0xD6), Rgb(0x6B, 0x70, 0x5C), Rgb(0xCB, 0x99, 0x7E)),
        new(Rgb(0x0B, 0x09, 0x0A), Rgb(0xE5, 0x38, 0x3B), Rgb(0xF5, 0xF3, 0xF4)),
        new(Rgb(0x3D, 0x40, 0x5B), Rgb(0x81, 0xB2, 0x9A), Rgb(0xF4, 0xF1, 0xDE)),
        new(Rgb(0x14, 0x21, 0x3D), Rgb(0xFC, 0xA3, 0x11), Rgb(0xE5, 0xE5, 0xE5)),
        new(Rgb(0x5F, 0x0F, 0x40), Rgb(0xFB, 0x8B, 0x24), Rgb(0xE9, 0xC4, 0x6A)),
        new(Rgb(0xE9, 0xF5, 0xDB), Rgb(0x71, 0x83, 0x55), Rgb(0x26, 0x3C, 0x41)),
    ];

    private static readonly (string Title, string Artist)[] s_albums =
    [
        ("Paper Lanterns", "Mira Vale"),
        ("Copper Hours", "The Lindens"),
        ("North of Nowhere", "Oskar Fen"),
        ("Static Bloom", "Juno & the Tidewater"),
        ("Glass Garden", "Ayla Brook"),
        ("Slow Orbit", "Kites Over Harlow"),
        ("Velvet Signal", "Nadia Quill"),
        ("Salt and Ember", "The Moss Choir"),
        ("Quiet Machines", "Rook Avenue"),
        ("Night Ferry", "Ilse Marrow"),
        ("Field Notes", "Tomas Brae"),
        ("Second Summer", "Pale Harbour"),
    ];

    private static readonly (string Title, string Author)[] s_books =
    [
        ("The Lighthouse Keeper's Almanac", "R. Okonkwo"),
        ("Small Rivers", "Helena Strand"),
        ("A Field Guide to Clouds", "Ivo Marsh"),
        ("The Cartographer's Daughter", "Lin Ashby"),
        ("Bread and Weather", "Pia Kettering"),
        ("Winter Orchard", "Samir Doyle"),
        ("Notes from the Night Train", "Elsa Wren"),
        ("How Bridges Stand", "D. Halloran"),
    ];

    private readonly record struct LayoutCacheKey(string Title, int WidthDeci, int FontDeci, uint ColorArgb);
    private readonly record struct CoverListCacheKey(int ArtIndex, string Title, bool IsBook, uint AccentKey, int WidthDeci, int HeightDeci);

    private static readonly ConditionalWeakTable<TextEngine, ConcurrentDictionary<LayoutCacheKey, TextLayout>> s_layoutCaches = new();
    private static readonly ConditionalWeakTable<TextEngine, ConcurrentDictionary<CoverListCacheKey, DisplayList>> s_coverListCaches = new();

    private static IReadOnlyList<CoverFlowItem>? s_defaultAlbums;
    private static IReadOnlyList<CoverFlowItem>? s_defaultBooks;

    /// <summary>The official twelve ArcGallery albums.</summary>
    public static IReadOnlyList<CoverFlowItem> DefaultAlbums => s_defaultAlbums ??= BuildAlbums();

    /// <summary>The official eight ArcGallery books (palette offset +3, matching <c>PhotosDemoData.Books</c>).</summary>
    public static IReadOnlyList<CoverFlowItem> DefaultBooks => s_defaultBooks ??= BuildBooks();

    private static IReadOnlyList<CoverFlowItem> BuildAlbums()
    {
        var list = new CoverFlowItem[s_albums.Length];
        for (int i = 0; i < s_albums.Length; i++)
        {
            list[i] = new CoverFlowItem
            {
                Title = s_albums[i].Title,
                Subtitle = s_albums[i].Artist,
                PaletteIndex = i,
            };
        }
        return list;
    }

    private static IReadOnlyList<CoverFlowItem> BuildBooks()
    {
        var list = new CoverFlowItem[s_books.Length];
        for (int i = 0; i < s_books.Length; i++)
        {
            list[i] = new CoverFlowItem
            {
                Title = s_books[i].Title,
                Subtitle = s_books[i].Author,
                PaletteIndex = i + 3,
            };
        }
        return list;
    }

    /// <summary>
    /// Paints one cover's face into <paramref name="bounds"/>: uses <see cref="CoverFlowItem.Image"/>
    /// (with UniformToFill center crop), or <see cref="CoverFlowItem.Painter"/>, or the procedural
    /// ArcGallery editorial cover art.
    /// </summary>
    public static void PaintCoverFace(
        DrawingContext dc,
        Rect bounds,
        CoverFlowItem item,
        int index,
        bool isBook,
        TextEngine textEngine)
    {
        if (item.Image is { Width: > 0, Height: > 0 } bmp)
        {
            PaintBitmapUniformToFill(dc, bmp, bounds);
            return;
        }

        if (item.Painter is { } painter)
        {
            painter(dc, bounds, textEngine);
            return;
        }

        int artIndex = item.PaletteIndex ?? index;
        if (bounds.X == 0f && bounds.Y == 0f)
        {
            var list = GetOrBuildEditorialCoverList(bounds.Width, bounds.Height, artIndex, item.Title ?? string.Empty, isBook, item.AccentColor, textEngine);
            dc.DrawDisplayList(list);
            return;
        }
        PaintEditorialCover(dc, bounds, artIndex, item.Title, isBook, item.AccentColor, textEngine);
    }

    private static DisplayList GetOrBuildEditorialCoverList(
        float width,
        float height,
        int artIndex,
        string title,
        bool isBook,
        Color? accentOverride,
        TextEngine textEngine)
    {
        var cache = s_coverListCaches.GetOrCreateValue(textEngine);
        uint accentKey = accentOverride is { } ac
            ? ((uint)(byte)Math.Clamp((int)MathF.Round(ac.A * 255f), 0, 255) << 24)
              | ((uint)(byte)Math.Clamp((int)MathF.Round(ac.R * 255f), 0, 255) << 16)
              | ((uint)(byte)Math.Clamp((int)MathF.Round(ac.G * 255f), 0, 255) << 8)
              | (uint)(byte)Math.Clamp((int)MathF.Round(ac.B * 255f), 0, 255)
            : 0u;
        var key = new CoverListCacheKey(
            artIndex,
            title,
            isBook,
            accentKey,
            (int)MathF.Round(width * 10f),
            (int)MathF.Round(height * 10f));
        if (cache.TryGetValue(key, out var existing))
        {
            return existing;
        }
        if (cache.Count >= 128)
        {
            cache.Clear();
        }
        using var rec = new DrawingContext(1024);
        PaintEditorialCover(rec, new Rect(0f, 0f, width, height), artIndex, title, isBook, accentOverride, textEngine);
        var built = rec.Finish();
        cache[key] = built;
        return built;
    }

    /// <summary>
    /// Draws <paramref name="bitmap"/> cropped to fill <paramref name="dest"/> while preserving
    /// aspect ratio (equivalent to Avalonia <c>Stretch.UniformToFill</c>).
    /// </summary>
    public static void PaintBitmapUniformToFill(DrawingContext dc, Bitmap bitmap, Rect dest)
    {
        float bw = bitmap.Width;
        float bh = bitmap.Height;
        if (bw <= 0f || bh <= 0f || dest.Width <= 0f || dest.Height <= 0f)
        {
            return;
        }

        float targetRatio = dest.Width / dest.Height;
        float srcRatio = bw / bh;
        Rect src;
        if (srcRatio > targetRatio)
        {
            float cropW = bh * targetRatio;
            src = new Rect((bw - cropW) * 0.5f, 0f, cropW, bh);
        }
        else
        {
            float cropH = bw / targetRatio;
            src = new Rect(0f, (bh - cropH) * 0.5f, bw, cropH);
        }

        dc.DrawImage(bitmap, src, dest, ImageSampling.Linear, opacity: 1f);
    }

    /// <summary>
    /// Exact 1:1 vector port of <c>PhotosDemoArt.PaintCover</c>: ground fill, one of 6 geometric
    /// patterns, 85%-opaque ground title band at the bottom 26%, and shaped title typography.
    /// </summary>
    public static void PaintEditorialCover(
        DrawingContext dc,
        Rect bounds,
        int artIndex,
        string title,
        bool isBook,
        Color? accentOverride,
        TextEngine textEngine)
    {
        int safeIdx = ((artIndex % s_palettes.Length) + s_palettes.Length) % s_palettes.Length;
        var palette = s_palettes[safeIdx];
        Color ground = palette.Ground;
        Color accent = accentOverride ?? palette.Accent;
        Color ink = palette.Ink;

        float x0 = bounds.X;
        float y0 = bounds.Y;
        float w = bounds.Width;
        float h = bounds.Height;

        dc.FillRect(bounds, ground);

        int pattern = ((artIndex % 6) + 6) % 6;
        switch (pattern)
        {
            case 0:
                for (int r = 6; r >= 1; r--)
                {
                    float rad = w * 0.06f * r;
                    dc.FillCircle(new Point(x0 + w * 0.5f, y0 + h * 0.42f), rad, r % 2 == 0 ? accent : ink);
                }
                break;

            case 1:
                for (int i = 0; i < 9; i++)
                {
                    dc.FillRect(
                        new Rect(x0, y0 + h * (0.10f + i * 0.07f), w, h * 0.035f),
                        i % 2 == 0 ? accent : ink);
                }
                break;

            case 2:
                for (int row = 0; row < 7; row++)
                {
                    for (int col = 0; col < 7; col++)
                    {
                        float r = w * 0.012f * (1 + (row + col) % 4);
                        Color c = (row * col) % 3 == 0 ? accent : ink;
                        dc.FillCircle(
                            new Point(x0 + w * (0.14f + col * 0.12f), y0 + h * (0.10f + row * 0.085f)),
                            r,
                            c);
                    }
                }
                break;

            case 3:
            {
                var stroke = new Stroke(MathF.Max(1.2f, w * 0.02f), StrokeCap.Round, StrokeJoin.Round);
                for (int i = 0; i < 6; i++)
                {
                    var pb = new PathBuilder();
                    float baseY = y0 + h * (0.15f + i * 0.08f);
                    float amp = h * 0.025f;
                    const int steps = 28;
                    for (int s = 0; s <= steps; s++)
                    {
                        float t = (float)s / steps;
                        float px = x0 + t * w;
                        float py = baseY + MathF.Sin(t * MathF.PI * 4f + i) * amp;
                        if (s == 0)
                        {
                            pb.MoveTo(px, py);
                        }
                        else
                        {
                            pb.LineTo(px, py);
                        }
                    }
                    dc.StrokePath(pb.ToPath(), accent, stroke);
                }
                break;
            }

            case 4:
            {
                var pb = new PathBuilder();
                pb.MoveTo(x0 + w * 0.50f, y0 + h * 0.08f);
                pb.LineTo(x0 + w * 0.88f, y0 + h * 0.66f);
                pb.LineTo(x0 + w * 0.12f, y0 + h * 0.66f);
                pb.Close();
                dc.FillPath(pb.ToPath(), accent);
                dc.FillCircle(new Point(x0 + w * 0.50f, y0 + h * 0.48f), w * 0.12f, ink);
                break;
            }

            default:
                dc.FillRect(new Rect(x0 + w * 0.12f, y0 + h * 0.10f, w * 0.50f, h * 0.40f), accent);
                dc.FillRect(new Rect(x0 + w * 0.38f, y0 + h * 0.26f, w * 0.50f, h * 0.40f), ink);
                break;
        }

        // Bottom title band (85% ground, matching PhotosDemoArt)
        dc.FillRect(new Rect(x0, y0 + h * 0.74f, w, h * 0.26f), ArcSpecialParts.WithAlpha(ground, 0.85f));

        if (!string.IsNullOrWhiteSpace(title))
        {
            float fontSize = MathF.Max(8f, w * (isBook ? 0.095f : 0.075f));
            float maxTextWidth = MathF.Max(20f, w * 0.80f);
            var layout = GetOrCreateTitleLayout(textEngine, title, maxTextWidth, fontSize, ink);
            layout.Paint(dc, new Point(x0 + w * 0.10f, y0 + h * (isBook ? 0.765f : 0.795f)));
        }
    }

    private static TextLayout GetOrCreateTitleLayout(
        TextEngine engine,
        string title,
        float maxWidth,
        float fontSize,
        Color color)
    {
        var cache = s_layoutCaches.GetOrCreateValue(engine);
        var key = new LayoutCacheKey(
            title,
            (int)MathF.Round(maxWidth * 10f),
            (int)MathF.Round(fontSize * 10f),
            PackColor(color));

        if (cache.TryGetValue(key, out var existing))
        {
            return existing;
        }

        if (cache.Count > 256)
        {
            cache.Clear();
        }

        var style = new ParagraphStyle
        {
            TextAlign = TextAlign.Left,
            MaxLines = 2,
            Ellipsis = "…",
            TextStyle = new TextStyle
            {
                FontSize = fontSize,
                FontWeight = FontWeight.Medium,
                Color = color,
            },
        };

        var layout = engine.CreateLayout(title, style, maxWidth);
        cache[key] = layout;
        return layout;
    }

    private static uint PackColor(Color c)
    {
        uint r = (uint)Math.Clamp((int)MathF.Round(c.R * 255f), 0, 255);
        uint g = (uint)Math.Clamp((int)MathF.Round(c.G * 255f), 0, 255);
        uint b = (uint)Math.Clamp((int)MathF.Round(c.B * 255f), 0, 255);
        uint a = (uint)Math.Clamp((int)MathF.Round(c.A * 255f), 0, 255);
        return (a << 24) | (r << 16) | (g << 8) | b;
    }

    private static Color Rgb(byte r, byte g, byte b) => new(r / 255f, g / 255f, b / 255f, 1f);
}
