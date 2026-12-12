using System;
using System.Collections.Generic;
using System.Threading;

namespace AwA.Arc.Special.Ai;

/// <summary>
/// Active summarization run for <see cref="TldrToggle"/>: manages either a deterministic clock-paced
/// simulated event queue or a thread-safe inbox drained from an async <see cref="TldrSummarizer"/>.
/// </summary>
internal sealed class TldrToggleRun
{
    private readonly object _gate = new();
    private readonly Queue<TldrStreamEvent> _asyncInbox = new();
    private readonly Random _paceRandom = new(11);

    public TldrToggleRun(int id, TldrMode mode, int length, bool isAsyncStream)
    {
        Id = id;
        Mode = mode;
        Length = length;
        IsAsyncStream = isAsyncStream;
    }

    public int Id { get; }
    public TldrMode Mode { get; }
    public int Length { get; }
    public bool IsAsyncStream { get; }
    public CancellationTokenSource Cancellation { get; } = new();

    // Simulated queue (drained deterministically by UIClock)
    public List<TldrStreamEvent>? SimulatedEvents { get; set; }
    public int SimulatedIndex { get; set; }
    public double RemainingThink { get; set; }
    public double SinceLastChunk { get; set; }
    public double NextChunkPace { get; set; } = TldrToggleToken.MinPaceSeconds;
    public bool SimulatedFail { get; set; }
    public string? SimulatedFailMessage { get; set; }

    // Async stream inbox (filled on background task, drained on UI thread)
    private bool _asyncDone;
    private string? _asyncError;

    public void EnqueueAsync(TldrStreamEvent ev)
    {
        lock (_gate)
        {
            _asyncInbox.Enqueue(ev);
        }
    }

    public void MarkAsyncDone()
    {
        lock (_gate)
        {
            _asyncDone = true;
        }
    }

    public void MarkAsyncFailed(string? message)
    {
        lock (_gate)
        {
            _asyncError = string.IsNullOrWhiteSpace(message) ? "The summary could not be made." : message;
        }
    }

    public void DrainAsync(List<TldrStreamEvent> output, out bool done, out string? error)
    {
        lock (_gate)
        {
            while (_asyncInbox.Count > 0)
            {
                output.Add(_asyncInbox.Dequeue());
            }
            done = _asyncDone;
            error = _asyncError;
        }
    }

    public double RollNextPace()
    {
        double min = TldrToggleToken.MinPaceSeconds;
        double max = TldrToggleToken.MaxPaceSeconds;
        return min + _paceRandom.NextDouble() * (max - min);
    }

    public void CancelAndDispose()
    {
        try
        {
            Cancellation.Cancel();
        }
        catch (ObjectDisposedException)
        {
        }
        try
        {
            Cancellation.Dispose();
        }
        catch (ObjectDisposedException)
        {
        }
    }
}
