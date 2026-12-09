using System;
using System.Collections.Generic;
using AwAUI;
using AwAUI.Graphics;

namespace AwA.Arc.Special;

/// <summary>
/// Studio product sample data for <see cref="ProductGallery"/>, matching official ArcGallery
/// <c>PhotosDemoData</c> (speckled stoneware mug across 5 views and 3 glazes: Oat, Tide, Terracotta).
/// </summary>
public static class ProductGallerySamples
{
    private static readonly string[] s_mugViews =
    [
        "Front, handle on the right",
        "Handle side, with the maker's mark",
        "From above, filled",
        "Close-up of the speckled glaze",
        "On the table, steaming",
    ];

    private static readonly string[] s_mugTitles =
    [
        "Front profile",
        "Maker's mark",
        "Top view",
        "Glaze detail",
        "On the table",
    ];

    private static readonly string[] s_viewIds =
    [
        "front",
        "handle",
        "top",
        "glaze",
        "table",
    ];

    private static IReadOnlyList<ProductGalleryImage>? s_oatMug;
    private static IReadOnlyList<ProductGalleryImage>? s_tideMug;
    private static IReadOnlyList<ProductGalleryImage>? s_terracottaMug;

    /// <summary>Number of official mug views (5).</summary>
    public const int MugViewCount = 5;

    /// <summary>Number of official glazes (3: Oat, Tide, Terracotta).</summary>
    public const int GlazeCount = 3;

    /// <summary>Returns the official glaze name ("Oat", "Tide", or "Terracotta").</summary>
    public static string GlazeName(int glaze) => ProductGalleryArt.GlazeName(glaze);

    /// <summary>The five views of the speckled stoneware mug in Oat glaze.</summary>
    public static IReadOnlyList<ProductGalleryImage> OatMug => s_oatMug ??= BuildMug(0);

    /// <summary>The five views of the speckled stoneware mug in Tide glaze.</summary>
    public static IReadOnlyList<ProductGalleryImage> TideMug => s_tideMug ??= BuildMug(1);

    /// <summary>The five views of the speckled stoneware mug in Terracotta glaze.</summary>
    public static IReadOnlyList<ProductGalleryImage> TerracottaMug => s_terracottaMug ??= BuildMug(2);

    /// <summary>Returns the five views of the speckled stoneware mug in the requested glaze (0 = Oat, 1 = Tide, 2 = Terracotta).</summary>
    public static IReadOnlyList<ProductGalleryImage> Mug(int glaze) => (((glaze % GlazeCount) + GlazeCount) % GlazeCount) switch
    {
        1 => TideMug,
        2 => TerracottaMug,
        _ => OatMug,
    };

    private static IReadOnlyList<ProductGalleryImage> BuildMug(int glaze)
    {
        string glazeName = GlazeName(glaze);
        var list = new ProductGalleryImage[MugViewCount];
        for (int view = 0; view < MugViewCount; view++)
        {
            list[view] = new ProductGalleryImage
            {
                Id = $"{glazeName.ToLowerInvariant()}-{s_viewIds[view]}",
                Title = s_mugTitles[view],
                Description = $"{glazeName} glaze. {s_mugViews[view]}",
                ViewIndex = view,
                GlazeIndex = glaze,
            };
        }
        return list;
    }
}

/// <summary>
/// Studio-lit procedural product angle renderer and bitmap stretch fitter for <see cref="ProductGallery"/>,
/// ported 1:1 from official ArcGallery <c>PhotosDemoArt.PaintMug</c> as resolution-independent vector graphics
/// so both 2x Retina rendering and 2.5× hover magnification remain razor sharp.
/// </summary>
internal static class ProductGalleryArt
{
    private readonly record struct GlazePalette(Color Light, Color Dark, string Name);

    private static readonly GlazePalette[] s_glazes =
    [
        new(Rgb(0xE8, 0xDC, 0xC8), Rgb(0xB8, 0xA4, 0x86), "Oat"),
        new(Rgb(0x7F, 0xA3, 0xB8), Rgb(0x4B, 0x6E, 0x85), "Tide"),
        new(Rgb(0xC7, 0x73, 0x5A), Rgb(0x8E, 0x46, 0x34), "Terracotta"),
    ];

    private static readonly Color s_studioTop = Rgb(0xF4, 0xF1, 0xEC);
    private static readonly Color s_studioBottom = Rgb(0xE4, 0xDE, 0xD5);
    private static readonly Color s_coffee = Rgb(0x5A, 0x3B, 0x24);
    private static readonly Color s_crema = new(0xC8 / 255f, 0x9B / 255f, 0x6C / 255f, 0.70f);
    private static readonly Color s_tableTop = Rgb(0xC9, 0xA2, 0x7C);
    private static readonly Color s_tableBottom = Rgb(0x9C, 0x75, 0x52);
    private static readonly Color s_shadow = new(60f / 255f, 40f / 255f, 20f / 255f, 40f / 255f);

