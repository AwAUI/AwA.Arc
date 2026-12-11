using System;
using System.Collections.Generic;

namespace AwA.Arc.Pro;

/// <summary>One virtualized row in the emoji grid: either a 28px section header or a 36px row of up to 9 emoji.</summary>
internal readonly record struct EmojiGridRow(
    int SectionIndex,
    int StartIndex,
    int Count,
    double Y,
    double Height,
    bool IsHeader);

/// <summary>
/// Geometry, binary-search viewport windowing, sticky header push-off math, and keyboard navigation
/// for <see cref="EmojiPicker"/> (1:1 with official TKCode.Arc <c>EmojiPickerGrid</c> and <c>EmojiPickerToken</c>).
/// </summary>
internal sealed class EmojiGridLayout
{
    public const int PanelWidth = 352;
    public const int Columns = 9;
    public const double CellSize = 36.0;
    public const double HeaderHeight = 28.0;
    public const double GridHeight = 288.0;
    public const double TabSize = 32.0;
    public const double ToneCellSize = 32.0;
    public const double PreviewHeight = 40.0;
    public const int OverscanRows = 1;

    private readonly List<EmojiGridRow> _rows = new(256);
    private IReadOnlyList<EmojiPickerSection> _sections = Array.Empty<EmojiPickerSection>();
    private double[] _sectionTops = Array.Empty<double>();
    private int[] _sectionFirstRow = Array.Empty<int>();
    private double _totalHeight;
    private int _totalEmojiCount;

    public IReadOnlyList<EmojiPickerSection> Sections => _sections;
    public IReadOnlyList<EmojiGridRow> Rows => _rows;
    public double TotalHeight => _totalHeight;
    public int TotalEmojiCount => _totalEmojiCount;

    public void Build(IReadOnlyList<EmojiPickerSection> sections)
    {
        _sections = sections;
        _rows.Clear();
        _sectionTops = new double[sections.Count];
        _sectionFirstRow = new int[sections.Count];

        double y = 0;
        int totalEmoji = 0;
        for (int s = 0; s < sections.Count; s++)
        {
            int count = sections[s].Items.Count;
            _sectionTops[s] = y;
            _sectionFirstRow[s] = _rows.Count;
            if (count == 0)
            {
                continue;
            }
            totalEmoji += count;
            _rows.Add(new EmojiGridRow(s, 0, 0, y, HeaderHeight, IsHeader: true));
            y += HeaderHeight;
            for (int start = 0; start < count; start += Columns)
            {
                int rowCount = Math.Min(Columns, count - start);
                _rows.Add(new EmojiGridRow(s, start, rowCount, y, CellSize, IsHeader: false));
                y += CellSize;
            }
        }

        _totalHeight = _rows.Count > 0 ? y + 4.0 : 0.0;
        _totalEmojiCount = totalEmoji;
    }

    public double SectionTop(int section)
        => section >= 0 && section < _sectionTops.Length ? _sectionTops[section] : 0;

    public int IndexOfSection(EmojiCategory category)
    {
        for (int i = 0; i < _sections.Count; i++)
        {
            if (_sections[i].Category == category)
            {
                return i;
            }
        }
        // Backward-compat: Gestures maps to People in the official catalog
        if (category == EmojiCategory.Gestures)
        {
            for (int i = 0; i < _sections.Count; i++)
            {
                if (_sections[i].Category == EmojiCategory.People)
                {
                    return i;
                }
            }
        }
        return -1;
    }

    /// <summary>Binary search for the last row starting at or before <paramref name="y"/>.</summary>
    public int FirstRowAt(double y)
    {
        if (_rows.Count == 0)
        {
            return 0;
        }
        int lo = 0, hi = _rows.Count - 1, found = 0;
        while (lo <= hi)
        {
            int mid = (lo + hi) >> 1;
            if (_rows[mid].Y <= y)
            {
                found = mid;
                lo = mid + 1;
            }
            else
            {
                hi = mid - 1;
            }
        }
        return found;
    }

    /// <summary>Computes the inclusive visible row range [FirstRow..LastRow] for the current scroll viewport.</summary>
    public (int FirstRow, int LastRow) VisibleRange(double scrollTop, double viewportHeight = GridHeight, int overscanRows = OverscanRows)
    {
        if (_rows.Count == 0)
        {
            return (0, -1);
        }
        double clampedTop = Math.Max(0, scrollTop);
        double overscanPx = overscanRows * CellSize;
        int first = FirstRowAt(Math.Max(0, clampedTop - overscanPx));
        double bottom = clampedTop + Math.Max(CellSize, viewportHeight) + overscanPx;
        int last = first;
        while (last + 1 < _rows.Count && _rows[last + 1].Y <= bottom)
        {
            last++;
        }
        return (first, last);
    }

