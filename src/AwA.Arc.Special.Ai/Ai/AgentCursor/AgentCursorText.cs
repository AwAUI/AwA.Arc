using System;
using System.Collections.Generic;

namespace AwA.Arc.Special.Ai;

/// <summary>
/// Pure text and flight geometry algorithms of <see cref="AgentCursor"/> (1:1 port of <c>TKCode.Arc.AgentCursorText</c>):
/// whole-word lookup, 3–6 word streaming chunk boundaries, document edit application, content equality,
/// cursor names/initials, and distance-scaled flight duration.
/// </summary>
internal static class AgentCursorText
{
    /// <summary>How many words each streamed chunk holds, in turn (Arc streams 3 to 6 words a tick).</summary>
    private static readonly int[] s_chunkWords = [4, 3, 5, 6, 3, 5, 4];

    /// <summary>The first whole-word match of <paramref name="word"/> in <paramref name="text"/>, else the first match, else -1.</summary>
    public static int FindWord(string text, string? word)
    {
        if (string.IsNullOrEmpty(word) || string.IsNullOrEmpty(text))
        {
            return -1;
        }
        int at = 0;
        while ((at = text.IndexOf(word, at, StringComparison.Ordinal)) >= 0)
        {
            bool before = at == 0 || !char.IsLetterOrDigit(text[at - 1]);
            int end = at + word.Length;
            bool after = end >= text.Length || !char.IsLetterOrDigit(text[end]);
            if (before && after)
            {
                return at;
            }
            at++;
        }
        return text.IndexOf(word, StringComparison.Ordinal);
    }

    /// <summary>
    /// Where each streamed chunk of <paramref name="text"/> ends: 3 to 6 whole words at a time, each chunk keeping the spaces
    /// after it. The last end is the text's length.
    /// </summary>
    public static List<int> ChunkEnds(string text)
    {
        var ends = new List<int>();
        int length = text.Length;
        int words = 0;
        int turn = 0;
        int i = 0;
        while (i < length)
        {
            while (i < length && char.IsWhiteSpace(text[i]))
            {
                i++;
            }
            if (i >= length)
            {
                break;
            }
            while (i < length && !char.IsWhiteSpace(text[i]))
            {
                i++;
            }
            words++;
            if (words == s_chunkWords[turn])
            {
                while (i < length && char.IsWhiteSpace(text[i]))
                {
                    i++;
                }
                ends.Add(i);
                words = 0;
                turn = (turn + 1) % s_chunkWords.Length;
            }
        }
        if (ends.Count == 0 || ends[^1] < length)
        {
            ends.Add(length);
        }
        return ends;
    }

    /// <summary>
    /// The document after <paramref name="edits"/>, as new block objects. Edits that address a missing block or word are
    /// skipped, as the card skips them.
    /// </summary>
    public static List<AgentCursorBlock> Apply(IEnumerable<AgentCursorBlock> blocks, IEnumerable<AgentCursorEdit> edits)
    {
        var result = Copy(blocks);
        int inserted = 0;
        foreach (var edit in edits)
        {
            int index = FindBlockIndex(result, edit.BlockId);
            switch (edit.Kind)
            {
                case AgentCursorEditKind.Rewrite when index >= 0 && edit.NewText is not null:
                    result[index] = result[index] with { Text = edit.NewText };
                    break;
                case AgentCursorEditKind.Insert when edit.NewText is not null:
                    inserted++;
                    var block = new AgentCursorBlock(NewId(edit, inserted), edit.InsertKind, edit.NewText);
                    result.Insert(index >= 0 ? index + 1 : result.Count, block);
                    break;
                case AgentCursorEditKind.Fix when index >= 0:
                    if (!string.IsNullOrEmpty(edit.Word))
                    {
                        string text = result[index].Text;
                        int at = FindWord(text, edit.Word);
                        if (at >= 0)
                        {
                            string replacement = edit.Replacement ?? edit.NewText ?? string.Empty;
                            result[index] = result[index] with
                            {
                                Text = string.Concat(text.AsSpan(0, at), replacement, text.AsSpan(at + edit.Word.Length)),
                            };
                        }
                    }
                    else if (edit.NewText is not null)
                    {
                        // Backward compatibility: legacy Fix edits without Word replace the block text.
                        result[index] = result[index] with { Text = edit.NewText };
                    }
                    break;
            }
        }
        return result;
    }

    /// <summary>The id of an inserted block: its own, or one made up from its position in the run.</summary>
    public static string NewId(AgentCursorEdit edit, int ordinal) =>
        string.IsNullOrEmpty(edit.NewBlockId) ? "inserted-" + ordinal : edit.NewBlockId;

    /// <summary>New block objects with the same ids, kinds and texts.</summary>
    public static List<AgentCursorBlock> Copy(IEnumerable<AgentCursorBlock> blocks)
    {
        var list = new List<AgentCursorBlock>();
        foreach (var b in blocks)
        {
            list.Add(new AgentCursorBlock(b.Id, b.Kind, b.Text));
        }
        return list;
    }

    /// <summary>Whether two documents hold the same blocks (ids, kinds and texts in order); null equals only null.</summary>
    public static bool SameContent(IReadOnlyList<AgentCursorBlock>? a, IReadOnlyList<AgentCursorBlock>? b)
    {
        if (a is null || b is null)
        {
            return a is null && b is null;
        }
        if (a.Count != b.Count)
        {
            return false;
        }
        for (int i = 0; i < a.Count; i++)
        {
            if (!string.Equals(a[i].Id, b[i].Id, StringComparison.Ordinal)
                || a[i].Kind != b[i].Kind
                || !string.Equals(a[i].Text, b[i].Text, StringComparison.Ordinal))
            {
                return false;
            }
        }
        return true;
    }

    /// <summary>The first word of a name ("Maya Ortiz" -> "Maya").</summary>
    public static string FirstName(string? name)
    {
        string trimmed = (name ?? string.Empty).Trim();
        int space = trimmed.IndexOf(' ');
        return space > 0 ? trimmed[..space] : trimmed;
    }

    /// <summary>Up to two initials ("Maya Ortiz" -> "MO").</summary>
    public static string Initials(string? name)
    {
        string[] parts = (name ?? string.Empty).Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        return parts.Length switch
        {
            0 => string.Empty,
            1 => char.ToUpperInvariant(parts[0][0]).ToString(),
            _ => string.Concat(char.ToUpperInvariant(parts[0][0]), char.ToUpperInvariant(parts[1][0])),
        };
    }

    /// <summary>How long a cursor flight lasts: 280ms for a short hop up to 600ms across the card, by distance.</summary>
    public static double FlightSeconds(double distance)
    {
        double t = Math.Clamp((distance - 40.0) / 560.0, 0.0, 1.0);
        return 0.28 + 0.32 * t;
    }

    private static int FindBlockIndex(List<AgentCursorBlock> list, string id)
    {
        for (int i = 0; i < list.Count; i++)
        {
            if (string.Equals(list[i].Id, id, StringComparison.Ordinal))
            {
                return i;
            }
        }
        return -1;
    }
}
