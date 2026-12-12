using System;
using System.Collections.Generic;
using System.Numerics;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Graphics.Text;
using AwAUI.Text;

namespace AwA.Arc.Special;

/// <summary>
/// Built-in sample links for <see cref="LinkUnfurl"/> demos matching official <c>TKCode.Arc.LinkUnfurlSamples</c>:
/// three fictional sites (Ridgeway, Panfold, Longwave) with code-drawn vector favicons and 1.91:1 share artwork.
/// </summary>
public static class LinkUnfurlSamples
{
    private static IReadOnlyList<LinkUnfurlPreview>? s_previews;

    /// <summary>The composer's accessible name and placeholder in official demos.</summary>
    public const string Channel = "Message #trail-club";

    /// <summary>The demos' starting message (with trailing space so a pasted link reads naturally after it).</summary>
    public const string Message = "Saturday's route is settled, details below ";

    /// <summary>A plain address with no sample behind it: unfurls into a text-only card built from the address.</summary>
    public const string PlainAddress = "https://example.org/packing-list";

    /// <summary>Trail guide sample: two-line description and mountain lakes artwork.</summary>
    public static LinkUnfurlPreview Trail => Previews[0];

    /// <summary>Recipe sample: one-line description and noodle bowl artwork.</summary>
    public static LinkUnfurlPreview Recipe => Previews[1];

    /// <summary>Podcast episode sample: short description and violet waveform artwork.</summary>
    public static LinkUnfurlPreview Episode => Previews[2];

    /// <summary>All three official samples in demo button order.</summary>
    public static IReadOnlyList<LinkUnfurlPreview> Previews => s_previews ??= Create();

    private static IReadOnlyList<LinkUnfurlPreview> Create() =>
    [
        new LinkUnfurlPreview(
            "https://www.ridgeway.trails/routes/48213907",
            "Ridgeway",
            "Seven lakes loop above the timber line",
            "Day hike of 14 km with 900 m of climbing. Best from July, once the upper passes lose their snow.",
            ArtKind: 0)
        {
            ImageAlt = "Two blue lakes under jagged peaks at first light",
            ArtworkPainter = LinkUnfurlArt.PaintLakes,
            FaviconPainter = LinkUnfurlArt.PaintPeakIcon,
        },
        new LinkUnfurlPreview(
            "https://panfold.kitchen/r/m82q/miso-butter-noodles",
            "Panfold",
            "Miso butter noodles, one pan",
            "Serves four · vegetarian · ready in twenty minutes",
            ArtKind: 1)
        {
            ImageAlt = "A bowl of noodles with greens seen from above",
            ArtworkPainter = LinkUnfurlArt.PaintBowl,
            FaviconPainter = LinkUnfurlArt.PaintPanIcon,
        },
        new LinkUnfurlPreview(
            "https://play.longwave.fm/ep/Zr4Kq8LmT2wVa9NcB1yXpE",
            "Longwave",
            "Maps that lied",
            "Episode 41 · 48 min · the history of phantom islands",
            ArtKind: 2)
        {
            ImageAlt = "A violet sound wave over a faded chart grid",
            ArtworkPainter = LinkUnfurlArt.PaintWaveform,
            FaviconPainter = LinkUnfurlArt.PaintRadioIcon,
        },
    ];
}

/// <summary>
/// Procedural vector artwork, favicons, and crisp Lucide glyphs matching official <c>TKCode.Arc.LinkUnfurlArt</c>.
/// Cached static <see cref="VectorPath"/> instances ensure zero per-frame allocations during animations.
/// </summary>
internal static class LinkUnfurlArt
{
    public const float ArtWidth = 382f;
    public const float ArtHeight = 200f;

    private static readonly string[] s_monogramFonts = ["Geist", "Inter", "SF Pro Text", "Segoe UI", "system-ui", "sans-serif"];

    // Cached static paths for Lakes
    private static readonly VectorPath s_lakesFarPeaks = BuildPoly(
        (0, 120), (0, 70), (46, 34), (80, 62), (128, 18), (170, 58), (214, 30), (262, 66), (308, 24), (354, 56), (382, 44), (382, 120));
    private static readonly VectorPath s_lakesSnowCaps = BuildSnowCaps();
    private static readonly VectorPath s_lakesNearRidge = BuildPoly(
        (0, 132), (0, 96), (60, 70), (110, 92), (170, 64), (236, 96), (300, 72), (382, 98), (382, 132));
    private static readonly VectorPath s_lakesShore = BuildPoly(
        (0, 200), (0, 176), (40, 160), (90, 184), (150, 170), (210, 190), (280, 176), (340, 192), (382, 180), (382, 200));
    private static readonly VectorPath s_lakesPines = BuildPines();

