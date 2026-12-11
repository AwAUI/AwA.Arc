using System;
using System.Collections.Generic;
using System.Globalization;
using System.Threading;

namespace AwA.Arc.Pro;

/// <summary>
/// Pre-indexed emoji descriptor backing <see cref="EmojiPicker"/>: holds the default form, canonical name,
/// capitalized display name, shortcode, pre-lowercased search words, 32-bit prefix bitmask for O(1) rejection,
/// Unicode version/tone-version metadata, and exact 5-tone Unicode forms.
/// </summary>
internal sealed class EmojiPickerItem
{
    public EmojiPickerItem(
        string emoji,
        string name,
        string keywords,
        string[] words,
        int nameWordCount,
        uint prefixMask,
        double version,
        double toneVersion,
        string[]? tones,
        EmojiCategory category,
        int order,
        EmojiEntry? existingEntry = null)
    {
        Emoji = emoji;
        Name = name;
        NameLower = name.ToLowerInvariant();
        DisplayName = name.Length == 0 ? name : char.ToUpperInvariant(name[0]) + name[1..];
        Shortcode = BuildShortcode(NameLower);
        Keywords = keywords;
        Words = words;
        NameWordCount = nameWordCount;
        PrefixMask = prefixMask;
        Version = version;
        ToneVersion = toneVersion;
        Tones = tones;
        Category = category;
        Order = order;
        Entry = existingEntry ?? new EmojiEntry(emoji, DisplayName, category, keywords, tones is not null);
    }

    public string Emoji { get; }
    public string Name { get; }
    public string NameLower { get; }
    public string DisplayName { get; }
    public string Shortcode { get; }
    public string Keywords { get; }
    public string[] Words { get; }
    public int NameWordCount { get; }
    public uint PrefixMask { get; }
    public double Version { get; }
    public double ToneVersion { get; }
    public string[]? Tones { get; }
    public EmojiCategory Category { get; }
    public int Order { get; }
    public EmojiEntry Entry { get; }

    public bool SupportsSkinTone => Tones is not null || Entry.SupportsSkinTone;

    public bool SupportsSkinToneAt(double maxVersion)
        => (Tones is not null && ToneVersion <= maxVersion) || (Tones is null && Entry.SupportsSkinTone);

    /// <summary>Returns the rendered glyph for <paramref name="tone"/> respecting <paramref name="maxVersion"/>.</summary>
    public string Display(EmojiSkinTone tone, double maxVersion)
    {
        if (tone == EmojiSkinTone.Default)
        {
            return Emoji;
        }
        int idx = (int)tone - 1;
        if ((uint)idx >= 5)
        {
            return Emoji;
        }
        if (Tones is not null)
        {
            return ToneVersion <= maxVersion ? Tones[idx] : Emoji;
        }
        if (Entry.SupportsSkinTone)
        {
            return EmojiPickerData.ApplyToneFallback(Emoji, tone);
        }
        return Emoji;
    }

    private static string BuildShortcode(string nameLower)
    {
        if (nameLower.Length == 0)
        {
            return "";
        }
        Span<char> buf = nameLower.Length <= 120 ? stackalloc char[nameLower.Length + 2] : new char[nameLower.Length + 2];
        int pos = 0;
        buf[pos++] = ':';
        bool lastUnderscore = true;
        for (int i = 0; i < nameLower.Length; i++)
        {
            char c = nameLower[i];
            if ((c >= 'a' && c <= 'z') || (c >= '0' && c <= '9'))
            {
                buf[pos++] = c;
                lastUnderscore = false;
            }
            else if (!lastUnderscore && (c == ' ' || c == '-' || c == ':'))
            {
                buf[pos++] = '_';
                lastUnderscore = true;
            }
        }
        if (pos > 1 && buf[pos - 1] == '_')
        {
            pos--;
        }
        buf[pos++] = ':';
        return new string(buf[..pos]);
    }
}

/// <summary>A titled run of emoji in the virtualized grid.</summary>
internal sealed class EmojiPickerSection
{
    public EmojiPickerSection(EmojiCategory category, string title, IReadOnlyList<EmojiPickerItem> items)
    {
        Category = category;
        Title = title;
        Items = items;
    }

    public EmojiCategory Category { get; }
    public string Title { get; }
    public IReadOnlyList<EmojiPickerItem> Items { get; }
}

/// <summary>Precomputed inverted-index catalog backing sub-millisecond emoji lookup &amp; search.</summary>
internal sealed class EmojiCatalogIndex
{
    public EmojiCatalogIndex(
        EmojiPickerItem[] items,
        Dictionary<string, EmojiPickerItem> byForm,
        EmojiPickerItem[][] byFirstChar)
    {
        Items = items;
        ByForm = byForm;
        ByFirstChar = byFirstChar;
    }

