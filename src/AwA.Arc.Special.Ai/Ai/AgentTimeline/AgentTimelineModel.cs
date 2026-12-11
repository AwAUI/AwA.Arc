using System;
using System.Collections.Generic;

namespace AwA.Arc.Special.Ai;

/// <summary>One agent row of the normalized run.</summary>
internal sealed class AgentTimelineRowInfo
{
    public AgentTimelineRowInfo(int index, AgentTimelineAgent agent)
    {
        Index = index;
        Agent = agent;
    }

    /// <summary>The row index (0 is the orchestrator).</summary>
    public int Index { get; }

    public AgentTimelineAgent Agent { get; }

    /// <summary>The index of the row's first span in <see cref="AgentTimelineModel.Spans"/>.</summary>
    public int First { get; internal set; }

    /// <summary>How many spans the row has.</summary>
    public int Count { get; internal set; }

    /// <summary>The agent's price per million tokens, or 0 when unset.</summary>
    public double Price => Agent.Price is { } price && double.IsFinite(price) ? price : 0.0;
}

/// <summary>One span of the normalized run, with its times normalized once per data change.</summary>
internal sealed class AgentTimelineSpanInfo
{
    public AgentTimelineSpanInfo(AgentTimelineSpan span, int row)
    {
        Span = span;
        Row = row;
        Kind = span.Kind;
        Start = SafeTime(span.Start);
        IsOpen = span.IsOpen;
        End = IsOpen ? double.NaN : Math.Max(Start, SafeTime(span.End));
        IsFailed = span.Status == AgentTimelineSpanStatus.Failed;
        IsRetry = span.IsRetry;
        Tokens = Math.Max(0, span.Tokens);
        Cost = span.Cost is { } cost && double.IsFinite(cost) ? Math.Max(0.0, cost) : null;
    }

    public AgentTimelineSpan Span { get; }

    /// <summary>The index in <see cref="AgentTimelineModel.Spans"/>.</summary>
    public int Index { get; internal set; }

    public int Row { get; }

    /// <summary>The position within its row (0 = earliest).</summary>
    public int IndexInRow { get; internal set; }

    public AgentTimelineSpanKind Kind { get; }

    public double Start { get; }

    /// <summary>The end, or NaN while the span is open.</summary>
    public double End { get; }

    public bool IsOpen { get; }

    public bool IsFailed { get; }

    public bool IsRetry { get; }

    public int Tokens { get; }

    public double? Cost { get; }

    /// <summary>The handoffs that start or end at this span (indices into <see cref="AgentTimelineModel.Handoffs"/>).</summary>
    public List<int> Handoffs { get; } = [];

    /// <summary>The end used for drawing and counting: an open span runs to <paramref name="openEnd"/>.</summary>
    public double EndAt(double openEnd) => IsOpen ? Math.Max(Start, openEnd) : End;

    private static double SafeTime(double value) => double.IsFinite(value) ? Math.Max(0.0, value) : 0.0;
}

/// <summary>A handoff with its inferred (or explicit span-resolved) shape.</summary>
internal sealed class AgentTimelineHandoffInfo
{
    public AgentTimelineHandoffInfo(AgentTimelineHandoff handoff, int fromRow, int toRow, int explicitUpperSpan = -1, int explicitLowerSpan = -1)
    {
        Handoff = handoff;
        FromRow = fromRow;
        ToRow = toRow;
        At = double.IsFinite(handoff.At) ? Math.Max(0.0, handoff.At) : 0.0;
        IsDispatch = fromRow < toRow;
        UpperRow = Math.Min(fromRow, toRow);
        LowerRow = Math.Max(fromRow, toRow);
        UpperSpan = explicitUpperSpan;
        LowerSpan = explicitLowerSpan;
    }

    public AgentTimelineHandoff Handoff { get; }

    public int Index { get; internal set; }

    public int FromRow { get; }

    public int ToRow { get; }

    public double At { get; }

    /// <summary>True when work goes down a row (drops at <see cref="At"/> into the target's next span).</summary>
    public bool IsDispatch { get; }

    /// <summary>The row whose bar the vertical leaves or reaches (the dot sits on its bar's bottom edge).</summary>
    public int UpperRow { get; }

    /// <summary>The row the horizontal runs along (its color is the connector's).</summary>
    public int LowerRow { get; }

    /// <summary>The upper row's span at <see cref="At"/>, or -1.</summary>
    public int UpperSpan { get; internal set; } = -1;

