using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using AwA.Arc.Motion;
using AwAUI;
using AwAUI.UI;

namespace AwA.Arc;

/// <summary>Item with optional estimated height hint for balanced placement in <see cref="WaterfallPanel"/>.</summary>
public sealed record WaterfallItem(string Id, Node Content, double EstimatedHeight = 140.0);

/// <summary>
/// Masonry / waterfall layout panel that distributes items greedily into the shortest column
/// to eliminate vertical gaps between variable-height cards, with optional responsive auto-columns
/// (<see cref="MinColumnWidth"/>) and zero-rebuild 2D FLIP spring reflow on layout changes.
/// </summary>
[SuppressMessage("Design", "CA1001:Types that own disposable fields should be disposable", Justification = "LayoutFlipAnimator is disposed in Component.OnUnmount.")]
public sealed partial class WaterfallPanel : Component
{
    private LayoutFlipAnimator _flip => field ??= new();
    private Ref<Element> _rootRef => field ??= new();
    private State<int> _autoColumns => field ??= new(0);
    private int _lastLayoutSig;
    private bool _hasLastLayoutSig;
    private float _lastObservedWidth = float.NaN;
    private int _buildCount;

    internal int BuildCount => _buildCount;
    internal bool IsAnimating => _flip.IsAnimating;

    /// <summary>Maximum (or fixed, when <see cref="MinColumnWidth"/> is null) number of masonry columns (default 3).</summary>
    public int Columns { get; set; } = 3;

    /// <summary>
    /// Optional minimum column width in logical pixels. When positive, the panel automatically adapts its
    /// column count to the available container width up to <see cref="Columns"/>.
    /// </summary>
    public float? MinColumnWidth { get; set; }

    /// <summary>Horizontal and vertical gap in logical pixels (default 12).</summary>
    public float Gap { get; set; } = 12f;

    /// <summary>Enables smooth 2D FLIP spring animation when columns, gap, or items change (default true).</summary>
    public bool AnimateLayout { get; set; } = true;

    /// <summary>Items with optional estimated heights for shortest-column balancing.</summary>
    public IReadOnlyList<WaterfallItem>? Items { get; set; }

    /// <summary>Fallback plain child nodes distributed round-robin when <see cref="Items"/> is null.</summary>
    public NodeList? Children { get; set; }

    /// <summary>Additional Tailwind classes merged onto the root container.</summary>
    public string? Class { get; set; }

    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override void OnUnmount()
    {
        _flip.Dispose();
    }

