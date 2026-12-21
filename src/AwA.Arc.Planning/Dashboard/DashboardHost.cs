using System;
using System.Collections.Generic;
using System.Globalization;
using System.Threading;
using System.Threading.Tasks;
using AwAUI;
using AwAUI.Platform;
using AwAUI.UI;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Planning;

/// <summary>
/// Reusable draggable/resizable dashboard host providing an arbitrary widget catalog,
/// global filter state bus (<see cref="DashboardFilterBus"/>), per-widget refresh/polling/stale indicators,
/// per-widget error boundary isolation with Retry, and AOT-safe JSON layout save/restore.
/// </summary>
public sealed partial class DashboardHost : Component
{
    private readonly State<int> _version = new(0);
    private readonly State<string> _announcement = new("");

    private readonly Dictionary<string, DashboardWidgetPlacementSnapshot> _placements = new(StringComparer.Ordinal);
    private readonly Dictionary<string, WidgetRuntimeState> _runtime = new(StringComparer.Ordinal);
    private readonly Dictionary<string, Timer> _pollTimers = new(StringComparer.Ordinal);
    private readonly List<DashboardWidget> _widgets = [];
    private IReadOnlyList<DashboardWidget>? _syncedWidgets;
    private DashboardFilterBus _filterBus = new();
    private DashboardFilterBus? _subscribedBus;
    private readonly Action<string?, object?> _filterChangedDelegate;

    private string? _draggingWidgetId;
    private string? _resizingWidgetId;
    private Point _dragStart;
    private DashboardWidgetPlacementSnapshot? _dragOrigin;
    private bool _initialized;

    // ---- Public Controlled API ----
    public IReadOnlyList<DashboardWidget>? Widgets { get; set; }
    public DashboardFilterBus? FilterBus { get; set; }
    public int Columns { get; set; } = 12;
    public double RowHeight { get; set; } = 96.0;
    public double Gap { get; set; } = 12.0;
    public bool ReadOnly { get; set; }
    public Func<DateTimeOffset>? Clock { get; set; }
    public string AriaLabel { get; set; } = "Dashboard";
    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    public Action<DashboardLayoutSnapshot>? OnLayoutChange { get; set; }
    public Action<DashboardWidgetErrorEvent>? OnWidgetError { get; set; }
    public Action<string>? OnWidgetRefresh { get; set; }
    public Action<string?, object?>? OnGlobalFilterChange { get; set; }

    public DashboardFilterBus ActiveFilterBus => _filterBus;

    public DashboardHost()
    {
        _filterChangedDelegate = (key, val) =>
        {
            OnGlobalFilterChange?.Invoke(key, val);
            Bump();
        };
    }

    // ---- Public Programmatic Commands ----

    public DashboardWidgetPlacementSnapshot? GetPlacement(string widgetId)
        => _placements.TryGetValue(widgetId, out var p) ? p : null;

    public bool IsWidgetStale(string widgetId)
    {
        var w = FindWidget(widgetId);
        if (w is null || w.StaleAfter is not { } staleAfter) return false;
        if (!_runtime.TryGetValue(widgetId, out var rt) || rt.LastRefreshedAt is not { } last) return true;
        return Now() - last >= staleAfter;
    }

    public string? GetWidgetError(string widgetId)
        => _runtime.TryGetValue(widgetId, out var rt) ? rt.LastError : null;

    /// <summary>Moves a widget to a new grid coordinate (clamped to column bounds with collision resolution).</summary>
    public void MoveWidget(string widgetId, int col, int row)
    {
        if (ReadOnly || !_placements.TryGetValue(widgetId, out var p)) return;
        int cols = Math.Max(1, Columns);
        int clampedCol = Math.Clamp(col, 0, Math.Max(0, cols - p.ColSpan));
        int clampedRow = Math.Max(0, row);
        _placements[widgetId] = p with { Col = clampedCol, Row = clampedRow };
        ResolveCollisions(widgetId);
        OnLayoutChange?.Invoke(ExportLayout());
        _announcement.Value = string.Concat("Moved widget ", widgetId, " to column ", (clampedCol + 1).ToString(CultureInfo.InvariantCulture), ", row ", (clampedRow + 1).ToString(CultureInfo.InvariantCulture));
        Bump();
    }