    /// <summary>The lower row's span the connector meets, or -1 when there is none yet.</summary>
    public int LowerSpan { get; internal set; } = -1;
}

/// <summary>Tokens, cost and busy agents at one moment.</summary>
internal readonly record struct AgentTimelineCounts(long Tokens, double Cost, int Working);

/// <summary>A keyboard move between spans.</summary>
internal enum AgentTimelineKeyMove
{
    Previous,
    Next,
    Up,
    Down,
    First,
    Last,
}

/// <summary>
/// Normalized run for <see cref="AgentTimeline"/> (1:1 port of official <c>TKCode.Arc.AgentTimelineModel</c>,
/// extended to resolve both TKCode.Arc agent-ID handoffs and legacy AwA.Arc span-ID handoffs seamlessly).
/// </summary>
internal sealed class AgentTimelineModel
{
    private const double Epsilon = 1e-6;

    public static readonly AgentTimelineModel Empty = new([], [], [], null);

    private AgentTimelineModel(
        AgentTimelineRowInfo[] rows,
        AgentTimelineSpanInfo[] spans,
        AgentTimelineHandoffInfo[] handoffs,
        double? duration)
    {
        Rows = rows;
        Spans = spans;
        Handoffs = handoffs;

        double end = 0.0;
        for (int i = 0; i < spans.Length; i++)
        {
            var span = spans[i];
            end = Math.Max(end, span.IsOpen ? span.Start : span.End);
            HasOpenSpans |= span.IsOpen;
        }
        for (int i = 0; i < handoffs.Length; i++)
        {
            end = Math.Max(end, handoffs[i].At);
        }
        DataEnd = end;
        Duration = duration is { } d && double.IsFinite(d) && d > 0 ? Math.Max(d, 0.0) : end;
    }

    public AgentTimelineRowInfo[] Rows { get; }

    /// <summary>All spans, row by row, each row sorted stably by start.</summary>
    public AgentTimelineSpanInfo[] Spans { get; }

    /// <summary>All handoffs sorted stably by time.</summary>
    public AgentTimelineHandoffInfo[] Handoffs { get; }

    /// <summary>The latest span end (an open span's start) or handoff.</summary>
    public double DataEnd { get; }

    /// <summary>The run's length: explicit duration, or <see cref="DataEnd"/>.</summary>
    public double Duration { get; }

    /// <summary>True when any span has no end yet.</summary>
    public bool HasOpenSpans { get; }

