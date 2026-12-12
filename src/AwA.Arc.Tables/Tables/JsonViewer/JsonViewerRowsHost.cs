using System;

namespace AwA.Arc;

/// <summary>
/// Computed viewport virtualization window for <see cref="JsonViewer"/> rows.
/// Guarantees that a 5,000-node expanded JSON document materializes only the visible viewport band plus overscan (~15–30 DOM rows).
/// </summary>
internal readonly record struct JsonViewerViewportWindow(
    int FirstIndex,
    int LastIndex,
    bool IsVirtualized,
    double EffectiveViewportHeight,
    double TopSpacerHeight,
    double BottomSpacerHeight,
    double TotalContentHeight)
{
    public int RealizedCount => LastIndex >= FirstIndex ? LastIndex - FirstIndex + 1 : 0;
}

/// <summary>
/// Pure, allocation-free viewport row windowing calculator for <see cref="JsonViewer"/>.
/// </summary>
internal static class JsonViewerRowsHost
{
    public static JsonViewerViewportWindow ComputeWindow(
        int totalCount,
        double scrollTop,
        double? explicitViewportHeight,
        double maxTreeHeight,
        double rowHeight,
        int overscan,
        bool virtualized,
        int threshold)
    {
        double safeRowHeight = Math.Max(1.0, rowHeight);
        double totalHeight = totalCount * safeRowHeight;

        if (totalCount == 0)
        {
            return new JsonViewerViewportWindow(
                FirstIndex: 0,
                LastIndex: -1,
                IsVirtualized: false,
                EffectiveViewportHeight: explicitViewportHeight ?? 0.0,
                TopSpacerHeight: 0.0,
                BottomSpacerHeight: 0.0,
                TotalContentHeight: 0.0);
        }

        bool useVirtualization = virtualized && (explicitViewportHeight.HasValue || totalCount > threshold);
        if (!useVirtualization)
        {
            return new JsonViewerViewportWindow(
                FirstIndex: 0,
                LastIndex: totalCount - 1,
                IsVirtualized: false,
                EffectiveViewportHeight: explicitViewportHeight ?? totalHeight,
                TopSpacerHeight: 0.0,
                BottomSpacerHeight: 0.0,
                TotalContentHeight: totalHeight);
        }

        double viewportH = explicitViewportHeight.HasValue && explicitViewportHeight.Value > 0
            ? explicitViewportHeight.Value
            : (maxTreeHeight > 0 ? maxTreeHeight : JsonViewerTokens.DefaultMaxTreeHeight);

        int safeOverscan = Math.Max(0, overscan);
        double clampedScroll = Math.Clamp(scrollTop, 0.0, Math.Max(0.0, totalHeight - viewportH));
        int first = Math.Max(0, (int)Math.Floor(clampedScroll / safeRowHeight) - safeOverscan);
        int last = Math.Min(totalCount - 1, (int)Math.Ceiling((clampedScroll + viewportH) / safeRowHeight) + safeOverscan);

        double topSpacer = first * safeRowHeight;
        double bottomSpacer = Math.Max(0, totalCount - 1 - last) * safeRowHeight;

        return new JsonViewerViewportWindow(
            FirstIndex: first,
            LastIndex: last,
            IsVirtualized: true,
            EffectiveViewportHeight: viewportH,
            TopSpacerHeight: topSpacer,
            BottomSpacerHeight: bottomSpacer,
            TotalContentHeight: totalHeight);
    }

    /// <summary>
    /// Returns true only when <paramref name="newScrollTop"/> approaches the edge of the currently realized
    /// overscan band (avoiding redundant component rebuilds on small scroll deltas).
    /// </summary>
    public static bool ShouldUpdateWindow(
        double newScrollTop,
        double viewportHeight,
        double rowHeight,
        int totalCount,
        int realizedFirst,
        int realizedLast,
        int overscan)
    {
        if (totalCount <= 0 || rowHeight <= 0 || viewportHeight <= 0)
        {
            return false;
        }
        int visFirst = Math.Max(0, (int)Math.Floor(newScrollTop / rowHeight));
        int visLast = Math.Min(totalCount - 1, (int)Math.Ceiling((newScrollTop + viewportHeight) / rowHeight));
        int safeOverscan = Math.Max(1, overscan);
        int targetFirst = Math.Max(0, visFirst - safeOverscan);
        int targetLast = Math.Min(totalCount - 1, visLast + safeOverscan);

        return visFirst < realizedFirst
            || visLast > realizedLast
            || realizedLast >= totalCount
            || targetFirst > realizedFirst + safeOverscan
            || targetLast < realizedLast - safeOverscan;
    }

    /// <summary>Computes the minimal scroll offset required to keep <paramref name="index"/> visible inside the viewport.</summary>
    public static double ComputeScrollOffsetForIndex(int index, double currentScrollTop, double viewportHeight, double rowHeight, bool center = false)
    {
        if (index < 0 || rowHeight <= 0 || viewportHeight <= 0)
        {
            return currentScrollTop;
        }
        double itemTop = index * rowHeight;
        double itemBottom = itemTop + rowHeight;
        if (center)
        {
            return Math.Max(0.0, itemTop - (viewportHeight / 2.0) + (rowHeight / 2.0));
        }
        if (itemTop < currentScrollTop)
        {
            return itemTop;
        }
        if (itemBottom > currentScrollTop + viewportHeight)
        {
            return Math.Max(0.0, itemBottom - viewportHeight);
        }
        return currentScrollTop;
    }
}
