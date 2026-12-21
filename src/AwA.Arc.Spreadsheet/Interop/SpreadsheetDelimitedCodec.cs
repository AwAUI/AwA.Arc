using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace AwA.Arc.Spreadsheet;

/// <summary>RFC-4180 compliant zero-dependency CSV and TSV import/export codec.</summary>
public static class SpreadsheetDelimitedCodec
{
    public static string ExportCsv(SpreadsheetSheet sheet, bool includeFormulas = false, CultureInfo? culture = null)
        => Export(sheet, ',', includeFormulas, culture);

    public static string ExportTsv(SpreadsheetSheet sheet, bool includeFormulas = false, CultureInfo? culture = null)
        => Export(sheet, '\t', includeFormulas, culture);

    public static string Export(SpreadsheetSheet sheet, char delimiter, bool includeFormulas = false, CultureInfo? culture = null)
    {
        ArgumentNullException.ThrowIfNull(sheet);
        SpreadsheetRange? used = sheet.GetUsedRange();
        if (!used.HasValue) return string.Empty;

        SpreadsheetRange norm = used.Value;
        var rows = new string[norm.MaxRow + 1][];
        for (int r = 0; r <= norm.MaxRow; r++)
        {
            var row = new string[norm.MaxColumn + 1];
            for (int c = 0; c <= norm.MaxColumn; c++)
            {
                SpreadsheetCell? cell = sheet.GetCell(r, c);
                if (cell is null)
                {
                    row[c] = string.Empty;
                }
                else if (includeFormulas && cell.HasFormula)
                {
                    row[c] = cell.RawInput;
                }
                else
                {
                    row[c] = cell.Value.AsRawText(culture);
                }
            }
            rows[r] = row;
        }
        return FormatMatrix(rows, delimiter);
    }

    public static void ImportCsv(SpreadsheetWorkbook workbook, SpreadsheetSheet sheet, string csv, bool clearExisting = false)
        => Import(workbook, sheet, csv, ',', clearExisting);

    public static void ImportTsv(SpreadsheetWorkbook workbook, SpreadsheetSheet sheet, string tsv, bool clearExisting = false)
        => Import(workbook, sheet, tsv, '\t', clearExisting);

    public static void Import(SpreadsheetWorkbook workbook, SpreadsheetSheet sheet, string content, char delimiter, bool clearExisting = false)
    {
        ArgumentNullException.ThrowIfNull(workbook);
        ArgumentNullException.ThrowIfNull(sheet);
        if (clearExisting)
        {
            SpreadsheetRange? used = sheet.GetUsedRange();
            if (used.HasValue) workbook.ClearRange(sheet, used.Value, recordHistory: false);
        }
        if (string.IsNullOrEmpty(content)) return;
        workbook.PasteDelimitedText(sheet, new SpreadsheetAddress(0, 0), content, delimiter, recordHistory: false);
    }

    public static string FormatMatrix(IReadOnlyList<string[]> rows, char delimiter)
    {
        var sb = new StringBuilder();
        for (int r = 0; r < rows.Count; r++)
        {
            if (r > 0) sb.Append('\n');
            string[] row = rows[r];
            for (int c = 0; c < row.Length; c++)
            {
                if (c > 0) sb.Append(delimiter);
                AppendField(sb, row[c] ?? string.Empty, delimiter);
            }
        }
        return sb.ToString();
    }

    private static void AppendField(StringBuilder sb, string value, char delimiter)
    {
        bool needsQuote = false;
        for (int i = 0; i < value.Length; i++)
        {
            char ch = value[i];
            if (ch == delimiter || ch is '"' or '\n' or '\r')
            {
                needsQuote = true;
                break;
            }
        }
        if (!needsQuote)
        {
            sb.Append(value);
            return;
        }
        sb.Append('"');
        for (int i = 0; i < value.Length; i++)
        {
            char ch = value[i];
            if (ch == '"') sb.Append("\"\"");
            else sb.Append(ch);
        }
        sb.Append('"');
    }

    public static List<string[]> ParseMatrix(string content, char delimiter)
    {
        var rows = new List<string[]>();
        if (string.IsNullOrEmpty(content)) return rows;

        var currentRow = new List<string>();
        var field = new StringBuilder();
        bool inQuotes = false;
        int i = 0;
        int len = content.Length;

        while (i < len)
        {
            char ch = content[i];
            if (inQuotes)
            {
                if (ch == '"')
                {
                    if (i + 1 < len && content[i + 1] == '"')
                    {
                        field.Append('"');
                        i += 2;
                    }
                    else
                    {
                        inQuotes = false;
                        i++;
                    }
                }
                else
                {
                    field.Append(ch);
                    i++;
                }
            }
            else
            {
                if (ch == '"' && field.Length == 0)
                {
                    inQuotes = true;
                    i++;
                }
                else if (ch == delimiter)
                {
                    currentRow.Add(field.ToString());
                    field.Clear();
                    i++;
                }
                else if (ch == '\r')
                {
                    currentRow.Add(field.ToString());
                    field.Clear();
                    rows.Add(currentRow.ToArray());
                    currentRow.Clear();
                    i++;
                    if (i < len && content[i] == '\n') i++;
                }
                else if (ch == '\n')
                {
                    currentRow.Add(field.ToString());
                    field.Clear();
                    rows.Add(currentRow.ToArray());
                    currentRow.Clear();
                    i++;
                }
                else
                {
                    field.Append(ch);
                    i++;
                }
            }
        }

        if (field.Length > 0 || currentRow.Count > 0)
        {
            currentRow.Add(field.ToString());
            rows.Add(currentRow.ToArray());
        }

        return rows;
    }
}
