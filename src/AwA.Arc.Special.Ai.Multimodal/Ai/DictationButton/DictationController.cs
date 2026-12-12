using System;
using System.Diagnostics;
using System.Threading;
using System.Threading.Tasks;

namespace AwA.Arc.Special.Ai;

/// <summary>
/// The headless state machine behind <see cref="DictationControl"/> and <see cref="DictationButton"/>:
/// idle, starting, listening, processing, then idle, or denied and error. Drives an <see cref="IDictationRecognizer"/>,
/// tracks the live <see cref="Transcript"/> and latest audio <see cref="Level"/>, enforces <see cref="MaxDuration"/>,
/// and raises events on every transition. Matches official <c>TKCode.Arc.DictationController</c> 1:1.
/// </summary>
public sealed class DictationController
{
    private IDictationRecognizer? _recognizer;
    private CancellationTokenSource? _cancel;
    private CancellationTokenSource? _limitCts;
    private IDictationSession? _session;
    private SimulatedDictationRecognizer.IDeterministicSimulationStep? _simStep;
    private int _generation;
    private long _startedAt;
    private long _stoppedAt;
    private double _clockElapsed;
    private double _level;
    private Func<long>? _customNow;

    /// <summary>Creates a controller; with no recognizer, starting fails with <see cref="DictationErrorCode.Unsupported"/>.</summary>
    public DictationController(IDictationRecognizer? recognizer = null)
    {
        _recognizer = recognizer;
    }

    /// <summary>The speech source; null makes every start fail with <see cref="DictationErrorCode.Unsupported"/>.</summary>
    public IDictationRecognizer? Recognizer
    {
        get => _recognizer;
        set => _recognizer = value;
    }

    /// <summary>How long listening may run before it stops and inserts on its own; zero or less turns the limit off.</summary>
    public TimeSpan MaxDuration { get; set; } = TimeSpan.FromSeconds(120);

    /// <summary>Where the dictation currently is.</summary>
    public DictationStatus Status { get; private set; }

    /// <summary>The live transcript of the current session (empty when idle).</summary>
    public DictationTranscript Transcript { get; private set; } = DictationTranscript.Empty;

    /// <summary>The error of a denied or failed dictation, otherwise null.</summary>
    public DictationErrorCode? Error { get; private set; }

    /// <summary>The latest input level, 0 to 1 (0 unless listening).</summary>
    public double Level => Status == DictationStatus.Listening ? Volatile.Read(ref _level) : 0.0;

    /// <summary>How long the current session has listened; stops counting when listening stops.</summary>
    public TimeSpan Elapsed
    {
        get
        {
            if (_customNow is not null)
            {
                if (_startedAt == 0)
                {
                    return TimeSpan.Zero;
                }
                long end = Status == DictationStatus.Listening ? _customNow() : _stoppedAt;
                return Stopwatch.GetElapsedTime(_startedAt, Math.Max(_startedAt, end));
            }
            if (UseExternalClock)
            {
                return TimeSpan.FromSeconds(Math.Max(0.0, _clockElapsed));
            }
            if (_startedAt == 0)
            {
                return TimeSpan.Zero;
            }
            long nowEnd = Status == DictationStatus.Listening ? Stopwatch.GetTimestamp() : _stoppedAt;
            return Stopwatch.GetElapsedTime(_startedAt, Math.Max(_startedAt, nowEnd));
        }
    }

    /// <summary>True while starting, listening, or processing.</summary>
    public bool IsActive => Status is DictationStatus.Starting or DictationStatus.Listening or DictationStatus.Processing;

    /// <summary>True when the effective recognizer only simulates speech.</summary>
    public bool IsSimulated => (_recognizer ?? DictationUnavailableRecognizer.Instance).IsSimulated;

    /// <summary>True when a component drives <see cref="Tick"/> via <see cref="AwAUI.UIClock"/> (zero background timers).</summary>
    internal bool UseExternalClock { get; set; }

    /// <summary>Optional UI-thread marshalling delegate for recognizer callbacks.</summary>
    internal Action<Action>? DispatchToUi { get; set; }

    /// <summary>Optional Stopwatch timestamp override for deterministic tests.</summary>
    internal Func<long> Now
    {
        get => _customNow ?? Stopwatch.GetTimestamp;
        set => _customNow = value;
    }

