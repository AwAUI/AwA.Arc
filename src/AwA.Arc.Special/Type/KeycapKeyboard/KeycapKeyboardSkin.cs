using System;
using AwAUI;
using AwAUI.Graphics;

namespace AwA.Arc.Special;

/// <summary>Easing function selector for <see cref="KeycapTween"/>.</summary>
internal enum KeycapEaseKind : byte
{
    Linear = 0,
    Down = 1,
    Up = 2,
    Fade = 3,
}

/// <summary>One animated scalar value of a key: a tween from where it is toward a target, on the keyboard's clock.</summary>
internal struct KeycapTween
{
    private double _from;
    private double _to;
    private double _start;
    private double _duration;
    private KeycapEaseKind _ease;

    public double Value;
    public bool Active;

    /// <summary>Heads for <paramref name="target"/>; true when anything changed.</summary>
    public bool Set(double target, double now, double duration, KeycapEaseKind ease, bool instant)
    {
        if (target.Equals(_to) && (Active || Value.Equals(target)))
        {
            return false;
        }
        _to = target;
        if (instant || duration <= 0)
        {
            var changed = !Value.Equals(target) || Active;
            Value = target;
            Active = false;
            return changed;
        }
        _from = Value;
        _start = now;
        _duration = duration;
        _ease = ease;
        Active = true;
        return true;
    }

    /// <summary>Advances to <paramref name="now"/>; true when the value moved.</summary>
    public bool Step(double now)
    {
        if (!Active)
        {
            return false;
        }
        var t = (now - _start) / _duration;
        if (t >= 1)
        {
            Value = _to;
            Active = false;
            return true;
        }
        Value = _from + (_to - _from) * KeycapKeyboardSkin.Ease(_ease, Math.Max(0, t));
        return true;
    }

    public void Settle()
    {
        Value = _to;
        Active = false;
    }
}

/// <summary>The resolved colors a <see cref="KeycapKeyboardSkin"/> is built from.</summary>
internal readonly record struct KeycapKeyboardColors(
    Color Plate,
    Color PlateBorder,
    Color PlateShadow,
    Color Housing,
    Color HousingShadow,
    Color CapTop,
    Color CapBottom,
    Color CapRing,
    Color CapLip,
    Color FaceTop,
    Color FaceBottom,
    Color FaceShade,
    Color FaceLight,
    Color Legend,
    Color CornerLegend,
    Color ActiveLegend,
    Color Accent,
    Color AccentLegend,
    Color BindingText,
    Color BindingFace,
    Color Focus,
    Color Text,
    Color Placeholder,
    double GlowOpacity,
    double PressTintOpacity,
    double AccentPressTintOpacity);

/// <summary>
/// Geometry tokens, OKLCH-derived theme colors, cubic-bezier easings, and Lucide 24×24 vector glyphs for
/// <see cref="KeycapKeyboard"/>. Exact 1:1 port of <c>TKCode.Arc.KeycapKeyboardToken</c> + <c>KeycapKeyboardSkin</c>.
/// </summary>
internal sealed class KeycapKeyboardSkin
{
    // Keycap proportions, all relative to one key unit (Arc keycap keyboard design reference).
    internal const double GapRatio = 0.14;
    internal const double TravelRatio = 0.085;
    internal const double RadiusRatio = 0.2;
    internal const double FaceRadiusRatio = 0.156;
    internal const double FaceSideRatio = 0.09;
    internal const double FaceTopRatio = 0.05;
    internal const double FaceBottomRatio = 0.15;
    internal const double LipRatio = 0.07;
    internal const double GlowInsetRatio = 0.22;
    internal const double GlowRadiusRatio = 0.4;
    internal const double PressDepth = 0.92;
    internal const double LatchDepth = 0.5;

    // Board tokens (TKCode.Arc.KeycapKeyboardToken).
    internal const double DefaultMaxKeyUnit = 54.0;
    internal const double DefaultMaxBoardWidth = 760.0;
    internal const double DefaultTextGap = 20.0;

