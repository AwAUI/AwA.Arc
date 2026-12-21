using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Net;
using System.Text;

namespace AwA.Arc.DataGrid;

/// <summary>
/// RFC-4180 CSV and Excel/Google Sheets TSV serialization &amp; parsing (including quoted multiline cells,
/// embedded commas/tabs, doubled quotes, HTML tables, and optional CSV formula neutralization).
/// Pure thread-safe functions.
/// </summary>
public static class DataGridClipboardText
{
    /// <summary>Serializes a cell matrix to TSV (quotes cells containing tabs, newlines, or quotes).</summary>
    public static string ToTsv(IReadOnlyList<IReadOnlyList<string>> matrix)
    {
        var sb = new StringBuilder();
        for (int r = 0; r < matrix.Count; r++)
        {
            if (r > 0) sb.Append('\n');
            IReadOnlyList<string> row = matrix[r];
            for (int c = 0; c < row.Count; c++)
            {
                if (c > 0) sb.Append('\t');
                string cell = row[c] ?? string.Empty;
                if (cell.AsSpan().IndexOfAny("\t\n\r\"") >= 0)
                {
                    sb.Append('"').Append(cell.Replace("\"", "\"\"", StringComparison.Ordinal)).Append('"');
                }
                else
                {
                    sb.Append(cell);
                }
            }
        }
        return sb.ToString();
    }

    /// <summary>Parses TSV text (handles quoted multiline cells, embedded tabs, and doubled quotes).</summary>
    public static List<List<string>> ParseTsv(string? text, int maxCells = int.MaxValue)
        => ParseDelimited(text, '\t', maxCells);

    /// <summary>Serializes a cell matrix to RFC-4180 CSV with CRLF line endings.</summary>
    public static string ToCsv(IReadOnlyList<IReadOnlyList<string>> matrix, bool neutralizeFormulas = false)
    {
        var sb = new StringBuilder();
        for (int r = 0; r < matrix.Count; r++)
        {
            if (r > 0) sb.Append("\r\n");
            IReadOnlyList<string> row = matrix[r];
            for (int c = 0; c < row.Count; c++)
            {
                if (c > 0) sb.Append(',');
                string cell = row[c] ?? string.Empty;
                if (neutralizeFormulas) cell = NeutralizeFormula(cell);
                sb.Append(QuoteCsv(cell));
            }
        }
        return sb.ToString();
    }

    /// <summary>Parses RFC-4180 CSV text (handles quoted multiline cells, commas, and doubled quotes).</summary>
    public static List<List<string>> ParseCsv(string? text, int maxCells = int.MaxValue)
        => ParseDelimited(text, ',', maxCells);

    /// <summary>
    /// Auto-detects HTML table, TSV, or CSV clipboard content and parses it into a cell matrix.
    /// </summary>
    public static List<List<string>> ParseSmart(string? text, int maxCells = int.MaxValue)
    {
        if (string.IsNullOrEmpty(text))
        {
            return new List<List<string>>();
        }
        if (text.IndexOf("<table", StringComparison.OrdinalIgnoreCase) >= 0)
        {
            List<List<string>>? html = ParseHtmlTable(text, maxCells);
            if (html is { Count: > 0 })
            {
                return html;
            }
        }
        if (text.Contains('\t', StringComparison.Ordinal))
        {
            return ParseTsv(text, maxCells);
        }
        if (LooksLikeCsv(text))
        {
            return ParseCsv(text, maxCells);
        }
        return ParseTsv(text, maxCells);
    }

    private static bool LooksLikeCsv(string text)
    {
        bool hasComma = false;
        bool hasQuote = false;
        for (int i = 0; i < text.Length; i++)
        {
            char ch = text[i];
            if (ch == ',') hasComma = true;
            else if (ch == '"') hasQuote = true;
            if (hasComma && hasQuote) return true;
        }
        return hasComma;
    }

    /// <summary>Prefixes cells that spreadsheets would execute as formulas (<c>=</c>, <c>+</c>, <c>-</c>, <c>@</c>, tab, CR).</summary>
    public static string NeutralizeFormula(string text)
        => text.Length > 0 && text[0] is '=' or '+' or '-' or '@' or '\t' or '\r' ? "'" + text : text;