    // Cached static paths for Bowl
    private static readonly VectorPath s_bowlNoodles = BuildNoodles();
    private static readonly VectorPath s_bowlSticks = BuildSticks();

    // Cached static paths for Waveform
    private static readonly VectorPath s_waveGrid = BuildWaveGrid();
    private static readonly float[] s_waveHeights = BuildWaveHeights();

    // Cached static paths for Favicons (16x16 space)
    private static readonly VectorPath s_peakBody = BuildPoly((1f, 14f), (6.2f, 4.5f), (9f, 9f), (11f, 6.5f), (15f, 14f));
    private static readonly VectorPath s_peakSnow = BuildPoly((6.2f, 4.5f), (4.9f, 6.9f), (6.4f, 6.3f), (7.4f, 6.8f));

    // Cached static paths for Lucide icons (24x24 space)
    private static readonly VectorPath s_globePath = BuildGlobePath();
    private static readonly VectorPath s_chevronUpPath = BuildOpenPoly((18f, 15f), (12f, 9f), (6f, 15f));
    private static readonly VectorPath s_xPath = BuildXPath();
    private static readonly VectorPath s_arrowUpPath = BuildArrowUpPath();
    private static readonly VectorPath s_checkPath = BuildOpenPoly((20f, 6f), (9f, 17f), (4f, 12f));

    // Cached gradients (in 382x200 art space)
    private static readonly Paint s_lakesSkyPaint = new(new LinearGradientBrush(
        new Point(191f, 0f), new Point(191f, 120f),
        [
            new GradientStop(0f, Hex(0x9E, 0xC3, 0xE6)),
            new GradientStop(0.6f, Hex(0xF3, 0xD9, 0xC4)),
            new GradientStop(1f, Hex(0xF7, 0xE9, 0xDA)),
        ]));
    private static readonly Paint s_lakesWaterPaint = new(new LinearGradientBrush(
        new Point(191f, 120f), new Point(191f, 200f),
        [
            new GradientStop(0f, Hex(0x2E, 0x6F, 0xA8)),
            new GradientStop(1f, Hex(0x16, 0x3C, 0x63)),
        ]));
    private static readonly Paint s_bowlTablePaint = new(new LinearGradientBrush(
        new Point(191f, 0f), new Point(191f, 200f),
        [
            new GradientStop(0f, Hex(0xE9, 0xC9, 0xA0)),
            new GradientStop(1f, Hex(0xD9, 0xAE, 0x7E)),
        ]));
    private static readonly Paint s_waveBgPaint = new(new LinearGradientBrush(
        new Point(0f, 0f), new Point(ArtWidth, ArtHeight),
        [
            new GradientStop(0f, Hex(0x1E, 0x14, 0x42)),
            new GradientStop(0.6f, Hex(0x3A, 0x24, 0x79)),
            new GradientStop(1f, Hex(0x6A, 0x44, 0xB8)),
        ]));

    private static Color Hex(byte r, byte g, byte b, byte a = 255) => Color.FromRgba(r, g, b, a);

    public static void PaintArtworkByKind(DrawingContext dc, Rect dest, int artKind)
    {
        switch (artKind)
        {
            case 1:
                PaintBowl(dc, dest);
                break;
            case 2:
                PaintWaveform(dc, dest);
                break;
            default:
                PaintLakes(dc, dest);
                break;
        }
    }

    public static void PaintLakes(DrawingContext dc, Rect dest)
    {
        if (dest.Width <= 0f || dest.Height <= 0f) return;
        dc.Save();
        dc.Translate(dest.X, dest.Y);
        dc.Transform(Matrix3x2.CreateScale(dest.Width / ArtWidth, dest.Height / ArtHeight));

        dc.FillRect(new Rect(0f, 0f, ArtWidth, 120f), s_lakesSkyPaint);
        dc.FillPath(s_lakesFarPeaks, Hex(0x7C, 0x8D, 0xA6));
        dc.FillPath(s_lakesSnowCaps, Color.White);
        dc.FillPath(s_lakesNearRidge, Hex(0x4E, 0x60, 0x79));
        dc.FillRect(new Rect(0f, 120f, ArtWidth, ArtHeight - 120f), s_lakesWaterPaint);
        dc.FillEllipse(new Rect(120f - 80f, 150f - 14f, 160f, 28f), Hex(0x3E, 0x86, 0xC4));
        dc.FillEllipse(new Rect(290f - 64f, 168f - 10f, 128f, 20f), Hex(0x3E, 0x86, 0xC4));
        dc.FillPath(s_lakesShore, Hex(0x2F, 0x4A, 0x35));
        dc.FillPath(s_lakesPines, Hex(0x22, 0x38, 0x2A));

        dc.Restore();
    }

