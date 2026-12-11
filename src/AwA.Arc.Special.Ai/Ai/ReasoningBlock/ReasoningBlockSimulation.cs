using System;

namespace AwA.Arc.Special.Ai;

/// <summary>
/// Plays a reasoning string into a <see cref="ReasoningBlock"/> the way a model streams it, for demos, prototypes,
/// and deterministic tests (1:1 port of <c>TKCode.Arc.ReasoningBlockSimulation</c>):
/// the block thinks, the seconds count, and <see cref="Reasoning"/> arrives three words every 45 ms;
/// then the block finishes with the exact time it took.
/// </summary>
public sealed class ReasoningBlockSimulation
{
    /// <summary>Words that arrive per tick.</summary>
    public const int WordsPerTick = 3;

    /// <summary>Seconds between ticks (45 ms).</summary>
    public const double TickSeconds = 0.045;

    private string[] _words = [];
    private int _shown;
    private double _sinceTick;
    private double _elapsed;
    private string _text = string.Empty;
    private ReasoningStatus _status = ReasoningStatus.Done;
    private bool _started;

    /// <summary>Creates a simulation with no reasoning; set <see cref="Reasoning"/>.</summary>
    public ReasoningBlockSimulation()
    {
    }

    /// <summary>Creates a simulation seeded with <paramref name="reasoning"/>.</summary>
    public ReasoningBlockSimulation(string? reasoning)
    {
        Reasoning = reasoning;
    }

    /// <summary>Creates a simulation pre-loaded with the official 4-step Stripe webhook reasoning.</summary>
    public static ReasoningBlockSimulation CreateDefault(string? reasoning = null)
        => new(reasoning ?? ReasoningBlockText.DefaultReasoning);

    /// <summary>
    /// The whole reasoning to stream, formatted as <see cref="ReasoningBlock.Reasoning"/> reads it
    /// (blank lines split paragraphs, <c>**Heading**</c> or <c>## Heading</c> starts a step).
    /// Changes take effect the next time <see cref="Restart"/> is called.
    /// </summary>
    public string? Reasoning { get; set; }

    /// <summary>Current simulated status: <see cref="ReasoningStatus.Thinking"/> while streaming, then Done or Stopped.</summary>
    public ReasoningStatus Status => _status;

    /// <summary>The reasoning streamed so far.</summary>
    public string Text => _text;

    /// <summary>How long the simulated model has thought.</summary>
    public TimeSpan Elapsed => TimeSpan.FromSeconds(_elapsed);

    /// <summary>Whether the simulation has started at least once.</summary>
    public bool HasStarted => _started;

    /// <summary>Whether the simulation is actively streaming.</summary>
    public bool IsPlaying => _status == ReasoningStatus.Thinking;

    /// <summary>Raised when the streamed text, status, or whole-second count changes.</summary>
    public event EventHandler? Changed;

    /// <summary>Raised once the last word has arrived and the simulated model finishes thinking.</summary>
    public event EventHandler? Finished;

    /// <summary>Starts over: status becomes Thinking, text clears, and words stream from the beginning.</summary>
    public void Restart()
    {
        _words = string.IsNullOrEmpty(Reasoning) ? [] : Reasoning.Split(' ');
        _shown = 0;
        _sinceTick = 0.0;
        _elapsed = 0.0;
        _text = string.Empty;
        _status = ReasoningStatus.Thinking;
        _started = true;
        Changed?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>Stops in place: status becomes <see cref="ReasoningStatus.Stopped"/> and streamed text is preserved.</summary>
    public void Stop()
    {
        if (_status != ReasoningStatus.Thinking)
        {
            return;
        }
        _status = ReasoningStatus.Stopped;
        Changed?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>
    /// Advances the simulation by <paramref name="time"/>; returns whether anything on screen changed.
    /// The thinking time stops at the exact tick that finishes, regardless of how much extra time was passed.
    /// </summary>
    public bool Advance(TimeSpan time)
    {
        if (_status != ReasoningStatus.Thinking || time <= TimeSpan.Zero)
        {
            return false;
        }
        long second = (long)_elapsed;
        double remaining = time.TotalSeconds;
        bool changed = false;

        while (remaining > 0.0 && _status == ReasoningStatus.Thinking)
        {
            double step = Math.Min(remaining, TickSeconds - _sinceTick);
            remaining -= step;
            _elapsed += step;
            _sinceTick += step;
            if (_sinceTick < TickSeconds - 1e-9)
            {
                continue;
            }
            _sinceTick = 0.0;
            changed = true;
            if (_shown >= _words.Length)
            {
                _status = ReasoningStatus.Done;
            }
            else
            {
                _shown = Math.Min(_words.Length, _shown + WordsPerTick);
                _text = string.Join(' ', _words, 0, _shown);
            }
        }

        changed |= (long)_elapsed != second;
        if (changed)
        {
            Changed?.Invoke(this, EventArgs.Empty);
        }
        if (_status == ReasoningStatus.Done)
        {
            Finished?.Invoke(this, EventArgs.Empty);
        }
        return changed;
    }
}
