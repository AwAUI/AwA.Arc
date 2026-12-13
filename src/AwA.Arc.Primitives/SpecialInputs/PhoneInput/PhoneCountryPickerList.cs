using System;
using System.Collections.Generic;
using System.Globalization;
using AwA.Arc.Motion;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc;

/// <summary>Flat virtualized item descriptor inside <see cref="PhoneCountryListLayout"/>.</summary>
internal readonly struct PhoneCountryLayoutItem
{
    public PhoneCountryLayoutItem(
        int sectionIndex,
        int rowIndex,
        string? key,
        string? label,
        PhoneCountry? country,
        double top,
        double height)
    {
        SectionIndex = sectionIndex;
        RowIndex = rowIndex;
        Key = key;
        Label = label;
        Country = country;
        Top = top;
        Height = height;
    }

    public int SectionIndex { get; }
    /// <summary>Zero-based option row index, or -1 for a section label.</summary>
    public int RowIndex { get; }
    public string? Key { get; }
    public string? Label { get; }
    public PhoneCountry? Country { get; }
    public double Top { get; }
    public double Height { get; }
    public double Bottom => Top + Height;
    public bool IsLabel => RowIndex < 0;
}

/// <summary>
/// Precomputed vertical geometry for the country picker listbox matching AtomUI.Arc's
/// <c>PhoneInputCountryList</c> metrics (36px rows, 2px row gap, 4px group gap, 28px section labels).
/// Supports O(log N) visible-range queries for extreme virtualization across 210+ countries.
/// </summary>
internal sealed class PhoneCountryListLayout
{
    public const double RowHeight = 36.0;
    public const double RowGap = 2.0;
    public const double GroupGap = 4.0;
    public const double LabelHeight = 28.0;
    public const double ListMaxHeight = 280.0;
    public const int OverscanItems = 3;

    private readonly List<PhoneCountryLayoutItem> _items = new(224);
    private readonly List<int> _rowToItemIndex = new(224);
    private readonly Dictionary<string, int> _keyToRowIndex = new(224, StringComparer.Ordinal);

    public IReadOnlyList<PhoneCountryLayoutItem> Items => _items;
    public int RowCount => _rowToItemIndex.Count;
    public double Extent { get; private set; }

    public void Rebuild(IReadOnlyList<PhoneCountrySection> sections)
    {
        _items.Clear();
        _rowToItemIndex.Clear();
        _keyToRowIndex.Clear();

        double y = 0.0;
        int row = 0;

        for (int s = 0; s < sections.Count; s++)
        {
            var section = sections[s];
            if (s > 0 && _items.Count > 0)
            {
                y += RowGap + GroupGap;
            }

            bool firstInSection = true;
            if (!string.IsNullOrEmpty(section.Label))
            {
                _items.Add(new PhoneCountryLayoutItem(s, -1, "h-" + section.Key, section.Label, null, y, LabelHeight));
                y += LabelHeight;
                firstInSection = false;
            }

            var countries = section.Countries;
            for (int c = 0; c < countries.Count; c++)
            {
                if (!firstInSection)
                {
                    y += RowGap;
                }
                firstInSection = false;

                var country = countries[c];
                string key = section.Key + "-" + country.Iso;
                int itemIdx = _items.Count;
                _rowToItemIndex.Add(itemIdx);
                _keyToRowIndex[key] = row;
                _items.Add(new PhoneCountryLayoutItem(s, row, key, null, country, y, RowHeight));
                y += RowHeight;
                row++;
            }
        }

        Extent = y;
    }

    public PhoneCountry? CountryAt(int row)
        => (uint)row < (uint)_rowToItemIndex.Count ? _items[_rowToItemIndex[row]].Country : null;

    public string? KeyAt(int row)
        => (uint)row < (uint)_rowToItemIndex.Count ? _items[_rowToItemIndex[row]].Key : null;

    public int IndexOfKey(string? key)
        => key is not null && _keyToRowIndex.TryGetValue(key, out int row) ? row : -1;

    public double RowTop(int row)
        => (uint)row < (uint)_rowToItemIndex.Count ? _items[_rowToItemIndex[row]].Top : 0.0;

    public double RowBottom(int row)
        => (uint)row < (uint)_rowToItemIndex.Count ? _items[_rowToItemIndex[row]].Bottom : 0.0;

    /// <summary>O(log N) binary search returning the inclusive [first, last] item indices covering [scrollTop, scrollTop + viewportHeight].</summary>
    public (int First, int Last) VisibleItemRange(double scrollTop, double viewportHeight)
    {
        int count = _items.Count;
        if (count == 0) return (0, -1);

        double viewTop = Math.Max(0.0, scrollTop);
        double viewBottom = viewTop + Math.Max(RowHeight, viewportHeight);

        // Find first item whose Bottom > viewTop
        int lo = 0;
        int hi = count - 1;
        int first = count;
        while (lo <= hi)
        {
            int mid = lo + ((hi - lo) >> 1);
            if (_items[mid].Bottom > viewTop)
            {
                first = mid;
                hi = mid - 1;
            }
            else
            {
                lo = mid + 1;
            }
        }

        if (first >= count)
        {
            first = count - 1;
        }

        // Advance to last item whose Top < viewBottom
        int last = first;
        while (last + 1 < count && _items[last + 1].Top < viewBottom)
        {
            last++;
        }

        first = Math.Max(0, first - OverscanItems);
        last = Math.Min(count - 1, last + OverscanItems);
        return (first, last);
    }
}

