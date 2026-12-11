using System;
using System.Collections.Generic;
using AwAUI;
using AwAUI.UI;

namespace AwA.Arc.Special.Ai;

/// <summary>Clock and one-shot timer abstraction for <see cref="AgentRunSimulation"/> and <see cref="AgentStatus"/>.</summary>
public interface IAgentStatusScheduler
{
    /// <summary>Current UTC timestamp.</summary>
    DateTimeOffset UtcNow { get; }

    /// <summary>Schedules <paramref name="callback"/> to run after <paramref name="delay"/>.</summary>
    IDisposable Schedule(TimeSpan delay, Action callback);
}

/// <summary>
/// Deterministic manual scheduler for unit testing <see cref="AgentRunSimulation"/> and <see cref="AgentStatus"/>
/// with exact virtual time advancement and zero thread-pool races.
/// </summary>
public sealed class AgentStatusManualScheduler : IAgentStatusScheduler
{
    private sealed class Entry : IDisposable
    {
        public DateTimeOffset Due;
        public long Order;
        public Action? Callback;
        public bool Cancelled;

        public void Dispose()
        {
            Cancelled = true;
            Callback = null;
        }
    }

    private readonly List<Entry> _entries = new();
    private DateTimeOffset _now;
    private long _nextOrder;

    public AgentStatusManualScheduler(DateTimeOffset? start = null)
    {
        _now = start ?? new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);
    }

    public DateTimeOffset UtcNow => _now;

    /// <summary>Number of currently scheduled, uncancelled timers.</summary>
    public int PendingCount
    {
        get
        {
            int n = 0;
            for (int i = 0; i < _entries.Count; i++)
            {
                if (!_entries[i].Cancelled) n++;
            }
            return n;
        }
    }

    public IDisposable Schedule(TimeSpan delay, Action callback)
    {
        ArgumentNullException.ThrowIfNull(callback);
        var entry = new Entry
        {
            Due = _now + (delay < TimeSpan.Zero ? TimeSpan.Zero : delay),
            Order = ++_nextOrder,
            Callback = callback,
        };
        _entries.Add(entry);
        return entry;
    }

    /// <summary>Advances virtual time by <paramref name="milliseconds"/> and fires all due callbacks in chronological order.</summary>
    public void Advance(double milliseconds) => Advance(TimeSpan.FromMilliseconds(milliseconds));

    /// <summary>Advances virtual time by <paramref name="delta"/> and fires all due callbacks in chronological order.</summary>
    public void Advance(TimeSpan delta)
    {
        if (delta < TimeSpan.Zero)
        {
            throw new ArgumentOutOfRangeException(nameof(delta), "Cannot advance backwards.");
        }
        var target = _now + delta;
        while (true)
        {
            Entry? next = null;
            int nextIndex = -1;
            for (int i = 0; i < _entries.Count; i++)
            {
                var e = _entries[i];
                if (e.Cancelled) continue;
                if (e.Due <= target && (next is null || e.Due < next.Due || (e.Due == next.Due && e.Order < next.Order)))
                {
                    next = e;
                    nextIndex = i;
                }
            }
            if (next is null)
            {
                break;
            }
            _entries.RemoveAt(nextIndex);
            if (next.Due > _now)
            {
                _now = next.Due;
            }
            var cb = next.Callback;
            next.Cancelled = true;
            next.Callback = null;
            cb?.Invoke();
        }
        _now = target;
        PruneCancelled();
    }

    private void PruneCancelled()
    {
        for (int i = _entries.Count - 1; i >= 0; i--)
        {
            if (_entries[i].Cancelled) _entries.RemoveAt(i);
        }
    }
}

/// <summary>Bridges AwAUI's <see cref="UIClock"/> to <see cref="IAgentStatusScheduler"/> so live UI runs on a single clock.</summary>
internal sealed class AgentStatusUiClockScheduler : IAgentStatusScheduler
{
    private static readonly DateTimeOffset s_epoch = new(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);
    private readonly Func<UIClock?> _clockProvider;

    public AgentStatusUiClockScheduler(Func<UIClock?> clockProvider)
    {
        _clockProvider = clockProvider;
    }

    public DateTimeOffset UtcNow
    {
        get
        {
            var clock = _clockProvider();
            return clock is not null ? s_epoch + clock.Now : DateTimeOffset.UtcNow;
        }
    }