    public EmojiPickerItem[] Items { get; }
    public Dictionary<string, EmojiPickerItem> ByForm { get; }
    public EmojiPickerItem[][] ByFirstChar { get; } // 28 buckets: 0-25 = 'a'-'z', 26 = '0'-'9', 27 = other
}

/// <summary>
/// Full official Unicode 16.0 + CLDR English emoji table and inverted-index search engine for <see cref="EmojiPicker"/>.
/// </summary>
internal static class EmojiPickerData
{
    internal static readonly EmojiCategory[] OfficialGroups =
    [
        EmojiCategory.Smileys,
        EmojiCategory.People,
        EmojiCategory.Nature,
        EmojiCategory.Food,
        EmojiCategory.Travel,
        EmojiCategory.Activities,
        EmojiCategory.Objects,
        EmojiCategory.Symbols,
        EmojiCategory.Flags,
    ];

    private static readonly string[] SkinToneModifiers = ["", "\U0001F3FB", "\U0001F3FC", "\U0001F3FD", "\U0001F3FE", "\U0001F3FF"];
    private static readonly char[] NameWordSeparators = [' ', ':', ',', '-', '.', '!', '’', '\'', '(', ')', '&'];
    private static readonly char[] QuerySeparators = [' ', ',', ':'];

    private static readonly Lazy<EmojiCatalogIndex> s_official = new(Load, LazyThreadSafetyMode.ExecutionAndPublication);

    /// <summary>Precomputed official Unicode 16.0 catalog index.</summary>
    public static EmojiCatalogIndex Official => s_official.Value;

    /// <summary>Every official Unicode emoji in CLDR order (1,905 entries).</summary>
    public static IReadOnlyList<EmojiPickerItem> All => s_official.Value.Items;

    /// <summary>Finds an official emoji from any form (base, VS16-stripped, or any of the 5 Fitzpatrick tone variants).</summary>
    public static EmojiPickerItem? Find(string emoji)
    {
        if (string.IsNullOrEmpty(emoji))
        {
            return null;
        }
        var map = s_official.Value.ByForm;
        if (map.TryGetValue(emoji, out var hit))
        {
            return hit;
        }
        if (emoji.IndexOf('\uFE0F') >= 0)
        {
            return map.GetValueOrDefault(emoji.Replace("\uFE0F", string.Empty, StringComparison.Ordinal));
        }
        return null;
    }

    /// <summary>
    /// Applies a Fitzpatrick skin tone to <paramref name="glyph"/> using the official Unicode table (handling ZWJ,
    /// VS16, and tone-version gating), with a Unicode TR51 fallback for custom catalog entries.
    /// </summary>
    public static string ApplyTone(string glyph, EmojiSkinTone tone, bool supportsSkinTone, double maxVersion = double.MaxValue)
    {
        if (tone == EmojiSkinTone.Default)
        {
            return glyph;
        }
        if (Find(glyph) is { } official)
        {
            if (official.Tones is not null)
            {
                return official.Display(tone, maxVersion);
            }
            return supportsSkinTone ? ApplyToneFallback(glyph, tone) : official.Emoji;
        }
        return supportsSkinTone ? ApplyToneFallback(glyph, tone) : glyph;
    }

    /// <summary>
    /// Unicode TR51 skin-tone composition fallback for custom <see cref="EmojiEntry"/> items:
    /// strips trailing VS16 before ZWJ (or end) and inserts the Fitzpatrick modifier after the leading emoji base.
    /// </summary>
    internal static string ApplyToneFallback(string glyph, EmojiSkinTone tone)
    {
        int idx = (int)tone;
        if (idx <= 0 || idx >= SkinToneModifiers.Length || string.IsNullOrEmpty(glyph))
        {
            return glyph;
        }
        string mod = SkinToneModifiers[idx];
        int zwj = glyph.IndexOf('\u200D');
        if (zwj > 0)
        {
            string head = glyph[..zwj].Replace("\uFE0F", string.Empty, StringComparison.Ordinal);
            return head + mod + glyph[zwj..];
        }
        return glyph.Replace("\uFE0F", string.Empty, StringComparison.Ordinal) + mod;
    }

