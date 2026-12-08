using System;
using System.Numerics;
using AwAUI;

namespace AwA.Arc.Special;

/// <summary>
/// Pure geometry, projection, shadow, and optical rules for <see cref="HoloCard"/>
/// (Arc Holo card, design reference). Zero-allocation pure functions.
/// </summary>
public static class HoloCardMath
{
    /// <summary>Width to height: the card is always 5:7.</summary>
    public const double AspectRatio = 5.0 / 7.0;

    /// <summary>Default maximum card width (5:7 gives 300 × 420).</summary>
    public const double DefaultMaxWidth = 300.0;

    /// <summary>Default card corner radius (px).</summary>
    public const double DefaultCornerRadius = 22.0;

    /// <summary>Default maximum tilt in degrees when the pointer reaches an edge.</summary>
    public const double DefaultMaxTilt = 14.0;

    /// <summary>CSS <c>perspective(900px)</c>.</summary>
    public const double Perspective = 900.0;

    /// <summary>Hover lifts the card to 1.035.</summary>
    public const double HoverScale = 0.035;

    /// <summary>Light strength at rest; hover brings it to 1.</summary>
    public const double RestShine = 0.35;

    /// <summary>The shadow leans 0.9 px per degree of tilt, against it.</summary>
    public const double ShadowLean = 0.9;

    /// <summary>The shadow's vertical offset at rest (px).</summary>
    public const double ShadowRestOffsetY = 18.0;

    /// <summary>The shadow's blur radius (px).</summary>
    public const double ShadowBlur = 42.0;

    /// <summary>The shadow's spread (px, negative: smaller than its box).</summary>
    public const double ShadowSpread = -14.0;

    /// <summary>Shadow opacity at rest; hover adds 0.12.</summary>
    public const double ShadowRestAlpha = 0.28;

    /// <summary>Horizontal shadow box inset fraction (5 %).</summary>
    public const double ShadowInsetX = 0.05;

    /// <summary>Vertical shadow box inset fraction (3 %).</summary>
    public const double ShadowInsetY = 0.03;

    /// <summary>Foil opacity at full light.</summary>
    public const double FoilOpacity = 0.24;

    /// <summary>Glitter opacity at full light.</summary>
    public const double GlitterOpacity = 0.55;

    /// <summary>The glitter drifts up to 18 px against the pointer on each axis.</summary>
    public const double GlitterTravel = 18.0;

    /// <summary>Hue turned per unit of horizontal light travel (±60° across the card).</summary>
    public const double HuePerX = 120.0;

    /// <summary>Hue turned per unit of vertical light travel (±30°).</summary>
    public const double HuePerY = 60.0;

    /// <summary>Extra hue at the middle of a flip (90°·|sin θ|).</summary>
    public const double FlipHueSweep = 90.0;

    /// <summary>Extra foil travel at the middle of a flip (60 % of the foil's range, |sin θ|).</summary>
    public const double FlipFoilSweep = 0.6;

    /// <summary>A touch tap travelling less than this (px) flips the card; a longer drag only tilts it.</summary>
    public const double TapSlop = 10.0;

    /// <summary>The 1 px inner edge light: white at 14 % (36/255) on both themes.</summary>
    public static readonly Color EdgeLightColor = Color.FromRgba(255, 255, 255, 36);

    /// <summary>Degrees to radians.</summary>
    public static double Radians(double degrees) => degrees * Math.PI / 180.0;

    /// <summary>Clamps <c>MaxTilt</c> to [0, 60] (falling back to 14 if non-finite).</summary>
    public static double CoerceMaxTilt(double value) => double.IsFinite(value) ? Math.Clamp(value, 0.0, 60.0) : DefaultMaxTilt;

    /// <summary>Clamps <c>Intensity</c> to [0, 1] (falling back to 1 if non-finite).</summary>
    public static double CoerceIntensity(double value) => double.IsFinite(value) ? Math.Clamp(value, 0.0, 1.0) : 1.0;

    /// <summary>The card's 5:7 size for an available width and height, never wider than <paramref name="maxWidth"/>.</summary>
    public static Size CardSize(double availableWidth, double availableHeight, double maxWidth = DefaultMaxWidth)
    {
        double width = double.IsFinite(availableWidth) ? availableWidth : maxWidth;
        if (double.IsFinite(maxWidth))
        {
            width = Math.Min(width, maxWidth);
        }
        if (!double.IsFinite(width))
        {
            width = DefaultMaxWidth;
        }
        if (double.IsFinite(availableHeight) && width / AspectRatio > availableHeight)
        {
            width = availableHeight * AspectRatio;
        }
        width = Math.Max(0.0, width);
        return new Size((float)width, (float)(width / AspectRatio));
    }

    /// <summary>Normalizes a card-local pointer position to [0, 1] on each axis.</summary>
    public static (double X, double Y) Normalize(double localX, double localY, double width, double height)
    {
        if (width <= 0.0 || height <= 0.0)
        {
            return (0.5, 0.5);
        }
        return (Math.Clamp(localX / width, 0.0, 1.0), Math.Clamp(localY / height, 0.0, 1.0));
    }

