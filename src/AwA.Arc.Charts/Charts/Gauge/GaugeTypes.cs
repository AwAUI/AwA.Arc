using System;
using System.Globalization;
using AwA.Arc.Motion;
using AwAUI;
using AwAUI.Graphics;

namespace AwA.Arc;

/// <summary>Color family of a <see cref="Gauge"/> ring and its state label (1:1 with <c>TKCode.Arc.GaugeTone</c>).</summary>
public enum GaugeTone
{
    /// <summary>The theme accent (ring <c>Accent</c>, status label <c>AccentStrong</c>).</summary>
    Accent,

    /// <summary>Semantic success color.</summary>
    Success,

    /// <summary>Semantic warning color.</summary>
    Warning,

    /// <summary>Semantic danger color.</summary>
    Danger,
}

/// <summary>
/// A named threshold band starting at <see cref="From"/> (in value units). The highest band the value reaches
/// sets the ring's tone and names the state under the number, so state never rests on color alone.
/// Mirrors <c>TKCode.Arc.GaugeThreshold</c> 1:1 with an optional custom <see cref="Color"/> override.
/// </summary>
public sealed class GaugeThreshold
{
    /// <summary>Creates an empty threshold band.</summary>
    public GaugeThreshold()
    {
    }

    /// <summary>Creates a threshold band starting at <paramref name="from"/>.</summary>
    public GaugeThreshold(double from, GaugeTone tone, string label, Color? color = null)
    {
        From = from;
        Tone = tone;
        Label = label ?? string.Empty;
        Color = color;
    }

    /// <summary>Lowest value of the band, in the gauge's value units.</summary>
    public double From { get; set; }

    /// <summary>Ring and status label tone while the value is in this band.</summary>
    public GaugeTone Tone { get; set; }

    /// <summary>State name shown under the number, such as "Healthy", "Filling up", or "Critical".</summary>
    public string Label { get; set; } = string.Empty;

    /// <summary>Optional explicit color override for this threshold band.</summary>
    public Color? Color { get; set; }
}

/// <summary>
/// Snapshot of a pointer hover inspection point along the <see cref="Gauge"/> arc.
/// </summary>
public readonly record struct GaugeInspectInfo(
    double Value,
    double Fraction,
    int Percent,
    GaugeThreshold? Threshold,
    Point RingPoint);

/// <summary>
/// Pure geometry, polar hit testing, OKLab color resolution, and zero-allocation spring/tween math for
/// <see cref="Gauge"/>, porting official <c>TKCode.Arc/Charts/Gauge</c> 1:1.
/// </summary>
public static class GaugeMath
{
    /// <summary>Default start angle in degrees clockwise from 12 o'clock (TKCode.Arc: -135°).</summary>
    public const double DefaultStartAngle = -135.0;

    /// <summary>Default arc sweep span in degrees (TKCode.Arc: 270°).</summary>
    public const double DefaultSweepAngle = 270.0;

    /// <summary>Nominal viewBox width (TKCode.Arc: 100).</summary>
    public const double ViewBoxWidth = 100.0;

    /// <summary>Nominal ring radius inside the 100-wide viewBox (TKCode.Arc: 42).</summary>
    public const double ViewBoxRadius = 42.0;

    /// <summary>Default ring stroke width in 100-wide viewBox units (TKCode.Arc <c>GaugeToken.RingThickness</c>: 9).</summary>
    public const double DefaultRingThickness = 9.0;

    /// <summary>Default dial width in logical pixels (TKCode.Arc <c>GaugeToken.DialMaxWidth</c>: 176).</summary>
    public const double DefaultDialMaxWidth = 176.0;

    /// <summary>Default vertical gap between the dial bottom and the caption (TKCode.Arc <c>GaugeToken.CaptionGap</c>: 10).</summary>
    public const double DefaultCaptionGap = 10.0;

    /// <summary>Resting background track opacity relative to the ring color (TKCode.Arc: 0.13).</summary>
    public const double TrackOpacity = 0.13;

    /// <summary>Leading cap fade-in ramp sweep fraction (TKCode.Arc: 0.02).</summary>
    public const double CapFadeSweep = 0.02;