    // Motion durations (TKCode.Arc.KeycapKeyboard).
    internal const double DownSeconds = 0.035;
    internal const double UpSeconds = 0.2;
    internal const double QuickSeconds = 0.04;
    internal const double TintOutSeconds = 0.6;
    internal const double LegendSeconds = 0.4;
    internal const double GlowOutSeconds = 0.7;
    internal const double MorphSeconds = 0.44;
    internal const double MorphOmega = 18.18;
    internal const double RowFadeSeconds = 0.2;
    internal static readonly TimeSpan TapHold = TimeSpan.FromMilliseconds(90);

    // Text area tokens (TKCode.Arc.KeycapKeyboardText).
    internal const double ArrivalSeconds = 0.15;
    internal const double ArrivalBlur = 2.0;
    internal const double TextSidePadding = 8.0;
    internal static readonly TimeSpan CaretIdleDelay = TimeSpan.FromMilliseconds(600);
    internal static readonly TimeSpan CaretBlinkHalf = TimeSpan.FromMilliseconds(530);

    // Lucide 24×24 vector icons (stroke width 1.75, round cap & join).
    internal static readonly VectorPath BackspaceIcon = BuildBackspaceIcon();
    internal static readonly VectorPath ShiftIcon = BuildShiftIcon();
    internal static readonly VectorPath EnterIcon = BuildEnterIcon();

    internal static readonly Stroke IconStroke = new(1.75f, StrokeCap.Round, StrokeJoin.Round);
    internal static readonly Stroke PlateBorderStroke = new(1f);
    internal static readonly Stroke FocusStroke = new(2f);

    public KeycapKeyboardSkin(double unit, in KeycapKeyboardColors colors)
    {
        Unit = unit;
        Colors = colors;
        Travel = unit * TravelRatio;
        Gap = unit * GapRatio;
        Radius = unit * RadiusRatio;
        FaceRadius = unit * FaceRadiusRatio;
        FaceInsetLeft = unit * FaceSideRatio;
        FaceInsetRight = unit * FaceSideRatio;
        FaceInsetTop = unit * FaceTopRatio;
        FaceInsetBottom = unit * FaceBottomRatio;
        LegendSize = Math.Clamp(unit * 0.3, 9.0, 16.0);
        CornerSize = Math.Max(unit * 0.21, 7.0);
        IconSize = LegendSize;
        CornerPadX = unit * 0.13;
        CornerPadY = unit * 0.1;
        GlowInset = unit * GlowInsetRatio;
        GlowRadius = unit * GlowRadiusRatio;

        // Precomputed BoxShadows (exact TKCode.Arc.KeycapKeyboardSkin values).
        PlateShadow = new BoxShadow(0f, 1f, 2f, 0f, colors.PlateShadow, inset: false);
        HousingShadow1 = new BoxShadow(0f, 1f, 2f, 0f, colors.HousingShadow, inset: false);
        HousingShadow2 = new BoxShadow(0f, (float)(unit * 0.068), (float)(unit * 0.17), 0f, colors.HousingShadow, inset: false);
        CapShadowRing = new BoxShadow(0f, 0f, 0f, 1f, colors.CapRing, inset: true);
        CapShadowLip = new BoxShadow(0f, (float)(-unit * LipRatio), 0f, 0f, colors.CapLip, inset: true);
        FaceShadowTop = new BoxShadow(0f, 1f, 1.5f, 0f, colors.FaceShade, inset: true);
        FaceShadowBottom = new BoxShadow(0f, -1f, 0f, 0f, colors.FaceLight, inset: true);

        // Precomputed OKLCH accent gradient endpoints.
        var accent = colors.Accent;
        CapAccentTop = Oklch.MixOklab(accent, Color.White, 0.14);
        CapAccentBottom = accent;
        FaceAccentTop = Oklch.MixOklab(accent, Color.Black, 0.08);
        FaceAccentBottom = Oklch.MixOklab(accent, Color.White, 0.12);

        TintNeutralColor = Oklch.WithAlpha(accent, colors.PressTintOpacity);
        TintAccentColor = Oklch.WithAlpha(Color.White, colors.AccentPressTintOpacity);
        BindingFaceColor = Oklch.WithAlpha(colors.BindingFace, colors.BindingFace.A * 0.6);

        // Gradient stops shared across keys.
        CapNeutralStops = [new GradientStop(0f, colors.CapTop), new GradientStop(1f, colors.CapBottom)];
        CapAccentStops = [new GradientStop(0f, CapAccentTop), new GradientStop(1f, CapAccentBottom)];
        FaceNeutralStops = [new GradientStop(0f, colors.FaceTop), new GradientStop(1f, colors.FaceBottom)];
        FaceAccentStops = [new GradientStop(0f, FaceAccentTop), new GradientStop(1f, FaceAccentBottom)];
    }

