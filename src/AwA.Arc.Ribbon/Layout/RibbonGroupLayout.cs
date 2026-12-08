using System;
using System.Collections.Generic;

namespace AwA.Arc.Ribbon;

/// <summary>Configurable sizing metrics used by <see cref="RibbonGroupLayout"/> and <see cref="RibbonResponsiveLayout"/>.</summary>
public sealed record RibbonLayoutMetrics
{
    /// <summary>Default spacing between adjacent groups inside a <see cref="RibbonTab"/>.</summary>
    public const double DefaultGroupSpacing = 8.0;

    /// <summary>Shared default metrics instance.</summary>
    public static RibbonLayoutMetrics Default { get; } = new();

    /// <summary>Total height of the command area inside a group (fits three 24px stacked rows by default).</summary>
    public double ContentHeight { get; init; } = 78.0;

    /// <summary>Height of a single Medium or Small command row.</summary>
    public double RowHeight { get; init; } = 24.0;

    /// <summary>Maximum number of Medium/Small commands stacked vertically in one column (2 or 3; default 3).</summary>
    public int MaxStackedRows { get; init; } = 3;

    /// <summary>Horizontal spacing between command columns within a group.</summary>
    public double ColumnSpacing { get; init; } = 4.0;

    /// <summary>Horizontal spacing between adjacent groups in a tab.</summary>
    public double GroupSpacing { get; init; } = DefaultGroupSpacing;

    /// <summary>Horizontal chrome width (left/right padding + divider) added to a group's content width.</summary>
    public double GroupChromeWidth { get; init; } = 18.0;

    /// <summary>Minimum width of a Large vertical button.</summary>
    public double LargeMinWidth { get; init; } = 52.0;

    /// <summary>Base width of a Small icon-only button.</summary>
    public double SmallButtonWidth { get; init; } = 28.0;

    /// <summary>Base width (icon + horizontal padding) of a Medium horizontal button before label text.</summary>
    public double MediumBaseWidth { get; init; } = 28.0;

    /// <summary>Average logical width per character for Medium labels and group headers.</summary>
    public double CharWidth { get; init; } = 6.6;

    /// <summary>Average logical width per character for Large button labels.</summary>
    public double LargeCharWidth { get; init; } = 6.2;

    /// <summary>Extra width reserved for a dropdown chevron indicator.</summary>
    public double DropDownChevronWidth { get; init; } = 14.0;

    /// <summary>Extra width reserved for a split button's secondary chevron segment in Medium/Small form.</summary>
    public double SplitChevronWidth { get; init; } = 16.0;

    /// <summary>Width of a vertical <see cref="RibbonSeparator"/> column.</summary>
    public double SeparatorWidth { get; init; } = 9.0;

    /// <summary>Minimum width of a collapsed group dropdown button.</summary>
    public double CollapsedMinWidth { get; init; } = 58.0;

    /// <summary>Width reserved in the header row when a dialog launcher button is present.</summary>
    public double LauncherWidth { get; init; } = 18.0;

    /// <summary>Fallback width for custom embedded nodes when <see cref="RibbonCommandItem.MeasuredWidth"/> is not set.</summary>
    public double DefaultCustomWidth { get; init; } = 96.0;
}

/// <summary>Single placed command item inside a <see cref="RibbonLayoutColumn"/>.</summary>
public sealed record RibbonLayoutSlot(
    int ItemIndex,
    RibbonCommandItem Item,
    RibbonItemSize EffectiveSize,
    double EstimatedWidth,
    double EstimatedHeight);

/// <summary>Vertical column of one full-height command (or separator) or 1..N stacked Medium/Small commands.</summary>
public sealed record RibbonLayoutColumn(
    IReadOnlyList<RibbonLayoutSlot> Slots,
    double Width,
    bool IsFullHeight);

/// <summary>Result of column-stacking layout for a single <see cref="RibbonGroup"/> at a given <see cref="RibbonGroupVariant"/>.</summary>
public sealed record RibbonGroupColumnPlan(
    RibbonGroupVariant Variant,
    IReadOnlyList<RibbonLayoutColumn> Columns,
    double ContentWidth,
    double TotalWidth);

/// <summary>
/// Pure, deterministic column-stacking and width-estimation engine for a <see cref="RibbonGroup"/>,
/// mirroring AtomUI's <c>RibbonGroupLayout</c> and <c>RibbonGroupItemsPanel</c>.
/// </summary>
public static class RibbonGroupLayout
{
    /// <summary>Returns the maximum <see cref="RibbonItemSize"/> allowed for commands under <paramref name="variant"/>.</summary>
    public static RibbonItemSize? SizeCapForVariant(RibbonGroupVariant variant) => variant switch
    {
        RibbonGroupVariant.Medium => RibbonItemSize.Medium,
        RibbonGroupVariant.Small => RibbonItemSize.Small,
        _ => null,
    };

