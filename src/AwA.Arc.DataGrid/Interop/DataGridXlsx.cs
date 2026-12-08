using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Security;
using System.Text;

namespace AwA.Arc.DataGrid;

/// <summary>Column schema for minimal OOXML <c>.xlsx</c> export.</summary>
public sealed record DataGridXlsxColumn(
    string Header,
    DataGridCellFormat Format,
    DataGridAggregate Aggregate = DataGridAggregate.None,
    double Width = 140.0);

/// <summary>Row or outlined group node for <see cref="DataGridXlsx"/> export.</summary>
public sealed class DataGridExportNode
{
    private DataGridExportNode(IReadOnlyList<object?>? values, string? label, IReadOnlyList<DataGridExportNode>? children)
    {
        Values = values;
        Label = label;
        Children = children;
    }

    public IReadOnlyList<object?>? Values { get; }

    public string? Label { get; }

    public IReadOnlyList<DataGridExportNode>? Children { get; }

    public bool IsGroup => Children is not null;

    public static DataGridExportNode Row(IReadOnlyList<object?> values) => new(values, null, null);

    public static DataGridExportNode Group(string label, IReadOnlyList<DataGridExportNode> children) => new(null, label, children);
}

/// <summary>Options controlling <see cref="DataGridXlsx"/> workbook generation.</summary>
public sealed record DataGridXlsxOptions
{
    public string SheetName { get; init; } = "Sheet1";

    public int FreezeColumns { get; init; }

    public bool Totals { get; init; } = true;

    public string TotalLabel { get; init; } = "Total";
}

/// <summary>
/// Zero-dependency ECMA-376 OOXML <c>.xlsx</c> writer using <see cref="ZipArchive"/>.
/// Supports typed numbers, currency, percent, dates, booleans, inline strings, frozen panes,
/// column widths, totals with <c>SUBTOTAL</c> formulas, and outlined group rows.
/// </summary>
public static class DataGridXlsx
{
    private const string Declaration = "<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?>\n";
    private const string MainNs = "http://schemas.openxmlformats.org/spreadsheetml/2006/main";
    private const string RelNs = "http://schemas.openxmlformats.org/officeDocument/2006/relationships";

    public static void Write(
        Stream stream,
        IReadOnlyList<DataGridXlsxColumn> columns,
        IReadOnlyList<DataGridExportNode> nodes,
        DataGridXlsxOptions? options = null)
    {
        ArgumentNullException.ThrowIfNull(stream);
        ArgumentNullException.ThrowIfNull(columns);
        ArgumentNullException.ThrowIfNull(nodes);

        options ??= new DataGridXlsxOptions();
        var styles = new Styles();
        string sheet = BuildSheet(columns, nodes, options, styles);

        using var zip = new ZipArchive(stream, ZipArchiveMode.Create, leaveOpen: true);
        Add(zip, "[Content_Types].xml", Declaration +
            "<Types xmlns=\"http://schemas.openxmlformats.org/package/2006/content-types\">" +
            "<Default Extension=\"rels\" ContentType=\"application/vnd.openxmlformats-package.relationships+xml\"/>" +
            "<Default Extension=\"xml\" ContentType=\"application/xml\"/>" +
            "<Override PartName=\"/xl/workbook.xml\" ContentType=\"application/vnd.openxmlformats-officedocument.spreadsheetml.sheet.main+xml\"/>" +
            "<Override PartName=\"/xl/worksheets/sheet1.xml\" ContentType=\"application/vnd.openxmlformats-officedocument.spreadsheetml.worksheet+xml\"/>" +
            "<Override PartName=\"/xl/styles.xml\" ContentType=\"application/vnd.openxmlformats-officedocument.spreadsheetml.styles+xml\"/>" +
            "</Types>");
        Add(zip, "_rels/.rels", Declaration +
            "<Relationships xmlns=\"http://schemas.openxmlformats.org/package/2006/relationships\">" +
            "<Relationship Id=\"rId1\" Type=\"" + RelNs + "/officeDocument\" Target=\"xl/workbook.xml\"/></Relationships>");
        Add(zip, "xl/workbook.xml", Declaration +
            "<workbook xmlns=\"" + MainNs + "\" xmlns:r=\"" + RelNs + "\"><sheets><sheet name=\"" + Xml(SheetName(options.SheetName)) +
            "\" sheetId=\"1\" r:id=\"rId1\"/></sheets></workbook>");
        Add(zip, "xl/_rels/workbook.xml.rels", Declaration +
            "<Relationships xmlns=\"http://schemas.openxmlformats.org/package/2006/relationships\">" +
            "<Relationship Id=\"rId1\" Type=\"" + RelNs + "/worksheet\" Target=\"worksheets/sheet1.xml\"/>" +
            "<Relationship Id=\"rId2\" Type=\"" + RelNs + "/styles\" Target=\"styles.xml\"/></Relationships>");
        Add(zip, "xl/worksheets/sheet1.xml", sheet);
        Add(zip, "xl/styles.xml", styles.Xml());
    }

