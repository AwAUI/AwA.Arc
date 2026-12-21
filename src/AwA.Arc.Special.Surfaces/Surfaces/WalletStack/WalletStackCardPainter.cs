using System;
using System.Collections.Concurrent;
using System.Numerics;
using System.Runtime.CompilerServices;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Graphics.Text;
using AwAUI.Svg;
using AwAUI.Text;

namespace AwA.Arc.Special;

/// <summary>
/// High-fidelity vector, material, and typography renderer for <see cref="WalletStack"/>:
/// card faces (Metal, Black + Guilloche, frosted Glass with real compositor backdrop blur, Color),
/// gold/silver EMV chip, contactless arcs, embossed card numbers, orbit network mark, bevelled edge lips,
/// pointer-tracked specular light, rolling header counter, balance count-up, and transaction badges.
/// </summary>
internal static class WalletStackCardPainter
{
    private static readonly string[] s_displayFonts = ["Geist", "Inter", "SF Pro Display", "SF Pro Text", "Segoe UI", "system-ui", "sans-serif"];
    private static readonly string[] s_bodyFonts = ["Geist", "Inter", "SF Pro Text", "Segoe UI", "system-ui", "sans-serif"];
    private static readonly FontFeature[] s_tabularFeatures = [new FontFeature("tnum", 1)];

    private static readonly Filter s_glassBackdropFilter = new([
        FilterOperation.Blur(24f),
        FilterOperation.Saturate(1.4f),
    ]);

    private static readonly double[] s_goldStops = [0.90, 0.08, 90, 0.76, 0.11, 78, 0.93, 0.06, 95, 0.70, 0.10, 70, 0.84, 0.09, 85];
    private static readonly double[] s_silverStops = [0.95, 0.004, 260, 0.74, 0.006, 260, 0.97, 0.003, 260, 0.68, 0.006, 260, 0.86, 0.005, 260];

    private static readonly Stroke s_guillocheStroke = new(1.7f);
    private static readonly Stroke s_edgeHairlineStroke = new(0.5f);
    private static readonly Stroke s_chipLineStroke = new(0.7f);
    private static readonly Stroke s_focusStroke = new(2f);
    private static readonly Stroke s_contactlessStroke = new(1.7f, StrokeCap.Round, StrokeJoin.Round);
    private static readonly VectorPath s_contactlessPath = BuildContactlessPath();
    private static readonly ConcurrentDictionary<int, Stroke> s_orbitStrokes = new();

    private readonly record struct TextCacheKey(
        string Text,
        bool Display,
        FontWeight Weight,
        int FontSizeTenths,
        int TrackingThousandths,
        int MaxWidthTenths,
        bool Tabular,
        bool PreserveWhitespace);

    private static readonly ConditionalWeakTable<TextEngine, ConcurrentDictionary<TextCacheKey, TextLayout>> s_layoutCaches = new();

