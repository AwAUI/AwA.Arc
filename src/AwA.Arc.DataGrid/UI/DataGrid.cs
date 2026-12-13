using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using AwA.Arc.Motion;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.DataGrid;

/// <summary>
/// Full-featured spreadsheet-grade interactive DataGrid component for AwAUI:
/// virtualized scrolling for 10,000+ rows, pinned left/right columns, pinned top/bottom rows,
/// multi-column sorting, per-column expression filtering, nested grouping with aggregates,
/// sticky rolling totals footer, active cell &amp; multi-range selection, draggable smart fill handle,
/// inline typed editing with validation, full Undo/Redo, clipboard TSV/CSV copy/cut/paste,
/// find &amp; replace bar, layout state persistence, and CSV/TSV/JSON/XLSX export.
/// </summary>
public sealed partial class DataGrid : Component
{
    private readonly DataGridStore _internalStore = new();
    private DataGridStore? _boundStore;
    private IReadOnlyList<DataGridColumn>? _lastColumnsProp;
    private IReadOnlyList<DataGridRow>? _lastRowsProp;

    private readonly DataGridSelection _selection = new();
    private readonly DataGridEditSession _editSession = new();
    private readonly DataGridFindController _findController = new();

    private readonly State<string> _searchQuery = new(string.Empty);
    private readonly State<List<DataGridSort>> _sorts = new(static () => new List<DataGridSort>());
    private readonly State<Dictionary<string, DataGridFilter>> _filters = new(static () => new Dictionary<string, DataGridFilter>(StringComparer.Ordinal));
    private readonly State<List<string>> _groupBy = new(static () => new List<string>());
    private readonly State<HashSet<string>> _collapsedGroups = new(static () => new HashSet<string>(StringComparer.Ordinal));
    private readonly State<HashSet<string>> _hiddenCols = new(static () => new HashSet<string>(StringComparer.Ordinal));
    private readonly State<List<string>> _columnOrder = new(static () => new List<string>());
    private readonly State<Dictionary<string, DataGridPinSide>> _pinOverrides = new(static () => new Dictionary<string, DataGridPinSide>(StringComparer.Ordinal));
    private readonly State<Dictionary<string, double>> _colWidths = new(static () => new Dictionary<string, double>(StringComparer.Ordinal));
    private readonly State<DataGridDensity> _density = new(DataGridDensity.Standard);
    private readonly State<bool> _filterRowOpen = new(false);
    private readonly State<bool> _columnsMenuOpen = new(false);
    private readonly State<bool> _groupMenuOpen = new(false);
    private readonly State<bool> _exportMenuOpen = new(false);
    private readonly State<bool> _findOpen = new(false);
    private readonly State<string> _findQuery = new(string.Empty);
    private readonly State<string> _replaceDraft = new(string.Empty);
    private readonly State<bool> _findMatchCase = new(false);
    private readonly State<bool> _findMatchWholeCell = new(false);
    private readonly State<float> _scrollTop = new(0f);
    private readonly State<float> _scrollLeft = new(0f);
    private readonly State<int> _revision = new(0);
    private readonly State<string?> _statusMessage = new((string?)null);
    private readonly State<HashSet<string>> _flashedKeys = new(static () => new HashSet<string>(StringComparer.Ordinal));

    private readonly Ref<Element> _rootRef = new();
    private readonly Ref<Element> _bodyRef = new();
    private readonly RowFlipAnimator _flipAnimator = new();
    private readonly List<Element> _resizingColElements = new();
    private IDisposable? _flashTimer;
    private bool _initialized;
    private int _buildCount;

    internal int BuildCount => _buildCount;

    // Pointer interaction states
    private bool _draggingSelection;
    private bool _draggingFill;
    private DataGridCellAddress? _fillTarget;
    private DataGridCellAddress? _lastDragCell;
    private long? _dragPointerId;
    private string? _resizingColKey;
    private Element? _resizingHandleEl;
    private double _resizeStartX;
    private double _resizeStartW;
    private double _resizePendingW;
    private bool _hasPendingResize;
    private long? _resizePointerId;
    private double _lastClickMs = -1000.0;
    private DataGridCellAddress? _lastClickAddr;

    // Cached view & layout
    private DataGridView _currentView = DataGridView.Empty;
    private DataGridViewportLayout _currentLayout = DataGridViewportLayout.Empty;
    private int _cachedViewKey = int.MinValue;

    /// <summary>Optional external <see cref="DataGridStore"/> to bind directly.</summary>
    public DataGridStore? Store { get; set; }

