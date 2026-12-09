using AwAUI;

namespace AwA.Arc.Special;

/// <summary>
/// Geometry and accent-independent inks of <see cref="ArmingSwitch"/> (Arc Arming switch, design reference):
/// the card's breakpoints, the plate's widest size, the engraving's smallest font size, and the OKLCH-derived colors
/// of the brushed aluminium plate, chrome parts, engraving, lens, lamp lights, and hold ring track per theme.
/// </summary>
internal readonly struct ArmingSwitchPalette
{
    public const double WideFromWidth = 720.0;
    public const double TightBelowWidth = 420.0;
    public const double PlateMaxWidth = 560.0;
    public const double EngraveMinFontSize = 9.0;

    public Color PlateLight { get; init; }
    public Color PlateMid { get; init; }
    public Color PlateDark { get; init; }

    public Color BaseTop { get; init; }
    public Color BaseBottom { get; init; }
    public Color BaseHighlight { get; init; }

    public Color BevelHighlight { get; init; }
    public Color BevelShadow { get; init; }

    public Color ChamferLight { get; init; }
    public Color ChamferShadow { get; init; }

    public Color PlateEdge { get; init; }
    public Color PlateDrop { get; init; }

    public Color ChromeHigh { get; init; }
    public Color ChromeMid { get; init; }
    public Color ChromeLow { get; init; }
    public Color ChromeEdge { get; init; }

    public Color Engrave { get; init; }
    public Color EngraveHighlight { get; init; }
    public Color EngraveShadow { get; init; }

    public Color Glow { get; init; }
    public Color Streak { get; init; }

    public Color ScrewLight { get; init; }
    public Color ScrewDark { get; init; }

    public Color LensLight { get; init; }
    public Color LensDark { get; init; }

    public Color LedOff { get; init; }

    public Color RingTrack { get; init; }
    public Color RingTrackHighlight { get; init; }

    public Color PartShadow { get; init; }

    public Color LampAmber { get; init; }
    public Color LampGreen { get; init; }
    public Color LampRed { get; init; }

    public double BrushOpacity { get; init; }
    public double CoverShadowOpacity { get; init; }
    public double CoverWallOpacity { get; init; }
    public double CoverLightnessMin { get; init; }
    public double CoverLightnessMax { get; init; }

    public static readonly ArmingSwitchPalette Dark = Create(isDark: true);
    public static readonly ArmingSwitchPalette Light = Create(isDark: false);

    public static ArmingSwitchPalette For(bool isDark) => isDark ? Dark : Light;

    private static ArmingSwitchPalette Create(bool isDark)
    {
        var lampAmber = Oklch.ToColor(0.84, 0.165, 76);
        var lampGreen = Oklch.ToColor(0.81, 0.19, 150);
        var lampRed = Oklch.ToColor(0.67, 0.23, 27);

        if (isDark)
        {
            return new ArmingSwitchPalette
            {
                PlateLight = Oklch.ToColor(0.41, 0.004, 250),
                PlateMid = Oklch.ToColor(0.34, 0.004, 250),
                PlateDark = Oklch.ToColor(0.285, 0.004, 250),
                BaseTop = Oklch.ToColor(0.24, 0.004, 250),
                BaseBottom = Oklch.ToColor(0.165, 0.004, 250),
                BaseHighlight = Oklch.ToColor(1, 0, 0, 0.12),
                BevelHighlight = Oklch.ToColor(1, 0, 0, 0.2),
                BevelShadow = Oklch.ToColor(0, 0, 0, 0.5),
                ChamferLight = Oklch.ToColor(1, 0, 0, 0.3),
                ChamferShadow = Oklch.ToColor(0, 0, 0, 0.45),
                PlateEdge = Oklch.ToColor(1, 0, 0, 0.07),
                PlateDrop = Oklch.ToColor(0, 0, 0, 0.5),
                ChromeHigh = Oklch.ToColor(0.95, 0, 0),
                ChromeMid = Oklch.ToColor(0.64, 0.004, 250),
                ChromeLow = Oklch.ToColor(0.31, 0.005, 250),
                ChromeEdge = Oklch.ToColor(0.20, 0.005, 250),
                Engrave = Oklch.ToColor(0.92, 0.004, 250, 0.84),
                EngraveHighlight = Oklch.ToColor(0, 0, 0, 0.4),
                EngraveShadow = Oklch.ToColor(0, 0, 0, 0.5),
                Glow = Oklch.ToColor(1, 0, 0, 0.13),
                Streak = Oklch.ToColor(1, 0, 0, 0.17),
                ScrewLight = Oklch.ToColor(0.72, 0.003, 250),
                ScrewDark = Oklch.ToColor(0.38, 0.004, 250),
                LensLight = Oklch.ToColor(0.36, 0.045, 70),
                LensDark = Oklch.ToColor(0.17, 0.015, 70),
                LedOff = Oklch.ToColor(0.32, 0.02, 150),
                RingTrack = Oklch.ToColor(0, 0, 0, 0.42),
                RingTrackHighlight = Oklch.ToColor(1, 0, 0, 0.09),
                PartShadow = Oklch.ToColor(0, 0, 0, 0.55),
                LampAmber = lampAmber,
                LampGreen = lampGreen,
                LampRed = lampRed,
                BrushOpacity = 0.24,
                CoverShadowOpacity = 0.72,
                CoverWallOpacity = 0.76,
                CoverLightnessMin = 0.54,
                CoverLightnessMax = 0.64,
            };
        }

        return new ArmingSwitchPalette
        {
            PlateLight = Oklch.ToColor(0.955, 0.002, 250),
            PlateMid = Oklch.ToColor(0.89, 0.003, 250),
            PlateDark = Oklch.ToColor(0.83, 0.004, 250),
            BaseTop = Oklch.ToColor(0.31, 0.004, 250),
            BaseBottom = Oklch.ToColor(0.21, 0.004, 250),
            BaseHighlight = Oklch.ToColor(1, 0, 0, 0.22),
            BevelHighlight = Oklch.ToColor(1, 0, 0, 0.9),
            BevelShadow = Oklch.ToColor(0.25, 0.01, 250, 0.2),
            ChamferLight = Oklch.ToColor(1, 0, 0, 0.95),
            ChamferShadow = Oklch.ToColor(0.45, 0.006, 250, 0.38),
            PlateEdge = Oklch.ToColor(0.25, 0.01, 250, 0.16),
            PlateDrop = Oklch.ToColor(0.20, 0.01, 250, 0.2),
            ChromeHigh = Oklch.ToColor(0.995, 0, 0),
            ChromeMid = Oklch.ToColor(0.81, 0.004, 250),
            ChromeLow = Oklch.ToColor(0.46, 0.006, 250),
            ChromeEdge = Oklch.ToColor(0.30, 0.006, 250),
            Engrave = Oklch.ToColor(0.33, 0.006, 250, 0.84),
            EngraveHighlight = Oklch.ToColor(1, 0, 0, 0.78),
            EngraveShadow = Oklch.ToColor(0.20, 0.01, 250, 0.14),
            Glow = Oklch.ToColor(1, 0, 0, 0.55),
            Streak = Oklch.ToColor(1, 0, 0, 0.62),
            ScrewLight = Oklch.ToColor(0.97, 0.002, 250),
            ScrewDark = Oklch.ToColor(0.74, 0.004, 250),
            LensLight = Oklch.ToColor(0.44, 0.05, 70),
            LensDark = Oklch.ToColor(0.23, 0.02, 70),
            LedOff = Oklch.ToColor(0.42, 0.02, 150),
            RingTrack = Oklch.ToColor(0.20, 0.01, 250, 0.14),
            RingTrackHighlight = Oklch.ToColor(1, 0, 0, 0.7),
            PartShadow = Oklch.ToColor(0.20, 0.01, 250, 0.34),
            LampAmber = lampAmber,
            LampGreen = lampGreen,
            LampRed = lampRed,
            BrushOpacity = 0.34,
            CoverShadowOpacity = 0.5,
            CoverWallOpacity = 0.70,
            CoverLightnessMin = 0.50,
            CoverLightnessMax = 0.60,
        };
    }
}