    public static string GlazeName(int glaze)
        => s_glazes[((glaze % s_glazes.Length) + s_glazes.Length) % s_glazes.Length].Name;

    /// <summary>
    /// Paints a <see cref="ProductGalleryImage"/> into <paramref name="bounds"/> respecting
    /// <see cref="ProductGalleryImage.Thumbnail"/> / <see cref="ProductGalleryImage.Source"/>,
    /// custom painters, or the studio-lit speckled stoneware mug views.
    /// </summary>
    public static void PaintImage(
        DrawingContext dc,
        Rect bounds,
        ProductGalleryImage image,
        int fallbackIndex,
        ProductGalleryStretch stretch,
        bool isThumbnail)
    {
        if (bounds.Width <= 0f || bounds.Height <= 0f)
        {
            return;
        }

        var effectiveStretch = isThumbnail ? ProductGalleryStretch.UniformToFill : stretch;

        if (isThumbnail)
        {
            if (image.Thumbnail is { Width: > 0, Height: > 0 } thumbBmp)
            {
                DrawBitmap(dc, thumbBmp, bounds, effectiveStretch);
                return;
            }
            if (image.ThumbnailPainter is { } thumbPainter)
            {
                thumbPainter(dc, bounds);
                return;
            }
        }

        if (image.Source is { Width: > 0, Height: > 0 } srcBmp)
        {
            DrawBitmap(dc, srcBmp, bounds, effectiveStretch);
            return;
        }

        if (image.Painter is { } painter)
        {
            painter(dc, bounds);
            return;
        }

        // Procedural studio product photography (1:1 aspect ratio natural frame, fitted via stretch).
        var (_, fitted) = ProductGalleryStageMath.ComputeFitRects(new Size(900f, 900f), bounds, effectiveStretch);
        int view = image.ViewIndex ?? (((fallbackIndex % ProductGallerySamples.MugViewCount) + ProductGallerySamples.MugViewCount) % ProductGallerySamples.MugViewCount);
        int glazeIdx = image.GlazeIndex ?? 0;

        Color light;
        Color dark;
        if (image.AccentColor is { } accent && !image.GlazeIndex.HasValue)
        {
            light = ArcSpecialParts.LerpColor(accent, Color.White, 0.28f);
            dark = ArcSpecialParts.LerpColor(accent, new Color(0.14f, 0.12f, 0.10f, 1f), 0.34f);
        }
        else
        {
            var palette = s_glazes[((glazeIdx % s_glazes.Length) + s_glazes.Length) % s_glazes.Length];
            light = palette.Light;
            dark = palette.Dark;
        }

        dc.Save();
        dc.ClipRect(bounds);
        PaintMug(dc, fitted, view, glazeIdx, light, dark);
        dc.Restore();
    }

    private static void DrawBitmap(DrawingContext dc, Bitmap bitmap, Rect bounds, ProductGalleryStretch stretch)
    {
        var (src, dest) = ProductGalleryStageMath.ComputeFitRects(new Size(bitmap.Width, bitmap.Height), bounds, stretch);
        dc.Save();
        dc.ClipRect(bounds);
        dc.DrawImage(bitmap, src, dest, ImageSampling.Linear, opacity: 1f);
        dc.Restore();
    }

    /// <summary>Deterministic noise matching <c>PhotosDemoArt.Noise</c>.</summary>
    private static double Noise(int seed, int i)
    {
        double x = Math.Sin(seed * 12.9898 + i * 78.233) * 43758.5453;
        return x - Math.Floor(x);
    }

