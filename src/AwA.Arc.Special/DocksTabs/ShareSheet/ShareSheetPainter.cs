using System;
using System.Collections.Generic;
using AwAUI;
using AwAUI.Graphics;

namespace AwA.Arc.Special;

/// <summary>
/// Vector and OKLCH painters for <see cref="ShareSheet"/> rendered on <see cref="DrawingSurface"/> elements with zero
/// per-frame DOM rebuilds:
/// <list type="bullet">
///   <item>The shared morphing surface (interpolated Resting ↔ Floating shadow, OKLab-mixed fill, inner hairline).</item>
///   <item>Deterministic FNV-1a seeded 3-color OKLCH avatars (linear base + offset radial glow, or clipped photo).</item>
///   <item>Person avatar slots with animated accent selection rings (2 px panel-colored gap) and spring-scaled check badges.</item>
///   <item>Sent confirmation overlapping avatar stacks with panel-colored rings and green success check badge.</item>
///   <item>Overlay avatar flight layer for flying a picked person's avatar into their chip.</item>
///   <item>16 × 16 rotating spinner arc for pending channels and busy Send.</item>
/// </list>
/// </summary>
internal static class ShareSheetPainter
{
    /// <summary>
    /// Computes the exact FNV-1a stable seed used by official <c>TKCode.Arc</c> <c>ShareSheetAvatar.Seed</c>.
    /// </summary>
    public static int Seed(string? text)
    {
        unchecked
        {
            int hash = unchecked((int)2166136261);
            if (!string.IsNullOrEmpty(text))
            {
                for (int i = 0; i < text.Length; i++)
                {
                    hash = (hash ^ text[i]) * 16777619;
                }
            }
            return hash & 0x7fffffff;
        }
    }

    /// <summary>
    /// Computes the three deterministic OKLCH colors, gradient direction index, and radial glow center for a person,
    /// matching <c>TKCode.Arc</c> <c>ShareSheetAvatar.BuildBrushes</c> 1:1.
    /// </summary>
    public static (Color BaseStart, Color BaseEnd, Color Glow, int AngleIndex, float GlowCx, float GlowCy) ComputeAvatarArt(
        ShareSheetPerson? person)
    {
        string? key = !string.IsNullOrEmpty(person?.Id) ? person.Id : person?.Name;
        int seed = Seed(key);
        double h1 = seed % 360;
        if (person?.AccentColor is { } custom)
        {
            (_, _, h1) = Oklch.FromColor(custom);
        }
        double h2 = (h1 + 70 + ((seed >> 9) % 80)) % 360.0;
        double h3 = (h1 + 200 + ((seed >> 17) % 60)) % 360.0;

        Color c1 = Oklch.ToColor(0.72, 0.16, h1);
        Color c2 = Oklch.ToColor(0.66, 0.19, h2);
        Color c3 = Oklch.ToColor(0.82, 0.14, h3);

        int angle = (seed >> 5) % 4;
        float cx = (float)(0.25 + ((seed >> 11) % 50) / 100.0);
        float cy = (float)(0.25 + ((seed >> 13) % 50) / 100.0);
        return (c1, c2, c3, angle, cx, cy);
    }

