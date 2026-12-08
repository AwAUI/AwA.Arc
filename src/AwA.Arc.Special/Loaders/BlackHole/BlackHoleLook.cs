using System;
using AwAUI;

namespace AwA.Arc.Special;

/// <summary>
/// Geometry and theme-dependent neutral grays of <see cref="BlackHole"/> (exact match to official Arc
/// <c>BlackHoleToken</c>). The core is pure black in both themes; the photon ring and the shockwave are
/// grays that follow the foreground (dark on light, light on dark), carrying no accent hue.
/// </summary>
internal readonly record struct BlackHoleLook(
    double CoreRadius,
    double CoreGrowth,
    double EinsteinRatio,
    double HaloDecay,
    double HaloOpacity,
    double PhotonRingWidth,
    Color PhotonRingColor,
    double ShockRadius,
    double ShockWidth,
    double ShockOpacity,
    Color ShockColor)
{
    public const double DefaultCoreRadius = 5.5;
    public const double DefaultCoreGrowth = 0.4;
    public const double DefaultEinsteinRatio = 4.0;
    public const double DefaultHaloDecay = 10.5;
    public const double DefaultPhotonRingWidth = 2.0;
    public const double DefaultShockRadius = 90.0;
    public const double DefaultShockWidth = 6.0;
    public const double DefaultShockOpacity = 0.6;

    public static BlackHoleLook FromTheme(bool isDarkMode, double coreRadius, double shockRadius)
    {
        Color photonRing = isDarkMode
            ? new Color(0xB0 / 255f, 0xB2 / 255f, 0xB2 / 255f, 173 / 255f)
            : new Color(0x2A / 255f, 0x2A / 255f, 0x2A / 255f, 145 / 255f);
        Color shock = isDarkMode
            ? new Color(0xBB / 255f, 0xBB / 255f, 0xBB / 255f, 1f)
            : new Color(0x34 / 255f, 0x34 / 255f, 0x34 / 255f, 1f);

        return new BlackHoleLook(
            CoreRadius: Math.Max(0, coreRadius),
            CoreGrowth: DefaultCoreGrowth,
            EinsteinRatio: DefaultEinsteinRatio,
            HaloDecay: DefaultHaloDecay,
            HaloOpacity: isDarkMode ? 0.11 : 0.16,
            PhotonRingWidth: DefaultPhotonRingWidth,
            PhotonRingColor: photonRing,
            ShockRadius: Math.Max(0, shockRadius),
            ShockWidth: DefaultShockWidth,
            ShockOpacity: DefaultShockOpacity,
            ShockColor: shock);
    }
}
