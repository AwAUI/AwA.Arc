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
    public int Depth { get; init; }
    public bool HasChildren { get; init; }
    public bool IsExpanded { get; init; }
    public string? ParentKey { get; init; }
}

/// <summary>
/// Memoized search, sort, lazy category, and nested-child projection engine for <see cref="PropertyGrid"/>.
/// Rows inside collapsed categories or collapsed parent rows are NOT projected or mounted when no search filter is active.
/// Selection changes, value edits, hover, and splitter drags hit the O(1) cache without re-projecting.
/// </summary>
internal sealed class PropertyGridProjectionEngine
{
    private readonly List<PropertyGridVisibleEntry> _entries = new();
    private readonly List<string> _categoryOrder = new();
    private readonly Dictionary<string, List<PropertyGridItem>> _categoryBuckets = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, PropertyGridItem> _itemByKey = new(StringComparer.Ordinal);
    private readonly List<PropertyGridItem> _allIndexedItems = new();
    private readonly Dictionary<string, int> _visibleIndexByKey = new(StringComparer.Ordinal);
    private readonly Dictionary<string, int> _visibleIndexByCategory = new(StringComparer.OrdinalIgnoreCase);
    private readonly List<PropertyGridItem> _matchedRoots = new();

    // Cache keys
    private IReadOnlyList<PropertyGridItem>? _lastItems;
    private int _lastItemsCount = -1;
    private int _lastSourceRevision = -1;
    private string _lastSearch = "";
    private PropertyGridSortMode _lastSortMode;
    private string _lastMiscCategory = "General";
    private int _lastCollapseVersion = -1;
    private bool _defaultExpandNested;
    private bool _hasProjected;

    public IReadOnlyList<PropertyGridVisibleEntry> Entries => _entries;
    public IReadOnlyList<string> Categories => _categoryOrder;
    public IReadOnlyList<PropertyGridItem> AllItems => _allIndexedItems;
    public int TotalMatchedCount { get; private set; }
    public int RealizedRowCount { get; private set; }
    public int ProjectionCount { get; private set; }
    public PropertyGridItem? FirstMatchedItem => _matchedRoots.Count > 0 ? _matchedRoots[0] : null;

    public void EnsureProjected(
        IReadOnlyList<PropertyGridItem> items,
        int sourceRevision,
        string searchQuery,
        PropertyGridSortMode sortMode,
        string miscCategory,
        HashSet<string> collapsedCategories,
        HashSet<string> expandedNested,
        HashSet<string> collapsedNested,
        bool defaultExpandNested,
        int collapseVersion)
    {
        string normalizedSearch = string.IsNullOrWhiteSpace(searchQuery) ? "" : searchQuery.Trim();
        string normalizedMisc = string.IsNullOrWhiteSpace(miscCategory) ? "General" : miscCategory;

        bool cacheHit = _hasProjected
            && ReferenceEquals(_lastItems, items)
            && _lastItemsCount == items.Count
            && _lastSourceRevision == sourceRevision
            && string.Equals(_lastSearch, normalizedSearch, StringComparison.Ordinal)
            && _lastSortMode == sortMode
            && string.Equals(_lastMiscCategory, normalizedMisc, StringComparison.Ordinal)
            && _lastCollapseVersion == collapseVersion
            && _defaultExpandNested == defaultExpandNested;

        if (cacheHit)
        {
            return;
        }

        _hasProjected = true;
        _lastItems = items;
        _lastItemsCount = items.Count;
        _lastSourceRevision = sourceRevision;
        _lastSearch = normalizedSearch;
        _lastSortMode = sortMode;
        _lastMiscCategory = normalizedMisc;
        _lastCollapseVersion = collapseVersion;
        _defaultExpandNested = defaultExpandNested;
        ProjectionCount++;

        _entries.Clear();
        _categoryOrder.Clear();
        _categoryBuckets.Clear();
        _itemByKey.Clear();
        _allIndexedItems.Clear();
        _visibleIndexByKey.Clear();
        _visibleIndexByCategory.Clear();
        _matchedRoots.Clear();
        RealizedRowCount = 0;
        TotalMatchedCount = 0;

        bool hasSearch = normalizedSearch.Length > 0;
        var matchedSubtrees = hasSearch ? new HashSet<string>(StringComparer.Ordinal) : null;

        for (int i = 0; i < items.Count; i++)
        {
            var item = items[i];
            IndexItemRecursive(item);
            if (!hasSearch)
            {
                _matchedRoots.Add(item);
                TotalMatchedCount++;
            }
            else
            {
                int subtreeMatches = CountMatchesRecursive(item, normalizedSearch, normalizedMisc, matchedSubtrees!);
                if (subtreeMatches > 0)
                {
                    _matchedRoots.Add(item);
                    TotalMatchedCount += subtreeMatches;
                }
            }
        }

        if (_matchedRoots.Count == 0)
        {
            return;
        }

        if (sortMode == PropertyGridSortMode.Categorized)
        {
            for (int i = 0; i < _matchedRoots.Count; i++)
            {
                var item = _matchedRoots[i];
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

                if (HasNonZeroOrder(bucket))
                {
                    bucket.Sort(static (a, b) => a.Order.CompareTo(b.Order));
                }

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

                if (!isCollapsed)
                {
                    for (int i = 0; i < bucket.Count; i++)
                    {
                        EmitItemRecursive(
                            bucket[i],
                            cat,
                            parentKey: null,
                            depth: 0,
                            hasSearch,
                            normalizedSearch,
                            normalizedMisc,
                            matchedSubtrees,
                            expandedNested,
                            collapsedNested,
                            defaultExpandNested);
                    }
                }
            }
        }
        else
        {
            var sorted = new List<PropertyGridItem>(_matchedRoots);
            sorted.Sort(static (a, b) =>
            {
                int cmp = string.Compare(a.Label, b.Label, StringComparison.OrdinalIgnoreCase);
                return cmp != 0 ? cmp : string.Compare(a.Key, b.Key, StringComparison.Ordinal);
            });

            for (int i = 0; i < sorted.Count; i++)
            {
                var item = sorted[i];
                string cat = string.IsNullOrWhiteSpace(item.Category) ? normalizedMisc : item.Category;
                EmitItemRecursive(
                    item,
                    cat,
                    parentKey: null,
                    depth: 0,
                    hasSearch,
                    normalizedSearch,
                    normalizedMisc,
                    matchedSubtrees,
                    expandedNested,
                    collapsedNested,
                    defaultExpandNested);
            }
        }
    }

