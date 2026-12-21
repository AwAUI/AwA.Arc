using System;
using System.Collections.Generic;
using System.Globalization;
using AwAUI;
using AwAUI.Platform;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIInput = AwAUI.UI.Input;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc;

/// <summary>Editor control kind rendered by <see cref="PropertyGrid"/>.</summary>
public enum PropertyGridKind
{
    Text,
    Number,
    Boolean,
    Choice,
    Color,
    Slider,
    ReadOnly,
    SearchableChoice,
    Date,
    DateTime,
    Flags,
    FilePath,
    List,
}

/// <summary>
/// AOT-safe property descriptor for <see cref="PropertyGrid"/>.
/// </summary>
public sealed record PropertyGridItem(
    string Key,
    string Label,
    PropertyGridKind Kind,
    object? Value = null,
    string Category = "General",
    string? Description = null,
    object? DefaultValue = null,
    IReadOnlyList<string>? Choices = null,
    double Min = 0,
    double Max = 100,
    double Step = 1,
    string? Unit = null,
    bool ReadOnly = false)
{
    /// <summary>Optional explicit type label displayed in the bottom description bar (e.g. <c>"Vector2"</c>, <c>"Color"</c>).</summary>
    public string? TypeName { get; init; }

    /// <summary>Optional custom editor key passed through <see cref="PropertyGridEditorContext"/>.</summary>
    public string? EditorKey { get; init; }

    /// <summary>Optional display order within a category (default 0 preserves declaration order).</summary>
    public int Order { get; init; }

    /// <summary>Optional nested sub-object or collection child property descriptors.</summary>
    public IReadOnlyList<PropertyGridItem>? Children { get; init; }

    /// <summary>When true, nested <see cref="Children"/> start expanded.</summary>
    public bool DefaultExpanded { get; init; }

    /// <summary>Optional validation callback returning an error message when invalid, or null when valid.</summary>
    public Func<object?, string?>? Validate { get; init; }

    /// <summary>Optional file filter hint used by <see cref="PropertyGridKind.FilePath"/>.</summary>
    public string? FileFilter { get; init; }

    /// <summary>Optional synchronous browse callback for <see cref="PropertyGridKind.FilePath"/>.</summary>
    public Func<string?, string?>? OnBrowse { get; init; }
}

/// <summary>
/// High-performance 1:1 Arc property inspector with Categorized and Alphabetical sort modes,
/// instant search filtering, lazy collapsible categories &amp; nested child rows with rotating chevrons,
/// reflection-free <see cref="IPropertyGridSource"/> / <see cref="PropertyGridObjectBinding{T}"/> support,
/// validation callbacks with inline error rendering &amp; toolbar summary badge, toolbar Reset All button,
/// imperative zero-rebuild draggable label/value column splitter, typed inline editors (including searchable
/// dropdown, Date/DateTime, Flags, FilePath, and List), custom editor factory, per-property modified dot,
/// keyboard row navigation, live description bar, Light/Dark OKLCH palette, and Full/Reduced/Off motion compliance.
/// 100% NativeAOT-safe with zero reflection.
/// </summary>
public sealed partial class PropertyGrid : Component
{
    private readonly PropertyGridProjectionEngine _projection = new();
    private readonly PropertyGridEditors.EditorUiState _editorUi = new();
    private readonly State<Dictionary<string, object?>> _overrides = new(() => new Dictionary<string, object?>(StringComparer.Ordinal));
    private readonly State<HashSet<string>> _collapsedCategories = new(() => new HashSet<string>(StringComparer.OrdinalIgnoreCase));
    private readonly State<HashSet<string>> _expandedNested = new(() => new HashSet<string>(StringComparer.Ordinal));
    private readonly State<HashSet<string>> _collapsedNested = new(() => new HashSet<string>(StringComparer.Ordinal));
    private readonly State<int> _collapseVersion = new(0);
    private readonly State<int> _sourceRevision = new(0);
    private readonly State<int> _editorUiVersion = new(0);
    private readonly State<string> _search = new("");
    private readonly State<string?> _selectedKey = new((string?)null);
    private readonly State<PropertyGridSortMode?> _uncontrolledSortMode = new((PropertyGridSortMode?)null);
    private readonly State<int> _focusedEntryIndex = new(-1);

    private readonly Dictionary<string, string> _validationErrors = new(StringComparer.Ordinal);
    private IPropertyGridSource? _subscribedSource;

    // Imperative DOM refs for zero-rebuild splitter drag and keyboard focus management
    private readonly Ref<Element> _rootRef = new();
    private readonly List<Ref<Element>> _labelColRefs = new();
    private readonly List<Ref<Element>> _splitterRefs = new();
    private readonly List<Ref<Element>> _entryRefs = new();

    private double _labelWidth;
    private bool _labelWidthInitialized;
    private bool _isDraggingSplitter;
    private long _dragPointerId = -1;
    private double _dragStartX;
    private double _dragOriginWidth;
    private Element? _dragCaptureTarget;
    private bool _hasLastSplitterDown;
    private double _lastSplitterDownMs;
    private double _lastSplitterDownX;
    private bool _readyNotified;

    /// <summary>Property descriptors displayed in the inspector (used when <see cref="Source"/> is null).</summary>
    public IReadOnlyList<PropertyGridItem> Items { get; set; } = Array.Empty<PropertyGridItem>();

    /// <summary>Optional reflection-free <see cref="IPropertyGridSource"/> adapter (wins over <see cref="Items"/>).</summary>
    public IPropertyGridSource? Source { get; set; }

    /// <summary>Invoked whenever a property value changes or is reset.</summary>
    public Action<string, object?>? PropertyChanged { get; set; }

    /// <summary>Optional global validation callback invoked for each property in addition to <see cref="PropertyGridItem.Validate"/>.</summary>
    public Func<PropertyGridItem, object?, string?>? Validator { get; set; }

    /// <summary>Optional browse handler for <see cref="PropertyGridKind.FilePath"/> rows without an item-level <see cref="PropertyGridItem.OnBrowse"/>.</summary>
    public Action<PropertyGridItem, Action<string>>? OnBrowseFile { get; set; }

    /// <summary>Controlled selected property key.</summary>
    public string? SelectedKey { get; set; }

    /// <summary>Invoked when a property row is selected.</summary>
    public Action<string>? SelectedKeyChanged { get; set; }

    /// <summary>Shows the search bar at the top of the inspector (default true).</summary>
    public bool ShowSearch { get; set; } = true;

    /// <summary>Placeholder text for the search input.</summary>
    public string SearchPlaceholder { get; set; } = "Search properties...";

    /// <summary>Controlled search filter text. When null, managed internally.</summary>
    public string? FilterText { get; set; }

    /// <summary>Invoked when the search query changes.</summary>
    public Action<string>? FilterTextChanged { get; set; }

    /// <summary>Message shown when there are no properties or nothing matches the search query.</summary>
    public string EmptyText { get; set; } = "No matching properties.";