    /// <summary>Resizes a widget honoring min spans and grid column bounds.</summary>
    public void ResizeWidget(string widgetId, int colSpan, int rowSpan)
    {
        if (ReadOnly || !_placements.TryGetValue(widgetId, out var p)) return;
        var w = FindWidget(widgetId);
        int cols = Math.Max(1, Columns);
        int minC = Math.Max(1, w?.MinColSpan ?? 1);
        int minR = Math.Max(1, w?.MinRowSpan ?? 1);
        int nextC = Math.Clamp(colSpan, minC, Math.Max(minC, cols - p.Col));
        int nextR = Math.Max(minR, rowSpan);
        _placements[widgetId] = p with { ColSpan = nextC, RowSpan = nextR };
        ResolveCollisions(widgetId);
        OnLayoutChange?.Invoke(ExportLayout());
        Bump();
    }

    public void SetWidgetHidden(string widgetId, bool hidden)
    {
        if (!_placements.TryGetValue(widgetId, out var p)) return;
        _placements[widgetId] = p with { Hidden = hidden };
        OnLayoutChange?.Invoke(ExportLayout());
        Bump();
    }

    /// <summary>Triggers an immediate isolated refresh for a single widget.</summary>
    public async Task RefreshWidgetAsync(string widgetId)
    {
        var w = FindWidget(widgetId);
        if (w is null) return;
        var rt = GetOrCreateRuntime(widgetId);
        rt.IsRefreshing = true;
        rt.LastError = null;
        rt.AttemptNumber++;
        Bump();

        try
        {
            if (w.RefreshAsync is not null)
            {
                var ctx = new DashboardWidgetContext(w.Id, _filterBus, rt.LastRefreshedAt, isStale: false, rt.RefreshCount, rt.AttemptNumber);
                using var cts = new CancellationTokenSource();
                await w.RefreshAsync(ctx, cts.Token);
            }
            rt.LastRefreshedAt = Now();
            rt.RefreshCount++;
            rt.LastError = null;
            OnWidgetRefresh?.Invoke(widgetId);
        }
        catch (Exception ex)
        {
            rt.LastError = string.IsNullOrWhiteSpace(ex.Message) ? "Widget refresh failed." : ex.Message;
            OnWidgetError?.Invoke(new DashboardWidgetErrorEvent(widgetId, ex, "refresh"));
        }
        finally
        {
            rt.IsRefreshing = false;
            Bump();
        }
    }

    /// <summary>Clears any isolated error on a widget and retries rendering/refreshing it.</summary>
    public Task RetryWidgetAsync(string widgetId) => RefreshWidgetAsync(widgetId);

    /// <summary>Evaluates staleness across all widgets and refreshes UI badges.</summary>
    public void CheckStaleness() => Bump();

    /// <summary>Exports current widget placements as an AOT-serializable snapshot.</summary>
    public DashboardLayoutSnapshot ExportLayout()
    {
        var list = new List<DashboardWidgetPlacementSnapshot>(_widgets.Count);
        for (int i = 0; i < _widgets.Count; i++)
        {
            string id = _widgets[i].Id;
            if (_placements.TryGetValue(id, out var p)) list.Add(p);
        }
        return new DashboardLayoutSnapshot(DashboardLayoutSerializer.CurrentVersion, Math.Max(1, Columns), list);
    }

    /// <summary>Serializes the dashboard grid layout as AOT-safe JSON.</summary>
    public string SerializeLayoutJson() => DashboardLayoutSerializer.Serialize(ExportLayout());

