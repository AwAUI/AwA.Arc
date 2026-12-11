using System;
using System.Collections.Generic;

namespace AwA.Arc;

/// <summary>One labeled or unlabeled section of countries in the picker list.</summary>
internal readonly record struct PhoneCountrySection(string Key, string? Label, IReadOnlyList<PhoneCountry> Countries);

/// <summary>
/// Precomputed lowercase search index over a pool of <see cref="PhoneCountry"/> entries.
/// Built once statically for the default 210+ country catalog (or cached per custom pool) for
/// sub-millisecond filtering by name, ISO2 code, or calling code with zero LINQ allocations.
/// </summary>
internal sealed class PhoneCountrySearchIndex
{
    internal readonly struct IndexedCountry
    {
        public IndexedCountry(PhoneCountry country, string nameLower, string isoLower, int sortedIndex)
        {
            Country = country;
            NameLower = nameLower;
            IsoLower = isoLower;
            SortedIndex = sortedIndex;
        }

        public PhoneCountry Country { get; }
        public string NameLower { get; }
        public string IsoLower { get; }
        public int SortedIndex { get; }
    }

    private static readonly Lazy<PhoneCountrySearchIndex> s_default =
        new(() => new PhoneCountrySearchIndex(PhoneNumbers.All));

    private readonly IndexedCountry[] _sorted;
    private readonly PhoneCountry[] _sortedCountries;
    private readonly Dictionary<string, PhoneCountry> _byIso;
    private readonly Dictionary<string, int> _sortedOrderByIso;

    public static PhoneCountrySearchIndex Default => s_default.Value;

    public PhoneCountrySearchIndex(IReadOnlyList<PhoneCountry> pool)
    {
        int count = pool.Count;
        var sorted = new PhoneCountry[count];
        for (int i = 0; i < count; i++)
        {
            sorted[i] = pool[i];
        }
        Array.Sort(sorted, static (a, b) => string.Compare(a.Name, b.Name, StringComparison.OrdinalIgnoreCase));

        _sortedCountries = sorted;
        _sorted = new IndexedCountry[count];
        _byIso = new Dictionary<string, PhoneCountry>(count, StringComparer.OrdinalIgnoreCase);
        _sortedOrderByIso = new Dictionary<string, int>(count, StringComparer.OrdinalIgnoreCase);

        for (int i = 0; i < count; i++)
        {
            var c = sorted[i];
            _sorted[i] = new IndexedCountry(c, c.Name.ToLowerInvariant(), c.Iso.ToLowerInvariant(), i);
            _byIso[c.Iso] = c;
            _sortedOrderByIso[c.Iso] = i;
        }
    }

    public int Count => _sorted.Length;

    public IReadOnlyList<PhoneCountry> SortedCountries => _sortedCountries;

    public PhoneCountry? FindInPool(string? iso)
        => string.IsNullOrWhiteSpace(iso) ? null : (_byIso.TryGetValue(iso.Trim(), out var c) ? c : null);

    public int RollDirection(PhoneCountry from, PhoneCountry to)
    {
        int a = _sortedOrderByIso.TryGetValue(from.Iso, out int ia) ? ia : 0;
        int b = _sortedOrderByIso.TryGetValue(to.Iso, out int ib) ? ib : 0;
        return b == a ? 1 : (b > a ? 1 : -1);
    }