    /// <summary>Formats a matrix as an HTML table fragment for spreadsheet clipboard interoperability.</summary>
    public static string ToHtml(IReadOnlyList<IReadOnlyList<string>> matrix)
    {
        var sb = new StringBuilder("<meta charset=\"utf-8\"><table><tbody>");
        for (int r = 0; r < matrix.Count; r++)
        {
            sb.Append("<tr>");
            IReadOnlyList<string> row = matrix[r];
            for (int c = 0; c < row.Count; c++)
            {
                string escaped = EscapeHtml(row[c] ?? string.Empty).Replace("\n", "<br>", StringComparison.Ordinal);
                sb.Append("<td>").Append(escaped).Append("</td>");
            }
            sb.Append("</tr>");
        }
        sb.Append("</tbody></table>");
        return sb.ToString();
    }

    /// <summary>Extracts a cell matrix from an HTML table fragment, or returns null when no table is present.</summary>
    public static List<List<string>>? ParseHtmlTable(string? html, int maxCells = int.MaxValue)
    {
        if (string.IsNullOrEmpty(html))
        {
            return null;
        }
        int start = html.IndexOf("<table", StringComparison.OrdinalIgnoreCase);
        if (start < 0)
        {
            return null;
        }

        maxCells = Math.Max(1, maxCells);
        var rows = new List<List<string>>();
        List<string>? row = null;
        StringBuilder? cell = null;
        int colspan = 1;
        int depth = 0;
        int cells = 0;
        int i = start;

        while (i < html.Length && cells < maxCells)
        {
            if (html[i] == '<')
            {
                if (string.CompareOrdinal(html, i, "<!--", 0, 4) == 0)
                {
                    int end = html.IndexOf("-->", i + 4, StringComparison.Ordinal);
                    i = end < 0 ? html.Length : end + 3;
                    continue;
                }
                int close = html.IndexOf('>', i + 1);
                if (close < 0) break;

                ReadOnlySpan<char> tag = html.AsSpan(i + 1, close - i - 1).Trim();
                bool closing = tag.Length > 0 && tag[0] == '/';
                if (closing) tag = tag[1..].TrimStart();

                int nameEnd = 0;
                while (nameEnd < tag.Length && (char.IsLetterOrDigit(tag[nameEnd]) || tag[nameEnd] == ':'))
                {
                    nameEnd++;
                }
                string name = tag[..nameEnd].ToString().ToLowerInvariant();
                i = close + 1;

                if (name is "style" or "script" && !closing)
                {
                    int end = html.IndexOf("</" + name, i, StringComparison.OrdinalIgnoreCase);
                    i = end < 0 ? html.Length : html.IndexOf('>', end) + 1;
                    if (i <= 0) i = html.Length;
                    continue;
                }

                switch (name)
                {
                    case "table":
                        depth += closing ? -1 : 1;
                        if (depth == 0)
                        {
                            FinishHtmlCell(row, ref cell, colspan, ref cells, maxCells);
                            if (row is not null) rows.Add(row);
                            return rows.Count > 0 ? rows : null;
                        }
                        break;
                    case "tr" when depth == 1:
                        FinishHtmlCell(row, ref cell, colspan, ref cells, maxCells);
                        if (row is not null) rows.Add(row);
                        row = closing ? null : new List<string>();
                        break;
                    case "td" or "th" when depth == 1:
                        FinishHtmlCell(row, ref cell, colspan, ref cells, maxCells);
                        if (!closing)
                        {
                            row ??= new List<string>();
                            cell = new StringBuilder();
                            colspan = ReadColspan(tag);
                        }
                        break;
                    case "br":
                        cell?.Append('\n');
                        break;
                    case "p" or "div" when closing && cell is { Length: > 0 }:
                        cell.Append('\n');
                        break;
                }
                continue;
            }

            int next = html.IndexOf('<', i);
            if (next < 0) next = html.Length;
            if (cell is not null)
            {
                AppendHtmlText(cell, html.AsSpan(i, next - i));
            }
            i = next;
        }

        FinishHtmlCell(row, ref cell, colspan, ref cells, maxCells);
        if (row is not null) rows.Add(row);
        return rows.Count > 0 ? rows : null;
    }

