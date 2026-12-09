using System;
using AwA.Arc.Motion;
using AwAUI;

namespace AwA.Arc.Special;

/// <summary>The shape of one confetti piece matching official Arc <c>CelebrateButton</c>.</summary>
internal enum ConfettiShape : byte
{
    /// <summary>A bar with round ends, about 10–15 by 4–5 px; tumbles.</summary>
    Ribbon,

    /// <summary>A square with slightly rounded corners (1.5 px radius), 6–8 px; tumbles.</summary>
    Square,

    /// <summary>A disc, 5–8 px; stays round.</summary>
    Circle,

    /// <summary>A small equilateral triangle, 7–9 px; tumbles.</summary>
    Triangle,
}

/// <summary>One live confetti piece in the button's coordinate space (px, seconds, radians).</summary>
internal struct ConfettiPiece
{
    public double X;
    public double Y;
    public double Vx;
    public double Vy;
    public double Rotation;
    public double Spin;
    public double Flip;
    public double FlipRate;
    public double FlutterPhase;
    public double FlutterRate;
    public double FlutterSpeed;
    public double Age;
    public double Life;
    public double Width;
    public double Height;
    public ConfettiShape Shape;
    public byte Color;
}

/// <summary>
/// Pure physics, easing, palette, and token math of <see cref="CelebrateButton"/>, ported 1:1 from
/// official <c>TKCode.Arc</c> (<c>CelebrateConfettiMath.cs</c>, <c>CelebrateButtonToken.cs</c>,
/// <c>CelebrateButtonLabels.cs</c>, and <c>ArcBusyPulse.cs</c>).
/// </summary>
internal static class CelebrateConfettiMath
{
    /// <summary>Most pieces alive at once; a burst over the cap emits only what fits.</summary>
    public const int MaxLive = 180;

    /// <summary>Pieces per burst by default.</summary>
    public const int DefaultCount = 44;

    public const double Gravity = 920.0;
    public const double Drag = 2.1;
    public const double MinSpeed = 260.0;
    public const double MaxSpeed = 600.0;
    public const double GrowSeconds = 0.1;
    public const double FadeSeconds = 0.35;
    public const double MinLife = 1.1;
    public const double MaxLife = 1.45;

    /// <summary>Kick of the button as the burst leaves: up to 1.07 in 130 ms, back in 330 ms, after a 12 ms delay.</summary>
    public const double KickScale = 1.07;
    public const double KickUpSeconds = 0.13;
    public const double KickDownSeconds = 0.33;
    public const double KickDelaySeconds = 0.012;

    /// <summary>Press scale on PART_Body in Full motion: 0.96 over 100 ms ease-out.</summary>
    public const double PressScale = 0.96;
    public const double PressSeconds = 0.1;

    /// <summary>Official <c>CelebrateButtonToken</c> geometry &amp; reach constants.</summary>
    public const double ButtonHeight = 40.0;
    public const double ButtonPaddingX = 20.0;
    public const double LabelFontSize = 13.0;
    public const double LabelLetterSpacing = -0.13;
    public const double IconGap = 8.0;
    public const double SpinnerSize = 14.0;
    public const double SpinnerThickness = 1.0;
    public const double SpinnerTurnSeconds = 0.7;
    public const double CheckSize = 16.0;
    public const double DisabledOpacity = 0.52;

    public const float ReachSide = 150f;
    public const float ReachTop = 190f;
    public const float ReachBottom = 110f;

    /// <summary>Label swap motion constants from <c>CelebrateButtonLabels</c>.</summary>
    public const double Drift = 4.0;
    public const double Blur = 2.0;
    public const double LabelEnterSeconds = 0.20;
    public const double LabelExitSeconds = 0.15;
    public const double LabelReducedFadeSeconds = 0.10;

    /// <summary>Reduced-motion busy pulse constants from <c>ArcBusyPulse</c>.</summary>
    public const double BusyPulsePeriod = 1.8;
    public const double BusyPulseMinOpacity = 0.45;