/// <summary>
/// Imperative active-row highlight controller shared between <see cref="PhoneInput"/> and
/// <see cref="PhoneCountryVirtualList"/> so pointer hover and in-viewport keyboard stepping
/// glide the highlight backdrop and toggle <c>data-active</c> with zero VDOM rebuilds.
/// </summary>
internal sealed class PhoneRowHighlightSync
{
    public Ref<Element> HighlightRef { get; } = new();
    public Dictionary<int, Ref<Element>> RowRefs { get; } = new(32);
    public int ListBuildCount { get; set; }

    public void ClearBeforeBuild()
    {
        foreach (var kv in RowRefs)
        {
            kv.Value.Current?.SetAttributeOverride("data-active", null);
        }
        RowRefs.Clear();
    }

    public Ref<Element> RegisterRow(int rowIndex)
    {
        var r = new Ref<Element>();
        RowRefs[rowIndex] = r;
        return r;
    }

    public void UpdateActiveRow(int oldRow, int newRow, PhoneCountryListLayout layout)
    {
        if (oldRow >= 0 && oldRow != newRow && RowRefs.TryGetValue(oldRow, out var oldRef))
        {
            oldRef.Current?.SetAttributeOverride("data-active", "false");
        }
        if (newRow >= 0 && RowRefs.TryGetValue(newRow, out var newRef))
        {
            newRef.Current?.SetAttributeOverride("data-active", "true");
        }
        if (HighlightRef.Current is { IsAttached: true } hl)
        {
            if (newRow >= 0 && newRow < layout.RowCount)
            {
                double hlTop = layout.RowTop(newRow);
                hl.SetAttributeOverride("data-active-row", newRow.ToString(CultureInfo.InvariantCulture));
                hl.SetStyleOverrides([
                    new("transform", FormattableString.Invariant($"translateY({hlTop:0.##}px)")),
                    new("opacity", "1"),
                ]);
            }
            else
            {
                hl.SetAttributeOverride("data-active-row", null);
                hl.SetStyleOverride("opacity", "0");
            }
        }
    }
}

/// <summary>
/// Isolated virtualized viewport for the country picker list. Subscribes only to scroll-window ticks
/// so scrolling and keyboard/pointer highlighting never rebuild the outer <see cref="PhoneInput"/>,
/// and pointer hover/in-viewport highlighting never even rebuilds this virtualized list.
/// </summary>
internal sealed partial class PhoneCountryVirtualList : Component
{
    public PhoneCountryListLayout? Layout { get; set; }
    public PhoneRowHighlightSync? HighlightSync { get; set; }
    public State<int>? WindowTick { get; set; }
    public State<int>? ActiveTick { get; set; }
    public Func<double>? GetScrollTop { get; set; }
    public Func<int>? GetActiveRow { get; set; }
    public PhoneCountry? SelectedCountry { get; set; }
    public string? EmptyMessage { get; set; }
    public Action<int>? OnRowHover { get; set; }
    public Action<int>? OnRowPick { get; set; }
    public Action<int>? OnRenderedCountChanged { get; set; }