    public static void PaintBowl(DrawingContext dc, Rect dest)
    {
        if (dest.Width <= 0f || dest.Height <= 0f) return;
        dc.Save();
        dc.Translate(dest.X, dest.Y);
        dc.Transform(Matrix3x2.CreateScale(dest.Width / ArtWidth, dest.Height / ArtHeight));

        dc.FillRect(new Rect(0f, 0f, ArtWidth, ArtHeight), s_bowlTablePaint);
        dc.FillEllipse(new Rect(191f - 84f, 100f - 84f, 168f, 168f), Hex(0xF7, 0xF1, 0xE8));
        dc.FillEllipse(new Rect(191f - 70f, 100f - 70f, 140f, 140f), Hex(0xC9, 0x85, 0x3E));
        dc.StrokePath(s_bowlNoodles, Hex(0xF2, 0xD3, 0x8C), new Stroke(3f, StrokeCap.Round, StrokeJoin.Round));
        dc.FillEllipse(new Rect(222f - 18f, 82f - 14f, 36f, 28f), Color.White);
        dc.FillEllipse(new Rect(224f - 9f, 82f - 8f, 18f, 16f), Hex(0xF5, 0xB3, 0x35));

        Color green = Hex(0x4E, 0x9A, 0x47);
        dc.FillEllipse(new Rect(160f - 9f, 120f - 5f, 18f, 10f), green);
        dc.FillEllipse(new Rect(176f - 9f, 132f - 5f, 18f, 10f), green);
        dc.FillEllipse(new Rect(200f - 9f, 128f - 5f, 18f, 10f), green);
        dc.FillEllipse(new Rect(150f - 9f, 98f - 5f, 18f, 10f), green);

        dc.StrokePath(s_bowlSticks, Hex(0x5B, 0x3A, 0x22), new Stroke(4f, StrokeCap.Round, StrokeJoin.Round));

        dc.Restore();
    }

    public static void PaintWaveform(DrawingContext dc, Rect dest)
    {
        if (dest.Width <= 0f || dest.Height <= 0f) return;
        dc.Save();
        dc.Translate(dest.X, dest.Y);
        dc.Transform(Matrix3x2.CreateScale(dest.Width / ArtWidth, dest.Height / ArtHeight));

        dc.FillRect(new Rect(0f, 0f, ArtWidth, ArtHeight), s_waveBgPaint);
        dc.StrokePath(s_waveGrid, Hex(255, 255, 255, 36), new Stroke(1f));

        Color barColor = Hex(0xE6, 0xD8, 0xFF);
        for (int i = 0; i < s_waveHeights.Length; i++)
        {
            float h = s_waveHeights[i];
            dc.FillRoundRect(new RoundRect(new Rect(24f + i * 10f, 100f - h * 0.5f, 5f, h), 2.5f), barColor);
        }

        ArcSpecialParts.StrokeCircle(dc, 300f, 52f, 16f, Hex(0xFF, 0xC8, 0x61), new Stroke(2f));

        dc.Restore();
    }

    public static void PaintPeakIcon(DrawingContext dc, Rect slot)
    {
        dc.Save();
        dc.Translate(slot.X, slot.Y);
        dc.Transform(Matrix3x2.CreateScale(slot.Width / 16f, slot.Height / 16f));
        dc.FillPath(s_peakBody, Hex(0x2F, 0x8F, 0x5B));
        dc.FillPath(s_peakSnow, Color.White);
        dc.Restore();
    }

    public static void PaintPanIcon(DrawingContext dc, Rect slot)
    {
        dc.Save();
        dc.Translate(slot.X, slot.Y);
        dc.Transform(Matrix3x2.CreateScale(slot.Width / 16f, slot.Height / 16f));
        dc.FillRoundRect(new RoundRect(new Rect(1.5f, 7f, 9.5f, 5f), 2.4f), Hex(0xF0, 0x7A, 0x2E));
        dc.FillRoundRect(new RoundRect(new Rect(10.5f, 8.2f, 4.5f, 1.8f), 0.9f), Hex(0x7A, 0x4A, 0x2A));
        dc.FillRoundRect(new RoundRect(new Rect(3f, 5f, 6.5f, 1.6f), 0.8f), Hex(0xFF, 0xD3, 0xA8));
        dc.Restore();
    }

