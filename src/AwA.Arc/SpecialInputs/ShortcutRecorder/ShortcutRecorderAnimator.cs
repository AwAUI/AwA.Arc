using System;
using System.Collections.Generic;
using System.Globalization;
using AwA.Arc.Motion;
using AwAUI;
using AwAUI.UI;

namespace AwA.Arc;

/// <summary>
/// Extreme-performance imperative animation driver for <see cref="ShortcutRecorder"/>.
/// Drives:
/// <list type="bullet">
/// <item>Recording indicator dot breathing (opacity 1 → 0.35 → 1 over 1.4s in-out ease)</item>
/// <item>Refusal shake spring on invalid bare key or conflict</item>
/// <item>Staggered 35ms keycap pop-in on commit (scale 0.72 → 1, y 4px → 0, opacity 0 → 1)</item>
/// </list>
/// All frame updates run via <see cref="Element.SetStyleOverride"/> — <b>ZERO per-frame <see cref="State{T}"/> DOM rebuilds</b>,
/// and <b>ZERO idle timers</b> when not recording, settled, or unmounted.
/// </summary>
internal sealed class ShortcutRecorderAnimator : IDisposable
{
    private static readonly TimeSpan s_frameStep = TimeSpan.FromMilliseconds(16);

    private readonly Ref<Element> _frameRef;
    private readonly Ref<Element> _dotRef;
    private readonly List<Ref<Element>> _capRefs = new(6);

    private IDisposable? _breathTimer;
    private TimeSpan _breathStart;
    private Action? _breathTick;

    private IDisposable? _shakeTimer;
    private TimeSpan _shakeStart;
    private Action? _shakeTick;

    private IDisposable? _popTimer;
    private TimeSpan _popStart;
    private int _popCount;
    private bool _popStagger;
    private bool _popReduced;
    private Action? _popTick;

    private Func<bool>? _isMounted;
    private Func<UIClock?>? _getClock;
    private int _imperativeFrames;

    public ShortcutRecorderAnimator(Ref<Element> frameRef, Ref<Element> dotRef)
    {
        _frameRef = frameRef;
        _dotRef = dotRef;
    }

    public bool IsBreathing => _breathTimer is not null;
    public bool IsShaking => _shakeTimer is not null;
    public bool IsPopping => _popTimer is not null;
    public int ImperativeFrames => _imperativeFrames;
    public int ActiveTimers =>
        (_breathTimer is not null ? 1 : 0)
        + (_shakeTimer is not null ? 1 : 0)
        + (_popTimer is not null ? 1 : 0);

    public void BindHost(Func<bool> isMounted, Func<UIClock?> getClock)
    {
        _isMounted = isMounted;
        _getClock = getClock;
    }

    /// <summary>Returns a stable <see cref="Ref{Element}"/> for cap slot <paramref name="index"/> (reused across builds).</summary>
    public Ref<Element> GetCapRef(int index)
    {
        while (_capRefs.Count <= index)
        {
            _capRefs.Add(new Ref<Element>());
        }
        return _capRefs[index];
    }

    /// <summary>Starts or stops the recording indicator dot breathing loop according to recording state &amp; motion level.</summary>
    public void SyncBreathing(bool recording, ArcMotionLevel motion)
    {
        if (recording && motion == ArcMotionLevel.Full && _isMounted?.Invoke() == true && _getClock?.Invoke() is { } clock)
        {
            if (_breathTimer is null)
            {
                _breathStart = clock.Now;
                _breathTick ??= TickBreath;
                _breathTimer = clock.Schedule(s_frameStep, _breathTick);
            }
            return;
        }

        StopBreathing();
    }

    public void StopBreathing()
    {
        _breathTimer?.Dispose();
        _breathTimer = null;
        _dotRef.Current?.SetStyleOverride("opacity", null);
    }

    /// <summary>Triggers a physical spring refusal shake on the field frame (Full motion only).</summary>
    public void TriggerShake(ArcMotionLevel motion)
    {
        StopShake();
        if (motion != ArcMotionLevel.Full || _isMounted?.Invoke() != true || _getClock?.Invoke() is not { } clock)
        {
            return;
        }

        _shakeStart = clock.Now;
        _shakeTick ??= TickShake;
        ApplyShake(0.0);
        _shakeTimer = clock.Schedule(s_frameStep, _shakeTick);
    }

    public void StopShake()
    {
        _shakeTimer?.Dispose();
        _shakeTimer = null;
        _frameRef.Current?.SetStyleOverride("transform", null);
    }

    /// <summary>Triggers staggered 35ms pop-in on <paramref name="capCount"/> caps (Full: spring scale/y/opacity; Reduced: 100ms fade; Off: instant).</summary>
    public void TriggerCapPop(int capCount, bool stagger, ArcMotionLevel motion)
    {
        StopCapPop();
        if (capCount <= 0 || motion == ArcMotionLevel.Off || _isMounted?.Invoke() != true || _getClock?.Invoke() is not { } clock)
        {
            return;
        }

        _popCount = capCount;
        _popStagger = stagger && motion == ArcMotionLevel.Full;
        _popReduced = motion == ArcMotionLevel.Reduced;
        _popStart = clock.Now;
        _popTick ??= TickPop;
        ApplyPop(0.0);
        _popTimer = clock.Schedule(s_frameStep, _popTick);
    }

