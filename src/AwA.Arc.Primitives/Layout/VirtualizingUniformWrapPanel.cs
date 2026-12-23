using System;
using System.Collections.Generic;
using System.Globalization;
using System.Threading.Tasks;
using AwAUI.Controls.Primitives;
using AwAUI.UI;

namespace AwA.Arc;

/// <summary>
/// Imperative controller for <see cref="VirtualizingUniformWrapPanel"/> providing programmatic
/// scroll-into-view, slot pinning for active editors, and layout diagnostics.
/// </summary>
public sealed class VirtualizingUniformWrapPanelController
{
    private VirtualizingUniformWrapPanel? _panel;

    internal void Attach(VirtualizingUniformWrapPanel panel) => _panel = panel;

    internal void Detach(VirtualizingUniformWrapPanel panel)
    {
        if (ReferenceEquals(_panel, panel))
        {
            _panel = null;
        }
    }

    /// <summary>Current computed responsive column count.</summary>
    public int CurrentColumns => _panel?.CurrentColumns ?? 1;

    /// <summary>Current computed uniform item width in logical pixels (0 before first layout).</summary>
    public double CurrentItemWidth => _panel?.CurrentItemWidth ?? 0;

    /// <summary>Current realized index range.</summary>
    public VirtualRange VisibleRange => _panel?.VisibleRange ?? default;

    /// <summary>Cumulative recycled slot count when element recycling is enabled.</summary>
    public int RecycleCount => _panel?.RecycleCount ?? 0;

    /// <summary>Number of active slots currently allocated in the recycling pool.</summary>
    public int ActiveSlotCount => _panel?.ActiveSlotCount ?? 0;

    /// <summary>Total slots allocated at peak in the recycling pool.</summary>
    public int TotalSlotCount => _panel?.TotalSlotCount ?? 0;

    /// <summary>Scrolls the panel so item <paramref name="index"/> is visible.</summary>
    public Task ScrollToIndex(
        int index,
        ScrollAlignment alignment = ScrollAlignment.Nearest,
        ScrollAnimation? animation = null)
        => _panel?.ScrollToIndex(index, alignment, animation) ?? Task.CompletedTask;

    /// <summary>Pins <paramref name="index"/> so its recycled slot is preserved while scrolled off-screen.</summary>
    public void PinIndex(int index) => _panel?.PinIndex(index);

    /// <summary>Unpins a previously pinned item index.</summary>
    public void UnpinIndex(int index) => _panel?.UnpinIndex(index);

    /// <summary>Clears all pinned indices.</summary>
    public void ClearPins() => _panel?.ClearPins();
}

/// <summary>
/// Responsive virtualizing uniform card grid panel designed for high-density industrial monitoring
/// and telemetry dashboards. Dynamically computes column count and uniform card width from the
/// viewport width, <see cref="MinItemWidth"/>, <see cref="MinColumns"/>, and <see cref="MaxColumns"/>,
/// while virtualizing off-screen rows and recycling slot elements via <see cref="Virtualizer"/>
/// and <see cref="VirtualizerRecyclingPool"/>.
/// </summary>
public sealed partial class VirtualizingUniformWrapPanel : Component
{
    private Virtualizer _virtualizer => field ??= new(0);
    private VirtualizerRecyclingPool _recyclingPool => field ??= new();
    private ScrollController _ownedScroller => field ??= new();
    private Ref<Element> _scrollRef => field ??= new();

    private State<int> _layoutVersion => field ??= new(0);

    private double _observedWidth = double.NaN;
    private double _observedHeight = double.NaN;
    private int _currentColumns = 1;
    private double _currentItemWidth;
    private VirtualRange _lastRange;
    private bool _hasRange;
    private int? _lastPinnedPropertyIndex;

    // Option cache to avoid redundant Virtualizer.SetOptions calls
    private bool _optionsInitialized;
    private double _optItemHeight;
    private double _optRowGap;
    private int _optLanes;
    private int _optOverscan;
    private double _optPadding;
    private VirtualizerRecyclingMode _optRecyclingMode;

    private VirtualizingUniformWrapPanelController? _attachedController;

    /// <summary>Total number of items when using <see cref="ItemBuilder"/> or <see cref="RecycledItemBuilder"/>.</summary>
    public int ItemCount { get; set; }

    /// <summary>Factory producing the visual node for item <c>index</c> (preferred for large datasets).</summary>
    public Func<int, Node>? ItemBuilder { get; set; }