    /// <summary>Adapts a custom <see cref="EmojiEntry"/> catalog into an inverted-indexed <see cref="EmojiCatalogIndex"/>.</summary>
    public static EmojiCatalogIndex AdaptCustomCatalog(IReadOnlyList<EmojiEntry> entries)
    {
        var items = new EmojiPickerItem[entries.Count];
        var byForm = new Dictionary<string, EmojiPickerItem>(entries.Count * 2, StringComparer.Ordinal);
        var wordsBuf = new List<string>(16);

        for (int i = 0; i < entries.Count; i++)
        {
            var e = entries[i];
            var official = Find(e.Glyph);
            wordsBuf.Clear();
            BuildWordsAndMask(e.Name, e.Keywords, wordsBuf, out int nameWordCount, out uint mask);
            string[]? tones = e.SupportsSkinTone ? official?.Tones : null;
            double toneVersion = tones is not null ? official!.ToneVersion : 0;

            var item = new EmojiPickerItem(
                emoji: e.Glyph,
                name: e.Name,
                keywords: e.Keywords,
                words: wordsBuf.ToArray(),
                nameWordCount: nameWordCount,
                prefixMask: mask,
                version: 0,
                toneVersion: toneVersion,
                tones: tones,
                category: e.Category,
                order: i,
                existingEntry: e);

            items[i] = item;
            byForm.TryAdd(item.Emoji, item);
            if (item.Emoji.IndexOf('\uFE0F') >= 0)
            {
                byForm.TryAdd(item.Emoji.Replace("\uFE0F", string.Empty, StringComparison.Ordinal), item);
            }
            if (tones is not null)
            {
                for (int t = 0; t < tones.Length; t++)
                {
                    byForm.TryAdd(tones[t], item);
                }
            }
        }

        return new EmojiCatalogIndex(items, byForm, BuildBuckets(items));
    }

    /// <summary>
    /// Inverted-index + bitmask-accelerated search across <paramref name="catalog"/> (~0.02–0.08 ms per query).
    /// Ranking: exact canonical name first, then name starts with term, then name-word starts with term,
    /// then CLDR keyword starts with term; ties preserve CLDR table order.
    /// </summary>
    public static List<EmojiPickerItem> Search(
        string query,
        EmojiCatalogIndex catalog,
        double maxVersion,
        bool collapseUniqueExactName = true)
    {
        if (string.IsNullOrWhiteSpace(query) || catalog.Items.Length == 0)
        {
            return [];
        }

        string trimmed = query.Trim();

        // Direct pasted glyph lookup in O(1)
        if (trimmed[0] >= 128 && catalog.ByForm.TryGetValue(trimmed, out var directHit))
        {
            return directHit.Version <= maxVersion ? [directHit] : [];
        }

        string lowerQuery = trimmed.ToLowerInvariant();
        string[] terms = lowerQuery.Split(QuerySeparators, StringSplitOptions.RemoveEmptyEntries);
        if (terms.Length == 0)
        {
            return [];
        }

        // Select the smallest inverted bucket among all query terms + compute combined bitmask
        uint requiredMask = 0;
        EmojiPickerItem[]? smallestBucket = null;
        for (int t = 0; t < terms.Length; t++)
        {
            int b = BucketIndex(terms[t][0]);
            requiredMask |= 1u << b;
            var candidate = catalog.ByFirstChar[b];
            if (smallestBucket is null || candidate.Length < smallestBucket.Length)
            {
                smallestBucket = candidate;
            }
        }

        if (smallestBucket is null || smallestBucket.Length == 0)
        {
            return [];
        }

        // Fast zero-sort bucketed path for single-term queries (the 95% common case!)
        if (terms.Length == 1)
        {
            string term = terms[0];
            EmojiPickerItem? exactHit = null;
            List<EmojiPickerItem>? tier1 = null;
            List<EmojiPickerItem>? tier2 = null;
            List<EmojiPickerItem>? tier3 = null;
            int nameMatches = 0;

            for (int i = 0; i < smallestBucket.Length; i++)
            {
                var item = smallestBucket[i];
                if (item.Version > maxVersion)
                {
                    continue;
                }
                int s = Score(item, term);
                if (s < 0)
                {
                    continue;
                }
                if (s == 0)
                {
                    exactHit = item;
                    nameMatches++;
                }
                else if (s == 1)
                {
                    (tier1 ??= new List<EmojiPickerItem>(16)).Add(item);
                    nameMatches++;
                }
                else if (s == 2)
                {
                    (tier2 ??= new List<EmojiPickerItem>(16)).Add(item);
                    nameMatches++;
                }
                else
                {
                    (tier3 ??= new List<EmojiPickerItem>(16)).Add(item);
                }
            }

            if (collapseUniqueExactName && exactHit is not null && nameMatches == 1)
            {
                return [exactHit];
            }

            int total = (exactHit is not null ? 1 : 0) + (tier1?.Count ?? 0) + (tier2?.Count ?? 0) + (tier3?.Count ?? 0);
            if (total == 0)
            {
                return [];
            }

            var res = new List<EmojiPickerItem>(total);
            if (exactHit is not null) res.Add(exactHit);
            if (tier1 is not null) res.AddRange(tier1);
            if (tier2 is not null) res.AddRange(tier2);
            if (tier3 is not null) res.AddRange(tier3);
            return res;
        }

        // Multi-term path (scans only the smallest inverted bucket + bitmask fast rejection)
        var scored = new List<(EmojiPickerItem Item, int Score)>(16);
        EmojiPickerItem? multiExact = null;
        int multiNameMatches = 0;

        for (int i = 0; i < smallestBucket.Length; i++)
        {
            var item = smallestBucket[i];
            if (item.Version > maxVersion || (item.PrefixMask & requiredMask) != requiredMask)
            {
                continue;
            }

            int totalScore = 0;
            bool matched = true;
            bool allInName = true;
            for (int t = 0; t < terms.Length; t++)
            {
                int s = Score(item, terms[t]);
                if (s < 0)
                {
                    matched = false;
                    break;
                }
                if (s >= 3)
                {
                    allInName = false;
                }
                totalScore += s;
            }

            if (matched)
            {
                if (string.Equals(item.NameLower, lowerQuery, StringComparison.Ordinal))
                {
                    totalScore = -1;
                    multiExact = item;
                }
                if (allInName)
                {
                    multiNameMatches++;
                }
                scored.Add((item, totalScore));
            }
        }

        if (scored.Count == 0)
        {
            return [];
        }

        if (collapseUniqueExactName && multiExact is not null && multiNameMatches == 1)
        {
            return [multiExact];
        }

        scored.Sort(static (a, b) =>
        {
            int cmp = a.Score.CompareTo(b.Score);
            return cmp != 0 ? cmp : a.Item.Order.CompareTo(b.Item.Order);
        });

        var result = new List<EmojiPickerItem>(scored.Count);
        for (int i = 0; i < scored.Count; i++)
        {
            result.Add(scored[i].Item);
        }
        return result;
    }