    /// <summary>First-view fill spring matching TKCode.Arc: <c>SpringSpec.FromVisual(0.48 * 1.6, 0)</c> = 0.768s critically damped.</summary>
    public static readonly SpringSpec RevealSpring = SpringSpec.FromVisual(ArcMotionPresets.Considered.TotalSeconds * 1.6, 0.0);

    /// <summary>Subsequent ring sweep spring matching TKCode.Arc: <c>ArcSpring.Morph</c>.</summary>
    public static readonly SpringSpec SweepUpdateSpring = ArcMotionPresets.Morph;

    /// <summary>Subsequent number counting spring matching TKCode.Arc: <c>ArcSpring.Smooth</c>.</summary>
    public static readonly SpringSpec CountUpdateSpring = ArcMotionPresets.Smooth;

    /// <summary>Hover inspection marker tracking spring (<c>ArcSpring.Snappy</c>).</summary>
    public static readonly SpringSpec HoverTrackSpring = ArcMotionPresets.Snappy;

    /// <summary>Color &amp; status crossfade duration matching TKCode.Arc: <c>ArcMotionPresets.Standard</c> (240ms).</summary>
    public const double StandardTweenSeconds = 0.24;

    /// <summary>Fast hover highlight fade duration (140ms).</summary>
    public const double HoverTweenSeconds = 0.14;

    /// <summary>Per-digit rolling drum transition duration (140ms).</summary>
    public const double DigitRollSeconds = 0.14;

    /// <summary>Maximum simulation delta per tick to keep springs stable across pauses.</summary>
    public const double MaxFrameDt = 0.05;

    /// <summary>Target animation cadence (~60fps).</summary>
    public static readonly TimeSpan FrameInterval = TimeSpan.FromMilliseconds(16);

    /// <summary>Computed local geometry for the dial surface and optional caption underneath.</summary>
    public readonly record struct DialGeometry(
        float SurfaceWidth,
        float SurfaceHeight,
        float DialX,
        float DialY,
        float DialWidth,
        float DialHeight,
        float Scale,
        float CenterX,
        float CenterY,
        float Radius,
        float Thickness,
        double StartAngleDeg,
        double SweepAngleDeg,
        float StartRad,
        float SweepRad,
        float DigitFontSize,
        float UnitFontSize,
        float StatusFontSize,
        float LabelFontSize,
        float DetailFontSize,
        float CaptionTop,
        float LabelHeight,
        float DetailHeight,
        bool HasLabel,
        bool HasDetail);

    /// <summary>Computes the effective start angle (degrees clockwise from 12 o'clock) for a sweep span.</summary>
    public static double ResolveStartAngle(double sweepAngleDeg, double? explicitStartAngle)
    {
        if (explicitStartAngle.HasValue && double.IsFinite(explicitStartAngle.Value))
        {
            return explicitStartAngle.Value;
        }
        double sweep = ClampSweep(sweepAngleDeg);
        return -sweep * 0.5;
    }

    /// <summary>Clamps sweep angle to a sensible radial arc range [90°, 360°].</summary>
    public static double ClampSweep(double sweepAngleDeg)
        => double.IsFinite(sweepAngleDeg) ? Math.Clamp(sweepAngleDeg, 90.0, 360.0) : DefaultSweepAngle;