    public static void PaintRadioIcon(DrawingContext dc, Rect slot)
    {
        dc.Save();
        dc.Translate(slot.X, slot.Y);
        dc.Transform(Matrix3x2.CreateScale(slot.Width / 16f, slot.Height / 16f));
        dc.FillRoundRect(new RoundRect(new Rect(0.5f, 0.5f, 15f, 15f), 4f), Hex(0x5B, 0x3C, 0xC4));
        dc.FillRoundRect(new RoundRect(new Rect(4f, 6f, 1.8f, 4f), 0.9f), Color.White);
        dc.FillRoundRect(new RoundRect(new Rect(7.1f, 3.5f, 1.8f, 9f), 0.9f), Color.White);
        dc.FillRoundRect(new RoundRect(new Rect(10.2f, 5f, 1.8f, 6f), 0.9f), Color.White);
        dc.Restore();
    }

    /// <summary>Draws a square favicon (bitmap, procedural vector painter, or rounded monogram square).</summary>
    public static void PaintFavicon(
        DrawingContext dc,
        Rect slot,
        LinkUnfurlPreview preview,
        TextEngine engine,
        Color ink,
        Color paper)
    {
        if (slot.Width <= 0f || slot.Height <= 0f) return;
        float radius = 4f * slot.Width / 16f;
        var rr = new RoundRect(slot, radius);

        if (preview.Favicon is { } bmp)
        {
            dc.Save();
            dc.ClipRoundRect(rr);
            dc.DrawImage(bmp, new Rect(0f, 0f, bmp.Width, bmp.Height), slot);
            dc.Restore();
            return;
        }

        if (preview.FaviconPainter is { } painter)
        {
            dc.Save();
            dc.ClipRoundRect(rr);
            painter(dc, slot);
            dc.Restore();
            return;
        }

        // Monogram square (surface-colored initial on foreground-colored rounded square)
        dc.FillRoundRect(rr, ink);
        float fontSize = MathF.Max(6f, 10f * slot.Width / 16f);
        var style = new ParagraphStyle
        {
            TextAlign = TextAlign.Left,
            MaxLines = 1,
            TextStyle = new TextStyle
            {
                FontFamilies = s_monogramFonts,
                FontSize = fontSize,
                FontWeight = FontWeight.Medium,
                Color = paper,
            },
        };
        var layout = engine.CreateLayout(preview.Monogram, style, float.PositiveInfinity);
        float lx = slot.X + (slot.Width - layout.Width) * 0.5f;
        float ly = slot.Y + (slot.Height - layout.Height) * 0.5f;
        layout.Paint(dc, new Point(lx, ly), new Paint(paper));
    }

    public static void PaintGlobe(DrawingContext dc, Rect slot, float size, Color color)
    {
        float originX = slot.X + (slot.Width - size) * 0.5f;
        float originY = slot.Y + (slot.Height - size) * 0.5f;
        float scale = size / 24f;
        dc.Save();
        dc.Translate(originX, originY);
        dc.Transform(Matrix3x2.CreateScale(scale, scale));
        dc.StrokePath(s_globePath, color, new Stroke(1.4f * 24f / size, StrokeCap.Round, StrokeJoin.Round));
        dc.Restore();
    }

    public static void PaintChevronUp(DrawingContext dc, Rect slot, float size, Color color)
    {
        PaintIcon24(dc, slot, size, s_chevronUpPath, color, 1.75f);
    }

    public static void PaintX(DrawingContext dc, Rect slot, float size, Color color)
    {
        PaintIcon24(dc, slot, size, s_xPath, color, 1.75f);
    }

    public static void PaintArrowUp(DrawingContext dc, Rect slot, float size, Color color)
    {
        PaintIcon24(dc, slot, size, s_arrowUpPath, color, 1.75f);
    }

    public static void PaintCheck(DrawingContext dc, Rect slot, float size, Color color)
    {
        PaintIcon24(dc, slot, size, s_checkPath, color, 1.75f);
    }

    public static void PaintSpinner(DrawingContext dc, Rect slot, float size, float angleRad, Color color)
    {
        float cx = slot.X + slot.Width * 0.5f;
        float cy = slot.Y + slot.Height * 0.5f;
        float r = size * 0.42f;
        var track = ArcSpecialParts.WithAlpha(color, color.A * 0.25f);
        ArcSpecialParts.StrokeCircle(dc, cx, cy, r, track, new Stroke(1.8f));
        var arc = ArcSpecialParts.BuildArcPath(cx, cy, r, angleRad, Math.PI * 1.35, 24);
        dc.StrokePath(arc, color, new Stroke(1.8f, StrokeCap.Round, StrokeJoin.Round));
    }