    /// <summary>True while a deterministic simulation step session is attached and unfinished.</summary>
    internal bool HasActiveSimulationStep => _simStep is { IsComplete: false };

    /// <summary>Raised on every status change.</summary>
    public event EventHandler<DictationStatusChangedEventArgs>? StatusChanged;

    /// <summary>Raised whenever the live transcript changes.</summary>
    public event EventHandler<DictationTranscriptEventArgs>? TranscriptChanged;

    /// <summary>Raised with the final text when a dictation ends with words.</summary>
    public event EventHandler<DictationCommittedEventArgs>? Committed;

    /// <summary>Raised when a dictation is cancelled; drop any live text shown.</summary>
    public event EventHandler? Cancelled;

    /// <summary>Raised when the recognizer detects the end of an utterance.</summary>
    public event EventHandler? SpeechEnded;

    /// <summary>Starts dictating from idle, denied, or error. Completes when listening has started or failed.</summary>
    public async Task StartAsync()
    {
        if (IsActive)
        {
            return;
        }
        int generation = ++_generation;
        CancelLimitTimer();
        _simStep?.Abort();
        _simStep = null;
        _cancel?.Dispose();
        var cancel = _cancel = new CancellationTokenSource();
        _session = null;
        _startedAt = 0;
        _stoppedAt = 0;
        _clockElapsed = 0.0;
        Volatile.Write(ref _level, 0.0);
        Error = null;
        SetTranscript(DictationTranscript.Empty);
        SetStatus(DictationStatus.Starting);

        var handlers = new DictationHandlers(
            t =>
            {
                if (generation == _generation && Status is DictationStatus.Listening or DictationStatus.Starting or DictationStatus.Processing)
                {
                    SetTranscript(t);
                }
            },
            level =>
            {
                if (generation == _generation)
                {
                    Volatile.Write(ref _level, level);
                }
            },
            () =>
            {
                if (generation == _generation && IsActive)
                {
                    SpeechEnded?.Invoke(this, EventArgs.Empty);
                }
            },
            code =>
            {
                if (generation == _generation && IsActive)
                {
                    Fail(code);
                }
            },
            DispatchToUi);

        var source = _recognizer ?? DictationUnavailableRecognizer.Instance;
        SimulatedDictationRecognizer? sim = source as SimulatedDictationRecognizer;
        Action<SimulatedDictationRecognizer.IDeterministicSimulationStep>? prevAttach = null;
        if (sim is not null && UseExternalClock)
        {
            prevAttach = sim.AttachStepper;
            sim.AttachStepper = step => _simStep = step;
        }

        IDictationSession session;
        try
        {
            session = await source.StartAsync(handlers, cancel.Token);
        }
        catch (DictationException e)
        {
            if (generation == _generation)
            {
                Fail(e.Code);
            }
            return;
        }
        catch (OperationCanceledException)
        {
            return;
        }
        catch (Exception)
        {
            if (generation == _generation)
            {
                Fail(DictationErrorCode.Failed);
            }
            return;
        }
        finally
        {
            if (sim is not null && UseExternalClock)
            {
                sim.AttachStepper = prevAttach;
            }
        }

        if (generation != _generation || Status != DictationStatus.Starting)
        {
            return;
        }
        _session = session;
        _startedAt = Now();
        _clockElapsed = 0.0;
        SetStatus(DictationStatus.Listening);
        if (!UseExternalClock && MaxDuration > TimeSpan.Zero)
        {
            StartLimitTimer(generation, MaxDuration);
        }
    }

    /// <summary>
    /// Stops listening and inserts: the recognizer settles the last words, then <see cref="Committed"/> carries the text.
    /// While starting, cancels instead.
    /// </summary>
    public async Task ConfirmAsync()
    {
        if (Status == DictationStatus.Starting)
        {
            Cancel();
            return;
        }
        if (Status != DictationStatus.Listening || _session is not { } session)
        {
            return;
        }
        int generation = _generation;
        CancelLimitTimer();
        _stoppedAt = Now();
        Volatile.Write(ref _level, 0.0);
        SetStatus(DictationStatus.Processing);

        string? text;
        try
        {
            text = await session.StopAsync();
        }
        catch (DictationException e)
        {
            if (generation == _generation)
            {
                Fail(e.Code);
            }
            return;
        }
        catch (OperationCanceledException)
        {
            return;
        }
        catch (Exception)
        {
            if (generation == _generation)
            {
                Fail(DictationErrorCode.Failed);
            }
            return;
        }

        if (generation != _generation || Status != DictationStatus.Processing)
        {
            return;
        }

        string final = string.IsNullOrWhiteSpace(text) ? Transcript.Text : text.Trim();
        _generation++;
        _session = null;
        _simStep = null;
        _cancel?.Dispose();
        _cancel = null;
        SetTranscript(DictationTranscript.Empty);
        SetStatus(DictationStatus.Idle);
        if (final.Length > 0)
        {
            Committed?.Invoke(this, new DictationCommittedEventArgs(final));
        }
    }

