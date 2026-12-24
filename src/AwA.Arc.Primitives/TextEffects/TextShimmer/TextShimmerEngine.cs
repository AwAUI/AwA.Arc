using System;
using System.Collections.Generic;
using System.Globalization;
using AwA.Arc.Motion;
using AwAUI;
using AwAUI.Css;
using AwAUI.Graphics;
using AwAUI.Graphics.Text;
using AwAUI.Text;

namespace AwA.Arc;

/// <summary>
/// Shared zero-allocation cubic-bezier easing &amp; quantized Gaussian blur cache for <see cref="TextShimmer"/>
/// and <see cref="TextReveal"/>, ported 1:1 from official <c>TKCode.Arc.Core/Motion/Springs.cs</c>
/// (<c>ArcEasings</c>) and <c>TKCode.Arc.Core/Primitives/ArcBlur.cs</c>.
/// </summary>
internal static class TextEffectMotionMath
{
    internal const double BlurStep = 0.25;
    internal const double MaxBlurRadius = 16.0;

    private static readonly Filter?[] s_blurCache = new Filter?[(int)(MaxBlurRadius / BlurStep) + 1];

    /// <summary>Arc <c>Enter</c> cubic-bezier (0.16, 1, 0.3, 1) — fast launch, long cushioned settle.</summary>
    internal static double EaseEnter(double t) => EvalCubicBezier(t, 0.16, 1.0, 0.30, 1.0);

    /// <summary>Arc <c>Standard</c> cubic-bezier (0.22, 1, 0.36, 1) — crisp deceleration.</summary>
    internal static double EaseStandard(double t) => EvalCubicBezier(t, 0.22, 1.0, 0.36, 1.0);

    /// <summary>Arc <c>Exit</c> cubic-bezier (0.7, 0, 0.84, 0) — accelerating exit.</summary>
    internal static double EaseExit(double t) => EvalCubicBezier(t, 0.70, 0.0, 0.84, 0.0);

    /// <summary>Linear pass-through easing.</summary>
    internal static double EaseLinear(double t) => Math.Clamp(t, 0.0, 1.0);

    /// <summary>
    /// Shared staggered track progress helper (1:1 with <c>TKCode.Arc.TextEffectsTiming.Track</c>).
    /// </summary>
    internal static double Track(double elapsed, double delay, double duration, Func<double, double> easing)
    {
        double p = (elapsed - delay) / Math.Max(duration, 1e-6);
        if (p <= 0.0)
        {
            return 0.0;
        }
        return p >= 1.0 ? 1.0 : easing(p);
    }

    /// <summary>
    /// Returns a cached Gaussian blur <see cref="Filter"/> quantized to 0.25px steps (0 allocations per frame),
    /// or null when <paramref name="radius"/> rounds to zero.
    /// </summary>
    internal static Filter? GetBlurFilter(double radius)
    {
        if (!(radius > 0.0))
        {
            return null;
        }

        int index = (int)Math.Round(Math.Min(radius, MaxBlurRadius) / BlurStep);
        if (index <= 0)
        {
            return null;
        }

        Filter? cached = s_blurCache[index];
        if (cached is null)
        {
            // Optically match Skia/Avalonia BlurEffect(radius): Gaussian sigma = radius * 0.5
            float sigma = (float)(index * BlurStep * 0.5);
            cached = new Filter(FilterOperation.Blur(sigma));
            s_blurCache[index] = cached;
        }
        return cached;
    }

    /// <summary>
    /// Evaluates a 1D CSS cubic-bezier(x1, y1, x2, y2) at normalized time <paramref name="x"/> ∈ [0, 1]
    /// using Newton-Raphson with binary-search fallback (zero heap allocations, &lt; 1e-7 error).
    /// </summary>
    internal static double EvalCubicBezier(double x, double x1, double y1, double x2, double y2)
    {
        if (x <= 0.0) return 0.0;
        if (x >= 1.0) return 1.0;

        double cx = 3.0 * x1;
        double bx = 3.0 * (x2 - x1) - cx;
        double ax = 1.0 - cx - bx;

        double cy = 3.0 * y1;
        double by = 3.0 * (y2 - y1) - cy;
        double ay = 1.0 - cy - by;

        // Newton-Raphson iterations
        double u = x;
        for (int i = 0; i < 6; i++)
        {
            double xEst = ((ax * u + bx) * u + cx) * u - x;
            if (Math.Abs(xEst) < 1e-7)
            {
                break;
            }
            double dx = (3.0 * ax * u + 2.0 * bx) * u + cx;
            if (Math.Abs(dx) < 1e-6)
            {
                break;
            }
            u -= xEst / dx;
        }

        // Binary-search fallback if Newton drifted outside [0, 1] or didn't converge
        if (u < 0.0 || u > 1.0 || Math.Abs(((ax * u + bx) * u + cx) * u - x) > 1e-6)
        {
            double lo = 0.0;
            double hi = 1.0;
            u = x;
            for (int i = 0; i < 16; i++)
            {
                double xEst = ((ax * u + bx) * u + cx) * u;
                if (Math.Abs(xEst - x) < 1e-7)
                {
                    break;
                }
                if (xEst < x) lo = u;
                else hi = u;
                u = 0.5 * (lo + hi);
            }
        }

        return ((ay * u + by) * u + cy) * u;
    }