    /// <summary>Shows the description footer for the selected property (default true).</summary>
    public bool ShowDescription { get; set; } = true;

    /// <summary>Groups properties under collapsible category headers (default true). Used as the initial sort mode when <see cref="SortMode"/> is null.</summary>
    public bool Categorized { get; set; } = true;

    /// <summary>Controlled sort mode (<see cref="PropertyGridSortMode.Categorized"/> or <see cref="PropertyGridSortMode.Alphabetical"/>).</summary>
    public PropertyGridSortMode? SortMode { get; set; }

    /// <summary>Invoked when the sort mode changes.</summary>
    public Action<PropertyGridSortMode>? SortModeChanged { get; set; }

    /// <summary>Shows the Categorized / Alphabetical sort mode toggle buttons in the toolbar (default true).</summary>
    public bool ShowSortToggle { get; set; } = true;

    /// <summary>Shows the Reset All button in the toolbar (default true).</summary>
    public bool ShowResetAll { get; set; } = true;

    /// <summary>When true, nested <see cref="PropertyGridItem.Children"/> start expanded.</summary>
    public bool DefaultExpandNested { get; set; }

    /// <summary>Category name assigned to properties with an empty category (default <c>"General"</c>).</summary>
    public string MiscCategoryText { get; set; } = "General";

    /// <summary>Optional inspector header title.</summary>
    public string? Title { get; set; }

    /// <summary>Disables all inline editors.</summary>
    public bool ReadOnly { get; set; }

    /// <summary>Default label column width in logical pixels (TKCode.Arc default: 140px).</summary>
    public double DefaultLabelWidth { get; set; } = PropertyGridTokens.DefaultLabelWidth;

    /// <summary>Controlled label column width in logical pixels.</summary>
    public double? LabelWidth { get; set; }

    /// <summary>Invoked when the user finishes dragging or resets the column splitter.</summary>
    public Action<double>? LabelWidthChanged { get; set; }

    /// <summary>Minimum label column width in logical pixels (TKCode.Arc default: 64px).</summary>
    public double MinLabelWidth { get; set; } = PropertyGridTokens.MinLabelWidth;

    /// <summary>Minimum editor column width in logical pixels (TKCode.Arc default: 96px).</summary>
    public double MinEditorWidth { get; set; } = PropertyGridTokens.MinEditorWidth;

    /// <summary>Density override. When null, follows the active <see cref="ArcThemeManager"/> density.</summary>
    public PropertyGridDensity? Density { get; set; }

    /// <summary>Optional motion level override for testing or local control.</summary>
    public ArcMotionLevel? MotionLevelOverride { get; set; }

    /// <summary>Optional custom editor factory. Returning a non-null <see cref="Node"/> replaces the built-in editor for that row.</summary>
    public Func<PropertyGridEditorContext, Node?>? CustomEditor { get; set; }

    /// <summary>Invoked once when the component is mounted for programmatic control or test inspection.</summary>
    public Action<PropertyGrid>? OnReady { get; set; }

    /// <summary>Additional Tailwind classes merged onto the root container.</summary>
    public string? Class { get; set; }

    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    // ---- Inspection & Performance Metrics ----

    /// <summary>Number of <see cref="Build"/> executions (remains constant during imperative splitter drags).</summary>
    public int BuildCount { get; private set; }

    /// <summary>Number of category/search/sort projections executed (cached across selection, value edits, and splitter drags).</summary>
    public int ProjectionCount => _projection.ProjectionCount;

    /// <summary>Number of property rows currently mounted in the DOM (excludes rows inside collapsed categories/parents).</summary>
    public int RealizedRowCount => _projection.RealizedRowCount;

    /// <summary>Total number of properties matching the active search filter (including those in collapsed categories).</summary>
    public int TotalMatchedCount => _projection.TotalMatchedCount;

    /// <summary>Number of active validation errors across all properties.</summary>
    public int ErrorCount => _validationErrors.Count;

    /// <summary>Read-only snapshot of active validation errors keyed by property key.</summary>
    public IReadOnlyDictionary<string, string> ValidationErrors => _validationErrors;

    /// <summary>Current label column width in logical pixels.</summary>
    public double CurrentLabelWidth => _labelWidthInitialized ? _labelWidth : (LabelWidth ?? DefaultLabelWidth);

    /// <summary>Active sort mode.</summary>
    public PropertyGridSortMode ActiveSortMode => ResolveSortMode();

    /// <summary>Currently selected property key, if any.</summary>
    public string? ActiveSelectedKey => SelectedKey ?? _selectedKey.Peek();

    // ---- Programmatic API ----

    /// <summary>Sets the search filter text programmatically.</summary>
    public void SetFilterText(string query)
    {
        string next = query ?? "";
        if (FilterText is null)
        {
            _search.Value = next;
        }
        FilterTextChanged?.Invoke(next);
    }

    /// <summary>Sets the sort mode programmatically.</summary>
    public void SetSortMode(PropertyGridSortMode mode)
    {
        if (SortMode is null)
        {
            _uncontrolledSortMode.Value = mode;
        }
        SortModeChanged?.Invoke(mode);
    }

    /// <summary>Expands every category and nested parent row.</summary>
    public void ExpandAll()
    {
        var collapsedCats = _collapsedCategories.Peek();
        var expanded = new HashSet<string>(_expandedNested.Peek(), StringComparer.Ordinal);
        bool anyNested = false;
        var all = _projection.AllItems;
        for (int i = 0; i < all.Count; i++)
        {
            if (all[i].Children is { Count: > 0 })
            {
                if (expanded.Add(all[i].Key)) anyNested = true;
            }
        }
        bool hadCollapsedNested = _collapsedNested.Peek().Count > 0;
        if (collapsedCats.Count == 0 && !anyNested && !hadCollapsedNested) return;

        _collapsedCategories.Value = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        _expandedNested.Value = expanded;
        _collapsedNested.Value = new HashSet<string>(StringComparer.Ordinal);
        _collapseVersion.Value = _collapseVersion.Peek() + 1;
    }

    /// <summary>Collapses every category and nested parent row.</summary>
    public void CollapseAll()
    {
        var cats = _projection.Categories;
        var nextCats = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        for (int i = 0; i < cats.Count; i++) nextCats.Add(cats[i]);

        var nextCollapsedNested = new HashSet<string>(_collapsedNested.Peek(), StringComparer.Ordinal);
        var all = _projection.AllItems;
        for (int i = 0; i < all.Count; i++)
        {
            if (all[i].Children is { Count: > 0 })
            {
                nextCollapsedNested.Add(all[i].Key);
            }
        }
        if (nextCats.Count == 0 && nextCollapsedNested.Count == 0) return;

        _collapsedCategories.Value = nextCats;
        _expandedNested.Value = new HashSet<string>(StringComparer.Ordinal);
        _collapsedNested.Value = nextCollapsedNested;
        _collapseVersion.Value = _collapseVersion.Peek() + 1;
    }