    /// <summary>
    /// Exact vector port of <c>PhotosDemoArt.PaintMug</c>: 5 studio views of a speckled stoneware mug
    /// with cylindrical glaze lighting, stoneware rim, coffee/crema, maker's mark, glaze macro speckles + drip,
    /// and tabletop steam wisps.
    /// </summary>
    internal static void PaintMug(DrawingContext dc, Rect bounds, int view, int glazeSeed, Color light, Color dark)
    {
        float x0 = bounds.X;
        float y0 = bounds.Y;
        float w = bounds.Width;
        float h = bounds.Height;
        float pxScale = w / 900f;

        // Warm alabaster studio cyclorama backdrop
        dc.FillRect(bounds, MakeVerticalBrush(bounds, s_studioTop, s_studioBottom));

        var rimStroke = new Stroke(MathF.Max(0.75f, 6f * pxScale), StrokeCap.Round, StrokeJoin.Round);
        int safeView = ((view % 5) + 5) % 5;

        switch (safeView)
        {
            case 0:
            case 1:
            {
                var body = new Rect(x0 + w * 0.30f, y0 + h * 0.28f, w * 0.40f, h * 0.46f);

                // Soft studio contact shadow
                FillEllipseCenter(dc, x0 + w * 0.50f, body.Bottom + 6f * pxScale, w * 0.26f, h * 0.035f, s_shadow);

                // Ceramic handle (right on front view, left on handle/mark view)
                float handleX = safeView == 0 ? body.Right : body.Left;
                StrokeEllipseCenter(
                    dc,
                    handleX,
                    body.Center.Y,
                    w * 0.08f,
                    h * 0.11f,
                    dark,
                    new Stroke(MathF.Max(1.2f, w * 0.035f), StrokeCap.Round, StrokeJoin.Round));

                // Mug cylinder body with horizontal cylindrical glaze lighting
                var bodyGlaze = MakeCylindricalGlazeBrush(body.Left, body.Right, light, dark);
                dc.FillRoundRect(new RoundRect(body, w * 0.03f), bodyGlaze);

                // Subtle stoneware speckle texture on the mug body
                PaintBodySpeckles(dc, body, glazeSeed + safeView * 13, dark, pxScale);

                // Top ceramic rim + filled coffee
                FillEllipseCenter(dc, body.Center.X, body.Top, body.Width * 0.5f, h * 0.035f, light);
                StrokeEllipseCenter(dc, body.Center.X, body.Top, body.Width * 0.5f, h * 0.035f, dark, rimStroke);
                float coffeeRx = MathF.Max(1f, body.Width * 0.5f - 12f * pxScale);
                FillEllipseCenter(dc, body.Center.X, body.Top + 4f * pxScale, coffeeRx, h * 0.022f, s_coffee);

                if (safeView == 1)
                {
                    // Stamped potter's maker's mark near the foot
                    StrokeEllipseCenter(
                        dc,
                        body.Center.X,
                        body.Bottom - h * 0.07f,
                        w * 0.03f,
                        w * 0.03f,
                        dark,
                        new Stroke(MathF.Max(0.75f, 3f * pxScale)));
                }
                break;
            }

            case 2:
            {
                // From above, filled with coffee and crema
                float cx = x0 + w * 0.50f;
                float cy = y0 + h * 0.50f;
                FillEllipseCenter(dc, cx + 10f * pxScale, cy + 14f * pxScale, w * 0.27f, w * 0.27f, s_shadow);
                StrokeEllipseCenter(
                    dc,
                    cx + w * 0.28f,
                    cy,
                    w * 0.07f,
                    w * 0.04f,
                    dark,
                    new Stroke(MathF.Max(1.2f, w * 0.035f), StrokeCap.Round, StrokeJoin.Round));

                float outerR = w * 0.26f;
                var outerGlaze = MakeCylindricalGlazeBrush(cx - outerR, cx + outerR, light, dark);
                dc.FillEllipse(new Rect(cx - outerR, cy - outerR, outerR * 2f, outerR * 2f), outerGlaze);
                StrokeEllipseCenter(dc, cx, cy, outerR, outerR, dark, rimStroke);

                float coffeeR = w * 0.22f;
                FillEllipseCenter(dc, cx, cy, coffeeR, coffeeR, s_coffee);
                FillEllipseCenter(dc, cx - w * 0.04f, cy - w * 0.03f, w * 0.08f, w * 0.05f, s_crema);
                break;
            }

            case 3:
            {
                // Close-up macro of the speckled stoneware glaze & organic drip line
                dc.FillRect(bounds, MakeCylindricalGlazeBrush(x0, x0 + w, light, dark));

                var speckColor = ArcSpecialParts.WithAlpha(dark, 0.70f);
                for (int i = 0; i < 260; i++)
                {
                    float r = MathF.Max(0.45f, (float)(1.5 + Noise(glazeSeed + 3, i) * 4.0) * pxScale);
                    float sx = x0 + (float)Noise(glazeSeed, i) * w;
                    float sy = y0 + (float)Noise(glazeSeed, i + 999) * h;
                    dc.FillCircle(new Point(sx, sy), r, speckColor);
                }

                // Upper light overglaze drip line
                var pb = new PathBuilder();
                pb.MoveTo(x0, y0 + h * 0.42f);
                const int steps = 36;
                for (int i = 1; i <= steps; i++)
                {
                    double frac = (double)i / steps;
                    float px = x0 + (float)(frac * w);
                    float py = y0 + h * 0.42f + (float)(Math.Abs(Math.Sin(frac * 11.0)) * h * 0.10);
                    pb.LineTo(px, py);
                }
                pb.LineTo(x0 + w, y0);
                pb.LineTo(x0, y0);
                pb.Close();
                dc.FillPath(pb.ToPath(), ArcSpecialParts.WithAlpha(light, 0.85f));
                break;
            }

            default:
            {
                // On the wooden table, steaming
                var tableRect = new Rect(x0, y0 + h * 0.62f, w, h * 0.38f);
                dc.FillRect(tableRect, MakeVerticalBrush(tableRect, s_tableTop, s_tableBottom));

                var body = new Rect(x0 + w * 0.36f, y0 + h * 0.36f, w * 0.30f, h * 0.34f);
                FillEllipseCenter(dc, body.Center.X + 20f * pxScale, body.Bottom + 4f * pxScale, w * 0.22f, h * 0.03f, s_shadow);
                StrokeEllipseCenter(
                    dc,
                    body.Right,
                    body.Center.Y,
                    w * 0.06f,
                    h * 0.08f,
                    dark,
                    new Stroke(MathF.Max(1.0f, w * 0.03f), StrokeCap.Round, StrokeJoin.Round));

                var bodyGlaze = MakeCylindricalGlazeBrush(body.Left, body.Right, light, dark);
                dc.FillRoundRect(new RoundRect(body, w * 0.025f), bodyGlaze);
                PaintBodySpeckles(dc, body, glazeSeed + 51, dark, pxScale * 0.8f);

                FillEllipseCenter(dc, body.Center.X, body.Top, body.Width * 0.5f, h * 0.028f, light);
                StrokeEllipseCenter(dc, body.Center.X, body.Top, body.Width * 0.5f, h * 0.028f, dark, rimStroke);
                float coffeeRx = MathF.Max(1f, body.Width * 0.5f - 9f * pxScale);
                FillEllipseCenter(dc, body.Center.X, body.Top + 3f * pxScale, coffeeRx, h * 0.017f, s_coffee);

                // Three rising S-curve steam wisps
                var steamStroke = new Stroke(MathF.Max(1.0f, 8f * pxScale), StrokeCap.Round, StrokeJoin.Round);
                var steamColor = new Color(1f, 1f, 1f, 0.70f);
                for (int s = 0; s < 3; s++)
                {
                    float sx = body.Center.X + (s - 1) * w * 0.06f;
                    var pb = new PathBuilder();
                    pb.MoveTo(sx, body.Top - h * 0.03f);
                    pb.CubicTo(
                        new Point(sx - 30f * pxScale, body.Top - h * 0.09f),
                        new Point(sx + 30f * pxScale, body.Top - h * 0.14f),
                        new Point(sx, body.Top - h * 0.20f));
                    dc.StrokePath(pb.ToPath(), steamColor, steamStroke);
                }
                break;
            }
        }
    }

