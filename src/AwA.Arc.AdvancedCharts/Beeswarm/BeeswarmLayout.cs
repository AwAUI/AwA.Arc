using System;
using System.Collections.Generic;

namespace AwA.Arc.AdvancedCharts;

/// <summary>
/// Fast, deterministic, zero-overlap circle-packing layout for <see cref="Beeswarm"/>,
/// ported 1:1 from official <c>TKCode.Arc</c> <c>BeeswarmLayout.cs</c>.
/// Dots keep their exact scaled x coordinate and pack symmetrically around each row's centerline,
/// shrinking responsively until the densest row fits its band.
/// </summary>
public static class BeeswarmLayout
{
    private const double CompactRowHeaderHeight = 18.0;
    private const double EdgeMargin = 8.0;
    private const double BandVerticalPadding = 4.0;
    private const double TangentEpsilon = 1e-4;
    private const double CompactWidth = 420.0;

    private static readonly double[] s_niceFactors = [1, 2, 2.5, 5, 10];
    private static readonly double[] s_logMultipliers = [1, 2, 5];

    private readonly struct BlockedInterval(double lo, double hi) : IComparable<BlockedInterval>
    {
        public readonly double Lo = lo;
        public readonly double Hi = hi;

        public int CompareTo(BlockedInterval other) => Lo.CompareTo(other.Lo);
    }

    private sealed class CandidateItem
    {
        public required string StableKey;
        public required BeeswarmItem Item;
        public required double Value;
        public required int CategoryIndex;
        public required int RowIndex;
        public required double SizeFactor;
    }

    /// <summary>Backwards-compatible overload delegating to the full 1:1 layout engine.</summary>
    public static BeeswarmPlacement Arrange(
        IReadOnlyList<BeeswarmItem>? items,
        IReadOnlyList<BeeswarmCategory>? categories,
        IReadOnlySet<string>? hiddenCategories,
        float width,
        float height,
        string? metricKey = null,
        BeeswarmScale scale = BeeswarmScale.Linear,
        string? groupBy = null,
        float baseRadius = 5f,
        float dotGap = 1.6f)
    {
        double w = Math.Max(120.0, width);
        double plotTop = 8.0;
        double plotHeight = Math.Max(40.0, height - 32.0);
        bool compactHeaders = w < CompactWidth;
        double rowLabelWidth = MeasureRowLabelGutter(items, groupBy, w, typeXs: 12.0);

        var options = new BeeswarmLayoutOptions(
            Width: w,
            PlotTop: plotTop,
            PlotHeight: plotHeight,
            MaxDotRadius: Math.Clamp(baseRadius, 1.4, 24.0),
            MinDotRadius: 1.4,
            DotGap: Math.Max(0.2, dotGap),
            RowGap: 12.0,
            RowLabelWidth: rowLabelWidth,
            CompactRowHeaders: compactHeaders,
            MetricKey: metricKey,
            Scale: scale,
            GroupBy: groupBy,
            GroupOrder: null);

        return Arrange(items, categories, hiddenCategories, in options);
    }

    /// <summary>Estimates the left gutter width needed for grouped row labels above <c>420 px</c> wide.</summary>
    internal static double MeasureRowLabelGutter(
        IReadOnlyList<BeeswarmItem>? items,
        string? groupBy,
        double availableWidth,
        double typeXs = 12.0)
    {
        if (availableWidth < CompactWidth || items is null || items.Count == 0)
        {
            return 0.0;
        }
        bool hasGroups = !string.IsNullOrEmpty(groupBy);
        if (!hasGroups && groupBy is null)
        {
            for (int i = 0; i < items.Count; i++)
            {
                if (items[i] is { } item && !string.IsNullOrEmpty(item.Group))
                {
                    hasGroups = true;
                    break;
                }
            }
        }
        if (!hasGroups)
        {
            return 0.0;
        }
        int maxChars = 0;
        for (int i = 0; i < items.Count; i++)
        {
            string? g = items[i]?.GroupOf(groupBy);
            if (!string.IsNullOrEmpty(g) && g.Length > maxChars)
            {
                maxChars = g.Length;
            }
        }
        double estimated = maxChars * (typeXs * 0.62) + 18.0;
        return Math.Clamp(estimated, 68.0, 128.0);
    }