    /// <summary>0 = exact canonical name; 1 = name starts with term; 2 = word in name starts with term; 3 = keyword starts with term; -1 = no match.</summary>
    private static int Score(EmojiPickerItem item, string term)
    {
        if (item.NameLower.StartsWith(term, StringComparison.Ordinal))
        {
            return item.NameLower.Length == term.Length ? 0 : 1;
        }
        var words = item.Words;
        int nameWords = item.NameWordCount;
        int best = -1;
        for (int i = 0; i < words.Length; i++)
        {
            if (words[i].StartsWith(term, StringComparison.Ordinal))
            {
                if (i < nameWords)
                {
                    return 2; // Cannot beat 2 once NameLower didn't start with term
                }
                if (best < 0)
                {
                    best = 3;
                }
            }
        }
        return best;
    }

    private static EmojiCatalogIndex Load()
    {
        var all = new List<EmojiPickerItem>(1920);
        var byForm = new Dictionary<string, EmojiPickerItem>(3800, StringComparer.Ordinal);
        var wordsBuf = new List<string>(24);
        var category = EmojiCategory.Smileys;

        ReadOnlySpan<char> raw = EmojiPickerDataset.RawTsv.AsSpan();
        int lineStart = 0;
        while (lineStart < raw.Length)
        {
            int nl = raw[lineStart..].IndexOf('\n');
            ReadOnlySpan<char> line = nl >= 0 ? raw.Slice(lineStart, nl) : raw[lineStart..];
            lineStart = nl >= 0 ? lineStart + nl + 1 : raw.Length;

            if (line.Length > 0 && line[^1] == '\r')
            {
                line = line[..^1];
            }
            if (line.Length == 0 || line[0] == '#')
            {
                continue;
            }
            if (line[0] == '@')
            {
                category = CategoryOf(line[1..]);
                continue;
            }

            int t1 = line.IndexOf('\t');
            if (t1 < 0) continue;
            var f0 = line[..t1];
            var rest = line[(t1 + 1)..];

            int t2 = rest.IndexOf('\t');
            if (t2 < 0) continue;
            var f1 = rest[..t2];
            rest = rest[(t2 + 1)..];

            int t3 = rest.IndexOf('\t');
            if (t3 < 0) continue;
            var f2 = rest[..t3];
            rest = rest[(t3 + 1)..];

            int t4 = rest.IndexOf('\t');
            if (t4 < 0) continue;
            var f3 = rest[..t4];
            rest = rest[(t4 + 1)..];

            int t5 = rest.IndexOf('\t');
            if (t5 < 0) continue;
            var f4 = rest[..t5];
            var f5 = rest[(t5 + 1)..];

            string emoji = f0.ToString();
            string name = f1.ToString();
            string keywords = f2.Length > 0 ? f2.ToString() : string.Empty;

            wordsBuf.Clear();
            BuildWordsAndMask(name, keywords, wordsBuf, out int nameWordCount, out uint mask);

            double version = double.Parse(f3, CultureInfo.InvariantCulture);
            double toneVersion = f4.Length > 0 ? double.Parse(f4, CultureInfo.InvariantCulture) : 0;
            string[]? tones = null;
            if (f5.Length > 0)
            {
                string[] split = f5.ToString().Split(' ', StringSplitOptions.RemoveEmptyEntries);
                if (split.Length == 5)
                {
                    tones = split;
                }
            }

            var item = new EmojiPickerItem(
                emoji: emoji,
                name: name,
                keywords: keywords,
                words: wordsBuf.ToArray(),
                nameWordCount: nameWordCount,
                prefixMask: mask,
                version: version,
                toneVersion: toneVersion,
                tones: tones,
                category: category,
                order: all.Count);

            all.Add(item);
            byForm.TryAdd(emoji, item);
            if (emoji.IndexOf('\uFE0F') >= 0)
            {
                byForm.TryAdd(emoji.Replace("\uFE0F", string.Empty, StringComparison.Ordinal), item);
            }
            if (tones is not null)
            {
                for (int i = 0; i < tones.Length; i++)
                {
                    byForm.TryAdd(tones[i], item);
                }
            }
        }

        var itemsArr = all.ToArray();
        return new EmojiCatalogIndex(itemsArr, byForm, BuildBuckets(itemsArr));
    }