    /// <summary>
    /// The tilt for a normalized pointer position, in degrees:
    /// X = rotateX = (0.5 − py)·2·max, Y = rotateY = (px − 0.5)·2·max.
    /// The corner under the pointer sinks away from the viewer.
    /// </summary>
    public static (double RotateX, double RotateY) Tilt(double pointerX, double pointerY, double maxTilt)
        => ((0.5 - pointerY) * 2.0 * maxTilt, (pointerX - 0.5) * 2.0 * maxTilt);

    /// <summary>The card's hover scale (1 at rest, 1.035 hovered).</summary>
    public static double Scale(double hover) => 1.0 + HoverScale * hover;

    /// <summary>
    /// Light strength: 0.35 at rest, 1 hovered, raised toward 1 in the middle of a flip (|sin θ|), whichever is stronger.
    /// </summary>
    public static double Shine(double hover, double flipDegrees)
        => Math.Max(RestShine + (1.0 - RestShine) * hover, Math.Abs(Math.Sin(Radians(flipDegrees))));

    /// <summary>The shadow's offset for a tilt (degrees): (−0.9·rotateY, 18 + 0.9·rotateX).</summary>
    public static (double OffsetX, double OffsetY) ShadowOffset(double rotateX, double rotateY)
        => (-ShadowLean * rotateY, ShadowRestOffsetY + ShadowLean * rotateX);

    /// <summary>The shadow's opacity for a hover progress (0.28 at rest, 0.40 hovered).</summary>
    public static double ShadowAlpha(double hover) => ShadowRestAlpha + 0.12 * hover;

    /// <summary>The foil's hue rotation in degrees: 120·(lx − 0.5) + 60·(ly − 0.5) + 90·|sin θ|.</summary>
    public static double Hue(double lightX, double lightY, double flipDegrees)
        => HuePerX * (lightX - 0.5) + HuePerY * (lightY - 0.5)
           + FlipHueSweep * Math.Abs(Math.Sin(Radians(flipDegrees)));

    /// <summary>The foil's background position (fractions of its travel): the light, pushed 60 % right mid-flip.</summary>
    public static (double X, double Y) FoilPosition(double lightX, double lightY, double flipDegrees)
        => (lightX + FlipFoilSweep * Math.Abs(Math.Sin(Radians(flipDegrees))), lightY);

    /// <summary>The glitter's drift in px: up to ±18 px against the light on each axis.</summary>
    public static (double DriftX, double DriftY) GlitterDrift(double lightX, double lightY)
        => (-(lightX - 0.5) * 2.0 * GlitterTravel, -(lightY - 0.5) * 2.0 * GlitterTravel);

    /// <summary>Whether an accumulated flip angle (degrees) shows the back: an odd number of half turns.</summary>
    public static bool IsFlippedAt(double flipDegrees)
    {
        long halfTurns = (long)Math.Round(flipDegrees / 180.0);
        return (halfTurns & 1L) != 0L;
    }

    /// <summary>The next flip target: +180° for right/keyboard/programmatic, −180° for left-half clicks.</summary>
    public static double NextFlipTarget(double target, HoloCardFlipSide side)
        => side == HoloCardFlipSide.Left ? target - 180.0 : target + 180.0;

    /// <summary>
    /// Computes the CSS 4×4 row-vector perspective matrix for
    /// <c>perspective(d) scale(s) rotateX(rx) rotateY(yaw)</c> about the center of (<paramref name="width"/>, <paramref name="height"/>).
    /// </summary>
    public static Matrix4x4 PlaneMatrix(double width, double height, double perspective, double scale, double rotateX, double yaw)
    {
        float cx = (float)(width * 0.5);
        float cy = (float)(height * 0.5);
        var m = Matrix4x4.CreateTranslation(-cx, -cy, 0f);
        m *= Matrix4x4.CreateRotationY((float)Radians(yaw));
        m *= Matrix4x4.CreateRotationX((float)Radians(rotateX));
        m *= Matrix4x4.CreateScale((float)scale, (float)scale, 1f);
        if (double.IsFinite(perspective) && perspective > 0.0)
        {
            var p = Matrix4x4.Identity;
            p.M34 = -1f / (float)Math.Max(1.0, perspective);
            m *= p;
        }
        m *= Matrix4x4.CreateTranslation(cx, cy, 0f);
        return m;
    }

    /// <summary>Projects a local plane point (x, y, 0) through a 4×4 row-vector perspective matrix.</summary>
    public static Point Project(in Matrix4x4 m, float x, float y)
    {
        float px = x * m.M11 + y * m.M21 + m.M41;
        float py = x * m.M12 + y * m.M22 + m.M42;
        float pw = x * m.M14 + y * m.M24 + m.M44;
        if (MathF.Abs(pw) < 1e-12f) pw = 1e-12f;
        return new Point(px / pw, py / pw);
    }

    /// <summary>Whether the plane's front faces the viewer (clockwise winding in Y-down screen coordinates).</summary>
    public static bool FacesViewer(in Matrix4x4 m, float width, float height)
    {
        var o = Project(in m, 0f, 0f);
        var r = Project(in m, width, 0f);
        var b = Project(in m, 0f, height);
        float cross = (r.X - o.X) * (b.Y - o.Y) - (r.Y - o.Y) * (b.X - o.X);
        return cross > 0f;
    }
}