    /// <summary>
    /// Optional factory receiving <c>(index, isRebound)</c> so callers can reset transient cell state
    /// when a recycled slot is rebound to a different data index.
    /// </summary>
    public Func<int, bool, Node>? RecycledItemBuilder { get; set; }

    /// <summary>Optional pre-built node list used when <see cref="ItemBuilder"/> and <see cref="RecycledItemBuilder"/> are null.</summary>
    public IReadOnlyList<Node>? Items { get; set; }

    /// <summary>Minimum logical width per card used to calculate responsive column count (default 220).</summary>
    public double MinItemWidth { get; set; } = 220.0;

    /// <summary>Uniform height per card row in logical pixels (default 120).</summary>
    public double ItemHeight { get; set; } = 120.0;

    /// <summary>Minimum number of columns regardless of viewport width (default 1).</summary>
    public int MinColumns { get; set; } = 1;

    /// <summary>Optional upper bound on computed columns (null means unbounded).</summary>
    public int? MaxColumns { get; set; }

    /// <summary>Horizontal spacing between columns in logical pixels (default 12).</summary>
    public double ColumnGap { get; set; } = 12.0;

    /// <summary>Vertical spacing between rows in logical pixels (default 12).</summary>
    public double RowGap { get; set; } = 12.0;

    /// <summary>Optional shorthand spacing overriding both <see cref="ColumnGap"/> and <see cref="RowGap"/> when specified.</summary>
    public double? Gap { get; set; }

    /// <summary>Uniform inner padding around the virtualized grid in logical pixels (default 0).</summary>
    public double Padding { get; set; }

    /// <summary>Number of extra rows rendered before and after the viewport (default 2).</summary>
    public int Overscan { get; set; } = 2;

    /// <summary>Enables O(1) slot element recycling across scroll jumps (default true).</summary>
    public bool RecycleElements { get; set; } = true;

    /// <summary>Optional data index to pin against recycling (e.g. an actively edited card).</summary>
    public int? PinnedIndex { get; set; }

    /// <summary>Optional external scroll controller; an owned controller is used when null.</summary>
    public ScrollController? ScrollController { get; set; }

    /// <summary>Optional imperative controller for scroll-into-view and slot pinning.</summary>
    public VirtualizingUniformWrapPanelController? Controller { get; set; }

    /// <summary>Invoked whenever the responsive column count changes.</summary>
    public Action<int>? ColumnsChanged { get; set; }

    /// <summary>Invoked whenever the realized virtual item range changes.</summary>
    public Action<VirtualRange>? VisibleRangeChanged { get; set; }

    /// <summary>Additional Tailwind classes merged onto the scroll viewport container.</summary>
    public string? Class { get; set; }

    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    internal int CurrentColumns => _currentColumns;
    internal double CurrentItemWidth => _currentItemWidth;
    internal VirtualRange VisibleRange => _lastRange;
    internal int RecycleCount => _recyclingPool.RecycleCount;
    internal int ActiveSlotCount => _recyclingPool.ActiveSlotCount;
    internal int TotalSlotCount => _recyclingPool.TotalSlotCount;

    /// <summary>
    /// Computes the responsive column count for an available inner width.
    /// </summary>
    public static int ComputeColumns(
        double availableWidth,
        double minItemWidth,
        double columnGap,
        int minColumns = 1,
        int? maxColumns = null)
    {
        int minCols = Math.Max(1, minColumns);
        int maxCols = maxColumns.HasValue ? Math.Max(minCols, maxColumns.Value) : int.MaxValue;
        if (!double.IsFinite(availableWidth) || availableWidth <= 0)
        {
            return minCols;
        }

        double safeMinWidth = double.IsFinite(minItemWidth) && minItemWidth > 1 ? minItemWidth : 1;
        double safeGap = double.IsFinite(columnGap) && columnGap > 0 ? columnGap : 0;
        int fit = (int)Math.Floor((availableWidth + safeGap) / (safeMinWidth + safeGap));
        return Math.Clamp(fit, minCols, maxCols);
    }

    /// <summary>
    /// Computes the uniform card width in logical pixels for a given available inner width and column count.
    /// </summary>
    public static double ComputeItemWidth(double availableWidth, int columns, double columnGap)
    {
        if (!double.IsFinite(availableWidth) || availableWidth <= 0)
        {
            return 0;
        }

        int cols = Math.Max(1, columns);
        double safeGap = double.IsFinite(columnGap) && columnGap > 0 ? columnGap : 0;
        return Math.Max(0, (availableWidth - (cols - 1) * safeGap) / cols);
    }