    internal static Color WithAlphaScale(Color color, double factor)
    {
        float alpha = (float)Math.Clamp(color.A * Math.Clamp(factor, 0.0, 1.0), 0.0, 1.0);
        return color.WithAlpha(alpha);
    }

    internal static string FormatHex(Color color)
    {
        int r = Math.Clamp((int)MathF.Round(color.R * 255f), 0, 255);
        int g = Math.Clamp((int)MathF.Round(color.G * 255f), 0, 255);
        int b = Math.Clamp((int)MathF.Round(color.B * 255f), 0, 255);
        return string.Format(CultureInfo.InvariantCulture, "#{0:x2}{1:x2}{2:x2}", r, g, b);
    }

    internal static int PackRgb24(Color color)
    {
        int r = Math.Clamp((int)MathF.Round(color.R * 255f), 0, 255);
        int g = Math.Clamp((int)MathF.Round(color.G * 255f), 0, 255);
        int b = Math.Clamp((int)MathF.Round(color.B * 255f), 0, 255);
        return (r << 16) | (g << 8) | b;
    }

    internal static IReadOnlyList<string> ExtractFontFamilies(ComputedStyle? style, string[] fallback)
    {
        if (style is null)
        {
            return fallback;
        }
        var families = style.FontFamily.Families;
        if (families.Count == 0)
        {
            return fallback;
        }
        var names = new string[families.Count];
        for (int i = 0; i < families.Count; i++)
        {
            names[i] = families[i].Name;
        }
        return names;
    }

    internal static Color ResolveForeground(ComputedStyle? style, ArcDesignTokens tokens)
    {
        if (style is not null)
        {
            var resolved = style.ResolveColor(style.WebkitTextFillColor);
            if (resolved.A > 0)
            {
                return resolved;
            }
        }
        return tokens.Foreground;
    }
}

/// <summary>
/// High-performance zero-DOM-rebuild animation engine for <see cref="TextShimmer"/>,
/// ported 1:1 from official <c>TKCode.Arc/TextEffects/TextShimmer/TextShimmer.cs</c>
/// and <c>TextShimmerToken.cs</c>.
/// <para>
/// Implements the exact TKCode.Arc 1.8s sweep cycle with 0.12s opening beat, 0.32×duration rest pause,
/// 2.2em half-width 7-stop bell highlight band, angled linear-gradient sheen, smooth glide-off + 0.36s settle
/// on deactivation, pause/resume from exact sweep position, and blur-rise label swaps with
/// <see cref="ArcSpring.Morph"/> width morphing — with zero per-frame allocations.
/// </para>
/// </summary>
internal sealed class TextShimmerEngine
{
    internal const double MaxFrameDt = 0.05;

    /// <summary>Default half-width of the highlight band in em (1:1 TKCode.Arc <c>BandEm = 2.2</c>).</summary>
    internal const double DefaultBandEm = 2.2;

    /// <summary>Default OKLab base mix ratio into muted text (1:1 <c>TextShimmerToken.BaseMix = 0.12</c>).</summary>
    internal const double DefaultBaseMix = 0.12;

    /// <summary>Opening beat pause before the first sweep pass begins (1:1 TKCode.Arc <c>0.12s</c>).</summary>
    internal const double InitialBeatSeconds = 0.12;

    /// <summary>Inter-pass rest pause as a fraction of sweep duration (1:1 TKCode.Arc <c>0.32</c>).</summary>
    internal const double RestRatio = 0.32;

    /// <summary>Settle tween duration when deactivating under Full motion (1:1 TKCode.Arc <c>0.36s</c>).</summary>
    internal const double DeactivateSettleSeconds = 0.36;

    /// <summary>Maximum glide-off duration for an in-flight band when deactivating (1:1 TKCode.Arc <c>0.42s</c>).</summary>
    internal const double MaxGlideOffSeconds = 0.42;

    private const double PositionRestDelta = 0.05;
    private const double PositionRestVelocity = 0.5;
    private const double MaxSpringSeconds = 6.0;

    internal struct TweenTrack
    {
        public double Current;
        public double Target;

