using System;
using System.Collections.Generic;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using AwAUI.UI;

namespace AwA.Arc.Planning;

/// <summary>Observable global filter state bus shared across all widgets hosted inside <see cref="DashboardHost"/>.</summary>
public sealed class DashboardFilterBus
{
    private readonly Dictionary<string, object?> _values = new(StringComparer.Ordinal);

    /// <summary>Raised whenever a global filter value is added, updated, removed, or cleared.</summary>
    public event Action<string?, object?>? Changed;

    public IReadOnlyDictionary<string, object?> Snapshot() => new Dictionary<string, object?>(_values, StringComparer.Ordinal);

    public object? Get(string key) => _values.TryGetValue(key, out var val) ? val : null;

    public T? Get<T>(string key, T? fallback = default)
        => _values.TryGetValue(key, out var val) && val is T typed ? typed : fallback;

    public void Set(string key, object? value)
    {
        ArgumentException.ThrowIfNullOrEmpty(key);
        if (_values.TryGetValue(key, out var existing) && Equals(existing, value)) return;
        _values[key] = value;
        Changed?.Invoke(key, value);
    }

    public bool Remove(string key)
    {
        if (!_values.Remove(key)) return false;
        Changed?.Invoke(key, null);
        return true;
    }

    public void Clear()
    {
        if (_values.Count == 0) return;
        _values.Clear();
        Changed?.Invoke(null, null);
    }
}

/// <summary>Context passed to a widget's <see cref="DashboardWidget.Render"/> and <see cref="DashboardWidget.RefreshAsync"/> delegates.</summary>
public sealed class DashboardWidgetContext
{
    private readonly DashboardFilterBus _filterBus;

    internal DashboardWidgetContext(
        string widgetId,
        DashboardFilterBus filterBus,
        DateTimeOffset? lastRefreshedAt,
        bool isStale,
        int refreshCount,
        int attemptNumber)
    {
        WidgetId = widgetId;
        _filterBus = filterBus;
        LastRefreshedAt = lastRefreshedAt;
        IsStale = isStale;
        RefreshCount = refreshCount;
        AttemptNumber = attemptNumber;
        GlobalFilters = filterBus.Snapshot();
    }

    public string WidgetId { get; }
    public IReadOnlyDictionary<string, object?> GlobalFilters { get; }
    public DateTimeOffset? LastRefreshedAt { get; }
    public bool IsStale { get; }
    public int RefreshCount { get; }
    public int AttemptNumber { get; }

    public T? GetFilter<T>(string key, T? fallback = default) => _filterBus.Get(key, fallback);
    public void SetFilter(string key, object? value) => _filterBus.Set(key, value);
}

/// <summary>Arbitrary reusable widget descriptor hosted by <see cref="DashboardHost"/>.</summary>
public sealed record DashboardWidget(
    string Id,
    string Title,
    Func<DashboardWidgetContext, Node> Render,
    int Col = 0,
    int Row = 0,
    int ColSpan = 4,
    int RowSpan = 2,
    int MinColSpan = 2,
    int MinRowSpan = 1,
    TimeSpan? RefreshInterval = null,
    TimeSpan? StaleAfter = null,
    Func<DashboardWidgetContext, CancellationToken, Task>? RefreshAsync = null,
    bool Draggable = true,
    bool Resizable = true,
    bool Closable = false,
    string? Category = null);

/// <summary>Notification payload when a widget hits an isolated render or refresh error.</summary>
public sealed record DashboardWidgetErrorEvent(string WidgetId, Exception Exception, string Phase);

/// <summary>AOT-safe JSON persistence helpers for <see cref="DashboardHost"/> layouts.</summary>
public static class DashboardLayoutSerializer
{
    public const int CurrentVersion = 1;

    public static string Serialize(DashboardLayoutSnapshot snapshot)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        return JsonSerializer.Serialize(snapshot, PlanningJsonContext.Default.DashboardLayoutSnapshot);
    }

    public static DashboardLayoutSnapshot? Deserialize(string json)
    {
        if (string.IsNullOrWhiteSpace(json)) return null;
        return JsonSerializer.Deserialize(json, PlanningJsonContext.Default.DashboardLayoutSnapshot);
    }
}