    /// <summary>
    /// Computes the effective display size of a command given its declared <paramref name="declaredSize"/>,
    /// <paramref name="minSize"/> floor, and the group's active <paramref name="variant"/>.
    /// </summary>
    public static RibbonItemSize ResolveItemSize(
        RibbonItemSize declaredSize,
        RibbonItemSize minSize,
        RibbonGroupVariant variant)
    {
        var cap = SizeCapForVariant(variant);
        if (cap is null)
        {
            return declaredSize;
        }

        int declared = (int)declaredSize;
        int floor = Math.Min(declared, (int)minSize);
        int capped = Math.Min(declared, (int)cap.Value);
        return (RibbonItemSize)Math.Max(capped, floor);
    }

    /// <summary>Estimates the logical pixel width of <paramref name="item"/> at <paramref name="effectiveSize"/>.</summary>
    public static double EstimateItemWidth(
        RibbonCommandItem item,
        RibbonItemSize effectiveSize,
        RibbonLayoutMetrics? metrics = null)
    {
        ArgumentNullException.ThrowIfNull(item);
        var m = metrics ?? RibbonLayoutMetrics.Default;

        if (item.MeasuredWidth is { } explicitWidth && explicitWidth >= 0 && !double.IsNaN(explicitWidth))
        {
            return explicitWidth;
        }

        if (item.Kind == RibbonCommandKind.Separator)
        {
            return m.SeparatorWidth;
        }

        if (item.CustomContent is not null)
        {
            return m.DefaultCustomWidth;
        }

        int labelLen = string.IsNullOrEmpty(item.Label) ? 0 : item.Label.Length;
        bool hasDropDown = item.Kind == RibbonCommandKind.DropDown;
        bool hasSplit = item.Kind == RibbonCommandKind.Split;

        return effectiveSize switch
        {
            RibbonItemSize.Large => Math.Max(
                m.LargeMinWidth,
                16.0 + labelLen * m.LargeCharWidth + ((hasDropDown || hasSplit) ? 8.0 : 0.0)),

            RibbonItemSize.Medium => m.MediumBaseWidth
                + labelLen * m.CharWidth
                + (hasDropDown ? m.DropDownChevronWidth : hasSplit ? m.SplitChevronWidth : 0.0),

            _ => m.SmallButtonWidth
                + (hasDropDown ? m.DropDownChevronWidth - 2.0 : hasSplit ? m.SplitChevronWidth - 2.0 : 0.0),
        };
    }

    /// <summary>Estimates the width of a group's bottom header row (title plus optional dialog launcher).</summary>
    public static double EstimateHeaderWidth(
        string? header,
        bool hasLauncher,
        RibbonLayoutMetrics? metrics = null)
    {
        var m = metrics ?? RibbonLayoutMetrics.Default;
        int len = string.IsNullOrEmpty(header) ? 0 : header.Length;
        double textW = len == 0 ? 0.0 : len * (m.CharWidth * 0.9) + 8.0;
        return textW + (hasLauncher ? m.LauncherWidth : 0.0);
    }

    /// <summary>Estimates the width of <paramref name="group"/> when collapsed into a single dropdown button.</summary>
    public static double EstimateCollapsedWidth(
        RibbonGroup group,
        RibbonLayoutMetrics? metrics = null)
    {
        ArgumentNullException.ThrowIfNull(group);
        var m = metrics ?? RibbonLayoutMetrics.Default;
        int len = string.IsNullOrEmpty(group.Header) ? 0 : group.Header.Length;
        double buttonW = Math.Max(m.CollapsedMinWidth, 24.0 + len * m.LargeCharWidth);
        return m.GroupChromeWidth + buttonW;
    }

