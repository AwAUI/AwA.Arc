using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using AwAUI;
using AwAUI.UI;

namespace AwA.Arc.Special.Ai;

/// <summary>Waits for the runner and the simulation; backed by <see cref="UIClock"/> in AwAUI.</summary>
internal interface IEnrichColumnClock
{
    /// <summary>Completes after <paramref name="delay"/>, or cancels with <paramref name="token"/>.</summary>
    Task Delay(TimeSpan delay, CancellationToken token);

    /// <summary>Number of currently pending scheduled timers.</summary>
    int ActiveDelayCount { get; }
}

/// <summary>
/// <see cref="UIClock"/>-backed delay clock so stagger and simulation steps advance deterministically
/// with the UI frame clock and leave zero idle timers when cancelled or settled.
/// </summary>
internal sealed class EnrichColumnUIClock : IEnrichColumnClock
{
    private readonly Func<UIClock?> _getClock;
    private int _activeDelays;

    public EnrichColumnUIClock(Func<UIClock?> getClock)
    {
        _getClock = getClock;
    }

    public int ActiveDelayCount => Volatile.Read(ref _activeDelays);

    public Task Delay(TimeSpan delay, CancellationToken token)
    {
        if (token.IsCancellationRequested)
        {
            return Task.FromCanceled(token);
        }
        if (delay <= TimeSpan.Zero)
        {
            return Task.CompletedTask;
        }
        var clock = _getClock();
        if (clock is null)
        {
            return Task.CompletedTask;
        }

        // Do NOT use RunContinuationsAsynchronously: resuming synchronously on the UI clock tick
        // keeps UI mutations on the UI thread and makes deterministic clock stepping exact.
        var tcs = new TaskCompletionSource(TaskCreationOptions.None);
        Interlocked.Increment(ref _activeDelays);

        IDisposable? handle = null;
        CancellationTokenRegistration reg = default;
        int finished = 0;

        void Complete(bool canceled)
        {
            if (Interlocked.Exchange(ref finished, 1) != 0)
            {
                return;
            }
            Interlocked.Decrement(ref _activeDelays);
            handle?.Dispose();
            reg.Dispose();
            if (canceled)
            {
                tcs.TrySetCanceled(token);
            }
            else
            {
                tcs.TrySetResult();
            }
        }

        handle = clock.Schedule(delay, () => Complete(canceled: false));
        if (token.CanBeCanceled)
        {
            reg = token.Register(() => Complete(canceled: true));
        }

        return tcs.Task;
    }
}

/// <summary>Why a run settled.</summary>
internal enum EnrichColumnSettle
{
    Finished,
    Stopped,
}

/// <summary>
/// Run engine of <see cref="EnrichColumn"/>, matching official <c>TKCode.Arc.EnrichColumnRunner</c> 1:1:
/// one queue of row IDs, at most <see cref="Concurrency"/> workers starting <see cref="Stagger"/> (140 ms) apart
/// so the column fills top to bottom, per-cell linked cancellation, and snapshot restoration on <see cref="Stop"/>.
/// </summary>
internal sealed class EnrichColumnRunner
{
    public static readonly TimeSpan Stagger = EnrichColumnTokens.WorkerStagger;

    private readonly Dictionary<string, EnrichColumnCell> _cells = new(StringComparer.Ordinal);
    private readonly Dictionary<string, EnrichColumnCell> _before = new(StringComparer.Ordinal);
    private readonly Dictionary<string, CancellationTokenSource> _running = new(StringComparer.Ordinal);
    private readonly Queue<string> _queue = new();
    private readonly Func<IReadOnlyList<EnrichColumnRow>> _rows;
    private readonly Func<EnrichColumnDefinition> _column;
    private readonly Func<EnrichColumnRow, EnrichColumnContext, Task<EnrichColumnResult>> _enrich;
    private readonly Func<string> _unknownError;
    private CancellationTokenSource? _run;
    private int _workers;
    private int _generation;