    /// <summary>Sunny yellow mixed into the default confetti palette (#F8CC38 in both appearances).</summary>
    public static readonly Color ConfettiYellow = Color.FromRgb(0xF8, 0xCC, 0x38);

    /// <summary>Critically damped capsule width spring (k=300, c=34.6).</summary>
    public static readonly SpringSpec WidthSpring = SpringSpec.FromPhysical(300.0, 34.6);

    /// <summary>Critically damped label drift settle spring (k=680, c=52).</summary>
    public static readonly SpringSpec DriftSpring = SpringSpec.FromPhysical(680.0, 52.0);

    // Where pieces leave: share of top edge, bottom edge, and each round end.
    private const double TopShare = 0.42;
    private const double BottomShare = 0.20;

    // Default five-tone palette weights: accent, lighter tone, strong tone, sunny yellow, foreground ink.
    private static readonly double[] s_paletteWeights = [0.38, 0.20, 0.10, 0.22, 0.10];

    /// <summary>
    /// Fills <paramref name="target"/> (length >= 5) with the official five-tone default confetti palette
    /// resolved from <paramref name="tokens"/> at burst time.
    /// </summary>
    public static void ResolveDefaultPalette(ArcDesignTokens tokens, Color[] target)
    {
        target[0] = tokens.Accent;
        target[1] = ArcColor.LerpOklab(tokens.Accent, Color.White, 0.55);
        target[2] = tokens.AccentStrong;
        target[3] = ConfettiYellow;
        target[4] = tokens.Foreground;
    }

    /// <summary>
    /// Emits up to <paramref name="count"/> pieces into <paramref name="pieces"/> (live ones first,
    /// <paramref name="live"/> of them) from the outline of a <paramref name="width"/> by <paramref name="height"/>
    /// capsule at the origin. Returns the new live count.
    /// </summary>
    public static int Emit(
        ConfettiPiece[] pieces,
        int live,
        int count,
        double width,
        double height,
        int colors,
        bool weighted,
        Random random)
    {
        int free = Math.Min(pieces.Length, MaxLive) - live;
        int n = Math.Clamp(count, 0, Math.Max(0, free));
        double r = Math.Min(height, width) / 2.0;
        double straight = Math.Max(0.0, width - (2.0 * r));

        for (int i = 0; i < n; i++)
        {
            ref var p = ref pieces[live + i];
            OutlinePoint(
                random.NextDouble(),
                random.NextDouble(),
                width,
                height,
                r,
                straight,
                out double x,
                out double y,
                out double nx,
                out double ny);

            double angle = Math.Atan2(ny, nx);
            if (Math.Abs(nx) > 0.3)
            {
                // The round ends lean upward: rotate toward -90° by up to 30°.
                double tilt = random.NextDouble() * (Math.PI / 6.0);
                angle += nx > 0 ? -tilt : tilt;
            }
            else
            {
                angle += (random.NextDouble() - 0.5) * (Math.PI / 3.0);
            }

            double speed = MinSpeed + (random.NextDouble() * (MaxSpeed - MinSpeed));
            p.X = x;
            p.Y = y;
            p.Vx = Math.Cos(angle) * speed;
            p.Vy = Math.Sin(angle) * speed;
            p.Rotation = random.NextDouble() * Math.PI * 2.0;
            p.Spin = (random.NextDouble() - 0.5) * 16.0;
            p.Flip = random.NextDouble() * Math.PI * 2.0;
            p.FlipRate = 8.0 + (random.NextDouble() * 10.0);
            p.FlutterPhase = random.NextDouble() * Math.PI * 2.0;
            p.FlutterRate = 4.0 + (random.NextDouble() * 5.0);
            p.FlutterSpeed = 15.0 + (random.NextDouble() * 25.0);
            p.Age = 0.0;
            p.Life = MinLife + (random.NextDouble() * (MaxLife - MinLife));

            double kind = random.NextDouble();
            if (kind < 0.35)
            {
                p.Shape = ConfettiShape.Ribbon;
                p.Width = 10.0 + (random.NextDouble() * 5.0);
                p.Height = 4.0 + random.NextDouble();
            }
            else if (kind < 0.60)
            {
                p.Shape = ConfettiShape.Square;
                p.Width = p.Height = 6.0 + (random.NextDouble() * 2.0);
            }
            else if (kind < 0.85)
            {
                p.Shape = ConfettiShape.Circle;
                p.Width = p.Height = 5.0 + (random.NextDouble() * 3.0);
            }
            else
            {
                p.Shape = ConfettiShape.Triangle;
                p.Width = p.Height = 7.0 + (random.NextDouble() * 2.0);
            }

            p.Color = (byte)PickColor(random.NextDouble(), colors, weighted);
        }

        return live + n;
    }