    /// <summary>Scrolls so the item at <paramref name="index"/> enters the viewport.</summary>
    public Task ScrollToIndex(
        int index,
        ScrollAlignment alignment = ScrollAlignment.Nearest,
        ScrollAnimation? animation = null)
    {
        int count = ResolveItemCount();
        if (count <= 0)
        {
            return Task.CompletedTask;
        }

        int clamped = Math.Clamp(index, 0, count - 1);
        var scroller = ScrollController ?? _ownedScroller;
        return VirtualizerScrolling.ScrollToIndex(_virtualizer, scroller, clamped, alignment, animation);
    }

    /// <summary>Pins <paramref name="index"/> in the recycling pool.</summary>
    public void PinIndex(int index)
    {
        if (index >= 0)
        {
            _recyclingPool.Pin(index);
        }
    }

    /// <summary>Unpins <paramref name="index"/> in the recycling pool.</summary>
    public void UnpinIndex(int index)
    {
        if (index >= 0)
        {
            _recyclingPool.Unpin(index);
        }
    }

    /// <summary>Clears all pinned items from the recycling pool.</summary>
    public void ClearPins() => _recyclingPool.ClearPins();

    protected override void OnUnmount()
    {
        _attachedController?.Detach(this);
        _attachedController = null;
        _recyclingPool.Reset();
    }

