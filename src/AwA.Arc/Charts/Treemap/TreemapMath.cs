using System;
using System.Collections.Generic;
using System.Globalization;
using AwA.Arc.Motion;
using AwAUI;

namespace AwA.Arc;

/// <summary>
/// Pure algorithmic, color-mixing, directional navigation, and closed-form spring physics engine for
/// <see cref="Treemap"/>, porting TKCode.Arc's <c>TreemapLayout</c>, <c>TreemapStage</c>, and <c>ChartsBMath</c>
/// 1:1 with zero per-frame allocations.
/// </summary>
public static class TreemapMath
{
    /// <summary>Culture used for default en-US grouped numeric and percentage formatting.</summary>
    public static readonly CultureInfo EnUs = global::AwA.Arc.ArcCulture.Get("en-US");

    /// <summary>Gap in logical pixels separating neighboring tiles (<c>TreemapLayout.Gap = 2</c>).</summary>
    public const double TileGap = 2.0;

    /// <summary>Inner padding in logical pixels inside a branch tile (<c>TreemapLayout.Pad = 3</c>).</summary>
    public const double BranchPad = 3.0;

    /// <summary>Header band height in logical pixels reserved for a branch tile's label and total (<c>TreemapLayout.Header = 22</c>).</summary>
    public const double BranchHeaderHeight = 22.0;

    /// <summary>Default corner radius of the clipped tile stage (<c>TreemapToken.StageRadius = 12</c>).</summary>
    public const double StageRadius = 12.0;

    /// <summary>Vertical spacing between breadcrumb bar, tile stage, and color scale (<c>TreemapToken.FigureGap = 12</c>).</summary>
    public const double FigureGap = 12.0;

    /// <summary>Discrete stepped swatch count for the optional shading measure (<c>Treemap.Steps = 5</c>).</summary>
    public const int ColorSteps = 5;

    /// <summary>Minimum stage tile width/height to render a branch header band.</summary>
    public const double MinHeaderWidth = 64.0;
    public const double MinHeaderHeight = 48.0;

    /// <summary>Minimum tile width/height to show a tile name label (value appears above 54 px high).</summary>
    public const double MinLabelWidth = 64.0;
    public const double MinLabelHeight = 38.0;
    public const double MinValueHeight = 54.0;

    /// <summary>Default shade share mixed into Surface when no ColorLabel/ColorValue is active (<c>0.34</c>).</summary>
    public const double DefaultShadeShare = 0.34;

    /// <summary>Branch container backdrop mix share into Surface (<c>0.09</c>).</summary>
    public const double BranchHeaderMixShare = 0.09;

    /// <summary>Tooltip gap from pointer or tile anchor (<c>TipGap = 14</c>).</summary>
    public const double TipGap = 14.0;

    /// <summary>Zoom and data-morph spring matching TKCode.Arc (<c>ChartsBMath.Physical(0.62, 0.06)</c>).</summary>
    public static readonly SpringSpec ZoomSpring = SpringSpec.FromVisual(0.62, 0.06);

    /// <summary>First-reveal largest-first wave spring (<c>ChartsBMath.Physical(0.9, 0)</c>).</summary>
    public static readonly SpringSpec RevealSpring = SpringSpec.FromVisual(0.9, 0.0);

    /// <summary>Floating tooltip follow spring (<c>ArcMotionPresets.Snappy</c>).</summary>
    public static readonly SpringSpec TooltipFollowSpring = ArcMotionPresets.Snappy;

    /// <summary>Dimming &amp; tooltip fade duration in seconds (<c>ArcMotionPresets.Fast = 160ms</c>).</summary>
    public const double FastTweenSeconds = 0.16;

    /// <summary>CSS <c>color-mix(in oklab, color percent%, surface)</c> matching <c>ChartsBMath.MixIn</c>.</summary>
    public static Color MixIn(Color color, double share, Color surface)
        => Oklch.MixOklab(surface, color, Math.Clamp(share, 0.0, 1.0));