        private double _start;
        private double _duration;
        private double _elapsed;
        private Func<double, double>? _easing;
        private bool _running;

        public readonly bool IsRunning => _running;

        public void Jump(double value)
        {
            Current = value;
            Target = value;
            _start = value;
            _duration = 0.0;
            _elapsed = 0.0;
            _easing = null;
            _running = false;
        }

        public void Start(double target, double durationSeconds, Func<double, double> easing)
        {
            Target = target;
            if (durationSeconds <= 1e-6 || Math.Abs(Current - target) < 1e-6)
            {
                Jump(target);
                return;
            }
            _start = Current;
            _duration = durationSeconds;
            _elapsed = 0.0;
            _easing = easing;
            _running = true;
        }

        public void Stop()
        {
            _running = false;
        }

        public bool Step(double dt)
        {
            if (!_running)
            {
                return false;
            }
            _elapsed += dt;
            double t = _elapsed / _duration;
            if (t >= 1.0)
            {
                Jump(Target);
                return false;
            }
            double eased = _easing is not null ? _easing(t) : t;
            Current = _start + (Target - _start) * eased;
            return true;
        }
    }

    internal struct SpringWidthTrack
    {
        public double Current;
        public double Velocity;
        public double Target;

        private SpringSpec _spec;
        private double _x0;
        private double _v0;
        private double _elapsed;
        private bool _initialized;
        private bool _running;

        public readonly bool IsInitialized => _initialized;
        public readonly bool IsRunning => _running;

        public void Jump(double value)
        {
            Current = value;
            Target = value;
            Velocity = 0.0;
            _elapsed = 0.0;
            _initialized = true;
            _running = false;
        }

        public void Start(double target, in SpringSpec spec)
        {
            Target = target;
            if (!_initialized)
            {
                Jump(target);
                return;
            }
            double dx = Current - target;
            if (Math.Abs(dx) < PositionRestDelta && Math.Abs(Velocity) < PositionRestVelocity)
            {
                Jump(target);
                return;
            }
            _spec = spec;
            _x0 = dx;
            _v0 = Velocity;
            _elapsed = 0.0;
            _running = true;
        }

        public bool Step(double dt)
        {
            if (!_running)
            {
                return false;
            }
            _elapsed += dt;
            var (dx, v) = SpringSolver.Evaluate(_spec, _x0, _v0, _elapsed);
            Current = Target + dx;
            Velocity = v;
            if ((Math.Abs(dx) < PositionRestDelta && Math.Abs(v) < PositionRestVelocity) || _elapsed >= MaxSpringSeconds)
            {
                Jump(Target);
                return false;
            }
            return true;
        }
    }

    internal sealed class LabelEntry
    {
        public required string Text { get; init; }
        public TweenTrack Presence;
        public bool Leaving { get; set; }
        public bool Full { get; set; }
        public double StartOpacity { get; set; } = 1.0;
        public double StartOffset { get; set; }
        public TextLayout? Layout { get; set; }
    }

    private LabelEntry? _current;
    private readonly List<LabelEntry> _leaving = new(4);

    private double _sweep;
    private double _pause;
    private bool _started;
    private bool _isActive = true;
    private bool _isPaused;
    private double _sweepDurationSeconds = 1.8;
    private ArcMotionLevel _motionLevel = ArcMotionLevel.Full;
    private bool _hasInitialized;

    private TweenTrack _glide;
    private TweenTrack _settle;
    private SpringWidthTrack _width;

    internal LabelEntry? CurrentLabel => _current;
    internal IReadOnlyList<LabelEntry> LeavingLabels => _leaving;

    /// <summary>Sweep position: 0 left of the text, 1 right of it.</summary>
    internal double Sweep => _sweep;

    /// <summary>0 = shimmering base, 1 = solid foreground text.</summary>
    internal double Settle => _settle.Current;

    /// <summary>True when the continuous left-to-right light sweep loop is actively running.</summary>
    internal bool IsSweeping =>
        _isActive
        && !_isPaused
        && _motionLevel == ArcMotionLevel.Full
        && !_glide.IsRunning
        && _current is { Text.Length: > 0 };

    /// <summary>True while one-off motion runs (glide-off, settle, label swap, or width spring), as opposed to the endless sweep.</summary>
    internal bool IsTransitioning =>
        _glide.IsRunning
        || _settle.IsRunning
        || _width.IsRunning
        || (_current is { Presence.IsRunning: true })
        || _leaving.Count > 0;

    /// <summary>True when any motion (sweep, glide-off, settle, label swap, or width spring) requires ticking.</summary>
    internal bool IsMoving => IsSweeping || IsTransitioning;