    /// <summary>Toggles a single category's collapsed state.</summary>
    public void ToggleCategory(string category)
    {
        var next = new HashSet<string>(_collapsedCategories.Peek(), StringComparer.OrdinalIgnoreCase);
        if (!next.Add(category)) next.Remove(category);
        _collapsedCategories.Value = next;
        _collapseVersion.Value = _collapseVersion.Peek() + 1;
    }

    /// <summary>Toggles a nested parent property row's expanded state.</summary>
    public void ToggleNested(string key)
    {
        if (!_projection.TryGetItem(key, out var item) || item is null) return;
        bool defaultsOpen = DefaultExpandNested || item.DefaultExpanded;
        if (defaultsOpen)
        {
            var next = new HashSet<string>(_collapsedNested.Peek(), StringComparer.Ordinal);
            if (!next.Add(key)) next.Remove(key);
            _collapsedNested.Value = next;
        }
        else
        {
            var next = new HashSet<string>(_expandedNested.Peek(), StringComparer.Ordinal);
            if (!next.Add(key)) next.Remove(key);
            _expandedNested.Value = next;
        }
        _collapseVersion.Value = _collapseVersion.Peek() + 1;
    }

    /// <summary>Resets a single property to its <see cref="PropertyGridItem.DefaultValue"/>.</summary>
    public void ResetProperty(string key)
    {
        if (_projection.TryGetItem(key, out var item) && item is not null && item.DefaultValue is not null)
        {
            if (Source is not null)
            {
                var nextOverrides = new Dictionary<string, object?>(_overrides.Peek(), StringComparer.Ordinal);
                nextOverrides.Remove(key);
                _overrides.Value = nextOverrides;
                Source.ResetValue(key);
                PropertyChanged?.Invoke(key, item.DefaultValue);
            }
            else
            {
                SetValue(key, item.DefaultValue);
            }
        }
    }

    /// <summary>Resets all modified properties to their <see cref="PropertyGridItem.DefaultValue"/>.</summary>
    public void ResetAll()
    {
        var allItems = _projection.AllItems;
        if (allItems.Count == 0)
        {
            allItems = Source is not null ? Source.GetItems() : (Items ?? Array.Empty<PropertyGridItem>());
        }
        var currentOverrides = _overrides.Peek();
        var nextOverrides = new Dictionary<string, object?>(currentOverrides, StringComparer.Ordinal);
        bool any = false;
        for (int i = 0; i < allItems.Count; i++)
        {
            var item = allItems[i];
            if (ReadOnly || item.ReadOnly || item.Kind == PropertyGridKind.ReadOnly || item.DefaultValue is null)
            {
                continue;
            }
            object? currentVal = Source is null && currentOverrides.TryGetValue(item.Key, out var custom) ? custom : item.Value;
            if (!PropertyGridProjectionEngine.ValuesEqual(currentVal, item.DefaultValue))
            {
                if (Source is not null)
                {
                    Source.ResetValue(item.Key);
                }
                else
                {
                    nextOverrides[item.Key] = item.DefaultValue;
                }
                PropertyChanged?.Invoke(item.Key, item.DefaultValue);
                any = true;
            }
        }
        if (any && Source is null)
        {
            _overrides.Value = nextOverrides;
        }
    }

    /// <summary>Imperatively updates the label column width with zero DOM rebuilds.</summary>
    public void SetLabelWidth(double width)
    {
        double clamped = ClampLabelWidth(width);
        _labelWidth = clamped;
        _labelWidthInitialized = true;
        ApplyLabelWidthImperative(clamped);
        LabelWidthChanged?.Invoke(clamped);
    }

    protected override void OnUnmount()
    {
        DetachSource();
        EndSplitterDrag(notify: false);
        _overrides.Peek().Clear();
        _collapsedCategories.Peek().Clear();
        _expandedNested.Peek().Clear();
        _collapsedNested.Peek().Clear();
        _validationErrors.Clear();
        _labelColRefs.Clear();
        _splitterRefs.Clear();
        _entryRefs.Clear();
    }

    private void SyncSourceSubscription()
    {
        if (ReferenceEquals(_subscribedSource, Source)) return;
        DetachSource();
        _subscribedSource = Source;
        if (_subscribedSource is not null)
        {
            _subscribedSource.SourceChanged += OnExternalSourceChanged;
        }
    }

    private void DetachSource()
    {
        if (_subscribedSource is not null)
        {
            _subscribedSource.SourceChanged -= OnExternalSourceChanged;
            _subscribedSource = null;
        }
    }

    private void OnExternalSourceChanged(object? sender, EventArgs e)
    {
        _sourceRevision.Value = _sourceRevision.Peek() + 1;
    }

