using System;
using System.Collections.Generic;
using System.Globalization;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.UI;

namespace AwA.Arc.Special;

/// <summary>
/// Shared animation &amp; rendering engine for the 3-bar audio level indicator matching official Arc
/// <c>NowPlayingLevels</c> 1:1: 3 × 14 bars 2 px apart with radius 1, swinging between 25% and 100%
/// (ease-in-out alternating) at periods 900 / 640 / 1100 ms and phase offsets 0 / 300 / 500 ms while playing,
/// settling over 240 ms (Standard curve) to [0.30, 0.60, 0.42] at 55% opacity when paused, or [0.70, 1.00, 0.70]
/// when playing under Reduced motion.
/// </summary>
internal sealed class NowPlayingLevelsModel
{
    public const double BarWidth = 3.0;
    public const double BarHeight = 14.0;
    public const double BarGap = 2.0;
    public const double BarRadius = 1.0;
    public const double RestOpacity = 0.55;
    public const double MinScale = 0.25;

    /// <summary>Resting bar heights (fractions of bar height).</summary>
    public static readonly double[] RestScales = [0.3, 0.6, 0.42];

    /// <summary>Still bar heights while playing under reduced motion.</summary>
    public static readonly double[] ReducedScales = [0.7, 1.0, 0.7];

    /// <summary>One sweep (25% to 100% or back), in seconds.</summary>
    public static readonly double[] Periods = [0.9, 0.64, 1.1];

    /// <summary>Initial phase offsets in seconds (CSS negative delays).</summary>
    public static readonly double[] Phases = [0.0, 0.3, 0.5];

    private readonly double[] _scales = [0.3, 0.6, 0.42];
    private readonly double[] _from = [0.3, 0.6, 0.42];
    private double[] _target = RestScales;

    private double _time;
    private double _opacity = RestOpacity;
    private double _opacityFrom = RestOpacity;
    private double _opacityTarget = RestOpacity;
    private double _opacityElapsed = NowPlayingMotion.EnterSec;

    private double _settleElapsed = NowPlayingMotion.EnterSec;
    private bool _settling;
    private bool _dancing;
    private bool _playing;
    private ArcMotionLevel _level = ArcMotionLevel.Full;
    private bool _initialized;

    public IReadOnlyList<double> Scales => _scales;

    public double DrawOpacity => _opacity;

    public bool IsDancing => _dancing;

    public bool NeedsFrame => _dancing || _settling || _opacityElapsed < NowPlayingMotion.EnterSec;

    /// <summary>Exact height of bar <paramref name="index"/> (0..2) at <paramref name="seconds"/>: 0.25..1.0.</summary>
    public static double DanceScale(int index, double seconds)
    {
        double period = Periods[index];
        double u = (seconds + Phases[index]) / period;
        double cycle = Math.Floor(u);
        double f = u - cycle;
        if (((long)cycle & 1) == 1)
        {
            f = 1.0 - f;
        }
        return MinScale + (1.0 - MinScale) * NowPlayingMotion.EaseInOut(f);
    }

    public void Sync(bool playing, ArcMotionLevel level, bool animate)
    {
        if (_initialized && _playing == playing && _level == level)
        {
            return;
        }
        bool wasInit = _initialized;
        _initialized = true;
        _playing = playing;
        _level = level;

        bool doAnimate = animate && wasInit && level != ArcMotionLevel.Off;
        double opTarget = playing ? 1.0 : RestOpacity;
        if (doAnimate)
        {
            _opacityFrom = _opacity;
            _opacityTarget = opTarget;
            _opacityElapsed = 0.0;
        }
        else
        {
            _opacity = opTarget;
            _opacityFrom = opTarget;
            _opacityTarget = opTarget;
            _opacityElapsed = NowPlayingMotion.EnterSec;
        }

        if (playing && level == ArcMotionLevel.Full)
        {
            _settling = false;
            _dancing = true;
            for (int i = 0; i < 3; i++)
            {
                _scales[i] = DanceScale(i, _time);
            }
            return;
        }

        _dancing = false;
        double[] target = playing ? ReducedScales : RestScales;
        if (doAnimate)
        {
            Array.Copy(_scales, _from, 3);
            _target = target;
            _settleElapsed = 0.0;
            _settling = true;
        }
        else
        {
            _settling = false;
            Array.Copy(target, _scales, 3);
        }
    }

    public bool Step(double dt)
    {
        if (dt <= 0.0)
        {
            return NeedsFrame;
        }

        if (_opacityElapsed < NowPlayingMotion.EnterSec)
        {
            _opacityElapsed = Math.Min(NowPlayingMotion.EnterSec, _opacityElapsed + dt);
            double k = NowPlayingMotion.StandardEase(_opacityElapsed / NowPlayingMotion.EnterSec);
            _opacity = _opacityFrom + (_opacityTarget - _opacityFrom) * k;
        }

        if (_dancing)
        {
            _time += dt;
            for (int i = 0; i < 3; i++)
            {
                _scales[i] = DanceScale(i, _time);
            }
        }
        else if (_settling)
        {
            _settleElapsed = Math.Min(NowPlayingMotion.EnterSec, _settleElapsed + dt);
            double k = NowPlayingMotion.StandardEase(_settleElapsed / NowPlayingMotion.EnterSec);
            for (int i = 0; i < 3; i++)
            {
                _scales[i] = _from[i] + (_target[i] - _from[i]) * k;
            }
            if (_settleElapsed >= NowPlayingMotion.EnterSec)
            {
                _settling = false;
            }
        }

        return NeedsFrame;
    }

