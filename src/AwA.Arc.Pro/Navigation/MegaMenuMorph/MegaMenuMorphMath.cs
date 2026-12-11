using System;
using AwA.Arc.Motion;
using AwAUI;

namespace AwA.Arc.Pro;

/// <summary>
/// Geometry, motion, and timing tokens for <see cref="MegaMenuMorph"/> matching official
/// <c>TKCode.Arc.MegaMenuMorphToken</c>, <c>MegaMenuMorphLinkToken</c>, and <c>MegaMenuMorphStage</c> 1:1.
/// </summary>
public static class MegaMenuMorphTokens
{
    /// <summary>Height of a top-level trigger button (36 px).</summary>
    public const double TriggerHeight = 36.0;

    /// <summary>Horizontal inner padding of a top-level trigger button (14 px).</summary>
    public const double TriggerPaddingX = 14.0;

    /// <summary>Space between neighbouring triggers (2 px).</summary>
    public const double TriggerGap = 2.0;

    /// <summary>Space between a trigger's label and chevron glyph (6 px).</summary>
    public const double ChevronGap = 6.0;

    /// <summary>Size of the trigger chevron glyph (14 px).</summary>
    public const double ChevronSize = 14.0;

    /// <summary>Vertical gap between the trigger bar and the floating panel under it (10 px).</summary>
    public const double PanelGap = 10.0;

    /// <summary>Space between the floating panel's border and its inner content (12 px).</summary>
    public const double PanelPadding = 12.0;

    /// <summary>Default maximum width of a floating panel (760 px).</summary>
    public const double DefaultMaxPanelWidth = 760.0;

    /// <summary>Minimum panel width (220 px).</summary>
    public const double MinPanelWidth = 220.0;

    /// <summary>Horizontal travel distance for directional page crossfade swaps (36 px).</summary>
    public const double SlideDistance = 36.0;

    /// <summary>Minimum room kept between the floating panel and viewport edges (12 px).</summary>
    public const double ViewportMargin = 12.0;

    /// <summary>Minimum horizontal inset for the floating caret from panel edges (24 px).</summary>
    public const double CaretEdgeInset = 24.0;

    /// <summary>Inner padding of a link row inside a panel (10 px).</summary>
    public const double LinkPadding = 10.0;

    /// <summary>Side length of the square tile behind a link icon (36 px).</summary>
    public const double IconTileSize = 36.0;

    /// <summary>Glyph size inside the link icon tile (18 px).</summary>
    public const double IconSize = 18.0;

    /// <summary>Gap between the icon tile and link text (12 px).</summary>
    public const double IconMarginRight = 12.0;

    /// <summary>Vertical gap between link title and description (2 px).</summary>
    public const double TextGap = 2.0;

    /// <summary>Vertical lift in pixels when presence is 0 under Full motion (-6 px).</summary>
    public const double PresenceLiftPx = -6.0;

    /// <summary>Minimum scale factor when presence is 0 under Full motion (0.985).</summary>
    public const double PresenceMinScale = 0.985;

    /// <summary>Panel morph spring: critically damped (<c>SpringSpec.FromVisual(0.38, 0)</c>), zero overshoot.</summary>
    public static readonly SpringSpec MorphSpring = SpringSpec.FromVisual(0.38, 0.0);

    /// <summary>Trigger highlight pill glide spring (<see cref="ArcMotionPresets.Snappy"/>: 0.26 s, 0.12 bounce).</summary>
    public static readonly SpringSpec PillSpring = ArcMotionPresets.Snappy;

    /// <summary>Trigger chevron rotation spring (<see cref="ArcMotionPresets.Snappy"/>).</summary>
    public static readonly SpringSpec ChevronSpring = ArcMotionPresets.Snappy;

    /// <summary>Default hover-intent delay before opening a closed panel (80 ms).</summary>
    public static readonly TimeSpan DefaultOpenDelay = TimeSpan.FromMilliseconds(80);

    /// <summary>Default hover-intent grace delay before closing when pointer leaves bar and panel (220 ms).</summary>
    public static readonly TimeSpan DefaultCloseDelay = TimeSpan.FromMilliseconds(220);