    /// <summary>Resolves categories, grouping rows, scale, ticks, and non-overlapping dot coordinates.</summary>
    public static BeeswarmPlacement Arrange(
        IReadOnlyList<BeeswarmItem>? items,
        IReadOnlyList<BeeswarmCategory>? explicitCategories,
        IReadOnlySet<string>? hiddenCategories,
        in BeeswarmLayoutOptions options)
    {
        var rawItems = items ?? Array.Empty<BeeswarmItem>();
        var categories = ResolveCategories(rawItems, explicitCategories, hiddenCategories, out var categoryLookup);

        // Determine whether grouping into multiple rows is active.
        string? explicitGroupBy = options.GroupBy;
        bool hasDirectGroup = false;
        if (explicitGroupBy is null)
        {
            for (int i = 0; i < rawItems.Count; i++)
            {
                if (rawItems[i] is { } it && !string.IsNullOrEmpty(it.Group))
                {
                    hasDirectGroup = true;
                    break;
                }
            }
        }
        bool isGrouped = !string.IsNullOrEmpty(explicitGroupBy) || (explicitGroupBy is null && hasDirectGroup);

        // Collect all items with finite, scale-valid metric values (for stable category counts and row ordering).
        var validEntries = new List<(string StableKey, BeeswarmItem Item, double Value, int CategoryIndex, string RowKey)>(rawItems.Count);
        var seenIds = new Dictionary<string, int>(StringComparer.Ordinal);
        var rowAppearance = new List<string>();
        var rowSeen = new HashSet<string>(StringComparer.Ordinal);

        for (int i = 0; i < rawItems.Count; i++)
        {
            var item = rawItems[i];
            if (item is null)
            {
                continue;
            }
            double val = item.ValueOf(options.MetricKey);
            if (!double.IsFinite(val) || (options.Scale == BeeswarmScale.Log && val <= 0))
            {
                continue;
            }
            string catKey = item.Category ?? string.Empty;
            if (!categoryLookup.TryGetValue(catKey, out int catIndex))
            {
                catIndex = categories.Count;
                categoryLookup[catKey] = catIndex;
                categories.Add(new BeeswarmResolvedCategory
                {
                    Key = catKey,
                    Label = string.IsNullOrEmpty(catKey) ? "Other" : catKey,
                    FixedColor = null,
                    PaletteIndex = catIndex,
                    IsHidden = hiddenCategories is not null && hiddenCategories.Contains(catKey),
                });
            }
            categories[catIndex].TotalCount++;

            string baseId = string.IsNullOrEmpty(item.Id) ? $"__item_{i}" : item.Id;
            if (seenIds.TryGetValue(baseId, out int dup))
            {
                dup++;
                seenIds[baseId] = dup;
                baseId = $"{baseId}#{dup}";
            }
            else
            {
                seenIds[baseId] = 1;
            }

            string rowKey = string.Empty;
            if (isGrouped)
            {
                rowKey = item.GroupOf(explicitGroupBy) ?? string.Empty;
                if (string.IsNullOrEmpty(rowKey))
                {
                    rowKey = "Other";
                }
                if (rowSeen.Add(rowKey))
                {
                    rowAppearance.Add(rowKey);
                }
            }

            validEntries.Add((baseId, item, val, catIndex, rowKey));
        }

        // Order rows per GroupOrder (unlisted values follow in order of appearance).
        var rowKeys = ResolveRowOrder(isGrouped, explicitGroupBy, options.GroupOrder, rowAppearance);
        var rowLookup = new Dictionary<string, int>(StringComparer.Ordinal);
        for (int i = 0; i < rowKeys.Count; i++)
        {
            rowLookup[rowKeys[i]] = i;
        }

        // Filter out hidden categories and inspect optional Size encoding.
        double minSize = double.PositiveInfinity;
        double maxSize = double.NegativeInfinity;
        bool hasSize = false;
        for (int i = 0; i < validEntries.Count; i++)
        {
            var entry = validEntries[i];
            if (categories[entry.CategoryIndex].IsHidden)
            {
                continue;
            }
            categories[entry.CategoryIndex].VisibleCount++;
            if (entry.Item.Size is { } sz && double.IsFinite(sz) && sz > 0)
            {
                hasSize = true;
                if (sz < minSize) minSize = sz;
                if (sz > maxSize) maxSize = sz;
            }
        }

        var visibleCandidates = new List<CandidateItem>(validEntries.Count);
        double sizeSpan = maxSize - minSize;
        for (int i = 0; i < validEntries.Count; i++)
        {
            var entry = validEntries[i];
            if (categories[entry.CategoryIndex].IsHidden)
            {
                continue;
            }
            double factor = 1.0;
            if (hasSize && entry.Item.Size is { } sz && double.IsFinite(sz) && sz > 0)
            {
                double norm = sizeSpan > 1e-12 ? (sz - minSize) / sizeSpan : 0.5;
                // Area scales linearly with Size -> radius scales with sqrt.
                factor = 0.6 + 0.8 * Math.Sqrt(Math.Clamp(norm, 0.0, 1.0));
            }
            int rowIndex = isGrouped ? rowLookup[entry.RowKey] : 0;
            visibleCandidates.Add(new CandidateItem
            {
                StableKey = entry.StableKey,
                Item = entry.Item,
                Value = entry.Value,
                CategoryIndex = entry.CategoryIndex,
                RowIndex = rowIndex,
                SizeFactor = factor,
            });
        }

        // Sort visible candidates globally in ascending value order (with deterministic tie-breakers).
        visibleCandidates.Sort(static (a, b) =>
        {
            int cmp = a.Value.CompareTo(b.Value);
            if (cmp != 0) return cmp;
            cmp = a.RowIndex.CompareTo(b.RowIndex);
            if (cmp != 0) return cmp;
            return string.CompareOrdinal(a.StableKey, b.StableKey);
        });

        double rowLabelWidth = isGrouped && !options.CompactRowHeaders ? options.RowLabelWidth : 0.0;
        double plotTop = options.PlotTop;
        double plotHeight = Math.Max(40.0, options.PlotHeight);
        double plotBottom = plotTop + plotHeight;
        double maxRadius = Math.Max(options.MinDotRadius, options.MaxDotRadius);
        double minRadius = Math.Max(0.8, Math.Min(options.MinDotRadius, maxRadius));
        double edgePad = Math.Max(EdgeMargin, maxRadius * (hasSize ? 1.45 : 1.0) + 2.0);
        double plotLeft = rowLabelWidth + edgePad;
        double plotRight = Math.Max(plotLeft + 24.0, options.Width - edgePad);
        double plotWidth = Math.Max(1.0, plotRight - plotLeft);

        // Compute scale domain and nice ticks.
        ComputeScaleAndTicks(
            visibleCandidates,
            options.Scale,
            plotLeft,
            plotRight,
            out double domainMin,
            out double domainMax,
            out double logMin,
            out double logMax,
            out var ticks);

        // Compute vertical row bands.
        int rowCount = Math.Max(1, rowKeys.Count);
        double rowGap = rowCount > 1 ? options.RowGap : 0.0;
        double bandHeight = Math.Max(20.0, (plotHeight - rowGap * (rowCount - 1)) / rowCount);
        double compactHeaderReserve = isGrouped && options.CompactRowHeaders ? CompactRowHeaderHeight : 0.0;
        double usableBandHeight = Math.Max(12.0, bandHeight - compactHeaderReserve - BandVerticalPadding * 2.0);
        double maxHalfBand = usableBandHeight * 0.5;

        // Build per-row index lists.
        var rowBuckets = new List<int>[rowCount];
        for (int r = 0; r < rowCount; r++)
        {
            rowBuckets[r] = new List<int>();
        }
        var dots = new BeeswarmDotPlacement[visibleCandidates.Count];
        var dotExactX = new double[visibleCandidates.Count];
        var dotExactOffsetY = new double[visibleCandidates.Count];
        var dotExactRadius = new double[visibleCandidates.Count];

        for (int i = 0; i < visibleCandidates.Count; i++)
        {
            var c = visibleCandidates[i];
            double x = MapValue(c.Value, options.Scale, domainMin, domainMax, logMin, logMax, plotLeft, plotRight);
            dotExactX[i] = x;
            dots[i] = new BeeswarmDotPlacement
            {
                StableKey = c.StableKey,
                Item = c.Item,
                Value = c.Value,
                X = (float)x,
                CategoryIndex = c.CategoryIndex,
                RowIndex = c.RowIndex,
                OrderIndex = i,
            };
            rowBuckets[c.RowIndex].Add(i);
        }

        // Choose width-responsive base radius, then shrink iteratively until the densest row fits its band.
        double widthFactor = Math.Clamp(plotWidth / 480.0, 0.55, 1.0);
        double baseRadius = Math.Max(minRadius, maxRadius * widthFactor);
        double effectiveGap = options.DotGap;

        if (dots.Length > 0)
        {
            var sortedRowOrders = new int[rowCount][];
            var dotComparer = Comparer<int>.Create((ia, ib) =>
            {
                int cmp = dotExactX[ia].CompareTo(dotExactX[ib]);
                if (cmp != 0) return cmp;
                cmp = visibleCandidates[ib].SizeFactor.CompareTo(visibleCandidates[ia].SizeFactor);
                if (cmp != 0) return cmp;
                return string.CompareOrdinal(dots[ia].StableKey, dots[ib].StableKey);
            });
            for (int r = 0; r < rowCount; r++)
            {
                var bucket = rowBuckets[r];
                var order = new int[bucket.Count];
                for (int i = 0; i < bucket.Count; i++)
                {
                    order[i] = bucket[i];
                }
                if (order.Length > 1)
                {
                    Array.Sort(order, dotComparer);
                }
                sortedRowOrders[r] = order;
            }

            var blockedIntervals = new BlockedInterval[dots.Length];
            var placedX = new double[dots.Length];
            var placedY = new double[dots.Length];
            var placedR = new double[dots.Length];

            for (int attempt = 0; attempt < 8; attempt++)
            {
                effectiveGap = Math.Max(0.5, options.DotGap * (baseRadius / Math.Max(1.0, maxRadius)));
                double peakExtent = 0.0;

                for (int r = 0; r < rowCount; r++)
                {
                    var order = sortedRowOrders[r];
                    if (order.Length == 0)
                    {
                        continue;
                    }
                    double rowPeak = PackRow(
                        dotExactX,
                        dotExactOffsetY,
                        dotExactRadius,
                        visibleCandidates,
                        order,
                        baseRadius,
                        minRadius,
                        effectiveGap,
                        placedX,
                        placedY,
                        placedR,
                        blockedIntervals);
                    if (rowPeak > peakExtent)
                    {
                        peakExtent = rowPeak;
                    }
                }

                if (peakExtent <= maxHalfBand + 0.5 || baseRadius <= minRadius + 1e-3)
                {
                    break;
                }

                double ratio = Math.Clamp(maxHalfBand / Math.Max(1e-6, peakExtent) * 0.94, 0.45, 0.9);
                baseRadius = Math.Max(minRadius, baseRadius * ratio);
            }
        }

        // Convert row-local offsets into absolute Y coordinates and compute per-row summaries.
        var rows = new BeeswarmRowPlacement[rowCount];
        for (int r = 0; r < rowCount; r++)
        {
            double top = plotTop + r * (bandHeight + rowGap);
            double bottom = top + bandHeight;
            double centerY = top + compactHeaderReserve + (bandHeight - compactHeaderReserve) * 0.5;
            var bucket = rowBuckets[r];
            var dotIndices = bucket.ToArray();
            double rowSum = 0.0;
            for (int j = 0; j < dotIndices.Length; j++)
            {
                int di = dotIndices[j];
                var dot = dots[di];
                dot.OffsetY = (float)dotExactOffsetY[di];
                dot.Radius = (float)dotExactRadius[di];
                dot.Y = (float)(centerY + dotExactOffsetY[di]);
                rowSum += dot.Value;
            }
            double rowMedian = double.NaN;
            double rowMean = double.NaN;
            if (dotIndices.Length > 0)
            {
                int mid = dotIndices.Length / 2;
                rowMedian = (dotIndices.Length & 1) == 1
                    ? dots[dotIndices[mid]].Value
                    : (dots[dotIndices[mid - 1]].Value + dots[dotIndices[mid]].Value) * 0.5;
                rowMean = rowSum / dotIndices.Length;
            }
            string label = isGrouped ? rowKeys[r] : string.Empty;
            rows[r] = new BeeswarmRowPlacement(
                label,
                r,
                (float)top,
                (float)bottom,
                (float)centerY,
                dotIndices.Length,
                rowMedian)
            {
                Key = rowKeys[r],
                Mean = rowMean,
                DotIndices = dotIndices,
            };
        }

        // Overall visible statistics (dots are already sorted ascending by Value).
        var stats = BeeswarmStats.Empty;
        if (dots.Length > 0)
        {
            double sum = 0.0;
            for (int i = 0; i < dots.Length; i++)
            {
                sum += dots[i].Value;
            }
            int mid = dots.Length / 2;
            double median = (dots.Length & 1) == 1
                ? dots[mid].Value
                : (dots[mid - 1].Value + dots[mid].Value) * 0.5;
            stats = new BeeswarmStats(dots.Length, sum, sum / dots.Length, median, dots[0].Value, dots[^1].Value);
        }

        var publicCats = new BeeswarmCategory[categories.Count];
        for (int i = 0; i < categories.Count; i++)
        {
            var c = categories[i];
            publicCats[i] = new BeeswarmCategory(c.Key, c.Label, c.FixedColor);
        }

        return new BeeswarmPlacement
        {
            Dots = dots,
            Rows = rows,
            Categories = publicCats,
            ResolvedCategories = categories.ToArray(),
            Ticks = ticks,
            Scale = options.Scale,
            DomainMin = domainMin,
            DomainMax = domainMax,
            LogMin = logMin,
            LogMax = logMax,
            PlotLeft = (float)plotLeft,
            PlotRight = (float)plotRight,
            PlotTop = (float)plotTop,
            PlotBottom = (float)plotBottom,
            RowLabelWidth = (float)rowLabelWidth,
            CompactRowHeaders = isGrouped && options.CompactRowHeaders,
            BaseRadius = (float)baseRadius,
            EffectiveGap = (float)effectiveGap,
            HasSizeEncoding = hasSize,
            Stats = stats,
            IsGrouped = isGrouped,
        };
    }

