using System;
using System.Collections.Generic;
using System.Numerics;
using AwAUI;
using AwAUI.Graphics;

namespace AwA.Arc;

/// <summary>
/// Zero-layout-thrash retained <see cref="DrawingSurface"/> renderer for all concurrent airborne
/// <see cref="CartFlyFlight"/> copies in viewport coordinates.
/// </summary>
internal static class CartFlyFlightRenderer
{
    private static readonly Stroke s_rimStroke = new(1f);

    public static void PaintFlights(
        DrawingContext dc,
        IReadOnlyList<CartFlyFlight> flights,
        bool isDark)
    {
        if (flights.Count == 0)
        {
            return;
        }

        for (int i = 0; i < flights.Count; i++)
        {
            var flight = flights[i];
            var sample = flight.Evaluate();
            if (sample.Opacity <= 0.005f || sample.Width <= 0.5f || sample.Height <= 0.5f)
            {
                continue;
            }

            float halfW = sample.Width * 0.5f;
            float halfH = sample.Height * 0.5f;
            var localRect = new Rect(-halfW, -halfH, sample.Width, sample.Height);
            var chipShape = new RoundRect(localRect, sample.CornerRadius);

            dc.Save();
            try
            {
                float rad = sample.TiltDeg * (MathF.PI / 180f);
                var xform = Matrix3x2.CreateRotation(rad) * Matrix3x2.CreateTranslation(sample.CenterX, sample.CenterY);
                dc.Transform(xform);

                // 1. Growing contact shadow (scales with lift and fades cleanly on tuck-in)
                float shadowAlpha = sample.ShadowAlpha * sample.Opacity * (isDark ? 1.55f : 1.0f);
                if (shadowAlpha > 0.004f)
                {
                    var shadowColor = new Color(0f, 0f, 0f, Math.Clamp(shadowAlpha, 0f, 0.55f));
                    dc.DrawBoxShadow(chipShape, new BoxShadow(0f, sample.ShadowOffsetY, sample.ShadowBlur, 0f, shadowColor));
                }

                // 2. Clipped product photo (captured snapshot or deterministic procedural chip fallback)
                dc.Save();
                try
                {
                    dc.ClipRoundRect(chipShape);

                    if (flight.Snapshot is { IsDisposed: false } bmp && bmp.Width > 0 && bmp.Height > 0)
                    {
                        var norm = sample.NormalizedSourceCrop;
                        var srcRect = new Rect(
                            norm.X * bmp.Width,
                            norm.Y * bmp.Height,
                            MathF.Max(1f, norm.Width * bmp.Width),
                            MathF.Max(1f, norm.Height * bmp.Height));
                        dc.DrawImage(bmp, srcRect, localRect, ImageSampling.Linear, sample.Opacity);
                    }
                    else
                    {
                        PaintProceduralChipFallback(dc, localRect, flight.Name, isDark, sample.Opacity);
                    }
                }
                finally
                {
                    dc.Restore();
                }

                // 3. Subtle specular edge rim so the chip stays legible over both light & dark surfaces
                Color rimColor = isDark
                    ? new Color(1f, 1f, 1f, 0.16f * sample.Opacity)
                    : new Color(0f, 0f, 0f, 0.09f * sample.Opacity);
                dc.StrokeRoundRect(new RoundRect(localRect.Inflate(-0.5f), MathF.Max(0f, sample.CornerRadius - 0.5f)), rimColor, s_rimStroke);
            }
            finally
            {
                dc.Restore();
            }
        }
    }

    private static void PaintProceduralChipFallback(
        DrawingContext dc,
        Rect rect,
        string? name,
        bool isDark,
        float opacity)
    {
        double hue = ComputeSeedHue(name);
        Color baseColor = isDark
            ? Oklch.ToColor(0.36, 0.07, hue)
            : Oklch.ToColor(0.88, 0.055, hue);
        Color accentColor = isDark
            ? Oklch.ToColor(0.54, 0.09, (hue + 24.0) % 360.0)
            : Oklch.ToColor(0.72, 0.08, (hue + 24.0) % 360.0);

        dc.FillRect(rect, new Color(baseColor.R, baseColor.G, baseColor.B, opacity));

        // Soft geometric motif inside the chip via GPU analytic SDF (zero PathBuilder allocation)
        float r = MathF.Min(rect.Width, rect.Height) * 0.28f;
        float dotCx = rect.X + rect.Width * 0.5f;
        float dotCy = rect.Y + rect.Height * 0.46f;
        dc.FillRoundRect(
            new RoundRect(new Rect(dotCx - r, dotCy - r, r * 2f, r * 2f), r),
            new Color(accentColor.R, accentColor.G, accentColor.B, 0.65f * opacity));

        float bandH = MathF.Max(2f, rect.Height * 0.14f);
        var band = new Rect(rect.X + rect.Width * 0.22f, rect.Bottom - rect.Height * 0.24f, rect.Width * 0.56f, bandH);
        dc.FillRoundRect(new RoundRect(band, bandH * 0.5f), new Color(1f, 1f, 1f, (isDark ? 0.22f : 0.45f) * opacity));
    }

    private static double ComputeSeedHue(string? seed)
    {
        if (string.IsNullOrWhiteSpace(seed)) return 42.0;
        uint hash = 2166136261u;
        for (int i = 0; i < seed.Length; i++)
        {
            hash ^= seed[i];
            hash *= 16777619u;
        }
        return hash % 360u;
    }
}