    public double Unit { get; }
    public KeycapKeyboardColors Colors { get; }
    public double Travel { get; }
    public double Gap { get; }
    public double Radius { get; }
    public double FaceRadius { get; }
    public double FaceInsetLeft { get; }
    public double FaceInsetRight { get; }
    public double FaceInsetTop { get; }
    public double FaceInsetBottom { get; }
    public double LegendSize { get; }
    public double CornerSize { get; }
    public double IconSize { get; }
    public double CornerPadX { get; }
    public double CornerPadY { get; }
    public double GlowInset { get; }
    public double GlowRadius { get; }

    public BoxShadow PlateShadow { get; }
    public BoxShadow HousingShadow1 { get; }
    public BoxShadow HousingShadow2 { get; }
    public BoxShadow CapShadowRing { get; }
    public BoxShadow CapShadowLip { get; }
    public BoxShadow FaceShadowTop { get; }
    public BoxShadow FaceShadowBottom { get; }

    public Color CapAccentTop { get; }
    public Color CapAccentBottom { get; }
    public Color FaceAccentTop { get; }
    public Color FaceAccentBottom { get; }
    public Color TintNeutralColor { get; }
    public Color TintAccentColor { get; }
    public Color BindingFaceColor { get; }

    public GradientStop[] CapNeutralStops { get; }
    public GradientStop[] CapAccentStops { get; }
    public GradientStop[] FaceNeutralStops { get; }
    public GradientStop[] FaceAccentStops { get; }

    /// <summary>Width of a key of <paramref name="units"/> key units: the units and the gaps they swallow.</summary>
    public double KeyWidth(double units) => units * (Unit + Gap) - Gap;

    /// <summary>Height of a key's box: the cap and the side below it.</summary>
    public double KeyHeight => Unit + Travel;

    /// <summary>Height of the text area box: two lines and 4 px.</summary>
    public static double TextHeightFor(double fontSize) => 2.0 * fontSize * 1.3 + 4.0;

