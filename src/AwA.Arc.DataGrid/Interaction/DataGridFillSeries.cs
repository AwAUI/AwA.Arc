using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace AwA.Arc.DataGrid;

/// <summary>
/// Smart fill handle extrapolation engine: extends arithmetic numeric sequences, daily/monthly date sequences,
/// numbered text patterns (e.g. "Item 1", "Item 2" -> "Item 3"), or repeats patterns cyclically.
/// </summary>
public static class DataGridFillSeries
{
    /// <summary>
    /// Computes <paramref name="count"/> extrapolated values continuing <paramref name="source"/>
    /// forward (down/right) or backward (up/left, nearest first).
    /// </summary>
    public static IReadOnlyList<object?> Extend(
        IReadOnlyList<object?> source,
        int count,
        bool forward = true,
        DataGridColumnType? type = null)
    {
        var result = new object?[Math.Max(0, count)];
        if (count <= 0 || source.Count == 0)
        {
            return result;
        }

        // 1. Date sequence (daily or monthly)
        if ((type == DataGridColumnType.Date || type is null) && source.Count > 1 && TryExtractDates(source, out DateOnly[] dates))
        {
            if (TryDateSeries(dates, count, forward, result))
            {
                return result;
            }
        }

        // 2. Arithmetic numeric sequence
        if (source.Count > 1 && TryExtractDecimals(source, out decimal[] numbers))
        {
            decimal step = numbers[1] - numbers[0];
            bool even = true;
            for (int i = 2; i < numbers.Length; i++)
            {
                if (numbers[i] - numbers[i - 1] != step)
                {
                    even = false;
                    break;
                }
            }
            if (even)
            {
                try
                {
                    for (int i = 0; i < count; i++)
                    {
                        result[i] = forward ? numbers[^1] + step * (i + 1) : numbers[0] - step * (i + 1);
                    }
                    return result;
                }
                catch (OverflowException)
                {
                }
            }
        }

        // 3. Numbered text pattern (e.g. "Q1", "Q2" -> "Q3", "Q4"; "Item 10", "Item 20" -> "Item 30")
        if (source.Count > 1 && source.All(static v => v is string s && s.Length > 0))
        {
            if (TryNumberedTextSeries(source, count, forward, result))
            {
                return result;
            }
        }

        // 4. Default: cyclic repetition
        for (int i = 0; i < count; i++)
        {
            result[i] = forward
                ? source[i % source.Count]
                : source[source.Count - 1 - (i % source.Count)];
        }
        return result;
    }

    /// <summary>
    /// Locks a fill-handle drag to either vertical or horizontal extension relative to <paramref name="source"/>.
    /// </summary>
    public static DataGridCellRange ComputeAxisLockedBounds(DataGridCellRange source, DataGridCellAddress target)
    {
        DataGridCellRange norm = source.Normalize();
        int dr = target.Row > norm.MaxRow ? target.Row - norm.MaxRow
               : target.Row < norm.MinRow ? norm.MinRow - target.Row
               : 0;
        int dc = target.Column > norm.MaxColumn ? target.Column - norm.MaxColumn
               : target.Column < norm.MinColumn ? norm.MinColumn - target.Column
               : 0;

        if (dr == 0 && dc == 0)
        {
            return norm;
        }

        if (dr >= dc)
        {
            return new DataGridCellRange(
                Math.Min(norm.MinRow, target.Row),
                norm.MinColumn,
                Math.Max(norm.MaxRow, target.Row),
                norm.MaxColumn);
        }

        return new DataGridCellRange(
            norm.MinRow,
            Math.Min(norm.MinColumn, target.Column),
            norm.MaxRow,
            Math.Max(norm.MaxColumn, target.Column));
    }

    private static bool TryExtractDecimals(IReadOnlyList<object?> source, out decimal[] numbers)
    {
        numbers = new decimal[source.Count];
        for (int i = 0; i < source.Count; i++)
        {
            if (source[i] is decimal d)
            {
                numbers[i] = d;
            }
            else if (DataGridValueParser.TryToDecimal(source[i], out decimal converted))
            {
                numbers[i] = converted;
            }
            else
            {
                return false;
            }
        }
        return true;
    }