    /// <summary>
    /// Paints the shared morphing rounded surface with interpolated Resting ↔ Floating shadows, fill, and subtle hairline.
    /// </summary>
    public static void PaintSurface(
        DrawingContext dc,
        Rect surfaceRect,
        float radius,
        Color fill,
        Color borderColor,
        float shadowElevation,
        bool isDark)
    {
        if (surfaceRect.Width <= 0.5f || surfaceRect.Height <= 0.5f)
        {
            return;
        }

        float clampedRadius = MathF.Min(MathF.Max(0f, radius), MathF.Min(surfaceRect.Width, surfaceRect.Height) * 0.5f);
        var shape = new RoundRect(surfaceRect, clampedRadius);

        // Interpolate ShadowResting (0) -> ShadowFloating (1)
        float t = Math.Clamp(shadowElevation, 0f, 1f);
        if (isDark)
        {
            float y = Lerp(1f, 22f, t);
            float blur = Lerp(3f, 55f, t);
            float alpha = Lerp(0.24f, 0.36f, t);
            dc.DrawBoxShadow(shape, new BoxShadow(0f, y, blur, 0f, new Color(0f, 0f, 0f, alpha)));
        }
        else
        {
            // Ambient key shadow: Resting (0, 1, 2, 0.05) -> Floating (0, 20, 48, 0.11)
            float y1 = Lerp(1f, 20f, t);
            float blur1 = Lerp(3f, 48f, t);
            float alpha1 = Lerp(0.05f, 0.11f, t);
            dc.DrawBoxShadow(shape, new BoxShadow(0f, y1, blur1, 0f, new Color(0f, 0f, 0f, alpha1)));

            // Contact shadow: Resting (0, 1, 2, 0.03) -> Floating (0, 3, 10, 0.04)
            float y2 = Lerp(1f, 3f, t);
            float blur2 = Lerp(2f, 10f, t);
            float alpha2 = Lerp(0.03f, 0.04f, t);
            dc.DrawBoxShadow(shape, new BoxShadow(0f, y2, blur2, 0f, new Color(0f, 0f, 0f, alpha2)));
        }

        dc.FillRoundRect(shape, fill);

        // Crisp 1 px hairline border fades in as surface transitions to panel look
        float borderAlpha = borderColor.A * t;
        if (borderAlpha > 0.002f)
        {
            var inner = surfaceRect.Inflate(-0.5f);
            if (inner.Width > 0f && inner.Height > 0f)
            {
                dc.StrokeRoundRect(
                    new RoundRect(inner, MathF.Max(0f, clampedRadius - 0.5f)),
                    ArcSpecialParts.WithAlpha(borderColor, borderAlpha),
                    new Stroke(1f));
            }
        }
    }

    /// <summary>
    /// Paints a single circular avatar inside <paramref name="rect"/>: the person's <see cref="ShareSheetPerson.Avatar"/>
    /// bitmap if present, otherwise the exact 3-color OKLCH seeded gradient + radial glow.
    /// </summary>
    public static void PaintSeededAvatar(DrawingContext dc, Rect rect, ShareSheetPerson? person)
    {
        if (rect.Width <= 0.5f || rect.Height <= 0.5f)
        {
            return;
        }

        var (c1, c2, c3, angle, glowCx, glowCy) = ComputeAvatarArt(person);

        Point start;
        Point end;
        switch (angle)
        {
            case 0:
                start = new Point(rect.X, rect.Y);
                end = new Point(rect.Right, rect.Bottom);
                break;
            case 1:
                start = new Point(rect.Right, rect.Y);
                end = new Point(rect.X, rect.Bottom);
                break;
            case 2:
                start = new Point(rect.X + rect.Width * 0.5f, rect.Y);
                end = new Point(rect.X + rect.Width * 0.5f, rect.Bottom);
                break;
            default:
                start = new Point(rect.X, rect.Y + rect.Height * 0.5f);
                end = new Point(rect.Right, rect.Y + rect.Height * 0.5f);
                break;
        }

        GradientStop[] baseStops = [new GradientStop(0f, c1), new GradientStop(1f, c2)];
        var baseBrush = new LinearGradientBrush(start, end, baseStops);
        dc.FillEllipse(rect, baseBrush);

        Point glowCenter = new(rect.X + rect.Width * glowCx, rect.Y + rect.Height * glowCy);
        float glowRadius = MathF.Max(rect.Width, rect.Height) * 0.6f;
        GradientStop[] glowStops = [new GradientStop(0f, c3), new GradientStop(1f, Oklch.WithAlpha(c3, 0.0))];
        var glowBrush = new RadialGradientBrush(glowCenter, glowRadius, glowStops);
        dc.FillEllipse(rect, glowBrush);

        if (person?.Avatar is { } bmp && bmp.Width > 0 && bmp.Height > 0)
        {
            float r = MathF.Min(rect.Width, rect.Height) * 0.5f;
            dc.Save();
            dc.ClipRoundRect(new RoundRect(rect, r));
            dc.DrawImage(bmp, rect);
            dc.Restore();
        }
    }