    /// <summary>Applies a previously saved layout snapshot (preserving widgets not present in snapshot).</summary>
    public void ApplyLayoutSnapshot(DashboardLayoutSnapshot snapshot)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        int cols = Math.Max(1, Columns);
        for (int i = 0; i < snapshot.Widgets.Count; i++)
        {
            var p = snapshot.Widgets[i];
            if (!_placements.ContainsKey(p.Id)) continue;
            var w = FindWidget(p.Id);
            int spanC = Math.Clamp(p.ColSpan, Math.Max(1, w?.MinColSpan ?? 1), cols);
            int col = Math.Clamp(p.Col, 0, Math.Max(0, cols - spanC));
            _placements[p.Id] = p with { Col = col, Row = Math.Max(0, p.Row), ColSpan = spanC, RowSpan = Math.Max(1, p.RowSpan) };
        }
        Bump();
    }

    /// <summary>Deserializes and applies an AOT-safe JSON layout snapshot.</summary>
    public bool ApplyLayoutJson(string json)
    {
        var snap = DashboardLayoutSerializer.Deserialize(json);
        if (snap is null) return false;
        ApplyLayoutSnapshot(snap);
        return true;
    }

    // ---- Lifecycle ----
    protected override void OnMount()
    {
        SyncTimers();
    }

    protected override void OnUnmount()
    {
        StopAllTimers();
        if (_subscribedBus is not null)
        {
            _subscribedBus.Changed -= _filterChangedDelegate;
            _subscribedBus = null;
        }
    }

    protected override Node Build()
    {
        SyncProps();
        _ = _version.Value;

        int cols = Math.Max(1, Columns);
        double rowH = Math.Max(40.0, RowHeight);
        double gap = Math.Max(0.0, Gap);
        int maxRow = 2;
        for (int i = 0; i < _widgets.Count; i++)
        {
            var p = _placements[_widgets[i].Id];
            if (!p.Hidden && p.Row + p.RowSpan > maxRow) maxRow = p.Row + p.RowSpan;
        }

        double totalHeight = maxRow * rowH + Math.Max(0, maxRow - 1) * gap;
        var widgetNodes = new NodeList(_widgets.Count);
        for (int i = 0; i < _widgets.Count; i++)
        {
            var w = _widgets[i];
            var p = _placements[w.Id];
            if (p.Hidden) continue;
            widgetNodes.Add(BuildWidgetFrame(w, p, cols, rowH, gap));
        }

        var canvas = new Div
        {
            Class = "relative w-full min-w-0",
            Style = string.Create(CultureInfo.InvariantCulture, $"min-height: {totalHeight:0}px;"),
            Children = widgetNodes,
            OnPointerMove = e =>
            {
                if (_dragOrigin is null) return;
                double dx = e.Position.X - _dragStart.X;
                double dy = e.Position.Y - _dragStart.Y;
                int colDelta = (int)Math.Round(dx / 80.0);
                int rowDelta = (int)Math.Round(dy / (rowH + gap));
                if (_draggingWidgetId is { } dw && (colDelta != 0 || rowDelta != 0))
                {
                    MoveWidget(dw, _dragOrigin.Col + colDelta, _dragOrigin.Row + rowDelta);
                }
                else if (_resizingWidgetId is { } rw && (colDelta != 0 || rowDelta != 0))
                {
                    ResizeWidget(rw, _dragOrigin.ColSpan + colDelta, _dragOrigin.RowSpan + rowDelta);
                }
            },
            OnPointerUp = _ =>
            {
                _draggingWidgetId = null;
                _resizingWidgetId = null;
                _dragOrigin = null;
            },
        };

        var root = new Div
        {
            Children = [canvas, PlanningParts.Announcer(() => _announcement.Value)],
        };
        root.Attributes["role"] = "region";
        root.Attributes["aria-label"] = AriaLabel;

        return PlanningParts.Style(
            root,
            "arc-dashboard-host",
            "flex w-full min-w-0 flex-col p-2 bg-background text-foreground",
            Class,
            Rest);
    }

    private Div BuildWidgetFrame(DashboardWidget w, DashboardWidgetPlacementSnapshot p, int cols, double rowH, double gap)
    {
        var rt = GetOrCreateRuntime(w.Id);
        bool isStale = IsWidgetStale(w.Id);
        double leftPct = p.Col * 100.0 / cols;
        double widthPct = p.ColSpan * 100.0 / cols;
        double topPx = p.Row * (rowH + gap);
        double heightPx = p.RowSpan * rowH + Math.Max(0, p.RowSpan - 1) * gap;

        var headerRight = new NodeList(3);
        if (isStale)
        {
            var stale = new Badge
            {
                Variant = BadgeVariant.Warning,
                Rest = new AttributeDictionary { ["data-slot"] = "arc-dashboard-stale-badge" },
                Children = [new UIText("Stale")],
            };
            headerRight.Add(stale);
        }
        headerRight.Add(PlanningParts.ToolbarButton(
            null,
            () => _ = RefreshWidgetAsync(w.Id),
            ArcIcons.RefreshCw,
            disabled: rt.IsRefreshing,
            ariaLabel: "Refresh " + w.Title,
            slot: "arc-dashboard-widget-refresh",
            extraClass: "h-6 w-6 px-0 border-0 bg-transparent"));
        if (w.Closable && !ReadOnly)
        {
            headerRight.Add(PlanningParts.ToolbarButton(
                null,
                () => SetWidgetHidden(w.Id, true),
                ArcIcons.X,
                ariaLabel: "Close " + w.Title,
                extraClass: "h-6 w-6 px-0 border-0 bg-transparent"));
        }

        var header = new Div
        {
            Class = "flex items-center justify-between gap-2 border-b border-border-subtle bg-surface-raised px-3 py-1.5 select-none" +
                    (w.Draggable && !ReadOnly ? " cursor-grab" : ""),
            Children =
            [
                new UIText(w.Title) { Class = "text-xs font-semibold text-foreground truncate" },
                new Div { Class = "flex items-center gap-1 shrink-0", Children = headerRight },
            ],
            OnPointerDown = e =>
            {
                if (!w.Draggable || ReadOnly) return;
                _draggingWidgetId = w.Id;
                _dragStart = e.Position;
                _dragOrigin = p;
                e.StopPropagation();
            },
        };
        header.Attributes["data-slot"] = "arc-dashboard-widget-header";

        // Per-widget error boundary isolation!
        Node bodyContent;
        if (!string.IsNullOrEmpty(rt.LastError))
        {
            bodyContent = BuildErrorCard(w.Id, rt.LastError);
        }
        else
        {
            try
            {
                var ctx = new DashboardWidgetContext(w.Id, _filterBus, rt.LastRefreshedAt, isStale, rt.RefreshCount, rt.AttemptNumber);
                bodyContent = w.Render(ctx);
            }
            catch (Exception ex)
            {
                string msg = string.IsNullOrWhiteSpace(ex.Message) ? "Widget failed to render." : ex.Message;
                rt.LastError = msg;
                OnWidgetError?.Invoke(new DashboardWidgetErrorEvent(w.Id, ex, "render"));
                bodyContent = BuildErrorCard(w.Id, msg);
            }
        }

        var frameChildren = new NodeList(3)
        {
            header,
            new Div { Class = "flex-1 min-h-0 p-3 overflow-auto", Children = [bodyContent] },
        };

        if (w.Resizable && !ReadOnly)
        {
            var handle = new Div
            {
                Class = "absolute right-0.5 bottom-0.5 size-3 cursor-se-resize rounded-sm bg-border-strong/60 hover:bg-accent",
                OnPointerDown = e =>
                {
                    _resizingWidgetId = w.Id;
                    _dragStart = e.Position;
                    _dragOrigin = p;
                    e.StopPropagation();
                },
            };
            handle.Attributes["data-slot"] = "arc-dashboard-resize-handle";
            handle.Attributes["aria-label"] = "Resize " + w.Title;
            frameChildren.Add(handle);
        }

        var card = new Div
        {
            Class = "arc-plan-widget absolute flex flex-col overflow-hidden rounded-panel border border-border bg-surface shadow-resting",
            Style = string.Create(
                CultureInfo.InvariantCulture,
                $"left: calc({leftPct:0.###}% + {gap * 0.5:0}px); width: calc({widthPct:0.###}% - {gap:0}px); top: {topPx:0}px; height: {heightPx:0}px;"),
            TabIndex = 0,
            Children = frameChildren,
            OnKeyDown = e =>
            {
                if (ReadOnly || (e.Modifiers & KeyModifiers.Alt) == 0) return;
                if (e.Key == "ArrowLeft") MoveWidget(w.Id, p.Col - 1, p.Row);
                else if (e.Key == "ArrowRight") MoveWidget(w.Id, p.Col + 1, p.Row);
                else if (e.Key == "ArrowUp") MoveWidget(w.Id, p.Col, p.Row - 1);
                else if (e.Key == "ArrowDown") MoveWidget(w.Id, p.Col, p.Row + 1);
            },
        };
        card.Attributes["data-slot"] = "arc-dashboard-widget";
        card.Attributes["data-widget-id"] = w.Id;
        card.Attributes["role"] = "article";
        card.Attributes["aria-label"] = w.Title;
        return card;
    }

    private Div BuildErrorCard(string widgetId, string message)
    {
        var el = new Div
        {
            Class = "flex flex-col items-start justify-center gap-2 rounded-control border border-danger/30 bg-danger-subtle p-3 text-xs text-danger",
            Children =
            [
                new UIText(message) { Class = "font-medium" },
                PlanningParts.ToolbarButton("Retry", () => _ = RetryWidgetAsync(widgetId), ArcIcons.RefreshCw, slot: "arc-dashboard-widget-retry"),
            ],
        };
        el.Attributes["data-slot"] = "arc-dashboard-widget-error";
        el.Attributes["role"] = "alert";
        return el;
    }

    private void ResolveCollisions(string movedId)
    {
        if (!_placements.TryGetValue(movedId, out var moved)) return;
        foreach (var id in new List<string>(_placements.Keys))
        {
            if (string.Equals(id, movedId, StringComparison.Ordinal)) continue;
            var other = _placements[id];
            if (other.Hidden) continue;
            bool overlapX = moved.Col < other.Col + other.ColSpan && other.Col < moved.Col + moved.ColSpan;
            bool overlapY = moved.Row < other.Row + other.RowSpan && other.Row < moved.Row + moved.RowSpan;
            if (overlapX && overlapY)
            {
                _placements[id] = other with { Row = moved.Row + moved.RowSpan };
            }
        }
    }

    private void SyncProps()
    {
        var bus = FilterBus ?? _filterBus;
        if (!ReferenceEquals(_subscribedBus, bus))
        {
            if (_subscribedBus is not null) _subscribedBus.Changed -= _filterChangedDelegate;
            _filterBus = bus;
            _subscribedBus = bus;
            _subscribedBus.Changed += _filterChangedDelegate;
        }

        var widgets = Widgets ?? Array.Empty<DashboardWidget>();
        if (_initialized && ReferenceEquals(_syncedWidgets, widgets)) return;
        _initialized = true;
        _syncedWidgets = widgets;
        _widgets.Clear();
        _widgets.AddRange(widgets);

        int cols = Math.Max(1, Columns);
        for (int i = 0; i < _widgets.Count; i++)
        {
            var w = _widgets[i];
            if (!_placements.ContainsKey(w.Id))
            {
                int spanC = Math.Clamp(w.ColSpan, Math.Max(1, w.MinColSpan), cols);
                int col = Math.Clamp(w.Col, 0, Math.Max(0, cols - spanC));
                _placements[w.Id] = new DashboardWidgetPlacementSnapshot(w.Id, col, Math.Max(0, w.Row), spanC, Math.Max(1, w.RowSpan));
            }
            GetOrCreateRuntime(w.Id);
        }
        SyncTimers();
    }

    private void SyncTimers()
    {
        StopAllTimers();
        for (int i = 0; i < _widgets.Count; i++)
        {
            var w = _widgets[i];
            if (w.RefreshInterval is { } interval && interval >= TimeSpan.FromMilliseconds(250))
            {
                string id = w.Id;
                _pollTimers[id] = new Timer(_ =>
                {
                    _ = RefreshWidgetAsync(id);
                }, null, interval, interval);
            }
        }
    }

    private void StopAllTimers()
    {
        foreach (var t in _pollTimers.Values)
        {
            t.Dispose();
        }
        _pollTimers.Clear();
    }

    private WidgetRuntimeState GetOrCreateRuntime(string id)
    {
        if (!_runtime.TryGetValue(id, out var rt))
        {
            rt = new WidgetRuntimeState();
            _runtime[id] = rt;
        }
        return rt;
    }

    private DashboardWidget? FindWidget(string id)
    {
        for (int i = 0; i < _widgets.Count; i++)
        {
            if (string.Equals(_widgets[i].Id, id, StringComparison.Ordinal)) return _widgets[i];
        }
        return null;
    }

    private DateTimeOffset Now() => Clock?.Invoke() ?? DateTimeOffset.UtcNow;
    private void Bump() => _version.Value = _version.Peek() + 1;

    private sealed class WidgetRuntimeState
    {
        public DateTimeOffset? LastRefreshedAt { get; set; }
        public int RefreshCount { get; set; }
        public int AttemptNumber { get; set; }
        public bool IsRefreshing { get; set; }
        public string? LastError { get; set; }
    }
}