    protected override Node Build()
    {
        // Consume reactive version so scroll / viewport changes re-run Build
        _ = _layoutVersion.Value;

        if (!ReferenceEquals(_attachedController, Controller))
        {
            _attachedController?.Detach(this);
            _attachedController = Controller;
            _attachedController?.Attach(this);
        }

        var scroller = ScrollController ?? _ownedScroller;
        int count = ResolveItemCount();
        double minItemWidth = double.IsFinite(MinItemWidth) && MinItemWidth > 1 ? MinItemWidth : 220.0;
        double itemHeight = double.IsFinite(ItemHeight) && ItemHeight > 1 ? ItemHeight : 120.0;
        int minCols = Math.Max(1, MinColumns);
        int? maxCols = MaxColumns.HasValue ? Math.Max(minCols, MaxColumns.Value) : null;
        double colGap = ResolveGap(Gap ?? ColumnGap);
        double rowGap = ResolveGap(Gap ?? RowGap);
        double padding = double.IsFinite(Padding) && Padding > 0 ? Padding : 0.0;
        int overscan = Math.Max(0, Overscan);
        var recyclingMode = RecycleElements ? VirtualizerRecyclingMode.ReuseElements : VirtualizerRecyclingMode.Default;

        // Determine current viewport width (prefer measured ScrollController viewport, fallback to element bounding rect)
        double viewportWidth = ResolveViewportWidth(scroller);
        double innerWidth = double.IsFinite(viewportWidth) && viewportWidth > 0
            ? Math.Max(0, viewportWidth - padding * 2)
            : double.NaN;

        int columns = ComputeColumns(innerWidth, minItemWidth, colGap, minCols, maxCols);
        double itemWidth = double.IsFinite(innerWidth) && innerWidth > 0
            ? ComputeItemWidth(innerWidth, columns, colGap)
            : 0;

        bool columnsChanged = columns != _currentColumns;
        _currentColumns = columns;
        _currentItemWidth = itemWidth;

        // Sync PinnedIndex property with recycling pool
        if (_lastPinnedPropertyIndex != PinnedIndex)
        {
            if (_lastPinnedPropertyIndex is { } prevPin && prevPin >= 0)
            {
                _recyclingPool.Unpin(prevPin);
            }
            if (PinnedIndex is { } nextPin && nextPin >= 0)
            {
                _recyclingPool.Pin(nextPin);
            }
            _lastPinnedPropertyIndex = PinnedIndex;
        }

        // Update virtualizer options only when changed
        if (!_optionsInitialized
            || _optItemHeight != itemHeight
            || _optRowGap != rowGap
            || _optLanes != columns
            || _optOverscan != overscan
            || _optPadding != padding
            || _optRecyclingMode != recyclingMode)
        {
            _optionsInitialized = true;
            _optItemHeight = itemHeight;
            _optRowGap = rowGap;
            _optLanes = columns;
            _optOverscan = overscan;
            _optPadding = padding;
            _optRecyclingMode = recyclingMode;
            _virtualizer.SetOptions(new VirtualizerOptions
            {
                ItemSize = itemHeight,
                Gap = rowGap,
                Lanes = columns,
                Overscan = overscan,
                PaddingStart = padding,
                PaddingEnd = padding,
                RecyclingMode = recyclingMode,
            });
        }

        _virtualizer.SetCount(count);
        SyncViewportFromController(scroller);

        var range = _virtualizer.GetRange();
        bool rangeChanged = !_hasRange
            || range.StartIndex != _lastRange.StartIndex
            || range.EndIndex != _lastRange.EndIndex
            || range.OverscanStartIndex != _lastRange.OverscanStartIndex
            || range.OverscanEndIndex != _lastRange.OverscanEndIndex;
        _lastRange = range;
        _hasRange = true;

        var virtualItems = _virtualizer.GetVirtualItems();

        // Build realized child nodes
        var canvasChildren = new NodeList(virtualItems.Count);
        bool hasExactWidth = itemWidth > 0 && double.IsFinite(innerWidth) && innerWidth > 0;

        if (RecycleElements)
        {
            var recycled = _recyclingPool.Reconcile(virtualItems);
            for (int i = 0; i < recycled.Count; i++)
            {
                var rItem = recycled[i];
                var vItem = rItem.Item;
                var content = BuildItemContent(vItem.Index, rItem.IsRebound);
                var cell = CreateCell(vItem, content, itemHeight, padding, colGap, columns, itemWidth, hasExactWidth, rItem.SlotKey, rItem.SlotIndex);
                canvasChildren.Add(cell);
            }
        }
        else
        {
            if (_recyclingPool.TotalSlotCount > 0)
            {
                _recyclingPool.Reset();
            }
            for (int i = 0; i < virtualItems.Count; i++)
            {
                var vItem = virtualItems[i];
                var content = BuildItemContent(vItem.Index, isRebound: false);
                var cell = CreateCell(vItem, content, itemHeight, padding, colGap, columns, itemWidth, hasExactWidth, key: vItem.Index, slotIndex: null);
                canvasChildren.Add(cell);
            }
        }

        // Observe scroll & layout viewport changes
        UseEffect(() =>
        {
            void OnScrolled(ScrollEvent _)
            {
                if (!IsMounted) return;
                if (VirtualizerScrolling.Sync(_virtualizer, scroller))
                {
                    BumpLayoutVersion();
                }
            }

            void OnLayout(UIRoot _)
            {
                if (!IsMounted) return;
                double w = ResolveViewportWidth(scroller);
                double h = ResolveViewportHeight(scroller);

                bool widthChanged = double.IsFinite(w) && w > 1
                    && (!double.IsFinite(_observedWidth) || Math.Abs(_observedWidth - w) > 0.5);
                bool heightChanged = double.IsFinite(h) && h > 1
                    && (!double.IsFinite(_observedHeight) || Math.Abs(_observedHeight - h) > 0.5);

                if (widthChanged)
                {
                    _observedWidth = w;
                }
                if (heightChanged)
                {
                    _observedHeight = h;
                }

                if (widthChanged)
                {
                    BumpLayoutVersion();
                    return;
                }

                if (heightChanged && VirtualizerScrolling.Sync(_virtualizer, scroller))
                {
                    BumpLayoutVersion();
                }
            }

            scroller.Scrolled += OnScrolled;
            if (Root is { } root)
            {
                root.LayoutCompleted += OnLayout;
                root.RequestAfterLayout(() => OnLayout(root));
                return () =>
                {
                    scroller.Scrolled -= OnScrolled;
                    root.LayoutCompleted -= OnLayout;
                };
            }

            return () => scroller.Scrolled -= OnScrolled;
        }, scroller, minItemWidth, colGap, rowGap, minCols, maxCols, padding);

        if (columnsChanged)
        {
            ColumnsChanged?.Invoke(columns);
        }
        if (rangeChanged)
        {
            VisibleRangeChanged?.Invoke(range);
        }

        double totalHeight = Math.Max(0, _virtualizer.TotalSize);
        var canvas = new Div
        {
            Style = FormattableString.Invariant($"position: relative; width: 100%; height: {totalHeight:0.##}px;"),
            Children = canvasChildren,
        };
        canvas.Attributes["data-slot"] = "arc-virtualizing-wrap-canvas";

        var viewport = new Div
        {
            Ref = _scrollRef,
            ScrollController = scroller,
            Style = "overflow-y: auto; overflow-x: hidden;",
            Children = [canvas],
        };
        viewport.Attributes["data-columns"] = columns.ToString(CultureInfo.InvariantCulture);
        viewport.Attributes["data-item-count"] = count.ToString(CultureInfo.InvariantCulture);
        viewport.Attributes["data-rendered-count"] = virtualItems.Count.ToString(CultureInfo.InvariantCulture);
        viewport.Attributes["data-recycling"] = RecycleElements ? "true" : "false";
        if (hasExactWidth)
        {
            viewport.Attributes["data-item-width"] = itemWidth.ToString("0.##", CultureInfo.InvariantCulture);
        }

        return ArcParts.Style(viewport, "arc-virtualizing-wrap-panel", "relative block w-full h-full min-w-0", Class, Rest);
    }