    protected override Node Build()
    {
        BuildCount++;
        SyncSourceSubscription();
        int sourceRev = _sourceRevision.Value;
        _ = _editorUiVersion.Value;

        var tokens = ArcThemeManager.Tokens;
        var density = Density ?? (tokens.Density == ArcDensity.Compact ? PropertyGridDensity.Compact : PropertyGridDensity.Regular);
        bool isCompact = density == PropertyGridDensity.Compact;
        var palette = PropertyGridTokens.ResolvePalette(tokens, density);
        var motion = MotionLevelOverride ?? ArcThemeManager.MotionLevel;
        string motionAttr = motion switch
        {
            ArcMotionLevel.Off => "off",
            ArcMotionLevel.Reduced => "reduced",
            _ => "full",
        };

        if (LabelWidth is { } controlledWidth)
        {
            _labelWidth = ClampLabelWidth(controlledWidth);
            _labelWidthInitialized = true;
        }
        else if (!_labelWidthInitialized)
        {
            double initial = DefaultLabelWidth > 0 ? DefaultLabelWidth : palette.DefaultLabelWidth;
            _labelWidth = ClampLabelWidth(initial);
            _labelWidthInitialized = true;
        }

        var items = Source is not null ? Source.GetItems() : (Items ?? Array.Empty<PropertyGridItem>());
        var overrides = _overrides.Value;
        var collapsed = _collapsedCategories.Value;
        var expandedNested = _expandedNested.Value;
        var collapsedNested = _collapsedNested.Value;
        int collapseVersion = _collapseVersion.Value;
        string rawSearch = FilterText ?? _search.Value;
        string trimmedSearch = rawSearch.Trim();
        var sortMode = ResolveSortMode();
        string? selectedKey = SelectedKey ?? _selectedKey.Value;
        int focusedIdx = _focusedEntryIndex.Value;

        _projection.EnsureProjected(
            items,
            sourceRev,
            trimmedSearch,
            sortMode,
            MiscCategoryText,
            collapsed,
            expandedNested,
            collapsedNested,
            DefaultExpandNested,
            collapseVersion);

        PropertyGridItem? selectedItem = null;
        if (selectedKey is not null && _projection.TryGetItem(selectedKey, out var found))
        {
            selectedItem = found;
        }
        selectedItem ??= _projection.FirstMatchedItem;

        // Compute modified count & validation errors across all items (including nested children)
        _validationErrors.Clear();
        int modifiedCount = 0;
        var allIndexed = _projection.AllItems;
        for (int i = 0; i < allIndexed.Count; i++)
        {
            var item = allIndexed[i];
            object? val = ResolveValue(item, overrides);
            bool itemRo = ReadOnly || item.ReadOnly || item.Kind == PropertyGridKind.ReadOnly;
            if (!itemRo && item.DefaultValue is not null && !PropertyGridProjectionEngine.ValuesEqual(val, item.DefaultValue))
            {
                modifiedCount++;
            }

            string? err = item.Validate?.Invoke(val) ?? Validator?.Invoke(item, val);
            if (!string.IsNullOrWhiteSpace(err))
            {
                _validationErrors[item.Key] = err!;
            }
        }
        int errorCount = _validationErrors.Count;

        var rootChildren = new NodeList(4);

        // ---- Top Toolbar (Title + Error Summary + Reset All + Sort Mode Toggle + Expand/Collapse All + Search) ----
        bool showTopRow = !string.IsNullOrEmpty(Title) || ShowSortToggle || ShowResetAll || modifiedCount > 0 || errorCount > 0;
        if (showTopRow || ShowSearch)
        {
            var topChildren = new NodeList(2);

            if (showTopRow)
            {
                var headerRowChildren = new NodeList(3);

                if (!string.IsNullOrEmpty(Title))
                {
                    headerRowChildren.Add(new UIText(Title)
                    {
                        Class = "min-w-0 flex-1 truncate text-xs font-semibold uppercase tracking-wide text-secondary",
                    });
                }
                else
                {
                    headerRowChildren.Add(new Div { Class = "flex-1" });
                }

                var toolbarActions = new NodeList(5);

                if (errorCount > 0)
                {
                    var errBadge = new Div
                    {
                        Role = Role.Status,
                        Class = "inline-flex h-6 items-center gap-1 rounded-pill border border-danger/40 bg-danger-subtle px-2 text-[11px] font-medium text-danger tabular-nums",
                        Children =
                        [
                            ArcParts.Glyph(ArcIcons.TriangleAlert, "size-3 pointer-events-none"),
                            new UIText(string.Format(CultureInfo.InvariantCulture, "{0} error{1}", errorCount, errorCount == 1 ? "" : "s")),
                        ],
                    };
                    errBadge.Attributes["aria-live"] = "polite";
                    errBadge.Attributes["data-slot"] = "arc-property-grid-error-summary";
                    errBadge.Attributes["data-error-count"] = errorCount.ToString(CultureInfo.InvariantCulture);
                    toolbarActions.Add(errBadge);
                }

                if (ShowResetAll)
                {
                    var resetAllChildren = new NodeList(2)
                    {
                        ArcParts.Glyph(ArcIcons.RotateCcw, "size-3 pointer-events-none"),
                        new UIText(modifiedCount > 0
                            ? string.Format(CultureInfo.InvariantCulture, "Reset ({0})", modifiedCount)
                            : "Reset All"),
                    };
                    var resetAllBtn = new UIButton
                    {
                        Disabled = ReadOnly || modifiedCount == 0,
                        Class = ArcParts.Cn(
                            "inline-flex h-6 items-center gap-1 rounded-control border border-border bg-surface px-2 text-[11px] font-medium text-secondary hover:bg-surface-muted hover:text-foreground disabled:opacity-40 cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
                            motion == ArcMotionLevel.Off ? "" : "transition-colors"),
                        OnClick = _ => ResetAll(),
                        Children = resetAllChildren,
                    };
                    resetAllBtn.Attributes["type"] = "button";
                    resetAllBtn.Attributes["aria-label"] = "Reset all modified properties";
                    resetAllBtn.Attributes["data-slot"] = "arc-property-grid-reset-all";
                    toolbarActions.Add(resetAllBtn);
                }

                if (ShowSortToggle)
                {
                    var catSortBtn = BuildSortModeButton(
                        PropertyGridSortMode.Categorized,
                        sortMode == PropertyGridSortMode.Categorized,
                        "Categorized",
                        ArcIcons.Layers,
                        "arc-property-grid-sort-categorized",
                        motion);

                    var alphaSortBtn = BuildSortModeButton(
                        PropertyGridSortMode.Alphabetical,
                        sortMode == PropertyGridSortMode.Alphabetical,
                        "Alphabetical",
                        ArcIcons.ArrowDownWideNarrow,
                        "arc-property-grid-sort-alphabetical",
                        motion);

                    var segGroup = new Div
                    {
                        Role = Role.Group,
                        Class = "inline-flex items-center rounded-control border border-border bg-surface-muted/70 p-0.5 gap-0.5",
                        Children = [catSortBtn, alphaSortBtn],
                    };
                    segGroup.Attributes["aria-label"] = "Sort mode";
                    segGroup.Attributes["data-slot"] = "arc-property-grid-sort-group";
                    toolbarActions.Add(segGroup);
                }

                if (sortMode == PropertyGridSortMode.Categorized && _projection.Categories.Count > 0)
                {
                    bool allCollapsed = collapsed.Count >= _projection.Categories.Count;
                    var toggleAllBtn = new UIButton
                    {
                        Class = ArcParts.Cn(
                            "inline-flex size-6 items-center justify-center rounded-control border border-border bg-surface text-secondary hover:bg-surface-muted hover:text-foreground cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
                            motion == ArcMotionLevel.Off ? "" : "transition-colors"),
                        OnClick = _ =>
                        {
                            if (allCollapsed) ExpandAll();
                            else CollapseAll();
                        },
                        Children = [ArcParts.Glyph(allCollapsed ? ArcIcons.ChevronsUpDown : ArcIcons.ChevronsDownUp, "size-3.5 pointer-events-none")],
                    };
                    toggleAllBtn.Attributes["type"] = "button";
                    toggleAllBtn.Attributes["aria-label"] = allCollapsed ? "Expand all categories" : "Collapse all categories";
                    toggleAllBtn.Attributes["data-slot"] = "arc-property-grid-toggle-all";
                    toggleAllBtn.Attributes["data-all-collapsed"] = allCollapsed ? "true" : "false";
                    toolbarActions.Add(toggleAllBtn);
                }

                headerRowChildren.Add(new Div { Class = "flex shrink-0 flex-wrap items-center gap-1.5", Children = toolbarActions });

                topChildren.Add(new Div
                {
                    Class = "flex flex-wrap items-center justify-between gap-2",
                    Children = headerRowChildren,
                });
            }

            if (ShowSearch)
            {
                var searchChildren = new NodeList(4)
                {
                    ArcParts.Glyph(ArcIcons.Search, "size-3.5 shrink-0 text-muted pointer-events-none"),
                    new UIInput
                    {
                        Value = rawSearch,
                        Placeholder = SearchPlaceholder,
                        Class = "h-full min-w-0 flex-1 bg-transparent text-xs text-foreground placeholder:text-muted outline-none",
                        OnInput = e => SetFilterText(e.Value ?? ""),
                    },
                };

                if (trimmedSearch.Length > 0)
                {
                    searchChildren.Add(new UIText(_projection.TotalMatchedCount.ToString(CultureInfo.InvariantCulture))
                    {
                        Class = "rounded-pill bg-surface px-1.5 py-0.5 text-[10px] font-medium tabular-nums text-secondary border border-border",
                    });

                    var clearBtn = new UIButton
                    {
                        Class = "inline-flex size-5 shrink-0 items-center justify-center rounded-control text-muted hover:bg-surface hover:text-foreground cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
                        OnClick = e =>
                        {
                            e.StopPropagation();
                            SetFilterText("");
                        },
                        Children = [ArcParts.Glyph(ArcIcons.X, "size-3 pointer-events-none")],
                    };
                    clearBtn.Attributes["type"] = "button";
                    clearBtn.Attributes["aria-label"] = "Clear search";
                    clearBtn.Attributes["data-slot"] = "arc-property-grid-search-clear";
                    searchChildren.Add(clearBtn);
                }

                var searchBox = new Div
                {
                    Class = ArcParts.Cn(
                        "flex w-full items-center gap-1.5 rounded-control border border-border bg-surface-muted/50 px-2.5 focus-within:border-accent focus-within:bg-surface focus-within:ring-2 focus-within:ring-focus-ring",
                        isCompact ? "h-7" : "h-8",
                        motion == ArcMotionLevel.Off ? "" : "transition-colors"),
                    Children = searchChildren,
                };
                searchBox.Attributes["data-slot"] = "arc-property-grid-search";
                topChildren.Add(searchBox);
            }

            rootChildren.Add(new Div
            {
                Class = ArcParts.Cn("flex flex-col gap-2 border-b border-border", isCompact ? "px-2.5 py-2" : "px-3 py-2.5"),
                Children = topChildren,
            });
        }

        // ---- Body (Category Headers + Lazy Property & Nested Rows) ----
        _labelColRefs.Clear();
        _splitterRefs.Clear();
        _entryRefs.Clear();

        var entries = _projection.Entries;
        var bodyNodes = new NodeList(entries.Count == 0 ? 1 : entries.Count);

        if (entries.Count == 0)
        {
            var emptyNode = new Div
            {
                Class = "px-4 py-8 text-center text-xs text-muted",
                Children = [new UIText(EmptyText)],
            };
            emptyNode.Attributes["data-slot"] = "arc-property-grid-empty";
            bodyNodes.Add(emptyNode);
        }
        else
        {
            for (int idx = 0; idx < entries.Count; idx++)
            {
                var entry = entries[idx];
                int capturedIdx = idx;
                var entryRef = new Ref<Element>();
                _entryRefs.Add(entryRef);

                if (entry.IsCategory)
                {
                    bodyNodes.Add(RenderCategoryHeader(entry, capturedIdx, entryRef, palette, isCompact, motion, focusedIdx == idx));
                }
                else if (entry.Item is not null)
                {
                    bodyNodes.Add(RenderRow(entry, capturedIdx, entryRef, overrides, selectedItem, palette, isCompact, motion, focusedIdx == idx));
                }
            }
        }

        var bodyContainer = new Div
        {
            Role = Role.Grid,
            Class = "flex flex-col divide-y divide-border-subtle",
            Children = bodyNodes,
        };
        bodyContainer.Attributes["aria-label"] = string.IsNullOrEmpty(Title) ? "Properties" : Title;
        bodyContainer.Attributes["data-slot"] = "arc-property-grid-body";
        rootChildren.Add(bodyContainer);

        // ---- Live Bottom Description Bar ----
        if (ShowDescription && selectedItem is not null)
        {
            string typeLabel = PropertyGridEditors.TypeDisplayName(selectedItem);
            string descCopy = string.IsNullOrWhiteSpace(selectedItem.Description)
                ? "No description available."
                : selectedItem.Description;

            var typeBadge = new UIText(typeLabel)
            {
                Class = "rounded-control border border-border bg-surface px-1.5 py-0.5 font-mono text-[10px] font-medium text-secondary",
            };
            typeBadge.Attributes["data-slot"] = "arc-property-grid-description-type";

            var descHeader = new Div
            {
                Class = "flex items-center justify-between gap-2",
                Children =
                [
                    new UIText(selectedItem.Label) { Class = "truncate text-xs font-semibold text-foreground" },
                    typeBadge,
                ],
            };

            var descChildren = new NodeList(3)
            {
                descHeader,
                new UIText(descCopy) { Class = "text-xs leading-relaxed text-secondary" },
            };
            if (_validationErrors.TryGetValue(selectedItem.Key, out var selErr))
            {
                descChildren.Add(new Div
                {
                    Class = "flex items-center gap-1 text-xs font-medium text-danger",
                    Children =
                    [
                        ArcParts.Glyph(ArcIcons.TriangleAlert, "size-3.5 shrink-0 pointer-events-none"),
                        new UIText(selErr),
                    ],
                });
            }

            var descBox = new Div
            {
                Class = ArcParts.Cn(
                    "flex flex-col gap-1 border-t border-border",
                    isCompact ? "px-2.5 py-2" : "px-3.5 py-2.5"),
                Style = string.Create(CultureInfo.InvariantCulture, $"background-color: {palette.DescriptionBgCss}; min-height: {palette.DescriptionHeight:0}px;"),
                Children = descChildren,
            };
            descBox.Attributes["data-slot"] = "arc-property-grid-description";
            rootChildren.Add(descBox);
        }

        if (!_readyNotified)
        {
            _readyNotified = true;
            OnReady?.Invoke(this);
        }

        var root = ArcParts.Style(
            new Div
            {
                Ref = _rootRef,
                Children = rootChildren,
            },
            "arc-property-grid",
            "flex w-full flex-col overflow-hidden rounded-panel border border-border bg-surface shadow-resting",
            Class,
            Rest);

        root.Attributes["data-sort-mode"] = sortMode == PropertyGridSortMode.Alphabetical ? "alphabetical" : "categorized";
        root.Attributes["data-density"] = isCompact ? "compact" : "regular";
        root.Attributes["data-motion"] = motionAttr;
        root.Attributes["data-label-width"] = Math.Round(_labelWidth).ToString(CultureInfo.InvariantCulture);
        root.Attributes["data-modified-count"] = modifiedCount.ToString(CultureInfo.InvariantCulture);
        root.Attributes["data-error-count"] = errorCount.ToString(CultureInfo.InvariantCulture);
        return root;
    }

