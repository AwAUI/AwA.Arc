using AwAUI;
using AwAUI.Graphics;

namespace AwA.Arc.Special;

/// <summary>
/// Resolved Oklch metallic rim, peg, hub, pointer, slice, and shadow tokens for <see cref="PrizeWheel"/>,
/// matching official Arc <c>PrizeWheelToken.CalculateTokenValues(bool isDarkMode)</c> 1:1.
/// </summary>
internal sealed class PrizeWheelPalette
{
    public required Color SliceFill { get; init; }
    public required Color SliceAlternate { get; init; }
    public required Color FeaturedFill { get; init; }
    public required Color FeaturedLabel { get; init; }
    public required Color LabelColor { get; init; }
    public required Color MutedColor { get; init; }
    public required Color Accent { get; init; }
    public required Color AccentForeground { get; init; }
    public required Color Divider { get; init; }
    public required Color Edge { get; init; }
    public required Color RimColor { get; init; }
    public required Color RimSheenStart { get; init; }
    public required Color RimSheenEnd { get; init; }
    public required Color OuterHairline { get; init; }
    public required Color PegFill { get; init; }
    public required Color PegStroke { get; init; }
    public required Color PegHighlight { get; init; }
    public required Color PointerStroke { get; init; }
    public required Color HubTop { get; init; }
    public required Color HubMiddle { get; init; }
    public required Color HubBottom { get; init; }
    public required Color HubForeground { get; init; }
    public required BoxShadow[] WheelShadows { get; init; }
    public required BoxShadow[] HubOuterShadows { get; init; }
    public required BoxShadow[] HubInsetShadows { get; init; }
    public required string CardShadowCss { get; init; }

    public static PrizeWheelPalette Resolve(ArcDesignTokens tokens, Color? accentOverride)
    {
        bool dark = tokens.IsDark;
        Color accent = accentOverride ?? tokens.Accent;
        Color accentFg = tokens.AccentForeground;
        Color sliceFill = tokens.SurfaceRaised;
        Color sliceAlt = dark
            ? Oklch.MixOklab(tokens.SurfaceRaised, tokens.Background, 0.55)
            : tokens.SurfaceMuted;

        Color featuredFill = Oklch.MixOklab(sliceFill, accent, 0.16);
        Color featuredLabel = Oklch.MixOklab(tokens.Foreground, accent, 0.78);

        if (dark)
        {
            return new PrizeWheelPalette
            {
                SliceFill = sliceFill,
                SliceAlternate = sliceAlt,
                FeaturedFill = featuredFill,
                FeaturedLabel = featuredLabel,
                LabelColor = tokens.TextSecondary,
                MutedColor = tokens.TextMuted,
                Accent = accent,
                AccentForeground = accentFg,
                Divider = tokens.Border,
                Edge = tokens.BorderStrong,
                RimColor = Oklch.ToColor(0.33, 0.005, 260),
                RimSheenStart = Oklch.WithAlpha(Color.White, 0.22),
                RimSheenEnd = Oklch.WithAlpha(Color.White, 0.08),
                OuterHairline = Oklch.WithAlpha(Color.White, 0.10),
                PegFill = Oklch.ToColor(0.78, 0.004, 260),
                PegStroke = Oklch.WithAlpha(Color.Black, 0.50),
                PegHighlight = Oklch.WithAlpha(Color.White, 0.45),
                PointerStroke = Oklch.WithAlpha(Color.Black, 0.45),
                HubTop = Oklch.ToColor(0.34, 0.005, 260),
                HubMiddle = Oklch.ToColor(0.25, 0.004, 260),
                HubBottom = Oklch.ToColor(0.30, 0.005, 260),
                HubForeground = Oklch.ToColor(0.955, 0.004, 260),
                WheelShadows =
                [
                    new BoxShadow(0f, 1f, 2f, 0f, Oklch.WithAlpha(Color.Black, 0.40)),
                    new BoxShadow(0f, 30f, 60f, -28f, Oklch.WithAlpha(Color.Black, 0.70)),
                ],
                HubOuterShadows =
                [
                    new BoxShadow(0f, 1f, 2f, 0f, Oklch.WithAlpha(Color.Black, 0.12)),
                    new BoxShadow(0f, 10f, 20f, -10f, Oklch.WithAlpha(Color.Black, 0.35)),
                ],
                HubInsetShadows =
                [
                    new BoxShadow(0f, 0f, 0f, 1f, Oklch.WithAlpha(Color.White, 0.10), inset: true),
                    new BoxShadow(0f, 1f, 0f, 0f, Oklch.WithAlpha(Color.White, 0.08), inset: true),
                ],
                CardShadowCss = "0 22px 55px 0 rgba(0, 0, 0, 0.34)",
            };
        }

        return new PrizeWheelPalette
        {
            SliceFill = sliceFill,
            SliceAlternate = sliceAlt,
            FeaturedFill = featuredFill,
            FeaturedLabel = featuredLabel,
            LabelColor = tokens.TextSecondary,
            MutedColor = tokens.TextMuted,
            Accent = accent,
            AccentForeground = accentFg,
            Divider = tokens.Border,
            Edge = tokens.BorderStrong,
            RimColor = Oklch.ToColor(0.885, 0.004, 260),
            RimSheenStart = Oklch.WithAlpha(Color.White, 0.85),
            RimSheenEnd = Oklch.WithAlpha(Color.White, 0.35),
            OuterHairline = Oklch.WithAlpha(Color.Black, 0.14),
            PegFill = Oklch.ToColor(0.97, 0.002, 260),
            PegStroke = Oklch.WithAlpha(Color.Black, 0.28),
            PegHighlight = Oklch.WithAlpha(Color.White, 0.80),
            PointerStroke = Oklch.WithAlpha(Color.Black, 0.14),
            HubTop = Oklch.ToColor(0.975, 0.002, 260),
            HubMiddle = Oklch.ToColor(0.905, 0.004, 260),
            HubBottom = Oklch.ToColor(0.95, 0.003, 260),
            HubForeground = Oklch.ToColor(0.26, 0.012, 260),
            WheelShadows =
            [
                new BoxShadow(0f, 1f, 2f, 0f, Oklch.WithAlpha(Color.Black, 0.06)),
                new BoxShadow(0f, 30f, 60f, -28f, Oklch.WithAlpha(Color.Black, 0.32)),
                new BoxShadow(0f, 12f, 24f, -16f, Oklch.WithAlpha(Color.Black, 0.16)),
            ],
            HubOuterShadows =
            [
                new BoxShadow(0f, 1f, 2f, 0f, Oklch.WithAlpha(Color.Black, 0.12)),
                new BoxShadow(0f, 10f, 20f, -10f, Oklch.WithAlpha(Color.Black, 0.35)),
            ],
            HubInsetShadows =
            [
                new BoxShadow(0f, 0f, 0f, 1f, Oklch.WithAlpha(Color.Black, 0.08), inset: true),
                new BoxShadow(0f, 1f, 0f, 0f, Oklch.WithAlpha(Color.White, 0.95), inset: true),
            ],
            CardShadowCss = "0 20px 48px 0 rgba(0, 0, 0, 0.105), 0 3px 10px 0 rgba(0, 0, 0, 0.045)",
        };
    }
}