    private static void PaintIcon24(DrawingContext dc, Rect slot, float size, VectorPath path, Color color, float strokeWidth)
    {
        float originX = slot.X + (slot.Width - size) * 0.5f;
        float originY = slot.Y + (slot.Height - size) * 0.5f;
        float scale = size / 24f;
        dc.Save();
        dc.Translate(originX, originY);
        dc.Transform(Matrix3x2.CreateScale(scale, scale));
        dc.StrokePath(path, color, new Stroke(strokeWidth * 24f / size, StrokeCap.Round, StrokeJoin.Round));
        dc.Restore();
    }

    private static VectorPath BuildPoly(params (float X, float Y)[] pts)
    {
        var pb = new PathBuilder();
        for (int i = 0; i < pts.Length; i++)
        {
            if (i == 0) pb.MoveTo(pts[i].X, pts[i].Y);
            else pb.LineTo(pts[i].X, pts[i].Y);
        }
        pb.Close();
        return pb.ToPath();
    }

    private static VectorPath BuildOpenPoly(params (float X, float Y)[] pts)
    {
        var pb = new PathBuilder();
        for (int i = 0; i < pts.Length; i++)
        {
            if (i == 0) pb.MoveTo(pts[i].X, pts[i].Y);
            else pb.LineTo(pts[i].X, pts[i].Y);
        }
        return pb.ToPath();
    }

    private static VectorPath BuildSnowCaps()
    {
        var pb = new PathBuilder();
        pb.MoveTo(128f, 18f).LineTo(112f, 34f).LineTo(122f, 32f).LineTo(130f, 38f).LineTo(140f, 30f).Close();
        pb.MoveTo(308f, 24f).LineTo(292f, 40f).LineTo(304f, 38f).LineTo(312f, 44f).LineTo(322f, 36f).Close();
        pb.MoveTo(46f, 34f).LineTo(36f, 42f).LineTo(48f, 42f).Close();
        return pb.ToPath();
    }

    private static VectorPath BuildPines()
    {
        var pb = new PathBuilder();
        float[] xs = [18f, 34f, 60f, 324f, 348f, 366f];
        for (int i = 0; i < xs.Length; i++)
        {
            float x = xs[i];
            pb.MoveTo(x, 150f).LineTo(x - 7f, 176f).LineTo(x + 7f, 176f).Close();
        }
        return pb.ToPath();
    }

    private static VectorPath BuildNoodles()
    {
        var pb = new PathBuilder();
        for (int i = 0; i < 7; i++)
        {
            pb.MoveTo(140f + i * 6f, 70f + i * 9f);
            pb.QuadTo(new Point(190f, 50f + i * 12f), new Point(244f - i * 4f, 78f + i * 8f));
        }
        return pb.ToPath();
    }

    private static VectorPath BuildSticks()
    {
        var pb = new PathBuilder();
        pb.MoveTo(300f, 20f).LineTo(352f, 186f);
        pb.MoveTo(316f, 16f).LineTo(366f, 180f);
        return pb.ToPath();
    }

    private static VectorPath BuildWaveGrid()
    {
        var pb = new PathBuilder();
        for (float x = 0f; x <= ArtWidth; x += 32f)
        {
            pb.MoveTo(x, 0f).LineTo(x, ArtHeight);
        }
        for (float y = 0f; y <= ArtHeight; y += 32f)
        {
            pb.MoveTo(0f, y).LineTo(ArtWidth, y);
        }
        return pb.ToPath();
    }

    private static float[] BuildWaveHeights()
    {
        var hs = new float[34];
        for (int i = 0; i < 34; i++)
        {
            hs[i] = (float)(10.0 + 70.0 * Math.Abs(Math.Sin(i * 0.55) * Math.Cos(i * 0.21)));
        }
        return hs;
    }

    private static VectorPath BuildGlobePath()
    {
        var pb = new PathBuilder();
        pb.AddCircle(new Point(12f, 12f), 10f);
        pb.AddEllipse(new Rect(7.8f, 2f, 8.4f, 20f));
        pb.MoveTo(2f, 12f).LineTo(22f, 12f);
        return pb.ToPath();
    }

    private static VectorPath BuildXPath()
    {
        var pb = new PathBuilder();
        pb.MoveTo(18f, 6f).LineTo(6f, 18f);
        pb.MoveTo(6f, 6f).LineTo(18f, 18f);
        return pb.ToPath();
    }

    private static VectorPath BuildArrowUpPath()
    {
        var pb = new PathBuilder();
        pb.MoveTo(5f, 12f).LineTo(12f, 5f).LineTo(19f, 12f);
        pb.MoveTo(12f, 19f).LineTo(12f, 5f);
        return pb.ToPath();
    }
}