    public void Draw(DrawingContext dc, Rect rect, Color foreground)
    {
        float w = (float)BarWidth;
        float gap = (float)BarGap;
        float h = (float)BarHeight;
        float radius = (float)BarRadius;
        float top = rect.Top + MathF.Max(0f, rect.Height - h);
        Color barCol = ArcSpecialParts.WithAlpha(foreground, foreground.A * (float)Math.Clamp(_opacity, 0.0, 1.0));

        for (int i = 0; i < 3; i++)
        {
            float barH = (float)(h * _scales[i]);
            float r = MathF.Min(radius, barH * 0.5f);
            float x = rect.Left + i * (w + gap);
            float y = top + h - barH;
            dc.FillRoundRect(new RoundRect(new Rect(x, y, w, barH), r), barCol);
        }
    }
}

/// <summary>
/// Standalone three-bar audio level indicator matching official Arc <c>NowPlayingLevels</c> 1:1:
/// 3 × 14 px bars 2 px apart with 1 px corner radius that dance while <see cref="IsPlaying"/> is true,
/// settle smoothly to 30% / 60% / 42% at 55% opacity when paused, and hold still at 70% / 100% / 70%
/// under reduced motion. Rendered via <see cref="DrawingSurface"/> with zero per-frame DOM rebuilds.
/// </summary>
public sealed partial class NowPlayingLevels : Component
{
    private static readonly TimeSpan s_frameInterval = TimeSpan.FromMilliseconds(16);

    private readonly Ref<Element> _surfaceRef = new();
    private readonly NowPlayingLevelsModel _model = new();
    private IDisposable? _timer;

    /// <summary>Whether audio is playing: the bars dance only while true in Full motion.</summary>
    public bool IsPlaying { get; set; }

    /// <summary>Optional foreground color override; defaults to theme <c>Foreground</c>.</summary>
    public Color? Foreground { get; set; }

    /// <summary>Optional per-instance motion level override.</summary>
    public ArcMotionLevel? MotionLevelOverride { get; set; }

    /// <summary>Additional Tailwind classes merged onto the root surface.</summary>
    public string? Class { get; set; }

    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    internal IReadOnlyList<double> Scales => _model.Scales;

    internal double DrawOpacity => _model.DrawOpacity;

    internal bool IsDancing => _model.IsDancing;

    internal static double DanceScale(int index, double seconds) => NowPlayingLevelsModel.DanceScale(index, seconds);

    private ArcMotionLevel EffectiveMotionLevel => MotionLevelOverride ?? ArcThemeManager.Peek().MotionLevel;

    protected override void OnUnmount()
    {
        StopTimer();
    }

    protected override Node Build()
    {
        var level = MotionLevelOverride ?? ArcThemeManager.MotionLevel;
        _ = ArcThemeManager.Tokens;
        _model.Sync(IsPlaying, level, animate: IsMounted);

        if (_model.NeedsFrame)
        {
            EnsureTimer();
        }
        else
        {
            StopTimer();
        }

        float totalW = (float)(3 * NowPlayingLevelsModel.BarWidth + 2 * NowPlayingLevelsModel.BarGap);
        float totalH = (float)NowPlayingLevelsModel.BarHeight;

        var surface = new DrawingSurface(ctx =>
        {
            Color col = Foreground ?? ArcThemeManager.PeekTokens().Foreground;
            _model.Draw(ctx.DrawingContext, ctx.ContentBox, col);
        })
        {
            Ref = _surfaceRef,
            Width = totalW,
            Height = totalH,
            Style = FormattableString.Invariant($"width:{totalW:0.##}px;height:{totalH:0.##}px;"),
        };
        surface.Attributes["aria-hidden"] = "true";
        surface.Attributes["data-playing"] = IsPlaying ? "true" : "false";
        return ArcSpecialParts.Style(surface, "arc-now-playing-levels", "block shrink-0 pointer-events-none", Class, Rest);
    }

    private void EnsureTimer()
    {
        if (_timer is not null || Root?.Clock is null)
        {
            return;
        }
        _timer = Root.Clock.Schedule(s_frameInterval, StepFrame);
    }

    private void StopTimer()
    {
        _timer?.Dispose();
        _timer = null;
    }

    private void StepFrame()
    {
        _timer = null;
        if (!IsMounted)
        {
            return;
        }
        bool more = _model.Step(s_frameInterval.TotalSeconds);
        (_surfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
        if (more)
        {
            EnsureTimer();
        }
    }
}