    /// <summary>Column definitions used when <see cref="Store"/> is not provided.</summary>
    public IReadOnlyList<DataGridColumn>? Columns { get; set; }

    /// <summary>Row records used when <see cref="Store"/> is not provided.</summary>
    public IReadOnlyList<DataGridRow>? Rows { get; set; }

    public string? Title { get; set; }

    public bool ShowToolbar { get; set; } = true;

    public bool ShowRowNumbers { get; set; } = true;

    public bool ShowCheckboxes { get; set; } = true;

    public bool ShowTotals { get; set; } = true;

    public bool ShowStatusBar { get; set; } = true;

    public bool Striped { get; set; }

    public float Height { get; set; } = 460f;

    public DataGridDensity DefaultDensity { get; set; } = DataGridDensity.Standard;

    public string SearchPlaceholder { get; set; } = "Search...";

    public CultureInfo? Culture { get; set; }

    public Action<IReadOnlyList<DataGridCellChange>, DataGridChangeReason>? OnCellsChanged { get; set; }

    public Action<DataGridSelection>? OnSelectionChanged { get; set; }

    public Action<DataGridExportFormat, string>? OnExportText { get; set; }

    public Action<byte[]>? OnExportXlsx { get; set; }

    public Action<DataGridRow>? OnRowClick { get; set; }

    public Action<DataGridLayoutState>? OnLayoutChanged { get; set; }

    public string? Class { get; set; }

    [CaptureUnmatchedAttributes]
    public AttributeDictionary? Rest { get; set; }

    /// <summary>The active store backing this grid (either <see cref="Store"/> or an internal store).</summary>
    public DataGridStore ActiveStore => Store ?? _internalStore;

    /// <summary>Current selection state.</summary>
    public DataGridSelection Selection => _selection;

    /// <summary>Current find controller.</summary>
    public DataGridFindController FindController => _findController;

    public bool CanUndo => ActiveStore.CanUndo;

    public bool CanRedo => ActiveStore.CanRedo;

    public void Undo()
    {
        DataGridCommand? cmd = ActiveStore.Undo();
        if (cmd is not null)
        {
            if (cmd.SelectionRange.HasValue)
            {
                _selection.SelectRange(cmd.SelectionRange.Value);
            }
            FlashChanges(cmd.CellChanges);
            _statusMessage.Value = "Undid: " + cmd.Description;
            BumpRevision();
        }
    }

    public void Redo()
    {
        DataGridCommand? cmd = ActiveStore.Redo();
        if (cmd is not null)
        {
            if (cmd.SelectionRange.HasValue)
            {
                _selection.SelectRange(cmd.SelectionRange.Value);
            }
            FlashChanges(cmd.CellChanges);
            _statusMessage.Value = "Redid: " + cmd.Description;
            BumpRevision();
        }
    }

    public void OpenFind()
    {
        _findController.IsOpen = true;
        _findOpen.Value = true;
    }

    public void CloseFind()
    {
        _findController.IsOpen = false;
        _findOpen.Value = false;
    }

    /// <summary>Captures the current column order, widths, visibility, pinning, sorts, filters, grouping, and density.</summary>
    public DataGridLayoutState GetLayoutState()
    {
        DataGridStore store = ActiveStore;
        var pinOverrides = _pinOverrides.Peek();
        var leftPins = new List<string>();
        var rightPins = new List<string>();
        for (int i = 0; i < store.ColumnCount; i++)
        {
            DataGridColumn col = store.Columns[i];
            DataGridPinSide side = pinOverrides.TryGetValue(col.Key, out DataGridPinSide ov) ? ov : col.PinSide;
            if (side == DataGridPinSide.Left) leftPins.Add(col.Key);
            else if (side == DataGridPinSide.Right) rightPins.Add(col.Key);
        }

        var filterStates = new Dictionary<string, DataGridFilterState>(StringComparer.Ordinal);
        foreach (var kv in _filters.Peek())
        {
            filterStates[kv.Key] = new DataGridFilterState
            {
                Expression = kv.Value.Expression,
                Values = kv.Value.Values is { Count: > 0 } vals ? new List<string>(vals) : null,
            };
        }

        return new DataGridLayoutState
        {
            Version = 1,
            ColumnOrder = _columnOrder.Peek().Count > 0 ? new List<string>(_columnOrder.Peek()) : store.Columns.Select(static c => c.Key).ToList(),
            ColumnWidths = new Dictionary<string, double>(_colWidths.Peek(), StringComparer.Ordinal),
            HiddenColumns = _hiddenCols.Peek().ToList(),
            LeftPinnedColumns = leftPins,
            RightPinnedColumns = rightPins,
            SortDescriptions = new List<DataGridSort>(_sorts.Peek()),
            Filters = filterStates,
            GroupBy = new List<string>(_groupBy.Peek()),
            Density = _density.Peek(),
        };
    }

