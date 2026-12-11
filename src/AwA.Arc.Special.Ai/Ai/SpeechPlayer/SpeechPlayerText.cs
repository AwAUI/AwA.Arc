using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace AwA.Arc.Special.Ai;

/// <summary>One word of a paragraph: where it is in the paragraph's text.</summary>
internal readonly record struct SpeechPlayerWord(int Start, int Length);

/// <summary>One paragraph of the reply: its text, its words, and the index of its first word in the whole reply.</summary>
internal sealed class SpeechPlayerParagraphText(string text, int wordOffset, IReadOnlyList<SpeechPlayerWord> words)
{
    public string Text { get; } = text;

    public int WordOffset { get; } = wordOffset;

    public IReadOnlyList<SpeechPlayerWord> Words { get; } = words;
}

/// <summary>
/// The reply as the player reads it: blank lines split paragraphs and every whitespace-separated word is one highlight
/// step, numbered across the whole reply (so the numbering matches a provider's per-word timings for the same text).
/// Mirrors official <c>TKCode.Arc.SpeechPlayerText</c> 1:1.
/// </summary>
internal sealed partial class SpeechPlayerText
{
    public static readonly SpeechPlayerText Empty = new([], []);

    private readonly string _spoken;

    private SpeechPlayerText(IReadOnlyList<SpeechPlayerParagraphText> paragraphs, IReadOnlyList<string> words)
    {
        Paragraphs = paragraphs;
        Words = words;
        if (paragraphs.Count == 0)
        {
            _spoken = string.Empty;
        }
        else if (paragraphs.Count == 1)
        {
            _spoken = paragraphs[0].Text;
        }
        else
        {
            var sb = new StringBuilder();
            for (int i = 0; i < paragraphs.Count; i++)
            {
                if (i > 0) sb.Append("\n\n");
                sb.Append(paragraphs[i].Text);
            }
            _spoken = sb.ToString();
        }
    }

    public IReadOnlyList<SpeechPlayerParagraphText> Paragraphs { get; }

    /// <summary>Every word of the reply in reading order.</summary>
    public IReadOnlyList<string> Words { get; }

    /// <summary>The text exactly as it is spoken: the paragraphs joined by blank lines.</summary>
    public string Spoken => _spoken;

    [GeneratedRegex(@"\r?\n[ \t]*(?:\r?\n[ \t]*)+")]
    private static partial Regex BlankLines();

    public static SpeechPlayerText Parse(string? text)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return Empty;
        }

        var paragraphs = new List<SpeechPlayerParagraphText>();
        var all = new List<string>();
        foreach (string raw in BlankLines().Split(text))
        {
            string paragraph = raw.Trim();
            if (paragraph.Length == 0)
            {
                continue;
            }
            var words = new List<SpeechPlayerWord>();
            int offset = all.Count;
            int i = 0;
            while (i < paragraph.Length)
            {
                while (i < paragraph.Length && char.IsWhiteSpace(paragraph[i]))
                {
                    i++;
                }
                int start = i;
                while (i < paragraph.Length && !char.IsWhiteSpace(paragraph[i]))
                {
                    i++;
                }
                if (i > start)
                {
                    words.Add(new SpeechPlayerWord(start, i - start));
                    all.Add(paragraph.Substring(start, i - start));
                }
            }
            paragraphs.Add(new SpeechPlayerParagraphText(paragraph, offset, words));
        }

        return paragraphs.Count == 0 ? Empty : new SpeechPlayerText(paragraphs, all);
    }

    /// <summary>
    /// The word spoken at <paramref name="seconds"/>: the last word that has started (−1 before the first).
    /// Binary search, so a frame costs O(log n).
    /// </summary>
    public static int WordAt(IReadOnlyList<SpeechWordTiming> timings, double seconds)
    {
        int lo = 0;
        int hi = timings.Count - 1;
        int found = -1;
        while (lo <= hi)
        {
            int mid = (lo + hi) >> 1;
            if (timings[mid].Start.TotalSeconds <= seconds + 1e-9)
            {
                found = mid;
                lo = mid + 1;
            }
            else
            {
                hi = mid - 1;
            }
        }
        return found;
    }

    /// <summary>"0:04", "1:05", "1:02:09" from whole seconds.</summary>
    public static string Clock(double seconds)
    {
        long whole = (long)Math.Max(0.0, Math.Floor((double.IsFinite(seconds) ? seconds : 0.0) + 1e-6));
        long h = whole / 3600;
        long m = (whole / 60) % 60;
        long s = whole % 60;
        return h > 0
            ? FormattableString.Invariant($"{h}:{m:00}:{s:00}")
            : FormattableString.Invariant($"{m}:{s:00}");
    }

    /// <summary>"-0:18", "-1:05" remaining countdown from elapsed and total seconds.</summary>
    public static string RemainingClock(double seconds, double duration)
    {
        double rem = Math.Max(0.0, (double.IsFinite(duration) ? duration : 0.0) - (double.IsFinite(seconds) ? seconds : 0.0));
        return "-" + Clock(Math.Ceiling(rem - 1e-6));
    }
}