    /// <summary>
    /// Computes the dial height-to-width aspect ratio so the default 270° arc uses TKCode.Arc's exact <c>0.90</c>
    /// ratio, a 180° semi-circle uses a snug <c>0.62</c> ratio, and a 220° arc uses <c>0.82</c>.
    /// </summary>
    public static double ComputeDialAspect(double startAngleDeg, double sweepAngleDeg, bool explicitStart)
    {
        double sweep = ClampSweep(sweepAngleDeg);
        if (!explicitStart && Math.Abs(sweep - DefaultSweepAngle) < 0.05)
        {
            return 0.90;
        }
        if (!explicitStart)
        {
            double halfRad = (sweep * 0.5) * (Math.PI / 180.0);
            // Bottom-most ring point in 100-unit viewBox (center at y=50, radius=42, half stroke ~4.5 + pad 5.8)
            double bottomY = 50.0 - ViewBoxRadius * Math.Cos(halfRad);
            double extent = Math.Max(62.0, bottomY + 10.3);
            return Math.Clamp(extent / 100.0, 0.62, 1.0);
        }

        // Arbitrary start angle: sample arc endpoints and bottom cardinal (180°) if covered
        double endDeg = startAngleDeg + sweep;
        double maxY = Math.Max(
            50.0 - ViewBoxRadius * Math.Cos(startAngleDeg * Math.PI / 180.0),
            50.0 - ViewBoxRadius * Math.Cos(endDeg * Math.PI / 180.0));
        if (CoversAngle(startAngleDeg, sweep, 180.0))
        {
            maxY = Math.Max(maxY, 50.0 + ViewBoxRadius);
        }
        return Math.Clamp((maxY + 10.3) / 100.0, 0.62, 1.0);
    }

    /// <summary>Computes exact dial and caption layout metrics in logical pixels.</summary>
    public static DialGeometry ComputeGeometry(
        float dialWidth,
        float? explicitStrokePx,
        double ringThicknessViewBox,
        double sweepAngleDeg,
        double? explicitStartAngle,
        double captionGap,
        bool hasLabel,
        bool hasDetail,
        ArcDesignTokens tokens)
    {
        float w = MathF.Max(64f, float.IsFinite(dialWidth) ? dialWidth : (float)DefaultDialMaxWidth);
        double sweep = ClampSweep(sweepAngleDeg);
        double start = ResolveStartAngle(sweep, explicitStartAngle);
        double aspect = ComputeDialAspect(start, sweep, explicitStartAngle.HasValue);

        float dialH = MathF.Ceiling(w * (float)aspect);
        float scale = w / (float)ViewBoxWidth;
        float radius = (float)ViewBoxRadius * scale;

        float thickness = explicitStrokePx.HasValue && float.IsFinite(explicitStrokePx.Value)
            ? Math.Clamp(explicitStrokePx.Value, 3f, w * 0.25f)
            : Math.Clamp((float)(Math.Clamp(ringThicknessViewBox, 2.0, 22.0) * scale), 3f, w * 0.25f);

        // Ring center is the center of a square as wide as the dial (TKCode.Arc: (dial.Center.X, dial.Y + width / 2))
        float centerX = w * 0.5f;
        float centerY = w * 0.5f;

        // Typography scaling matching TKCode.Arc Gauge.MeasureOverride
        float ratio = MathF.Min(1f, w / (float)DefaultDialMaxWidth);
        float digitSize = MathF.Max(13f, 36f * ratio);
        float unitSize = MathF.Max(9f, digitSize * 0.5f);
        float xsBase = (float)(tokens.TypeXS > 0 ? tokens.TypeXS : 12.0);
        float smBase = (float)(tokens.TypeSM > 0 ? tokens.TypeSM : 14.0);
        float statusSize = MathF.Max(9f, xsBase * MathF.Min(1f, MathF.Max(0.78f, ratio)));
        float labelSize = smBase;
        float detailSize = xsBase;

        float labelH = hasLabel ? MathF.Ceiling(labelSize * 1.4f) : 0f;
        float detailH = hasDetail ? MathF.Ceiling(detailSize * 1.4f) : 0f;
        float captionH = labelH + detailH + (hasLabel && hasDetail ? 3f : 0f);
        float gap = (float)Math.Max(0.0, double.IsFinite(captionGap) ? captionGap : DefaultCaptionGap);
        float captionTop = dialH + (captionH > 0f ? gap : 0f);
        float totalH = captionH > 0f ? captionTop + captionH : dialH;

        float startRad = (float)AngleDegToCanvasRad(start);
        float sweepRad = (float)(sweep * (Math.PI / 180.0));

        return new DialGeometry(
            SurfaceWidth: w,
            SurfaceHeight: MathF.Ceiling(totalH),
            DialX: 0f,
            DialY: 0f,
            DialWidth: w,
            DialHeight: dialH,
            Scale: scale,
            CenterX: centerX,
            CenterY: centerY,
            Radius: radius,
            Thickness: thickness,
            StartAngleDeg: start,
            SweepAngleDeg: sweep,
            StartRad: startRad,
            SweepRad: sweepRad,
            DigitFontSize: digitSize,
            UnitFontSize: unitSize,
            StatusFontSize: statusSize,
            LabelFontSize: labelSize,
            DetailFontSize: detailSize,
            CaptionTop: captionTop,
            LabelHeight: labelH,
            DetailHeight: detailH,
            HasLabel: hasLabel,
            HasDetail: hasDetail);
    }

