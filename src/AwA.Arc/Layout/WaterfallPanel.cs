using System;
using System.Collections.Generic;
using System.Globalization;
using AwAUI.UI;

namespace AwA.Arc;

/// <summary>Item with optional estimated height hint for balanced placement in <see cref="WaterfallPanel"/>.</summary>
public sealed record WaterfallItem(string Id, Node Content, double EstimatedHeight = 140.0);

/// <summary>
/// Masonry / waterfall layout panel that distributes items greedily into the shortest column
/// to eliminate vertical gaps between variable-height cards.
/// </summary>
public sealed partial class WaterfallPanel : Component
{
    /// <summary>Number of masonry columns (default 3).</summary>
    public int Columns { get; set; } = 3;

    /// <summary>Horizontal and vertical gap in logical pixels (default 12).</summary>
    public float Gap { get; set; } = 12f;

    /// <summary>Items with optional estimated heights for shortest-column balancing.</summary>
    public IReadOnlyList<WaterfallItem>? Items { get; set; }

    /// <summary>Fallback plain child nodes distributed round-robin when <see cref="Items"/> is null.</summary>
    public NodeList? Children { get; set; }

    /// <summary>Additional Tailwind classes merged onto the root container.</summary>
    public string? Class { get; set; }

    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override Node Build()
    {
        int colCount = Math.Max(1, Columns);
        float gap = MathF.Max(0f, Gap);

        var buckets = new NodeList[colCount];
        var heights = new double[colCount];
        for (int c = 0; c < colCount; c++)
        {
            buckets[c] = new NodeList();
        }

        if (Items is { Count: > 0 })
        {
            for (int i = 0; i < Items.Count; i++)
            {
                int targetCol = ShortestColumn(heights);
                var item = Items[i];
                var wrapper = new Div
                {
                    Key = item.Id,
                    Class = "w-full min-w-0",
                    Children = [item.Content],
                };
                wrapper.Attributes["data-slot"] = "arc-waterfall-item";
                wrapper.Attributes["data-column"] = targetCol.ToString(CultureInfo.InvariantCulture);
                buckets[targetCol].Add(wrapper);
                heights[targetCol] += Math.Max(24.0, item.EstimatedHeight) + gap;
            }
        }
        else if (Children is { Count: > 0 })
        {
            for (int i = 0; i < Children.Count; i++)
            {
                int targetCol = i % colCount;
                var wrapper = new Div
                {
                    Class = "w-full min-w-0",
                    Children = [Children[i]],
                };
                wrapper.Attributes["data-slot"] = "arc-waterfall-item";
                wrapper.Attributes["data-column"] = targetCol.ToString(CultureInfo.InvariantCulture);
                buckets[targetCol].Add(wrapper);
            }
        }

        var columnNodes = new NodeList(colCount);
        string colStyle = FormattableString.Invariant($"gap: {gap:0.##}px;");
        for (int c = 0; c < colCount; c++)
        {
            var colDiv = new Div
            {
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