    public IDisposable Schedule(TimeSpan delay, Action callback)
    {
        var clock = _clockProvider();
        if (clock is null)
        {
            return EmptyDisposable.Instance;
        }
        var clamped = delay < TimeSpan.Zero ? TimeSpan.Zero : delay;
        return clock.Schedule(clamped, callback);
    }

    private sealed class EmptyDisposable : IDisposable
    {
        public static readonly EmptyDisposable Instance = new();
        public void Dispose() { }
    }
}

/// <summary>
/// Plays an <see cref="AgentRunScenario"/> as a live run (1:1 port of official <c>TKCode.Arc.AgentRunSimulation</c>):
/// after <see cref="StartDelay"/> of Ready it works through the steps on exact scenario timings, ticks counts in place,
/// waits indefinitely on an approval or a failure, and reacts to Pause, Resume, Stop, Approve, Deny, Retry, and Open run.
/// </summary>
public sealed class AgentRunSimulation : IDisposable
{
    private enum Phase
    {
        NotStarted,
        Starting,
        Running,
        Waiting,
        Failed,
        Paused,
        Ended,
    }

    private enum BeatKind
    {
        Tick,
        Fail,
        Complete,
    }

    private readonly record struct Beat(double At, BeatKind Kind, int Value);

    private IAgentStatusScheduler _scheduler;
    private readonly bool _explicitScheduler;
    private readonly List<AgentStatusStep> _steps = new();
    private readonly List<Beat> _beats = new();
    private AgentRunScenario _scenario;
    private IDisposable? _timer;
    private long _timerToken;
    private Phase _phase;
    private int _index = -1;
    private int _attempt;
    private int _beatIndex;
    private double _attemptElapsed;
    private double _stepActive;
    private int _progress;
    private DateTimeOffset _segmentStart;
    private bool _disposed;

    /// <summary>Creates a simulation with an empty scenario; set <see cref="Scenario"/> before starting.</summary>
    public AgentRunSimulation()
        : this(new AgentRunScenario(), null)
    {
    }

    /// <summary>Creates a simulation of <paramref name="scenario"/> with an optional deterministic scheduler.</summary>
    public AgentRunSimulation(AgentRunScenario scenario, IAgentStatusScheduler? scheduler = null)
    {
        _scenario = scenario ?? throw new ArgumentNullException(nameof(scenario));
        _explicitScheduler = scheduler is not null;
        _scheduler = scheduler ?? new AgentStatusManualScheduler();
    }

    /// <summary>Creates a simulation preloaded with the canonical 6-step Coding scenario (with approval gate).</summary>
    public static AgentRunSimulation CreateCoding(IAgentStatusScheduler? scheduler = null)
        => new(AgentRunScenario.CreateCoding(), scheduler);

    /// <summary>Creates a simulation preloaded with the canonical 5-step Research scenario (with failure + retry).</summary>
    public static AgentRunSimulation CreateResearch(IAgentStatusScheduler? scheduler = null)
        => new(AgentRunScenario.CreateResearch(), scheduler);

    /// <summary>Binds a host UI scheduler when no explicit scheduler was passed to the constructor.</summary>
    internal void BindHostScheduler(IAgentStatusScheduler scheduler)
    {
        if (_explicitScheduler || ReferenceEquals(_scheduler, scheduler))
        {
            return;
        }
        _scheduler = scheduler;
        if (_phase == Phase.Running)
        {
            Schedule();
        }
    }

    /// <summary>
    /// The run to play. Setting another scenario restarts with <see cref="StartDelay"/> of Ready (once started);
    /// setting the same instance does nothing; null resets to an empty scenario that stays Ready.
    /// </summary>
    public AgentRunScenario Scenario
    {
        get => _scenario;
        set
        {
            value ??= new AgentRunScenario();
            if (ReferenceEquals(value, _scenario))
            {
                return;
            }
            _scenario = value;
            if (_phase != Phase.NotStarted)
            {
                Restart(StartDelay);
            }
        }
    }

    /// <summary>Ready time before a run starts (0.9 seconds), on <see cref="Start"/> and after a scenario change.</summary>
    public TimeSpan StartDelay { get; set; } = TimeSpan.FromMilliseconds(900);

    /// <summary>Ready time before the run starts again after <see cref="Replay"/> (0.5 seconds).</summary>
    public TimeSpan ReplayDelay { get; set; } = TimeSpan.FromMilliseconds(500);

    /// <summary>The scheduler powering this simulation.</summary>
    public IAgentStatusScheduler Scheduler => _scheduler;

    /// <summary>The agent of the current run.</summary>
    public AgentStatusModel Agent => _scenario.Agent;