    /// <summary>
    /// Computes the stepped OKLab shade share for <paramref name="value"/> across
    /// [<paramref name="colorLo"/>, <paramref name="colorHi"/>] in <see cref="ColorSteps"/> discrete levels
    /// (14%, 25%, 36%, 47%, 58%), or <see cref="DefaultShadeShare"/> (34%) when uncolored.
    /// </summary>
    public static double ShadeOf(double? value, bool isColored, double colorLo, double colorHi)
    {
        if (!isColored || value is not { } v || !double.IsFinite(v))
        {
            return DefaultShadeShare;
        }
        double span = colorHi - colorLo;
        double t = Math.Clamp((v - colorLo) / (Math.Abs(span) < 1e-12 ? 1.0 : span), 0.0, 1.0);
        return (14.0 + Math.Round(t * (ColorSteps - 1)) / (ColorSteps - 1) * 44.0) / 100.0;
    }

    /// <summary>Returns the exact mix share for swatch index <paramref name="stepIndex"/> in <c>0..ColorSteps-1</c>.</summary>
    public static double StepShare(int stepIndex)
    {
        int clamped = Math.Clamp(stepIndex, 0, ColorSteps - 1);
        return (14.0 + (double)clamped / (ColorSteps - 1) * 44.0) / 100.0;
    }

    /// <summary>
    /// Picks a high-contrast text foreground over <paramref name="fill"/>: preserves <c>tokens.Foreground</c>
    /// for all standard Arc OKLab-tinted tiles, and automatically switches to <c>tokens.Surface</c> (or light/dark ink)
    /// when a custom dark/saturated tile override would fall below WCAG AA legibility.
    /// </summary>
    public static Color AutoContrastForeground(Color fill, ArcDesignTokens tokens)
    {
        double fgContrast = Oklch.Contrast(fill, tokens.Foreground);
        if (fgContrast >= 4.2)
        {
            return tokens.Foreground;
        }
        double surfaceContrast = Oklch.Contrast(fill, tokens.Surface);
        if (surfaceContrast > fgContrast && surfaceContrast >= 4.2)
        {
            return tokens.Surface;
        }
        Color white = Color.White;
        Color ink = Color.FromRgb(17, 17, 19);
        double wc = Oklch.Contrast(fill, white);
        double ic = Oklch.Contrast(fill, ink);
        return wc >= ic ? (wc > fgContrast ? white : tokens.Foreground) : (ic > fgContrast ? ink : tokens.Foreground);
    }

    /// <summary>Default en-US grouped formatting with at most one fractional digit (<c>ChartsBMath.Grouped</c>).</summary>
    public static string Grouped(double value)
        => double.IsFinite(value) ? value.ToString("#,0.#", EnUs) : "0";

    /// <summary>Percentage formatter matching <c>ChartsBMath.Percent</c> (e.g. <c>48.4%</c>).</summary>
    public static string Percent(double fraction, int maxDigits = 1)
    {
        if (!double.IsFinite(fraction)) return "0%";
        string fmt = maxDigits > 0 ? "#,0." + new string('#', maxDigits) : "#,0";
        return (fraction * 100.0).ToString(fmt, EnUs) + "%";
    }

    /// <summary>
    /// Computes the affine map that carries <paramref name="from"/> onto <paramref name="to"/> and applies it
    /// to <paramref name="r"/> — powering TKCode.Arc's single-spring drill-down zoom and sibling fly-out.
    /// </summary>
    public static Rect Carry(Rect r, Rect from, Rect to)
    {
        double fw = Math.Abs(from.Width) < 1e-6 ? 1.0 : from.Width;
        double fh = Math.Abs(from.Height) < 1e-6 ? 1.0 : from.Height;
        double sx = to.Width / fw;
        double sy = to.Height / fh;
        return new Rect(
            (float)(to.Left + (r.Left - from.Left) * sx),
            (float)(to.Top + (r.Top - from.Top) * sy),
            (float)Math.Max(0.0, r.Width * sx),
            (float)Math.Max(0.0, r.Height * sy));
    }