    /// <summary>
    /// Paints the complete card face (contact shadow, frosted backdrop if Glass, material gradients, artwork,
    /// procedural noise, Black guilloche rosette, reflection sweeps, typography, EMV chip, contactless mark,
    /// orbit network mark, bevelled edges, inner hairline, and pointer-tracked specular light).
    /// </summary>
    public static void PaintCardFace(
        DrawingContext dc,
        Rect rect,
        float scale,
        TextEngine engine,
        WalletStackCard card,
        bool isDark,
        WalletStackLabels labels,
        double tiltX,
        double tiltY,
        double lightOpacity,
        bool isFocusVisible,
        Color focusColor,
        float glassVisibleHeight = float.PositiveInfinity)
    {
        if (rect.Width < 1f || rect.Height < 1f)
        {
            return;
        }

        var g = new WalletStackGeometry(rect.Width);
        var style = WalletStackMaterialStyle.For(card, isDark);
        float corner = (float)g.CornerRadius;
        var shape = new RoundRect(rect, corner);

        // Contact shadow every card keeps (pre-baked 4-strip hollow shadow, skips 85% transparent interior).
        if (WalletStackBaker.GetContactShadow(rect.Width, rect.Height, isDark) is { } contactShadow)
        {
            WalletStackBaker.DrawHollowShadow(dc, rect.TopLeft, in contactShadow, 1f);
        }

        dc.Save();
        dc.ClipRoundRect(shape);

        // Real frosted backdrop for Glass cards (CSS backdrop-filter: blur(24px) saturate(1.4)),
        // trimmed vertically to the exposed strip above any opaque card in front.
        if (style.Kind == WalletStackMaterial.Glass && glassVisibleHeight > 0.5f)
        {
            if (glassVisibleHeight < rect.Height - 1f)
            {
                var visRect = new Rect(rect.Left, rect.Top, rect.Width, MathF.Max(corner, glassVisibleHeight));
                var visShape = new RoundRect(visRect, corner, corner, 0f, 0f);
                dc.DrawBackdrop(visShape, s_glassBackdropFilter, 1f);
            }
            else
            {
                dc.DrawBackdrop(shape, s_glassBackdropFilter, 1f);
            }
        }

        float lightAlpha = (float)Math.Clamp(lightOpacity, 0.0, 1.0);
        bool hasArtwork = card.Artwork is { IsDisposed: false } artwork && artwork.Width > 0 && artwork.Height > 0;
        bool bakeRestLight = !hasArtwork
            && Math.Abs(tiltX) < 0.002
            && Math.Abs(tiltY) < 0.002
            && Math.Abs(lightAlpha - WalletStackLayout.RestLight) < 0.005;

        if (!hasArtwork && WalletStackBaker.GetCardSurface(rect.Width, rect.Height, scale, style, card.Tint, bakeRestLight) is { } bakedSurface)
        {
            // Single pre-baked HiDPI texture: base gradients, noise (with exact Overlay/SrcOver blend),
            // Black 14-ring guilloche rosette, reflection sweeps, bevelled edge lips, inner hairline,
            // and (when unhovered) the resting specular light.
            dc.DrawImage(bakedSurface, rect, ImageSampling.Linear, 1f);
        }
        else
        {
            // Fallback for custom card artwork: base -> artwork -> noise -> guilloche -> sweep -> bevels.
            style.PaintBase(dc, rect);
            if (hasArtwork)
            {
                DrawCoverImage(dc, card.Artwork!, rect);
            }

            float effScale = float.IsFinite(scale) && scale > 0.25f ? MathF.Min(scale, 2.5f) : 1f;
            int noiseW = Math.Max(2, (int)MathF.Ceiling(rect.Width * effScale));
            int noiseH = Math.Max(2, (int)MathF.Ceiling(rect.Height * effScale));
            if (WalletStackTextures.GetNoise(noiseW, noiseH, effScale, style.NoiseKind, style.NoiseFrequency, style.NoiseOpacity, style.NoiseSeed) is { } noise)
            {
                if (style.NoiseBlend == BlendMode.SrcOver)
                {
                    dc.DrawImage(noise, rect, ImageSampling.Linear, 1f);
                }
                else
                {
                    dc.PushLayer(new LayerOptions(1f, style.NoiseBlend, rect));
                    dc.DrawImage(noise, rect, ImageSampling.Linear, 1f);
                    dc.PopLayer();
                }
            }

            if (style.Kind == WalletStackMaterial.Black)
            {
                float fit = MathF.Max(rect.Width / 856f, rect.Height / 540f);
                float ox = rect.Left + (rect.Width - 856f * fit) * 0.5f;
                float oy = rect.Top + (rect.Height - 540f * fit) * 0.5f;
                dc.Save();
                dc.Transform(Matrix3x2.CreateScale(fit, fit) * Matrix3x2.CreateTranslation(ox, oy));
                dc.StrokePath(WalletStackTextures.Guilloche, Oklch.ToColor(0.8, 0.03, 250, 0.20), s_guillocheStroke);
                dc.Restore();
            }

            style.PaintSweep(dc, rect);
        }

        // Typography, pre-baked EMV chip, pre-baked contactless arcs, embossed card number, holder, expiry, and network mark.
        PaintCardContent(dc, rect, scale, g, style, engine, card, labels);

        if (hasArtwork)
        {
            // Bevelled edge lips (inset 0-blur shadows) + 0.5px inner hairline for artwork cards.
            if (!style.EdgeTop.IsTransparent)
            {
                dc.DrawBoxShadow(shape, new BoxShadow(0f, 1f, 0f, 0f, style.EdgeTop, inset: true));
            }
            if (!style.EdgeBottom.IsTransparent)
            {
                dc.DrawBoxShadow(shape, new BoxShadow(0f, -1f, 0f, 0f, style.EdgeBottom, inset: true));
            }
            dc.DrawBoxShadow(shape, new BoxShadow(1f, 0f, 0f, 0f, Oklch.ToColor(1, 0, 0, 0.12), inset: true));
            dc.DrawBoxShadow(shape, new BoxShadow(-1f, 0f, 0f, 0f, Oklch.ToColor(0, 0, 0, 0.06), inset: true));

            var hairline = new RoundRect(rect.Inflate(-0.25f), MathF.Max(0f, corner - 0.25f));
            dc.StrokeRoundRect(hairline, style.EdgeLine, s_edgeHairlineStroke);
        }

        // Pointer-tracked specular light (only drawn live when actively hovering/tilting or using custom artwork;
        // unhovered cards already have the resting specular baked into their surface bitmap!).
        if (!bakeRestLight && lightAlpha > 0.005f)
        {
            float cx = rect.Left + rect.Width * (0.5f + 0.5f * (float)tiltX);
            float cy = rect.Top + rect.Height * (0.5f + 0.5f * (float)tiltY);
            float radius = MathF.Sqrt(rect.Width * rect.Width + rect.Height * rect.Height);
            var lightBrush = new RadialGradientBrush(
                new Point(cx, cy),
                radius,
                [
                    new GradientStop(0.00f, Oklch.ToColor(1, 0, 0, style.LightStops.Center * lightAlpha)),
                    new GradientStop(0.18f, Oklch.ToColor(1, 0, 0, style.LightStops.Mid * lightAlpha)),
                    new GradientStop(0.36f, Oklch.ToColor(1, 0, 0, 0.0)),
                ]);
            BlendMode lightBlend = style.Kind == WalletStackMaterial.Black && style.LightBlend == BlendMode.Screen
                ? BlendMode.SrcOver
                : style.LightBlend;
            dc.FillRect(rect, new Paint(lightBrush, lightBlend));
        }

        dc.Restore();

        // Keyboard focus ring (2px ring 2px outside the card, leaning inside the card's tilt).
        if (isFocusVisible)
        {
            var ring = new RoundRect(rect.Inflate(3f), corner + 3f);
            dc.StrokeRoundRect(ring, focusColor, s_focusStroke);
        }
    }