    /// <summary>Resolves all theme colors from <see cref="ArcDesignTokens"/> matching <c>KeycapKeyboardToken.CalculateTokenValues</c>.</summary>
    public static KeycapKeyboardColors ResolveColors(ArcDesignTokens tokens, Color? accentOverride)
    {
        Color accent = accentOverride ?? tokens.Accent;
        Color accentFg = accentOverride.HasValue
            ? (Oklch.FromColor(accent).L > 0.62 ? Color.FromRgb(0x11, 0x11, 0x11) : Color.White)
            : tokens.AccentForeground;
        Color bindingText = accentOverride.HasValue
            ? Oklch.MixOklab(accent, tokens.IsDark ? Color.White : Color.Black, 0.14)
            : tokens.AccentStrong;
        Color bindingFace = accentOverride.HasValue
            ? Oklch.WithAlpha(accent, tokens.IsDark ? 0.20 : 0.12)
            : tokens.AccentSubtle;
        Color focus = accentOverride.HasValue
            ? Oklch.WithAlpha(accent, 0.72)
            : tokens.FocusRing;

        if (tokens.IsDark)
        {
            return new KeycapKeyboardColors(
                Plate: Shade(tokens, 0.175),
                PlateBorder: Oklch.WithAlpha(Color.White, 0.07),
                PlateShadow: Oklch.WithAlpha(Color.Black, 0.18),
                Housing: Shade(tokens, 0.11),
                HousingShadow: Oklch.WithAlpha(Color.Black, 0.4),
                CapTop: Shade(tokens, 0.29),
                CapBottom: Shade(tokens, 0.255),
                CapRing: Oklch.WithAlpha(Color.White, 0.07),
                CapLip: Oklch.WithAlpha(Color.Black, 0.4),
                FaceTop: Shade(tokens, 0.265),
                FaceBottom: Shade(tokens, 0.295),
                FaceShade: Oklch.WithAlpha(Color.Black, 0.35),
                FaceLight: Oklch.WithAlpha(Color.White, 0.05),
                Legend: Shade(tokens, 0.86),
                CornerLegend: Shade(tokens, 0.66),
                ActiveLegend: tokens.Foreground,
                Accent: accent,
                AccentLegend: accentFg,
                BindingText: bindingText,
                BindingFace: bindingFace,
                Focus: focus,
                Text: tokens.Foreground,
                Placeholder: tokens.TextMuted,
                GlowOpacity: 0.34,
                PressTintOpacity: 0.14,
                AccentPressTintOpacity: 0.08);
        }

        return new KeycapKeyboardColors(
            Plate: Shade(tokens, 0.97),
            PlateBorder: Oklch.WithAlpha(Color.Black, 0.07),
            PlateShadow: Oklch.WithAlpha(Color.Black, 0.035),
            Housing: Shade(tokens, 0.84),
            HousingShadow: Oklch.WithAlpha(Color.Black, 0.1),
            CapTop: tokens.Background,
            CapBottom: Shade(tokens, 0.965),
            CapRing: Oklch.WithAlpha(Color.Black, 0.09),
            CapLip: Oklch.WithAlpha(Color.Black, 0.1),
            FaceTop: Shade(tokens, 0.968),
            FaceBottom: Shade(tokens, 0.996),
            FaceShade: Oklch.WithAlpha(Color.Black, 0.1),
            FaceLight: Oklch.WithAlpha(Color.White, 0.5),
            Legend: Shade(tokens, 0.4),
            CornerLegend: Shade(tokens, 0.56),
            ActiveLegend: tokens.Foreground,
            Accent: accent,
            AccentLegend: accentFg,
            BindingText: bindingText,
            BindingFace: bindingFace,
            Focus: focus,
            Text: tokens.Foreground,
            Placeholder: tokens.TextMuted,
            GlowOpacity: 0.3,
            PressTintOpacity: 0.12,
            AccentPressTintOpacity: 0.08);
    }

    /// <summary>A gray of OKLCH lightness <paramref name="lightness"/> on the line from the background to the foreground.</summary>
    internal static Color Shade(ArcDesignTokens tokens, double lightness)
    {
        double bgL = Oklch.FromColor(tokens.Background).L;
        double fgL = Oklch.FromColor(tokens.Foreground).L;
        double span = fgL - bgL;
        return Math.Abs(span) < 1e-6
            ? tokens.Background
            : Oklch.MixOklab(tokens.Background, tokens.Foreground, (lightness - bgL) / span);
    }

    // --- Cubic-Bezier Easings (exact TKCode.Arc SplineEasing curves) -------------------------------------------------

    internal static double Ease(KeycapEaseKind kind, double x) => kind switch
    {
        KeycapEaseKind.Down => EvalCubicBezier(0.2, 0.8, 0.2, 1.0, x),
        KeycapEaseKind.Up => EvalCubicBezier(0.2, 0.9, 0.3, 1.0, x),
        KeycapEaseKind.Fade => EvalCubicBezier(0.22, 1.0, 0.36, 1.0, x),
        _ => Math.Clamp(x, 0.0, 1.0),
    };