    private int ResolveItemCount()
    {
        if (RecycledItemBuilder is not null || ItemBuilder is not null)
        {
            return Math.Max(0, ItemCount);
        }
        return Items?.Count ?? 0;
    }

    private Node BuildItemContent(int index, bool isRebound)
    {
        if (RecycledItemBuilder is not null)
        {
            return RecycledItemBuilder(index, isRebound);
        }
        if (ItemBuilder is not null)
        {
            return ItemBuilder(index);
        }
        if (Items is not null && (uint)index < (uint)Items.Count)
        {
            return Items[index];
        }
        return new Fragment();
    }

    private static Div CreateCell(
        VirtualItem item,
        Node content,
        double itemHeight,
        double padding,
        double colGap,
        int columns,
        double itemWidth,
        bool hasExactWidth,
        object key,
        int? slotIndex)
    {
        string style;
        if (hasExactWidth)
        {
            double left = padding + item.Lane * (itemWidth + colGap);
            style = FormattableString.Invariant(
                $"position: absolute; box-sizing: border-box; overflow: hidden; top: {item.Start:0.##}px; left: {left:0.##}px; width: {itemWidth:0.##}px; height: {itemHeight:0.##}px;");
        }
        else
        {
            double pct = 100.0 / Math.Max(1, columns);
            double leftPct = pct * item.Lane;
            style = FormattableString.Invariant(
                $"position: absolute; box-sizing: border-box; overflow: hidden; top: {item.Start:0.##}px; left: {leftPct:0.####}%; width: {pct:0.####}%; height: {itemHeight:0.##}px;");
        }

        var cell = new Div
        {
            Key = key,
            Class = "min-w-0 min-h-0 flex flex-col",
            Style = style,
            Children = [content],
        };
        cell.Attributes["data-slot"] = "arc-virtualizing-wrap-item";
        cell.Attributes["data-index"] = item.Index.ToString(CultureInfo.InvariantCulture);
        cell.Attributes["data-lane"] = item.Lane.ToString(CultureInfo.InvariantCulture);
        if (slotIndex.HasValue)
        {
            cell.Attributes["data-slot-index"] = slotIndex.Value.ToString(CultureInfo.InvariantCulture);
        }
        return cell;
    }

    private double ResolveViewportWidth(ScrollController scroller)
    {
        if (scroller.ViewportSize.Width > 1)
        {
            return scroller.ViewportSize.Width;
        }
        if (_scrollRef.Current is { IsAttached: true } el && el.BoundingRect.IsFinite && el.BoundingRect.Width > 1)
        {
            return el.BoundingRect.Width;
        }
        return _observedWidth;
    }

    private double ResolveViewportHeight(ScrollController scroller)
    {
        if (scroller.ViewportSize.Height > 1)
        {
            return scroller.ViewportSize.Height;
        }
        if (_scrollRef.Current is { IsAttached: true } el && el.BoundingRect.IsFinite && el.BoundingRect.Height > 1)
        {
            return el.BoundingRect.Height;
        }
        return _observedHeight;
    }

    private void SyncViewportFromController(ScrollController scroller)
    {
        double maxOffset = scroller.MaxOffset.Y;
        double offset = scroller.OffsetY;
        _virtualizer.ScrollOffset = maxOffset > 0 ? Math.Clamp(offset, 0, maxOffset) : Math.Max(0, offset);

        double vpH = ResolveViewportHeight(scroller);
        if (double.IsFinite(vpH) && vpH > 0)
        {
            _virtualizer.ViewportSize = vpH;
        }
        else if (_virtualizer.ViewportSize <= 0)
        {
            // Provide a small fallback window before first layout so initial render isn't blank
            _virtualizer.ViewportSize = Math.Max(ItemHeight * 4, 480);
        }
    }

    private void BumpLayoutVersion()
    {
        _layoutVersion.Update(static v => unchecked(v + 1));
    }

    private static double ResolveGap(double gap) => double.IsFinite(gap) && gap > 0 ? gap : 0.0;
}