    /// <summary>
    /// Packs visible commands into vertical columns for <paramref name="variant"/>:
    /// Large buttons and Separators occupy a full-height column each; Medium and Small buttons
    /// stack up to <see cref="RibbonLayoutMetrics.MaxStackedRows"/> high (fitting within <see cref="RibbonLayoutMetrics.ContentHeight"/>).
    /// </summary>
    public static RibbonGroupColumnPlan BuildColumns(
        IReadOnlyList<RibbonCommandItem> items,
        RibbonGroupVariant variant,
        RibbonLayoutMetrics? metrics = null)
    {
        ArgumentNullException.ThrowIfNull(items);
        var m = metrics ?? RibbonLayoutMetrics.Default;
        // When a group is collapsed, its popup renders commands at full declared (Large) layout.
        var layoutVariant = variant == RibbonGroupVariant.Collapsed ? RibbonGroupVariant.Large : variant;
        int maxRows = Math.Max(1, m.MaxStackedRows);
        double maxHeight = Math.Max(m.RowHeight, m.ContentHeight);

        var columns = new List<RibbonLayoutColumn>();
        var currentSlots = new List<RibbonLayoutSlot>(maxRows);
        double currentColWidth = 0.0;
        double currentColHeight = 0.0;

        void FlushColumn()
        {
            if (currentSlots.Count == 0)
            {
                return;
            }

            columns.Add(new RibbonLayoutColumn(
                currentSlots.ToArray(),
                currentColWidth,
                IsFullHeight: false));
            currentSlots.Clear();
            currentColWidth = 0.0;
            currentColHeight = 0.0;
        }

        for (int i = 0; i < items.Count; i++)
        {
            var item = items[i];
            if (!item.IsVisible)
            {
                continue;
            }

            bool isSeparator = item.Kind == RibbonCommandKind.Separator;
            var effectiveSize = isSeparator
                ? RibbonItemSize.Large
                : ResolveItemSize(item.Size, item.MinSize, layoutVariant);
            double width = EstimateItemWidth(item, effectiveSize, m);
            bool fullHeight = isSeparator || (item.CustomContent is null && effectiveSize == RibbonItemSize.Large);

            if (fullHeight)
            {
                FlushColumn();
                var slot = new RibbonLayoutSlot(i, item, effectiveSize, width, maxHeight);
                columns.Add(new RibbonLayoutColumn([slot], width, IsFullHeight: true));
                continue;
            }

            double rowHeight = m.RowHeight;
            if (currentSlots.Count > 0 && (currentSlots.Count >= maxRows || currentColHeight + rowHeight > maxHeight + 0.01))
            {
                FlushColumn();
            }

            currentSlots.Add(new RibbonLayoutSlot(i, item, effectiveSize, width, rowHeight));
            currentColHeight += rowHeight;
            if (width > currentColWidth)
            {
                currentColWidth = width;
            }
        }

        FlushColumn();

        double contentWidth = 0.0;
        for (int i = 0; i < columns.Count; i++)
        {
            contentWidth += columns[i].Width;
        }
        if (columns.Count > 1)
        {
            contentWidth += m.ColumnSpacing * (columns.Count - 1);
        }

        double totalWidth = m.GroupChromeWidth + contentWidth;
        return new RibbonGroupColumnPlan(variant, columns, contentWidth, totalWidth);
    }

    /// <summary>Computes the total width of <paramref name="group"/> at <paramref name="variant"/>.</summary>
    public static double MeasureGroupWidth(
        RibbonGroup group,
        RibbonGroupVariant variant,
        RibbonLayoutMetrics? metrics = null)
    {
        ArgumentNullException.ThrowIfNull(group);
        var m = metrics ?? RibbonLayoutMetrics.Default;

        if (variant == RibbonGroupVariant.Collapsed)
        {
            return EstimateCollapsedWidth(group, m);
        }

        var plan = BuildColumns(group.Items, variant, m);
        double headerW = EstimateHeaderWidth(group.Header, group.DialogLauncherCallback is not null, m);
        return m.GroupChromeWidth + Math.Max(plan.ContentWidth, headerW);
    }

    /// <summary>Measures <paramref name="group"/> across all four adaptive variants (<c>Large</c> -> <c>Collapsed</c>).</summary>
    public static RibbonGroupMeasurement MeasureGroup(
        RibbonGroup group,
        RibbonLayoutMetrics? metrics = null)
    {
        ArgumentNullException.ThrowIfNull(group);
        var m = metrics ?? RibbonLayoutMetrics.Default;
        return new RibbonGroupMeasurement(
            GroupId: group.Id,
            CollapsePriority: group.CollapsePriority,
            CanCollapse: group.CanCollapse,
            LargeWidth: MeasureGroupWidth(group, RibbonGroupVariant.Large, m),
            MediumWidth: MeasureGroupWidth(group, RibbonGroupVariant.Medium, m),
            SmallWidth: MeasureGroupWidth(group, RibbonGroupVariant.Small, m),
            CollapsedWidth: MeasureGroupWidth(group, RibbonGroupVariant.Collapsed, m));
    }
}
