using System;
using System.Globalization;

namespace AwA.Arc.DataGrid;

/// <summary>
/// Expression parser and evaluator for column filtering.
/// Supports:
/// <list type="bullet">
/// <item>Numeric comparisons: <c>&gt;100</c>, <c>&gt;=100</c>, <c>&lt;50</c>, <c>&lt;=50</c>, <c>=12</c>, <c>!=0</c>, <c>&lt;&gt;0</c></item>
/// <item>Ranges: <c>10..20</c>, <c>10 to 20</c>, <c>10–20</c>, <c>2026-01-01..2026-03-31</c></item>
/// <item>Text expressions: <c>=foo</c> (exact), <c>!=bar</c> (not equal), <c>~contains</c> or <c>contains</c> (substring), <c>!text</c> (does not contain), <c>^prefix</c> (starts with), <c>suffix$</c> (ends with)</item>
/// <item>Emptiness checks: <c>!empty</c> (non-empty values) and <c>=empty</c> (empty values)</item>
/// </list>
/// </summary>
public static class DataGridFilterExpression
{
    private static readonly string[] s_operators = [">=", "<=", "!=", "<>", ">", "<", "="];
    private static readonly string[] s_rangeSeparators = ["..", "–", "—"];

    /// <summary>Converts a structured <see cref="DataGridFilterOperator"/> and operand(s) into expression syntax.</summary>
    public static string FromOperator(DataGridFilterOperator op, string? value, string? valueTo = null)
    {
        string v = (value ?? string.Empty).Trim();
        string v2 = (valueTo ?? string.Empty).Trim();
        return op switch
        {
            DataGridFilterOperator.IsEmpty => "=empty",
            DataGridFilterOperator.IsNotEmpty => "!empty",
            DataGridFilterOperator.Equals => v.Length > 0 ? "=" + v : string.Empty,
            DataGridFilterOperator.NotEquals => v.Length > 0 ? "!=" + v : string.Empty,
            DataGridFilterOperator.Contains => v,
            DataGridFilterOperator.NotContains => v.Length > 0 ? "!" + v : string.Empty,
            DataGridFilterOperator.StartsWith => v.Length > 0 ? "^" + v : string.Empty,
            DataGridFilterOperator.EndsWith => v.Length > 0 ? v + "$" : string.Empty,
            DataGridFilterOperator.GreaterThan => v.Length > 0 ? ">" + v : string.Empty,
            DataGridFilterOperator.GreaterThanOrEqual => v.Length > 0 ? ">=" + v : string.Empty,
            DataGridFilterOperator.LessThan => v.Length > 0 ? "<" + v : string.Empty,
            DataGridFilterOperator.LessThanOrEqual => v.Length > 0 ? "<=" + v : string.Empty,
            DataGridFilterOperator.Between => v.Length > 0 && v2.Length > 0 ? $"{v}..{v2}" : string.Empty,
            _ => v,
        };
    }

    /// <summary>Evaluates a structured <see cref="DataGridFilterOperator"/> against a raw or normalized cell value.</summary>
    public static bool EvaluateOperator(
        object? value,
        DataGridColumn column,
        DataGridFilterOperator op,
        string? operand,
        string? operandTo = null,
        CultureInfo? culture = null)
    {
        Func<object?, bool>? pred = CompileOperator(column.ColumnType, op, operand, operandTo, culture);
        if (pred is null) return true;
        object? normalized = DataGridValueParser.Normalize(value, column.ColumnType);
        return pred(normalized);
    }