    /// <summary>Applies a previously persisted <see cref="DataGridLayoutState"/> to this grid.</summary>
    public void SetLayoutState(DataGridLayoutState state)
    {
        ArgumentNullException.ThrowIfNull(state);

        if (state.ColumnOrder is not null)
        {
            _columnOrder.Value = new List<string>(state.ColumnOrder);
        }
        if (state.ColumnWidths is not null)
        {
            _colWidths.Value = new Dictionary<string, double>(state.ColumnWidths, StringComparer.Ordinal);
        }
        if (state.HiddenColumns is not null)
        {
            _hiddenCols.Value = new HashSet<string>(state.HiddenColumns, StringComparer.Ordinal);
        }

        var pins = new Dictionary<string, DataGridPinSide>(StringComparer.Ordinal);
        if (state.LeftPinnedColumns is not null)
        {
            foreach (string key in state.LeftPinnedColumns) pins[key] = DataGridPinSide.Left;
        }
        if (state.RightPinnedColumns is not null)
        {
            foreach (string key in state.RightPinnedColumns) pins[key] = DataGridPinSide.Right;
        }
        if (state.LeftPinnedColumns is not null || state.RightPinnedColumns is not null)
        {
            // Explicitly unpin columns not listed in either side
            foreach (DataGridColumn col in ActiveStore.Columns)
            {
                pins.TryAdd(col.Key, DataGridPinSide.None);
            }
            _pinOverrides.Value = pins;
        }

        _sorts.Value = new List<DataGridSort>(state.SortDescriptions ?? []);

        var nextFilters = new Dictionary<string, DataGridFilter>(StringComparer.Ordinal);
        if (state.Filters is not null)
        {
            foreach (var kv in state.Filters)
            {
                nextFilters[kv.Key] = new DataGridFilter(kv.Value.Expression, kv.Value.Values);
            }
        }
        _filters.Value = nextFilters;
        _groupBy.Value = new List<string>(state.GroupBy ?? []);
        _density.Value = state.Density;
        _cachedViewKey = int.MinValue;
        BumpRevision();
    }

    public string ExportCsv(DataGridExportScope scope = DataGridExportScope.Filtered)
        => DataGridExporter.ExportToCsv(ActiveStore, _currentView, scope, _selection, includeHeaders: true, neutralizeFormulas: true, EffectiveCulture);

    public string ExportTsv(DataGridExportScope scope = DataGridExportScope.Filtered)
        => DataGridExporter.ExportToTsv(ActiveStore, _currentView, scope, _selection, includeHeaders: true, EffectiveCulture);

    public string ExportJson(DataGridExportScope scope = DataGridExportScope.Filtered)
        => DataGridExporter.ExportToJson(ActiveStore, _currentView, scope, _selection, indented: true);

    public byte[] ExportXlsx(DataGridExportScope scope = DataGridExportScope.Filtered)
        => DataGridExporter.ExportToXlsx(ActiveStore, _currentView, scope, _selection);

    protected override void OnUnmount()
    {
        ClearColumnResizeOverrides();
        _flashTimer?.Dispose();
        _flashTimer = null;
        if (_boundStore is not null)
        {
            _boundStore.Changed -= HandleStoreChanged;
            _boundStore.CellsChanged -= HandleStoreCellsChanged;
            _boundStore = null;
        }
        _flipAnimator.Dispose();
    }

    private CultureInfo EffectiveCulture => Culture ?? CultureInfo.InvariantCulture;

    private void SyncStoreBinding()
    {
        DataGridStore target = ActiveStore;
        if (!ReferenceEquals(_boundStore, target))
        {
            if (_boundStore is not null)
            {
                _boundStore.Changed -= HandleStoreChanged;
                _boundStore.CellsChanged -= HandleStoreCellsChanged;
            }
            _boundStore = target;
            _boundStore.Changed += HandleStoreChanged;
            _boundStore.CellsChanged += HandleStoreCellsChanged;
            _cachedViewKey = int.MinValue;
        }

        if (Store is null)
        {
            if (Columns is not null && !ReferenceEquals(_lastColumnsProp, Columns))
            {
                _lastColumnsProp = Columns;
                _internalStore.SetColumns(Columns);
            }
            if (Rows is not null && !ReferenceEquals(_lastRowsProp, Rows))
            {
                _lastRowsProp = Rows;
                _internalStore.SetRows(Rows);
            }
        }
    }