    private static List<BeeswarmResolvedCategory> ResolveCategories(
        IReadOnlyList<BeeswarmItem> items,
        IReadOnlyList<BeeswarmCategory>? explicitCategories,
        IReadOnlySet<string>? hiddenCategories,
        out Dictionary<string, int> lookup)
    {
        var result = new List<BeeswarmResolvedCategory>();
        lookup = new Dictionary<string, int>(StringComparer.Ordinal);
        if (explicitCategories is not null)
        {
            for (int i = 0; i < explicitCategories.Count; i++)
            {
                var cat = explicitCategories[i];
                if (cat is null || lookup.ContainsKey(cat.Key))
                {
                    continue;
                }
                int index = result.Count;
                lookup[cat.Key] = index;
                result.Add(new BeeswarmResolvedCategory
                {
                    Key = cat.Key,
                    Label = string.IsNullOrEmpty(cat.Label) ? cat.Key : cat.Label,
                    FixedColor = cat.Color,
                    PaletteIndex = index,
                    IsHidden = hiddenCategories is not null && hiddenCategories.Contains(cat.Key),
                });
            }
        }
        // Infer any unlisted categories in order of appearance across items so color identity stays stable.
        for (int i = 0; i < items.Count; i++)
        {
            var item = items[i];
            if (item is null)
            {
                continue;
            }
            string key = item.Category ?? string.Empty;
            if (lookup.ContainsKey(key))
            {
                continue;
            }
            int index = result.Count;
            lookup[key] = index;
            result.Add(new BeeswarmResolvedCategory
            {
                Key = key,
                Label = string.IsNullOrEmpty(key) ? "Other" : key,
                FixedColor = null,
                PaletteIndex = index,
                IsHidden = hiddenCategories is not null && hiddenCategories.Contains(key),
            });
        }
        return result;
    }