    private static double EvalCubicBezier(double x1, double y1, double x2, double y2, double x)
    {
        if (x <= 0.0) return 0.0;
        if (x >= 1.0) return 1.0;

        // Newton-Raphson with bisection fallback to solve BezierX(t) = x.
        double t = x;
        for (int i = 0; i < 6; i++)
        {
            double bx = SampleBezier(x1, x2, t) - x;
            if (Math.Abs(bx) < 1e-6) break;
            double dx = SampleBezierDerivative(x1, x2, t);
            if (Math.Abs(dx) < 1e-6) break;
            t -= bx / dx;
            if (t < 0.0 || t > 1.0)
            {
                t = BisectBezier(x1, x2, x);
                break;
            }
        }
        return SampleBezier(y1, y2, Math.Clamp(t, 0.0, 1.0));
    }

    private static double BisectBezier(double x1, double x2, double x)
    {
        double lo = 0.0, hi = 1.0;
        for (int i = 0; i < 16; i++)
        {
            double mid = 0.5 * (lo + hi);
            if (SampleBezier(x1, x2, mid) < x) lo = mid;
            else hi = mid;
        }
        return 0.5 * (lo + hi);
    }

    private static double SampleBezier(double p1, double p2, double t)
    {
        double u = 1.0 - t;
        return 3.0 * u * u * t * p1 + 3.0 * u * t * t * p2 + t * t * t;
    }

    private static double SampleBezierDerivative(double p1, double p2, double t)
    {
        double u = 1.0 - t;
        return 3.0 * u * u * p1 + 6.0 * u * t * (p2 - p1) + 3.0 * t * t * (1.0 - p2);
    }

    // --- Lucide 24×24 Vector Paths -----------------------------------------------------------------------------------

    private static VectorPath BuildBackspaceIcon()
    {
        // Lucide "delete":
        // M10 5a2 2 0 0 0-1.344.519l-6.328 5.74a1 1 0 0 0 0 1.481l6.328 5.741A2 2 0 0 0 10 19h10a2 2 0 0 0 2-2V7a2 2 0 0 0-2-2z
        // M12 9l6 6 M18 9l-6 6
        var pb = new PathBuilder();
        double cx = 10, cy = 5;
        pb.MoveTo((float)cx, (float)cy);
        AddSvgArc(pb, ref cx, ref cy, cx - 1.344, cy + 0.519, 2, 2, false, false);
        cx -= 6.328; cy += 5.74;
        pb.LineTo((float)cx, (float)cy);
        AddSvgArc(pb, ref cx, ref cy, cx, cy + 1.481, 1, 1, false, false);
        cx += 6.328; cy += 5.741;
        pb.LineTo((float)cx, (float)cy);
        AddSvgArc(pb, ref cx, ref cy, 10, 19, 2, 2, false, false);
        cx = 20;
        pb.LineTo((float)cx, (float)cy);
        AddSvgArc(pb, ref cx, ref cy, 22, 17, 2, 2, false, false);
        cy = 7;
        pb.LineTo((float)cx, (float)cy);
        AddSvgArc(pb, ref cx, ref cy, 20, 5, 2, 2, false, false);
        pb.Close();

        pb.MoveTo(12f, 9f).LineTo(18f, 15f);
        pb.MoveTo(18f, 9f).LineTo(12f, 15f);
        return pb.ToPath();
    }

    private static VectorPath BuildShiftIcon()
    {
        // Lucide "arrow-big-up":
        // M9 19a1 1 0 0 0 1 1h4a1 1 0 0 0 1-1v-6a1 1 0 0 1 1-1h3.293a.707.707 0 0 0 .5-1.207
        // l-7.086-7.086a1 1 0 0 0-1.414 0l-7.086 7.086a.707.707 0 0 0 .5 1.207H8a1 1 0 0 1 1 1z
        var pb = new PathBuilder();
        double cx = 9, cy = 19;
        pb.MoveTo((float)cx, (float)cy);
        AddSvgArc(pb, ref cx, ref cy, cx + 1, cy + 1, 1, 1, false, false);
        cx += 4;
        pb.LineTo((float)cx, (float)cy);
        AddSvgArc(pb, ref cx, ref cy, cx + 1, cy - 1, 1, 1, false, false);
        cy -= 6;
        pb.LineTo((float)cx, (float)cy);
        AddSvgArc(pb, ref cx, ref cy, cx + 1, cy - 1, 1, 1, false, true);
        cx += 3.293;
        pb.LineTo((float)cx, (float)cy);
        AddSvgArc(pb, ref cx, ref cy, cx + 0.5, cy - 1.207, 0.707, 0.707, false, false);
        cx -= 7.086; cy -= 7.086;
        pb.LineTo((float)cx, (float)cy);
        AddSvgArc(pb, ref cx, ref cy, cx - 1.414, cy, 1, 1, false, false);
        cx -= 7.086; cy += 7.086;
        pb.LineTo((float)cx, (float)cy);
        AddSvgArc(pb, ref cx, ref cy, cx + 0.5, cy + 1.207, 0.707, 0.707, false, false);
        cx = 8;
        pb.LineTo((float)cx, (float)cy);
        AddSvgArc(pb, ref cx, ref cy, cx + 1, cy + 1, 1, 1, false, true);
        pb.Close();
        return pb.ToPath();
    }