    private UIButton BuildSortModeButton(
        PropertyGridSortMode targetMode,
        bool active,
        string label,
        AwAUI.Svg.SvgDocument icon,
        string slot,
        ArcMotionLevel motion)
    {
        var btn = new UIButton
        {
            Class = ArcParts.Cn(
                "inline-flex h-5 items-center gap-1 rounded-[5px] px-1.5 text-[11px] font-medium cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
                motion == ArcMotionLevel.Off ? "" : "transition-colors",
                active
                    ? "bg-surface text-foreground shadow-resting"
                    : "text-secondary hover:text-foreground"),
            OnClick = _ => SetSortMode(targetMode),
            Children =
            [
                ArcParts.Glyph(icon, "size-3 pointer-events-none"),
                new UIText(label) { Class = "hidden sm:inline" },
            ],
        };
        btn.Attributes["type"] = "button";
        btn.Attributes["aria-label"] = "Sort " + label;
        btn.Attributes["aria-pressed"] = active ? "true" : "false";
        btn.Attributes["data-slot"] = slot;
        return btn;
    }

    private Node RenderCategoryHeader(
        PropertyGridVisibleEntry entry,
        int entryIndex,
        Ref<Element> entryRef,
        PropertyGridPalette palette,
        bool isCompact,
        ArcMotionLevel motion,
        bool isFocused)
    {
        string cat = entry.CategoryName;
        bool isCollapsed = entry.CategoryCollapsed;
        string chevronTransition = motion == ArcMotionLevel.Full ? "transition-transform duration-150" : "";

        var headerBtn = new UIButton
        {
            Key = "cat-" + cat,
            Ref = entryRef,
            TabIndex = 0,
            Class = ArcParts.Cn(
                "flex w-full items-center gap-1.5 text-left text-[11px] font-semibold uppercase tracking-wide text-secondary hover:text-foreground cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-inset focus-visible:ring-focus-ring",
                isCompact ? "px-2.5" : "px-3",
                motion == ArcMotionLevel.Off ? "" : "transition-colors",
                isFocused ? "ring-1 ring-inset ring-focus-ring" : null),
            Style = string.Create(CultureInfo.InvariantCulture, $"height: {palette.CategoryHeaderHeight:0}px; background-color: {palette.CategoryHeaderBgCss};"),
            OnClick = _ => ToggleCategory(cat),
            OnKeyDown = e => HandleEntryKeyDown(e, entryIndex),
            Children =
            [
                ArcParts.Glyph(
                    ArcIcons.ChevronRight,
                    ArcParts.Cn("size-3.5 shrink-0 text-muted pointer-events-none", chevronTransition, !isCollapsed ? "rotate-90" : null)),
                new UIText(cat) { Class = "flex-1 truncate" },
                new UIText(entry.CategoryItemCount.ToString(CultureInfo.InvariantCulture))
                {
                    Class = "text-[10px] font-medium tabular-nums text-muted",
                },
            ],
        };
        headerBtn.Attributes["type"] = "button";
        headerBtn.Attributes["aria-expanded"] = !isCollapsed ? "true" : "false";
        headerBtn.Attributes["data-slot"] = "arc-property-grid-category";
        headerBtn.Attributes["data-category"] = cat;
        return headerBtn;
    }