    /// <summary>A point on the capsule outline and its outward normal; <paramref name="u"/> picks the side, <paramref name="v"/> the place on it.</summary>
    internal static void OutlinePoint(
        double u,
        double v,
        double width,
        double height,
        double r,
        double straight,
        out double x,
        out double y,
        out double nx,
        out double ny)
    {
        double cy = height / 2.0;
        if (u < TopShare && straight > 0.0)
        {
            x = r + (v * straight);
            y = cy - r;
            nx = 0.0;
            ny = -1.0;
            return;
        }
        if (u < TopShare + BottomShare && straight > 0.0)
        {
            x = r + (v * straight);
            y = cy + r;
            nx = 0.0;
            ny = 1.0;
            return;
        }

        // A round end: a half circle from -90° to 90° (right) or 90° to 270° (left).
        bool right = straight <= 0.0
            ? v >= 0.5
            : u >= TopShare + BottomShare + ((1.0 - TopShare - BottomShare) / 2.0);
        double t = straight <= 0.0 ? (v * 2.0) % 1.0 : v;
        double a = (-Math.PI / 2.0) + (t * Math.PI);
        double cx = right ? r + straight : r;
        nx = Math.Cos(a) * (right ? 1.0 : -1.0);
        ny = Math.Sin(a);
        x = cx + (nx * r);
        y = cy + (ny * r);
    }

    private static int PickColor(double u, int colors, bool weighted)
    {
        if (colors <= 1)
        {
            return 0;
        }
        if (!weighted || colors != s_paletteWeights.Length)
        {
            return Math.Min(colors - 1, (int)(u * colors));
        }

        double acc = 0.0;
        for (int i = 0; i < s_paletteWeights.Length; i++)
        {
            acc += s_paletteWeights[i];
            if (u < acc)
            {
                return i;
            }
        }
        return s_paletteWeights.Length - 1;
    }

    /// <summary>
    /// Advances every live piece by <paramref name="dt"/> seconds and drops expired ones, keeping live pieces
    /// packed at the front. Returns the new live count.
    /// </summary>
    public static int Step(ConfettiPiece[] pieces, int live, double dt)
    {
        if (dt <= 0.0)
        {
            return live;
        }

        double drag = Math.Exp(-Drag * dt);
        int write = 0;
        for (int i = 0; i < live; i++)
        {
            ref var p = ref pieces[i];
            p.Age += dt;
            if (p.Age >= p.Life)
            {
                continue;
            }

            p.Vy += Gravity * dt;
            p.Vx *= drag;
            p.Vy *= drag;
            p.FlutterPhase += p.FlutterRate * dt;
            p.X += (p.Vx + (Math.Sin(p.FlutterPhase) * p.FlutterSpeed)) * dt;
            p.Y += p.Vy * dt;
            p.Rotation += p.Spin * dt;
            p.Flip += p.FlipRate * dt;

            if (write != i)
            {
                pieces[write] = p;
            }
            write++;
        }

        return write;
    }

    /// <summary>The piece's scale now: grows from 0 to 1 over the first 100 ms.</summary>
    public static double Grow(in ConfettiPiece p) => Math.Clamp(p.Age / GrowSeconds, 0.0, 1.0);

