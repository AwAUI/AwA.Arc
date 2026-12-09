using System;
using AwAUI;
using AwAUI.Graphics;

namespace AwA.Arc.Special;

/// <summary>
/// Geometry constants and brushed-steel light/dark color palette for <see cref="PadlockToggle"/>,
/// ported 1:1 from <c>TKCode.Arc.PadlockToggleToken</c> and <c>PadlockToggle.Render.cs</c>.
/// </summary>
internal readonly struct PadlockTogglePalette
{
    public const double DefaultSize = 132.0;
    public const double MinSize = 48.0;
    public const double MaxSize = 360.0;
    public const double CaptionGap = 14.0;
    public const double DescriptionGap = 4.0;
    public const double LabelFontSize = 15.0;
    public const double DescriptionFontSize = 13.0;
    public const double DescriptionMaxWidth = 260.0;
    public const float DisabledOpacity = 0.52f;
    public const float FocusRingOutset = 6f;
    public const float FocusRingRadius = 24f;

    public const double ContainerWidthFraction = 0.56;
    public const double TopRoomRatio = 0.76;
    public const double BodyHeightRatio = 0.84;
    public const double BottomRoomRatio = 0.10;
    public const double StageHeightRatio = TopRoomRatio + BodyHeightRatio + BottomRoomRatio;
    public const double BodyRadiusRatio = 0.21;
    public const double ShackleHalfSpan = 0.255;
    public const double ShackleThickness = 0.142;
    public const double ShackleLockedStraight = 0.17;
    public const double ShackleLift = 0.23;
    public const double PerspectiveDepth = 3.6;

    public bool IsDark { get; init; }
    public double BrushOpacity { get; init; }
    public Color BodyLight { get; init; }
    public Color BodyMid { get; init; }
    public Color BodyDark { get; init; }
    public Color BodyEdge { get; init; }
    public Color BevelHighlight { get; init; }
    public Color BevelShadow { get; init; }
    public Color ChamferLight { get; init; }
    public Color ChamferShadow { get; init; }
    public Color Streak { get; init; }
    public Color StreakFocus { get; init; }
    public Color Glint { get; init; }
    public Color ContactShadow { get; init; }

    public Color ShackleHigh { get; init; }
    public Color ShackleMid { get; init; }
    public Color ShackleLow { get; init; }
    public Color ShackleEdge { get; init; }
    public Color ShackleSpecular { get; init; }

    public Color CollarLight { get; init; }
    public Color CollarDark { get; init; }
    public Color SocketWell { get; init; }
    public Color SocketRim { get; init; }

    public Color KeyholeRecessTop { get; init; }
    public Color KeyholeRecessBottom { get; init; }
    public Color KeyholeRimShadow { get; init; }
    public Color KeyholeRimHighlight { get; init; }
    public Color DefaultKeyholeAccent { get; init; }
    public Color ResolvedAccent { get; init; }

    public BoxShadow BodyShadowPrimary { get; init; }
    public BoxShadow BodyShadowSecondary { get; init; }

    public static Color ResolveKeyholeAccent(Color? explicitAccent, Color themeAccent, Color defaultBlue)
    {
        if (explicitAccent.HasValue)
        {
            return explicitAccent.Value;
        }
        var (_, chroma, _) = Oklch.FromColor(themeAccent);
        if (chroma > 0.025)
        {
            return themeAccent;
        }
        return defaultBlue;
    }

    public static PadlockTogglePalette Create(bool isDarkMode, ArcDesignTokens tokens, Color? explicitAccent)
    {
        if (isDarkMode)
        {
            var defaultBlue = Oklch.ToColor(0.71, 0.18, 252);
            return new PadlockTogglePalette
            {
                IsDark = true,
                BrushOpacity = 0.24,
                BodyLight = Oklch.ToColor(0.465, 0.005, 250),
                BodyMid = Oklch.ToColor(0.365, 0.005, 250),
                BodyDark = Oklch.ToColor(0.275, 0.006, 250),
                BodyEdge = Oklch.ToColor(1, 0, 0, 0.14),
                BevelHighlight = Oklch.ToColor(1, 0, 0, 0.30),
                BevelShadow = Oklch.ToColor(0, 0, 0, 0.60),
                ChamferLight = Oklch.ToColor(1, 0, 0, 0.26),
                ChamferShadow = Oklch.ToColor(0, 0, 0, 0.48),
                Streak = Oklch.ToColor(1, 0, 0, 0.20),
                StreakFocus = Oklch.ToColor(1, 0, 0, 0.42),
                Glint = Oklch.ToColor(1, 0, 0, 0.58),
                ContactShadow = Oklch.WithAlpha(tokens.Scrim, 0.72),
                ShackleHigh = Oklch.ToColor(0.89, 0.003, 250),
                ShackleMid = Oklch.ToColor(0.60, 0.005, 250),
                ShackleLow = Oklch.ToColor(0.33, 0.006, 250),
                ShackleEdge = Oklch.ToColor(0.14, 0.005, 250, 0.85),
                ShackleSpecular = Oklch.ToColor(1, 0, 0, 0.68),
                CollarLight = Oklch.ToColor(0.68, 0.004, 250),
                CollarDark = Oklch.ToColor(0.24, 0.005, 250),
                SocketWell = Oklch.ToColor(0.09, 0.004, 250),
                SocketRim = Oklch.ToColor(1, 0, 0, 0.17),
                KeyholeRecessTop = Oklch.ToColor(0.10, 0.004, 250),
                KeyholeRecessBottom = Oklch.ToColor(0.18, 0.005, 250),
                KeyholeRimShadow = Oklch.ToColor(0, 0, 0, 0.72),
                KeyholeRimHighlight = Oklch.ToColor(1, 0, 0, 0.19),
                DefaultKeyholeAccent = defaultBlue,
                ResolvedAccent = ResolveKeyholeAccent(explicitAccent, tokens.Accent, defaultBlue),
                BodyShadowPrimary = new BoxShadow(0f, 12f, 28f, -4f, Color.FromRgba(0x00, 0x00, 0x00, 0x99)),
                BodyShadowSecondary = new BoxShadow(0f, 3f, 8f, -1f, Color.FromRgba(0x00, 0x00, 0x00, 0x7A)),
            };
        }
        else
        {
            var defaultBlue = Oklch.ToColor(0.58, 0.21, 256);
            return new PadlockTogglePalette
            {
                IsDark = false,
                BrushOpacity = 0.32,
                BodyLight = Oklch.ToColor(0.955, 0.003, 250),
                BodyMid = Oklch.ToColor(0.885, 0.004, 250),
                BodyDark = Oklch.ToColor(0.795, 0.005, 250),
                BodyEdge = Oklch.ToColor(0.30, 0.009, 250, 0.22),
                BevelHighlight = Oklch.ToColor(1, 0, 0, 0.94),
                BevelShadow = Oklch.ToColor(0.24, 0.01, 250, 0.24),
                ChamferLight = Oklch.ToColor(1, 0, 0, 0.80),
                ChamferShadow = Oklch.ToColor(0.42, 0.007, 250, 0.28),
                Streak = Oklch.ToColor(1, 0, 0, 0.62),
                StreakFocus = Oklch.ToColor(1, 0, 0, 0.90),
                Glint = Oklch.ToColor(1, 0, 0, 0.94),
                ContactShadow = Oklch.WithAlpha(tokens.Foreground, 0.22),
                ShackleHigh = Oklch.ToColor(0.992, 0.001, 250),
                ShackleMid = Oklch.ToColor(0.81, 0.004, 250),
                ShackleLow = Oklch.ToColor(0.54, 0.006, 250),
                ShackleEdge = Oklch.ToColor(0.32, 0.008, 250, 0.52),
                ShackleSpecular = Oklch.ToColor(1, 0, 0, 0.92),
                CollarLight = Oklch.ToColor(0.95, 0.002, 250),
                CollarDark = Oklch.ToColor(0.55, 0.006, 250),
                SocketWell = Oklch.ToColor(0.20, 0.008, 250),
                SocketRim = Oklch.ToColor(1, 0, 0, 0.76),
                KeyholeRecessTop = Oklch.ToColor(0.20, 0.007, 250),
                KeyholeRecessBottom = Oklch.ToColor(0.33, 0.008, 250),
                KeyholeRimShadow = Oklch.ToColor(0.16, 0.01, 250, 0.44),
                KeyholeRimHighlight = Oklch.ToColor(1, 0, 0, 0.88),
                DefaultKeyholeAccent = defaultBlue,
                ResolvedAccent = ResolveKeyholeAccent(explicitAccent, tokens.Accent, defaultBlue),
                BodyShadowPrimary = new BoxShadow(0f, 10f, 24f, -4f, Color.FromRgba(0x10, 0x15, 0x20, 0x33)),
                BodyShadowSecondary = new BoxShadow(0f, 2f, 7f, -1f, Color.FromRgba(0x10, 0x15, 0x20, 0x24)),
            };
        }
    }

    public static double ComputeLockWidth(double requestedSize, double availableWidth)
    {
        double requested = CoerceSize(requestedSize);
        if (double.IsInfinity(availableWidth) || double.IsNaN(availableWidth) || availableWidth <= 0)
        {
            return requested;
        }
        double maxFit = availableWidth * ContainerWidthFraction;
        return Math.Clamp(Math.Min(requested, maxFit), Math.Min(24.0, maxFit), requested);
    }

    public static double CoerceSize(double value)
    {
        if (double.IsNaN(value) || double.IsInfinity(value))
        {
            return DefaultSize;
        }
        return Math.Clamp(value, MinSize, MaxSize);
    }

    public static Color WithOpacity(Color color, double opacity)
        => Oklch.WithAlpha(color, color.A * Math.Clamp(opacity, 0.0, 1.0));
}
