using System;
using System.Collections.Generic;
using AwA.Arc.Primitives;
using AwAUI.UI;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc;

/// <summary>Diff strategy used by <see cref="TextMorph"/> to match stable runs across text updates.</summary>
public enum TextMorphMatching
{
    /// <summary>Word-level occurrence matching via <see cref="WordDiff.Compute"/>.</summary>
    Occurrence,

    /// <summary>Shared prefix and suffix runs (&gt;= 2 characters) with per-character staggered blur-morph on the replaced middle segment.</summary>
    PrefixSuffix,
}

/// <summary>
/// P4 blur-morph text component: preserves unchanged prefix/suffix/word runs stably in inherited text color
/// and animates newly inserted characters/segments in with Arc's 16ms staggered blur-swap motion (capped at 100ms).
/// </summary>
public sealed partial class TextMorph : Component
{
    private const int CharStaggerMs = 16;
    private const int MaxCharStaggerMs = 100;
    private const int WordStaggerMs = 24;
    private const int BaseSettleMs = 280;
    private const int MaxSettleMs = 560;

    private readonly State<IReadOnlyList<WordDiffSegment>?> _segments = new((IReadOnlyList<WordDiffSegment>?)null);
    private readonly State<int> _generation = new(0);
    private string? _lastText;
    private string? _segmentsText;

    /// <summary>Current text value to display and morph toward.</summary>
    public string Text { get; set; } = "";

    /// <summary>Strategy used to pair unchanged runs across updates (default <see cref="TextMorphMatching.Occurrence"/>).</summary>
    public TextMorphMatching Matching { get; set; } = TextMorphMatching.Occurrence;

    /// <summary>Additional Tailwind classes merged onto the root element.</summary>
    public string? Class { get; set; }

    /// <summary>Additional attributes forwarded to the root element.</summary>
    public AttributeDictionary? Rest { get; set; }

    protected override Node Build()
    {
        var motion = ArcThemeManager.MotionLevel;
        string current = Text ?? "";
        var matching = Matching;

        UseEffect(() =>
        {
            if (_lastText is null)
            {
                _lastText = current;
                return null;
            }

            if (string.Equals(_lastText, current, StringComparison.Ordinal))
            {
                return null;
            }

            string previous = _lastText;
            _lastText = current;

            var clock = Root?.Clock;
            if (motion == ArcMotionLevel.Off || clock is null)
            {
                _segmentsText = null;
                _segments.Value = null;
                return null;
            }

            IReadOnlyList<WordDiffSegment>? computed = ComputeSegments(previous, current, matching, out int insertCount);
            if (computed is null || insertCount == 0)
            {
                _segmentsText = null;
                _segments.Value = null;
                return null;
            }

            _segmentsText = current;
            _generation.Value = _generation.Peek() + 1;
            _segments.Value = computed;

            bool cancelled = false;
            int stepMs = matching == TextMorphMatching.PrefixSuffix ? CharStaggerMs : WordStaggerMs;
            int totalStagger = Math.Min(MaxCharStaggerMs, Math.Max(0, insertCount - 1) * stepMs);
            int settleMs = motion == ArcMotionLevel.Full
                ? Math.Min(MaxSettleMs, BaseSettleMs + totalStagger)
                : 150;

            var clearTimer = clock.Schedule(TimeSpan.FromMilliseconds(settleMs), () =>
            {
                if (cancelled)
                {
                    return;
                }
                _segmentsText = null;
                _segments.Value = null;
            });

            return () =>
            {
                cancelled = true;
                clearTimer.Dispose();
            };
        }, current, motion, matching);

        var activeSegments = _segments.Value;
        int generation = _generation.Value;

        // Zero-frame-flash morph: on the exact frame Text changes (before UseEffect commits _segments),
        // compute the diff immediately using the exact next generation key so Frame 0 enters blurred
        // instead of flashing the new text at 100% opacity for 1 frame.
        if (motion != ArcMotionLevel.Off &&
            _lastText is not null &&
            !string.Equals(_lastText, current, StringComparison.Ordinal))
        {
            var immediate = ComputeSegments(_lastText, current, matching, out int immediateInserts);
            if (immediate is not null && immediateInserts > 0)
            {
                activeSegments = immediate;
                generation += 1;
            }
            else
            {
                activeSegments = null;
            }
        }
        else if (!string.Equals(_segmentsText, current, StringComparison.Ordinal))
        {
            activeSegments = null;
        }

        if (activeSegments is null ||
            activeSegments.Count == 0 ||
            motion == ArcMotionLevel.Off)
        {
            return ArcParts.Style(
                new UIText(current),
                "arc-text-morph",
                "inline-block whitespace-nowrap text-current",
                Class,
                Rest);
        }

        bool fullMotion = motion == ArcMotionLevel.Full;
        if (!fullMotion)
        {
            var fadeSpan = new Span(current)
            {
                Key = FormattableString.Invariant($"fade-{generation}"),
                Class = "inline-block whitespace-nowrap text-current animate-arc-fade-in",
            };
            return ArcParts.Style(
                new UIText { Children = [fadeSpan] },
                "arc-text-morph",
                "inline-block whitespace-nowrap text-current",
                Class,
                Rest);
        }

        var parts = new NodeList(activeSegments.Count);
        int insertTotal = 0;
        for (int i = 0; i < activeSegments.Count; i++)
        {
            if (activeSegments[i].Kind == WordDiffKind.Insert) insertTotal++;
        }

        int step = matching == TextMorphMatching.PrefixSuffix ? CharStaggerMs : WordStaggerMs;
        int effectiveStep = insertTotal > 1
            ? Math.Min(step, MaxCharStaggerMs / Math.Max(1, insertTotal - 1))
            : 0;

        int insertIdx = 0;
        for (int i = 0; i < activeSegments.Count; i++)
        {
            var seg = activeSegments[i];
            if (seg.Kind == WordDiffKind.Delete)
            {
                continue;
            }

            if (seg.Kind == WordDiffKind.Insert)
            {
                int delayMs = Math.Min(MaxCharStaggerMs, insertIdx * effectiveStep);
                var span = new Span(seg.Text)
                {
                    Key = FormattableString.Invariant($"ins-{generation}-{insertIdx}"),
                    Class = "inline-block whitespace-pre text-current animate-arc-blur-swap",
                    Style = delayMs > 0
                        ? FormattableString.Invariant($"animation-delay: {delayMs}ms;")
                        : null,
                };
                span.Attributes["data-diff"] = "insert";
                parts.Add(span);
                insertIdx++;
            }
            else
            {
                var span = new Span(seg.Text)
                {
                    Key = FormattableString.Invariant($"eq-{i}"),
                    Class = "whitespace-pre text-current",
                };
                span.Attributes["data-diff"] = "equal";
                parts.Add(span);
            }
        }

        return ArcParts.Style(
            new UIText { Children = parts },
            "arc-text-morph",
            "inline-block whitespace-nowrap text-current",
            Class,
            Rest);
    }