    private static List<string> ResolveRowOrder(
        bool isGrouped,
        string? groupBy,
        IDictionary<string, IReadOnlyList<string>>? groupOrder,
        List<string> appeared)
    {
        if (!isGrouped || appeared.Count == 0)
        {
            return [string.Empty];
        }
        var appearedSet = new HashSet<string>(appeared, StringComparer.Ordinal);
        var ordered = new List<string>(appeared.Count);
        var added = new HashSet<string>(StringComparer.Ordinal);
        if (!string.IsNullOrEmpty(groupBy) && groupOrder is not null && groupOrder.TryGetValue(groupBy, out var preferred) && preferred is not null)
        {
            for (int i = 0; i < preferred.Count; i++)
            {
                string name = preferred[i];
                if (!string.IsNullOrEmpty(name) && appearedSet.Contains(name) && added.Add(name))
                {
                    ordered.Add(name);
                }
            }
        }
        for (int i = 0; i < appeared.Count; i++)
        {
            string name = appeared[i];
            if (added.Add(name))
            {
                ordered.Add(name);
            }
        }
        return ordered;
    }

    /// <summary>
    /// Exact circle-circle non-overlapping packing for one row.
    /// Every dot keeps its exact X coordinate and takes the valid Y closest to 0 with symmetric tie-breaking.
    /// Uses 1D vertical forbidden-interval merging per dot (O(K log K) instead of O(K^2)).
    /// </summary>
    private static double PackRow(
        double[] dotExactX,
        double[] dotExactOffsetY,
        double[] dotExactRadius,
        List<CandidateItem> candidates,
        int[] order,
        double baseRadius,
        double minRadius,
        double pad,
        double[] placedX,
        double[] placedY,
        double[] placedR,
        BlockedInterval[] intervals)
    {
        const double MergeTolerance = TangentEpsilon + 1e-9;
        int count = order.Length;
        double maxPlacedRadius = 0.0;
        int balance = 0;
        double peakExtent = 0.0;

        for (int i = 0; i < count; i++)
        {
            int dotIndex = order[i];
            double x = dotExactX[dotIndex];
            double r = Math.Max(minRadius, baseRadius * candidates[dotIndex].SizeFactor);

            // Scan backwards only through previously placed dots within one diameter of x,
            // projecting each horizontally overlapping circle onto its forbidden vertical interval.
            int intervalCount = 0;
            bool zeroBlocked = false;
            double cutoff = r + maxPlacedRadius + pad;
            for (int j = i - 1; j >= 0; j--)
            {
                double dx = x - placedX[j];
                if (dx >= cutoff)
                {
                    break;
                }
                double minDist = r + placedR[j] + pad;
                if (dx < minDist)
                {
                    double dySq = minDist * minDist - dx * dx;
                    double halfSpan = dySq > 0 ? Math.Sqrt(dySq) : 0;
                    double py = placedY[j];
                    double lo = py - halfSpan;
                    double hi = py + halfSpan;
                    intervals[intervalCount++] = new BlockedInterval(lo, hi);
                    if (lo < 0.0 && hi > 0.0)
                    {
                        zeroBlocked = true;
                    }
                }
            }

            double chosenY = 0.0;
            if (zeroBlocked)
            {
                // Sort forbidden intervals by lower bound (insertion sort for tiny K, Array.Sort otherwise).
                if (intervalCount <= 16)
                {
                    for (int a = 1; a < intervalCount; a++)
                    {
                        var key = intervals[a];
                        int b = a - 1;
                        while (b >= 0 && intervals[b].Lo > key.Lo)
                        {
                            intervals[b + 1] = intervals[b];
                            b--;
                        }
                        intervals[b + 1] = key;
                    }
                }
                else
                {
                    Array.Sort(intervals, 0, intervalCount);
                }

                // Merge overlapping/touching forbidden intervals on the fly to locate the merged block covering 0.
                double blockLo = intervals[0].Lo;
                double blockHi = intervals[0].Hi;
                for (int n = 1; n < intervalCount; n++)
                {
                    var iv = intervals[n];
                    if (iv.Lo <= blockHi + MergeTolerance)
                    {
                        if (iv.Hi > blockHi)
                        {
                            blockHi = iv.Hi;
                        }
                    }
                    else
                    {
                        if (blockLo <= 0.0 && blockHi >= 0.0)
                        {
                            break;
                        }
                        blockLo = iv.Lo;
                        blockHi = iv.Hi;
                    }
                }

                double candNeg = blockLo - TangentEpsilon;
                double candPos = blockHi + TangentEpsilon;
                double absNeg = -candNeg;
                double absPos = candPos;
                if (absNeg < absPos - 1e-3)
                {
                    chosenY = candNeg;
                }
                else if (absPos < absNeg - 1e-3)
                {
                    chosenY = candPos;
                }
                else
                {
                    bool preferNegative = balance > 0 || (balance == 0 && (i & 1) == 0);
                    chosenY = preferNegative ? candNeg : candPos;
                }
            }

            placedX[i] = x;
            placedY[i] = chosenY;
            placedR[i] = r;
            if (r > maxPlacedRadius)
            {
                maxPlacedRadius = r;
            }
            if (chosenY > TangentEpsilon)
            {
                balance++;
            }
            else if (chosenY < -TangentEpsilon)
            {
                balance--;
            }

            dotExactOffsetY[dotIndex] = chosenY;
            dotExactRadius[dotIndex] = r;
            double extent = Math.Abs(chosenY) + r;
            if (extent > peakExtent)
            {
                peakExtent = extent;
            }
        }

        return peakExtent;
    }