    protected override Node Build()
    {
        _ = WindowTick?.Value;
        _ = ActiveTick?.Value;
        if (HighlightSync is { } syncCounter)
        {
            syncCounter.ListBuildCount++;
            syncCounter.ClearBeforeBuild();
        }

        var layout = Layout;
        if (layout is null || layout.RowCount == 0)
        {
            OnRenderedCountChanged?.Invoke(0);
            var empty = new Div
            {
                Class = "px-3 py-4 text-center text-xs text-muted select-none",
                Children = [new UIText(EmptyMessage ?? "No matching countries")],
            };
            empty.Attributes["data-slot"] = "arc-phone-empty";
            empty.Attributes["role"] = "status";
            return empty;
        }

        double scrollTop = GetScrollTop?.Invoke() ?? 0.0;
        int activeRow = GetActiveRow?.Invoke() ?? -1;
        var selectedIso = SelectedCountry?.Iso;
        var motion = ArcThemeManager.MotionLevel;

        var (first, last) = layout.VisibleItemRange(scrollTop, PhoneCountryListLayout.ListMaxHeight);
        int sliceCount = last >= first ? (last - first + 1) : 0;
        var children = new NodeList(sliceCount + 1);

        // Persistent gliding active-row highlight background (mirroring AtomUI.Arc's HighlightLayer)
        {
            bool hasActive = activeRow >= 0 && activeRow < layout.RowCount;
            double hlTop = hasActive ? layout.RowTop(activeRow) : 0.0;
            string hlTransition = motion switch
            {
                ArcMotionLevel.Full => "transition-[transform,opacity] duration-150 ease-out",
                ArcMotionLevel.Reduced => "transition-opacity duration-100",
                _ => "",
            };
            var highlight = new Div
            {
                Key = "__arc-phone-row-highlight",
                Ref = HighlightSync?.HighlightRef,
                Class = ArcParts.Cn(
                    "pointer-events-none absolute left-0 right-0 rounded-[14px] bg-surface-muted/90",
                    hlTransition),
                Style = FormattableString.Invariant(
                    $"top: 0px; height: {PhoneCountryListLayout.RowHeight:0.##}px; transform: translateY({hlTop:0.##}px); opacity: {(hasActive ? "1" : "0")};"),
            };
            highlight.Attributes["aria-hidden"] = "true";
            highlight.Attributes["data-slot"] = "arc-phone-row-highlight";
            if (hasActive) highlight.Attributes["data-active-row"] = activeRow.ToString(CultureInfo.InvariantCulture);
            children.Add(highlight);
        }

        int renderedOptions = 0;
        var items = layout.Items;
        for (int i = first; i <= last; i++)
        {
            var item = items[i];
            if (item.IsLabel)
            {
                var header = new Div
                {
                    Key = item.Key!,
                    Class = "flex items-center px-3 pt-2 pb-1 text-[11px] font-medium tracking-wide text-muted select-none",
                    Style = FormattableString.Invariant(
                        $"position: absolute; top: {item.Top:0.##}px; left: 0; right: 0; height: {item.Height:0.##}px;"),
                    Children = [new UIText(item.Label!)],
                };
                header.Attributes["data-slot"] = "arc-phone-section-header";
                children.Add(header);
                continue;
            }

            renderedOptions++;
            var country = item.Country!;
            int capturedRow = item.RowIndex;
            bool isSelected = selectedIso is not null && string.Equals(country.Iso, selectedIso, StringComparison.OrdinalIgnoreCase);
            bool isActive = capturedRow == activeRow;

            var rightChildren = new NodeList(2)
            {
                new Span("+" + country.Dial)
                {
                    Class = "shrink-0 text-xs tabular-nums text-muted",
                },
            };
            if (isSelected)
            {
                rightChildren.Add(ArcParts.Glyph(ArcIcons.Check, "size-3.5 shrink-0 text-foreground pointer-events-none"));
            }

            var rowBtn = new UIButton
            {
                Key = item.Key!,
                Ref = HighlightSync?.RegisterRow(capturedRow),
                Class = ArcParts.Cn(
                    "relative z-10 flex w-full items-center justify-between gap-2 rounded-[14px] border-0 bg-transparent px-3 text-left text-[13px] outline-none cursor-pointer",
                    motion == ArcMotionLevel.Off ? null : "transition-colors duration-100",
                    isSelected ? "font-medium text-foreground" : "text-secondary hover:text-foreground"),
                Style = FormattableString.Invariant(
                    $"position: absolute; top: {item.Top:0.##}px; left: 0; right: 0; height: {item.Height:0.##}px;"),
                OnPointerEnter = _ => OnRowHover?.Invoke(capturedRow),
                OnClick = _ => OnRowPick?.Invoke(capturedRow),
                Children =
                [
                    new Div
                    {
                        Class = "flex min-w-0 items-center gap-2.5",
                        Children =
                        [
                            new Span(country.Flag) { Class = "inline-flex w-5 shrink-0 justify-center text-[16px] leading-none" },
                            new UIText(country.Name) { Class = "truncate" },
                        ],
                    },
                    new Div
                    {
                        Class = "flex shrink-0 items-center gap-2",
                        Children = rightChildren,
                    },
                ],
            };
            rowBtn.Attributes["type"] = "button";
            rowBtn.Attributes["role"] = "option";
            rowBtn.Attributes["aria-selected"] = isSelected ? "true" : "false";
            rowBtn.Attributes["data-slot"] = "arc-phone-country-option";
            rowBtn.Attributes["data-iso"] = country.Iso;
            rowBtn.Attributes["data-dial"] = country.Dial;
            rowBtn.Attributes["data-active"] = isActive ? "true" : "false";
            rowBtn.Attributes["data-selected"] = isSelected ? "true" : "false";
            children.Add(rowBtn);
        }

        OnRenderedCountChanged?.Invoke(renderedOptions);

        var canvas = new Div
        {
            Class = "relative w-full",
            Style = FormattableString.Invariant($"height: {layout.Extent:0.##}px;"),
            Children = children,
        };
        canvas.Attributes["data-slot"] = "arc-phone-country-canvas";
        return canvas;
    }
}