    public static byte[] ToBytes(
        IReadOnlyList<DataGridXlsxColumn> columns,
        IReadOnlyList<DataGridExportNode> nodes,
        DataGridXlsxOptions? options = null)
    {
        using var ms = new MemoryStream();
        Write(ms, columns, nodes, options);
        return ms.ToArray();
    }

    public static string? NumberFormat(DataGridCellFormat format, DataGridAggregate aggregate = DataGridAggregate.None)
    {
        if (aggregate == DataGridAggregate.Count)
        {
            return "#,##0";
        }
        int decimals = Math.Clamp(
            format.Type == DataGridColumnType.Percent && aggregate == DataGridAggregate.Avg
                ? Math.Max(1, format.Decimals)
                : format.Decimals,
            0, 20);
        string fraction = decimals > 0 ? "." + new string('0', decimals) : string.Empty;
        string escapedSym = format.CurrencySymbol.Replace("\"", "\"\"", StringComparison.Ordinal);
        return format.Type switch
        {
            DataGridColumnType.Currency => $"\"{escapedSym}\"#,##0{fraction};-\"{escapedSym}\"#,##0{fraction}",
            DataGridColumnType.Percent => "0" + fraction + "%",
            DataGridColumnType.Number => "#,##0" + fraction,
            _ => null,
        };
    }