    /// <summary>
    /// Paints the card slot's soft drop shadow using a pre-baked two-layer blurred shadow bitmap
    /// scaled by <paramref name="shadowOpacity"/> (zero per-frame Gaussian blurs or BoxShadow cache misses).
    /// </summary>
    public static void PaintSlotShadow(DrawingContext dc, Rect cardRect, double shadowOpacity, bool isDark)
    {
        float alpha = (float)Math.Clamp(shadowOpacity, 0.0, 1.0);
        if (alpha <= 0.002f || cardRect.Width < 1f || cardRect.Height < 1f)
        {
            return;
        }

        if (WalletStackBaker.GetSoftShadow(cardRect.Width, cardRect.Height, isDark) is { } bakedShadow)
        {
            WalletStackBaker.DrawHollowShadow(dc, cardRect.TopLeft, in bakedShadow, alpha);
        }
    }

    /// <summary>
    /// Paints the rolling header counter ("1 of 4") with 6px vertical crossover roll.
    /// </summary>
    public static void PaintHeaderCount(
        DrawingContext dc,
        Rect rect,
        TextEngine engine,
        string before,
        string current,
        string? previous,
        string after,
        double progress,
        int direction,
        bool fullMotion,
        Color ink)
    {
        if (rect.Width < 1f || rect.Height < 1f)
        {
            return;
        }

        const float fontSize = 14f;
        var beforeLayout = GetText(engine, before, display: false, FontWeight.Normal, fontSize, 0f, float.PositiveInfinity, tabular: false, preserveWhitespace: true);
        var currentLayout = GetText(engine, current, display: false, FontWeight.Normal, fontSize, 0f, float.PositiveInfinity, tabular: true, preserveWhitespace: true);
        var afterLayout = GetText(engine, after, display: false, FontWeight.Normal, fontSize, 0f, float.PositiveInfinity, tabular: false, preserveWhitespace: true);

        float lineHeight = fontSize * 1.4f;
        float top = rect.Top + (rect.Height - lineHeight) * 0.5f + (lineHeight - currentLayout.Height) * 0.5f;
        float x = rect.Right - afterLayout.Width;

        var paint = new Paint(ink);
        if (after.Length > 0)
        {
            afterLayout.Paint(dc, new Point(x, top), paint);
        }

        x -= currentLayout.Width;
        float p = (float)Math.Clamp(progress, 0.0, 1.0);
        float travel = fullMotion ? 6f : 0f;
        if (previous is { Length: > 0 } && p < 0.999f)
        {
            var prevLayout = GetText(engine, previous, display: false, FontWeight.Normal, fontSize, 0f, float.PositiveInfinity, tabular: true);
            float prevAlpha = Math.Clamp(1f - p, 0f, 1f);
            if (prevAlpha > 0.005f)
            {
                float px = x + currentLayout.Width - prevLayout.Width;
                prevLayout.Paint(dc, new Point(px, top - travel * p * direction), new Paint(ArcSpecialParts.WithAlpha(ink, ink.A * prevAlpha)));
            }
            if (p > 0.005f)
            {
                currentLayout.Paint(dc, new Point(x, top + travel * (1f - p) * direction), new Paint(ArcSpecialParts.WithAlpha(ink, ink.A * p)));
            }
        }
        else if (current.Length > 0)
        {
            currentLayout.Paint(dc, new Point(x, top), paint);
        }

        if (before.Length > 0)
        {
            x -= beforeLayout.Width;
            beforeLayout.Paint(dc, new Point(x, top), paint);
        }
    }