    /// <summary>Converts an angle measured clockwise from 12 o'clock (degrees) into AwAUI canvas radians (0 = 3 o'clock).</summary>
    public static double AngleDegToCanvasRad(double degreesFromTop)
        => (degreesFromTop - 90.0) * (Math.PI / 180.0);

    /// <summary>Computes a point on a circle at <paramref name="degreesFromTop"/> clockwise from 12 o'clock.</summary>
    public static Point PointOnRing(float centerX, float centerY, float radius, double degreesFromTop)
    {
        double rad = degreesFromTop * (Math.PI / 180.0);
        return new Point(
            centerX + radius * (float)Math.Sin(rad),
            centerY - radius * (float)Math.Cos(rad));
    }

    /// <summary>
    /// Polar annulus hit test along the radial arc. Returns true when <paramref name="localPoint"/> lies within
    /// the ring band (with generous touch/hover padding) and within the angular sweep (including rounded caps).
    /// </summary>
    public static bool TryPolarHitTest(
        Point localPoint,
        in DialGeometry geom,
        out double fraction,
        out Point ringPoint)
    {
        fraction = 0.0;
        ringPoint = default;

        double dx = localPoint.X - geom.CenterX;
        double dy = localPoint.Y - geom.CenterY;
        double r = Math.Sqrt(dx * dx + dy * dy);
        double halfThick = geom.Thickness * 0.5;
        double pad = Math.Max(7.0, geom.Thickness * 0.55);

        if (r < Math.Max(4.0, geom.Radius - halfThick - pad) || r > geom.Radius + halfThick + pad)
        {
            return false;
        }

        // Angle clockwise from 12 o'clock in [-180, 180]
        double angleDeg = Math.Atan2(dx, -dy) * (180.0 / Math.PI);
        double rel = NormalizeDelta(angleDeg - geom.StartAngleDeg);

        // Allow small angular cap tolerance around start and end
        double capTolDeg = geom.Radius > 1f
            ? (halfThick / geom.Radius) * (180.0 / Math.PI) + 4.0
            : 6.0;

        double clampedRel;
        if (rel >= 0.0 && rel <= geom.SweepAngleDeg)
        {
            clampedRel = rel;
        }
        else if (rel > geom.SweepAngleDeg && rel <= geom.SweepAngleDeg + capTolDeg)
        {
            clampedRel = geom.SweepAngleDeg;
        }
        else if (rel >= 360.0 - capTolDeg)
        {
            clampedRel = 0.0;
        }
        else
        {
            return false;
        }

        fraction = geom.SweepAngleDeg > 1e-6 ? Math.Clamp(clampedRel / geom.SweepAngleDeg, 0.0, 1.0) : 0.0;
        double hitAngle = geom.StartAngleDeg + fraction * geom.SweepAngleDeg;
        ringPoint = PointOnRing(geom.CenterX, geom.CenterY, geom.Radius, hitAngle);
        return true;
    }

    /// <summary>Resolves the ring color for a <see cref="GaugeTone"/> from the active OKLCH theme tokens.</summary>
    public static Color ResolveToneColor(GaugeTone tone, ArcDesignTokens tokens) => tone switch
    {
        GaugeTone.Success => tokens.Success,
        GaugeTone.Warning => tokens.Warning,
        GaugeTone.Danger => tokens.Danger,
        _ => tokens.Accent,
    };

