using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace AwA.Arc;

/// <summary>Presentation surface mode for <see cref="Lookup"/>.</summary>
public enum LookupMode
{
    /// <summary>Anchored multi-column dropdown table.</summary>
    Dropdown,

    /// <summary>Centered modal dialog with multi-column table picker.</summary>
    Modal,
}

/// <summary>Selection cardinality for <see cref="Lookup"/>.</summary>
public enum LookupSelectionMode
{
    Single,
    Multiple,
}

/// <summary>Filter scope tab inside <see cref="Lookup"/>.</summary>
public enum LookupFilterTab
{
    All,
    Recent,
    Favorites,
}

/// <summary>Column definition for the multi-column table inside <see cref="Lookup"/>.</summary>
public sealed record LookupColumn(
    string Key,
    string Header,
    string? Width = null,
    bool AlignEnd = false,
    Func<LookupItem, string>? ValueAccessor = null);

/// <summary>Reflection-free row item model for <see cref="Lookup"/>.</summary>
public sealed record LookupItem(
    string Key,
    string Code,
    string Name,
    string? Mnemonic = null,
    string? Description = null,
    bool IsEnabled = true,
    IReadOnlyDictionary<string, string?>? Fields = null)
{
    /// <summary>Resolves cell text for a column key without runtime reflection.</summary>
    public string GetField(string columnKey)
    {
        if (string.Equals(columnKey, "code", StringComparison.OrdinalIgnoreCase)) return Code;
        if (string.Equals(columnKey, "name", StringComparison.OrdinalIgnoreCase)) return Name;
        if (string.Equals(columnKey, "mnemonic", StringComparison.OrdinalIgnoreCase)) return Mnemonic ?? string.Empty;
        if (string.Equals(columnKey, "description", StringComparison.OrdinalIgnoreCase)) return Description ?? string.Empty;
        if (Fields is not null && Fields.TryGetValue(columnKey, out var value) && value is not null)
        {
            return value;
        }
        return string.Empty;
    }

    /// <summary>Default substring match across code, name, mnemonic, description, and extra fields.</summary>
    public bool MatchesDefault(string query)
    {
        if (query.Length == 0) return true;
        if (Code.Contains(query, StringComparison.OrdinalIgnoreCase) ||
            Name.Contains(query, StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }
        if (Mnemonic is not null && Mnemonic.Contains(query, StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }
        if (Description is not null && Description.Contains(query, StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }
        if (Fields is not null)
        {
            foreach (var kv in Fields)
            {
                if (kv.Value is not null && kv.Value.Contains(query, StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }
        }
        return false;
    }
}

/// <summary>Paging and search parameters passed to <see cref="LookupAsyncLoader"/>.</summary>
public sealed record LookupQuery(string SearchText, int PageIndex, int PageSize);

/// <summary>Result page returned by <see cref="LookupAsyncLoader"/>.</summary>
public sealed record LookupPageResult(IReadOnlyList<LookupItem> Items, int TotalCount);

/// <summary>Cancellable async page loader callback for remote <see cref="Lookup"/> queries.</summary>
public delegate Task<LookupPageResult> LookupAsyncLoader(LookupQuery query, CancellationToken cancellationToken);