    /// <summary>Normalizes a run (zero reflection, AOT-safe).</summary>
    public static AgentTimelineModel Build(
        IReadOnlyList<AgentTimelineAgent> agents,
        IReadOnlyList<AgentTimelineSpan> spans,
        IReadOnlyList<AgentTimelineHandoff> handoffs,
        double? duration)
    {
        var rows = new List<AgentTimelineRowInfo>(agents.Count);
        var rowOf = new Dictionary<string, int>(agents.Count, StringComparer.Ordinal);
        for (int i = 0; i < agents.Count; i++)
        {
            var agent = agents[i];
            if (agent is null || string.IsNullOrEmpty(agent.Id) || rowOf.ContainsKey(agent.Id))
            {
                continue;
            }
            rowOf[agent.Id] = rows.Count;
            rows.Add(new AgentTimelineRowInfo(rows.Count, agent));
        }

        var indexedSpans = new List<(AgentTimelineSpanInfo Info, int Order)>(spans.Count);
        for (int i = 0; i < spans.Count; i++)
        {
            var span = spans[i];
            if (span is not null && rowOf.TryGetValue(span.AgentId, out int row))
            {
                indexedSpans.Add((new AgentTimelineSpanInfo(span, row), i));
            }
        }

        indexedSpans.Sort(static (a, b) =>
        {
            int cmp = a.Info.Row.CompareTo(b.Info.Row);
            if (cmp != 0) return cmp;
            cmp = a.Info.Start.CompareTo(b.Info.Start);
            if (cmp != 0) return cmp;
            return a.Order.CompareTo(b.Order);
        });

        var sortedSpans = new AgentTimelineSpanInfo[indexedSpans.Count];
        var spanIndexById = new Dictionary<string, int>(indexedSpans.Count, StringComparer.Ordinal);
        for (int i = 0; i < indexedSpans.Count; i++)
        {
            var info = indexedSpans[i].Info;
            info.Index = i;
            sortedSpans[i] = info;
            if (!string.IsNullOrEmpty(info.Span.Id) && !spanIndexById.ContainsKey(info.Span.Id))
            {
                spanIndexById[info.Span.Id] = i;
            }
        }

        int pos = 0;
        for (int r = 0; r < rows.Count; r++)
        {
            var row = rows[r];
            row.First = pos;
            int count = 0;
            while (pos < sortedSpans.Length && sortedSpans[pos].Row == row.Index)
            {
                sortedSpans[pos].IndexInRow = count++;
                pos++;
            }
            row.Count = count;
        }

        // Resolve handoffs: supports both TKCode.Arc agent-ID handoffs AND legacy AwA.Arc span-ID handoffs.
        var indexedHandoffs = new List<(AgentTimelineHandoffInfo Info, int Order)>(handoffs.Count);
        for (int i = 0; i < handoffs.Count; i++)
        {
            var handoff = handoffs[i];
            if (handoff is null)
            {
                continue;
            }

            int fromRow = -1;
            int toRow = -1;
            int fromSpan = -1;
            int toSpan = -1;

            if (rowOf.TryGetValue(handoff.From, out int rFromAgent) && rowOf.TryGetValue(handoff.To, out int rToAgent))
            {
                fromRow = rFromAgent;
                toRow = rToAgent;
            }
            else
            {
                if (spanIndexById.TryGetValue(handoff.FromSpanId, out int sFrom))
                {
                    fromSpan = sFrom;
                    fromRow = sortedSpans[sFrom].Row;
                }
                else if (rowOf.TryGetValue(handoff.From, out int rF))
                {
                    fromRow = rF;
                }

                if (spanIndexById.TryGetValue(handoff.ToSpanId, out int sTo))
                {
                    toSpan = sTo;
                    toRow = sortedSpans[sTo].Row;
                }
                else if (rowOf.TryGetValue(handoff.To, out int rT))
                {
                    toRow = rT;
                }
            }

            if (fromRow < 0 || toRow < 0 || fromRow == toRow)
            {
                continue;
            }

            int explicitUpper = -1;
            int explicitLower = -1;
            if (fromSpan >= 0 || toSpan >= 0)
            {
                bool isDispatch = fromRow < toRow;
                explicitUpper = isDispatch ? fromSpan : toSpan;
                explicitLower = isDispatch ? toSpan : fromSpan;
            }

            indexedHandoffs.Add((new AgentTimelineHandoffInfo(handoff, fromRow, toRow, explicitUpper, explicitLower), i));
        }

        indexedHandoffs.Sort(static (a, b) =>
        {
            int cmp = a.Info.At.CompareTo(b.Info.At);
            return cmp != 0 ? cmp : a.Order.CompareTo(b.Order);
        });

        var orderedHandoffs = new AgentTimelineHandoffInfo[indexedHandoffs.Count];
        for (int i = 0; i < indexedHandoffs.Count; i++)
        {
            orderedHandoffs[i] = indexedHandoffs[i].Info;
        }

        var model = new AgentTimelineModel(rows.ToArray(), sortedSpans, orderedHandoffs, duration);
        model.Connect();
        return model;
    }

    private void Connect()
    {
        for (int i = 0; i < Handoffs.Length; i++)
        {
            var handoff = Handoffs[i];
            handoff.Index = i;
            if (handoff.UpperSpan < 0)
            {
                handoff.UpperSpan = SpanHolding(handoff.UpperRow, handoff.At);
            }
            if (handoff.LowerSpan < 0)
            {
                handoff.LowerSpan = handoff.IsDispatch
                    ? FirstStartingAtOrAfter(handoff.LowerRow, handoff.At)
                    : LastEndingAtOrBefore(handoff.LowerRow, handoff.At);
            }
            if (handoff.UpperSpan >= 0)
            {
                Spans[handoff.UpperSpan].Handoffs.Add(i);
            }
            if (handoff.LowerSpan >= 0 && handoff.LowerSpan != handoff.UpperSpan)
            {
                Spans[handoff.LowerSpan].Handoffs.Add(i);
            }
        }
    }

    /// <summary>The row's span whose [start, end) holds <paramref name="at"/>; else the last one starting at or before it; else -1.</summary>
    public int SpanHolding(int row, double at)
    {
        var info = Rows[row];
        int fallback = -1;
        for (int i = info.First; i < info.First + info.Count; i++)
        {
            var span = Spans[i];
            if (span.Start > at + Epsilon)
            {
                break;
            }
            if (span.IsOpen || at < span.End - Epsilon)
            {
                return i;
            }
            fallback = i;
        }
        return fallback;
    }