    /// <summary>
    /// Builds the picker sections for <paramref name="query"/>.
    /// Empty or "+" shows optional Suggested group followed by All countries; non-empty queries return
    /// a single ranked result section.
    /// </summary>
    public List<PhoneCountrySection> BuildSections(
        string query,
        IReadOnlyList<string> preferredIsos,
        string suggestedLabel,
        string allCountriesLabel,
        out int totalMatches)
    {
        string trimmed = string.IsNullOrEmpty(query) ? string.Empty : query.Trim();
        var sections = new List<PhoneCountrySection>(2);

        if (trimmed.Length == 0 || string.Equals(trimmed, "+", StringComparison.Ordinal))
        {
            if (preferredIsos.Count > 0)
            {
                var preferred = new List<PhoneCountry>(preferredIsos.Count);
                for (int i = 0; i < preferredIsos.Count; i++)
                {
                    if (_byIso.TryGetValue(preferredIsos[i], out var hit))
                    {
                        bool dup = false;
                        for (int j = 0; j < preferred.Count; j++)
                        {
                            if (ReferenceEquals(preferred[j], hit))
                            {
                                dup = true;
                                break;
                            }
                        }
                        if (!dup) preferred.Add(hit);
                    }
                }
                if (preferred.Count > 0)
                {
                    sections.Add(new PhoneCountrySection("p", suggestedLabel, preferred));
                }
            }

            sections.Add(new PhoneCountrySection(
                "a",
                sections.Count > 0 ? allCountriesLabel : null,
                _sortedCountries));
            totalMatches = _sorted.Length;
            return sections;
        }

        var hits = Filter(trimmed);
        totalMatches = hits.Count;
        sections.Add(new PhoneCountrySection("r", null, hits));
        return sections;
    }

    /// <summary>
    /// Sub-millisecond precomputed search across all indexed countries.
    /// Matches digits against calling codes (exact match first, then shorter dial codes),
    /// or lowercase text against ISO2 and country name (exact ISO first, then prefix, then substring).
    /// </summary>
    public List<PhoneCountry> Filter(string trimmedQuery)
    {
        if (string.IsNullOrEmpty(trimmedQuery))
        {
            return new List<PhoneCountry>(_sortedCountries);
        }

        string digits = PhoneNumbers.DigitsOnly(trimmedQuery);
        if (digits.Length > 0 && PhoneNumbers.IsDialQuery(trimmedQuery))
        {
            var exact = new List<PhoneCountry>(4);
            var prefix1 = new List<PhoneCountry>(8);
            var prefix2 = new List<PhoneCountry>(16);
            var prefix3 = new List<PhoneCountry>(16);

            for (int i = 0; i < _sorted.Length; i++)
            {
                var c = _sorted[i].Country;
                string dial = c.Dial;
                if (string.Equals(dial, digits, StringComparison.Ordinal))
                {
                    exact.Add(c);
                }
                else if (dial.StartsWith(digits, StringComparison.Ordinal) || digits.StartsWith(dial, StringComparison.Ordinal))
                {
                    if (dial.Length == 1) prefix1.Add(c);
                    else if (dial.Length == 2) prefix2.Add(c);
                    else prefix3.Add(c);
                }
            }

            var result = new List<PhoneCountry>(exact.Count + prefix1.Count + prefix2.Count + prefix3.Count);
            result.AddRange(exact);
            result.AddRange(prefix1);
            result.AddRange(prefix2);
            result.AddRange(prefix3);
            return result;
        }

        string needleLower = trimmedQuery.ToLowerInvariant();
        if (needleLower.IndexOf('+') >= 0)
        {
            needleLower = needleLower.Replace("+", string.Empty, StringComparison.Ordinal);
            if (needleLower.Length == 0)
            {
                return new List<PhoneCountry>(_sortedCountries);
            }
        }

        var exactIso = new List<PhoneCountry>(2);
        var namePrefix = new List<PhoneCountry>(16);
        var nameContains = new List<PhoneCountry>(32);

        for (int i = 0; i < _sorted.Length; i++)
        {
            ref readonly var entry = ref _sorted[i];
            if (string.Equals(entry.IsoLower, needleLower, StringComparison.Ordinal))
            {
                exactIso.Add(entry.Country);
            }
            else if (entry.NameLower.StartsWith(needleLower, StringComparison.Ordinal))
            {
                namePrefix.Add(entry.Country);
            }
            else if (entry.NameLower.Contains(needleLower, StringComparison.Ordinal))
            {
                nameContains.Add(entry.Country);
            }
        }

        var combined = new List<PhoneCountry>(exactIso.Count + namePrefix.Count + nameContains.Count);
        combined.AddRange(exactIso);
        combined.AddRange(namePrefix);
        combined.AddRange(nameContains);
        return combined;
    }
}