    /// <summary>Returns the section index covering <paramref name="y"/>.</summary>
    public int SectionAt(double y)
    {
        int found = -1;
        for (int s = 0; s < _sectionTops.Length; s++)
        {
            if (_sections[s].Items.Count == 0)
            {
                continue;
            }
            if (_sectionTops[s] <= y + 0.5 || found < 0)
            {
                found = s;
            }
            else
            {
                break;
            }
        }
        return found;
    }

    /// <summary>
    /// Computes pinned sticky header state: visible when scrolled past 0.5px, pushed upward smoothly
    /// as the next section's title approaches within <see cref="HeaderHeight"/>.
    /// </summary>
    public (bool Visible, int SectionIndex, double TranslateY) PinnedHeaderState(double scrollTop)
    {
        if (scrollTop <= 0.5 || _sections.Count == 0)
        {
            return (false, -1, 0);
        }
        int section = SectionAt(scrollTop);
        if (section < 0)
        {
            return (false, -1, 0);
        }
        double translateY = 0;
        for (int next = section + 1; next < _sections.Count; next++)
        {
            if (_sections[next].Items.Count > 0)
            {
                double delta = _sectionTops[next] - scrollTop - HeaderHeight;
                if (delta < 0)
                {
                    translateY = Math.Max(-HeaderHeight, delta);
                }
                break;
            }
        }
        return (true, section, translateY);
    }

    /// <summary>Vertical bounds (Top, Bottom) of cell (<paramref name="section"/>, <paramref name="index"/>).</summary>
    public (double Top, double Bottom) CellVerticalBounds(int section, int index)
    {
        if (section < 0 || section >= _sections.Count || index < 0 || index >= _sections[section].Items.Count)
        {
            return (0, 0);
        }
        int rowOffset = index / Columns;
        double top = _sectionTops[section] + HeaderHeight + rowOffset * CellSize;
        return (top, top + CellSize);
    }

    public (int Section, int Index) FirstItem()
    {
        for (int s = 0; s < _sections.Count; s++)
        {
            if (_sections[s].Items.Count > 0)
            {
                return (s, 0);
            }
        }
        return (-1, -1);
    }

    public (int Section, int Index) LastItem()
    {
        for (int s = _sections.Count - 1; s >= 0; s--)
        {
            if (_sections[s].Items.Count > 0)
            {
                return (s, _sections[s].Items.Count - 1);
            }
        }
        return (-1, -1);
    }

    public EmojiPickerItem? GetItem(int section, int index)
        => section >= 0 && section < _sections.Count && index >= 0 && index < _sections[section].Items.Count
            ? _sections[section].Items[index]
            : null;

    public (int Section, int Index) Step(int section, int index, int delta)
    {
        int s = section;
        int i = index + delta;
        while (s >= 0 && s < _sections.Count)
        {
            if (i >= 0 && i < _sections[s].Items.Count)
            {
                return (s, i);
            }
            s += delta;
            if (s < 0 || s >= _sections.Count)
            {
                break;
            }
            i = delta > 0 ? 0 : _sections[s].Items.Count - 1;
        }
        return (section, index);
    }

    public (int Section, int Index) Vertical(int section, int index, int rowDelta)
    {
        if (section < 0 || section >= _sectionFirstRow.Length || _rows.Count == 0)
        {
            return (section, index);
        }
        int current = _sectionFirstRow[section] + 1 + (index / Columns);
        if (current < 0 || current >= _rows.Count || _rows[current].IsHeader || _rows[current].SectionIndex != section)
        {
            // Fallback linear scan if section had unexpected layout
            current = -1;
            for (int r = 0; r < _rows.Count; r++)
            {
                var row = _rows[r];
                if (!row.IsHeader && row.SectionIndex == section && index >= row.StartIndex && index < row.StartIndex + row.Count)
                {
                    current = r;
                    break;
                }
            }
            if (current < 0)
            {
                return (section, index);
            }
        }

        int column = index - _rows[current].StartIndex;
        int direction = Math.Sign(rowDelta);
        int remaining = Math.Abs(rowDelta);
        int target = current;
        for (int r = current + direction; r >= 0 && r < _rows.Count && remaining > 0; r += direction)
        {
            if (_rows[r].IsHeader)
            {
                continue;
            }
            target = r;
            remaining--;
        }

        if (target == current)
        {
            return (section, index);
        }
        var found = _rows[target];
        return (found.SectionIndex, found.StartIndex + Math.Min(column, found.Count - 1));
    }

    public (int Section, int Index) RowEdge(int section, int index, bool start)
    {
        if (section < 0 || section >= _sections.Count)
        {
            return (section, index);
        }
        int count = _sections[section].Items.Count;
        if (count == 0)
        {
            return (section, index);
        }
        int rowStart = (index / Columns) * Columns;
        int rowEnd = Math.Min(count - 1, rowStart + Columns - 1);
        return (section, start ? rowStart : rowEnd);
    }
}