    /// <summary>The run's state now.</summary>
    public AgentStatusRunState Status { get; private set; }

    /// <summary>What the agent does now (request, outcome, or failure in those states); null while Ready or stopped.</summary>
    public AgentStatusActivity? Activity { get; private set; }

    /// <summary>Every step of the current run, pending ones included; empty while Ready before a run.</summary>
    public IReadOnlyList<AgentStatusStep> Steps => _steps;

    /// <summary>When the current run started working; null while Ready.</summary>
    public DateTimeOffset? StartedAt { get; private set; }

    /// <summary>When the current run ended (done or stopped); null while it goes on.</summary>
    public DateTimeOffset? EndedAt { get; private set; }

    /// <summary>The latest action's message for screen readers, or null.</summary>
    public string? Notice { get; private set; }

    /// <summary>Counts notices, so a repeated message is still a new announcement.</summary>
    internal int NoticeVersion { get; private set; }

    /// <summary>True once <see cref="Start"/> was called.</summary>
    public bool IsStarted => _phase != Phase.NotStarted;

    /// <summary>True when a simulation timer is currently pending.</summary>
    internal bool HasActiveTimer => _timer is not null;

    /// <summary>Raised after every change of state (a beat, an action, or a restart).</summary>
    public event EventHandler? Changed;

    /// <summary>Starts the run after <see cref="StartDelay"/> of Ready; does nothing once started.</summary>
    public void Start()
    {
        if (_phase == Phase.NotStarted && !_disposed)
        {
            Restart(StartDelay);
        }
    }

    /// <summary>Clears the run and plays it again after <see cref="ReplayDelay"/> of Ready.</summary>
    public void Replay() => Restart(ReplayDelay);

    /// <summary>Pauses a working run: the script, the timer, and the step's time freeze.</summary>
    public void Pause()
    {
        if (_phase != Phase.Running)
        {
            return;
        }
        _attemptElapsed += (Now - _segmentStart).TotalMilliseconds;
        CancelTimer();
        _phase = Phase.Paused;
        Status = AgentStatusRunState.Paused;
        SetNotice(_scenario.PausedNotice);
        RaiseChanged();
    }

    /// <summary>Resumes a paused run where it stopped.</summary>
    public void Resume()
    {
        if (_phase != Phase.Paused)
        {
            return;
        }
        _segmentStart = Now;
        _phase = Phase.Running;
        Status = AgentStatusRunState.Running;
        SetNotice(_scenario.ResumedNotice);
        Schedule();
        RaiseChanged();
    }

    /// <summary>Stops a working, paused, or waiting run: the current step is cancelled and the run ends.</summary>
    public void Stop()
    {
        if (_phase is not (Phase.Running or Phase.Paused or Phase.Waiting))
        {
            return;
        }
        var now = Now;
        CancelTimer();
        if (_index >= 0 && _index < _steps.Count)
        {
            _steps[_index] = _steps[_index] with
            {
                State = AgentStatusStepState.Skipped,
                Label = _scenario.StoppedStepLabel,
                Duration = null,
            };
        }
        _phase = Phase.Ended;
        Status = AgentStatusRunState.Stopped;
        Activity = null;
        EndedAt = now;
        SetNotice(_scenario.StoppedNotice);
        RaiseChanged();
    }

    /// <summary>Approves the request the run waits on; the step then runs.</summary>
    public void Approve()
    {
        if (_phase != Phase.Waiting || CurrentStep is not { } step || _index < 0 || _index >= _steps.Count)
        {
            return;
        }
        var now = Now;
        _steps[_index] = _steps[_index] with
        {
            State = AgentStatusStepState.Active,
            Label = step.ActiveLabel,
            StartedAt = now,
        };
        Status = AgentStatusRunState.Running;
        Activity = new AgentStatusActivity(step.ActiveLabel, step.Icon);
        BeginAttempt(now, approved: true);
        SetNotice(_scenario.ApprovedNotice);
        RaiseChanged();
    }

    /// <summary>Denies the request the run waits on; the step is skipped and the run ends.</summary>
    public void Deny()
    {
        if (_phase != Phase.Waiting || CurrentStep is not { } step || _index < 0 || _index >= _steps.Count)
        {
            return;
        }
        _steps[_index] = _steps[_index] with
        {
            State = AgentStatusStepState.Skipped,
            Label = step.SkippedLabel ?? step.WaitingLabel ?? step.ActiveLabel,
            Duration = null,
        };
        _phase = Phase.Ended;
        Status = AgentStatusRunState.Completed;
        Activity = new AgentStatusActivity(_scenario.DeniedOutcome ?? _scenario.Outcome);
        EndedAt = Now;
        SetNotice(_scenario.DeniedNotice);
        RaiseChanged();
    }