    private static IReadOnlyList<WordDiffSegment>? ComputeSegments(
        string previous,
        string current,
        TextMorphMatching matching,
        out int insertCount)
    {
        insertCount = 0;

        if (matching == TextMorphMatching.PrefixSuffix)
        {
            return ComputePrefixSuffix(previous, current, out insertCount);
        }

        var diff = WordDiff.Compute(previous, current);
        if (!diff.HasChanges)
        {
            return null;
        }

        for (int i = 0; i < diff.Segments.Count; i++)
        {
            if (diff.Segments[i].Kind == WordDiffKind.Insert)
            {
                insertCount++;
            }
        }

        return diff.Segments;
    }

    private static IReadOnlyList<WordDiffSegment>? ComputePrefixSuffix(
        string previous,
        string current,
        out int insertCount)
    {
        insertCount = 0;
        if (current.Length == 0)
        {
            return null;
        }

        int minLen = Math.Min(previous.Length, current.Length);
        int prefixLen = 0;
        while (prefixLen < minLen && previous[prefixLen] == current[prefixLen])
        {
            prefixLen++;
        }

        int maxSuffix = minLen - prefixLen;
        int suffixLen = 0;
        while (suffixLen < maxSuffix &&
               previous[previous.Length - 1 - suffixLen] == current[current.Length - 1 - suffixLen])
        {
            suffixLen++;
        }

        if (prefixLen < 2)
        {
            prefixLen = 0;
        }

        if (suffixLen < 2)
        {
            suffixLen = 0;
        }

        int middleLen = current.Length - prefixLen - suffixLen;
        if (middleLen <= 0)
        {
            return null;
        }

        // Per-character staggered segments matching official Arc P4 TextMorph (16ms stagger capped at 100ms)
        var segments = new List<WordDiffSegment>(middleLen + 2);
        if (prefixLen > 0)
        {
            segments.Add(new WordDiffSegment(WordDiffKind.Equal, current.Substring(0, prefixLen)));
        }

        for (int i = 0; i < middleLen; i++)
        {
            segments.Add(new WordDiffSegment(WordDiffKind.Insert, current.Substring(prefixLen + i, 1)));
            insertCount++;
        }

        if (suffixLen > 0)
        {
            segments.Add(new WordDiffSegment(WordDiffKind.Equal, current.Substring(current.Length - suffixLen, suffixLen)));
        }

        return segments;
    }
}