    private void IndexItemRecursive(PropertyGridItem item)
    {
        _itemByKey[item.Key] = item;
        _allIndexedItems.Add(item);
        if (item.Children is { Count: > 0 } children)
        {
            for (int i = 0; i < children.Count; i++)
            {
                IndexItemRecursive(children[i]);
            }
        }
    }

    private static int CountMatchesRecursive(
        PropertyGridItem item,
        string query,
        string miscCategory,
        HashSet<string> matchedSubtrees)
    {
        bool selfMatches = MatchesSearch(item, query, miscCategory);
        int childMatches = 0;
        if (item.Children is { Count: > 0 } children)
        {
            for (int i = 0; i < children.Count; i++)
            {
                childMatches += CountMatchesRecursive(children[i], query, miscCategory, matchedSubtrees);
            }
        }
        int total = (selfMatches ? 1 : 0) + childMatches;
        if (total > 0)
        {
            matchedSubtrees.Add(item.Key);
        }
        return total;
    }

    private void EmitItemRecursive(
        PropertyGridItem item,
        string category,
        string? parentKey,
        int depth,
        bool hasSearch,
        string query,
        string miscCategory,
        HashSet<string>? matchedSubtrees,
        HashSet<string> expandedNested,
        HashSet<string> collapsedNested,
        bool defaultExpandNested)
    {
        bool hasChildren = item.Children is { Count: > 0 };
        bool baseExpanded = (defaultExpandNested || item.DefaultExpanded)
            ? !collapsedNested.Contains(item.Key)
            : expandedNested.Contains(item.Key);
        bool isExpanded = hasChildren && (hasSearch || baseExpanded);

        int rowIdx = _entries.Count;
        _visibleIndexByKey[item.Key] = rowIdx;
        _entries.Add(new PropertyGridVisibleEntry
        {
            IsCategory = false,
            CategoryName = category,
            CategoryItemCount = hasChildren ? item.Children!.Count : 0,
            CategoryCollapsed = false,
            Item = item,
            VisibleIndex = rowIdx,
            Depth = depth,
            HasChildren = hasChildren,
            IsExpanded = isExpanded,
            ParentKey = parentKey,
        });
        RealizedRowCount++;

        if (isExpanded && item.Children is { Count: > 0 } children)
        {
            bool selfMatched = hasSearch && MatchesSearch(item, query, miscCategory);
            for (int i = 0; i < children.Count; i++)
            {
                var child = children[i];
                if (hasSearch && !selfMatched && matchedSubtrees is not null && !matchedSubtrees.Contains(child.Key))
                {
                    continue;
                }
                EmitItemRecursive(
                    child,
                    category,
                    item.Key,
                    depth + 1,
                    hasSearch,
                    query,
                    miscCategory,
                    matchedSubtrees,
                    expandedNested,
                    collapsedNested,
                    defaultExpandNested);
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

    /// <summary>AOT-safe value comparison supporting boxed numeric equality and string lists.</summary>
    internal static bool ValuesEqual(object? a, object? b)
    {
        if (ReferenceEquals(a, b)) return true;
        if (a is null || b is null) return false;
        if (a.Equals(b)) return true;

        if (TryToDouble(a, out double da) && TryToDouble(b, out double db))
        {
            return Math.Abs(da - db) <= 1e-9;
        }

        if (a is IReadOnlyList<string> la && b is IReadOnlyList<string> lb)
        {
            if (la.Count != lb.Count) return false;
            for (int i = 0; i < la.Count; i++)
            {
                if (!string.Equals(la[i], lb[i], StringComparison.Ordinal)) return false;
            }
            return true;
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