    /// <summary>Compiles a structured <see cref="DataGridFilterOperator"/> into a row-value predicate.</summary>
    public static Func<object?, bool>? CompileOperator(
        DataGridColumnType columnType,
        DataGridFilterOperator op,
        string? operand,
        string? operandTo = null,
        CultureInfo? culture = null)
    {
        culture ??= CultureInfo.InvariantCulture;
        if (op == DataGridFilterOperator.IsEmpty)
        {
            return static v => DataGridSorting.IsEmpty(v);
        }
        if (op == DataGridFilterOperator.IsNotEmpty)
        {
            return static v => !DataGridSorting.IsEmpty(v);
        }

        string v = (operand ?? string.Empty).Trim();
        string v2 = (operandTo ?? string.Empty).Trim();
        if (v.Length == 0 || (op == DataGridFilterOperator.Between && v2.Length == 0))
        {
            return null;
        }

        CompareInfo compare = culture.CompareInfo;
        const CompareOptions textOpts = CompareOptions.IgnoreCase | CompareOptions.IgnoreNonSpace | CompareOptions.IgnoreWidth | CompareOptions.IgnoreKanaType;

        switch (op)
        {
            case DataGridFilterOperator.Contains:
                return val => compare.IndexOf(DataGridSorting.TextOf(val), v, textOpts) >= 0;
            case DataGridFilterOperator.NotContains:
                return val => compare.IndexOf(DataGridSorting.TextOf(val), v, textOpts) < 0;
            case DataGridFilterOperator.StartsWith:
                return val => compare.IsPrefix(DataGridSorting.TextOf(val), v, textOpts);
            case DataGridFilterOperator.EndsWith:
                return val => compare.IsSuffix(DataGridSorting.TextOf(val), v, textOpts);
        }

        string expr = FromOperator(op, v, v2);
        if (columnType is DataGridColumnType.Text or DataGridColumnType.MultilineText or DataGridColumnType.Select or DataGridColumnType.Badge or DataGridColumnType.Lookup or DataGridColumnType.Masked)
        {
            if (op is DataGridFilterOperator.GreaterThan or DataGridFilterOperator.GreaterThanOrEqual or DataGridFilterOperator.LessThan or DataGridFilterOperator.LessThanOrEqual)
            {
                return val =>
                {
                    int cmp = compare.Compare(DataGridSorting.TextOf(val), v, textOpts | CompareOptions.NumericOrdering);
                    return op switch
                    {
                        DataGridFilterOperator.GreaterThan => cmp > 0,
                        DataGridFilterOperator.GreaterThanOrEqual => cmp >= 0,
                        DataGridFilterOperator.LessThan => cmp < 0,
                        DataGridFilterOperator.LessThanOrEqual => cmp <= 0,
                        _ => false,
                    };
                };
            }
            if (op == DataGridFilterOperator.Between)
            {
                return val =>
                {
                    string txt = DataGridSorting.TextOf(val);
                    return compare.Compare(txt, v, textOpts | CompareOptions.NumericOrdering) >= 0 &&
                           compare.Compare(txt, v2, textOpts | CompareOptions.NumericOrdering) <= 0;
                };
            }
        }

        return Compile(columnType, expr, culture);
    }

    /// <summary>Evaluates a column filter expression directly against a normalized or raw cell value.</summary>
    public static bool Evaluate(object? value, DataGridColumn column, string? expression, CultureInfo? culture = null)
    {
        culture ??= CultureInfo.InvariantCulture;
        string s = (expression ?? string.Empty).Trim();
        if (s.Length == 0)
        {
            return true;
        }

        if (IsNotEmptyToken(s))
        {
            return !DataGridSorting.IsEmpty(value);
        }

        if (IsEmptyToken(s))
        {
            return DataGridSorting.IsEmpty(value);
        }

        object? normalized = DataGridValueParser.Normalize(value, column.ColumnType);

        if (column.IsNumeric)
        {
            if (TryParseNumber(s, culture, out Func<decimal, bool>? numPred))
            {
                if (numPred is null) return true;
                return normalized is decimal d && numPred(d);
            }
            return false;
        }

        if (column.ColumnType is DataGridColumnType.Date or DataGridColumnType.DateTime)
        {
            if (TryParseDate(s, culture, out Func<DateOnly, bool>? datePred))
            {
                if (datePred is null) return true;
                return normalized switch
                {
                    DateOnly day => datePred(day),
                    DateTime dt => datePred(DateOnly.FromDateTime(dt)),
                    _ => false,
                };
            }
            return false;
        }

        if (column.ColumnType == DataGridColumnType.Boolean)
        {
            if (TryParseBoolean(s, out Func<bool?, bool>? boolPred))
            {
                return boolPred is null || boolPred(normalized as bool?);
            }
            return false;
        }

        Func<string, bool>? textPred = CreateText(s, culture);
        if (textPred is null)
        {
            return true;
        }
        return textPred(DataGridSorting.TextOf(normalized));
    }