    /// <summary>Duration of directional page crossfade under Full motion (300 ms).</summary>
    public static readonly TimeSpan SwapDuration = TimeSpan.FromMilliseconds(300);

    /// <summary>Duration of fade-only page swap under Reduced motion (120 ms, <see cref="ArcMotionPresets.Instant"/>).</summary>
    public static readonly TimeSpan ReducedSwapDuration = ArcMotionPresets.Instant;

    /// <summary>Duration of panel open presence tween (200 ms).</summary>
    public static readonly TimeSpan EnterDuration = TimeSpan.FromMilliseconds(200);

    /// <summary>Duration of panel close presence tween (150 ms).</summary>
    public static readonly TimeSpan ExitDuration = TimeSpan.FromMilliseconds(150);

    /// <summary>Duration of highlight pill appear/disappear opacity fade (160 ms, <see cref="ArcMotionPresets.Fast"/>).</summary>
    public static readonly TimeSpan HighlightFadeDuration = ArcMotionPresets.Fast;
}

/// <summary>
/// Pure placement, clamping, directional crossfade, and easing rules for <see cref="MegaMenuMorph"/>,
/// matching <c>TKCode.Arc.MegaMenuMorphMath</c> and <c>TKCode.Arc.MegaMenuMorphStage</c> 1:1.
/// </summary>
public static class MegaMenuMorphMath
{
    /// <summary>
    /// Computes the panel rectangle in menu coordinates: <paramref name="size"/> centred under the trigger's centre
    /// <paramref name="anchorX"/>, then slid to stay within [<paramref name="minX"/>, <paramref name="maxX"/>].
    /// A panel wider than that range starts at <paramref name="minX"/>.
    /// </summary>
    public static Rect PanelRect(double anchorX, Size size, double minX, double maxX)
    {
        var (x, y, w, h) = PanelBounds(anchorX, size.Width, size.Height, minX, maxX);
        return new Rect((float)x, (float)y, (float)w, (float)h);
    }

    /// <summary>Double-precision overload of <see cref="PanelRect"/>.</summary>
    public static (double X, double Y, double Width, double Height) PanelBounds(
        double anchorX, double width, double height, double minX, double maxX)
    {
        double x = anchorX - width * 0.5;
        if (x + width > maxX)
        {
            x = maxX - width;
        }
        if (x < minX)
        {
            x = minX;
        }
        return (x, 0.0, width, height);
    }

    /// <summary>
    /// Clamps the floating caret's local X coordinate inside the panel so it points toward <paramref name="anchorX"/>
    /// without colliding with the panel's rounded corners.
    /// </summary>
    public static double CaretLocalX(
        double anchorX, double panelX, double panelWidth, double edgeInset = MegaMenuMorphTokens.CaretEdgeInset)
    {
        double safeWidth = Math.Max(0.0, panelWidth);
        double clampedInset = Math.Min(edgeInset, safeWidth * 0.5);
        double max = Math.Max(clampedInset, safeWidth - clampedInset);
        return Math.Clamp(anchorX - panelX, clampedInset, max);
    }

    /// <summary>+1 when moving right (to a later item), -1 when moving left, 0 when opening/closing or staying.</summary>
    public static int Direction(int from, int to) => from < 0 || to < 0 ? 0 : Math.Sign(to - from);

    /// <summary>
    /// Incoming page offset and opacity at eased swap progress <paramref name="progress"/> (0..1):
    /// arrives from <paramref name="direction"/> × <paramref name="distance"/> and fades in after the first 15%.
    /// </summary>
    public static (double Offset, double Opacity) Incoming(double progress, int direction, double distance)
    {
        double p = Math.Clamp(progress, 0.0, 1.0);
        return (direction * distance * (1.0 - p), Math.Clamp((p - 0.15) / 0.85, 0.0, 1.0));
    }

    /// <summary>
    /// Outgoing page offset and opacity at eased swap progress <paramref name="progress"/> (0..1):
    /// leaves toward -<paramref name="direction"/> × <paramref name="distance"/> and finishes fading out by 55%.
    /// </summary>
    public static (double Offset, double Opacity) Outgoing(double progress, int direction, double distance)
    {
        double p = Math.Clamp(progress, 0.0, 1.0);
        return (-direction * distance * p, 1.0 - Math.Clamp(p / 0.55, 0.0, 1.0));
    }

