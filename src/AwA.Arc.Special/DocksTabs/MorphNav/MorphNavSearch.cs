using System;
using System.Collections.Generic;

namespace AwA.Arc.Special;

/// <summary>
/// Ranks <see cref="MorphNavSearchEntry"/> items for a query in memory, ported 1:1 from
/// <c>TKCode.Arc.Special/DocksTabs/MorphNav/MorphNavSearch.cs</c>:
/// an empty query suggests the first <see cref="SuggestedCount"/> entries; otherwise entries whose label starts with
/// the query come first (tier 0), then those with a word of the label starting with it (tier 1), then labels that
/// contain it (tier 2), then entries found by description, group or keywords (tier 3). Ties preserve original order.
/// </summary>
internal static class MorphNavSearch
{
    /// <summary>How many entries an empty query suggests.</summary>
    public const int SuggestedCount = 5;

    /// <summary>How many results a query shows at most.</summary>
    public const int MaxResults = 6;

    /// <summary>Writes the ranked entries for <paramref name="query"/> (best first) into <paramref name="results"/>.</summary>
    public static void Rank(IReadOnlyList<MorphNavSearchEntry> entries, string? query, List<MorphNavSearchEntry> results)
    {
        results.Clear();
        if (entries.Count == 0)
        {
            return;
        }

        string text = query?.Trim() ?? string.Empty;
        if (text.Length == 0)
        {
            for (int i = 0; i < entries.Count && results.Count < SuggestedCount; i++)
            {
                results.Add(entries[i]);
            }
            return;
        }

        Span<int> counts = stackalloc int[4];
        var tiers = new (int Tier, int Index)[entries.Count];
        int found = 0;
        for (int i = 0; i < entries.Count; i++)
        {
            int tier = TierOf(entries[i], text);
            if (tier >= 0)
            {
                tiers[found++] = (tier, i);
                counts[tier]++;
            }
        }

        for (int tier = 0; tier < 4 && results.Count < MaxResults; tier++)
        {
            if (counts[tier] == 0)
            {
                continue;
            }
            for (int k = 0; k < found && results.Count < MaxResults; k++)
            {
                if (tiers[k].Tier == tier)
                {
                    results.Add(entries[tiers[k].Index]);
                }
            }
        }
    }

    /// <summary>0 label prefix, 1 label word prefix, 2 label contains, 3 description/group/keywords; -1 no match.</summary>
    internal static int TierOf(MorphNavSearchEntry entry, string query)
    {
        string label = entry.Label ?? string.Empty;
        if (label.StartsWith(query, StringComparison.CurrentCultureIgnoreCase))
        {
            return 0;
        }
        if (HasWordStartingWith(label, query))
        {
            return 1;
        }
        if (label.Contains(query, StringComparison.CurrentCultureIgnoreCase))
        {
            return 2;
        }
        if (Contains(entry.Description, query) || Contains(entry.Group, query) || Contains(entry.Keywords, query))
        {
            return 3;
        }
        return -1;
    }

    private static bool Contains(string? text, string query) =>
        text is { Length: > 0 } && text.Contains(query, StringComparison.CurrentCultureIgnoreCase);

    private static bool HasWordStartingWith(string text, string query)
    {
        for (int i = 1; i < text.Length; i++)
        {
            if (!char.IsLetterOrDigit(text[i - 1])
                && char.IsLetterOrDigit(text[i])
                && text.AsSpan(i).StartsWith(query, StringComparison.CurrentCultureIgnoreCase))
            {
                return true;
            }
        }
        return false;
    }
}
