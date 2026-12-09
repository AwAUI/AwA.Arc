using System;
using AwAUI;
using AwAUI.Graphics;

namespace AwA.Arc.Special;

/// <summary>
/// Vector painters for <see cref="MorphNav"/> rendered on <see cref="DrawingSurface"/> elements with zero per-frame
/// DOM rebuilds:
/// <list type="bullet">
///   <item>The unified morphing stage surface (interpolated Raised↔Floating shadows, translucent/opaque fill, 1 px inner hairline, and inset face divider hairline).</item>
///   <item>The spring-gliding pill highlight inside <c>MorphNavTrack</c>.</item>
///   <item>The 16:10 feature card picture (user-supplied <see cref="Bitmap"/> with UniformToFill crop, or crisp 1:1 procedural <c>PhotosDemoArt</c> landscapes).</item>
/// </list>
/// </summary>
internal static class MorphNavPainter
{
    private readonly record struct ScenePalette(
        string Name,
        Color SkyTop,
        Color SkyBottom,
        Color Sun,
        Color Far,
        Color Mid,
        Color Near,
        Color Ground,
        bool Water = false,
        bool Stars = false,
        bool Trees = false,
        float SunHeight = 0.32f);

    private static readonly ScenePalette[] s_scenePalettes =
    [
        new("Dawn ridge", Hex(0xF6C9A8), Hex(0xFCE8D2), Hex(0xFFF4E0), Hex(0xC99A9E), Hex(0x8F6E86), Hex(0x4E4560), Hex(0x2F2B3D)),
        new("Harbour dusk", Hex(0x2E3E6E), Hex(0xF09A6B), Hex(0xFFD7A3), Hex(0x5B5A86), Hex(0x3F4470), Hex(0x2A2F52), Hex(0x1E2746), Water: true, SunHeight: 0.52f),
        new("Pine valley", Hex(0xBFE0E4), Hex(0xEEF6EC), Hex(0xFFFFFF), Hex(0x9CC3B6), Hex(0x5E9481), Hex(0x2F6152), Hex(0x1F4237), Trees: true),
        new("Dune noon", Hex(0x7DB8E8), Hex(0xD8ECF7), Hex(0xFFF8E1), Hex(0xE9C48E), Hex(0xD9A066), Hex(0xB97A43), Hex(0x9A5F33), SunHeight: 0.18f),
        new("Night pass", Hex(0x0C1430), Hex(0x26305E), Hex(0xF3F0D8), Hex(0x2C3A6B), Hex(0x1F2A52), Hex(0x141C3B), Hex(0x0B1028), Stars: true, SunHeight: 0.20f),
        new("Meadow", Hex(0x9FD3F0), Hex(0xE6F4F9), Hex(0xFFFDF2), Hex(0xA9C98E), Hex(0x7DB06A), Hex(0x4F8F48), Hex(0x3C7A3A), Trees: true, SunHeight: 0.16f),
        new("Snow peaks", Hex(0xB9CCE6), Hex(0xEEF3FA), Hex(0xFFFFFF), Hex(0xDCE5F0), Hex(0xAFC0D6), Hex(0x7D91AE), Hex(0xE9EEF5)),
        new("Still lake", Hex(0xF2B7A6), Hex(0xF9DCC4), Hex(0xFFF1DD), Hex(0xB98C9A), Hex(0x7F6A86), Hex(0x4D4A6A), Hex(0x3A3B5C), Water: true, SunHeight: 0.46f),
        new("Canyon", Hex(0xF4A261), Hex(0xFBD9A0), Hex(0xFFF0C9), Hex(0xD9774B), Hex(0xB4573A), Hex(0x7F3B2C), Hex(0x5C2A22), SunHeight: 0.22f),
        new("Aurora", Hex(0x06182A), Hex(0x0F3C4C), Hex(0x9EF0C9), Hex(0x173B4F), Hex(0x10293A), Hex(0x0A1C29), Hex(0x071420), Stars: true, SunHeight: 0.12f),
        new("Lagoon", Hex(0x5EC6D9), Hex(0xC9F0EE), Hex(0xFFFBEA), Hex(0x7FCBB7), Hex(0x3FA68F), Hex(0x1F7F6E), Hex(0x2AA3B5), Water: true, SunHeight: 0.14f),
        new("Fog hills", Hex(0xC9CDD3), Hex(0xECEDEF), Hex(0xF7F7F5), Hex(0xB5B9C0), Hex(0x9298A3), Hex(0x6B7280), Hex(0x555B66), SunHeight: 0.40f),
    ];