    /// <summary>Smallest rectangle holding both <paramref name="a"/> and <paramref name="b"/>; empty rectangles are ignored.</summary>
    public static Rect Union(Rect a, Rect b)
    {
        if (a.Width <= 0f && a.Height <= 0f)
        {
            return b;
        }
        if (b.Width <= 0f && b.Height <= 0f)
        {
            return a;
        }
        float left = MathF.Min(a.Left, b.Left);
        float top = MathF.Min(a.Top, b.Top);
        float right = MathF.Max(a.Right, b.Right);
        float bottom = MathF.Max(a.Bottom, b.Bottom);
        return new Rect(left, top, right - left, bottom - top);
    }

    /// <summary>
    /// Evaluates panel presence visuals (opacity, vertical lift, scale) matching <c>MegaMenuMorphStage.ApplyPresence</c>.
    /// Under Reduced/Off motion, lift is 0 and scale is 1.
    /// </summary>
    public static (double Opacity, double LiftY, double Scale) EvaluatePresence(double presence, bool fullMotion)
    {
        double p = Math.Clamp(presence, 0.0, 1.0);
        if (!fullMotion)
        {
            return (p, 0.0, 1.0);
        }
        double liftY = MegaMenuMorphTokens.PresenceLiftPx * (1.0 - p);
        double scale = MegaMenuMorphTokens.PresenceMinScale + (1.0 - MegaMenuMorphTokens.PresenceMinScale) * p;
        return (p, liftY, scale);
    }

    /// <summary>Computes horizontal transform-origin percentage (0..100) aligned with the trigger anchor.</summary>
    public static double TransformOriginXPercent(double anchorX, double panelX, double panelWidth)
    {
        double width = Math.Max(1.0, panelWidth);
        return Math.Clamp((anchorX - panelX) / width, 0.0, 1.0) * 100.0;
    }

    /// <summary>Evaluates <c>ArcEasings.Enter</c>: <c>cubic-bezier(0.16, 1, 0.3, 1)</c>.</summary>
    public static double EaseEnter(double t) => EvaluateCubicBezier(0.16, 1.0, 0.3, 1.0, t);

    /// <summary>Evaluates <c>ArcEasings.Standard</c>: <c>cubic-bezier(0.22, 1, 0.36, 1)</c>.</summary>
    public static double EaseStandard(double t) => EvaluateCubicBezier(0.22, 1.0, 0.36, 1.0, t);

    private static double EvaluateCubicBezier(double x1, double y1, double x2, double y2, double x)
    {
        if (x <= 0.0) return 0.0;
        if (x >= 1.0) return 1.0;

        // Newton-Raphson with bisection fallback for exact monotonic cubic-bezier solving.
        double lo = 0.0;
        double hi = 1.0;
        double u = x;
        for (int i = 0; i < 8; i++)
        {
            double xu = SampleBezier(u, x1, x2) - x;
            if (Math.Abs(xu) < 1e-6)
            {
                break;
            }
            if (xu < 0.0) lo = u;
            else hi = u;

            double dx = SampleBezierDerivative(u, x1, x2);
            if (Math.Abs(dx) > 1e-6)
            {
                double next = u - xu / dx;
                if (next > lo && next < hi)
                {
                    u = next;
                    continue;
                }
            }
            u = 0.5 * (lo + hi);
        }

        return Math.Clamp(SampleBezier(u, y1, y2), 0.0, 1.0);
    }

    private static double SampleBezier(double t, double p1, double p2)
    {
        double mt = 1.0 - t;
        return 3.0 * mt * mt * t * p1 + 3.0 * mt * t * t * p2 + t * t * t;
    }

    private static double SampleBezierDerivative(double t, double p1, double p2)
    {
        double mt = 1.0 - t;
        return 3.0 * mt * mt * p1 + 6.0 * mt * t * (p2 - p1) + 3.0 * t * t * (1.0 - p2);
    }
}