    private Node RenderRow(
        PropertyGridVisibleEntry entry,
        int entryIndex,
        Ref<Element> entryRef,
        Dictionary<string, object?> overrides,
        PropertyGridItem? selectedItem,
        PropertyGridPalette palette,
        bool isCompact,
        ArcMotionLevel motion,
        bool isFocused)
    {
        var item = entry.Item!;
        string categoryName = entry.CategoryName;
        object? currentVal = ResolveValue(item, overrides);
        bool isSelected = selectedItem is not null && string.Equals(selectedItem.Key, item.Key, StringComparison.Ordinal);
        bool isReadOnly = ReadOnly || item.ReadOnly || item.Kind == PropertyGridKind.ReadOnly;
        bool canReset = !isReadOnly && item.DefaultValue is not null && !PropertyGridProjectionEngine.ValuesEqual(currentVal, item.DefaultValue);
        bool isInvalid = _validationErrors.TryGetValue(item.Key, out var errorMessage);
        string key = item.Key;

        var labelTextChildren = new NodeList(4);
        if (entry.Depth > 0)
        {
            double indentPx = entry.Depth * PropertyGridTokens.IndentStep;
            labelTextChildren.Add(new Div
            {
                Class = "shrink-0",
                Style = string.Create(CultureInfo.InvariantCulture, $"width: {indentPx:0}px;"),
            });
        }

        if (entry.HasChildren)
        {
            string chevronTransition = motion == ArcMotionLevel.Full ? "transition-transform duration-150" : "";
            var expanderBtn = new UIButton
            {
                Class = "inline-flex size-4 shrink-0 items-center justify-center rounded text-muted hover:bg-surface-muted hover:text-foreground cursor-pointer outline-none focus-visible:ring-1 focus-visible:ring-focus-ring",
                OnClick = e =>
                {
                    e.StopPropagation();
                    ToggleNested(key);
                },
                Children =
                [
                    ArcParts.Glyph(
                        ArcIcons.ChevronRight,
                        ArcParts.Cn("size-3 pointer-events-none", chevronTransition, entry.IsExpanded ? "rotate-90" : null)),
                ],
            };
            expanderBtn.Attributes["type"] = "button";
            expanderBtn.Attributes["aria-expanded"] = entry.IsExpanded ? "true" : "false";
            expanderBtn.Attributes["aria-label"] = (entry.IsExpanded ? "Collapse " : "Expand ") + item.Label;
            expanderBtn.Attributes["data-slot"] = "arc-property-grid-expander";
            labelTextChildren.Add(expanderBtn);
        }

        if (canReset)
        {
            var dot = new Div
            {
                Class = "size-1.5 shrink-0 rounded-full",
                Style = "background-color: " + palette.ModifiedDotCss + ";",
            };
            dot.Attributes["aria-hidden"] = "true";
            dot.Attributes["data-slot"] = "arc-property-grid-modified-dot";
            labelTextChildren.Add(dot);
        }

        if (isInvalid)
        {
            var errIcon = ArcParts.Glyph(ArcIcons.TriangleAlert, "size-3 shrink-0 text-danger pointer-events-none");
            errIcon.Attributes["data-slot"] = "arc-property-grid-error-icon";
            labelTextChildren.Add(errIcon);
        }

        labelTextChildren.Add(new UIText(item.Label)
        {
            Class = ArcParts.Cn(
                "truncate text-xs",
                isInvalid ? "font-semibold text-danger" : isSelected ? "font-semibold text-foreground" : "font-medium text-secondary",
                isReadOnly ? "opacity-75" : null),
        });

        var labelInnerChildren = new NodeList(2)
        {
            new Div { Class = "flex min-w-0 flex-1 items-center gap-1.5", Children = labelTextChildren },
        };

        if (canReset)
        {
            var resetBtn = new UIButton
            {
                Class = ArcParts.Cn(
                    "inline-flex size-5 shrink-0 items-center justify-center rounded text-muted hover:bg-surface-muted hover:text-foreground cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
                    motion == ArcMotionLevel.Off ? "" : "transition-colors"),
                OnClick = e =>
                {
                    e.StopPropagation();
                    ResetProperty(key);
                },
                Children = [ArcParts.Glyph(ArcIcons.RotateCcw, "size-3 pointer-events-none")],
            };
            resetBtn.Attributes["type"] = "button";
            resetBtn.Attributes["aria-label"] = "Reset " + item.Label;
            resetBtn.Attributes["data-slot"] = "arc-property-grid-reset";
            labelInnerChildren.Add(resetBtn);
        }

        var labelColRef = new Ref<Element>();
        var splitterRef = new Ref<Element>();
        _labelColRefs.Add(labelColRef);
        _splitterRefs.Add(splitterRef);

        var splitterLine = new Div
        {
            Class = "h-5 w-px rounded-full opacity-35 group-hover/pg-splitter:opacity-100",
            Style = "background-color: " + palette.SplitterHairlineCss + ";",
        };
        splitterLine.Attributes["aria-hidden"] = "true";

        var splitter = new Div
        {
            Ref = splitterRef,
            Role = Role.Separator,
            Class = "group/pg-splitter relative flex h-full shrink-0 items-center justify-center select-none",
            Style = string.Create(CultureInfo.InvariantCulture, $"width: {palette.SplitterWidth:0}px; cursor: col-resize; touch-action: none;"),
            OnClick = e => e.StopPropagation(),
            OnPointerDown = OnSplitterPointerDown,
            OnPointerMove = OnSplitterPointerMove,
            OnPointerUp = OnSplitterPointerUp,
            OnPointerCancel = OnSplitterPointerCancel,
            Children = [splitterLine],
        };
        splitter.Attributes["aria-orientation"] = "vertical";
        splitter.Attributes["aria-label"] = "Resize label column";
        splitter.Attributes["aria-valuemin"] = Math.Round(MinLabelWidth).ToString(CultureInfo.InvariantCulture);
        splitter.Attributes["aria-valuenow"] = Math.Round(_labelWidth).ToString(CultureInfo.InvariantCulture);
        splitter.Attributes["data-slot"] = "arc-property-grid-splitter";

        var labelCol = new Div
        {
            Ref = labelColRef,
            Class = "flex shrink-0 items-center justify-between gap-1 pr-1",
            Style = string.Create(CultureInfo.InvariantCulture, $"width: {_labelWidth:0.#}px; min-width: {MinLabelWidth:0.#}px;"),
            Children = labelInnerChildren,
        };
        labelCol.Attributes["data-slot"] = "arc-property-grid-label-col";

        Node editor = PropertyGridEditors.Build(
            item,
            currentVal,
            isReadOnly,
            canReset,
            isInvalid,
            isCompact,
            motion,
            _editorUi,
            () => _editorUiVersion.Value = _editorUiVersion.Peek() + 1,
            CustomEditor,
            OnBrowseFile,
            SelectProperty,
            SetValue,
            ResetProperty);

        var editorColChildren = new NodeList(2) { editor };
        if (isInvalid && !string.IsNullOrEmpty(errorMessage))
        {
            var errText = new UIText(errorMessage)
            {
                Class = "text-right text-[11px] font-medium text-danger",
            };
            errText.Attributes["role"] = "alert";
            errText.Attributes["data-slot"] = "arc-property-grid-error";
            editorColChildren.Add(errText);
        }

        var row = new Div
        {
            Key = item.Key,
            Ref = entryRef,
            Role = Role.Row,
            TabIndex = 0,
            Class = ArcParts.Cn(
                isCompact
                    ? "flex w-full items-center gap-1 px-2.5 py-1 outline-none focus-visible:ring-2 focus-visible:ring-inset focus-visible:ring-focus-ring"
                    : "flex w-full items-center gap-1 px-3 py-1.5 outline-none focus-visible:ring-2 focus-visible:ring-inset focus-visible:ring-focus-ring",
                motion == ArcMotionLevel.Off ? "" : "transition-colors",
                isInvalid ? "bg-danger-subtle/30" : isSelected ? null : "hover:bg-surface-muted/40",
                isFocused ? "ring-1 ring-inset ring-focus-ring" : null),
            Style = isSelected && !isInvalid
                ? string.Create(CultureInfo.InvariantCulture, $"min-height: {palette.RowHeight:0}px; background-color: {palette.SelectedRowBgCss};")
                : string.Create(CultureInfo.InvariantCulture, $"min-height: {palette.RowHeight:0}px;"),
            OnClick = _ =>
            {
                SelectProperty(key);
                _focusedEntryIndex.Value = entryIndex;
            },
            OnKeyDown = e => HandleEntryKeyDown(e, entryIndex),
            Children =
            [
                labelCol,
                splitter,
                new Div
                {
                    Class = "flex min-w-0 flex-1 flex-col items-end justify-center gap-0.5 pl-1",
                    Children = editorColChildren,
                },
            ],
        };
        row.Attributes["data-slot"] = "arc-property-grid-row";
        row.Attributes["data-key"] = item.Key;
        row.Attributes["data-category"] = categoryName;
        row.Attributes["data-depth"] = entry.Depth.ToString(CultureInfo.InvariantCulture);
        if (entry.HasChildren) row.Attributes["data-has-children"] = "true";
        if (isSelected) row.Attributes["data-selected"] = "true";
        if (canReset) row.Attributes["data-modified"] = "true";
        if (isReadOnly) row.Attributes["data-readonly"] = "true";
        if (isInvalid)
        {
            row.Attributes["data-invalid"] = "true";
            row.Attributes["aria-invalid"] = "true";
        }
        return row;
    }