    private void HandleStoreChanged()
    {
        _cachedViewKey = int.MinValue;
        if (IsMounted)
        {
            BumpRevision();
        }
    }

    private void HandleStoreCellsChanged(IReadOnlyList<DataGridCellChange> changes, DataGridChangeReason reason)
    {
        OnCellsChanged?.Invoke(changes, reason);
    }

    private void BumpRevision() => _revision.Value = _revision.Peek() + 1;

    private void NotifyLayoutChanged() => OnLayoutChanged?.Invoke(GetLayoutState());

    private double GetColumnWidth(DataGridColumn col, Dictionary<string, double> widthOverrides)
        => widthOverrides.TryGetValue(col.Key, out double w) ? col.ClampWidth(w) : col.ClampWidth(col.Width);

    protected override Node Build()
    {
        _buildCount++;
        SyncStoreBinding();
        DataGridStore store = ActiveStore;

        if (!_initialized)
        {
            _initialized = true;
            _density.Value = DefaultDensity;
            var initialHidden = new HashSet<string>(StringComparer.Ordinal);
            for (int i = 0; i < store.ColumnCount; i++)
            {
                if (store.Columns[i].Hidden) initialHidden.Add(store.Columns[i].Key);
            }
            _hiddenCols.Value = initialHidden;
            if (store.RowCount > 0 && store.ColumnCount > 0 && !_selection.HasSelection)
            {
                _selection.SelectCell(0, 0);
            }
        }

        // Subscribe to reactive states
        string searchQuery = _searchQuery.Value;
        List<DataGridSort> sorts = _sorts.Value;
        Dictionary<string, DataGridFilter> filters = _filters.Value;
        List<string> groupBy = _groupBy.Value;
        HashSet<string> collapsedGroups = _collapsedGroups.Value;
        HashSet<string> hiddenCols = _hiddenCols.Value;
        List<string> colOrder = _columnOrder.Value;
        Dictionary<string, DataGridPinSide> pinOverrides = _pinOverrides.Value;
        Dictionary<string, double> colWidths = _colWidths.Value;
        DataGridDensity density = _density.Value;
        bool filterRowOpen = _filterRowOpen.Value;
        bool colsMenuOpen = _columnsMenuOpen.Value;
        bool groupMenuOpen = _groupMenuOpen.Value;
        bool exportMenuOpen = _exportMenuOpen.Value;
        bool findOpen = _findOpen.Value;
        string findQuery = _findQuery.Value;
        string replaceDraft = _replaceDraft.Value;
        bool findMatchCase = _findMatchCase.Value;
        bool findMatchWhole = _findMatchWholeCell.Value;
        float scrollTop = _scrollTop.Value;
        float scrollLeft = _scrollLeft.Value;
        _ = _revision.Value;
        string? statusMsg = _statusMessage.Value;
        HashSet<string> flashedKeys = _flashedKeys.Value;

        // Build or reuse memoized DataGridView
        int viewKey = HashCode.Combine(
            store.Version,
            searchQuery,
            sorts.Count,
            filters.Count,
            groupBy.Count,
            collapsedGroups.Count,
            hiddenCols.Count,
            pinOverrides.Count);

        viewKey = HashCode.Combine(viewKey, colOrder.Count, EffectiveCulture.Name);

        if (_cachedViewKey != viewKey || _currentView.StoreVersion != store.Version)
        {
            var query = new DataGridViewQuery
            {
                Sorts = sorts,
                Filters = filters,
                SearchQuery = searchQuery,
                GroupBy = groupBy,
                CollapsedGroups = collapsedGroups,
                HiddenColumns = hiddenCols,
                ColumnOrder = colOrder.Count > 0 ? colOrder : null,
                PinOverrides = pinOverrides.Count > 0 ? pinOverrides : null,
                Culture = EffectiveCulture,
            };
            _currentView = DataGridView.Build(store, query);
            _cachedViewKey = viewKey;
            _selection.Clamp(_currentView.DisplayRows.Count, _currentView.VisibleColumns.Count);
        }

        DataGridView view = _currentView;

        // Sync find matches when find bar is open
        if (findOpen)
        {
            _findController.IsOpen = true;
            _findController.Query = findQuery;
            _findController.MatchCase = findMatchCase;
            _findController.MatchWholeCell = findMatchWhole;
            _findController.Search(store, view, EffectiveCulture);
        }

        double rowHeight = DataGridViewportLayout.RowHeightFor(density);
        double viewHeight = Math.Max(180.0, Height);
        var widthsArr = new double[view.VisibleColumns.Count];
        for (int c = 0; c < view.VisibleColumns.Count; c++)
        {
            widthsArr[c] = GetColumnWidth(view.VisibleColumns[c], colWidths);
        }

        _currentLayout = DataGridViewportLayout.Compute(
            totalRowCount: view.BodyLines.Count,
            rowHeight: rowHeight,
            scrollTop: scrollTop,
            viewportHeight: viewHeight,
            columnWidths: widthsArr,
            scrollLeft: scrollLeft,
            viewportWidth: double.PositiveInfinity,
            overscanRows: 6);

        var rootChildren = new NodeList();

        if (ShowToolbar)
        {
            rootChildren.Add(BuildToolbar(
                store, view, searchQuery, filters, groupBy, hiddenCols, pinOverrides,
                density, filterRowOpen, colsMenuOpen, groupMenuOpen, exportMenuOpen, findOpen));
        }

        if (findOpen)
        {
            rootChildren.Add(BuildFindBar(store, view, findQuery, replaceDraft, findMatchCase, findMatchWhole));
        }

        if (ShowCheckboxes && _selection.SelectedRowIds.Count > 0)
        {
            rootChildren.Add(BuildSelectionActionBar(store, view));
        }

        rootChildren.Add(BuildViewport(
            store, view, _currentLayout, sorts, filters, filterRowOpen, colWidths,
            pinOverrides, collapsedGroups, flashedKeys, viewHeight));

        if (ShowStatusBar)
        {
            rootChildren.Add(BuildStatusBar(store, view, statusMsg));
        }

        var root = new Div
        {
            Ref = _rootRef,
            Class = "relative flex w-full flex-col overflow-hidden rounded-panel border border-border bg-surface text-foreground shadow-resting",
            Children = rootChildren,
        };
        return ArcDataGridParts.Style(root, "arc-datagrid", root.Class.Text, Class, Rest);
    }

