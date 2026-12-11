using System;
using System.Collections.Generic;

namespace AwA.Arc.Special.Ai;

/// <summary>
/// Pure word-chunk streaming engine for <see cref="MeetingSummary"/> (exact 1:1 port of <c>TKCode.Arc.MeetingSummaryStream</c>):
/// lines are revealed in order, 3 to 8 whole words per 34 ms tick, sized when the stream starts so the full notes take
/// ~1.5 seconds. Targets can change mid-stream (live <c>IAsyncEnumerable</c> summarizer snapshots): matching prefixes keep
/// streaming while diverged lines cut back to the shared prefix.
/// </summary>
internal sealed class MeetingSummaryStream
{
    /// <summary>Time between two word chunks (34 ms).</summary>
    public static readonly TimeSpan Interval = TimeSpan.FromMilliseconds(34);

    /// <summary>Target total streaming budget (~1.5 s).</summary>
    public static readonly TimeSpan Budget = TimeSpan.FromMilliseconds(1500);

    /// <summary>Minimum words revealed per tick.</summary>
    public const int MinWords = 3;

    /// <summary>Maximum words revealed per tick.</summary>
    public const int MaxWords = 8;

    private readonly List<string> _targets = [];
    private readonly List<int> _shown = [];
    private int _chunk = MinWords;

    /// <summary>Number of tracked lines.</summary>
    public int Count => _targets.Count;

    /// <summary>Words revealed per tick for the active stream.</summary>
    public int ChunkWords => _chunk;

    /// <summary>True when every line is completely revealed.</summary>
    public bool IsDone
    {
        get
        {
            for (int i = 0; i < _targets.Count; i++)
            {
                if (_shown[i] < _targets[i].Length)
                {
                    return false;
                }
            }
            return true;
        }
    }

    /// <summary>Character count currently revealed for line <paramref name="index"/>.</summary>
    public int Shown(int index) => _shown[index];

    /// <summary>Text currently revealed for line <paramref name="index"/>.</summary>
    public string ShownText(int index) => _targets[index][.._shown[index]];

    /// <summary>True when line <paramref name="index"/> has finished streaming.</summary>
    public bool IsLineDone(int index) => _shown[index] >= _targets[index].Length;

    /// <summary>Resets all lines to empty and computes <see cref="ChunkWords"/> from total word count.</summary>
    public void Start(IReadOnlyList<string> targets)
    {
        _targets.Clear();
        _shown.Clear();
        int words = 0;
        for (int i = 0; i < targets.Count; i++)
        {
            string t = targets[i] ?? string.Empty;
            _targets.Add(t);
            _shown.Add(0);
            words += CountWords(t);
        }
        int ticks = Math.Max(1, (int)(Budget.TotalMilliseconds / Interval.TotalMilliseconds));
        _chunk = Math.Clamp((int)Math.Ceiling(words / (double)ticks), MinWords, MaxWords);
    }

    /// <summary>Reveals every line in full immediately.</summary>
    public void Finish()
    {
        for (int i = 0; i < _targets.Count; i++)
        {
            _shown[i] = _targets[i].Length;
        }
    }

    /// <summary>
    /// Updates target texts mid-stream. Lines preserving their already-shown prefix continue seamlessly;
    /// diverged lines cut back to the shared prefix; new lines start empty; removed trailing lines are dropped.
    /// </summary>
    public void Retarget(IReadOnlyList<string> targets)
    {
        for (int i = 0; i < targets.Count; i++)
        {
            string next = targets[i] ?? string.Empty;
            if (i == _targets.Count)
            {
                _targets.Add(next);
                _shown.Add(0);
                continue;
            }
            int shown = _shown[i];
            if (shown > next.Length || string.CompareOrdinal(_targets[i], 0, next, 0, shown) != 0)
            {
                shown = SharedPrefix(_targets[i].AsSpan(0, Math.Min(shown, _targets[i].Length)), next);
            }
            _targets[i] = next;
            _shown[i] = shown;
        }
        if (_targets.Count > targets.Count)
        {
            _targets.RemoveRange(targets.Count, _targets.Count - targets.Count);
            _shown.RemoveRange(targets.Count, _shown.Count - targets.Count);
        }
    }

    /// <summary>
    /// Advances by one tick, revealing up to <see cref="ChunkWords"/> whole words in line order.
    /// Returns the list of (lineIndex, appendedChunk) pairs.
    /// </summary>
    public List<(int Line, string Text)> Tick()
    {
        var added = new List<(int Line, string Text)>(2);
        int words = _chunk;
        for (int i = 0; i < _targets.Count && words > 0; i++)
        {
            string target = _targets[i];
            int start = _shown[i];
            if (start >= target.Length)
            {
                continue;
            }
            int end = start;
            while (words > 0 && end < target.Length)
            {
                end = NextWordEnd(target, end);
                words--;
            }
            _shown[i] = end;
            added.Add((i, target[start..end]));
        }
        return added;
    }

    /// <summary>Counts non-whitespace word runs in <paramref name="text"/>.</summary>
    public static int CountWords(string text)
    {
        int count = 0;
        bool inWord = false;
        for (int i = 0; i < text.Length; i++)
        {
            if (char.IsWhiteSpace(text[i]))
            {
                inWord = false;
            }
            else if (!inWord)
            {
                inWord = true;
                count++;
            }
        }
        return count;
    }

    private static int NextWordEnd(string text, int from)
    {
        int i = from;
        while (i < text.Length && char.IsWhiteSpace(text[i])) i++;
        while (i < text.Length && !char.IsWhiteSpace(text[i])) i++;
        while (i < text.Length && char.IsWhiteSpace(text[i])) i++;
        return i;
    }

    private static int SharedPrefix(ReadOnlySpan<char> a, string b)
    {
        int n = Math.Min(a.Length, b.Length);
        int i = 0;
        while (i < n && a[i] == b[i]) i++;
        return i;
    }
}