    private static bool TryExtractDates(IReadOnlyList<object?> source, out DateOnly[] dates)
    {
        dates = new DateOnly[source.Count];
        for (int i = 0; i < source.Count; i++)
        {
            switch (source[i])
            {
                case DateOnly d:
                    dates[i] = d;
                    break;
                case DateTime dt:
                    dates[i] = DateOnly.FromDateTime(dt);
                    break;
                case DateTimeOffset dto:
                    dates[i] = DateOnly.FromDateTime(dto.DateTime);
                    break;
                default:
                    return false;
            }
        }
        return true;
    }

    private static bool TryDateSeries(DateOnly[] days, int count, bool forward, object?[] result)
    {
        bool monthEnds = true;
        bool sameDay = true;
        for (int i = 0; i < days.Length; i++)
        {
            if (days[i].Day != DateTime.DaysInMonth(days[i].Year, days[i].Month))
            {
                monthEnds = false;
            }
            if (days[i].Day != days[0].Day)
            {
                sameDay = false;
            }
        }
        bool byMonth = monthEnds || sameDay;

        static int MonthIndex(DateOnly d) => d.Year * 12 + d.Month - 1;
        int step = byMonth ? MonthIndex(days[1]) - MonthIndex(days[0]) : days[1].DayNumber - days[0].DayNumber;
        if (step == 0)
        {
            return false;
        }

        for (int i = 2; i < days.Length; i++)
        {
            int delta = byMonth ? MonthIndex(days[i]) - MonthIndex(days[i - 1]) : days[i].DayNumber - days[i - 1].DayNumber;
            if (delta != step)
            {
                return false;
            }
        }

        DateOnly origin = forward ? days[^1] : days[0];
        int direction = forward ? 1 : -1;
        for (int i = 0; i < count; i++)
        {
            long offset = (long)direction * step * (i + 1);
            if (byMonth)
            {
                long index = MonthIndex(origin) + offset;
                int year = (int)Math.Floor(index / 12.0);
                int month = (int)(index - year * 12L) + 1;
                if (year is < 1 or > 9999)
                {
                    result[i] = null;
                    continue;
                }
                int day = monthEnds ? DateTime.DaysInMonth(year, month) : Math.Min(origin.Day, DateTime.DaysInMonth(year, month));
                result[i] = new DateOnly(year, month, day);
            }
            else
            {
                long dayNum = origin.DayNumber + offset;
                result[i] = dayNum >= DateOnly.MinValue.DayNumber && dayNum <= DateOnly.MaxValue.DayNumber
                    ? DateOnly.FromDayNumber((int)dayNum)
                    : null;
            }
        }
        return true;
    }

    private static bool TryNumberedTextSeries(IReadOnlyList<object?> source, int count, bool forward, object?[] result)
    {
        if (!SplitTrailingNumber((string)source[0]!, out string prefix, out long firstNum, out int width))
        {
            return false;
        }
        var nums = new long[source.Count];
        nums[0] = firstNum;
        for (int i = 1; i < source.Count; i++)
        {
            if (!SplitTrailingNumber((string)source[i]!, out string p, out long n, out int w) ||
                !string.Equals(p, prefix, StringComparison.Ordinal))
            {
                return false;
            }
            nums[i] = n;
            if (w < width) width = w;
        }

        long step = nums[1] - nums[0];
        if (step == 0)
        {
            return false;
        }
        for (int i = 2; i < nums.Length; i++)
        {
            if (nums[i] - nums[i - 1] != step)
            {
                return false;
            }
        }

        for (int i = 0; i < count; i++)
        {
            long nextNum = forward ? nums[^1] + step * (i + 1) : nums[0] - step * (i + 1);
            string formatted = width > 1 && nextNum >= 0
                ? nextNum.ToString("D" + width.ToString(CultureInfo.InvariantCulture), CultureInfo.InvariantCulture)
                : nextNum.ToString(CultureInfo.InvariantCulture);
            result[i] = prefix + formatted;
        }
        return true;
    }

    private static bool SplitTrailingNumber(string text, out string prefix, out long number, out int digitCount)
    {
        prefix = string.Empty;
        number = 0;
        digitCount = 0;
        int end = text.Length;
        int start = end;
        while (start > 0 && char.IsAsciiDigit(text[start - 1]))
        {
            start--;
        }
        if (start == end || start == 0)
        {
            return false;
        }
        digitCount = end - start;
        if (!long.TryParse(text.AsSpan(start, digitCount), NumberStyles.None, CultureInfo.InvariantCulture, out number))
        {
            return false;
        }
        prefix = text[..start];
        return true;
    }
}
