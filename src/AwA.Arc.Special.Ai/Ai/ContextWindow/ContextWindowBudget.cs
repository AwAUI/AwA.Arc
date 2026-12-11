using System;
using System.Collections.Generic;

namespace AwA.Arc.Special.Ai;

/// <summary>One immutable arrangement of the 200-cell grid and its totals (1:1 TKCode.Arc).</summary>
internal sealed class ContextWindowLayout
{
    public ContextWindowLayout(
        long window,
        long reserve,
        double threshold,
        long[] categoryTokens,
        ContextWindowCellKind[] kinds,
        int[] categoryCells,
        int reserveCells,
        int thresholdRow)
    {
        Window = window;
        Reserve = reserve;
        Threshold = threshold;
        CategoryTokens = categoryTokens;
        Kinds = kinds;
        CategoryCells = categoryCells;
        ReserveCells = reserveCells;
        ThresholdRow = thresholdRow;

        long used = 0;
        for (int i = 0; i < categoryTokens.Length; i++)
        {
            used += categoryTokens[i];
        }
        Used = used;
        Free = Math.Max(0, window - used - reserve);

        int usedCells = 0;
        for (int i = 0; i < categoryCells.Length; i++)
        {
            usedCells += categoryCells[i];
        }
        UsedCells = usedCells;
        MessageCells = categoryCells[(int)ContextWindowCategory.Messages];
        MessageStart = usedCells - MessageCells;
    }

    public long Window { get; }
    public long Reserve { get; }
    public double Threshold { get; }
    public long[] CategoryTokens { get; }
    public ContextWindowCellKind[] Kinds { get; }
    public int[] CategoryCells { get; }
    public int ReserveCells { get; }
    public int ReserveStart => ContextWindowBudget.CellCount - ReserveCells;
    public int UsedCells { get; }
    public int FreeCells => ReserveStart - UsedCells;
    public int MessageStart { get; }
    public int MessageCells { get; }
    public int ThresholdRow { get; }
    public int ThresholdCell => ThresholdRow * ContextWindowBudget.Columns;
    public double PerCell => Window / (double)ContextWindowBudget.CellCount;
    public long Used { get; }
    public long Free { get; }
    public bool IsWarning => ContextWindowBudget.IsWarning(Used, Window, Threshold);
    public bool IsOver => ContextWindowBudget.IsOver(Used, Window, Threshold);

    public long TokensOf(ContextWindowPart part) => part switch
    {
        ContextWindowPart.Free => Free,
        ContextWindowPart.Reserve => Reserve,
        _ => CategoryTokens[(int)part],
    };

    public int CellsOf(ContextWindowPart part) => part switch
    {
        ContextWindowPart.Free => FreeCells,
        ContextWindowPart.Reserve => ReserveCells,
        _ => CategoryCells[(int)part],
    };
}

/// <summary>Outcome of folding older messages into the summary (1:1 TKCode.Arc).</summary>
internal sealed record ContextWindowCompaction(
    IReadOnlyList<ContextWindowItem> Items,
    IReadOnlyList<ContextWindowItem> Folded,
    long FoldedTokens,
    long SummaryTokens,
    ContextWindowItem? Summary,
    long Before,
    long After);

/// <summary>
/// Exact 1:1 token budget arithmetic of official <c>TKCode.Arc.ContextWindowBudget</c>:
/// fixed 200-cell (20×10) grid, cumulative rounding half away from zero, reserve counted back from
/// cell 200, threshold line on nearest row boundary, warning at 85% of threshold, and compaction
/// folding all messages except the newest <c>keep</c> into a 6% summary clamped to 4K..24K.
/// </summary>
internal static class ContextWindowBudget
{
    public const int CellCount = 200;
    public const int Columns = 20;
    public const int Rows = 10;

    /// <summary>Share of the threshold at which sends and attachments begin to warn.</summary>
    public const double WarningShare = 0.85;

    /// <summary>Default summary compression share: 6% of folded tokens.</summary>
    public const double SummaryShare = 0.06;

    public const long SummaryMinimum = 4_000;
    public const long SummaryMaximum = 24_000;

    private const double Tolerance = 1e-6;

    /// <summary>Sums tokens per category into a newly allocated 5-element array.</summary>
    public static long[] Sum(IEnumerable<ContextWindowItem> items)
    {
        var sums = new long[5];
        foreach (var item in items)
        {
            int c = (int)item.Category;
            if ((uint)c < 5u)
            {
                sums[c] += Math.Max(0, item.Tokens);
            }
        }
        return sums;
    }

    /// <summary>Zero-allocation sum into a caller-provided 5-element span.</summary>
    public static void SumInto(IReadOnlyList<ContextWindowItem> items, Span<long> sums)
    {
        sums.Clear();
        for (int i = 0; i < items.Count; i++)
        {
            var item = items[i];
            int c = (int)item.Category;
            if ((uint)c < 5u)
            {
                sums[c] += Math.Max(0, item.Tokens);
            }
        }
    }

    /// <summary>Row after which the threshold line sits: threshold cell rounded to nearest whole row (0..10).</summary>
    public static int ThresholdRow(double threshold)
    {
        long cell = ContextWindowFormat.Round(Math.Clamp(threshold, 0.0, 1.0) * CellCount);
        return (int)Math.Clamp(ContextWindowFormat.Round(cell / (double)Columns), 0, Rows);
    }

    public static bool IsWarning(long used, long window, double threshold)
        => window > 0 && used >= WarningShare * threshold * window - Tolerance;

    public static bool IsOver(long used, long window, double threshold)
        => window > 0 && used >= threshold * window - Tolerance;