    private static void PaintBodySpeckles(DrawingContext dc, Rect body, int seed, Color dark, float pxScale)
    {
        if (body.Width < 36f)
        {
            return;
        }
        var speckColor = ArcSpecialParts.WithAlpha(dark, 0.34f);
        float padX = body.Width * 0.07f;
        float padY = body.Height * 0.09f;
        float innerW = body.Width - padX * 2f;
        float innerH = body.Height - padY * 2f;
        for (int i = 0; i < 42; i++)
        {
            float sx = body.Left + padX + (float)Noise(seed, i) * innerW;
            float sy = body.Top + padY + (float)Noise(seed, i + 313) * innerH;
            float r = MathF.Max(0.45f, (float)(1.0 + Noise(seed + 7, i) * 1.9) * pxScale);
            dc.FillCircle(new Point(sx, sy), r, speckColor);
        }
    }

    private static Paint MakeVerticalBrush(Rect rect, Color top, Color bottom)
        => new(new LinearGradientBrush(
            new Point(rect.Center.X, rect.Top),
            new Point(rect.Center.X, rect.Bottom),
            [
                new GradientStop(0f, top),
                new GradientStop(1f, bottom),
            ]));

    private static Paint MakeCylindricalGlazeBrush(float left, float right, Color light, Color dark)
        => new(new LinearGradientBrush(
            new Point(left, 0f),
            new Point(right, 0f),
            [
                new GradientStop(0f, dark),
                new GradientStop(0.38f, light),
                new GradientStop(0.55f, light),
                new GradientStop(1f, dark),
            ]));

    private static void FillEllipseCenter(DrawingContext dc, float cx, float cy, float rx, float ry, Color color)
    {
        if (rx <= 0.1f || ry <= 0.1f) return;
        dc.FillEllipse(new Rect(cx - rx, cy - ry, rx * 2f, ry * 2f), color);
    }

    private static void StrokeEllipseCenter(DrawingContext dc, float cx, float cy, float rx, float ry, Color color, Stroke stroke)
    {
        if (rx <= 0.1f || ry <= 0.1f) return;
        dc.StrokePath(VectorPath.FromEllipse(new Rect(cx - rx, cy - ry, rx * 2f, ry * 2f)), color, stroke);
    }

    private static Color Rgb(byte r, byte g, byte b) => new(r / 255f, g / 255f, b / 255f, 1f);
}