    private int FirstStartingAtOrAfter(int row, double at)
    {
        var info = Rows[row];
        for (int i = info.First; i < info.First + info.Count; i++)
        {
            if (Spans[i].Start >= at - Epsilon)
            {
                return i;
            }
        }
        return -1;
    }

    private int LastEndingAtOrBefore(int row, double at)
    {
        var info = Rows[row];
        int found = -1;
        for (int i = info.First; i < info.First + info.Count; i++)
        {
            var span = Spans[i];
            if (!span.IsOpen && span.End <= at + Epsilon)
            {
                found = i;
            }
        }
        return found;
    }

    // ---- Counters and totals ----

    /// <summary>
    /// Tokens and cost at <paramref name="t"/>: each span's tokens accrue evenly from start to end,
    /// cost likewise from explicit span cost or tokens * agent price / 1e6; plus count of agents currently
    /// thinking or calling a tool.
    /// </summary>
    public AgentTimelineCounts CountsAt(double t, double openEnd)
    {
        double tokens = 0.0;
        double cost = 0.0;
        int working = 0;
        int lastRow = -1;
        bool rowWorking = false;

        for (int i = 0; i < Spans.Length; i++)
        {
            var span = Spans[i];
            if (span.Row != lastRow)
            {
                if (rowWorking) working++;
                lastRow = span.Row;
                rowWorking = false;
            }
            double end = span.EndAt(openEnd);
            double fraction = Fraction(span.Start, end, t);
            if (fraction > 0.0)
            {
                tokens += span.Tokens * fraction;
                double spanCost = span.Cost ?? (span.Tokens * Rows[span.Row].Price / 1e6);
                cost += spanCost * fraction;
            }
            if (span.Kind != AgentTimelineSpanKind.Waiting && span.Start <= t && t < end)
            {
                rowWorking = true;
            }
        }
        if (rowWorking) working++;
        return new AgentTimelineCounts(AgentTimelineMath.RoundTokens(tokens), cost, working);
    }

    private static double Fraction(double start, double end, double t)
    {
        if (t < start) return 0.0;
        if (end <= start) return 1.0;
        return Math.Clamp((t - start) / (end - start), 0.0, 1.0);
    }

    /// <summary>The run's totals: agent count, wall length, parallel speedup (excluding waiting), tokens, and cost.</summary>
    public AgentTimelineSummary Summary(double length, double openEnd)
    {
        double busy = 0.0;
        for (int i = 0; i < Spans.Length; i++)
        {
            var span = Spans[i];
            if (span.Kind != AgentTimelineSpanKind.Waiting)
            {
                busy += Math.Max(0.0, span.EndAt(openEnd) - span.Start);
            }
        }
        var counts = CountsAt(double.MaxValue, openEnd);
        return new AgentTimelineSummary(Rows.Length, length, length > 0.0 ? busy / length : 0.0, counts.Tokens, counts.Cost);
    }

    // ---- Mounting and keyboard navigation ----

    /// <summary>A span exists on screen once the replay reaches its start.</summary>
    public bool IsMounted(int span, double t) => span >= 0 && span < Spans.Length && Spans[span].Start <= t + 1e-9;

    /// <summary>The middle of what is drawn of a span at <paramref name="t"/>.</summary>
    public double VisibleCenter(int span, double t, double openEnd)
    {
        var info = Spans[span];
        return (info.Start + Math.Max(info.Start, Math.Min(info.EndAt(openEnd), t))) * 0.5;
    }

    /// <summary>The earliest mounted span of the top-most row that has one, or -1.</summary>
    public int FirstMounted(double t)
    {
        for (int r = 0; r < Rows.Length; r++)
        {
            var row = Rows[r];
            if (row.Count > 0 && IsMounted(row.First, t))
            {
                return row.First;
            }
        }
        return -1;
    }