    /// <summary>
    /// Paints a recent person's 40 × 40 avatar with its animated outer accent ring (2 px gap in surface color, 2 px accent stroke)
    /// and bottom-right check badge (20 px outer surface ring, 16 px inner accent pill, white check mark).
    /// Drawn with overflow allowed so the ring (-4 px) and badge (-5 px) sit cleanly outside the 40 × 40 box.
    /// </summary>
    public static void PaintPersonAvatarSlot(
        DrawingContext dc,
        Rect avatarBox,
        ShareSheetPerson person,
        double ringOpacity,
        double badgeOpacity,
        double badgeScale,
        ArcDesignTokens tokens)
    {
        float cx = avatarBox.X + avatarBox.Width * 0.5f;
        float cy = avatarBox.Y + avatarBox.Height * 0.5f;
        float avatarR = MathF.Min(avatarBox.Width, avatarBox.Height) * 0.5f;

        // 1. Picked accent ring: 2 px gap + 2 px stroke outside the 40 px avatar -> center radius = avatarR + 3
        if (ringOpacity > 0.002)
        {
            float ringR = avatarR + (float)(ShareSheetTokens.PickedRingGap + ShareSheetTokens.PickedRingThickness * 0.5);
            Color ringColor = ArcSpecialParts.WithAlpha(tokens.Accent, (float)Math.Clamp(ringOpacity, 0.0, 1.0));
            ArcSpecialParts.StrokeCircle(dc, cx, cy, ringR, ringColor, new Stroke((float)ShareSheetTokens.PickedRingThickness));
        }

        // 2. Seeded OKLCH avatar
        PaintSeededAvatar(dc, avatarBox, person);

        // 3. Picked check badge at bottom-right (BadgeOuterSize = 20, BadgeMargin = -5, BadgePadding = 2)
        if (badgeOpacity > 0.002 && badgeScale > 0.05)
        {
            float op = (float)Math.Clamp(badgeOpacity, 0.0, 1.0);
            float s = (float)Math.Clamp(badgeScale, 0.05, 1.5);
            float outerSize = (float)ShareSheetTokens.BadgeOuterSize * s;
            float outerR = outerSize * 0.5f;
            float innerR = MathF.Max(1f, ((float)ShareSheetTokens.BadgeOuterSize - 2f * (float)ShareSheetTokens.BadgePadding) * 0.5f * s);

            // Badge center sits such that outer right/bottom reach +5 px beyond avatarBox right/bottom
            float bcx = avatarBox.Right + (float)ShareSheetTokens.BadgeOffset - (float)ShareSheetTokens.BadgeOuterSize * 0.5f;
            float bcy = avatarBox.Bottom + (float)ShareSheetTokens.BadgeOffset - (float)ShareSheetTokens.BadgeOuterSize * 0.5f;

            ArcSpecialParts.DrawCircle(dc, bcx, bcy, outerR, ArcSpecialParts.WithAlpha(tokens.SurfaceRaised, op));
            ArcSpecialParts.DrawCircle(dc, bcx, bcy, innerR, ArcSpecialParts.WithAlpha(tokens.Accent, op));
            PaintCheckGlyph(
                dc,
                bcx,
                bcy,
                (float)ShareSheetTokens.BadgeGlyphSize * s,
                strokeUnits: 3.0f,
                ArcSpecialParts.WithAlpha(tokens.AccentForeground, op));
        }
    }

