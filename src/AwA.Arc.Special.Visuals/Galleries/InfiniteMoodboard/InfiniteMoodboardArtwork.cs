using System;
using System.Collections.Generic;
using AwAUI;
using AwAUI.Graphics;

namespace AwA.Arc.Special;

/// <summary>
/// Editorial procedural artwork renderer and default curated studies for <see cref="InfiniteMoodboard"/>
/// (1:1 port of <c>TKCode.Arc.MoodboardArtworkView</c> and <c>ArcGallery</c>'s 12 editorial studies).
/// </summary>
internal static class InfiniteMoodboardArtwork
{
    private static readonly Stroke s_frameStroke = new(1f);

    /// <summary>
    /// The twelve official curated editorial studies from <c>ArcGallery/Demos/Galleries/InfiniteMoodboard/Preview.axaml.cs</c>.
    /// </summary>
    public static IReadOnlyList<MoodboardItem> CreateEditorialStudies() =>
    [
        new MoodboardItem
        {
            Id = "kiln-glaze",
            Title = "Kiln glaze No. 4",
            Caption = "Stoneware test tile fired in reduction at 1,280 °C.",
            AccentColor = Color.FromRgb(0xC9, 0x6A, 0x4B),
            AspectRatio = 0.78,
        },
        new MoodboardItem
        {
            Id = "harbour-dusk",
            Title = "Harbour dusk",
            Caption = "Sodium streetlamps reflecting across slack tide.",
            AccentColor = Color.FromRgb(0x2E, 0x4A, 0x7D),
            AspectRatio = 1.48,
        },
        new MoodboardItem
        {
            Id = "limestone-arcade",
            Title = "Limestone arcade",
            Caption = "Afternoon shadows cutting across a cloister colonnade.",
            AccentColor = Color.FromRgb(0xC9, 0xA9, 0x7E),
            AspectRatio = 0.72,
        },
        new MoodboardItem
        {
            Id = "glasshouse-ferns",
            Title = "Glasshouse ferns",
            Caption = "Condensation on cast-iron ribs after morning misting.",
            AccentColor = Color.FromRgb(0x3D, 0x7A, 0x68),
            AspectRatio = 1.32,
        },
        new MoodboardItem
        {
            Id = "raw-linen",
            Title = "Raw linen drape",
            Caption = "Unbleached flax weave studied under raking north light.",
            AccentColor = Color.FromRgb(0xB8, 0x9F, 0x8D),
            AspectRatio = 1.0,
        },
        new MoodboardItem
        {
            Id = "exhibition-proof",
            Title = "Exhibition proof",
            Caption = "Two-plate risograph test in vermillion and warm black.",
            AccentColor = Color.FromRgb(0xD9, 0x4E, 0x3B),
            AspectRatio = 0.75,
        },
        new MoodboardItem
        {
            Id = "salt-pan",
            Title = "Salt pan geometry",
            Caption = "Evaporation basins photographed under low winter sun.",
            AccentColor = Color.FromRgb(0x5C, 0x8A, 0xA6),
            AspectRatio = 1.56,
        },
        new MoodboardItem
        {
            Id = "ochre-courtyard",
            Title = "Ochre courtyard",
            Caption = "Limewash facade weathered by forty coastal summers.",
            AccentColor = Color.FromRgb(0xD4, 0x9B, 0x3E),
            AspectRatio = 0.82,
        },
        new MoodboardItem
        {
            Id = "stage-drapery",
            Title = "Stage drapery",
            Caption = "Heavy wool-velvet folds in an empty rehearsal hall.",
            AccentColor = Color.FromRgb(0x7A, 0x49, 0x78),
            AspectRatio = 1.25,
        },
        new MoodboardItem
        {
            Id = "basalt-steps",
            Title = "Basalt sea steps",
            Caption = "Wet volcanic stone descending quietly into the cove.",
            AccentColor = Color.FromRgb(0x4A, 0x55, 0x68),
            AspectRatio = 0.74,
        },
        new MoodboardItem
        {
            Id = "rose-terrazzo",
            Title = "Rose terrazzo",
            Caption = "Crushed Verona marble cast in pale hydraulic cement.",
            AccentColor = Color.FromRgb(0xC9, 0x7B, 0x84),
            AspectRatio = 1.38,
        },
        new MoodboardItem
        {
            Id = "cedar-louvres",
            Title = "Cedar louvres",
            Caption = "Quarter-sawn timber slats filtering steep noon sun.",
            AccentColor = Color.FromRgb(0x9C, 0x63, 0x41),
            AspectRatio = 1.0,
        },
    ];