    /// <summary>
    /// Roving keyboard navigation across mounted spans:
    /// Left/Right stay within row (no wrap), Up/Down jump to nearest visible center in adjacent row with mounted spans,
    /// Home/End jump to first/last mounted span in the current row.
    /// </summary>
    public int Navigate(int span, AgentTimelineKeyMove move, double t, double openEnd)
    {
        if (span < 0 || span >= Spans.Length)
        {
            return FirstMounted(t);
        }
        var info = Spans[span];
        var row = Rows[info.Row];
        switch (move)
        {
            case AgentTimelineKeyMove.Previous:
                return info.IndexInRow > 0 ? span - 1 : span;
            case AgentTimelineKeyMove.Next:
                return info.IndexInRow < row.Count - 1 && IsMounted(span + 1, t) ? span + 1 : span;
            case AgentTimelineKeyMove.First:
                return row.First;
            case AgentTimelineKeyMove.Last:
            {
                int last = LastMountedInRow(row.Index, t);
                return last >= 0 ? last : span;
            }
            case AgentTimelineKeyMove.Up:
            case AgentTimelineKeyMove.Down:
            {
                int step = move == AgentTimelineKeyMove.Up ? -1 : 1;
                double center = VisibleCenter(span, t, openEnd);
                for (int r = info.Row + step; r >= 0 && r < Rows.Length; r += step)
                {
                    int best = NearestInRow(r, center, t, openEnd);
                    if (best >= 0)
                    {
                        return best;
                    }
                }
                return span;
            }
            default:
                return span;
        }
    }

    private int LastMountedInRow(int row, double t)
    {
        var info = Rows[row];
        for (int i = info.First + info.Count - 1; i >= info.First; i--)
        {
            if (IsMounted(i, t))
            {
                return i;
            }
        }
        return -1;
    }

    private int NearestInRow(int row, double center, double t, double openEnd)
    {
        var info = Rows[row];
        int best = -1;
        double distance = double.MaxValue;
        for (int i = info.First; i < info.First + info.Count; i++)
        {
            if (!IsMounted(i, t))
            {
                break;
            }
            double d = Math.Abs(VisibleCenter(i, t, openEnd) - center);
            if (d < distance - 1e-9)
            {
                distance = d;
                best = i;
            }
        }
        return best;
    }

    // ---- Pinning ----

    /// <summary>
    /// Computes the handoff path of a pinned span. Row 0 lights itself, handoffs touching it, and their other ends.
    /// Any other row lights the whole row, handoffs to/from it, and their other ends. Everything else dims.
    /// </summary>
    public void PathOf(int span, bool[] spansOn, bool[] handoffsOn)
    {
        Array.Clear(spansOn);
        Array.Clear(handoffsOn);
        if (span < 0 || span >= Spans.Length)
        {
            return;
        }

        var info = Spans[span];
        spansOn[span] = true;
        if (info.Row == 0)
        {
            for (int i = 0; i < info.Handoffs.Count; i++)
            {
                int h = info.Handoffs[i];
                handoffsOn[h] = true;
                LightEnds(Handoffs[h], spansOn);
            }
            return;
        }

        var row = Rows[info.Row];
        for (int i = row.First; i < row.First + row.Count; i++)
        {
            spansOn[i] = true;
        }
        for (int i = 0; i < Handoffs.Length; i++)
        {
            var handoff = Handoffs[i];
            if (handoff.FromRow == info.Row || handoff.ToRow == info.Row)
            {
                handoffsOn[handoff.Index] = true;
                LightEnds(handoff, spansOn);
            }
        }
    }

    private static void LightEnds(AgentTimelineHandoffInfo handoff, bool[] spansOn)
    {
        if (handoff.UpperSpan >= 0) spansOn[handoff.UpperSpan] = true;
        if (handoff.LowerSpan >= 0) spansOn[handoff.LowerSpan] = true;
    }

    /// <summary>Finds the model index of a span (by reference or ID), or -1.</summary>
    public int IndexOf(AgentTimelineSpan? span)
    {
        if (span is null) return -1;
        for (int i = 0; i < Spans.Length; i++)
        {
            if (ReferenceEquals(Spans[i].Span, span))
            {
                return i;
            }
        }
        if (!string.IsNullOrEmpty(span.Id))
        {
            for (int i = 0; i < Spans.Length; i++)
            {
                if (string.Equals(Spans[i].Span.Id, span.Id, StringComparison.Ordinal))
                {
                    return i;
                }
            }
        }
        return -1;
    }

    /// <summary>Finds the model index of a span by its string ID, or -1.</summary>
    public int IndexOfId(string? spanId)
    {
        if (string.IsNullOrEmpty(spanId)) return -1;
        for (int i = 0; i < Spans.Length; i++)
        {
            if (string.Equals(Spans[i].Span.Id, spanId, StringComparison.Ordinal))
            {
                return i;
            }
        }
        return -1;
    }
}