    internal bool HasWidthSpring => _width.IsInitialized;
    internal double CurrentAnimatedWidth => _width.Current;
    internal double TargetAnimatedWidth => _width.Target;
    internal bool IsLabelEntering => _current is { Presence.IsRunning: true };

    /// <summary>
    /// Band center for sweep <paramref name="t"/> over a text <paramref name="width"/> wide
    /// (1:1 TKCode.Arc: <c>t·width + (2t − 1)·bandEm·em</c>).
    /// </summary>
    internal static double BandCenter(double t, double width, double em, double bandEm = DefaultBandEm)
        => t * width + (2.0 * t - 1.0) * bandEm * em;

    /// <summary>
    /// Piecewise-linear 7-stop bell falloff matching official TKCode.Arc gradient stops:
    /// <c>[-1,0] [-0.5,0.5] [-0.2,0.9] [0,1] [0.2,0.9] [0.5,0.5] [1,0]</c>.
    /// </summary>
    internal static double BellStrength(double normalizedOffset)
    {
        double a = Math.Abs(normalizedOffset);
        if (a >= 1.0) return 0.0;
        if (a <= 0.2) return 1.0 - (a / 0.2) * 0.1;         // [0..0.2]  -> [1.0..0.9]
        if (a <= 0.5) return 0.9 - ((a - 0.2) / 0.3) * 0.4; // [0.2..0.5] -> [0.9..0.5]
        return 0.5 * (1.0 - (a - 0.5) / 0.5);               // [0.5..1.0] -> [0.5..0.0]
    }

    internal void SyncState(
        string text,
        bool isActive,
        bool isPaused,
        double sweepDurationSeconds,
        ArcMotionLevel motionLevel,
        bool isMounted,
        double currentFontSize,
        out bool layoutChanged,
        out bool visualChanged)
    {
        layoutChanged = false;
        visualChanged = false;

        double clampedDuration = Math.Max(0.05, sweepDurationSeconds);
        bool durationChanged = Math.Abs(_sweepDurationSeconds - clampedDuration) > 1e-6;
        _sweepDurationSeconds = clampedDuration;

        if (!_hasInitialized)
        {
            _hasInitialized = true;
            _isActive = isActive;
            _isPaused = isPaused;
            _motionLevel = motionLevel;
            _current = new LabelEntry { Text = text };
            _current.Presence.Jump(1.0);
            _settle.Jump(isActive ? 0.0 : 1.0);
            _sweep = 0.0;
            _pause = isActive && !isPaused && motionLevel == ArcMotionLevel.Full ? InitialBeatSeconds : 0.0;
            _started = isActive && !isPaused && motionLevel == ArcMotionLevel.Full;
            layoutChanged = true;
            visualChanged = true;
            return;
        }

        bool motionChanged = _motionLevel != motionLevel;
        _motionLevel = motionLevel;

        if (motionChanged && motionLevel != ArcMotionLevel.Full)
        {
            _sweep = 0.0;
            _pause = 0.0;
            _started = false;
            _glide.Stop();
            if (motionLevel == ArcMotionLevel.Off)
            {
                _settle.Jump(isActive ? 0.0 : 1.0);
                _leaving.Clear();
                if (_current is not null)
                {
                    _current.Presence.Jump(1.0);
                }
                if (_width.IsRunning)
                {
                    _width.Jump(_width.Target);
                    layoutChanged = true;
                }
            }
            visualChanged = true;
        }
        else if (motionChanged && motionLevel == ArcMotionLevel.Full && isActive && !isPaused)
        {
            _pause = _sweep > 0.0 ? 0.0 : InitialBeatSeconds;
            _started = true;
            visualChanged = true;
        }

        if (_current is null || !string.Equals(_current.Text, text, StringComparison.Ordinal))
        {
            SwapLabel(text, motionLevel, isMounted, currentFontSize);
            layoutChanged = true;
            visualChanged = true;
        }

        if (_isActive != isActive)
        {
            _isActive = isActive;
            OnActiveChanged(motionLevel, isMounted);
            visualChanged = true;
        }

        if (_isPaused != isPaused)
        {
            _isPaused = isPaused;
            if (!isPaused && _isActive && _motionLevel == ArcMotionLevel.Full)
            {
                // Resumes from the exact frozen _sweep position without jumping
                _pause = _sweep > 0.0 ? 0.0 : InitialBeatSeconds;
                _started = true;
                visualChanged = true;
            }
        }

        if (durationChanged)
        {
            visualChanged = true;
        }
    }

    internal void SyncMeasuredWidth(double targetWidth, bool isMounted)
    {
        if (!_width.IsInitialized)
        {
            _width.Jump(targetWidth);
            return;
        }

        if (Math.Abs(_width.Target - targetWidth) > 0.5)
        {
            if (isMounted && _motionLevel == ArcMotionLevel.Full && IsLabelEntering)
            {
                _width.Start(targetWidth, ArcMotionPresets.Morph);
            }
            else
            {
                _width.Jump(targetWidth);
            }
        }
    }