    /// <summary>Resolves the status text color (TKCode.Arc: <c>AccentStrong</c> for Accent, otherwise ring color).</summary>
    public static Color ResolveTextColor(GaugeTone tone, Color ringColor, ArcDesignTokens tokens)
        => tone == GaugeTone.Accent ? tokens.AccentStrong : ringColor;

    /// <summary>Arc's standard ease-out curve approximating <c>cubic-bezier(0.2, 0, 0, 1)</c>.</summary>
    public static double EaseStandard(double t)
    {
        t = Math.Clamp(t, 0.0, 1.0);
        double inv = 1.0 - t;
        return 1.0 - inv * inv * inv;
    }

    /// <summary>Formats a numeric reading cleanly (up to 1 fractional digit, invariant/current culture).</summary>
    public static string FormatRawValue(double value)
    {
        if (!double.IsFinite(value))
        {
            return "0";
        }
        double rounded = Math.Round(value, 1, MidpointRounding.AwayFromZero);
        if (Math.Abs(rounded - Math.Round(rounded)) < 1e-6)
        {
            return ((long)Math.Round(rounded)).ToString(CultureInfo.InvariantCulture);
        }
        return rounded.ToString("0.#", CultureInfo.InvariantCulture);
    }

    private static double NormalizeDelta(double deg)
    {
        double m = deg % 360.0;
        return m < 0.0 ? m + 360.0 : m;
    }

    private static bool CoversAngle(double startDeg, double sweepDeg, double targetDeg)
    {
        double rel = NormalizeDelta(targetDeg - startDeg);
        return rel <= sweepDeg;
    }

    /// <summary>Zero-allocation closed-form damped harmonic spring with velocity preservation.</summary>
    internal struct ScalarSpring
    {
        public double Value;
        public double Velocity;
        public double Start;
        public double StartVelocity;
        public double Target;
        public double Elapsed;
        public double RestDelta;
        public SpringSpec Spec;
        public bool IsAnimating;

        public ScalarSpring(double initial)
        {
            Value = initial;
            Velocity = 0.0;
            Start = initial;
            StartVelocity = 0.0;
            Target = initial;
            Elapsed = 0.0;
            RestDelta = 0.0005;
            Spec = CountUpdateSpring;
            IsAnimating = false;
        }

        public void Jump(double value)
        {
            Value = value;
            Velocity = 0.0;
            Start = value;
            StartVelocity = 0.0;
            Target = value;
            Elapsed = 0.0;
            IsAnimating = false;
        }

        public void AnimateTo(double target, SpringSpec spec, double restDelta = 0.0005)
        {
            if (Math.Abs(Target - target) <= 1e-9 && (IsAnimating || Math.Abs(Value - target) <= 1e-9))
            {
                return;
            }
            if (Math.Abs(Value - target) <= restDelta * 0.5 && Math.Abs(Velocity) <= restDelta * 10.0)
            {
                Jump(target);
                return;
            }
            Start = Value;
            StartVelocity = Velocity;
            Target = target;
            Spec = spec;
            Elapsed = 0.0;
            RestDelta = Math.Max(1e-6, restDelta);
            IsAnimating = true;
        }

        public bool Step(double dt)
        {
            if (!IsAnimating)
            {
                return false;
            }
            Elapsed += dt;
            var (x, v) = SpringSolver.Evaluate(Spec, Start - Target, StartVelocity, Elapsed);
            Value = Target + x;
            Velocity = v;

            double speedLimit = RestDelta * 125.0;
            if ((Math.Abs(x) <= RestDelta && Math.Abs(v) <= speedLimit) || Elapsed >= 8.0)
            {
                Value = Target;
                Velocity = 0.0;
                IsAnimating = false;
                return false;
            }
            return true;
        }
    }

    /// <summary>Zero-allocation ease-out scalar tween.</summary>
    internal struct ScalarTween
    {
        public double Value;
        public double From;
        public double Target;
        public double Elapsed;
        public double Duration;
        public bool IsAnimating;

        public ScalarTween(double initial)
        {
            Value = initial;
            From = initial;
            Target = initial;
            Elapsed = 0.0;
            Duration = StandardTweenSeconds;
            IsAnimating = false;
        }