    internal static string RawValue(object? value) => value switch
    {
        null => string.Empty,
        string s => s,
        decimal d => d.ToString(CultureInfo.InvariantCulture),
        DateOnly day => day.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
        DateTime dt => dt.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture),
        bool flag => flag ? "TRUE" : "FALSE",
        IFormattable f => f.ToString(null, CultureInfo.InvariantCulture),
        _ => value.ToString() ?? string.Empty,
    };

    private static List<List<string>> ParseDelimited(string? text, char delimiter, int maxCells)
    {
        maxCells = Math.Max(1, maxCells);
        var rows = new List<List<string>>();
        if (string.IsNullOrEmpty(text))
        {
            return rows;
        }

        string s = text.Replace("\r\n", "\n", StringComparison.Ordinal).Replace('\r', '\n');
        if (s.EndsWith('\n'))
        {
            s = s[..^1];
        }

        var row = new List<string>();
        var cell = new StringBuilder();
        bool quoted = false;
        int cells = 0;
        int i = 0;

        while (i < s.Length && cells < maxCells)
        {
            char ch = s[i];
            if (quoted)
            {
                if (ch == '"')
                {
                    if (i + 1 < s.Length && s[i + 1] == '"')
                    {
                        cell.Append('"');
                        i += 2;
                        continue;
                    }
                    quoted = false;
                    i++;
                    continue;
                }
                cell.Append(ch);
                i++;
                continue;
            }

            if (ch == '"' && cell.Length == 0)
            {
                quoted = true;
            }
            else if (ch == delimiter)
            {
                row.Add(cell.ToString());
                cells++;
                cell.Clear();
            }
            else if (ch == '\n')
            {
                row.Add(cell.ToString());
                cells++;
                rows.Add(row);
                row = new List<string>();
                cell.Clear();
            }
            else
            {
                cell.Append(ch);
            }
            i++;
        }

        if (cells < maxCells)
        {
            row.Add(cell.ToString());
        }
        if (row.Count > 0 || rows.Count == 0)
        {
            rows.Add(row);
        }
        return rows;
    }

    private static string QuoteCsv(string text)
        => text.AsSpan().IndexOfAny(",\"\r\n") >= 0
            ? "\"" + text.Replace("\"", "\"\"", StringComparison.Ordinal) + "\""
            : text;

    private static string EscapeHtml(string text)
        => text.Replace("&", "&amp;", StringComparison.Ordinal)
               .Replace("<", "&lt;", StringComparison.Ordinal)
               .Replace(">", "&gt;", StringComparison.Ordinal)
               .Replace("\"", "&quot;", StringComparison.Ordinal);

    private static int ReadColspan(ReadOnlySpan<char> tag)
    {
        string text = tag.ToString();
        int at = text.IndexOf("colspan", StringComparison.OrdinalIgnoreCase);
        if (at < 0) return 1;
        var digits = new StringBuilder();
        for (int i = at + 7; i < text.Length; i++)
        {
            char ch = text[i];
            if (char.IsDigit(ch)) digits.Append(ch);
            else if (digits.Length > 0) break;
            else if (ch is not ('=' or '"' or '\'' or ' ')) break;
        }
        return int.TryParse(digits.ToString(), NumberStyles.None, CultureInfo.InvariantCulture, out int span)
            ? Math.Clamp(span, 1, 1000)
            : 1;
    }

    private static void AppendHtmlText(StringBuilder cell, ReadOnlySpan<char> raw)
    {
        string decoded = WebUtility.HtmlDecode(raw.ToString()).Replace('\u00A0', ' ');
        for (int i = 0; i < decoded.Length; i++)
        {
            char ch = decoded[i];
            if (ch is ' ' or '\t' or '\r' or '\n')
            {
                if (cell.Length > 0 && cell[^1] is not (' ' or '\n'))
                {
                    cell.Append(' ');
                }
                continue;
            }
            cell.Append(ch);
        }
    }

    private static void FinishHtmlCell(List<string>? row, ref StringBuilder? cell, int colspan, ref int cells, int maxCells)
    {
        if (cell is null || row is null)
        {
            cell = null;
            return;
        }
        if (cells < maxCells)
        {
            IEnumerable<string> lines = cell.ToString().Split('\n').Select(static l => l.Trim());
            row.Add(string.Join("\n", lines).Trim('\n'));
            cells++;
        }
        for (int i = 1; i < colspan && cells < maxCells; i++)
        {
            row.Add(string.Empty);
            cells++;
        }
        cell = null;
    }
}