    internal void InvalidateLayouts()
    {
        if (_current is not null)
        {
            _current.Layout = null;
        }
        for (int i = 0; i < _leaving.Count; i++)
        {
            _leaving[i].Layout = null;
        }
    }

    internal bool Step(double dt, out bool layoutChanged)
    {
        layoutChanged = false;

        if (_width.Step(dt))
        {
            layoutChanged = true;
        }
        else if (_width.IsInitialized && Math.Abs(_width.Current - _width.Target) <= PositionRestDelta && _width.Velocity == 0.0)
        {
            // Width may have snapped to target on this frame
        }

        bool prevWidthRunning = _width.IsRunning;

        if (_current is not null && _current.Presence.IsRunning)
        {
            _current.Presence.Step(dt);
        }

        for (int i = _leaving.Count - 1; i >= 0; i--)
        {
            var entry = _leaving[i];
            if (!entry.Presence.Step(dt))
            {
                _leaving.RemoveAt(i);
            }
        }

        if (_settle.IsRunning)
        {
            _settle.Step(dt);
        }

        if (_glide.IsRunning)
        {
            bool stillGliding = _glide.Step(dt);
            _sweep = _glide.Current;
            if (!stillGliding && !_isActive)
            {
                _sweep = 1.0;
            }
        }
        else if (IsSweeping)
        {
            StepSweep(dt);
        }

        if (prevWidthRunning && !_width.IsRunning)
        {
            layoutChanged = true;
        }

        return IsMoving;
    }

    private void StepSweep(double dt)
    {
        if (!_started)
        {
            _pause = _sweep > 0.0 ? 0.0 : InitialBeatSeconds;
            _started = true;
        }

        double duration = Math.Max(_sweepDurationSeconds, 0.05);
        if (_pause > 0.0)
        {
            _pause -= dt;
            if (_pause > 0.0)
            {
                return;
            }
            dt = -_pause;
            _pause = 0.0;
            if (_sweep >= 1.0)
            {
                _sweep = 0.0;
            }
        }

        _sweep = Math.Min(1.0, _sweep + dt / duration);
        if (_sweep >= 1.0)
        {
            // Rest between passes with the band off to the right, then restart from the left.
            _pause = duration * RestRatio;
        }
    }

    private void OnActiveChanged(ArcMotionLevel level, bool isMounted)
    {
        if (!isMounted || level == ArcMotionLevel.Off)
        {
            _glide.Stop();
            _settle.Jump(_isActive ? 0.0 : 1.0);
            if (!_isActive)
            {
                _sweep = 0.0;
                _pause = 0.0;
                _started = false;
            }
            return;
        }

        bool full = level == ArcMotionLevel.Full;
        if (_isActive)
        {
            _glide.Stop();
            if (full)
            {
                _settle.Start(0.0, ArcMotionPresets.Standard.TotalSeconds, TextEffectMotionMath.EaseStandard);
                if (_sweep >= 1.0)
                {
                    _sweep = 0.0;
                }
                _started = false;
                if (!_isPaused)
                {
                    _pause = _sweep > 0.0 ? 0.0 : InitialBeatSeconds;
                    _started = true;
                }
            }
            else
            {
                _settle.Jump(0.0);
                _sweep = 0.0;
            }
            return;
        }

        // Deactivating: stop main loop; if a band is mid-flight, glide it smoothly off the right edge.
        double t = _sweep;
        if (full && t > 0.0 && t < 1.0 && _pause <= 0.0)
        {
            _glide.Jump(t);
            double seconds = Math.Min(MaxGlideOffSeconds, _sweepDurationSeconds * (1.0 - t) * 0.5);
            _glide.Start(1.0, seconds, TextEffectMotionMath.EaseEnter);
        }
        else if (!full)
        {
            _sweep = 0.0;
        }

        _settle.Start(
            1.0,
            full ? DeactivateSettleSeconds : ArcMotionPresets.Instant.TotalSeconds,
            TextEffectMotionMath.EaseStandard);
    }