    /// <summary>
    /// Paints the unified <c>MorphNavStage</c> surface: smooth Raised↔Floating shadow, translucent or opaque fill,
    /// 1 px deflated hairline edge, and optional inset divider hairline under the bar.
    /// </summary>
    public static void PaintSurface(
        DrawingContext dc,
        Rect surfaceRect,
        float radius,
        Color fill,
        Color edgeColor,
        float shadowElevation,
        bool isDark,
        float dividerY = 0f,
        float dividerOpacity = 0f,
        Color dividerColor = default)
    {
        if (surfaceRect.Width <= 0.5f || surfaceRect.Height <= 0.5f)
        {
            return;
        }

        float clampedRadius = MathF.Min(MathF.Max(0f, radius), MathF.Min(surfaceRect.Width, surfaceRect.Height) * 0.5f);
        var shape = new RoundRect(surfaceRect, clampedRadius);

        // Interpolate ShadowRaised (0) <-> ShadowFloating (1)
        float t = Math.Clamp(shadowElevation, 0f, 1f);
        if (isDark)
        {
            float y = Lerp(8f, 22f, t);
            float blur = Lerp(22f, 52f, t);
            float alpha = Lerp(0.24f, 0.38f, t);
            dc.DrawBoxShadow(shape, new BoxShadow(0f, y, blur, 0f, new Color(0f, 0f, 0f, alpha)));
            // Subtle contact shadow
            dc.DrawBoxShadow(shape, new BoxShadow(0f, 1f, 3f, 0f, new Color(0f, 0f, 0f, 0.18f)));
        }
        else
        {
            float y1 = Lerp(6f, 20f, t);
            float blur1 = Lerp(18f, 48f, t);
            float alpha1 = Lerp(0.07f, 0.11f, t);
            dc.DrawBoxShadow(shape, new BoxShadow(0f, y1, blur1, 0f, new Color(0f, 0f, 0f, alpha1)));

            float y2 = Lerp(1f, 3f, t);
            float blur2 = Lerp(3f, 10f, t);
            dc.DrawBoxShadow(shape, new BoxShadow(0f, y2, blur2, 0f, new Color(0f, 0f, 0f, 0.04f)));
        }

        // Surface fill
        dc.FillRoundRect(shape, fill);

        // Inset hairline divider separating the bar from the open face (inset 20 px on both sides)
        float inset = (float)MorphNavTokens.DividerInset;
        if (dividerOpacity > 0.002f && dividerY > 1f && dividerY < surfaceRect.Height - 1f && surfaceRect.Width > 2f * inset)
        {
            var divCol = ArcSpecialParts.WithAlpha(dividerColor, dividerColor.A * Math.Clamp(dividerOpacity, 0f, 1f));
            dc.FillRect(new Rect(surfaceRect.X + inset, surfaceRect.Y + dividerY, surfaceRect.Width - 2f * inset, 1f), divCol);
        }

        // 1 px inner hairline edge (deflated by 0.5 px matching TKCode.Arc MorphNavStage.Render)
        if (edgeColor.A > 0.002f)
        {
            var innerRect = surfaceRect.Inflate(-0.5f);
            if (innerRect.Width > 0f && innerRect.Height > 0f)
            {
                float innerRadius = MathF.Max(0f, clampedRadius - 0.5f);
                dc.StrokeRoundRect(new RoundRect(innerRect, innerRadius), edgeColor, new Stroke(1f));
            }
        }
    }

    /// <summary>Paints the pill-rounded gliding highlight inside <c>MorphNavTrack</c>.</summary>
    public static void PaintGlidingHighlight(
        DrawingContext dc,
        Rect rect,
        float opacity,
        Color fill)
    {
        if (opacity <= 0.002f || rect.Width <= 0.5f || rect.Height <= 0.5f)
        {
            return;
        }
        float r = MathF.Min(rect.Width, rect.Height) * 0.5f;
        var color = ArcSpecialParts.WithAlpha(fill, fill.A * Math.Clamp(opacity, 0f, 1f));
        dc.FillRoundRect(new RoundRect(rect, r), color);
    }