    // ---- Imperative Splitter Drag (ZERO Build() calls during drag!) ----

    private void OnSplitterPointerDown(PointerEvent e)
    {
        if (e.Button != PointerButtons.Left) return;
        e.StopPropagation();
        e.PreventDefault();

        double now = e.Timestamp.TotalMilliseconds;
        bool doubleClick = _hasLastSplitterDown
            && now - _lastSplitterDownMs <= 400.0
            && Math.Abs(e.Position.X - _lastSplitterDownX) <= 4.0;
        _hasLastSplitterDown = true;
        _lastSplitterDownMs = now;
        _lastSplitterDownX = e.Position.X;

        if (doubleClick)
        {
            SetLabelWidth(DefaultLabelWidth);
            return;
        }

        _isDraggingSplitter = true;
        _dragPointerId = e.PointerId;
        _dragStartX = e.Position.X;
        _dragOriginWidth = _labelWidth;
        _dragCaptureTarget = e.CurrentTarget;
        _dragCaptureTarget?.SetPointerCapture(e.PointerId);
    }

    private void OnSplitterPointerMove(PointerEvent e)
    {
        if (!_isDraggingSplitter || e.PointerId != _dragPointerId) return;
        e.StopPropagation();
        double deltaX = e.Position.X - _dragStartX;
        double next = ClampLabelWidth(_dragOriginWidth + deltaX);
        if (Math.Abs(next - _labelWidth) < 0.01) return;

        _labelWidth = next;
        ApplyLabelWidthImperative(next);
    }