    /// <summary>
    /// Paints <paramref name="item"/> inside <paramref name="bounds"/> (already clipped to the rounded card):
    /// renders <see cref="MoodboardItem.Image"/> with UniformToFill cropping, or custom <see cref="MoodboardItem.Painter"/>,
    /// or the OKLCH editorial gradient + geometric motif composition from <c>TKCode.Arc</c>.
    /// </summary>
    public static void Paint(
        DrawingContext dc,
        Rect bounds,
        MoodboardItem item,
        int visibleIndex,
        ArcDesignTokens tokens)
    {
        if (bounds.Width <= 0.5f || bounds.Height <= 0.5f)
        {
            return;
        }

        if (item.Image is { Width: > 0, Height: > 0 } bmp)
        {
            PaintBitmapCover(dc, bounds, bmp);
            return;
        }

        if (item.Painter is { } customPainter)
        {
            customPainter(dc, bounds);
            return;
        }

        int seed = item.StableSeed(visibleIndex);
        bool isDark = tokens.IsDark;
        Color surface = tokens.SurfaceMuted;

        Color baseColor;
        if (item.AccentColor is { } accent)
        {
            baseColor = accent;
        }
        else
        {
            Color series = (seed % 4) switch
            {
                0 => tokens.Series1,
                1 => tokens.Series2,
                2 => tokens.Series3,
                _ => tokens.Series4,
            };
            if (series.A <= 0.001f)
            {
                double hue = (seed * 47.0 + 18.0) % 360.0;
                baseColor = Oklch.ToColor(isDark ? 0.56 : 0.66, 0.13, hue);
            }
            else
            {
                var (sl, sc, sh) = Oklch.FromColor(series);
                double shiftedHue = (sh + ((seed >> 3) % 7) * 28.0) % 360.0;
                baseColor = Oklch.ToColor(
                    Math.Clamp(sl, isDark ? 0.42 : 0.54, isDark ? 0.68 : 0.78),
                    Math.Clamp(sc, 0.07, 0.16),
                    shiftedHue);
            }
        }

        var (bl, bc, bh) = Oklch.FromColor(baseColor);
        Color c1 = Oklch.ToColor(
            Math.Clamp(isDark ? bl * 0.72 : bl * 0.92 + 0.06, 0.24, 0.86),
            Math.Clamp(bc * 0.95, 0.04, 0.17),
            bh);
        Color c2 = Oklch.ToColor(
            Math.Clamp(isDark ? bl * 0.42 : bl * 0.76, 0.15, 0.72),
            Math.Clamp(bc * 1.05, 0.05, 0.19),
            (bh + 34.0) % 360.0);
        Color highlight = Oklch.ToColor(
            Math.Clamp(isDark ? bl + 0.22 : Math.Min(0.95, bl + 0.18), 0.55, 0.96),
            Math.Clamp(bc * 0.72, 0.03, 0.14),
            (bh + 318.0) % 360.0);
        Color blendedBase = Oklch.MixOklab(c1, surface, isDark ? 0.12 : 0.10);

        float x0 = bounds.X;
        float y0 = bounds.Y;
        float w = bounds.Width;
        float h = bounds.Height;

        var (startPt, endPt) = ((seed >> 2) & 3) switch
        {
            0 => (new Point(x0, y0), new Point(x0 + w, y0 + h)),
            1 => (new Point(x0 + w, y0), new Point(x0, y0 + h)),
            2 => (new Point(x0 + w * 0.15f, y0), new Point(x0 + w * 0.85f, y0 + h)),
            _ => (new Point(x0, y0 + h * 0.2f), new Point(x0 + w, y0 + h * 0.8f)),
        };

        var baseGrad = new LinearGradientBrush(
            startPt,
            endPt,
            [new GradientStop(0f, blendedBase), new GradientStop(1f, c2)]);
        dc.FillRect(bounds, new Paint(baseGrad));

        float gx = x0 + (float)(0.22 + ((seed >> 6) % 56) / 100.0) * w;
        float gy = y0 + (float)(0.20 + ((seed >> 11) % 54) / 100.0) * h;
        float glowR = MathF.Max(w, h) * 0.68f;
        var glowBrush = new RadialGradientBrush(
            new Point(gx, gy),
            glowR,
            [
                new GradientStop(0f, Oklch.WithAlpha(highlight, isDark ? 0.34 : 0.42)),
                new GradientStop(1f, Oklch.WithAlpha(highlight, 0.0)),
            ]);
        dc.FillRect(bounds, new Paint(glowBrush));

        Color shapeFill = Oklch.WithAlpha(highlight, isDark ? 0.16 : 0.22);
        Color accentShapeFill = Oklch.WithAlpha(c2, isDark ? 0.30 : 0.24);
        float minDim = MathF.Min(w, h);

        switch (seed & 3)
        {
            case 0:
            {
                float r = minDim * 0.28f;
                dc.FillCircle(new Point(x0 + w * 0.68f, y0 + h * 0.34f), r, shapeFill);
                dc.FillRoundRect(
                    new RoundRect(new Rect(x0 + w * 0.10f, y0 + h * 0.66f, w * 0.80f, h * 0.22f), minDim * 0.06f),
                    accentShapeFill);
                break;
            }
            case 1:
            {
                float archW = w * 0.52f;
                float archH = h * 0.64f;
                dc.FillRoundRect(
                    new RoundRect(
                        new Rect(x0 + w * 0.24f, y0 + h * 0.24f, archW, archH),
                        archW * 0.5f,
                        archW * 0.5f,
                        4f,
                        4f),
                    shapeFill);
                float orbR = minDim * 0.14f;
                dc.FillCircle(new Point(x0 + w * 0.74f, y0 + h * 0.24f), orbR, accentShapeFill);
                break;
            }
            case 2:
            {
                float rOuter = minDim * 0.34f;
                float rInner = rOuter * 0.55f;
                dc.FillCircle(new Point(x0 + w * 0.5f, y0 + h * 0.48f), rOuter, shapeFill);
                dc.FillCircle(new Point(x0 + w * 0.56f, y0 + h * 0.44f), rInner, accentShapeFill);
                break;
            }
            default:
            {
                dc.FillRoundRect(
                    new RoundRect(new Rect(x0 + w * 0.12f, y0 + h * 0.14f, w * 0.44f, h * 0.72f), minDim * 0.05f),
                    shapeFill);
                float orbR = minDim * 0.20f;
                dc.FillCircle(new Point(x0 + w * 0.72f, y0 + h * 0.62f), orbR, accentShapeFill);
                break;
            }
        }

        if (w > 24f && h > 24f)
        {
            float inset = MathF.Max(8f, minDim * 0.06f);
            var innerRect = bounds.Inflate(-inset);
            if (innerRect.Width > 2f && innerRect.Height > 2f)
            {
                Color frameColor = Oklch.WithAlpha(Color.White, isDark ? 0.14 : 0.26);
                dc.StrokeRoundRect(
                    new RoundRect(innerRect, MathF.Max(4f, inset * 0.45f)),
                    frameColor,
                    s_frameStroke);
            }
        }
    }

    private static void PaintBitmapCover(DrawingContext dc, Rect bounds, Bitmap bmp)
    {
        float srcW = bmp.Width;
        float srcH = bmp.Height;
        float dstRatio = bounds.Width / bounds.Height;
        float srcRatio = srcW / srcH;

        Rect srcRect;
        if (srcRatio > dstRatio)
        {
            float cropW = srcH * dstRatio;
            srcRect = new Rect((srcW - cropW) * 0.5f, 0f, cropW, srcH);
        }
        else
        {
            float cropH = srcW / dstRatio;
            srcRect = new Rect(0f, (srcH - cropH) * 0.5f, srcW, cropH);
        }
        dc.DrawImage(bmp, srcRect, bounds, ImageSampling.Linear, 1f);
    }
}