    /// <summary>Linearly interpolates two rectangles at <paramref name="t"/> (supporting slight spring overshoot safely).</summary>
    public static Rect Mix(Rect a, Rect b, double t)
    {
        double x = a.Left + (b.Left - a.Left) * t;
        double y = a.Top + (b.Top - a.Top) * t;
        double w = a.Width + (b.Width - a.Width) * t;
        double h = a.Height + (b.Height - a.Height) * t;
        return new Rect((float)x, (float)y, (float)Math.Max(0.0, w), (float)Math.Max(0.0, h));
    }

    /// <summary>Linearly interpolates two scalars.</summary>
    public static double Mix(double a, double b, double t) => a + (b - a) * t;

    /// <summary>
    /// Computes the largest-first wave progress for initial mount reveal matching <c>TreemapStage.OnProgress</c>:
    /// largest tiles start immediately while smaller tiles trail by up to 0.3 of the normalized spring timeline.
    /// </summary>
    public static double FirstRevealLocalProgress(double t, Rect goal, double stageArea)
    {
        double denom = stageArea <= 1e-6 ? 1.0 : stageArea;
        double tileArea = Math.Max(0.0, (double)goal.Width * goal.Height);
        double delay = Math.Min(0.3, (1.0 - tileArea / denom) * 0.3);
        return Math.Clamp((t - delay) / 0.7, 0.0, 1.0);
    }

    /// <summary>
    /// Directional keyboard tile picker matching <c>TreemapStage.OnKeyDown</c>:
    /// projects candidate tile centers onto <paramref name="dx"/>, <paramref name="dy"/> and minimizes
    /// <c>along + across * 1.5</c> for strictly forward candidates (<c>along &gt; 1</c>).
    /// </summary>
    public static string? FindNearestInDirection(
        IReadOnlyDictionary<string, Rect> layout,
        IReadOnlyList<TreemapFlatNode> candidates,
        string currentId,
        double dx,
        double dy)
    {
        if (!layout.TryGetValue(currentId, out var originRect))
        {
            return candidates.Count > 0 ? candidates[0].Id : null;
        }
        double ox = originRect.Left + originRect.Width * 0.5;
        double oy = originRect.Top + originRect.Height * 0.5;

        string? best = null;
        double bestScore = double.PositiveInfinity;

        for (int i = 0; i < candidates.Count; i++)
        {
            var node = candidates[i];
            if (string.Equals(node.Id, currentId, StringComparison.Ordinal) || !layout.TryGetValue(node.Id, out var r))
            {
                continue;
            }
            double vx = (r.Left + r.Width * 0.5) - ox;
            double vy = (r.Top + r.Height * 0.5) - oy;
            double along = vx * dx + vy * dy;
            double across = Math.Abs(vx * dy - vy * dx);
            if (along <= 1.0)
            {
                continue;
            }
            double score = along + across * 1.5;
            if (score < bestScore)
            {
                bestScore = score;
                best = node.Id;
            }
        }
        return best;
    }

    /// <summary>Standard CSS ease-out cubic-bezier(0.2, 0, 0, 1) approximation matching ArcEasings.Standard.</summary>
    public static double EaseStandard(double t)
    {
        t = Math.Clamp(t, 0.0, 1.0);
        // Smooth ease-out curve very close to cubic-bezier(0.2, 0, 0, 1)
        double inv = 1.0 - t;
        return 1.0 - inv * inv * inv;
    }

    /// <summary>Allocation-free analytical scalar spring driven by <see cref="SpringSolver"/>.</summary>
    internal struct ScalarSpring
    {
        private double _value;
        private double _target;
        private double _startOffset;
        private double _startVelocity;
        private double _elapsed;
        private SpringSpec _spec;
        private bool _animating;

        public ScalarSpring(double initial)
        {
            _value = initial;
            _target = initial;
            _spec = ZoomSpring;
        }

        public readonly double Value => _value;
        public readonly double Target => _target;
        public readonly bool IsAnimating => _animating;