    private void OnSplitterPointerUp(PointerEvent e)
    {
        if (!_isDraggingSplitter || e.PointerId != _dragPointerId) return;
        e.StopPropagation();
        EndSplitterDrag(notify: true);
    }

    private void OnSplitterPointerCancel(PointerEvent e)
    {
        if (!_isDraggingSplitter) return;
        EndSplitterDrag(notify: true);
    }

    private void EndSplitterDrag(bool notify)
    {
        if (!_isDraggingSplitter) return;
        _isDraggingSplitter = false;
        if (_dragCaptureTarget is not null && _dragPointerId >= 0)
        {
            _dragCaptureTarget.ReleasePointerCapture(_dragPointerId);
        }
        _dragCaptureTarget = null;
        _dragPointerId = -1;
        if (notify)
        {
            LabelWidthChanged?.Invoke(_labelWidth);
        }
    }

    private void ApplyLabelWidthImperative(double width)
    {
        string style = string.Create(CultureInfo.InvariantCulture, $"width: {width:0.#}px; min-width: {MinLabelWidth:0.#}px;");
        for (int i = 0; i < _labelColRefs.Count; i++)
        {
            _labelColRefs[i].Current?.SetAttributeOverride("style", style);
        }

        string valNow = Math.Round(width).ToString(CultureInfo.InvariantCulture);
        for (int i = 0; i < _splitterRefs.Count; i++)
        {
            _splitterRefs[i].Current?.SetAttributeOverride("aria-valuenow", valNow);
        }

        _rootRef.Current?.SetAttributeOverride("data-label-width", valNow);
    }

    private double ClampLabelWidth(double width)
    {
        if (!double.IsFinite(width)) width = PropertyGridTokens.DefaultLabelWidth;
        double minW = Math.Max(48.0, MinLabelWidth);
        double maxW = double.PositiveInfinity;
        if (_rootRef.Current is { } rootEl)
        {
            float rootW = rootEl.BoundingRect.Width;
            if (rootW > 0f)
            {
                maxW = Math.Max(minW, rootW - Math.Max(64.0, MinEditorWidth) - 24.0);
            }
        }
        return Math.Clamp(width, minW, maxW);
    }

    // ---- Keyboard Navigation ----

    private void HandleEntryKeyDown(KeyEvent e, int entryIndex)
    {
        if (e.DefaultPrevented || e.Modifiers != KeyModifiers.None) return;

        if (string.Equals(e.Target?.Tag, "input", StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        var entries = _projection.Entries;
        if (entries.Count == 0 || entryIndex < 0 || entryIndex >= entries.Count) return;

        var entry = entries[entryIndex];
        switch (e.Key)
        {
            case "ArrowDown":
                e.PreventDefault();
                MoveFocusToEntry(Math.Min(entries.Count - 1, entryIndex + 1));
                break;

            case "ArrowUp":
                e.PreventDefault();
                MoveFocusToEntry(Math.Max(0, entryIndex - 1));
                break;

            case "Home":
                e.PreventDefault();
                MoveFocusToEntry(0);
                break;

            case "End":
                e.PreventDefault();
                MoveFocusToEntry(entries.Count - 1);
                break;

            case "ArrowRight":
                if (entry.IsCategory)
                {
                    e.PreventDefault();
                    if (entry.CategoryCollapsed)
                    {
                        ToggleCategory(entry.CategoryName);
                    }
                    else if (entryIndex + 1 < entries.Count)
                    {
                        MoveFocusToEntry(entryIndex + 1);
                    }
                }
                else if (entry.HasChildren && entry.Item is not null)
                {
                    e.PreventDefault();
                    if (!entry.IsExpanded)
                    {
                        ToggleNested(entry.Item.Key);
                    }
                    else if (entryIndex + 1 < entries.Count)
                    {
                        MoveFocusToEntry(entryIndex + 1);
                    }
                }
                break;

            case "ArrowLeft":
                if (entry.IsCategory)
                {
                    if (!entry.CategoryCollapsed)
                    {
                        e.PreventDefault();
                        ToggleCategory(entry.CategoryName);
                    }
                }
                else if (entry.HasChildren && entry.IsExpanded && entry.Item is not null)
                {
                    e.PreventDefault();
                    ToggleNested(entry.Item.Key);
                }
                else if (entry.ParentKey is not null
                    && _projection.TryGetVisibleIndexByKey(entry.ParentKey, out int parentIdx))
                {
                    e.PreventDefault();
                    MoveFocusToEntry(parentIdx);
                }
                else if (ResolveSortMode() == PropertyGridSortMode.Categorized
                    && _projection.TryGetVisibleIndexByCategory(entry.CategoryName, out int catIdx))
                {
                    e.PreventDefault();
                    MoveFocusToEntry(catIdx);
                }
                break;

            case "Enter" or " " or "Space":
                if (entry.IsCategory)
                {
                    e.PreventDefault();
                    ToggleCategory(entry.CategoryName);
                }
                else if (entry.HasChildren && entry.Item is not null)
                {
                    e.PreventDefault();
                    ToggleNested(entry.Item.Key);
                }
                break;
        }
    }

    private void MoveFocusToEntry(int index)
    {
        var entries = _projection.Entries;
        if (index < 0 || index >= entries.Count) return;

        _focusedEntryIndex.Value = index;
        var target = entries[index];
        if (!target.IsCategory && target.Item is not null)
        {
            SelectProperty(target.Item.Key);
        }
        if (index < _entryRefs.Count)
        {
            _entryRefs[index].Current?.Focus();
        }
    }

    // ---- State Mutators ----

    private object? ResolveValue(PropertyGridItem item, Dictionary<string, object?> overrides)
        => Source is null && overrides.TryGetValue(item.Key, out var custom) ? custom : item.Value;

    private PropertyGridSortMode ResolveSortMode()
    {
        if (SortMode is { } controlled) return controlled;
        if (_uncontrolledSortMode.Value is { } uncontrolled) return uncontrolled;
        return Categorized ? PropertyGridSortMode.Categorized : PropertyGridSortMode.Alphabetical;
    }

    private void SetValue(string key, object? val)
    {
        if (Source is not null)
        {
            Source.SetValue(key, val);
        }
        else
        {
            var next = new Dictionary<string, object?>(_overrides.Peek(), StringComparer.Ordinal)
            {
                [key] = val,
            };
            _overrides.Value = next;
        }
        PropertyChanged?.Invoke(key, val);
    }

    private void SelectProperty(string key)
    {
        if (SelectedKey is null && !string.Equals(_selectedKey.Peek(), key, StringComparison.Ordinal))
        {
            _selectedKey.Value = key;
        }
        SelectedKeyChanged?.Invoke(key);
    }
}
