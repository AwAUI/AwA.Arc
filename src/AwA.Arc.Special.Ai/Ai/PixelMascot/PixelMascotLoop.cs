using System;
using System.Collections.Generic;
using AwAUI.UI;

namespace AwA.Arc.Special.Ai;

/// <summary>
/// The built-in status loop of <see cref="PixelMascot"/> (idle, thinking, writing, done, idle, thinking, error) as a
/// shared clock. A mascot without a <see cref="PixelMascot.Status"/> plays this loop on its own; pass one shared
/// <see cref="PixelMascotLoop"/> to several mascots' <see cref="PixelMascot.Loop"/> property to keep them in step.
/// It switches only at step boundaries (one timer tick every few seconds), never per frame.
/// <para>
/// Incorporates the official <c>TKCode.Arc</c> (<c>c5af74c8</c>) lazy-start and weak-reference timer cleanup fix:
/// no timer is started until observed, a collected loop never keeps a timer alive, and <see cref="Stop"/> /
/// <see cref="Dispose"/> immediately cancels pending timers.
/// </para>
/// </summary>
public sealed class PixelMascotLoop : IDisposable
{
    /// <summary>The loop's steps and how long each lasts.</summary>
    public static IReadOnlyList<(PixelMascotStatus Status, TimeSpan Duration)> Steps { get; } =
    [
        (PixelMascotStatus.Idle, TimeSpan.FromSeconds(3.2)),
        (PixelMascotStatus.Thinking, TimeSpan.FromSeconds(3.36)),
        (PixelMascotStatus.Writing, TimeSpan.FromSeconds(3.2)),
        (PixelMascotStatus.Done, TimeSpan.FromSeconds(2.0)),
        (PixelMascotStatus.Idle, TimeSpan.FromSeconds(2.4)),
        (PixelMascotStatus.Thinking, TimeSpan.FromSeconds(2.24)),
        (PixelMascotStatus.Error, TimeSpan.FromSeconds(2.4)),
    ];

    /// <summary>One full pass through <see cref="Steps"/>.</summary>
    public static TimeSpan CycleDuration { get; } = ComputeCycleDuration();

    private UIClock? _clock;
    private IDisposable? _timer;
    private Action? _weakTickDelegate;
    private PixelMascotStatus _status = Steps[0].Status;
    private int _index;
    private bool _isEnabled = true;
    private bool _observed;
    private bool _disposed;
    private int _subscriberCount;

    /// <summary>Creates the loop on its first step; it starts moving once observed unless <see cref="IsEnabled"/> is false.</summary>
    public PixelMascotLoop()
    {
    }

    /// <summary>Raised when <see cref="Status"/> changes to a new step.</summary>
    public event EventHandler<PixelMascotStatusChangedEventArgs>? StatusChanged;

    /// <summary>The status the loop is on. Reading starts the timer when a clock is attached and <see cref="IsEnabled"/> is true.</summary>
    public PixelMascotStatus Status
    {
        get
        {
            if (!_observed && !_disposed)
            {
                _observed = true;
                if (_isEnabled)
                {
                    Restart();
                }
            }
            return _status;
        }
        private set
        {
            if (_status == value)
            {
                return;
            }
            var old = _status;
            _status = value;
            StatusChanged?.Invoke(this, new PixelMascotStatusChangedEventArgs(old, value));
        }
    }

    /// <summary>Whether the loop moves on. False holds the current status and cancels any pending timer.</summary>
    public bool IsEnabled
    {
        get => _isEnabled;
        set
        {
            if (_isEnabled == value)
            {
                return;
            }
            _isEnabled = value;
            if (!_isEnabled)
            {
                CancelTimer();
            }
            else if (_observed && !_disposed)
            {
                Restart();
            }
        }
    }

    /// <summary>The index of the current step in <see cref="Steps"/>.</summary>
    public int StepIndex => _index;

    /// <summary>Whether a boundary timer is currently scheduled on the attached <see cref="UIClock"/>.</summary>
    public bool IsTimerActive => _timer is not null;

    /// <summary>Attaches or detaches the <see cref="UIClock"/> driving step boundaries.</summary>
    public void AttachClock(UIClock? clock)
    {
        if (ReferenceEquals(_clock, clock))
        {
            return;
        }
        CancelTimer();
        _clock = clock;
        if (_clock is not null && _observed && _isEnabled && !_disposed)
        {
            Restart();
        }
    }

    /// <summary>The status of the loop <paramref name="elapsed"/> after it started (it repeats after <see cref="CycleDuration"/>).</summary>
    public static PixelMascotStatus StatusAt(TimeSpan elapsed) => Steps[StepAt(elapsed)].Status;