    public EnrichColumnRunner(
        Func<IReadOnlyList<EnrichColumnRow>> rows,
        Func<EnrichColumnDefinition> column,
        Func<EnrichColumnRow, EnrichColumnContext, Task<EnrichColumnResult>> enrich,
        Func<string> unknownError,
        IEnrichColumnClock clock)
    {
        _rows = rows;
        _column = column;
        _enrich = enrich;
        _unknownError = unknownError;
        Clock = clock;
    }

    public event Action<EnrichColumnRow, EnrichColumnCell>? CellChanged;
    public event Action<int>? Started;
    public event Action<EnrichColumnSettle>? Settled;

    public int Concurrency { get; set; } = 2;
    public IEnrichColumnClock Clock { get; set; }
    public bool IsRunning => _queue.Count > 0 || _running.Count > 0 || _workers > 0;
    public int Workers => _workers;

    public EnrichColumnCell Get(string id) =>
        _cells.TryGetValue(id, out var cell) ? cell : EnrichColumnCell.Idle;

    public IReadOnlyDictionary<string, EnrichColumnCell> Snapshot()
    {
        var rows = _rows();
        var map = new Dictionary<string, EnrichColumnCell>(rows.Count, StringComparer.Ordinal);
        for (int i = 0; i < rows.Count; i++)
        {
            var row = rows[i];
            map[row.Id] = Get(row.Id);
        }
        return map;
    }

    public void Seed(IReadOnlyDictionary<string, EnrichColumnCell>? cells)
    {
        if (cells is null)
        {
            return;
        }
        foreach (var (id, cell) in cells)
        {
            _cells[id] = cell.Status is EnrichColumnCellStatus.Queued or EnrichColumnCellStatus.Running
                ? EnrichColumnCell.Idle
                : cell;
        }
    }

    public void RunAll()
    {
        CancelAll(restore: false);
        var rows = _rows();
        for (int i = 0; i < rows.Count; i++)
        {
            Enqueue(rows[i]);
        }
        if (_queue.Count == 0)
        {
            return;
        }
        Started?.Invoke(_queue.Count);
        StartWorkers();
    }

    public void RunRow(string id)
    {
        var row = Find(id);
        if (row is null)
        {
            return;
        }
        var status = Get(id).Status;
        if (status is EnrichColumnCellStatus.Queued or EnrichColumnCellStatus.Running)
        {
            return;
        }
        bool fresh = !IsRunning;
        Enqueue(row);
        if (fresh)
        {
            Started?.Invoke(1);
        }
        StartWorkers();
    }

    public void RetryFailed()
    {
        var rows = _rows();
        bool fresh = !IsRunning;
        int queued = 0;
        for (int i = 0; i < rows.Count; i++)
        {
            var row = rows[i];
            if (Get(row.Id).Status == EnrichColumnCellStatus.Failed)
            {
                Enqueue(row);
                queued++;
            }
        }
        if (queued == 0)
        {
            return;
        }
        if (fresh)
        {
            Started?.Invoke(queued);
        }
        StartWorkers();
    }

    public void Stop()
    {
        if (!IsRunning)
        {
            return;
        }
        CancelAll(restore: true);
        Settled?.Invoke(EnrichColumnSettle.Stopped);
    }

    public void Reset()
    {
        CancelAll(restore: false);
        _cells.Clear();
        _before.Clear();
    }

    private void CancelAll(bool restore)
    {
        _generation++;
        _run?.Cancel();
        _run?.Dispose();
        _run = null;
        _workers = 0;
        foreach (var cts in _running.Values)
        {
            cts.Cancel();
        }
        _running.Clear();
        _queue.Clear();
        if (!restore)
        {
            _before.Clear();
            return;
        }
        var rows = _rows();
        for (int i = 0; i < rows.Count; i++)
        {
            var row = rows[i];
            var cell = Get(row.Id);
            if (cell.Status is EnrichColumnCellStatus.Queued or EnrichColumnCellStatus.Running)
            {
                Set(row, _before.TryGetValue(row.Id, out var before) ? before : EnrichColumnCell.Idle);
            }
        }
        _before.Clear();
    }