    /// <summary>Builds a compiled row-value predicate for a column and expression (null if empty/no-op).</summary>
    public static Func<object?, bool>? Compile(DataGridColumnType columnType, string? expression, CultureInfo? culture = null)
    {
        culture ??= CultureInfo.InvariantCulture;
        string s = (expression ?? string.Empty).Trim();
        if (s.Length == 0)
        {
            return null;
        }

        if (IsNotEmptyToken(s))
        {
            return static v => !DataGridSorting.IsEmpty(v);
        }

        if (IsEmptyToken(s))
        {
            return static v => DataGridSorting.IsEmpty(v);
        }

        if (columnType is DataGridColumnType.Number or DataGridColumnType.Currency or DataGridColumnType.Percent)
        {
            if (TryParseNumber(s, culture, out Func<decimal, bool>? numPred) && numPred is not null)
            {
                return v => v is decimal d && numPred(d);
            }
            return null;
        }

        if (columnType is DataGridColumnType.Date or DataGridColumnType.DateTime)
        {
            if (TryParseDate(s, culture, out Func<DateOnly, bool>? datePred) && datePred is not null)
            {
                return v => v switch
                {
                    DateOnly d => datePred(d),
                    DateTime dt => datePred(DateOnly.FromDateTime(dt)),
                    _ => false,
                };
            }
            return null;
        }

        if (columnType == DataGridColumnType.Boolean)
        {
            if (TryParseBoolean(s, out Func<bool?, bool>? boolPred) && boolPred is not null)
            {
                return v => boolPred(v as bool?);
            }
            return null;
        }

        Func<string, bool>? textPred = CreateText(s, culture);
        if (textPred is null)
        {
            return null;
        }
        return v => textPred(DataGridSorting.TextOf(v));
    }

    /// <summary>Parses a numeric expression (<c>&gt;100</c>, <c>&lt;=50</c>, <c>10..20</c>, <c>=42</c>, <c>!=0</c>).</summary>
    public static bool TryParseNumber(string? text, CultureInfo? culture, out Func<decimal, bool>? predicate)
    {
        culture ??= CultureInfo.InvariantCulture;
        predicate = null;
        string s = (text ?? string.Empty).Trim();
        if (s.Length == 0)
        {
            return true;
        }

        if (SplitRange(s, out string left, out string right))
        {
            if (!DataGridValueParser.TryParseNumber(left, culture, null, out decimal a) ||
                !DataGridValueParser.TryParseNumber(right, culture, null, out decimal b))
            {
                return false;
            }
            decimal low = Math.Min(a, b);
            decimal high = Math.Max(a, b);
            predicate = v => v >= low && v <= high;
            return true;
        }

        string op = ReadOperator(ref s);
        if (!DataGridValueParser.TryParseNumber(s, culture, null, out decimal n))
        {
            return false;
        }

        predicate = op switch
        {
            ">" => v => v > n,
            ">=" => v => v >= n,
            "<" => v => v < n,
            "<=" => v => v <= n,
            "!=" or "<>" => v => v != n,
            _ => v => v == n,
        };
        return true;
    }