    private static double MapValue(
        double value,
        BeeswarmScale scale,
        double domainMin,
        double domainMax,
        double logMin,
        double logMax,
        double plotLeft,
        double plotRight)
    {
        double spanPx = plotRight - plotLeft;
        if (scale == BeeswarmScale.Log)
        {
            double logSpan = logMax - logMin;
            return Math.Abs(logSpan) < 1e-12
                ? plotLeft + spanPx * 0.5
                : plotLeft + (Math.Log10(value) - logMin) / logSpan * spanPx;
        }
        double span = domainMax - domainMin;
        return Math.Abs(span) < 1e-12
            ? plotLeft + spanPx * 0.5
            : plotLeft + (value - domainMin) / span * spanPx;
    }

    private static void ComputeScaleAndTicks(
        List<CandidateItem> visible,
        BeeswarmScale scale,
        double plotLeft,
        double plotRight,
        out double domainMin,
        out double domainMax,
        out double logMin,
        out double logMax,
        out BeeswarmTick[] ticks)
    {
        double plotWidth = Math.Max(1.0, plotRight - plotLeft);
        int desiredTicks = Math.Clamp((int)Math.Floor(plotWidth / 88.0), 3, 7);

        if (visible.Count == 0)
        {
            domainMin = scale == BeeswarmScale.Log ? 1.0 : 0.0;
            domainMax = 100.0;
            logMin = 0.0;
            logMax = 2.0;
            ticks = Array.Empty<BeeswarmTick>();
            return;
        }

        double dataMin = visible[0].Value;
        double dataMax = visible[^1].Value;

        if (scale == BeeswarmScale.Log)
        {
            double lo = Math.Log10(dataMin);
            double hi = Math.Log10(dataMax);
            if (hi - lo < 1e-6)
            {
                lo -= 0.5;
                hi += 0.5;
            }
            else
            {
                double margin = (hi - lo) * 0.03;
                lo -= margin;
                hi += margin;
            }
            logMin = lo;
            logMax = hi;
            domainMin = Math.Pow(10.0, lo);
            domainMax = Math.Pow(10.0, hi);
            ticks = BuildLogTicks(lo, hi, plotLeft, plotRight, desiredTicks);
            return;
        }

        logMin = 0.0;
        logMax = 1.0;
        if (Math.Abs(dataMax - dataMin) < 1e-12)
        {
            double pad = Math.Abs(dataMin) > 1e-6 ? Math.Abs(dataMin) * 0.1 : 1.0;
            dataMin -= pad;
            dataMax += pad;
        }

        double rawSpan = dataMax - dataMin;
        int targetSteps = Math.Max(2, desiredTicks - 1);
        double magnitude = Math.Pow(10.0, Math.Floor(Math.Log10(rawSpan / targetSteps)));
        double step = rawSpan / targetSteps;
        double niceMin = dataMin;
        double niceMax = dataMax;
        for (int i = 0; i < s_niceFactors.Length; i++)
        {
            double candidateStep = s_niceFactors[i] * magnitude;
            double lo = Math.Floor(dataMin / candidateStep) * candidateStep;
            double hi = Math.Ceiling(dataMax / candidateStep) * candidateStep;
            double steps = (hi - lo) / candidateStep;
            if (steps <= targetSteps + 2 + 1e-9)
            {
                step = candidateStep;
                niceMin = Clean(lo);
                niceMax = Clean(hi);
                break;
            }
        }

        domainMin = niceMin;
        domainMax = niceMax;
        int tickCount = Math.Clamp((int)Math.Round((domainMax - domainMin) / Math.Max(1e-12, step)) + 1, 2, 10);
        var list = new List<BeeswarmTick>(tickCount);
        for (int i = 0; i < tickCount; i++)
        {
            double v = Clean(domainMin + i * step);
            if (v > domainMax + step * 0.001)
            {
                break;
            }
            double x = MapValue(v, BeeswarmScale.Linear, domainMin, domainMax, 0, 1, plotLeft, plotRight);
            list.Add(new BeeswarmTick(v, (float)x));
        }
        ticks = list.ToArray();
    }