    /// <summary>Retries the failed step; it counts on from where it failed.</summary>
    public void Retry()
    {
        if (_phase != Phase.Failed || CurrentStep is not { } step || _index < 0 || _index >= _steps.Count)
        {
            return;
        }
        var now = Now;
        _attempt++;
        _steps[_index] = _steps[_index] with
        {
            State = AgentStatusStepState.Active,
            Label = step.ActiveLabel,
        };
        Status = AgentStatusRunState.Running;
        Activity = new AgentStatusActivity(step.ActiveLabel, step.Icon, step.ProgressTotal is null ? null : _progress, step.ProgressTotal);
        BeginAttempt(now, approved: false);
        SetNotice(_scenario.RetryNotice);
        RaiseChanged();
    }

    /// <summary>Announces that the run log would open; the run is not affected.</summary>
    public void OpenRun()
    {
        SetNotice(_scenario.OpenRunNotice);
        RaiseChanged();
    }

    /// <summary>Stops timers while leaving state intact.</summary>
    public void Dispose()
    {
        _disposed = true;
        CancelTimer();
    }

    private DateTimeOffset Now => _scheduler.UtcNow;

    private AgentRunScenarioStep? CurrentStep =>
        _index >= 0 && _index < _scenario.Steps.Count ? _scenario.Steps[_index] : null;

    private void SetNotice(string? notice)
    {
        Notice = notice;
        NoticeVersion++;
    }

    private void Restart(TimeSpan delay)
    {
        if (_disposed)
        {
            return;
        }
        CancelTimer();
        _phase = Phase.Starting;
        _index = -1;
        _attempt = 0;
        _beats.Clear();
        _beatIndex = 0;
        _steps.Clear();
        Status = AgentStatusRunState.Idle;
        Activity = null;
        StartedAt = null;
        EndedAt = null;
        Notice = null;
        NoticeVersion++;
        ScheduleIn(delay);
        RaiseChanged();
    }

    private void BeginRun(DateTimeOffset now)
    {
        _steps.Clear();
        for (int i = 0; i < _scenario.Steps.Count; i++)
        {
            var step = _scenario.Steps[i];
            _steps.Add(new AgentStatusStep(step.Id, step.ActiveLabel, AgentStatusStepState.Pending) { Icon = step.Icon });
        }
        if (_scenario.Steps.Count == 0)
        {
            _phase = Phase.Ended;
            return;
        }
        StartedAt = now;
        EndedAt = null;
        BeginStep(0, now);
    }

    private void BeginStep(int index, DateTimeOffset now)
    {
        _index = index;
        _attempt = 0;
        _stepActive = 0;
        var step = _scenario.Steps[index];
        if (step.Request is not null)
        {
            _steps[index] = _steps[index] with
            {
                State = AgentStatusStepState.Waiting,
                Label = step.WaitingLabel ?? step.ActiveLabel,
                StartedAt = now,
                Duration = null,
            };
            _phase = Phase.Waiting;
            Status = AgentStatusRunState.WaitingApproval;
            Activity = new AgentStatusActivity(step.Request, step.Icon);
            CancelTimer();
            return;
        }

        _steps[index] = _steps[index] with
        {
            State = AgentStatusStepState.Active,
            Label = step.ActiveLabel,
            StartedAt = now,
            Duration = null,
        };
        Status = AgentStatusRunState.Running;
        _progress = 1;
        Activity = new AgentStatusActivity(step.ActiveLabel, step.Icon, step.ProgressTotal is null ? null : 1, step.ProgressTotal);
        BeginAttempt(now, approved: false);
    }