    /// <summary>Parses a date expression (day, month, year, operator, or range).</summary>
    public static bool TryParseDate(string? text, CultureInfo? culture, out Func<DateOnly, bool>? predicate)
    {
        culture ??= CultureInfo.InvariantCulture;
        predicate = null;
        string s = (text ?? string.Empty).Trim();
        if (s.Length == 0)
        {
            return true;
        }

        if (SplitRange(s, out string left, out string right))
        {
            if (!TryReadSpan(left, culture, out (DateOnly First, DateOnly Last) a) ||
                !TryReadSpan(right, culture, out (DateOnly First, DateOnly Last) b))
            {
                return false;
            }
            (DateOnly first, DateOnly last) = a.First <= b.First ? (a.First, b.Last) : (b.First, a.Last);
            predicate = d => d >= first && d <= last;
            return true;
        }

        string op = ReadOperator(ref s);
        if (!TryReadSpan(s, culture, out (DateOnly First, DateOnly Last) span))
        {
            return false;
        }
        (DateOnly lo, DateOnly hi) = span;
        predicate = op switch
        {
            ">" => d => d > hi,
            ">=" => d => d >= lo,
            "<" => d => d < lo,
            "<=" => d => d <= hi,
            "!=" or "<>" => d => d < lo || d > hi,
            _ => d => d >= lo && d <= hi,
        };
        return true;
    }

    /// <summary>Parses a boolean filter expression (<c>true</c>, <c>false</c>, <c>=yes</c>, <c>!=true</c>).</summary>
    public static bool TryParseBoolean(string? text, out Func<bool?, bool>? predicate)
    {
        predicate = null;
        string s = (text ?? string.Empty).Trim();
        if (s.Length == 0)
        {
            return true;
        }

        bool negate = false;
        if (s.StartsWith("!=", StringComparison.Ordinal) || s.StartsWith("<>", StringComparison.Ordinal))
        {
            negate = true;
            s = s[2..].Trim();
        }
        else if (s[0] == '!')
        {
            negate = true;
            s = s[1..].Trim();
        }
        else if (s[0] == '=')
        {
            s = s[1..].Trim();
        }

        if (!DataGridValueParser.TryParseBoolean(s, out bool target))
        {
            return false;
        }

        predicate = negate ? (b => b.HasValue && b.Value != target) : (b => b.HasValue && b.Value == target);
        return true;
    }

    /// <summary>
    /// Creates a text predicate supporting <c>=foo</c> (equals), <c>!=bar</c> (not equal),
    /// <c>~contains</c> or <c>contains</c> (contains), <c>!text</c> (does not contain),
    /// <c>!empty</c> (non-empty), and <c>=empty</c> (empty).
    /// </summary>
    public static Func<string, bool>? CreateText(string? text, CultureInfo? culture = null)
    {
        culture ??= CultureInfo.InvariantCulture;
        string s = (text ?? string.Empty).Trim();
        if (s.Length == 0)
        {
            return null;
        }

        if (IsNotEmptyToken(s))
        {
            return static v => !string.IsNullOrEmpty(v);
        }

        if (IsEmptyToken(s))
        {
            return static v => string.IsNullOrEmpty(v);
        }

        CompareInfo compare = culture.CompareInfo;
        const CompareOptions options = CompareOptions.IgnoreCase | CompareOptions.IgnoreNonSpace | CompareOptions.IgnoreWidth | CompareOptions.IgnoreKanaType;

        if (s.StartsWith("!=", StringComparison.Ordinal) || s.StartsWith("<>", StringComparison.Ordinal))
        {
            string needle = s[2..].Trim();
            if (needle.Length == 0) return null;
            return v => compare.Compare(v, needle, options) != 0;
        }

        if (s[0] == '=')
        {
            string needle = s[1..].Trim();
            if (needle.Length == 0) return null;
            return v => compare.Compare(v, needle, options) == 0;
        }

        if (s[0] == '!')
        {
            string needle = s[1..].Trim();
            if (needle.Length == 0) return null;
            return v => compare.IndexOf(v, needle, options) < 0;
        }

        if (s[0] == '^')
        {
            string needle = s[1..].Trim();
            if (needle.Length == 0) return null;
            return v => compare.IsPrefix(v, needle, options);
        }

        if (s.Length > 1 && s[^1] == '$')
        {
            string needle = s[..^1].Trim();
            if (needle.Length == 0) return null;
            return v => compare.IsSuffix(v, needle, options);
        }

        if (s[0] == '~')
        {
            string needle = s[1..].Trim();
            if (needle.Length == 0) return null;
            return v => compare.IndexOf(v, needle, options) >= 0;
        }

        return v => compare.IndexOf(v, s, options) >= 0;
    }