    private static BeeswarmTick[] BuildLogTicks(double logMin, double logMax, double plotLeft, double plotRight, int desiredTicks)
    {
        int minDecade = (int)Math.Floor(logMin);
        int maxDecade = (int)Math.Ceiling(logMax);
        int decadeCount = Math.Max(1, maxDecade - minDecade);
        var values = new List<double>();

        if (decadeCount <= desiredTicks)
        {
            // Powers of 10 first; if sparse, enrich with 1-2-5 cadence.
            for (int d = minDecade; d <= maxDecade; d++)
            {
                double v = Math.Pow(10.0, d);
                double lv = d;
                if (lv >= logMin - 1e-9 && lv <= logMax + 1e-9)
                {
                    values.Add(v);
                }
            }
            if (values.Count < Math.Min(4, desiredTicks))
            {
                values.Clear();
                for (int d = minDecade; d <= maxDecade; d++)
                {
                    double p10 = Math.Pow(10.0, d);
                    for (int m = 0; m < s_logMultipliers.Length; m++)
                    {
                        double v = Clean(s_logMultipliers[m] * p10);
                        double lv = Math.Log10(v);
                        if (lv >= logMin - 1e-9 && lv <= logMax + 1e-9)
                        {
                            values.Add(v);
                        }
                    }
                }
            }
        }
        else
        {
            int stride = Math.Max(1, (int)Math.Ceiling((double)decadeCount / Math.Max(2, desiredTicks - 1)));
            for (int d = minDecade; d <= maxDecade; d += stride)
            {
                double lv = d;
                if (lv >= logMin - 1e-9 && lv <= logMax + 1e-9)
                {
                    values.Add(Math.Pow(10.0, d));
                }
            }
        }

        if (values.Count < 2)
        {
            values.Clear();
            int steps = Math.Max(2, Math.Min(4, desiredTicks));
            for (int i = 0; i < steps; i++)
            {
                double lv = logMin + (logMax - logMin) * i / (steps - 1);
                values.Add(Clean(Math.Pow(10.0, lv)));
            }
        }

        // Filter out ticks closer than 48px so labels stay legible.
        var filtered = new List<BeeswarmTick>(values.Count);
        double lastX = double.NegativeInfinity;
        for (int i = 0; i < values.Count; i++)
        {
            double v = values[i];
            double x = MapValue(v, BeeswarmScale.Log, 0, 1, logMin, logMax, plotLeft, plotRight);
            if (x - lastX >= 48.0 || filtered.Count == 0)
            {
                filtered.Add(new BeeswarmTick(v, (float)x));
                lastX = x;
            }
        }
        return filtered.ToArray();
    }

    /// <summary>Rounds away floating-point noise (0.30000000000000004 → 0.3), matching <c>ChartTicks.Clean</c>.</summary>
    internal static double Clean(double value)
    {
        if (value == 0 || double.IsNaN(value) || double.IsInfinity(value))
        {
            return value == 0 ? 0 : value;
        }
        int digits = (int)Math.Ceiling(Math.Log10(Math.Abs(value)));
        int places = Math.Clamp(12 - digits, 0, 15);
        return Math.Round(value, places);
    }
}