        public void Jump(double value)
        {
            Value = value;
            From = value;
            Target = value;
            Elapsed = Duration;
            IsAnimating = false;
        }

        public void AnimateTo(double target, double durationSeconds)
        {
            if (Math.Abs(Target - target) <= 1e-9 && (IsAnimating || Math.Abs(Value - target) <= 1e-9))
            {
                return;
            }
            From = Value;
            Target = target;
            Elapsed = 0.0;
            Duration = Math.Max(0.001, durationSeconds);
            if (Math.Abs(Value - Target) <= 1e-5)
            {
                Value = Target;
                IsAnimating = false;
                return;
            }
            IsAnimating = true;
        }

        public bool Step(double dt)
        {
            if (!IsAnimating)
            {
                return false;
            }
            Elapsed += dt;
            if (Elapsed >= Duration)
            {
                Value = Target;
                IsAnimating = false;
                return false;
            }
            double t = EaseStandard(Elapsed / Duration);
            Value = From + (Target - From) * t;
            return true;
        }
    }

    /// <summary>
    /// Zero-allocation perceptually uniform OKLab color tween for smooth threshold transitions
    /// (zero muddy midpoints when sweeping between Success, Warning, Danger, and Accent).
    /// </summary>
    internal struct OklabColorTween
    {
        public Color Value;
        public Color From;
        public Color Target;
        public double Elapsed;
        public double Duration;
        public bool IsAnimating;

        public void Jump(Color color)
        {
            Value = color;
            From = color;
            Target = color;
            Elapsed = Duration;
            IsAnimating = false;
        }

        public void AnimateTo(Color target, double durationSeconds)
        {
            if (Target == target && (IsAnimating || Value == target))
            {
                return;
            }
            if (Value == target)
            {
                Jump(target);
                return;
            }
            From = Value;
            Target = target;
            Elapsed = 0.0;
            Duration = Math.Max(0.001, durationSeconds);
            IsAnimating = true;
        }

        public bool Step(double dt)
        {
            if (!IsAnimating)
            {
                return false;
            }
            Elapsed += dt;
            if (Elapsed >= Duration)
            {
                Value = Target;
                IsAnimating = false;
                return false;
            }
            double t = EaseStandard(Elapsed / Duration);
            Value = ArcColor.LerpOklab(From, Target, t);
            return true;
        }
    }

    /// <summary>
    /// BlurSwap typography transition matching TKCode.Arc's <c>ArcContentSwap Mode="BlurSwap"</c>
    /// for the status line, label, and detail caption with zero per-frame allocations.
    /// </summary>
    internal struct BlurSwapLine
    {
        public string CurrentText;
        public string PreviousText;
        public int Direction;
        public ScalarTween Progress;

        public BlurSwapLine(string initial)
        {
            CurrentText = initial;
            PreviousText = string.Empty;
            Direction = 1;
            Progress = new ScalarTween(1.0);
        }

        public bool IsAnimating => Progress.IsAnimating;

        public void Set(string text, int direction, bool animate)
        {
            text ??= string.Empty;
            if (string.Equals(CurrentText, text, StringComparison.Ordinal))
            {
                return;
            }
            if (!animate)
            {
                PreviousText = string.Empty;
                CurrentText = text;
                Direction = direction >= 0 ? 1 : -1;
                Progress.Jump(1.0);
                return;
            }
            PreviousText = CurrentText;
            CurrentText = text;
            Direction = direction >= 0 ? 1 : -1;
            Progress.Jump(0.0);
            Progress.AnimateTo(1.0, StandardTweenSeconds);
        }

        public void Settle()
        {
            PreviousText = string.Empty;
            Progress.Jump(1.0);
        }

        public bool Step(double dt)
        {
            bool moving = Progress.Step(dt);
            if (!moving)
            {
                PreviousText = string.Empty;
            }
            return moving;
        }
    }

    /// <summary>
    /// Fixed-capacity zero-allocation rolling digit drum state (up to 10 characters) mirroring
    /// <c>TKCode.Arc</c>'s <c>RollingDigits</c> right inside <see cref="DrawingSurface"/>.
    /// </summary>
    internal sealed class DigitDrumState
    {
        public const int MaxSlots = 12;