    /// <summary>Cancels a running dictation and discards its words.</summary>
    public void Cancel()
    {
        if (!IsActive)
        {
            return;
        }
        _generation++;
        CancelLimitTimer();
        if (_stoppedAt == 0 && _startedAt != 0)
        {
            _stoppedAt = Now();
        }
        var cancel = _cancel;
        _cancel = null;
        _session = null;
        _simStep?.Abort();
        _simStep = null;
        cancel?.Cancel();
        cancel?.Dispose();
        Volatile.Write(ref _level, 0.0);
        SetTranscript(DictationTranscript.Empty);
        SetStatus(DictationStatus.Idle);
        Cancelled?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>Dismisses a denied or failed state back to idle.</summary>
    public void Dismiss()
    {
        if (Status is DictationStatus.Denied or DictationStatus.Error)
        {
            Error = null;
            SetStatus(DictationStatus.Idle);
        }
    }

    /// <summary>
    /// Advances deterministic elapsed time, attached simulation session, and <see cref="MaxDuration"/> limit by
    /// <paramref name="dt"/> seconds. Called from the hosting component's <see cref="AwAUI.UIClock"/> frame loop.
    /// </summary>
    internal void Tick(double dt)
    {
        if (dt < 0.0)
        {
            dt = 0.0;
        }

        if (_simStep is { IsComplete: false } step)
        {
            step.Step(dt);
        }

        if (Status == DictationStatus.Listening && UseExternalClock)
        {
            _clockElapsed += dt;
            if (MaxDuration > TimeSpan.Zero && _clockElapsed >= MaxDuration.TotalSeconds)
            {
                _ = ConfirmAsync();
            }
        }
    }

    private void StartLimitTimer(int generation, TimeSpan limit)
    {
        CancelLimitTimer();
        var cts = _limitCts = new CancellationTokenSource();
        _ = RunLimitAsync(generation, limit, cts.Token);
    }

    private async Task RunLimitAsync(int generation, TimeSpan limit, CancellationToken token)
    {
        try
        {
            await Task.Delay(limit, token);
        }
        catch (OperationCanceledException)
        {
            return;
        }
        if (generation == _generation && Status == DictationStatus.Listening)
        {
            if (DispatchToUi is { } dispatch)
            {
                dispatch(() => _ = ConfirmAsync());
            }
            else
            {
                _ = ConfirmAsync();
            }
        }
    }

    private void CancelLimitTimer()
    {
        var cts = _limitCts;
        _limitCts = null;
        if (cts is not null)
        {
            cts.Cancel();
            cts.Dispose();
        }
    }

    private void Fail(DictationErrorCode code)
    {
        _generation++;
        CancelLimitTimer();
        if (_stoppedAt == 0 && _startedAt != 0)
        {
            _stoppedAt = Now();
        }
        var cancel = _cancel;
        _cancel = null;
        _session = null;
        _simStep?.Abort();
        _simStep = null;
        cancel?.Cancel();
        cancel?.Dispose();
        Volatile.Write(ref _level, 0.0);
        Error = code;
        SetTranscript(DictationTranscript.Empty);
        SetStatus(code == DictationErrorCode.NotAllowed ? DictationStatus.Denied : DictationStatus.Error);
    }

    private void SetStatus(DictationStatus status)
    {
        if (Status == status)
        {
            return;
        }
        Status = status;
        StatusChanged?.Invoke(this, new DictationStatusChangedEventArgs(status, Error));
    }

    private void SetTranscript(DictationTranscript transcript)
    {
        if (Transcript == transcript)
        {
            return;
        }
        Transcript = transcript;
        TranscriptChanged?.Invoke(this, new DictationTranscriptEventArgs(transcript));
    }
}