    /// <summary>The piece's opacity now: 1 until the last 350 ms of its life, then down to 0.</summary>
    public static double Alpha(in ConfettiPiece p) => Math.Clamp((p.Life - p.Age) / FadeSeconds, 0.0, 1.0);

    /// <summary>The button's kick scale <paramref name="t"/> seconds after the burst: 1 → 1.07 → 1 on <c>ArcEasings.Standard</c>.</summary>
    public static double Kick(double t)
    {
        if (t <= 0.0 || t >= KickUpSeconds + KickDownSeconds)
        {
            return 1.0;
        }
        return t < KickUpSeconds
            ? 1.0 + ((KickScale - 1.0) * EaseStandard(t / KickUpSeconds))
            : 1.0 + ((KickScale - 1.0) * (1.0 - EaseStandard((t - KickUpSeconds) / KickDownSeconds)));
    }

    /// <summary>Evaluates <c>ArcEasings.Standard</c>: <c>cubic-bezier(0.22, 1, 0.36, 1)</c>.</summary>
    public static double EaseStandard(double t) => EvalCubicBezier(t, 0.22, 1.0, 0.36, 1.0);

    /// <summary>Evaluates CSS <c>ease-out</c>: <c>cubic-bezier(0, 0, 0.58, 1)</c>.</summary>
    public static double EaseOut(double t) => EvalCubicBezier(t, 0.0, 0.0, 0.58, 1.0);

    /// <summary>Advances the reduced-motion busy pulse phase within <see cref="BusyPulsePeriod"/>.</summary>
    public static double AdvanceBusyPulse(double phase, double seconds)
    {
        double next = (phase + Math.Max(0.0, seconds)) % BusyPulsePeriod;
        return double.IsFinite(next) ? next : 0.0;
    }

    /// <summary>Evaluates <c>ArcBusyPulse.Opacity</c>: 1 → 0.45 → 1 cosine ease over 1.8 s.</summary>
    public static double BusyPulseOpacity(double seconds)
    {
        if (!(seconds > 0.0) || !double.IsFinite(seconds))
        {
            return 1.0;
        }
        double phase = (seconds % BusyPulsePeriod) / BusyPulsePeriod;
        double half = phase < 0.5 ? phase * 2.0 : (1.0 - phase) * 2.0;
        return 1.0 - ((1.0 - BusyPulseMinOpacity) * (1.0 - Math.Cos(Math.PI * half)) * 0.5);
    }

    private static double EvalCubicBezier(double t, double x1, double y1, double x2, double y2)
    {
        if (t <= 0.0) return 0.0;
        if (t >= 1.0) return 1.0;

        double u = t;
        for (int i = 0; i < 6; i++)
        {
            double x = SampleBezier(u, x1, x2) - t;
            if (Math.Abs(x) < 1e-7)
            {
                break;
            }
            double dx = SampleBezierDerivative(u, x1, x2);
            if (Math.Abs(dx) < 1e-6)
            {
                break;
            }
            u = Math.Clamp(u - (x / dx), 0.0, 1.0);
        }

        double lo = 0.0;
        double hi = 1.0;
        double cur = SampleBezier(u, x1, x2);
        if (Math.Abs(cur - t) >= 1e-6)
        {
            for (int i = 0; i < 16; i++)
            {
                double mid = 0.5 * (lo + hi);
                double xm = SampleBezier(mid, x1, x2);
                if (xm < t) lo = mid;
                else hi = mid;
            }
            u = 0.5 * (lo + hi);
        }

        return SampleBezier(u, y1, y2);
    }

    private static double SampleBezier(double u, double p1, double p2)
    {
        double inv = 1.0 - u;
        return (3.0 * inv * inv * u * p1) + (3.0 * inv * u * u * p2) + (u * u * u);
    }

    private static double SampleBezierDerivative(double u, double p1, double p2)
    {
        double inv = 1.0 - u;
        return (3.0 * inv * inv * p1) + (6.0 * inv * u * (p2 - p1)) + (3.0 * u * u * (1.0 - p2));
    }
}