    private void SwapLabel(string text, ArcMotionLevel level, bool isMounted, double fontSize)
    {
        if (_current is null || !isMounted || level == ArcMotionLevel.Off)
        {
            _leaving.Clear();
            _current = new LabelEntry { Text = text };
            _current.Presence.Jump(1.0);
            return;
        }

        bool full = level == ArcMotionLevel.Full;
        var outgoing = _current;
        double p = Math.Clamp(outgoing.Presence.Current, 0.0, 1.0);
        outgoing.Leaving = true;
        outgoing.StartOpacity = p;
        outgoing.StartOffset = outgoing.Full ? 0.30 * fontSize * (1.0 - p) : 0.0;
        outgoing.Full = full;
        outgoing.Presence.Jump(0.0);
        outgoing.Presence.Start(
            1.0,
            full ? ArcMotionPresets.Fast.TotalSeconds : ArcMotionPresets.Instant.TotalSeconds,
            full ? TextEffectMotionMath.EaseStandard : TextEffectMotionMath.EaseLinear);
        _leaving.Add(outgoing);

        _current = new LabelEntry { Text = text, Full = full };
        _current.Presence.Jump(0.0);
        _current.Presence.Start(
            1.0,
            full ? ArcMotionPresets.Standard.TotalSeconds : ArcMotionPresets.Instant.TotalSeconds,
            full ? TextEffectMotionMath.EaseEnter : TextEffectMotionMath.EaseLinear);
    }
}

/// <summary>
/// Retained <see cref="DrawingSurface"/> renderer for <see cref="TextShimmer"/>.
/// Caches <see cref="TextLayout"/> per label and draws the angled 7-stop bell highlight band
/// in a single GPU/raster text pass with zero per-frame layout allocations.
/// </summary>
internal sealed class TextShimmerRenderer
{
    private static readonly string[] s_defaultFonts = ["Inter", "SF Pro Text", "Segoe UI", "system-ui", "sans-serif"];

    private TextEngine? _lastTextEngine;
    private object? _lastFontGroup;
    private float _lastFontSize = -1f;
    private int _lastFontWeight = -1;
    private float _lastLetterSpacing = float.NaN;
    private ParagraphStyle? _cachedParaStyle;
    private float _lineHeight = 20f;
    private float _baseline = 16f;
    private float _measuredTextWidth;

    // Pre-allocated 7-stop buffer reused every frame (zero heap allocation for stop array)
    private readonly GradientStop[] _stopsBuffer = new GradientStop[7];

    internal float FontSize => _lastFontSize > 0f ? _lastFontSize : 14f;
    internal float Baseline => _baseline;
    internal float MeasuredTextWidth => _measuredTextWidth;

    internal Size Measure(
        TextEngine textEngine,
        ComputedStyle? style,
        ArcDesignTokens tokens,
        TextShimmerEngine engine,
        bool isMounted,
        float availableWidth)
    {
        EnsureTextStyle(textEngine, style, tokens, engine);

        var current = engine.CurrentLabel;
        if (current is null)
        {
            _measuredTextWidth = 0f;
            return new Size(0f, MathF.Ceiling(_lineHeight));
        }

        var layout = EnsureLabelLayout(textEngine, current);
        _measuredTextWidth = layout.Width;
        engine.SyncMeasuredWidth(layout.Width, isMounted);

        float width = MathF.Max(0f, (float)engine.CurrentAnimatedWidth);
        if (float.IsFinite(availableWidth) && availableWidth > 0f)
        {
            width = MathF.Min(MathF.Ceiling(width), availableWidth);
        }
        else
        {
            width = MathF.Ceiling(width);
        }

        float height = MathF.Max(_lineHeight, layout.Height);
        return new Size(MathF.Max(1f, width), MathF.Max(1f, MathF.Ceiling(height)));
    }

    internal void Paint(
        DrawingContext dc,
        Rect contentBox,
        TextEngine textEngine,
        ComputedStyle? style,
        ArcDesignTokens tokens,
        TextShimmerEngine engine,
        Color? customBaseColor,
        Color? customHighlightColor,
        double baseMix,
        double bandSpreadEm,
        double bandAngleDeg,
        double highlightIntensity)
    {
        EnsureTextStyle(textEngine, style, tokens, engine);

        Color highlightColor = customHighlightColor ?? TextEffectMotionMath.ResolveForeground(style, tokens);
        Color baseColor = customBaseColor ?? Oklch.MixOklab(tokens.TextMuted, highlightColor, Math.Clamp(baseMix, 0.0, 1.0));

        float em = FontSize;
        float originX = contentBox.X;
        float originY = contentBox.Y + MathF.Max(0f, (contentBox.Height - _lineHeight) * 0.5f);

        var leaving = engine.LeavingLabels;
        for (int i = 0; i < leaving.Count; i++)
        {
            var label = leaving[i];
            var layout = EnsureLabelLayout(textEngine, label);
            double q = Math.Clamp(label.Presence.Current, 0.0, 1.0);
            double opacity = label.StartOpacity * (1.0 - q);
            double dy = label.Full ? label.StartOffset + (-0.24 * em - label.StartOffset) * q : 0.0;
            double blur = label.Full ? 2.0 * q : 0.0;
            DrawLabel(dc, layout, originX, originY + (float)dy, opacity, blur, baseColor, highlightColor, engine, bandSpreadEm, bandAngleDeg, highlightIntensity);
        }

        if (engine.CurrentLabel is { } current)
        {
            var layout = EnsureLabelLayout(textEngine, current);
            double p = Math.Clamp(current.Presence.Current, 0.0, 1.0);
            double dy = current.Full ? 0.30 * em * (1.0 - p) : 0.0;
            double blur = current.Full ? 4.0 * (1.0 - p) : 0.0;
            DrawLabel(dc, layout, originX, originY + (float)dy, p, blur, baseColor, highlightColor, engine, bandSpreadEm, bandAngleDeg, highlightIntensity);
        }
    }