    /// <summary>True when <paramref name="filter"/> actively narrows rows for <paramref name="type"/>.</summary>
    public static bool IsActive(DataGridColumnType type, DataGridFilter? filter, CultureInfo? culture = null)
    {
        if (filter is null)
        {
            return false;
        }
        if (filter.Values is not null)
        {
            return true;
        }
        return Compile(type, filter.Expression, culture) is not null;
    }

    /// <summary>True when an expression cannot be parsed for a typed column.</summary>
    public static bool IsInvalid(DataGridColumnType type, string? expression, CultureInfo? culture = null)
    {
        string s = (expression ?? string.Empty).Trim();
        if (s.Length == 0 || IsNotEmptyToken(s) || IsEmptyToken(s))
        {
            return false;
        }
        return type switch
        {
            DataGridColumnType.Number or DataGridColumnType.Currency or DataGridColumnType.Percent =>
                !TryParseNumber(s, culture, out _),
            DataGridColumnType.Date or DataGridColumnType.DateTime =>
                !TryParseDate(s, culture, out _),
            DataGridColumnType.Boolean =>
                !TryParseBoolean(s, out _),
            _ => false,
        };
    }

    private static bool IsNotEmptyToken(string s)
        => string.Equals(s, "!empty", StringComparison.OrdinalIgnoreCase);

    private static bool IsEmptyToken(string s)
        => string.Equals(s, "=empty", StringComparison.OrdinalIgnoreCase);

    private static string ReadOperator(ref string s)
    {
        for (int i = 0; i < s_operators.Length; i++)
        {
            string op = s_operators[i];
            if (s.StartsWith(op, StringComparison.Ordinal))
            {
                s = s[op.Length..].Trim();
                return op;
            }
        }
        return string.Empty;
    }

    private static bool SplitRange(string s, out string left, out string right)
    {
        left = string.Empty;
        right = string.Empty;
        for (int i = 0; i < s_rangeSeparators.Length; i++)
        {
            string separator = s_rangeSeparators[i];
            int at = s.IndexOf(separator, 1, StringComparison.Ordinal);
            if (at > 0)
            {
                left = s[..at].Trim();
                right = s[(at + separator.Length)..].Trim();
                return left.Length > 0 && right.Length > 0;
            }
        }
        int to = s.IndexOf(" to ", StringComparison.OrdinalIgnoreCase);
        if (to > 0)
        {
            left = s[..to].Trim();
            right = s[(to + 4)..].Trim();
            return left.Length > 0 && right.Length > 0;
        }
        return false;
    }

    private static bool TryReadSpan(string text, CultureInfo culture, out (DateOnly First, DateOnly Last) span)
    {
        span = default;
        string s = text.Trim();
        if (s.Length == 4 && int.TryParse(s, NumberStyles.None, CultureInfo.InvariantCulture, out int year) && year >= 1)
        {
            span = (new DateOnly(year, 1, 1), new DateOnly(year, 12, 31));
            return true;
        }
        int cut = s.IndexOfAny(['-', '/']);
        if (cut == 4 && s.IndexOfAny(['-', '/'], cut + 1) < 0 &&
            int.TryParse(s.AsSpan(0, 4), NumberStyles.None, CultureInfo.InvariantCulture, out year) &&
            int.TryParse(s.AsSpan(5), NumberStyles.None, CultureInfo.InvariantCulture, out int month) &&
            year >= 1 && month is >= 1 and <= 12 && s.Length - 5 is 1 or 2)
        {
            span = (new DateOnly(year, month, 1), new DateOnly(year, month, DateTime.DaysInMonth(year, month)));
            return true;
        }
        if (DataGridValueParser.TryParseDate(s, culture, out DateOnly day))
        {
            span = (day, day);
            return true;
        }
        return false;
    }
}