        private readonly char[] _current = new char[MaxSlots];
        private readonly char[] _previous = new char[MaxSlots];
        private readonly double[] _progress = new double[MaxSlots];
        private readonly int[] _direction = new int[MaxSlots];
        private int _length;
        private int _prevLength;
        private string _cachedString = "0";
        private bool _isAnimating;

        public int Length => _length;
        public bool IsAnimating => _isAnimating;
        public string Text => _cachedString;

        public char CurrentChar(int index) => _current[index];
        public char PreviousChar(int index) => _previous[index];
        public double Progress(int index) => _progress[index];
        public int Direction(int index) => _direction[index];

        public void SetText(string text, int direction, bool animate)
        {
            text ??= string.Empty;
            SetTextCore(text.AsSpan(), text, direction, animate);
        }

        public void SetText(ReadOnlySpan<char> text, int direction, bool animate)
            => SetTextCore(text, null, direction, animate);

        private void SetTextCore(ReadOnlySpan<char> text, string? existingString, int direction, bool animate)
        {
            int len = Math.Min(text.Length, MaxSlots);
            if (len == _length)
            {
                bool same = true;
                for (int i = 0; i < len; i++)
                {
                    if (_current[i] != text[i])
                    {
                        same = false;
                        break;
                    }
                }
                if (same)
                {
                    return;
                }
            }

            int dir = direction >= 0 ? 1 : -1;

            if (!animate || _length == 0)
            {
                for (int i = 0; i < len; i++)
                {
                    _current[i] = text[i];
                    _previous[i] = '\0';
                    _progress[i] = 1.0;
                    _direction[i] = dir;
                }
                _length = len;
                _prevLength = len;
                _isAnimating = false;
                _cachedString = existingString is not null && existingString.Length <= MaxSlots
                    ? existingString
                    : text.Length <= MaxSlots ? new string(text) : new string(text[..MaxSlots]);
                return;
            }

            // Align from the right (least significant digit) so tens/ones roll smoothly when digit count changes
            int oldLen = _length;
            Span<char> oldCopy = stackalloc char[MaxSlots];
            for (int i = 0; i < oldLen; i++)
            {
                oldCopy[i] = _current[i];
            }

            bool anyRolling = false;
            for (int i = 0; i < len; i++)
            {
                char nextCh = text[i];
                int fromRight = len - 1 - i;
                int oldIdx = oldLen - 1 - fromRight;
                char oldCh = oldIdx >= 0 ? oldCopy[oldIdx] : '\0';

                _current[i] = nextCh;
                if (oldCh != nextCh && IsDigit(nextCh))
                {
                    _previous[i] = oldCh;
                    _progress[i] = 0.0;
                    _direction[i] = dir;
                    anyRolling = true;
                }
                else
                {
                    _previous[i] = '\0';
                    _progress[i] = 1.0;
                    _direction[i] = dir;
                }
            }

            _prevLength = oldLen;
            _length = len;
            _isAnimating = anyRolling;
            _cachedString = existingString is not null && existingString.Length <= MaxSlots
                ? existingString
                : text.Length <= MaxSlots ? new string(text) : new string(text[..MaxSlots]);
        }

        public void Settle()
        {
            for (int i = 0; i < _length; i++)
            {
                _previous[i] = '\0';
                _progress[i] = 1.0;
            }
            _isAnimating = false;
        }

        public bool Step(double dt)
        {
            if (!_isAnimating)
            {
                return false;
            }

            double step = dt / DigitRollSeconds;
            bool stillMoving = false;
            for (int i = 0; i < _length; i++)
            {
                if (_progress[i] < 1.0)
                {
                    double next = _progress[i] + step;
                    if (next >= 1.0)
                    {
                        _progress[i] = 1.0;
                        _previous[i] = '\0';
                    }
                    else
                    {
                        _progress[i] = next;
                        stillMoving = true;
                    }
                }
            }
            _isAnimating = stillMoving;
            return stillMoving;
        }

        private static bool IsDigit(char c) => c >= '0' && c <= '9';
    }
}