    /// <summary>
    /// Computes the leading character's current shimmer color for accessible DOM attribute parity.
    /// </summary>
    internal Color ComputeLeadingSampleColor(
        ArcDesignTokens tokens,
        TextShimmerEngine engine,
        Color? customBaseColor,
        Color? customHighlightColor,
        double baseMix,
        double bandSpreadEm,
        double highlightIntensity)
    {
        Color highlightColor = customHighlightColor ?? tokens.Foreground;
        Color baseColor = customBaseColor ?? Oklch.MixOklab(tokens.TextMuted, highlightColor, Math.Clamp(baseMix, 0.0, 1.0));
        double settle = Math.Clamp(engine.Settle, 0.0, 1.0);
        Color settledBase = settle <= 0.001 ? baseColor : settle >= 0.999 ? highlightColor : Color.Lerp(baseColor, highlightColor, (float)settle);

        double t = engine.Sweep;
        if (settle >= 0.999 || t <= 0.0 || t >= 1.0)
        {
            return settledBase;
        }

        double em = FontSize;
        double textLen = engine.CurrentLabel?.Text.Length ?? 0;
        double width = _measuredTextWidth > 0.5f ? _measuredTextWidth : Math.Max(em, textLen * em * 0.56);
        double bandEm = Math.Max(0.25, bandSpreadEm);
        double halfBand = bandEm * em;
        double center = TextShimmerEngine.BandCenter(t, width, em, bandEm);
        double sampleX = Math.Min(width * 0.15, 0.35 * em);
        double strength = TextShimmerEngine.BellStrength((sampleX - center) / halfBand)
            * (1.0 - settle)
            * Math.Clamp(highlightIntensity, 0.0, 1.0);

        return strength > 0.001 ? Color.Lerp(settledBase, highlightColor, (float)strength) : settledBase;
    }

    private void DrawLabel(
        DrawingContext dc,
        TextLayout layout,
        float x,
        float y,
        double opacity,
        double blurRadius,
        Color baseColor,
        Color highlightColor,
        TextShimmerEngine engine,
        double bandSpreadEm,
        double bandAngleDeg,
        double highlightIntensity)
    {
        if (opacity <= 0.001)
        {
            return;
        }

        Filter? blur = TextEffectMotionMath.GetBlurFilter(blurRadius);
        bool needsLayer = opacity < 0.999 || blur is not null;

        if (needsLayer)
        {
            var bounds = new Rect(x - 4f, y - 4f, layout.Width + 8f, MathF.Max(_lineHeight, layout.Height) + 8f);
            dc.PushLayer(new LayerOptions((float)opacity, BlendMode.SrcOver, bounds, blur));
        }

        DrawShimmerText(dc, layout, x, y, baseColor, highlightColor, engine, bandSpreadEm, bandAngleDeg, highlightIntensity);

        if (needsLayer)
        {
            dc.PopLayer();
        }
    }