    private Node BuildStatusBar(DataGridStore store, DataGridView view, string? statusMsg)
    {
        var leftItems = new NodeList();
        string addr = _selection.FormatAddress();
        if (addr.Length > 0)
        {
            leftItems.Add(new Span(addr)
            {
                Class = "font-mono text-xs font-medium text-foreground tabular-nums",
            });

            if (_selection.PrimaryRange is { } range)
            {
                DataGridCellRange norm = range.Normalize();
                int cellCount = 0;
                int numCount = 0;
                decimal sum = 0m;
                for (int r = norm.MinRow; r <= norm.MaxRow && r < view.DisplayRows.Count; r++)
                {
                    DataGridRow row = view.DisplayRows[r];
                    for (int c = norm.MinColumn; c <= norm.MaxColumn && c < view.VisibleColumns.Count; c++)
                    {
                        cellCount++;
                        object? val = store.GetValue(row.Id, view.VisibleColumns[c].Key);
                        if (val is decimal d)
                        {
                            sum += d;
                            numCount++;
                        }
                    }
                }
                string stats = numCount > 0
                    ? FormattableString.Invariant($"Count {cellCount}  ·  Sum {sum:N2}  ·  Avg {sum / numCount:N2}")
                    : FormattableString.Invariant($"Count {cellCount}");
                leftItems.Add(new UIText(stats)
                {
                    Class = "text-xs text-muted tabular-nums pl-2",
                });
            }
        }
        else
        {
            leftItems.Add(new UIText(FormattableString.Invariant($"{view.FilteredRows.Count:N0} rows"))
            {
                Class = "text-xs text-muted tabular-nums",
            });
        }

        var rightItems = new NodeList();
        if (!string.IsNullOrEmpty(statusMsg))
        {
            rightItems.Add(new UIText(statusMsg)
            {
                Class = "text-xs text-secondary truncate max-w-[320px]",
            });
        }
        if (store.UndoCount > 0)
        {
            var undoTag = new UIButton($"Undo ({store.UndoCount})")
            {
                Class = "h-6 rounded-control border-0 bg-transparent px-1.5 text-[11px] font-medium text-accent hover:bg-accent-subtle cursor-pointer",
                OnClick = _ => Undo(),
            };
            undoTag.Attributes["type"] = "button";
            rightItems.Add(undoTag);
        }

        var bar = new Div
        {
            Class = "flex h-8 items-center justify-between gap-2 border-t border-border-subtle bg-surface-muted/35 px-3",
            Children =
            [
                new Div { Class = "flex items-center gap-1 min-w-0", Children = leftItems },
                new Div { Class = "flex items-center gap-2 shrink-0", Children = rightItems },
            ],
        };
        bar.Attributes["data-slot"] = "arc-datagrid-statusbar";
        return bar;
    }
}
