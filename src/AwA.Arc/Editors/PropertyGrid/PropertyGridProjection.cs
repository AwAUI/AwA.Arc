using System;
using System.Collections.Generic;
using System.Globalization;

namespace AwA.Arc;

/// <summary>One visible entry in a projected <see cref="PropertyGrid"/> list (category header or property row).</summary>
internal readonly struct PropertyGridVisibleEntry
{
    public bool IsCategory { get; init; }
    public string CategoryName { get; init; }
    public int CategoryItemCount { get; init; }
    public bool CategoryCollapsed { get; init; }
    public PropertyGridItem? Item { get; init; }
    public int VisibleIndex { get; init; }
}

/// <summary>
/// Memoized search, sort, and lazy category projection engine for <see cref="PropertyGrid"/>.
/// Rows inside collapsed categories are NOT projected or mounted when no search filter is active.
/// Selection changes, value edits, hover, and splitter drags hit the O(1) cache without re-projecting.
/// </summary>
internal sealed class PropertyGridProjectionEngine
{
    private readonly List<PropertyGridVisibleEntry> _entries = new();
    private readonly List<string> _categoryOrder = new();
    private readonly Dictionary<string, List<PropertyGridItem>> _categoryBuckets = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, PropertyGridItem> _itemByKey = new(StringComparer.Ordinal);
    private readonly Dictionary<string, int> _visibleIndexByKey = new(StringComparer.Ordinal);
    private readonly Dictionary<string, int> _visibleIndexByCategory = new(StringComparer.OrdinalIgnoreCase);
    private readonly List<PropertyGridItem> _matchedItems = new();

    // Cache keys
    private IReadOnlyList<PropertyGridItem>? _lastItems;
    private int _lastItemsCount = -1;
    private string _lastSearch = "";
    private PropertyGridSortMode _lastSortMode;
    private string _lastMiscCategory = "General";
    private int _lastCollapseVersion = -1;
    private bool _hasProjected;

    public IReadOnlyList<PropertyGridVisibleEntry> Entries => _entries;
    public IReadOnlyList<string> Categories => _categoryOrder;
    public int TotalMatchedCount => _matchedItems.Count;
    public int RealizedRowCount { get; private set; }
    public int ProjectionCount { get; private set; }
    public PropertyGridItem? FirstMatchedItem => _matchedItems.Count > 0 ? _matchedItems[0] : null;

    public void EnsureProjected(
        IReadOnlyList<PropertyGridItem> items,
        string searchQuery,
        PropertyGridSortMode sortMode,
        string miscCategory,
        HashSet<string> collapsedCategories,
        int collapseVersion)
    {
        string normalizedSearch = string.IsNullOrWhiteSpace(searchQuery) ? "" : searchQuery.Trim();
        string normalizedMisc = string.IsNullOrWhiteSpace(miscCategory) ? "General" : miscCategory;

        bool cacheHit = _hasProjected
            && ReferenceEquals(_lastItems, items)
            && _lastItemsCount == items.Count
            && string.Equals(_lastSearch, normalizedSearch, StringComparison.Ordinal)
            && _lastSortMode == sortMode
            && string.Equals(_lastMiscCategory, normalizedMisc, StringComparison.Ordinal)
            && _lastCollapseVersion == collapseVersion;

        if (cacheHit)
        {
            return;
        }

        _hasProjected = true;
        _lastItems = items;
        _lastItemsCount = items.Count;
        _lastSearch = normalizedSearch;
        _lastSortMode = sortMode;
        _lastMiscCategory = normalizedMisc;
        _lastCollapseVersion = collapseVersion;
        ProjectionCount++;

        _entries.Clear();
        _categoryOrder.Clear();
        _categoryBuckets.Clear();
        _itemByKey.Clear();
        _visibleIndexByKey.Clear();
        _visibleIndexByCategory.Clear();
        _matchedItems.Clear();
        RealizedRowCount = 0;

        bool hasSearch = normalizedSearch.Length > 0;

        for (int i = 0; i < items.Count; i++)
        {
            var item = items[i];
            _itemByKey[item.Key] = item;

            if (!hasSearch || MatchesSearch(item, normalizedSearch, normalizedMisc))
            {
                _matchedItems.Add(item);
            }
        }

        if (_matchedItems.Count == 0)
        {
            return;
        }

        if (sortMode == PropertyGridSortMode.Categorized)
        {
            for (int i = 0; i < _matchedItems.Count; i++)
            {
                var item = _matchedItems[i];
                string cat = string.IsNullOrWhiteSpace(item.Category) ? normalizedMisc : item.Category;
                if (!_categoryBuckets.TryGetValue(cat, out var bucket))
                {
                    bucket = new List<PropertyGridItem>();
                    _categoryBuckets[cat] = bucket;
                    _categoryOrder.Add(cat);
                }
                bucket.Add(item);
            }

            for (int g = 0; g < _categoryOrder.Count; g++)
            {
                string cat = _categoryOrder[g];
                var bucket = _categoryBuckets[cat];

                // Stable sort by Order when any item specifies a non-zero Order
                if (HasNonZeroOrder(bucket))
                {
                    bucket.Sort(static (a, b) => a.Order.CompareTo(b.Order));
                }

                // When searching, auto-expand matching categories (TKCode.Arc behavior).
                bool isCollapsed = !hasSearch && collapsedCategories.Contains(cat);

                int headerIdx = _entries.Count;
                _visibleIndexByCategory[cat] = headerIdx;
                _entries.Add(new PropertyGridVisibleEntry
                {
                    IsCategory = true,
                    CategoryName = cat,
                    CategoryItemCount = bucket.Count,
                    CategoryCollapsed = isCollapsed,
                    Item = null,
                    VisibleIndex = headerIdx,
                });

                // LAZY COLLAPSED CATEGORIES: do NOT project or mount rows inside collapsed categories!
                if (!isCollapsed)
                {
                    for (int i = 0; i < bucket.Count; i++)
                    {
                        var item = bucket[i];
                        int rowIdx = _entries.Count;
                        _visibleIndexByKey[item.Key] = rowIdx;
                        _entries.Add(new PropertyGridVisibleEntry
                        {
                            IsCategory = false,
                            CategoryName = cat,
                            CategoryItemCount = 0,
                            CategoryCollapsed = false,
                            Item = item,
                            VisibleIndex = rowIdx,
                        });
                        RealizedRowCount++;
                    }
                }
            }
        }
        else
        {
            // Alphabetical mode: flat list sorted by Label (then Key)
            var sorted = new List<PropertyGridItem>(_matchedItems);
            sorted.Sort(static (a, b) =>
            {
                int cmp = string.Compare(a.Label, b.Label, StringComparison.OrdinalIgnoreCase);
                return cmp != 0 ? cmp : string.Compare(a.Key, b.Key, StringComparison.Ordinal);
            });

            for (int i = 0; i < sorted.Count; i++)
            {
                var item = sorted[i];
                string cat = string.IsNullOrWhiteSpace(item.Category) ? normalizedMisc : item.Category;
                int rowIdx = _entries.Count;
                _visibleIndexByKey[item.Key] = rowIdx;
                _entries.Add(new PropertyGridVisibleEntry
                {
                    IsCategory = false,
                    CategoryName = cat,
                    CategoryItemCount = 0,
                    CategoryCollapsed = false,
                    Item = item,
                    VisibleIndex = rowIdx,
                });
                RealizedRowCount++;
            }
        }
    }