    private void DrawShimmerText(
        DrawingContext dc,
        TextLayout layout,
        float x,
        float y,
        Color baseColor,
        Color highlightColor,
        TextShimmerEngine engine,
        double bandSpreadEm,
        double bandAngleDeg,
        double highlightIntensity)
    {
        var origin = new Point(x, y);
        double settle = Math.Clamp(engine.Settle, 0.0, 1.0);
        if (settle >= 0.999)
        {
            layout.Paint(dc, origin, new Paint(highlightColor));
            return;
        }

        Color settledBase = settle > 0.001
            ? Color.Lerp(baseColor, highlightColor, (float)settle)
            : baseColor;

        double t = engine.Sweep;
        double intensity = Math.Clamp(highlightIntensity, 0.0, 1.0);
        if (t <= 0.0 || t >= 1.0 || intensity <= 0.001)
        {
            layout.Paint(dc, origin, new Paint(settledBase));
            return;
        }

        double em = FontSize;
        double bandEm = Math.Max(0.25, bandSpreadEm);
        double halfBand = bandEm * em;
        double width = Math.Max(1.0, layout.Width);
        double height = Math.Max(1.0, layout.Height);
        double center = x + TextShimmerEngine.BandCenter(t, width, em, bandEm);
        double midY = y + height * 0.5;

        // Angled linear-gradient normal: at 0 deg it's horizontal; at 15 deg the highlight bar slants cleanly.
        double rad = Math.Clamp(bandAngleDeg, -60.0, 60.0) * (Math.PI / 180.0);
        float dx = (float)(halfBand * Math.Cos(rad));
        float dy = (float)(halfBand * Math.Sin(rad));

        // 1:1 TKCode.Arc 7-stop bell falloff: [-1,0] [-0.5,0.5] [-0.2,0.9] [0,1] [0.2,0.9] [0.5,0.5] [1,0]
        double effectivePeak = (1.0 - settle) * intensity;
        Color c50 = Color.Lerp(settledBase, highlightColor, (float)(0.50 * effectivePeak));
        Color c90 = Color.Lerp(settledBase, highlightColor, (float)(0.90 * effectivePeak));
        Color c100 = Color.Lerp(settledBase, highlightColor, (float)effectivePeak);

        _stopsBuffer[0] = new GradientStop(0.00f, settledBase);
        _stopsBuffer[1] = new GradientStop(0.25f, c50);
        _stopsBuffer[2] = new GradientStop(0.40f, c90);
        _stopsBuffer[3] = new GradientStop(0.50f, c100);
        _stopsBuffer[4] = new GradientStop(0.60f, c90);
        _stopsBuffer[5] = new GradientStop(0.75f, c50);
        _stopsBuffer[6] = new GradientStop(1.00f, settledBase);

        var brush = new LinearGradientBrush(
            new Point((float)center - dx, (float)midY - dy),
            new Point((float)center + dx, (float)midY + dy),
            _stopsBuffer.AsSpan(),
            SpreadMode.Pad);

        layout.Paint(dc, origin, new Paint(brush));
    }

    private void EnsureTextStyle(TextEngine engine, ComputedStyle? style, ArcDesignTokens tokens, TextShimmerEngine shimmerEngine)
    {
        float fontSize = style is not null && float.IsFinite(style.FontSize) && style.FontSize > 0.5f
            ? style.FontSize
            : (float)tokens.TypeSM;

        int fontWeightVal = style is not null && float.IsFinite(style.FontWeight) && style.FontWeight > 0f
            ? (int)Math.Round(Math.Clamp(style.FontWeight, 1f, 1000f))
            : 500;

        float letterSpacing = style is not null && float.IsFinite(style.LetterSpacing)
            ? style.LetterSpacing
            : 0f;

        object? fontGroup = style?.FontGroup;

        if (ReferenceEquals(_lastTextEngine, engine)
            && ReferenceEquals(_lastFontGroup, fontGroup)
            && MathF.Abs(_lastFontSize - fontSize) <= 0.05f
            && _lastFontWeight == fontWeightVal
            && MathF.Abs(_lastLetterSpacing - letterSpacing) <= 0.01f
            && _cachedParaStyle is not null)
        {
            return;
        }

        _lastTextEngine = engine;
        _lastFontGroup = fontGroup;
        _lastFontSize = fontSize;
        _lastFontWeight = fontWeightVal;
        _lastLetterSpacing = letterSpacing;

        var families = TextEffectMotionMath.ExtractFontFamilies(style, s_defaultFonts);
        var textStyle = new TextStyle
        {
            FontFamilies = families,
            FontSize = fontSize,
            FontWeight = new FontWeight(fontWeightVal),
            Color = Color.Black,
            LetterSpacing = letterSpacing,
        };
        _cachedParaStyle = new ParagraphStyle { TextStyle = textStyle, MaxLines = 1 };

        var probe = engine.CreateLayout("Hg", _cachedParaStyle, float.PositiveInfinity);
        _lineHeight = MathF.Max(fontSize * 1.25f, probe.Height);
        _baseline = float.IsFinite(probe.FirstBaseline) && probe.FirstBaseline > 0f
            ? probe.FirstBaseline
            : _lineHeight * 0.8f;

        shimmerEngine.InvalidateLayouts();
    }

    private TextLayout EnsureLabelLayout(TextEngine engine, TextShimmerEngine.LabelEntry label)
    {
        if (label.Layout is not null)
        {
            return label.Layout;
        }

        string content = string.IsNullOrEmpty(label.Text) ? " " : label.Text;
        var layout = engine.CreateLayout(content, _cachedParaStyle!, float.PositiveInfinity);
        label.Layout = layout;
        return layout;
    }
}