    private void Enqueue(EnrichColumnRow row)
    {
        var current = Get(row.Id);
        _before[row.Id] = current;
        _queue.Enqueue(row.Id);
        Set(row, EnrichColumnCell.Queued(current.Attempt));
    }

    private void StartWorkers()
    {
        _run ??= new CancellationTokenSource();
        var runToken = _run.Token;
        int gen = _generation;
        int limit = Math.Max(1, Concurrency);
        int wanted = Math.Min(limit, _queue.Count + _workers);
        int started = 0;
        while (_workers < wanted && _queue.Count > 0 && !runToken.IsCancellationRequested && gen == _generation)
        {
            _workers++;
            _ = Work(Stagger * started, runToken, gen);
            started++;
        }
    }

    private async Task Work(TimeSpan delay, CancellationToken token, int generation)
    {
        try
        {
            if (delay > TimeSpan.Zero)
            {
                await Clock.Delay(delay, token);
            }
            while (!token.IsCancellationRequested && _queue.Count > 0)
            {
                string id = _queue.Dequeue();
                var row = Find(id);
                if (row is null)
                {
                    _before.Remove(id);
                    continue;
                }
                await RunOne(row, token);
            }
        }
        catch (OperationCanceledException)
        {
        }

        if (generation != _generation)
        {
            return;
        }

        _workers--;
        if (_workers == 0 && _running.Count == 0 && _queue.Count == 0)
        {
            _run?.Dispose();
            _run = null;
            _before.Clear();
            Settled?.Invoke(EnrichColumnSettle.Finished);
        }
    }

    private async Task RunOne(EnrichColumnRow row, CancellationToken token)
    {
        int attempt = Get(row.Id).Attempt + 1;
        using var cts = CancellationTokenSource.CreateLinkedTokenSource(token);
        _running[row.Id] = cts;
        Set(row, EnrichColumnCell.Running(attempt));

        var context = new EnrichColumnContext(row, _column(), attempt, cts.Token, text =>
        {
            if (!cts.IsCancellationRequested
                && Get(row.Id) is { Status: EnrichColumnCellStatus.Running } running
                && !string.Equals(running.Activity, text, StringComparison.Ordinal))
            {
                Set(row, EnrichColumnCell.Running(attempt, text));
            }
        });

        EnrichColumnCell? settled = null;
        try
        {
            var result = await _enrich(row, context);
            if (!cts.IsCancellationRequested)
            {
                if (result is not null && !string.IsNullOrEmpty(result.Error))
                {
                    settled = EnrichColumnCell.Failed(result.Error, attempt);
                }
                else
                {
                    settled = EnrichColumnCell.Done(
                        result?.Value ?? string.Empty,
                        result?.ResolveSource(),
                        attempt);
                }
            }
        }
        catch (OperationCanceledException) when (cts.IsCancellationRequested)
        {
        }
        catch (Exception ex)
        {
            if (!cts.IsCancellationRequested)
            {
                string message = ex is AggregateException { InnerException: { } inner } ? inner.Message : ex.Message;
                settled = EnrichColumnCell.Failed(
                    string.IsNullOrWhiteSpace(message) ? _unknownError() : message,
                    attempt);
            }
        }

        if (_running.TryGetValue(row.Id, out var mine) && ReferenceEquals(mine, cts))
        {
            _running.Remove(row.Id);
        }

        if (settled is not null)
        {
            _before.Remove(row.Id);
            Set(row, settled);
        }
    }

    private EnrichColumnRow? Find(string id)
    {
        var rows = _rows();
        for (int i = 0; i < rows.Count; i++)
        {
            if (string.Equals(rows[i].Id, id, StringComparison.Ordinal))
            {
                return rows[i];
            }
        }
        return null;
    }

    private void Set(EnrichColumnRow row, EnrichColumnCell cell)
    {
        _cells[row.Id] = cell;
        CellChanged?.Invoke(row, cell);
    }
}