    public bool TryGetItem(string key, out PropertyGridItem? item) => _itemByKey.TryGetValue(key, out item);

    public bool TryGetVisibleIndexByKey(string key, out int index) => _visibleIndexByKey.TryGetValue(key, out index);

    public bool TryGetVisibleIndexByCategory(string category, out int index) => _visibleIndexByCategory.TryGetValue(category, out index);

    public void InvalidateCache() => _hasProjected = false;

    private static bool HasNonZeroOrder(List<PropertyGridItem> bucket)
    {
        for (int i = 0; i < bucket.Count; i++)
        {
            if (bucket[i].Order != 0) return true;
        }
        return false;
    }

    private static bool MatchesSearch(PropertyGridItem item, string query, string miscCategory)
    {
        string cat = string.IsNullOrWhiteSpace(item.Category) ? miscCategory : item.Category;
        return item.Label.Contains(query, StringComparison.OrdinalIgnoreCase)
            || item.Key.Contains(query, StringComparison.OrdinalIgnoreCase)
            || cat.Contains(query, StringComparison.OrdinalIgnoreCase)
            || (item.Description is not null && item.Description.Contains(query, StringComparison.OrdinalIgnoreCase));
    }

    /// <summary>AOT-safe value comparison supporting boxed numeric equality (e.g. <c>16</c> vs <c>16.0</c>).</summary>
    internal static bool ValuesEqual(object? a, object? b)
    {
        if (ReferenceEquals(a, b)) return true;
        if (a is null || b is null) return false;
        if (a.Equals(b)) return true;

        if (TryToDouble(a, out double da) && TryToDouble(b, out double db))
        {
            return Math.Abs(da - db) <= 1e-9;
        }

        return false;
    }

    internal static bool TryToDouble(object? value, out double result)
    {
        switch (value)
        {
            case double d when double.IsFinite(d):
                result = d;
                return true;
            case float f when float.IsFinite(f):
                result = f;
                return true;
            case int i:
                result = i;
                return true;
            case long l:
                result = l;
                return true;
            case decimal m:
                result = (double)m;
                return true;
            default:
                result = 0;
                return false;
        }
    }

    internal static double ConvertToDouble(object? value, double fallback) => value switch
    {
        double d when double.IsFinite(d) => d,
        float f when float.IsFinite(f) => f,
        int i => i,
        long l => l,
        decimal m => (double)m,
        string s when double.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out double parsed) && double.IsFinite(parsed) => parsed,
        _ => fallback,
    };
}