    /// <summary>
    /// Paints the counting-up balance amount in the activity header (22px display, -0.03em tracking, tabular).
    /// </summary>
    public static void PaintBalanceAmount(DrawingContext dc, Rect rect, TextEngine engine, string text, Color ink)
    {
        if (string.IsNullOrEmpty(text) || rect.Width < 1f || rect.Height < 1f)
        {
            return;
        }
        const float fontSize = 22f;
        var layout = GetText(engine, text, display: true, FontWeight.Normal, fontSize, -0.03f, float.PositiveInfinity, tabular: true);
        float x = rect.Right - layout.Width;
        float y = rect.Bottom - layout.Height;
        layout.Paint(dc, new Point(x, y), new Paint(ink));
    }

    /// <summary>
    /// Paints the 32px round transaction badge: avatar photo, two-hue OKLCH gradient disc with initials,
    /// or 16px Lucide stroke icon on muted surface.
    /// </summary>
    public static void PaintTransactionBadge(
        DrawingContext dc,
        Rect rect,
        TextEngine engine,
        WalletStackTransaction tx,
        Color surfaceMuted,
        Color iconInk,
        float alpha = 1f)
    {
        float d = MathF.Min(rect.Width, rect.Height);
        if (d < 2f || alpha <= 0.002f)
        {
            return;
        }
        float clampedAlpha = Math.Clamp(alpha, 0f, 1f);
        var circleRect = new Rect(rect.Left + (rect.Width - d) * 0.5f, rect.Top + (rect.Height - d) * 0.5f, d, d);
        var center = circleRect.Center;
        float r = d * 0.5f;

        if (tx.Avatar is { IsDisposed: false } avatar && avatar.Width > 0 && avatar.Height > 0)
        {
            dc.Save();
            dc.ClipRoundRect(new RoundRect(circleRect, r));
            DrawCoverImage(dc, avatar, circleRect, clampedAlpha);
            dc.Restore();
            return;
        }

        string? initials = tx.AvatarInitials;
        SvgDocument? icon = string.IsNullOrEmpty(initials) ? tx.Icon : null;
        if (string.IsNullOrEmpty(initials) && icon is null)
        {
            initials = ExtractInitials(tx.Merchant);
        }

        if (!string.IsNullOrEmpty(initials))
        {
            int hash = 17;
            foreach (char ch in tx.Merchant)
            {
                hash = unchecked(hash * 31 + ch);
            }
            double hue = (hash & 0x7FFFFFFF) % 360;
            var disc = new LinearGradientBrush(
                circleRect.TopLeft,
                circleRect.BottomRight,
                [
                    new GradientStop(0f, Oklch.ToColor(0.72, 0.11, hue, clampedAlpha)),
                    new GradientStop(1f, Oklch.ToColor(0.55, 0.13, (hue + 40.0) % 360.0, clampedAlpha)),
                ]);
            dc.FillCircle(center, r, new Paint(disc));

            var layout = GetText(engine, initials, display: false, FontWeight.SemiBold, 12f, 0f, d, tabular: false);
            Color whiteFaded = clampedAlpha >= 0.995f ? Color.White : ArcSpecialParts.WithAlpha(Color.White, clampedAlpha);
            layout.Paint(dc, new Point(center.X - layout.Width * 0.5f, center.Y - layout.Height * 0.5f), new Paint(whiteFaded));
            return;
        }

        dc.FillCircle(center, r, surfaceMuted);
        if (icon is not null)
        {
            const float iconSize = 16f;
            var dest = new Rect(center.X - iconSize * 0.5f, center.Y - iconSize * 0.5f, iconSize, iconSize);
            icon.Draw(dc, dest, new SvgRenderOptions { CurrentColor = iconInk, ClipToViewport = false });
        }
    }

