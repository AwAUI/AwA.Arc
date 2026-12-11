using System;
using System.Collections.Generic;
using AwAUI;

namespace AwA.Arc.Special.Ai;

/// <summary>Syntax role for a token span inside <see cref="AskYourData"/> SQL queries.</summary>
internal enum AskYourDataSqlTokenKind : byte
{
    Plain,
    Keyword,
    Function,
    String,
    Number,
    Comment,
    Operator,
    Punctuation,
}

/// <summary>One syntax-highlighted character span relative to a SQL line.</summary>
internal readonly record struct AskYourDataSqlSpan(int Start, int Length, AskYourDataSqlTokenKind Kind);

/// <summary>
/// NativeAOT-safe, zero-reflection, synchronous SQL syntax tokenizer for <see cref="AskYourData"/>
/// using Arc's Light &amp; Dark OKLCH syntax palette.
/// </summary>
internal static class AskYourDataSqlHighlighter
{
    private static readonly HashSet<string> s_keywords = new(StringComparer.OrdinalIgnoreCase)
    {
        "SELECT", "FROM", "WHERE", "GROUP", "BY", "ORDER", "ASC", "DESC", "LIMIT", "OFFSET",
        "AS", "AND", "OR", "NOT", "IN", "IS", "NULL", "TRUE", "FALSE", "BETWEEN", "LIKE", "ILIKE",
        "JOIN", "INNER", "LEFT", "RIGHT", "FULL", "OUTER", "CROSS", "ON", "USING",
        "HAVING", "DISTINCT", "ALL", "UNION", "INTERSECT", "EXCEPT", "WITH", "RECURSIVE",
        "CASE", "WHEN", "THEN", "ELSE", "END", "CAST", "INTERVAL", "FILTER", "OVER", "PARTITION",
        "WINDOW", "ROWS", "RANGE", "UNBOUNDED", "PRECEDING", "FOLLOWING", "CURRENT", "ROW",
        "EXISTS", "ANY", "SOME", "FETCH", "FIRST", "NEXT", "ONLY", "TOP", "INTO", "VALUES",
        "SET", "CREATE", "TABLE", "VIEW", "INDEX", "INSERT", "UPDATE", "DELETE", "DROP", "ALTER",
    };

    private static readonly HashSet<string> s_functions = new(StringComparer.OrdinalIgnoreCase)
    {
        "COUNT", "SUM", "AVG", "MIN", "MAX", "ROUND", "FLOOR", "CEIL", "CEILING", "ABS",
        "COALESCE", "NULLIF", "GREATEST", "LEAST", "CONCAT", "LOWER", "UPPER", "TRIM", "LENGTH",
        "SUBSTRING", "REPLACE", "SPLIT_PART", "REGEXP_REPLACE",
        "DATE_TRUNC", "DATE_PART", "EXTRACT", "NOW", "CURRENT_DATE", "CURRENT_TIMESTAMP",
        "AGE", "TO_CHAR", "TO_DATE", "TO_TIMESTAMP",
        "ROW_NUMBER", "RANK", "DENSE_RANK", "LAG", "LEAD", "FIRST_VALUE", "LAST_VALUE",
        "PERCENTILE_CONT", "PERCENTILE_DISC", "ARRAY_AGG", "STRING_AGG", "JSON_AGG", "JSONB_BUILD_OBJECT",
    };

    /// <summary>Tokenizes a single line of SQL into non-overlapping syntax spans.</summary>
    public static AskYourDataSqlSpan[] TokenizeLine(ReadOnlySpan<char> line)
    {
        if (line.IsEmpty) return [];
        var spans = new List<AskYourDataSqlSpan>(16);
        int i = 0;
        int n = line.Length;

        while (i < n)
        {
            char c = line[i];

            // Whitespace
            if (char.IsWhiteSpace(c))
            {
                i++;
                continue;
            }

            // Single-line comment --
            if (c == '-' && i + 1 < n && line[i + 1] == '-')
            {
                spans.Add(new AskYourDataSqlSpan(i, n - i, AskYourDataSqlTokenKind.Comment));
                break;
            }

            // Block comment /* ... */
            if (c == '/' && i + 1 < n && line[i + 1] == '*')
            {
                int start = i;
                i += 2;
                while (i + 1 < n && !(line[i] == '*' && line[i + 1] == '/')) i++;
                i = i + 1 < n ? i + 2 : n;
                spans.Add(new AskYourDataSqlSpan(start, i - start, AskYourDataSqlTokenKind.Comment));
                continue;
            }

            // String literal '...' or "..."
            if (c is '\'' or '"')
            {
                int start = i;
                char quote = c;
                i++;
                while (i < n)
                {
                    if (line[i] == quote)
                    {
                        i++;
                        if (i < n && line[i] == quote)
                        {
                            i++;
                            continue;
                        }
                        break;
                    }
                    i++;
                }
                spans.Add(new AskYourDataSqlSpan(start, i - start, AskYourDataSqlTokenKind.String));
                continue;
            }

            // Numeric literal
            if (char.IsDigit(c))
            {
                int start = i;
                i++;
                while (i < n && (char.IsDigit(line[i]) || line[i] == '.')) i++;
                spans.Add(new AskYourDataSqlSpan(start, i - start, AskYourDataSqlTokenKind.Number));
                continue;
            }

            // Identifier / keyword / function
            if (char.IsLetter(c) || c == '_')
            {
                int start = i;
                i++;
                while (i < n && (char.IsLetterOrDigit(line[i]) || line[i] == '_')) i++;
                string word = line[start..i].ToString();

                // Peek ahead for '(' to detect function call
                int peek = i;
                while (peek < n && line[peek] == ' ') peek++;
                bool followedByParen = peek < n && line[peek] == '(';

                if (s_functions.Contains(word) || (followedByParen && !s_keywords.Contains(word)))
                {
                    spans.Add(new AskYourDataSqlSpan(start, i - start, AskYourDataSqlTokenKind.Function));
                }
                else if (s_keywords.Contains(word))
                {
                    spans.Add(new AskYourDataSqlSpan(start, i - start, AskYourDataSqlTokenKind.Keyword));
                }
                continue;
            }

            // Operators
            if (c is '=' or '<' or '>' or '!' or '+' or '-' or '*' or '/' or '%' or '|' or '&' or ':')
            {
                int start = i;
                i++;
                if (i < n && line[i] is '=' or '>' or '|' or ':') i++;
                spans.Add(new AskYourDataSqlSpan(start, i - start, AskYourDataSqlTokenKind.Operator));
                continue;
            }

            // Punctuation
            if (c is '(' or ')' or ',' or ';' or '.' or '[' or ']')
            {
                spans.Add(new AskYourDataSqlSpan(i, 1, AskYourDataSqlTokenKind.Punctuation));
                i++;
                continue;
            }

            i++;
        }

        return spans.Count == 0 ? [] : spans.ToArray();
    }

    public static Color ColorFor(AskYourDataSqlTokenKind kind, in AskYourDataToken.SqlPalette palette) => kind switch
    {
        AskYourDataSqlTokenKind.Keyword => palette.Keyword,
        AskYourDataSqlTokenKind.Function => palette.Function,
        AskYourDataSqlTokenKind.String => palette.String,
        AskYourDataSqlTokenKind.Number => palette.Number,
        AskYourDataSqlTokenKind.Comment => palette.Comment,
        AskYourDataSqlTokenKind.Operator => palette.Operator,
        AskYourDataSqlTokenKind.Punctuation => palette.Punctuation,
        _ => palette.Plain,
    };
}
