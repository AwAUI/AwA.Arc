using System;
using AwAUI;
using AwAUI.Svg;

namespace AwA.Arc.Special;

/// <summary>Responsive container layout band for <see cref="ChargeSession"/>.</summary>
internal enum ChargeSessionLayoutBand
{
    /// <summary>Card width &gt;= 640 px: curve beside 2x2 stats, 32 px padding, 72 px charge readout.</summary>
    Wide,

    /// <summary>420 px &lt; width &lt; 640 px: curve stacked above stats, 24 px padding, 52 px charge readout.</summary>
    Stacked,

    /// <summary>Card width &lt;= 420 px: tighter 16 px padding, 36 px charge readout, full-width action button.</summary>
    Compact,
}

/// <summary>
/// Geometry constants, OKLCH materials, and 1.75-stroke Lucide icons for <see cref="ChargeSession"/>
/// (1:1 port of <c>TKCode.Arc.ChargeSessionToken</c> and <c>ChargeSessionIcons</c>).
/// </summary>
internal readonly struct ChargeSessionPalette
{
    public const double SideBySideWidth = 640.0;
    public const double CompactWidth = 420.0;
    public const double CardMaxWidth = 880.0;

    public const float TitleSize = 16f;
    public const float TitleLineHeight = 17.6f;
    public const float TitleLetterSpacing = -0.48f;
    public const float BodySize = 14f;
    public const float BodyLineHeight = 19.6f;

    public const float ChargeSizeWide = 72f;
    public const float ChargeSizeStacked = 52f;
    public const float ChargeSizeCompact = 36f;

    public const float StatusIconSize = 16f;
    public const float StatusGap = 6f;

    public const float HeroTopSpaceWide = 36f;
    public const float HeroTopSpaceCompact = 32f;

    public const float HandleWidth = 64f;
    public const float HandleHeight = 44f;
    public const float PillWidth = 48f;
    public const float PillHeight = 26f;
    public const float PillHeldScale = 1.08f;

    public const float LimitLineOpacity = 0.55f;
    public const float LimitLineHeldOpacity = 0.90f;

    public const double CurveColumnWeight = 1.55;
    public const float LowerGapWide = 24f;
    public const float LowerGapStacked = 16f;
    public const float PlotAspectWide = 0.40f;
    public const float PlotAspectStacked = 0.50f;
    public const float CurveHeadGap = 8f;
    public const float AxisLabelGap = 6f;

    public const float StatGap = 2f;
    public const float StatValueSizeWide = 22f;
    public const float StatValueSizeStacked = 18f;
    public const float StatValueSizeCompact = 16f;

    public const float FooterTopSpace = 16f;
    public const float FooterColumnGap = 16f;
    public const float FooterRowGap = 12f;
    public const float HintMinWidth = 220f;

    public const float ButtonHeight = 44f;
    public const float ButtonPadX = 20f;
    public const float ButtonGap = 8f;
    public const float ButtonIconSlot = 16f;
    public const float ButtonIconSize = 14f;
    public const float ButtonPressedScale = 0.97f;

    public static readonly SvgDocument IconZap = ParseLucide(
        "M15.914 4a1.5 1.5 0 00-2.474-1.561l-9 9A1.5 1.5 0 005.5 14h4.002a.5.5 0 01.471.666L8.086 20a1.5 1.5 0 002.475 1.56l9-9A1.5 1.5 0 0018.5 10h-3.997a.5.5 0 01-.472-.667z");

    public static readonly SvgDocument IconSquare = ParseLucide(
        "M5 3h14a2 2 0 0 1 2 2v14a2 2 0 0 1 -2 2h-14a2 2 0 0 1 -2 -2v-14a2 2 0 0 1 2 -2z");

    public static readonly SvgDocument IconRotateCcw = ParseLucide(
        "M3 12a9 9 0 1 0 9-9 9.75 9.75 0 0 0-6.74 2.74L3 8 M3 3v5h5");

    public static readonly SvgDocument IconBatteryFull = ParseLucide(
        "M10 10v4 M14 10v4 M22 14v-4 M6 10v4 M4 6h12a2 2 0 0 1 2 2v8a2 2 0 0 1 -2 2h-12a2 2 0 0 1 -2 -2v-8a2 2 0 0 1 2 -2z");

    public Color Accent { get; init; }
    public Color Foreground { get; init; }
    public Color Background { get; init; }
    public Color Surface { get; init; }
    public Color SurfaceRaised { get; init; }
    public Color SurfaceMuted { get; init; }
    public Color TextSecondary { get; init; }
    public Color TextMuted { get; init; }
    public Color Border { get; init; }
    public Color BorderSubtle { get; init; }
    public Color BorderStrong { get; init; }
    public Color FocusRing { get; init; }
    public Color SolidHoverFill { get; init; }

    public Color MetalStop0 { get; init; }
    public Color MetalStop1 { get; init; }
    public Color MetalStop2 { get; init; }
    public Color MetalStop3 { get; init; }
    public Color MetalStop4 { get; init; }
    public Color MetalEdge { get; init; }
    public Color ScreenFill { get; init; }
    public Color HolsterFill { get; init; }
    public Color CableFill { get; init; }
    public Color ShellFill { get; init; }
    public Color ShellEdge { get; init; }
    public Color WellFill { get; init; }
    public Color BeyondTint { get; init; }
    public Color SheenStroke { get; init; }
    public Color CurveBeyondTint { get; init; }

    public float RadiusControl { get; init; }
    public float RadiusStats { get; init; }

    public static ChargeSessionPalette Resolve(ArcDesignTokens tokens, Color? accentOverride)
    {
        bool dark = tokens.IsDark;
        Color screen = dark ? tokens.Background : Gray(0.252);
        Color holster = Oklch.WithAlpha(screen, screen.A * 0.85);
        float radiusControl = (float)tokens.RadiusControl;
        float radiusStats = (float)Math.Round(22.0 * (tokens.RadiusSurface / 34.0), 2);

        return new ChargeSessionPalette
        {
            Accent = accentOverride ?? tokens.Accent,
            Foreground = tokens.Foreground,
            Background = tokens.Background,
            Surface = tokens.Surface,
            SurfaceRaised = tokens.SurfaceRaised,
            SurfaceMuted = tokens.SurfaceMuted,
            TextSecondary = tokens.TextSecondary,
            TextMuted = tokens.TextMuted,
            Border = tokens.Border,
            BorderSubtle = tokens.BorderSubtle,
            BorderStrong = tokens.BorderStrong,
            FocusRing = tokens.FocusRing,
            SolidHoverFill = Oklch.MixOklab(tokens.Foreground, tokens.Background, 0.12),

            MetalStop0 = dark ? Gray(0.319) : Gray(0.915),
            MetalStop1 = dark ? Gray(0.379) : Gray(0.9745),
            MetalStop2 = dark ? Gray(0.304) : Gray(0.898),
            MetalStop3 = dark ? Gray(0.357) : Gray(0.9575),
            MetalStop4 = dark ? Gray(0.312) : Gray(0.881),
            MetalEdge = dark ? Oklch.WithAlpha(Gray(0.96), 0.12) : Oklch.WithAlpha(Color.Black, 0.16),
            ScreenFill = screen,
            HolsterFill = holster,
            CableFill = dark ? Gray(0.364) : Gray(0.8725),
            ShellFill = dark ? Gray(0.24) : tokens.SurfaceRaised,
            ShellEdge = dark ? Oklch.WithAlpha(Color.White, 0.20) : Oklch.WithAlpha(Color.Black, 0.22),
            WellFill = dark ? Gray(0.288) : Gray(0.9366),
            BeyondTint = dark ? Oklch.WithAlpha(Color.White, 0.06) : Oklch.WithAlpha(Color.Black, 0.07),
            SheenStroke = dark ? Oklch.WithAlpha(Color.White, 0.12) : Color.Transparent,
            CurveBeyondTint = dark ? Oklch.WithAlpha(Color.White, 0.03) : Oklch.WithAlpha(Color.Black, 0.03),

            RadiusControl = radiusControl,
            RadiusStats = radiusStats,
        };
    }

    public static ChargeSessionLayoutBand BandForWidth(double width)
    {
        if (width <= 0.0 || width >= SideBySideWidth)
        {
            return ChargeSessionLayoutBand.Wide;
        }
        return width <= CompactWidth ? ChargeSessionLayoutBand.Compact : ChargeSessionLayoutBand.Stacked;
    }

    private static Color Gray(double lightness) => Oklch.ToColor(lightness, 0.0, 0.0);

    private static SvgDocument ParseLucide(string pathData)
        => SvgDocument.Parse(
            "<svg xmlns=\"http://www.w3.org/2000/svg\" width=\"24\" height=\"24\" viewBox=\"0 0 24 24\" " +
            "fill=\"none\" stroke=\"currentColor\" stroke-width=\"1.75\" stroke-linecap=\"round\" stroke-linejoin=\"round\">" +
            $"<path d=\"{pathData}\"/></svg>");
}