    private static string BuildSheet(
        IReadOnlyList<DataGridXlsxColumn> columns,
        IReadOnlyList<DataGridExportNode> nodes,
        DataGridXlsxOptions options,
        Styles styles)
    {
        var rows = new List<string>();
        int current = 1;
        int maxLevel = 0;

        var header = new StringBuilder();
        for (int c = 0; c < columns.Count; c++)
        {
            header.Append(InlineString(Ref(c, 1), columns[c].Header, styles.Get(null, bold: true)));
        }
        rows.Add(RowXml(1, header.ToString(), 0));

        void WriteNode(DataGridExportNode node, int level)
        {
            if (!node.IsGroup)
            {
                current++;
                var cells = new StringBuilder();
                for (int c = 0; c < columns.Count; c++)
                {
                    object? val = node.Values is { } vals && c < vals.Count ? vals[c] : null;
                    cells.Append(CellXml(columns[c], c, current, val, styles));
                }
                rows.Add(RowXml(current, cells.ToString(), level));
                return;
            }

            maxLevel = Math.Max(maxLevel, level + 1);
            current++;
            int headerRow = current;
            int slot = rows.Count;
            rows.Add(string.Empty);
            foreach (DataGridExportNode child in node.Children!)
            {
                WriteNode(child, level + 1);
            }
            int last = current;
            List<DataGridExportNode> leaves = Leaves(node).ToList();
            var groupCells = new StringBuilder();
            for (int c = 0; c < columns.Count; c++)
            {
                groupCells.Append(c == 0
                    ? InlineString(Ref(0, headerRow), node.Label ?? string.Empty, styles.Get(null, bold: true))
                    : SubtotalXml(columns[c], c, headerRow, headerRow + 1, last, leaves, styles));
            }
            rows[slot] = RowXml(headerRow, groupCells.ToString(), level);
        }

        for (int i = 0; i < nodes.Count; i++)
        {
            WriteNode(nodes[i], 0);
        }

        int lastData = current;
        if (options.Totals && columns.Any(static c => c.Aggregate != DataGridAggregate.None))
        {
            current++;
            List<DataGridExportNode> leaves = nodes.SelectMany(Leaves).ToList();
            var totals = new StringBuilder();
            for (int c = 0; c < columns.Count; c++)
            {
                totals.Append(c == 0 && columns[0].Aggregate == DataGridAggregate.None
                    ? InlineString(Ref(0, current), options.TotalLabel, styles.Get(null, bold: true))
                    : SubtotalXml(columns[c], c, current, 2, lastData, leaves, styles));
            }
            rows.Add(RowXml(current, totals.ToString(), 0));
        }

        var colsXml = new StringBuilder("<cols>");
        for (int c = 0; c < columns.Count; c++)
        {
            double w = Math.Max(4.0, Math.Round(columns[c].Width / 7.0, 2));
            colsXml.Append(CultureInfo.InvariantCulture, $"<col min=\"{c + 1}\" max=\"{c + 1}\" width=\"{w}\" customWidth=\"1\"/>");
        }
        colsXml.Append("</cols>");

        int freeze = Math.Clamp(options.FreezeColumns, 0, Math.Max(0, columns.Count - 1));
        string topLeft = Ref(freeze, 2);
        string pane = freeze > 0 ? "bottomRight" : "bottomLeft";
        string view = $"<pane{(freeze > 0 ? $" xSplit=\"{freeze}\"" : string.Empty)} ySplit=\"1\" topLeftCell=\"{topLeft}\" activePane=\"{pane}\" state=\"frozen\"/>" +
                      $"<selection pane=\"{pane}\" activeCell=\"{topLeft}\" sqref=\"{topLeft}\"/>";
        string dimension = $"A1:{DataGridValueFormat.ColumnLetters(Math.Max(0, columns.Count - 1))}{Math.Max(1, current)}";

        return Declaration +
               $"<worksheet xmlns=\"{MainNs}\" xmlns:r=\"{RelNs}\"><sheetPr><outlinePr summaryBelow=\"0\"/></sheetPr>" +
               $"<dimension ref=\"{dimension}\"/><sheetViews><sheetView workbookViewId=\"0\">{view}</sheetView></sheetViews>" +
               $"<sheetFormatPr defaultRowHeight=\"15\"{(maxLevel > 0 ? $" outlineLevelRow=\"{Math.Min(7, maxLevel)}\"" : string.Empty)}/>" +
               colsXml + "<sheetData>" + string.Concat(rows) + "</sheetData></worksheet>";
    }

    private static IEnumerable<DataGridExportNode> Leaves(DataGridExportNode node)
        => node.IsGroup ? node.Children!.SelectMany(Leaves) : [node];

    private static string RowXml(int index, string cells, int level)
        => $"<row r=\"{index}\"{(level > 0 ? $" outlineLevel=\"{Math.Min(7, level)}\"" : string.Empty)}>{cells}</row>";

    private static string CellXml(DataGridXlsxColumn column, int c, int row, object? value, Styles styles)
    {
        string reference = Ref(c, row);
        switch (value)
        {
            case null:
            case string { Length: 0 }:
                return string.Empty;
            case decimal number:
                decimal stored = column.Format.Type == DataGridColumnType.Percent ? number / 100m : number;
                return $"<c r=\"{reference}\" s=\"{styles.Get(NumberFormat(column.Format), false)}\"><v>{stored.ToString(CultureInfo.InvariantCulture)}</v></c>";
            case DateOnly day:
                int serial = day.DayNumber - new DateOnly(1899, 12, 30).DayNumber;
                return $"<c r=\"{reference}\" s=\"{styles.GetBuiltIn(14, false)}\"><v>{serial.ToString(CultureInfo.InvariantCulture)}</v></c>";
            case bool flag:
                return $"<c r=\"{reference}\" t=\"b\"><v>{(flag ? 1 : 0)}</v></c>";
            default:
                if (column.Format.IsNumeric && DataGridValueParser.TryToDecimal(value, out decimal dec))
                {
                    decimal storedDec = column.Format.Type == DataGridColumnType.Percent ? dec / 100m : dec;
                    return $"<c r=\"{reference}\" s=\"{styles.Get(NumberFormat(column.Format), false)}\"><v>{storedDec.ToString(CultureInfo.InvariantCulture)}</v></c>";
                }
                return InlineString(reference, DataGridClipboardText.RawValue(value), 0);
        }
    }

    private static string SubtotalXml(
        DataGridXlsxColumn column,
        int c,
        int row,
        int first,
        int last,
        IReadOnlyList<DataGridExportNode> leaves,
        Styles styles)
    {
        int function = column.Aggregate switch
        {
            DataGridAggregate.Avg => 1,
            DataGridAggregate.Count => 3,
            DataGridAggregate.Max => 4,
            DataGridAggregate.Min => 5,
            DataGridAggregate.Sum => 9,
            _ => 0,
        };
        if (function == 0 || last < first)
        {
            return string.Empty;
        }
        decimal? cached = DataGridAggregates.Compute(leaves.Select(l => l.Values is { } v && c < v.Count ? v[c] : null), column.Aggregate);
        string valueXml = cached is { } result
            ? "<v>" + (column.Format.Type == DataGridColumnType.Percent && column.Aggregate != DataGridAggregate.Count ? result / 100m : result)
                .ToString(CultureInfo.InvariantCulture) + "</v>"
            : string.Empty;
        string letters = DataGridValueFormat.ColumnLetters(c);
        int style = column.Format.Type == DataGridColumnType.Date && column.Aggregate is DataGridAggregate.Min or DataGridAggregate.Max
            ? styles.GetBuiltIn(14, true)
            : styles.Get(NumberFormat(column.Format, column.Aggregate), true);
        return $"<c r=\"{Ref(c, row)}\" s=\"{style}\"><f>SUBTOTAL({function},{letters}{first}:{letters}{last})</f>{valueXml}</c>";
    }

    private static string InlineString(string reference, string text, int style)
        => $"<c r=\"{reference}\" t=\"inlineStr\"{(style != 0 ? $" s=\"{style}\"" : string.Empty)}><is><t xml:space=\"preserve\">{Xml(text)}</t></is></c>";

    private static string Ref(int column, int row)
        => DataGridValueFormat.ColumnLetters(column) + row.ToString(CultureInfo.InvariantCulture);

    private static string SheetName(string name)
    {
        var sb = new StringBuilder();
        for (int i = 0; i < name.Length; i++)
        {
            char ch = name[i];
            sb.Append(ch is ':' or '\\' or '/' or '?' or '*' or '[' or ']' ? ' ' : ch);
        }
        string cleaned = sb.ToString().Trim();
        if (cleaned.Length > 31) cleaned = cleaned[..31].Trim();
        return cleaned.Length == 0 ? "Sheet1" : cleaned;
    }

    private static string Xml(string text)
    {
        var sb = new StringBuilder(text.Length);
        for (int i = 0; i < text.Length; i++)
        {
            char ch = text[i];
            if ((ch < 0x20 && ch is not ('\t' or '\n' or '\r')) || ch is '\uFFFE' or '\uFFFF')
            {
                continue;
            }
            sb.Append(ch);
        }
        return SecurityElement.Escape(sb.ToString()) ?? string.Empty;
    }

    private static void Add(ZipArchive zip, string name, string content)
    {
        ZipArchiveEntry entry = zip.CreateEntry(name, CompressionLevel.Optimal);
        using Stream entryStream = entry.Open();
        byte[] bytes = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false).GetBytes(content);
        entryStream.Write(bytes);
    }

    private sealed class Styles
    {
        private readonly List<string> _formats = new();
        private readonly List<(int Format, bool Bold)> _xfs = [(0, false), (0, true)];

        public int Get(string? numberFormat, bool bold)
        {
            int id = 0;
            if (numberFormat is not null)
            {
                int index = _formats.IndexOf(numberFormat);
                if (index < 0)
                {
                    _formats.Add(numberFormat);
                    index = _formats.Count - 1;
                }
                id = 164 + index;
            }
            return GetBuiltIn(id, bold);
        }

        public int GetBuiltIn(int formatId, bool bold)
        {
            int index = _xfs.IndexOf((formatId, bold));
            if (index < 0)
            {
                _xfs.Add((formatId, bold));
                index = _xfs.Count - 1;
            }
            return index;
        }

        public string Xml()
        {
            var sb = new StringBuilder(Declaration);
            sb.Append("<styleSheet xmlns=\"").Append(MainNs).Append("\">");
            if (_formats.Count > 0)
            {
                sb.Append(CultureInfo.InvariantCulture, $"<numFmts count=\"{_formats.Count}\">");
                for (int i = 0; i < _formats.Count; i++)
                {
                    sb.Append(CultureInfo.InvariantCulture, $"<numFmt numFmtId=\"{164 + i}\" formatCode=\"{DataGridXlsx.Xml(_formats[i])}\"/>");
                }
                sb.Append("</numFmts>");
            }
            sb.Append("<fonts count=\"2\"><font><sz val=\"11\"/><name val=\"Calibri\"/><family val=\"2\"/></font>" +
                      "<font><b/><sz val=\"11\"/><name val=\"Calibri\"/><family val=\"2\"/></font></fonts>" +
                      "<fills count=\"2\"><fill><patternFill patternType=\"none\"/></fill><fill><patternFill patternType=\"gray125\"/></fill></fills>" +
                      "<borders count=\"1\"><border><left/><right/><top/><bottom/><diagonal/></border></borders>" +
                      "<cellStyleXfs count=\"1\"><xf numFmtId=\"0\" fontId=\"0\" fillId=\"0\" borderId=\"0\"/></cellStyleXfs>");
            sb.Append(CultureInfo.InvariantCulture, $"<cellXfs count=\"{_xfs.Count}\">");
            for (int i = 0; i < _xfs.Count; i++)
            {
                (int format, bool bold) = _xfs[i];
                sb.Append(CultureInfo.InvariantCulture,
                    $"<xf numFmtId=\"{format}\" fontId=\"{(bold ? 1 : 0)}\" fillId=\"0\" borderId=\"0\" xfId=\"0\"{(format != 0 ? " applyNumberFormat=\"1\"" : string.Empty)}{(bold ? " applyFont=\"1\"" : string.Empty)}/>");
            }
            sb.Append("</cellXfs><cellStyles count=\"1\"><cellStyle name=\"Normal\" xfId=\"0\" builtinId=\"0\"/></cellStyles></styleSheet>");
            return sb.ToString();
        }
    }
}
