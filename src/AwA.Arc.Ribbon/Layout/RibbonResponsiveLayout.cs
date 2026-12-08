using System;
using System.Collections.Generic;

namespace AwA.Arc.Ribbon;

/// <summary>Pre-measured widths of a single <see cref="RibbonGroup"/> at each progressive collapse variant.</summary>
public sealed record RibbonGroupMeasurement(
    string GroupId,
    int CollapsePriority,
    bool CanCollapse,
    double LargeWidth,
    double MediumWidth,
    double SmallWidth,
    double CollapsedWidth)
{
    /// <summary>Returns the measured width for the requested <paramref name="variant"/>.</summary>
    public double WidthFor(RibbonGroupVariant variant) => variant switch
    {
        RibbonGroupVariant.Large => LargeWidth,
        RibbonGroupVariant.Medium => MediumWidth,
        RibbonGroupVariant.Small => SmallWidth,
        RibbonGroupVariant.Collapsed => CollapsedWidth,
        _ => LargeWidth,
    };
}

/// <summary>Assigned variant and resulting width for one group from <see cref="RibbonResponsiveLayout"/>.</summary>
public sealed record RibbonGroupVariantAssignment(
    string GroupId,
    RibbonGroupVariant Variant,
    double Width);

/// <summary>Output of <see cref="RibbonResponsiveLayout.Solve(IReadOnlyList{RibbonGroupMeasurement}, double, double)"/>.</summary>
public sealed record RibbonResponsiveLayoutResult(
    IReadOnlyList<RibbonGroupVariantAssignment> Assignments,
    double TotalWidth,
    bool FitsAvailableWidth)
{
    /// <summary>Looks up the assigned <see cref="RibbonGroupVariant"/> by <paramref name="groupId"/> (defaults to <see cref="RibbonGroupVariant.Large"/>).</summary>
    public RibbonGroupVariant GetVariant(string groupId)
    {
        for (int i = 0; i < Assignments.Count; i++)
        {
            if (string.Equals(Assignments[i].GroupId, groupId, StringComparison.Ordinal))
            {
                return Assignments[i].Variant;
            }
        }
        return RibbonGroupVariant.Large;
    }
}

/// <summary>
/// Pure, deterministic adaptive progressive collapse solver mirroring AtomUI's <c>RibbonGroupsPanel</c>.
/// <para>
/// Every group begins at <see cref="RibbonGroupVariant.Large"/>. While total width exceeds the available width,
/// the solver steps down one group at a time to its next width-reducing variant (<c>Large</c> -&gt; <c>Medium</c> -&gt;
/// <c>Small</c> -&gt; <c>Collapsed</c>). Groups with a higher <see cref="RibbonGroup.CollapsePriority"/> shrink first;
/// equal-priority groups take turns at the shallower variant; ties break from right to left (reverse group order).
/// Steps that do not reduce width are skipped, and groups with <see cref="RibbonGroup.CanCollapse"/> set to <c>false</c>
/// never enter <see cref="RibbonGroupVariant.Collapsed"/>.
/// </para>
/// </summary>
public static class RibbonResponsiveLayout
{
    private const int CollapsedLevel = (int)RibbonGroupVariant.Collapsed;
    private const double WidthEpsilon = 0.5;

    /// <summary>Measures <paramref name="groups"/> and solves their adaptive variants for <paramref name="availableWidth"/>.</summary>
    public static RibbonResponsiveLayoutResult Solve(
        IReadOnlyList<RibbonGroup> groups,
        double availableWidth,
        double? groupSpacing = null,
        RibbonLayoutMetrics? metrics = null)
    {
        ArgumentNullException.ThrowIfNull(groups);
        var m = metrics ?? RibbonLayoutMetrics.Default;
        double spacing = groupSpacing ?? m.GroupSpacing;

        if (groups.Count == 0)
        {
            return new RibbonResponsiveLayoutResult(Array.Empty<RibbonGroupVariantAssignment>(), 0.0, true);
        }

        var measurements = new RibbonGroupMeasurement[groups.Count];
        for (int i = 0; i < groups.Count; i++)
        {
            measurements[i] = RibbonGroupLayout.MeasureGroup(groups[i], m);
        }

        return Solve(measurements, availableWidth, spacing);
    }

    /// <summary>Solves adaptive variants directly from pre-measured group widths for <paramref name="availableWidth"/>.</summary>
    public static RibbonResponsiveLayoutResult Solve(
        IReadOnlyList<RibbonGroupMeasurement> measurements,
        double availableWidth,
        double groupSpacing = RibbonLayoutMetrics.DefaultGroupSpacing)
    {
        ArgumentNullException.ThrowIfNull(measurements);

        int count = measurements.Count;
        if (count == 0)
        {
            return new RibbonResponsiveLayoutResult(Array.Empty<RibbonGroupVariantAssignment>(), 0.0, true);
        }

        double spacing = Math.Max(0.0, groupSpacing);
        var levels = new int[count];
        double total = count > 1 ? spacing * (count - 1) : 0.0;
        for (int i = 0; i < count; i++)
        {
            total += measurements[i].WidthFor(RibbonGroupVariant.Large);
        }

        double limit = double.IsNaN(availableWidth) ? double.PositiveInfinity : Math.Max(0.0, availableWidth);

        while (total > limit + WidthEpsilon)
        {
            int pick = -1;
            int pickNext = 0;

            for (int i = 0; i < count; i++)
            {
                int next = NextUsefulLevel(measurements[i], levels[i]);
                if (next < 0)
                {
                    continue;
                }

                if (pick < 0 || Precedes(measurements, levels, i, pick))
                {
                    pick = i;
                    pickNext = next;
                }
            }

            if (pick < 0)
            {
                break;
            }

            double prevWidth = measurements[pick].WidthFor((RibbonGroupVariant)levels[pick]);
            double nextWidth = measurements[pick].WidthFor((RibbonGroupVariant)pickNext);
            total += nextWidth - prevWidth;
            levels[pick] = pickNext;
        }

        var assignments = new RibbonGroupVariantAssignment[count];
        double finalTotal = count > 1 ? spacing * (count - 1) : 0.0;
        for (int i = 0; i < count; i++)
        {
            var variant = (RibbonGroupVariant)levels[i];
            double w = measurements[i].WidthFor(variant);
            assignments[i] = new RibbonGroupVariantAssignment(measurements[i].GroupId, variant, w);
            finalTotal += w;
        }

        return new RibbonResponsiveLayoutResult(assignments, finalTotal, finalTotal <= limit + WidthEpsilon);
    }

    private static int NextUsefulLevel(RibbonGroupMeasurement group, int currentLevel)
    {
        double currentWidth = group.WidthFor((RibbonGroupVariant)currentLevel);
        int maxLevel = group.CanCollapse ? CollapsedLevel : CollapsedLevel - 1;
        for (int level = currentLevel + 1; level <= maxLevel; level++)
        {
            if (group.WidthFor((RibbonGroupVariant)level) < currentWidth - WidthEpsilon)
            {
                return level;
            }
        }
        return -1;
    }

    // Precedence: higher CollapsePriority first, then shallower variant (equal groups take turns), then rightmost.
    private static bool Precedes(
        IReadOnlyList<RibbonGroupMeasurement> groups,
        int[] levels,
        int candidate,
        int current)
    {
        var a = groups[candidate];
        var b = groups[current];
        if (a.CollapsePriority != b.CollapsePriority)
        {
            return a.CollapsePriority > b.CollapsePriority;
        }

        if (levels[candidate] != levels[current])
        {
            return levels[candidate] < levels[current];
        }

        return candidate > current;
    }
}