    public static long DefaultSummary(long foldedTokens)
        => Math.Clamp(ContextWindowFormat.Round(SummaryShare * foldedTokens), SummaryMinimum, SummaryMaximum);

    /// <summary>Computes the 200-cell layout using cumulative half-away-from-zero rounding.</summary>
    public static ContextWindowLayout Compute(long window, long reserve, double threshold, ReadOnlySpan<long> categoryTokens)
    {
        window = Math.Max(0, window);
        reserve = Math.Clamp(reserve, 0, window);
        var kinds = new ContextWindowCellKind[CellCount];
        var categoryCells = new int[5];
        var tokensCopy = new long[5];
        for (int c = 0; c < 5 && c < categoryTokens.Length; c++)
        {
            tokensCopy[c] = Math.Max(0, categoryTokens[c]);
        }

        double perCell = window / (double)CellCount;
        int reserveCells = perCell > 0.0
            ? (int)Math.Clamp(ContextWindowFormat.Round(reserve / perCell), 0, CellCount)
            : 0;
        int reserveStart = CellCount - reserveCells;
        int thresholdRow = ThresholdRow(threshold);
        int thresholdCell = thresholdRow * Columns;

        long running = 0;
        int boundary = 0;
        for (int c = 0; c < 5; c++)
        {
            running += tokensCopy[c];
            int next = perCell > 0.0
                ? (int)Math.Clamp(ContextWindowFormat.Round(running / perCell), 0, reserveStart)
                : 0;
            if (next < boundary) next = boundary;
            for (int i = boundary; i < next; i++)
            {
                kinds[i] = (ContextWindowCellKind)c;
            }
            categoryCells[c] = next - boundary;
            boundary = next;
        }
        for (int i = boundary; i < reserveStart; i++)
        {
            kinds[i] = i >= thresholdCell ? ContextWindowCellKind.FreeAfter : ContextWindowCellKind.Free;
        }
        for (int i = reserveStart; i < CellCount; i++)
        {
            kinds[i] = ContextWindowCellKind.Reserve;
        }
        return new ContextWindowLayout(window, reserve, threshold, tokensCopy, kinds, categoryCells, reserveCells, thresholdRow);
    }

    public static ContextWindowLayout Compute(long window, long reserve, double threshold, long[] categoryTokens)
        => Compute(window, reserve, threshold, (ReadOnlySpan<long>)categoryTokens);

    /// <summary>First cell index whose kind changed between two arrangements, or -1 if identical.</summary>
    public static int FirstChange(ContextWindowCellKind[]? before, ContextWindowCellKind[] after)
    {
        if (before is null) return 0;
        for (int i = 0; i < CellCount; i++)
        {
            if (before[i] != after[i]) return i;
        }
        return -1;
    }

    /// <summary>Count of messages that compaction would fold (all but the newest <paramref name="keep"/>).</summary>
    public static int FoldableCount(IReadOnlyList<ContextWindowItem> items, int keep)
    {
        int messages = 0;
        for (int i = 0; i < items.Count; i++)
        {
            if (items[i].Category == ContextWindowCategory.Messages) messages++;
        }
        return Math.Max(0, messages - Math.Max(0, keep));
    }

    /// <summary>
    /// Folds every message except the newest <paramref name="keep"/> into the summary (accumulating into
    /// an existing Summary item if one exists, otherwise inserting right before the first kept message).
    /// Returns null if nothing can be folded.
    /// </summary>
    public static ContextWindowCompaction? Compact(
        IReadOnlyList<ContextWindowItem> items,
        int keep,
        Func<IReadOnlyList<ContextWindowItem>, long>? summarizer,
        string summaryLabel)
    {
        int foldCount = FoldableCount(items, keep);
        if (foldCount <= 0) return null;

        var folded = new List<ContextWindowItem>(foldCount);
        var foldedIndices = new bool[items.Count];
        long before = 0;
        long foldedTokens = 0;
        int lastSummary = -1;

        for (int i = 0; i < items.Count; i++)
        {
            var item = items[i];
            long tok = Math.Max(0, item.Tokens);
            before += tok;
            if (item.Category == ContextWindowCategory.Messages && folded.Count < foldCount)
            {
                folded.Add(item);
                foldedIndices[i] = true;
                foldedTokens += tok;
            }
            if (item.Category == ContextWindowCategory.Summary)
            {
                lastSummary = i;
            }
        }

        long summaryTokens = Math.Max(0, summarizer?.Invoke(folded) ?? DefaultSummary(foldedTokens));
        var result = new List<ContextWindowItem>(items.Count - foldCount + 1);
        ContextWindowItem? summary = null;

        for (int i = 0; i < items.Count; i++)
        {
            if (foldedIndices[i]) continue;
            var item = items[i];
            if (i == lastSummary)
            {
                summary = new ContextWindowItem(item.Id, item.Label, ContextWindowCategory.Summary, Math.Max(0, item.Tokens) + summaryTokens);
                result.Add(summary);
                continue;
            }
            if (lastSummary < 0 && summary is null && item.Category == ContextWindowCategory.Messages)
            {
                summary = new ContextWindowItem("summary", summaryLabel, ContextWindowCategory.Summary, summaryTokens);
                result.Add(summary);
            }
            result.Add(item);
        }

        if (summary is null)
        {
            summary = new ContextWindowItem("summary", summaryLabel, ContextWindowCategory.Summary, summaryTokens);
            result.Add(summary);
        }

        long after = before - foldedTokens + summaryTokens;
        return new ContextWindowCompaction(result, folded, foldedTokens, summaryTokens, summary, before, after);
    }
}
