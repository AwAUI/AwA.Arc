using System;
using System.Collections.Concurrent;
using AwAUI;
using AwAUI.Graphics;

namespace AwA.Arc.Special;

/// <summary>
/// Frosted-glass shelf, divider separator, and running-indicator dot renderer for <see cref="MagnifyDock"/>.
/// Draws the dynamically expanding rounded tray with compositor <see cref="DrawingContext.DrawBackdrop"/> blur,
/// raised outer shadow, translucent neutral glass fill, top-down optical glaze, pointer-tracked radial specular
/// sheen, 1px directional specular rim + crisp border hairline, divider rules, and bottom-anchored running dots.
/// </summary>
internal static class MagnifyDockShelfPainter
{
    public const float SurfaceBleed = 24f;
    private const float DefaultBlurRadius = 20f;
    private static readonly ConcurrentDictionary<int, Filter> s_backdropFilterCache = new();

    internal static void PaintShelf(
        DrawingContext dc,
        Rect surfaceBox,
        float dockWidth,
        float dockHeight,
        MagnifyDockModel model,
        double rowLeft,
        float shelfPadding,
        float sheenNormX,
        float sheenAlpha,
        bool frosted,
        bool reduceTransparency,
        Func<int, bool> isRunning,
        ArcDesignTokens tokens)
    {
        if (model.Count == 0 || surfaceBox.Width <= 1f || surfaceBox.Height <= 1f)
        {
            return;
        }

        float bleed = SurfaceBleed;
        float origin = (dockWidth - (float)model.RestWidth) * 0.5f;
        float shelfLeft = bleed + origin + (float)rowLeft - shelfPadding;
        float shelfWidth = (float)model.Width + shelfPadding * 2f;
        float bottomStrip = shelfPadding + 2f;
        float shelfHeight = (float)model.ItemSize + shelfPadding + bottomStrip;
        float shelfTop = bleed + dockHeight - shelfHeight;

        if (shelfWidth <= 1f || shelfHeight <= 1f)
        {
            return;
        }

        var shelfRect = new Rect(shelfLeft, shelfTop, shelfWidth, shelfHeight);
        float radius = MathF.Min((float)tokens.RadiusPanel, shelfHeight * 0.5f);
        var shape = new RoundRect(shelfRect, radius);
        bool dark = tokens.IsDark;

        // 1. Real compositor backdrop blur behind the dynamic shelf tray
        if (frosted && !reduceTransparency)
        {
            dc.DrawBackdrop(shape, GetBackdropFilter(DefaultBlurRadius), 1f);
        }

        // 2. Raised outer shadow (matches ArcDesignTokens.ShadowRaised)
        DrawRaisedShadow(dc, in shape, dark);

        // 3. Translucent frosted glass fill (or opaque solid under ReduceTransparency)
        var inner = new RoundRect(shelfRect.Inflate(-0.5f), MathF.Max(0f, radius - 0.5f));
        Color white = new(1f, 1f, 1f, 1f);

        if (reduceTransparency)
        {
            dc.FillRoundRect(shape, tokens.SurfaceRaised);
            dc.StrokeRoundRect(inner, tokens.Border, new Stroke(1f));
        }
        else
        {
            if (frosted)
            {
                var tintGrad = new LinearGradientBrush(
                    shelfRect.TopLeft,
                    shelfRect.BottomLeft,
                    [
                        new GradientStop(0f, ArcSpecialParts.WithAlpha(tokens.SurfaceRaised, dark ? 0.64f : 0.78f)),
                        new GradientStop(1f, ArcSpecialParts.WithAlpha(tokens.Surface, dark ? 0.56f : 0.68f)),
                    ]);
                dc.FillRoundRect(shape, new Paint(tintGrad));
            }
            else
            {
                dc.FillRoundRect(shape, ArcSpecialParts.WithAlpha(tokens.SurfaceRaised, dark ? 0.88f : 0.90f));
            }

            dc.Save();
            dc.ClipRoundRect(shape);

            // 4. Top-down optical glaze
            float glazeH = MathF.Min(shelfRect.Height, MathF.Max(20f, shelfRect.Height * 0.56f));
            var glazeGrad = new LinearGradientBrush(
                new Point(shelfRect.Center.X, shelfRect.Top),
                new Point(shelfRect.Center.X, shelfRect.Top + glazeH),
                [
                    new GradientStop(0f, ArcSpecialParts.WithAlpha(white, dark ? 0.14f : 0.46f)),
                    new GradientStop(0.50f, ArcSpecialParts.WithAlpha(white, dark ? 0.04f : 0.14f)),
                    new GradientStop(1f, ArcSpecialParts.WithAlpha(white, 0f)),
                ]);
            dc.FillRect(new Rect(shelfRect.Left, shelfRect.Top, shelfRect.Width, glazeH), new Paint(glazeGrad));

            // 5. Smooth pointer-tracked radial specular sheen
            float sx = shelfRect.Left + Math.Clamp(sheenNormX, 0f, 1f) * shelfRect.Width;
            float sy = shelfRect.Top + shelfRect.Height * 0.28f;
            float alpha = Math.Clamp(sheenAlpha, 0f, 1f);
            float restAlpha = 0.20f + 0.80f * alpha;
            float sheenR = MathF.Max(110f, shelfRect.Width * 0.28f);
            float peak = (dark ? 0.18f : 0.36f) * restAlpha;
            if (peak > 0.005f)
            {
                var sheenBrush = new RadialGradientBrush(
                    new Point(sx, sy),
                    sheenR,
                    [
                        new GradientStop(0.00f, ArcSpecialParts.WithAlpha(white, peak)),
                        new GradientStop(0.45f, ArcSpecialParts.WithAlpha(white, peak * 0.36f)),
                        new GradientStop(1.00f, ArcSpecialParts.WithAlpha(white, 0f)),
                    ]);
                dc.FillCircle(new Point(sx, sy), sheenR, new Paint(sheenBrush, BlendMode.Screen));
            }

            dc.Restore();

            // 6. Crisp structural hairline + directional 1px specular rim bevel
            dc.StrokeRoundRect(inner, ArcSpecialParts.WithAlpha(tokens.Border, dark ? 0.52f : 0.72f), new Stroke(1f));

            Color edgeLight = ArcSpecialParts.WithAlpha(white, dark ? 0.34f : 0.92f);
            Color edgeMid = ArcSpecialParts.WithAlpha(white, dark ? 0.10f : 0.30f);
            Color edgeShade = dark
                ? ArcSpecialParts.WithAlpha(new Color(0f, 0f, 0f, 1f), 0.42f)
                : ArcSpecialParts.WithAlpha(tokens.Foreground, 0.09f);
            var rimGrad = new LinearGradientBrush(
                shelfRect.TopLeft,
                shelfRect.BottomRight,
                [
                    new GradientStop(0.00f, edgeLight),
                    new GradientStop(0.45f, edgeMid),
                    new GradientStop(1.00f, edgeShade),
                ]);
            dc.StrokeRoundRect(inner, new Paint(rimGrad), new Stroke(1f));

            // 7. Localized pointer-tracked rim specular highlight
            if (alpha > 0.02f)
            {
                float rimGlowR = MathF.Max(90f, shelfRect.Width * 0.22f);
                var glowBrush = new RadialGradientBrush(
                    new Point(sx, sy),
                    rimGlowR,
                    [
                        new GradientStop(0.0f, ArcSpecialParts.WithAlpha(white, (dark ? 0.55f : 0.85f) * alpha)),
                        new GradientStop(0.5f, ArcSpecialParts.WithAlpha(white, (dark ? 0.18f : 0.32f) * alpha)),
                        new GradientStop(1.0f, ArcSpecialParts.WithAlpha(white, 0f)),
                    ]);
                dc.StrokeRoundRect(inner, new Paint(glowBrush), new Stroke(1.35f));
            }
        }

        // 8. Divider separators positioned at exact reflowed centres
        float divTop = shelfRect.Top + shelfPadding + MathF.Max(4f, (float)model.ItemSize * 0.14f);
        float divBot = shelfRect.Bottom - bottomStrip - MathF.Max(4f, (float)model.ItemSize * 0.14f);
        if (divBot > divTop + 2f)
        {
            Color divColor = ArcSpecialParts.WithAlpha(tokens.BorderStrong, dark ? 0.58f : 0.72f);
            Color divHighlight = ArcSpecialParts.WithAlpha(white, dark ? 0.10f : 0.55f);
            var divStroke = new Stroke(1f);
            for (int i = 0; i < model.Count; i++)
            {
                if (!model.IsSeparator(i)) continue;
                float cx = MathF.Round(bleed + origin + (float)model.Center(i)) + 0.5f;
                dc.DrawLine(new Point(cx, divTop), new Point(cx, divBot), divColor, divStroke);
                if (!reduceTransparency)
                {
                    dc.DrawLine(new Point(cx + 1f, divTop), new Point(cx + 1f, divBot), divHighlight, divStroke);
                }
            }
        }

        // 9. Running-app indicator dots centred cleanly inside the bottom strip beneath each running icon
        float dotRadius = MathF.Max(1.65f, MathF.Min(2.0f, shelfPadding * 0.23f));
        float dotY = shelfRect.Bottom - bottomStrip * 0.5f;
        Color dotFill = dark
            ? ArcSpecialParts.LerpColor(tokens.TextSecondary, tokens.Foreground, 0.42f)
            : tokens.TextSecondary;

        for (int i = 0; i < model.Count; i++)
        {
            if (model.IsSeparator(i) || !isRunning(i)) continue;
            float cx = bleed + origin + (float)model.Center(i);
            ArcSpecialParts.DrawCircle(dc, cx, dotY, dotRadius, dotFill);
        }
    }

    private static void DrawRaisedShadow(DrawingContext dc, in RoundRect shape, bool dark)
    {
        if (dark)
        {
            dc.DrawBoxShadow(shape, new BoxShadow(0f, 8f, 22f, 0f, new Color(0f, 0f, 0f, 0.32f)));
            dc.DrawBoxShadow(shape, new BoxShadow(0f, 2f, 6f, 0f, new Color(0f, 0f, 0f, 0.18f)));
        }
        else
        {
            dc.DrawBoxShadow(shape, new BoxShadow(0f, 6f, 18f, 0f, new Color(0f, 0f, 0f, 0.08f)));
            dc.DrawBoxShadow(shape, new BoxShadow(0f, 1f, 3f, 0f, new Color(0f, 0f, 0f, 0.05f)));
        }
    }

    private static Filter GetBackdropFilter(float blurRadius)
    {
        int key = Math.Clamp((int)MathF.Round(blurRadius * 10f), 1, 1000);
        return s_backdropFilterCache.GetOrAdd(key, static k =>
        {
            float r = k / 10f;
            float sigma = r * 0.57735f + 0.5f;
            return new Filter(
                FilterOperation.Blur(sigma),
                FilterOperation.Saturate(1.22f));
        });
    }
}