    /// <summary>
    /// Paints a <see cref="MorphNavStory"/> card picture inside <paramref name="rect"/> with 10 px rounded corners:
    /// draws <paramref name="image"/> with UniformToFill cropping if supplied, else paints the exact procedural
    /// <c>PhotosDemoArt</c> landscape for <paramref name="sceneIndex"/>, or a smooth accent gradient when
    /// <paramref name="accentOverride"/> is provided without a scene index.
    /// </summary>
    public static void PaintStoryPicture(
        DrawingContext dc,
        Rect rect,
        Bitmap? image,
        int? sceneIndex,
        Color? accentOverride,
        ArcDesignTokens tokens)
    {
        if (rect.Width <= 1f || rect.Height <= 1f)
        {
            return;
        }

        float radius = (float)MorphNavTokens.StoryImageRadius;
        dc.Save();
        dc.ClipRoundRect(new RoundRect(rect, radius));

        if (image is not null && image.Width > 0 && image.Height > 0)
        {
            // UniformToFill crop
            float srcAspect = (float)image.Width / image.Height;
            float dstAspect = rect.Width / rect.Height;
            Rect srcRect;
            if (srcAspect > dstAspect)
            {
                float cropW = image.Height * dstAspect;
                float cropX = (image.Width - cropW) * 0.5f;
                srcRect = new Rect(cropX, 0f, cropW, image.Height);
            }
            else
            {
                float cropH = image.Width / dstAspect;
                float cropY = (image.Height - cropH) * 0.5f;
                srcRect = new Rect(0f, cropY, image.Width, cropH);
            }
            dc.DrawImage(image, srcRect, rect);
        }
        else if (sceneIndex.HasValue)
        {
            PaintScene(dc, rect, sceneIndex.Value);
        }
        else if (accentOverride.HasValue)
        {
            PaintAccentArt(dc, rect, accentOverride.Value, tokens);
        }
        else
        {
            // Default scenic harbour dusk landscape for polished out-of-the-box appearance
            PaintScene(dc, rect, sceneIndex: 1);
        }

        dc.Restore();
    }

    /// <summary>Faithful 1:1 vector port of <c>PhotosDemoArt.PaintScene</c> from official ArcGallery.</summary>
    public static void PaintScene(DrawingContext dc, Rect bounds, int sceneIndex)
    {
        int idx = Math.Abs(sceneIndex) % s_scenePalettes.Length;
        var p = s_scenePalettes[idx];
        float x0 = bounds.X;
        float y0 = bounds.Y;
        float w = bounds.Width;
        float h = bounds.Height;
        float horizon = h * 0.62f;

        // Sky gradient
        var skyBrush = new LinearGradientBrush(
            new Point(x0 + w * 0.5f, y0),
            new Point(x0 + w * 0.5f, y0 + horizon + 2f),
            [new GradientStop(0f, p.SkyTop), new GradientStop(1f, p.SkyBottom)]);
        dc.FillRect(new Rect(x0, y0, w, horizon + 2f), new Paint(skyBrush));

        // Stars
        if (p.Stars)
        {
            var starColor = new Color(1f, 1f, 1f, 0.8f);
            for (int i = 0; i < 60; i++)
            {
                float r = 0.6f + (float)Noise(sceneIndex, i * 3) * 1.4f;
                float sx = x0 + (float)Noise(sceneIndex, i) * w;
                float sy = y0 + (float)Noise(sceneIndex, i + 500) * horizon * 0.8f;
                ArcSpecialParts.DrawCircle(dc, sx, sy, r, starColor);
            }
        }

        // Sun + halo
        float sunR = MathF.Min(w, h) * 0.075f;
        float sunX = x0 + w * (0.28f + (float)Noise(sceneIndex, 7) * 0.44f);
        float sunY = y0 + h * p.SunHeight;
        ArcSpecialParts.DrawCircle(dc, sunX, sunY, sunR * 1.9f, ArcSpecialParts.WithAlpha(p.Sun, 0.28f));
        ArcSpecialParts.DrawCircle(dc, sunX, sunY, sunR, p.Sun);

        // Far and Mid ridges
        PaintRidge(dc, x0, y0, w, horizon, h * 0.26f, p.Far, sceneIndex, 0, 9);
        PaintRidge(dc, x0, y0, w, horizon + h * 0.04f, h * 0.20f, p.Mid, sceneIndex, 1, 7);

        if (p.Water)
        {
            var deepWater = new Color(p.Ground.R * 0.5f, p.Ground.G * 0.5f, p.Ground.B * 0.5f, 1f);
            var waterBrush = new LinearGradientBrush(
                new Point(x0 + w * 0.5f, y0 + horizon + h * 0.06f),
                new Point(x0 + w * 0.5f, y0 + h),
                [new GradientStop(0f, p.Ground), new GradientStop(1f, deepWater)]);
            dc.FillRect(new Rect(x0, y0 + horizon + h * 0.06f, w, h - (horizon + h * 0.06f) + 2f), new Paint(waterBrush));

            // Sun path glint on water
            var glint = ArcSpecialParts.WithAlpha(p.Sun, 0.5f);
            for (int i = 0; i < 9; i++)
            {
                float gy = y0 + horizon + h * (0.09f + i * 0.03f);
                float half = sunR * (0.9f - i * 0.07f);
                if (half > 0.5f)
                {
                    dc.FillRect(new Rect(sunX - half, gy, half * 2f, MathF.Max(1f, h * 0.01f)), glint);
                }
            }

            PaintRidge(dc, x0, y0, w * 0.45f, horizon + h * 0.08f, h * 0.10f, p.Near, sceneIndex, 2, 4);
            return;
        }

        // Near ridge & ground
        PaintRidge(dc, x0, y0, w, horizon + h * 0.12f, h * 0.16f, p.Near, sceneIndex, 2, 5);
        dc.FillRect(new Rect(x0, y0 + horizon + h * 0.24f, w, h - (horizon + h * 0.24f) + 2f), p.Ground);

        if (p.Trees)
        {
            for (int i = 0; i < 16; i++)
            {
                float tx = x0 + (float)Noise(sceneIndex, i + 40) * w;
                float baseY = y0 + horizon + h * (0.20f + (float)Noise(sceneIndex, i + 80) * 0.18f);
                float tall = h * (0.08f + (float)Noise(sceneIndex, i + 120) * 0.10f);
                var pb = new PathBuilder();
                pb.MoveTo(tx, baseY - tall);
                pb.LineTo(tx + tall * 0.32f, baseY);
                pb.LineTo(tx - tall * 0.32f, baseY);
                pb.Close();
                dc.FillPath(pb.ToPath(), p.Ground);
            }
        }
    }