    private static EmojiPickerItem[][] BuildBuckets(EmojiPickerItem[] items)
    {
        var lists = new List<EmojiPickerItem>[28];
        for (int b = 0; b < 28; b++)
        {
            lists[b] = new List<EmojiPickerItem>(64);
        }
        for (int i = 0; i < items.Length; i++)
        {
            uint mask = items[i].PrefixMask;
            while (mask != 0)
            {
                int bit = System.Numerics.BitOperations.TrailingZeroCount(mask);
                if ((uint)bit < 28)
                {
                    lists[bit].Add(items[i]);
                }
                mask &= mask - 1;
            }
        }
        var buckets = new EmojiPickerItem[28][];
        for (int b = 0; b < 28; b++)
        {
            buckets[b] = lists[b].Count > 0 ? lists[b].ToArray() : Array.Empty<EmojiPickerItem>();
        }
        return buckets;
    }

    private static void BuildWordsAndMask(string name, string keywords, List<string> words, out int nameWordCount, out uint mask)
    {
        mask = 0;
        if (name.Length > 0)
        {
            string lowerName = name.ToLowerInvariant();
            mask |= 1u << BucketIndex(lowerName[0]);
            string[] nameTokens = lowerName.Split(NameWordSeparators, StringSplitOptions.RemoveEmptyEntries);
            for (int i = 0; i < nameTokens.Length; i++)
            {
                string w = nameTokens[i];
                if (!words.Contains(w))
                {
                    words.Add(w);
                    mask |= 1u << BucketIndex(w[0]);
                }
            }
        }

        nameWordCount = words.Count;

        if (keywords.Length > 0)
        {
            string lowerKw = keywords.ToLowerInvariant();
            string[] kwTokens = lowerKw.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            for (int i = 0; i < kwTokens.Length; i++)
            {
                string w = kwTokens[i];
                if (!words.Contains(w))
                {
                    words.Add(w);
                    mask |= 1u << BucketIndex(w[0]);
                }
            }
        }
    }

    private static int BucketIndex(char c)
    {
        if (c >= 'a' && c <= 'z')
        {
            return c - 'a';
        }
        if (c >= '0' && c <= '9')
        {
            return 26;
        }
        return 27;
    }

    private static EmojiCategory CategoryOf(ReadOnlySpan<char> key) => key switch
    {
        "smileys" => EmojiCategory.Smileys,
        "people" => EmojiCategory.People,
        "nature" => EmojiCategory.Nature,
        "food" => EmojiCategory.Food,
        "travel" => EmojiCategory.Travel,
        "activities" => EmojiCategory.Activities,
        "objects" => EmojiCategory.Objects,
        "symbols" => EmojiCategory.Symbols,
        _ => EmojiCategory.Flags,
    };
}