    /// <summary>
    /// Paints the sent confirmation's stacked avatars (up to 3, 44 × 44, 12 px overlap, 3 px surface rings)
    /// plus the 28 px green Success check badge at the bottom-right corner.
    /// </summary>
    public static void PaintSentAvatarStack(
        DrawingContext dc,
        Rect bounds,
        IReadOnlyList<ShareSheetPerson> people,
        ArcDesignTokens tokens)
    {
        int count = Math.Min(people.Count, 3);
        if (count == 0)
        {
            return;
        }

        float size = (float)ShareSheetTokens.SentAvatarSize;
        float ring = (float)ShareSheetTokens.SentRing;
        float overlap = (float)ShareSheetTokens.SentAvatarOverlap;
        float step = size - overlap;
        float totalW = size + step * (count - 1);

        float startX = bounds.X + (bounds.Width - totalW) * 0.5f;
        float startY = bounds.Y + (bounds.Height - size) * 0.5f;

        // Paint back-to-front (highest index first so person 0 sits on top, matching ShareSheetSentFace.BuildAvatars)
        for (int i = count - 1; i >= 0; i--)
        {
            float ax = startX + i * step;
            float ay = startY;
            float acx = ax + size * 0.5f;
            float acy = ay + size * 0.5f;

            // Panel-colored ring separating overlapping avatars
            ArcSpecialParts.DrawCircle(dc, acx, acy, size * 0.5f + ring, tokens.SurfaceRaised);
            PaintSeededAvatar(dc, new Rect(ax, ay, size, size), people[i]);
        }

        // Green success check badge at bottom-right of the avatar stack
        float outerSize = (float)ShareSheetTokens.SentBadgeOuterSize;
        float outerR = outerSize * 0.5f;
        float innerR = (outerSize - 2f * (float)ShareSheetTokens.SentBadgePadding) * 0.5f;
        float bcx = startX + totalW + (float)ShareSheetTokens.SentBadgeOffsetX - outerR;
        float bcy = startY + size + (float)ShareSheetTokens.SentBadgeOffsetY - outerR;

        ArcSpecialParts.DrawCircle(dc, bcx, bcy, outerR, tokens.SurfaceRaised);
        ArcSpecialParts.DrawCircle(dc, bcx, bcy, innerR, tokens.Success);
        PaintCheckGlyph(
            dc,
            bcx,
            bcy,
            (float)ShareSheetTokens.SentBadgeGlyphSize,
            strokeUnits: 2.5f,
            tokens.SurfaceRaised);
    }

    /// <summary>Paints all active flying avatars on the overlay canvas.</summary>
    public static void PaintFlights(DrawingContext dc, IReadOnlyCollection<ShareSheetFlightAnim> flights)
    {
        foreach (var flight in flights)
        {
            float sz = flight.CurrentSize;
            if (sz <= 1f)
            {
                continue;
            }
            var c = flight.CurrentCenter;
            var rect = new Rect(c.X - sz * 0.5f, c.Y - sz * 0.5f, sz, sz);
            PaintSeededAvatar(dc, rect, flight.Person);
        }
    }

    /// <summary>Paints a crisp 16 × 16 rotating spinner arc matching <c>ArcSpinner</c>.</summary>
    public static void PaintSpinner(DrawingContext dc, Rect box, double angleRad, Color color)
    {
        float size = MathF.Min(box.Width, box.Height);
        if (size <= 2f || color.A <= 0.002f)
        {
            return;
        }
        float cx = box.X + box.Width * 0.5f;
        float cy = box.Y + box.Height * 0.5f;
        float radius = size * 0.5f - 1.5f;
        var stroke = new Stroke(1.75f, StrokeCap.Round, StrokeJoin.Round);

        ArcSpecialParts.StrokeCircle(dc, cx, cy, radius, ArcSpecialParts.WithAlpha(color, color.A * 0.24f), stroke);
        var arc = ArcSpecialParts.BuildArcPath(cx, cy, radius, angleRad, Math.PI * 1.4, segments: 32);
        dc.StrokePath(arc, color, stroke);
    }

    /// <summary>Paints the standard 24 × 24 Lucide check path <c>M20 6 9 17l-5-5</c> scaled to <paramref name="glyphSize"/>.</summary>
    public static void PaintCheckGlyph(DrawingContext dc, float cx, float cy, float glyphSize, float strokeUnits, Color color)
    {
        if (glyphSize <= 1f || color.A <= 0.002f)
        {
            return;
        }
        float unit = glyphSize / 24f;
        float sw = MathF.Max(1.1f, strokeUnits * unit);
        var pb = new PathBuilder();
        pb.MoveTo(cx + (4f - 12f) * unit, cy + (12f - 12f) * unit);
        pb.LineTo(cx + (9f - 12f) * unit, cy + (17f - 12f) * unit);
        pb.LineTo(cx + (20f - 12f) * unit, cy + (6f - 12f) * unit);
        dc.StrokePath(pb.ToPath(), color, new Stroke(sw, StrokeCap.Round, StrokeJoin.Round));
    }

    private static float Lerp(float a, float b, float t) => a + (b - a) * t;
}