    internal static string ExtractInitials(string name)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            return "?";
        }
        var parts = name.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length == 0)
        {
            return "?";
        }
        char first = char.ToUpperInvariant(parts[0][0]);
        return parts.Length == 1 ? first.ToString() : string.Concat(first, char.ToUpperInvariant(parts[^1][0]));
    }

    private static void PaintCardContent(
        DrawingContext dc,
        Rect rect,
        float scale,
        in WalletStackGeometry g,
        WalletStackMaterialStyle style,
        TextEngine engine,
        WalletStackCard card,
        WalletStackLabels labels)
    {
        float q = (float)g.Cqw;
        float w = rect.Width;
        float h = rect.Height;
        float x0 = rect.Left;
        float y0 = rect.Top;

        Color ink = style.Ink;
        Color muted = Oklch.WithAlpha(ink, style.ProductAlpha);
        var inkPaint = new Paint(ink);
        var mutedPaint = new Paint(muted);

        // Issuer (top left) and Product (top right).
        if (!string.IsNullOrEmpty(card.Issuer))
        {
            float issuerSize = 5.4f * q;
            var issuer = GetText(engine, card.Issuer, display: true, FontWeight.Medium, issuerSize, -0.02f, w * 0.56f, tabular: false);
            issuer.Paint(dc, new Point(x0 + 7f * q, y0 + LineTop(6.8f * q, issuerSize, issuer)), inkPaint);
        }
        if (!string.IsNullOrEmpty(card.Product))
        {
            float prodSize = 3.3f * q;
            var prod = GetText(engine, card.Product, display: false, FontWeight.Normal, prodSize, 0f, w * 0.34f, tabular: false);
            prod.Paint(dc, new Point(x0 + w - 7f * q - prod.Width, y0 + LineTop(7.6f * q, prodSize, prod)), mutedPaint);
        }

        // EMV chip (8.5cqw, 21.5cqw, 13.6cqw × 13.6*0.76cqw) from pre-baked HiDPI bitmap.
        DrawChip(dc, new Rect(x0 + 8.5f * q, y0 + 21.5f * q, 13.6f * q, 13.6f * q * 0.76f), style.GoldChip, scale);

        // Contactless mark (25.5cqw, 23.4cqw, 6.6cqw square) from pre-baked HiDPI bitmap.
        DrawContactless(dc, new Rect(x0 + 25.5f * q, y0 + 23.4f * q, 6.6f * q, 6.6f * q), muted, scale);

        // Embossed card number: three masked groups + last four digits.
        var embossLight = new Paint(style.EmbossLight);
        var embossDark = new Paint(style.EmbossDark);
        var numberPaint = new Paint(style.NumberInk);
        var maskPaint = new Paint(Oklch.WithAlpha(style.NumberInk, 0.82));

        var digitsLayout = GetText(engine, card.LastFour, display: true, FontWeight.Medium, 5.6f * q, 0.09f, float.PositiveInfinity, tabular: true);
        var dotsLayout = GetText(engine, "••••", display: true, FontWeight.Medium, 4.4f * q, 0.02f, float.PositiveInfinity, tabular: false);

        float numberTop = y0 + 37.6f * q;
        float nx = x0 + 7f * q;
        float numDepth = 0.18f * q;
        float dotsTop = numberTop + (digitsLayout.Height - dotsLayout.Height) * 0.5f;
        for (int group = 0; group < 3; group++)
        {
            DrawEmbossed(dc, dotsLayout, new Point(nx, dotsTop), numDepth, embossLight, embossDark, maskPaint);
            nx += dotsLayout.Width + 2.2f * q;
        }
        DrawEmbossed(dc, digitsLayout, new Point(nx, numberTop), numDepth, embossLight, embossDark, numberPaint);

        // Holder (bottom left) and Expiry (bottom, 52cqw from left).
        float bottom = y0 + h - 6.6f * q;
        float metaDepth = 0.14f * q;
        if (!string.IsNullOrEmpty(card.Holder))
        {
            var holder = GetText(engine, card.Holder, display: false, FontWeight.Normal, 3.5f * q, 0.02f, w * 0.42f, tabular: false);
            DrawEmbossed(dc, holder, new Point(x0 + 7f * q, bottom - holder.Height), metaDepth, embossLight, embossDark, inkPaint);
        }

        if (!string.IsNullOrEmpty(card.Expires))
        {
            var expValue = GetText(engine, card.Expires, display: false, FontWeight.Normal, 3.5f * q, 0.04f, float.PositiveInfinity, tabular: true);
            float expTop = bottom - expValue.Height;
            DrawEmbossed(dc, expValue, new Point(x0 + 52f * q, expTop), metaDepth, embossLight, embossDark, inkPaint);

            var validLabel = GetText(engine, labels.ValidThru, display: false, FontWeight.Normal, 2.2f * q, 0f, float.PositiveInfinity, tabular: false);
            validLabel.Paint(dc, new Point(x0 + 52f * q, expTop - 0.8f * q - validLabel.Height), mutedPaint);
        }

        // Network mark (bottom right).
        if (card.ShowNetwork)
        {
            float markSize = 6.2f * q;
            float right = x0 + w - 6.4f * q;
            float markBottom = y0 + h - 5.6f * q;
            if (card.NetworkMark is { } customMark)
            {
                float ratio = customMark.IntrinsicSize.Height > 0f ? customMark.IntrinsicSize.Width / customMark.IntrinsicSize.Height : 1f;
                float markWidth = markSize * ratio;
                var dest = new Rect(right - markWidth, markBottom - markSize, markWidth, markSize);
                customMark.Draw(dc, dest, new SvgRenderOptions { CurrentColor = ink, ClipToViewport = false });
            }
            else
            {
                var word = GetText(engine, labels.NetworkName, display: true, FontWeight.Medium, 4.2f * q, -0.03f, float.PositiveInfinity, tabular: false);
                float wordLeft = right - word.Width;
                word.Paint(dc, new Point(wordLeft, markBottom - markSize * 0.5f - word.Height * 0.5f), inkPaint);
                DrawOrbitMark(dc, new Rect(wordLeft - q - markSize, markBottom - markSize, markSize, markSize), ink);
            }
        }
    }

    private static float LineTop(float lineTop, float fontSize, TextLayout layout)
        => lineTop + (fontSize - layout.Height) * 0.5f;

    private static void DrawEmbossed(
        DrawingContext dc,
        TextLayout layout,
        Point origin,
        float depth,
        Paint light,
        Paint dark,
        Paint ink)
    {
        layout.Paint(dc, new Point(origin.X, origin.Y + depth), light);
        layout.Paint(dc, new Point(origin.X, origin.Y - depth), dark);
        layout.Paint(dc, origin, ink);
    }

    private static LinearGradientBrush ChipBrush(bool gold, Point start, Point end)
    {
        double[] values = gold ? s_goldStops : s_silverStops;
        var stops = new GradientStop[5];
        for (int i = 0; i < 5; i++)
        {
            stops[i] = new GradientStop(i / 4f, Oklch.ToColor(values[i * 3], values[i * 3 + 1], values[i * 3 + 2]));
        }
        return new LinearGradientBrush(start, end, stops);
    }

    // EMV chip in a 50×38 design box rendered from a cached HiDPI bitmap (eliminates BoxShadow + 3 gradients + 8 lines per frame).
    private static void DrawChip(DrawingContext dc, Rect box, bool gold, float scale)
    {
        if (WalletStackBaker.GetChip(gold, scale) is { } chipBitmap)
        {
            float unit = box.Width / 50f;
            float bleed = WalletStackBaker.ChipBleedDesign * unit;
            var dest = new Rect(box.Left - bleed, box.Top - bleed, box.Width + 2f * bleed, box.Height + 2f * bleed);
            dc.DrawImage(chipBitmap, dest, ImageSampling.Linear, 1f);
            return;
        }

        float s = box.Width / 50f;
        dc.Save();
        dc.Transform(Matrix3x2.CreateScale(s, s) * Matrix3x2.CreateTranslation(box.Left, box.Top));

        var plateRect = new Rect(0.5f, 0.5f, 49f, 37f);
        var plate = new RoundRect(plateRect, 7f);
        dc.DrawBoxShadow(plate, new BoxShadow(0f, 0.5f, 1.2f, 0f, Oklch.ToColor(0, 0, 0, 0.28)));
        dc.FillRoundRect(plate, new Paint(ChipBrush(gold, plateRect.TopLeft, plateRect.BottomRight)));

        var padRect = new Rect(16f, 8f, 18f, 22f);
        var pad = new RoundRect(padRect, 3.5f);
        Color lineColor = Oklch.ToColor(0, 0, 0, 0.32);
        dc.FillRoundRect(pad, new Paint(ChipBrush(gold, padRect.TopRight, padRect.BottomLeft)));
        dc.StrokeRoundRect(pad, lineColor, s_chipLineStroke);

        dc.DrawLine(new Point(0.5f, 12.5f), new Point(16f, 12.5f), lineColor, s_chipLineStroke);
        dc.DrawLine(new Point(0.5f, 25.5f), new Point(16f, 25.5f), lineColor, s_chipLineStroke);
        dc.DrawLine(new Point(34f, 12.5f), new Point(49.5f, 12.5f), lineColor, s_chipLineStroke);
        dc.DrawLine(new Point(34f, 25.5f), new Point(49.5f, 25.5f), lineColor, s_chipLineStroke);
        dc.DrawLine(new Point(25f, 0.5f), new Point(25f, 8f), lineColor, s_chipLineStroke);
        dc.DrawLine(new Point(25f, 30f), new Point(25f, 37.5f), lineColor, s_chipLineStroke);
        dc.DrawLine(new Point(13f, 19f), new Point(16f, 19f), lineColor, s_chipLineStroke);
        dc.DrawLine(new Point(34f, 19f), new Point(37f, 19f), lineColor, s_chipLineStroke);

        var gloss = new LinearGradientBrush(
            plateRect.TopLeft,
            plateRect.BottomLeft,
            [
                new GradientStop(0.0f, Oklch.ToColor(1, 0, 0, 0.55)),
                new GradientStop(0.45f, Oklch.ToColor(1, 0, 0, 0.0)),
            ]);
        dc.FillRoundRect(plate, new Paint(gloss));
        dc.StrokeRoundRect(plate, Oklch.ToColor(0, 0, 0, 0.28), s_chipLineStroke);

        dc.Restore();
    }

    private static void DrawContactless(DrawingContext dc, Rect box, Color ink, float scale)
    {
        if (WalletStackBaker.GetContactless(ink, scale) is { } bmp)
        {
            dc.DrawImage(bmp, box, ImageSampling.Linear, 1f);
            return;
        }
        float s = box.Width / 24f;
        dc.Save();
        dc.Transform(Matrix3x2.CreateScale(s, s) * Matrix3x2.CreateTranslation(box.Left, box.Top));
        dc.StrokePath(s_contactlessPath, ink, s_contactlessStroke);
        dc.Restore();
    }

    private static VectorPath BuildContactlessPath()
    {
        // Four concentric right-opening arcs matching Avalonia ArcTo(rx = h*0.62, ry = h*0.62, clockwise) from (x, 12-h/2) to (x, 12+h/2).
        ReadOnlySpan<double> xs = [5.5, 9.0, 12.5, 16.0];
        ReadOnlySpan<double> hs = [6.0, 11.0, 16.0, 21.0];
        var pb = new PathBuilder();
        const int steps = 16;
        for (int i = 0; i < 4; i++)
        {
            double half = hs[i] * 0.5;
            double radius = hs[i] * 0.62;
            // Chord connects (x, 12-half) to (x, 12+half); circle center lies to the left at cx = x - sqrt(r^2 - half^2).
            double dx = Math.Sqrt(Math.Max(0.0, radius * radius - half * half));
            double cx = xs[i] - dx;
            double cy = 12.0;
            double halfAngle = Math.Asin(Math.Clamp(half / radius, -1.0, 1.0));
            for (int k = 0; k <= steps; k++)
            {
                double angle = -halfAngle + 2.0 * halfAngle * (k / (double)steps);
                float px = (float)(cx + radius * Math.Cos(angle));
                float py = (float)(cy + radius * Math.Sin(angle));
                if (k == 0)
                {
                    pb.MoveTo(px, py);
                }
                else
                {
                    pb.LineTo(px, py);
                }
            }
        }
        return pb.ToPath();
    }

    // Fictional "orbit" network mark: two equal stroked rings side by side, the right one fainter (0.7 alpha).
    private static void DrawOrbitMark(DrawingContext dc, Rect box, Color ink)
    {
        float radius = box.Width * 0.31f;
        float strokeWidth = box.Width * 2.2f / 24f;
        float r = MathF.Max(0.5f, radius - strokeWidth * 0.5f);
        float cy = box.Center.Y;
        float leftX = box.Center.X - box.Width * 0.18f;
        float rightX = box.Center.X + box.Width * 0.18f;
        int swKey = Math.Max(1, (int)MathF.Round(strokeWidth * 10f));
        if (s_orbitStrokes.Count > 64) s_orbitStrokes.Clear();
        var stroke = s_orbitStrokes.GetOrAdd(swKey, static k => new Stroke(k * 0.1f));
        ArcSpecialParts.StrokeCircle(dc, leftX, cy, r, ink, stroke);
        ArcSpecialParts.StrokeCircle(dc, rightX, cy, r, Oklch.WithAlpha(ink, 0.7 * ink.A), stroke);
    }

    private static void DrawCoverImage(DrawingContext dc, Bitmap image, Rect dest, float opacity = 1f)
    {
        float sw = image.Width;
        float sh = image.Height;
        if (sw <= 0f || sh <= 0f)
        {
            return;
        }
        float scale = MathF.Max(dest.Width / sw, dest.Height / sh);
        float cw = dest.Width / scale;
        float ch = dest.Height / scale;
        var src = new Rect((sw - cw) * 0.5f, (sh - ch) * 0.5f, cw, ch);
        dc.DrawImage(image, src, dest, ImageSampling.Linear, opacity);
    }

    private static TextLayout GetText(
        TextEngine engine,
        string text,
        bool display,
        FontWeight weight,
        float fontSize,
        float letterSpacingEm,
        float maxWidth,
        bool tabular,
        bool preserveWhitespace = false)
    {
        var cache = s_layoutCaches.GetOrCreateValue(engine);
        bool trimmed = float.IsFinite(maxWidth);
        var key = new TextCacheKey(
            text,
            display,
            weight,
            (int)MathF.Round(fontSize * 10f),
            (int)MathF.Round(letterSpacingEm * 1000f),
            trimmed ? (int)MathF.Round(maxWidth * 10f) : -1,
            tabular,
            preserveWhitespace);

        if (cache.TryGetValue(key, out var existing))
        {
            return existing;
        }

        if (cache.Count > 512)
        {
            cache.Clear();
        }

        var style = new ParagraphStyle
        {
            TextAlign = TextAlign.Left,
            WhiteSpace = preserveWhitespace ? WhiteSpace.Pre : WhiteSpace.Normal,
            MaxLines = 1,
            Ellipsis = trimmed ? "…" : null,
            TextStyle = new TextStyle
            {
                FontFamilies = display ? s_displayFonts : s_bodyFonts,
                FontSize = MathF.Max(1f, fontSize),
                FontWeight = weight,
                LetterSpacing = letterSpacingEm * fontSize,
                Color = Color.Black,
                Features = tabular ? s_tabularFeatures : null,
            },
        };

        var layout = engine.CreateLayout(text, style, trimmed ? maxWidth : float.PositiveInfinity);
        cache[key] = layout;
        return layout;
    }
}