    private static VectorPath BuildEnterIcon()
    {
        // Lucide "corner-down-left":
        // M20 4v7a4 4 0 0 1-4 4H4 M9 10l-5 5 5 5
        var pb = new PathBuilder();
        double cx = 20, cy = 4;
        pb.MoveTo((float)cx, (float)cy);
        cy = 11;
        pb.LineTo((float)cx, (float)cy);
        AddSvgArc(pb, ref cx, ref cy, 16, 15, 4, 4, false, true);
        pb.LineTo(4f, 15f);

        pb.MoveTo(9f, 10f).LineTo(4f, 15f).LineTo(9f, 20f);
        return pb.ToPath();
    }

    /// <summary>Converts an axis-aligned SVG endpoint arc (F.6.5) to <see cref="PathBuilder.AddArc"/>.</summary>
    private static void AddSvgArc(
        PathBuilder pb,
        ref double x1,
        ref double y1,
        double x2,
        double y2,
        double rx,
        double ry,
        bool largeArc,
        bool sweep)
    {
        if (Math.Abs(x1 - x2) < 1e-6 && Math.Abs(y1 - y2) < 1e-6)
        {
            return;
        }
        rx = Math.Abs(rx);
        ry = Math.Abs(ry);
        double dx2 = (x1 - x2) * 0.5;
        double dy2 = (y1 - y2) * 0.5;
        double lambda = (dx2 * dx2) / (rx * rx) + (dy2 * dy2) / (ry * ry);
        if (lambda > 1.0)
        {
            double s = Math.Sqrt(lambda);
            rx *= s;
            ry *= s;
        }
        double rx2 = rx * rx;
        double ry2 = ry * ry;
        double num = Math.Max(0.0, rx2 * ry2 - rx2 * dy2 * dy2 - ry2 * dx2 * dx2);
        double den = rx2 * dy2 * dy2 + ry2 * dx2 * dx2;
        double coef = den > 1e-12 ? Math.Sqrt(num / den) : 0.0;
        if (largeArc == sweep)
        {
            coef = -coef;
        }
        double cxp = coef * (rx * dy2 / ry);
        double cyp = coef * (-ry * dx2 / rx);
        double cx = cxp + (x1 + x2) * 0.5;
        double cy = cyp + (y1 + y2) * 0.5;

        double ux = (dx2 - cxp) / rx;
        double uy = (dy2 - cyp) / ry;
        double vx = (-dx2 - cxp) / rx;
        double vy = (-dy2 - cyp) / ry;

        double startAngle = Math.Atan2(uy, ux);
        double dTheta = Math.Atan2(ux * vy - uy * vx, ux * vx + uy * vy);
        if (!sweep && dTheta > 0.0)
        {
            dTheta -= 2.0 * Math.PI;
        }
        else if (sweep && dTheta < 0.0)
        {
            dTheta += 2.0 * Math.PI;
        }

        pb.AddArc(new Point((float)cx, (float)cy), (float)rx, (float)ry, (float)startAngle, (float)dTheta, connect: true);
        x1 = x2;
        y1 = y2;
    }
}