    private static void PaintRidge(
        DrawingContext dc,
        float x0,
        float y0,
        float w,
        float baseY,
        float amplitude,
        Color color,
        int seed,
        int layer,
        int peaks)
    {
        var pb = new PathBuilder();
        pb.MoveTo(x0, y0 + baseY + amplitude);
        for (int i = 0; i <= peaks; i++)
        {
            float px = x0 + w * i / peaks;
            float py = y0 + baseY - amplitude * (0.25f + (float)Noise(seed * 7 + layer, i) * 0.75f) * (i % 2 == 0 ? 1f : 0.55f);
            pb.LineTo(px, py);
        }
        pb.LineTo(x0 + w, y0 + baseY + amplitude * 3f);
        pb.LineTo(x0, y0 + baseY + amplitude * 3f);
        pb.Close();
        dc.FillPath(pb.ToPath(), color);
    }

    private static void PaintAccentArt(DrawingContext dc, Rect rect, Color accent, ArcDesignTokens tokens)
    {
        var bg = new LinearGradientBrush(
            new Point(rect.X, rect.Y),
            new Point(rect.X + rect.Width, rect.Y + rect.Height),
            [
                new GradientStop(0f, ArcSpecialParts.WithAlpha(accent, 0.88f)),
                new GradientStop(1f, ArcSpecialParts.WithAlpha(tokens.Series3, 0.80f)),
            ]);
        dc.FillRect(rect, new Paint(bg));
        ArcSpecialParts.DrawCircle(dc, rect.X + rect.Width * 0.34f, rect.Y + rect.Height * 0.42f, 26f, ArcSpecialParts.WithAlpha(tokens.Background, 0.22f));
        ArcSpecialParts.StrokeCircle(dc, rect.X + rect.Width * 0.72f, rect.Y + rect.Height * 0.62f, 20f, ArcSpecialParts.WithAlpha(tokens.Background, 0.44f), new Stroke(1.5f));
    }

    private static double Noise(int seed, int i)
    {
        double x = Math.Sin(seed * 12.9898 + i * 78.233) * 43758.5453;
        return x - Math.Floor(x);
    }

    private static Color Hex(uint rgb)
    {
        float r = ((rgb >> 16) & 0xFF) / 255f;
        float g = ((rgb >> 8) & 0xFF) / 255f;
        float b = (rgb & 0xFF) / 255f;
        return new Color(r, g, b, 1f);
    }

    private static float Lerp(float a, float b, float t) => a + (b - a) * t;
}