        public void Jump(double value)
        {
            _value = value;
            _target = value;
            _startOffset = 0.0;
            _startVelocity = 0.0;
            _elapsed = 0.0;
            _animating = false;
        }

        public void AnimateTo(double target, SpringSpec spec, bool allowMotion)
        {
            if (!allowMotion)
            {
                Jump(target);
                return;
            }
            double curVel = 0.0;
            if (_animating)
            {
                var (x, v) = SpringSolver.Evaluate(_spec, _startOffset, _startVelocity, _elapsed);
                _value = _target + x;
                curVel = v;
            }
            _target = target;
            _startOffset = _value - target;
            _startVelocity = curVel;
            _elapsed = 0.0;
            _spec = spec;
            _animating = Math.Abs(_startOffset) > 1e-4 || Math.Abs(_startVelocity) > 1e-3;
            if (!_animating)
            {
                _value = target;
            }
        }

        public bool Advance(double dt)
        {
            if (!_animating) return false;
            _elapsed += dt;
            var (x, v) = SpringSolver.Evaluate(_spec, _startOffset, _startVelocity, _elapsed);
            _value = _target + x;
            if ((Math.Abs(x) < 0.0008 && Math.Abs(v) < 0.002) || _elapsed > 4.0)
            {
                _value = _target;
                _animating = false;
                return false;
            }
            return true;
        }
    }

    /// <summary>Allocation-free 2D point spring for smooth floating tooltip gliding.</summary>
    internal struct PointSpring
    {
        private ScalarSpring _x;
        private ScalarSpring _y;

        public PointSpring(Point initial)
        {
            _x = new ScalarSpring(initial.X);
            _y = new ScalarSpring(initial.Y);
        }

        public readonly Point Value => new((float)_x.Value, (float)_y.Value);
        public readonly Point Target => new((float)_x.Target, (float)_y.Target);
        public readonly bool IsAnimating => _x.IsAnimating || _y.IsAnimating;

        public void Jump(Point p)
        {
            _x.Jump(p.X);
            _y.Jump(p.Y);
        }

        public void AnimateTo(Point target, SpringSpec spec, bool allowMotion)
        {
            _x.AnimateTo(target.X, spec, allowMotion);
            _y.AnimateTo(target.Y, spec, allowMotion);
        }

        public bool Advance(double dt)
        {
            bool mx = _x.Advance(dt);
            bool my = _y.Advance(dt);
            return mx || my;
        }
    }

    /// <summary>Allocation-free eased scalar tween for hover dimming and tooltip fade.</summary>
    internal struct ScalarTween
    {
        private double _value;
        private double _from;
        private double _target;
        private double _elapsed;
        private double _duration;
        private bool _animating;

        public ScalarTween(double initial)
        {
            _value = initial;
            _from = initial;
            _target = initial;
            _duration = FastTweenSeconds;
        }

        public readonly double Value => _value;
        public readonly double Target => _target;
        public readonly bool IsAnimating => _animating;

        public void Jump(double value)
        {
            _value = value;
            _from = value;
            _target = value;
            _elapsed = 0.0;
            _animating = false;
        }

        public void AnimateTo(double target, double durationSec, bool allowMotion)
        {
            if (!allowMotion || durationSec <= 0.001)
            {
                Jump(target);
                return;
            }
            if (Math.Abs(_target - target) < 1e-5 && (_animating || Math.Abs(_value - target) < 1e-5))
            {
                return;
            }
            _from = _value;
            _target = target;
            _elapsed = 0.0;
            _duration = durationSec;
            _animating = Math.Abs(_target - _from) > 1e-5;
            if (!_animating)
            {
                _value = target;
            }
        }

        public bool Advance(double dt)
        {
            if (!_animating) return false;
            _elapsed += dt;
            double p = Math.Clamp(_elapsed / _duration, 0.0, 1.0);
            _value = _from + (_target - _from) * EaseStandard(p);
            if (p >= 1.0)
            {
                _value = _target;
                _animating = false;
                return false;
            }
            return true;
        }
    }
}