    private void BeginAttempt(DateTimeOffset now, bool approved)
    {
        var step = CurrentStep!;
        _beats.Clear();
        _beatIndex = 0;
        _attemptElapsed = 0;
        _segmentStart = now;
        _phase = Phase.Running;

        double interval = step.ProgressInterval.TotalMilliseconds;
        if (approved || step.ProgressTotal is not { } total || interval <= 0)
        {
            _beats.Add(new Beat(step.Duration.TotalMilliseconds, BeatKind.Complete, 0));
        }
        else if (_attempt == 0)
        {
            int? failAt = step.FailAtProgress is { } f && f >= 1 && f < total ? f : null;
            int last = failAt ?? total;
            for (int k = 2; k <= last; k++)
            {
                _beats.Add(new Beat((k - 1) * interval, BeatKind.Tick, k));
            }
            _beats.Add(failAt is { } fail
                ? new Beat(fail * interval, BeatKind.Fail, fail)
                : new Beat(Math.Max(step.Duration.TotalMilliseconds, (total - 1) * interval), BeatKind.Complete, 0));
        }
        else
        {
            int from = Math.Clamp(_progress, 1, total);
            double duration = step.RetryDuration > TimeSpan.Zero ? step.RetryDuration.TotalMilliseconds : step.Duration.TotalMilliseconds;
            int remaining = total - from;
            double first = interval / 5.0;
            double lastAt = Math.Max(first, duration - interval);
            for (int i = 0; i < remaining; i++)
            {
                double at = remaining == 1 ? first : first + (lastAt - first) * i / (remaining - 1);
                _beats.Add(new Beat(at, BeatKind.Tick, from + 1 + i));
            }
            _beats.Add(new Beat(duration, BeatKind.Complete, 0));
        }

        _beats.Sort(static (a, b) => a.At.CompareTo(b.At));
        Schedule();
    }

    private void Schedule()
    {
        if (_phase == Phase.Running && _beatIndex < _beats.Count)
        {
            double elapsed = _attemptElapsed + (Now - _segmentStart).TotalMilliseconds;
            ScheduleIn(TimeSpan.FromMilliseconds(Math.Max(0.0, _beats[_beatIndex].At - elapsed)));
        }
    }

    private void ScheduleIn(TimeSpan due)
    {
        CancelTimer();
        if (_disposed)
        {
            return;
        }
        long token = ++_timerToken;
        _timer = _scheduler.Schedule(due, () => OnTimer(token));
    }

    private void CancelTimer()
    {
        _timerToken++;
        _timer?.Dispose();
        _timer = null;
    }

    private void OnTimer(long token)
    {
        if (token != _timerToken || _disposed)
        {
            return;
        }
        _timer?.Dispose();
        _timer = null;
        var now = Now;
        if (_phase == Phase.Starting)
        {
            BeginRun(now);
            RaiseChanged();
            return;
        }
        if (_phase != Phase.Running)
        {
            return;
        }

        bool changed = false;
        while (_phase == Phase.Running && _beatIndex < _beats.Count)
        {
            double elapsed = _attemptElapsed + (now - _segmentStart).TotalMilliseconds;
            var beat = _beats[_beatIndex];
            if (beat.At > elapsed + 0.5)
            {
                break;
            }
            _beatIndex++;
            changed = true;
            var at = now - TimeSpan.FromMilliseconds(Math.Max(0.0, elapsed - beat.At));
            Apply(beat, at);
        }
        Schedule();
        if (changed)
        {
            RaiseChanged();
        }
    }

    private void Apply(Beat beat, DateTimeOffset at)
    {
        var step = CurrentStep!;
        switch (beat.Kind)
        {
            case BeatKind.Tick:
                _progress = beat.Value;
                Activity = Activity?.WithProgress(beat.Value)
                    ?? new AgentStatusActivity(step.ActiveLabel, step.Icon, beat.Value, step.ProgressTotal);
                break;
            case BeatKind.Fail:
                _stepActive += beat.At;
                _phase = Phase.Failed;
                _steps[_index] = _steps[_index] with
                {
                    State = AgentStatusStepState.Failed,
                    Label = step.FailedLabel ?? step.ActiveLabel,
                };
                Status = AgentStatusRunState.Failed;
                Activity = new AgentStatusActivity(step.Failure ?? step.FailedLabel ?? step.ActiveLabel);
                CancelTimer();
                break;
            case BeatKind.Complete:
                _stepActive += beat.At;
                _steps[_index] = _steps[_index] with
                {
                    State = AgentStatusStepState.Done,
                    Label = step.DoneLabel,
                    Duration = TimeSpan.FromMilliseconds(Math.Round(_stepActive)),
                };
                if (_index + 1 < _scenario.Steps.Count)
                {
                    BeginStep(_index + 1, at);
                }
                else
                {
                    Finish(at);
                }
                break;
        }
    }

    private void Finish(DateTimeOffset at)
    {
        CancelTimer();
        _phase = Phase.Ended;
        Status = AgentStatusRunState.Completed;
        Activity = new AgentStatusActivity(_scenario.Outcome);
        EndedAt = at;
    }

    private void RaiseChanged() => Changed?.Invoke(this, EventArgs.Empty);
}