    protected override Node Build()
    {
        _buildCount++;
        int maxCols = Math.Max(1, Columns);
        float gap = MathF.Max(0f, Gap);
        float? minColWidth = MinColumnWidth is { } mw && float.IsFinite(mw) && mw > 0f ? mw : null;
        int observedAutoCols = _autoColumns.Value;
        int colCount = minColWidth.HasValue && observedAutoCols > 0
            ? Math.Clamp(observedAutoCols, 1, maxCols)
            : maxCols;

        var motion = AnimateLayout ? ArcThemeManager.MotionLevel : ArcMotionLevel.Off;

        var buckets = new NodeList[colCount];
        var heights = new double[colCount];
        for (int c = 0; c < colCount; c++)
        {
            buckets[c] = new NodeList();
        }

        _flip.BeginBuild();
        var sig = new HashCode();
        sig.Add(colCount);
        sig.Add(MathF.Round(gap * 10f));

        if (Items is { Count: > 0 })
        {
            sig.Add(Items.Count);
            for (int i = 0; i < Items.Count; i++)
            {
                int targetCol = ShortestColumn(heights);
                var item = Items[i];
                string itemId = !string.IsNullOrEmpty(item.Id) ? item.Id : "wf-" + i.ToString(CultureInfo.InvariantCulture);
                sig.Add(itemId, StringComparer.Ordinal);
                sig.Add(targetCol);

                _flip.RegisterItem(itemId);
                var wrapper = new Div
                {
                    Key = itemId,
                    Ref = _flip.GetItemRef(itemId),
                    Class = "w-full min-w-0",
                    Children = [item.Content],
                };
                wrapper.Attributes["data-slot"] = "arc-waterfall-item";
                wrapper.Attributes["data-item-id"] = itemId;
                wrapper.Attributes["data-column"] = targetCol.ToString(CultureInfo.InvariantCulture);
                buckets[targetCol].Add(wrapper);
                heights[targetCol] += Math.Max(24.0, item.EstimatedHeight) + gap;
            }
        }
        else if (Children is { Count: > 0 })
        {
            sig.Add(Children.Count);
            for (int i = 0; i < Children.Count; i++)
            {
                int targetCol = i % colCount;
                string itemId = "wf-child-" + i.ToString(CultureInfo.InvariantCulture);
                sig.Add(itemId, StringComparer.Ordinal);
                sig.Add(targetCol);

                _flip.RegisterItem(itemId);
                var wrapper = new Div
                {
                    Key = itemId,
                    Ref = _flip.GetItemRef(itemId),
                    Class = "w-full min-w-0",
                    Children = [Children[i]],
                };
                wrapper.Attributes["data-slot"] = "arc-waterfall-item";
                wrapper.Attributes["data-column"] = targetCol.ToString(CultureInfo.InvariantCulture);
                buckets[targetCol].Add(wrapper);
            }
        }

        int layoutSig = sig.ToHashCode();
        bool layoutChanged = _hasLastLayoutSig && layoutSig != _lastLayoutSig;
        _lastLayoutSig = layoutSig;
        _hasLastLayoutSig = true;

        _flip.EndBuild(Root, _rootRef.Current, motion, layoutChanged, fadeEnteringItems: true);

        // Responsive auto-columns observer (only active when MinColumnWidth is specified)
        UseEffect(() =>
        {
            if (!minColWidth.HasValue)
            {
                if (_autoColumns.Peek() != 0) _autoColumns.Value = 0;
                return null;
            }

            void CheckWidth()
            {
                if (!IsMounted || _rootRef.Current is not { IsAttached: true } el) return;
                var rect = el.BoundingRect;
                if (!rect.IsFinite || rect.Width <= 1f) return;
                if (float.IsFinite(_lastObservedWidth) && MathF.Abs(_lastObservedWidth - rect.Width) <= 1f) return;
                _lastObservedWidth = rect.Width;
                int computed = Math.Clamp((int)MathF.Floor((rect.Width + gap) / (minColWidth.Value + gap)), 1, maxCols);
                if (computed != _autoColumns.Peek())
                {
                    _autoColumns.Value = computed;
                }
            }

            if (Root is { } root)
            {
                Action<UIRoot> onLayout = _ => CheckWidth();
                root.LayoutCompleted += onLayout;
                root.RequestAfterLayout(CheckWidth);
                CheckWidth();
                return () => root.LayoutCompleted -= onLayout;
            }
            return null;
        }, minColWidth, maxCols, gap);

        var columnNodes = new NodeList(colCount);
        string colStyle = FormattableString.Invariant($"gap: {gap:0.##}px;");
        for (int c = 0; c < colCount; c++)
        {
            var colDiv = new Div
            {
                Key = "col-" + c.ToString(CultureInfo.InvariantCulture),
                Class = "flex min-w-0 flex-1 flex-col",
                Style = colStyle,
                Children = buckets[c],
            };
            colDiv.Attributes["data-slot"] = "arc-waterfall-column";
            colDiv.Attributes["data-column-index"] = c.ToString(CultureInfo.InvariantCulture);
            columnNodes.Add(colDiv);
        }

        var root = new Div
        {
            Ref = _rootRef,
            Style = FormattableString.Invariant($"gap: {gap:0.##}px;"),
            Children = columnNodes,
        };
        root.Attributes["data-columns"] = colCount.ToString(CultureInfo.InvariantCulture);

        return ArcParts.Style(root, "arc-waterfall-panel", "flex w-full items-start", Class, Rest);
    }

    private static int ShortestColumn(double[] heights)
    {
        int best = 0;
        double bestH = heights[0];
        for (int i = 1; i < heights.Length; i++)
        {
            if (heights[i] < bestH)
            {
                bestH = heights[i];
                best = i;
            }
        }
        return best;
    }
}