    /// <summary>The index in <see cref="Steps"/> of the step <paramref name="elapsed"/> after the loop started.</summary>
    public static int StepAt(TimeSpan elapsed)
    {
        var ticks = elapsed.Ticks % CycleDuration.Ticks;
        if (ticks < 0)
        {
            ticks += CycleDuration.Ticks;
        }
        for (var i = 0; i < Steps.Count; i++)
        {
            ticks -= Steps[i].Duration.Ticks;
            if (ticks < 0)
            {
                return i;
            }
        }
        return 0;
    }

    /// <summary>Elapsed offset from the start of the cycle to the beginning of step <paramref name="stepIndex"/>.</summary>
    public static TimeSpan StepStartOffset(int stepIndex)
    {
        var count = Steps.Count;
        var idx = ((stepIndex % count) + count) % count;
        long ticks = 0;
        for (var i = 0; i < idx; i++)
        {
            ticks += Steps[i].Duration.Ticks;
        }
        return TimeSpan.FromTicks(ticks);
    }

    /// <summary>Remaining duration from <paramref name="elapsed"/> until the next step boundary.</summary>
    public static TimeSpan TimeToNextStep(TimeSpan elapsed)
    {
        var cycle = CycleDuration.Ticks;
        var ticks = elapsed.Ticks % cycle;
        if (ticks < 0)
        {
            ticks += cycle;
        }
        for (var i = 0; i < Steps.Count; i++)
        {
            var dur = Steps[i].Duration.Ticks;
            if (ticks < dur)
            {
                return TimeSpan.FromTicks(dur - ticks);
            }
            ticks -= dur;
        }
        return Steps[0].Duration;
    }

    /// <summary>Moves to the next step now, whether or not the loop is enabled.</summary>
    public void Advance()
    {
        _index = (_index + 1) % Steps.Count;
        Status = Steps[_index].Status;
        if (_observed && !_disposed)
        {
            Restart();
        }
    }

    /// <summary>Goes back to the first step.</summary>
    public void Reset()
    {
        _index = 0;
        Status = Steps[0].Status;
        if (_observed && !_disposed)
        {
            Restart();
        }
    }

    /// <summary>Starts observing and scheduling step boundaries when a clock is attached.</summary>
    public void Start(UIClock? clock = null)
    {
        if (_disposed)
        {
            return;
        }
        if (clock is not null)
        {
            _clock = clock;
        }
        _observed = true;
        Restart();
    }

    /// <summary>Stops observing and immediately cancels any pending timer.</summary>
    public void Stop()
    {
        _observed = false;
        CancelTimer();
    }

    /// <summary>Cancels any pending timer and releases resources.</summary>
    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }
        _disposed = true;
        _observed = false;
        CancelTimer();
        _clock = null;
        StatusChanged = null;
    }

    internal void RegisterMascot(UIClock? clock)
    {
        _subscriberCount++;
        if (clock is not null && _clock is null)
        {
            _clock = clock;
        }
        if (!_disposed && _clock is not null)
        {
            _observed = true;
            if (_isEnabled && _timer is null)
            {
                Restart();
            }
        }
    }

    internal void UnregisterMascot()
    {
        if (_subscriberCount > 0)
        {
            _subscriberCount--;
        }
        if (_subscriberCount == 0)
        {
            CancelTimer();
            _observed = false;
        }
    }

    private void CancelTimer()
    {
        _timer?.Dispose();
        _timer = null;
    }

    private void Restart()
    {
        CancelTimer();
        if (!_isEnabled || _disposed || _clock is null)
        {
            return;
        }
        _weakTickDelegate ??= CreateWeakTickCallback(this);
        _timer = _clock.Schedule(Steps[_index].Duration, _weakTickDelegate);
    }

    // c5af74c8 leak fix: weak reference ensures an abandoned PixelMascotLoop never keeps a timer firing forever.
    private static Action CreateWeakTickCallback(PixelMascotLoop owner)
    {
        var weak = new WeakReference<PixelMascotLoop>(owner);
        return () =>
        {
            if (weak.TryGetTarget(out var target) && !target._disposed)
            {
                target._timer = null;
                if (target._isEnabled && target._observed)
                {
                    target.Advance();
                }
            }
        };
    }

    private static TimeSpan ComputeCycleDuration()
    {
        long total = 0;
        for (var i = 0; i < Steps.Count; i++)
        {
            total += Steps[i].Duration.Ticks;
        }
        return TimeSpan.FromTicks(total);
    }
}