    public void StopCapPop()
    {
        _popTimer?.Dispose();
        _popTimer = null;
        for (int i = 0; i < _capRefs.Count; i++)
        {
            var el = _capRefs[i].Current;
            if (el is not null)
            {
                el.SetStyleOverride("opacity", null);
                el.SetStyleOverride("transform", null);
            }
        }
    }

    public void Dispose()
    {
        StopBreathing();
        StopShake();
        StopCapPop();
    }

    private void TickBreath()
    {
        if (_breathTimer is null || _isMounted?.Invoke() != true || _getClock?.Invoke() is not { } clock)
        {
            StopBreathing();
            return;
        }

        double elapsed = Math.Max(0.0, (clock.Now - _breathStart).TotalSeconds);
        double half = ShortcutRecorderTokens.BreathHalfCycleSec;
        double phase = (elapsed % (half * 2.0)) / half; // 0..2
        double t = phase <= 1.0 ? phase : 2.0 - phase;  // 0..1..0
        // Smooth in-out ease (3t^2 - 2t^3)
        double eased = t * t * (3.0 - 2.0 * t);
        double opacity = 1.0 - (1.0 - ShortcutRecorderTokens.BreathMinOpacity) * eased;

        _dotRef.Current?.SetStyleOverride("opacity", opacity.ToString("0.###", CultureInfo.InvariantCulture));
        _imperativeFrames++;
        _breathTimer = clock.Schedule(s_frameStep, _breathTick!);
    }

    private void TickShake()
    {
        if (_shakeTimer is null || _isMounted?.Invoke() != true || _getClock?.Invoke() is not { } clock)
        {
            StopShake();
            return;
        }

        double elapsed = Math.Max(0.0, (clock.Now - _shakeStart).TotalSeconds);
        double settle = ShortcutRecorderTokens.ShakeSpring.EstimateSettle().TotalSeconds;
        if (elapsed >= settle)
        {
            StopShake();
            return;
        }

        ApplyShake(elapsed);
        _shakeTimer = clock.Schedule(s_frameStep, _shakeTick!);
    }

    private void ApplyShake(double elapsedSec)
    {
        var sample = SpringSolver.Evaluate(
            ShortcutRecorderTokens.ShakeSpring,
            0.0,
            ShortcutRecorderTokens.RefusalShakeVelocity,
            elapsedSec);

        double x = sample.Displacement;
        _frameRef.Current?.SetStyleOverride("transform", FormattableString.Invariant($"translateX({x:0.##}px)"));
        _imperativeFrames++;
    }

    private void TickPop()
    {
        if (_popTimer is null || _isMounted?.Invoke() != true || _getClock?.Invoke() is not { } clock)
        {
            StopCapPop();
            return;
        }

        double elapsed = Math.Max(0.0, (clock.Now - _popStart).TotalSeconds);
        double perCapSettle = _popReduced
            ? ShortcutRecorderTokens.CapReducedFadeSec
            : Math.Max(ShortcutRecorderTokens.SnappySpring.EstimateSettle().TotalSeconds, ShortcutRecorderTokens.CapOpacityDurationSec);
        double totalDuration = perCapSettle + (_popStagger ? ShortcutRecorderTokens.CapStaggerStepSec * Math.Max(0, _popCount - 1) : 0.0);

        if (elapsed >= totalDuration)
        {
            StopCapPop();
            return;
        }

        ApplyPop(elapsed);
        _popTimer = clock.Schedule(s_frameStep, _popTick!);
    }

    private void ApplyPop(double elapsedSec)
    {
        int count = Math.Min(_popCount, _capRefs.Count);
        for (int i = 0; i < count; i++)
        {
            var el = _capRefs[i].Current;
            if (el is null) continue;

            double delay = _popStagger ? ShortcutRecorderTokens.CapStaggerStepSec * i : 0.0;
            double local = Math.Max(0.0, elapsedSec - delay);

            if (_popReduced)
            {
                double p = Math.Clamp(local / ShortcutRecorderTokens.CapReducedFadeSec, 0.0, 1.0);
                el.SetStyleOverride("opacity", p.ToString("0.###", CultureInfo.InvariantCulture));
            }
            else
            {
                double op = Math.Clamp(local / ShortcutRecorderTokens.CapOpacityDurationSec, 0.0, 1.0);
                double pop = 1.0 + SpringSolver.Evaluate(ShortcutRecorderTokens.SnappySpring, -1.0, 0.0, local).Displacement;
                double scale = 0.72 + 0.28 * pop;
                double ty = 4.0 * (1.0 - pop);
                el.SetStyleOverride("opacity", op.ToString("0.###", CultureInfo.InvariantCulture));
                el.SetStyleOverride("transform", FormattableString.Invariant($"translateY({ty:0.##}px) scale({scale:0.###})"));
            }
        }
        _imperativeFrames++;
    }
}
