using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text;
using System.Xml;

namespace AwA.Arc.Spreadsheet;

/// <summary>
/// Zero-dependency ECMA-376 OOXML (<c>.xlsx</c>) exporter and importer using
/// <see cref="ZipArchive"/>, <see cref="XmlWriter"/>, and <see cref="XmlReader"/>.
/// Fully Native AOT and trimming compatible. Preserves sheet names, typed values, formulas,
/// cached values, merged cells, freeze panes, column widths, row heights, and basic styles.
/// </summary>
public static class SpreadsheetXlsx
{
    private const string MainNs = "http://schemas.openxmlformats.org/spreadsheetml/2006/main";
    private const string RelNs = "http://schemas.openxmlformats.org/officeDocument/2006/relationships";
    private const string PkgRelNs = "http://schemas.openxmlformats.org/package/2006/relationships";
    private const string ContentTypesNs = "http://schemas.openxmlformats.org/package/2006/content-types";
    private const double PixelsPerCharWidth = 7.0;
    private const double PointsPerPixel = 0.75;

    private static readonly UTF8Encoding s_utf8NoBom = new(encoderShouldEmitUTF8Identifier: false);

    private static readonly XmlWriterSettings s_writerSettings = new()
    {
        Encoding = s_utf8NoBom,
        Indent = false,
        OmitXmlDeclaration = false,
        CheckCharacters = false,
    };

    private static readonly XmlReaderSettings s_readerSettings = new()
    {
        DtdProcessing = DtdProcessing.Prohibit,
        XmlResolver = null,
        IgnoreComments = true,
        IgnoreProcessingInstructions = true,
        IgnoreWhitespace = false,
    };

    // ---- Export ----

    public static byte[] ToBytes(SpreadsheetWorkbook workbook)
    {
        ArgumentNullException.ThrowIfNull(workbook);
        using var ms = new MemoryStream();
        Write(ms, workbook);
        return ms.ToArray();
    }

    public static void Write(Stream stream, SpreadsheetWorkbook workbook)
    {
        ArgumentNullException.ThrowIfNull(stream);
        ArgumentNullException.ThrowIfNull(workbook);

        var sharedStrings = new SharedStringWriter();
        var styles = new StyleWriter();

        int sheetCount = Math.Max(1, workbook.Sheets.Count);
        var sheetNames = new string[sheetCount];
        var usedNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        for (int i = 0; i < workbook.Sheets.Count; i++)
        {
            string baseName = SpreadsheetSheet.SanitizeName(workbook.Sheets[i].Name, $"Sheet{i + 1}");
            string unique = baseName;
            int suffix = 2;
            while (!usedNames.Add(unique))
            {
                string tail = $" ({suffix++})";
                int maxBase = SpreadsheetLimits.MaxSheetNameLength - tail.Length;
                unique = (baseName.Length > maxBase ? baseName[..maxBase].Trim() : baseName) + tail;
            }
            sheetNames[i] = unique;
        }
        if (workbook.Sheets.Count == 0)
        {
            sheetNames[0] = "Sheet1";
        }

        // Build worksheet XML strings first so sharedStrings & styles tables are finalized before writing them.
        var sheetXmls = new byte[sheetCount][];
        for (int i = 0; i < sheetCount; i++)
        {
            SpreadsheetSheet sheet = workbook.Sheets.Count > 0 ? workbook.Sheets[i] : new SpreadsheetSheet("sh-1", "Sheet1");
            sheetXmls[i] = WriteSheetXml(sheet, sharedStrings, styles);
        }

        using var zip = new ZipArchive(stream, ZipArchiveMode.Create, leaveOpen: true);
        WriteEntry(zip, "[Content_Types].xml", WriteContentTypes(sheetCount));
        WriteEntry(zip, "_rels/.rels", WriteRootRels());
        WriteEntry(zip, "xl/workbook.xml", WriteWorkbookXml(sheetNames, workbook.ActiveSheetIndex));
        WriteEntry(zip, "xl/_rels/workbook.xml.rels", WriteWorkbookRels(sheetCount));
        WriteEntry(zip, "xl/styles.xml", styles.ToXmlBytes());
        WriteEntry(zip, "xl/sharedStrings.xml", sharedStrings.ToXmlBytes());
        for (int i = 0; i < sheetCount; i++)
        {
            WriteEntry(zip, $"xl/worksheets/sheet{i + 1}.xml", sheetXmls[i]);
        }
    }

    private static byte[] WriteContentTypes(int sheetCount) => BuildXml(w =>
    {
        w.WriteStartElement("Types", ContentTypesNs);
        w.WriteStartElement("Default");
        w.WriteAttributeString("Extension", "rels");
        w.WriteAttributeString("ContentType", "application/vnd.openxmlformats-package.relationships+xml");
        w.WriteEndElement();
        w.WriteStartElement("Default");
        w.WriteAttributeString("Extension", "xml");
        w.WriteAttributeString("ContentType", "application/xml");
        w.WriteEndElement();

        WriteOverride(w, "/xl/workbook.xml", "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet.main+xml");
        WriteOverride(w, "/xl/styles.xml", "application/vnd.openxmlformats-officedocument.spreadsheetml.styles+xml");
        WriteOverride(w, "/xl/sharedStrings.xml", "application/vnd.openxmlformats-officedocument.spreadsheetml.sharedStrings+xml");
        for (int i = 0; i < sheetCount; i++)
        {
            WriteOverride(w, $"/xl/worksheets/sheet{i + 1}.xml", "application/vnd.openxmlformats-officedocument.spreadsheetml.worksheet+xml");
        }
        w.WriteEndElement();
    });

    private static void WriteOverride(XmlWriter w, string partName, string contentType)
    {
        w.WriteStartElement("Override");
        w.WriteAttributeString("PartName", partName);
        w.WriteAttributeString("ContentType", contentType);
        w.WriteEndElement();
    }

    private static byte[] WriteRootRels() => BuildXml(w =>
    {
        w.WriteStartElement("Relationships", PkgRelNs);
        w.WriteStartElement("Relationship");
        w.WriteAttributeString("Id", "rId1");
        w.WriteAttributeString("Type", RelNs + "/officeDocument");
        w.WriteAttributeString("Target", "xl/workbook.xml");
        w.WriteEndElement();
        w.WriteEndElement();
    });

    private static byte[] WriteWorkbookXml(string[] sheetNames, int activeSheetIndex) => BuildXml(w =>
    {
        w.WriteStartElement("workbook", MainNs);
        w.WriteAttributeString("xmlns", "r", null, RelNs);

        if (activeSheetIndex > 0 && activeSheetIndex < sheetNames.Length)
        {
            w.WriteStartElement("bookViews");
            w.WriteStartElement("workbookView");
            w.WriteAttributeString("activeTab", activeSheetIndex.ToString(CultureInfo.InvariantCulture));
            w.WriteEndElement();
            w.WriteEndElement();
        }

        w.WriteStartElement("sheets");
        for (int i = 0; i < sheetNames.Length; i++)
        {
            w.WriteStartElement("sheet");
            w.WriteAttributeString("name", SanitizeXmlText(sheetNames[i]));
            w.WriteAttributeString("sheetId", (i + 1).ToString(CultureInfo.InvariantCulture));
            w.WriteAttributeString("r", "id", RelNs, $"rId{i + 1}");
            w.WriteEndElement();
        }
        w.WriteEndElement();
        w.WriteEndElement();
    });

    private static byte[] WriteWorkbookRels(int sheetCount) => BuildXml(w =>
    {
        w.WriteStartElement("Relationships", PkgRelNs);
        for (int i = 0; i < sheetCount; i++)
        {
            w.WriteStartElement("Relationship");
            w.WriteAttributeString("Id", $"rId{i + 1}");
            w.WriteAttributeString("Type", RelNs + "/worksheet");
            w.WriteAttributeString("Target", $"worksheets/sheet{i + 1}.xml");
            w.WriteEndElement();
        }
        w.WriteStartElement("Relationship");
        w.WriteAttributeString("Id", $"rId{sheetCount + 1}");
        w.WriteAttributeString("Type", RelNs + "/styles");
        w.WriteAttributeString("Target", "styles.xml");
        w.WriteEndElement();
        w.WriteStartElement("Relationship");
        w.WriteAttributeString("Id", $"rId{sheetCount + 2}");
        w.WriteAttributeString("Type", RelNs + "/sharedStrings");
        w.WriteAttributeString("Target", "sharedStrings.xml");
        w.WriteEndElement();
        w.WriteEndElement();
    });

    private static byte[] WriteSheetXml(SpreadsheetSheet sheet, SharedStringWriter sharedStrings, StyleWriter styles) => BuildXml(w =>
    {
        w.WriteStartElement("worksheet", MainNs);
        w.WriteAttributeString("xmlns", "r", null, RelNs);

        SpreadsheetRange? used = sheet.GetUsedRange();
        if (used.HasValue)
        {
            w.WriteStartElement("dimension");
            w.WriteAttributeString("ref", used.Value.ToA1());
            w.WriteEndElement();
        }

        // Freeze panes & sheetView
        w.WriteStartElement("sheetViews");
        w.WriteStartElement("sheetView");
        w.WriteAttributeString("workbookViewId", "0");
        if (!sheet.GridLinesVisible)
        {
            w.WriteAttributeString("showGridLines", "0");
        }
        if (sheet.FrozenRows > 0 || sheet.FrozenColumns > 0)
        {
            string topLeft = new SpreadsheetAddress(sheet.FrozenRows, sheet.FrozenColumns).ToA1();
            string activePane = sheet.FrozenRows > 0 && sheet.FrozenColumns > 0
                ? "bottomRight"
                : (sheet.FrozenRows > 0 ? "bottomLeft" : "topRight");
            w.WriteStartElement("pane");
            if (sheet.FrozenColumns > 0)
            {
                w.WriteAttributeString("xSplit", sheet.FrozenColumns.ToString(CultureInfo.InvariantCulture));
            }
            if (sheet.FrozenRows > 0)
            {
                w.WriteAttributeString("ySplit", sheet.FrozenRows.ToString(CultureInfo.InvariantCulture));
            }
            w.WriteAttributeString("topLeftCell", topLeft);
            w.WriteAttributeString("activePane", activePane);
            w.WriteAttributeString("state", "frozen");
            w.WriteEndElement();

            w.WriteStartElement("selection");
            w.WriteAttributeString("pane", activePane);
            w.WriteAttributeString("activeCell", topLeft);
            w.WriteAttributeString("sqref", topLeft);
            w.WriteEndElement();
        }
        w.WriteEndElement(); // sheetView
        w.WriteEndElement(); // sheetViews

        // sheetFormatPr
        w.WriteStartElement("sheetFormatPr");
        w.WriteAttributeString("defaultRowHeight", (sheet.DefaultRowHeight * PointsPerPixel).ToString("0.##", CultureInfo.InvariantCulture));
        w.WriteAttributeString("defaultColWidth", (sheet.DefaultColumnWidth / PixelsPerCharWidth).ToString("0.##", CultureInfo.InvariantCulture));
        w.WriteEndElement();

        // Column widths
        if (sheet.ColumnWidths.Count > 0)
        {
            w.WriteStartElement("cols");
            foreach (KeyValuePair<int, double> kv in sheet.ColumnWidths.OrderBy(static p => p.Key))
            {
                int col1 = kv.Key + 1;
                double widthChars = Math.Max(2.0, kv.Value / PixelsPerCharWidth);
                w.WriteStartElement("col");
                w.WriteAttributeString("min", col1.ToString(CultureInfo.InvariantCulture));
                w.WriteAttributeString("max", col1.ToString(CultureInfo.InvariantCulture));
                w.WriteAttributeString("width", widthChars.ToString("0.##", CultureInfo.InvariantCulture));
                w.WriteAttributeString("customWidth", "1");
                w.WriteEndElement();
            }
            w.WriteEndElement();
        }

        // Rows & cells grouped and sorted
        var rowsMap = new SortedDictionary<int, List<(int Col, SpreadsheetCell Cell)>>();
        foreach (KeyValuePair<SpreadsheetAddress, SpreadsheetCell> pair in sheet.EnumerateCells())
        {
            if (pair.Value.IsEmpty) continue;
            if (!rowsMap.TryGetValue(pair.Key.Row, out List<(int, SpreadsheetCell)>? list))
            {
                list = new List<(int, SpreadsheetCell)>();
                rowsMap[pair.Key.Row] = list;
            }
            list.Add((pair.Key.Column, pair.Value));
        }
        foreach (int customRow in sheet.RowHeights.Keys)
        {
            if (!rowsMap.ContainsKey(customRow))
            {
                rowsMap[customRow] = new List<(int, SpreadsheetCell)>();
            }
        }

        w.WriteStartElement("sheetData");
        foreach (KeyValuePair<int, List<(int Col, SpreadsheetCell Cell)>> rowKv in rowsMap)
        {
            int r = rowKv.Key;
            w.WriteStartElement("row");
            w.WriteAttributeString("r", (r + 1).ToString(CultureInfo.InvariantCulture));
            if (sheet.RowHeights.TryGetValue(r, out double rowPx))
            {
                w.WriteAttributeString("ht", (rowPx * PointsPerPixel).ToString("0.##", CultureInfo.InvariantCulture));
                w.WriteAttributeString("customHeight", "1");
            }

            List<(int Col, SpreadsheetCell Cell)> cells = rowKv.Value;
            cells.Sort(static (a, b) => a.Col.CompareTo(b.Col));
            for (int i = 0; i < cells.Count; i++)
            {
                (int c, SpreadsheetCell cell) = cells[i];
                WriteCell(w, new SpreadsheetAddress(r, c), cell, sharedStrings, styles);
            }
            w.WriteEndElement(); // row
        }
        w.WriteEndElement(); // sheetData

        // Merged cells
        if (sheet.MergedRanges.Count > 0)
        {
            w.WriteStartElement("mergeCells");
            w.WriteAttributeString("count", sheet.MergedRanges.Count.ToString(CultureInfo.InvariantCulture));
            for (int i = 0; i < sheet.MergedRanges.Count; i++)
            {
                w.WriteStartElement("mergeCell");
                w.WriteAttributeString("ref", sheet.MergedRanges[i].ToA1());
                w.WriteEndElement();
            }
            w.WriteEndElement();
        }

        w.WriteEndElement(); // worksheet
    });

    private static void WriteCell(
        XmlWriter w,
        SpreadsheetAddress addr,
        SpreadsheetCell cell,
        SharedStringWriter sharedStrings,
        StyleWriter styles)
    {
        bool isDate = cell.Value.Kind == SpreadsheetValueKind.Date;
        int styleIdx = styles.GetStyleIndex(cell.Style, isDate);

        w.WriteStartElement("c");
        w.WriteAttributeString("r", addr.ToA1());
        if (styleIdx > 0)
        {
            w.WriteAttributeString("s", styleIdx.ToString(CultureInfo.InvariantCulture));
        }

        if (cell.HasFormula)
        {
            string formulaBody = SanitizeXmlText(cell.RawInput[1..]);
            switch (cell.Value.Kind)
            {
                case SpreadsheetValueKind.Text:
                    w.WriteAttributeString("t", "str");
                    w.WriteElementString("f", formulaBody);
                    w.WriteElementString("v", SanitizeXmlText(cell.Value.Text ?? string.Empty));
                    break;
                case SpreadsheetValueKind.Boolean:
                    w.WriteAttributeString("t", "b");
                    w.WriteElementString("f", formulaBody);
                    w.WriteElementString("v", cell.Value.Bool ? "1" : "0");
                    break;
                case SpreadsheetValueKind.Error:
                    w.WriteAttributeString("t", "e");
                    w.WriteElementString("f", formulaBody);
                    w.WriteElementString("v", SanitizeXmlText(cell.Value.Error.Code));
                    break;
                case SpreadsheetValueKind.Number:
                case SpreadsheetValueKind.Date:
                    w.WriteElementString("f", formulaBody);
                    w.WriteElementString("v", cell.Value.Number.ToString("G17", CultureInfo.InvariantCulture));
                    break;
                default:
                    w.WriteElementString("f", formulaBody);
                    break;
            }
        }
        else
        {
            switch (cell.Value.Kind)
            {
                case SpreadsheetValueKind.Number:
                case SpreadsheetValueKind.Date:
                    w.WriteElementString("v", cell.Value.Number.ToString("G17", CultureInfo.InvariantCulture));
                    break;
                case SpreadsheetValueKind.Boolean:
                    w.WriteAttributeString("t", "b");
                    w.WriteElementString("v", cell.Value.Bool ? "1" : "0");
                    break;
                case SpreadsheetValueKind.Error:
                    w.WriteAttributeString("t", "e");
                    w.WriteElementString("v", SanitizeXmlText(cell.Value.Error.Code));
                    break;
                case SpreadsheetValueKind.Text:
                    int sstIdx = sharedStrings.Add(cell.Value.Text ?? string.Empty);
                    w.WriteAttributeString("t", "s");
                    w.WriteElementString("v", sstIdx.ToString(CultureInfo.InvariantCulture));
                    break;
            }
        }

        w.WriteEndElement(); // c
    }

    // ---- Import ----

    public static SpreadsheetWorkbook FromBytes(byte[] bytes)
    {
        ArgumentNullException.ThrowIfNull(bytes);
        using var ms = new MemoryStream(bytes, writable: false);
        return Read(ms);
    }

    public static SpreadsheetWorkbook Read(Stream stream)
    {
        ArgumentNullException.ThrowIfNull(stream);
        using var zip = new ZipArchive(stream, ZipArchiveMode.Read, leaveOpen: true);

        Dictionary<string, ZipArchiveEntry> entryMap = new(StringComparer.OrdinalIgnoreCase);
        for (int i = 0; i < zip.Entries.Count; i++)
        {
            ZipArchiveEntry e = zip.Entries[i];
            string normalized = e.FullName.Replace('\\', '/').TrimStart('/');
            entryMap[normalized] = e;
        }

        if (!entryMap.TryGetValue("xl/workbook.xml", out ZipArchiveEntry? wbEntry))
        {
            throw new InvalidDataException("Invalid .xlsx archive: missing xl/workbook.xml.");
        }

        Dictionary<string, string> rels = entryMap.TryGetValue("xl/_rels/workbook.xml.rels", out ZipArchiveEntry? relEntry)
            ? ReadRelationships(relEntry)
            : new Dictionary<string, string>(StringComparer.Ordinal);

        List<string> sharedStrings = entryMap.TryGetValue("xl/sharedStrings.xml", out ZipArchiveEntry? sstEntry)
            ? ReadSharedStrings(sstEntry)
            : new List<string>();

        StyleReader styles = entryMap.TryGetValue("xl/styles.xml", out ZipArchiveEntry? stEntry)
            ? ReadStyles(stEntry)
            : StyleReader.Empty;

        (List<(string Name, string RelId)> sheetInfos, int activeTab) = ReadWorkbookSheets(wbEntry);
        if (sheetInfos.Count == 0)
        {
            return new SpreadsheetWorkbook();
        }

        var wb = SpreadsheetWorkbook.CreateEmptyForImport();
        for (int i = 0; i < sheetInfos.Count; i++)
        {
            (string name, string relId) = sheetInfos[i];
            SpreadsheetSheet sheet = wb.AddSheet(name, switchTo: false);

            string? target = null;
            if (!string.IsNullOrEmpty(relId) && rels.TryGetValue(relId, out string? relTarget))
            {
                target = NormalizeZipTarget("xl", relTarget);
            }
            target ??= $"xl/worksheets/sheet{i + 1}.xml";

            if (entryMap.TryGetValue(target, out ZipArchiveEntry? sheetEntry))
            {
                ReadWorksheet(sheetEntry, sheet, sharedStrings, styles);
            }
        }

        wb.ActiveSheetIndex = Math.Clamp(activeTab, 0, Math.Max(0, wb.Sheets.Count - 1));
        wb.RecalculateAll();
        return wb;
    }

    private static string NormalizeZipTarget(string baseDir, string target)
    {
        string cleaned = target.Replace('\\', '/');
        if (cleaned.StartsWith('/')) return cleaned.TrimStart('/');
        string combined = string.IsNullOrEmpty(baseDir) ? cleaned : baseDir + "/" + cleaned;
        var parts = new List<string>();
        foreach (string seg in combined.Split('/', StringSplitOptions.RemoveEmptyEntries))
        {
            if (seg == ".") continue;
            if (seg == "..")
            {
                if (parts.Count > 0) parts.RemoveAt(parts.Count - 1);
            }
            else
            {
                parts.Add(seg);
            }
        }
        return string.Join('/', parts);
    }

    private static Dictionary<string, string> ReadRelationships(ZipArchiveEntry entry)
    {
        var map = new Dictionary<string, string>(StringComparer.Ordinal);
        using Stream s = entry.Open();
        using var r = XmlReader.Create(s, s_readerSettings);
        while (r.Read())
        {
            if (r.NodeType == XmlNodeType.Element && r.LocalName == "Relationship")
            {
                string? id = r.GetAttribute("Id");
                string? target = r.GetAttribute("Target");
                if (!string.IsNullOrEmpty(id) && !string.IsNullOrEmpty(target))
                {
                    map[id] = target;
                }
            }
        }
        return map;
    }

    private static (List<(string Name, string RelId)> Sheets, int ActiveTab) ReadWorkbookSheets(ZipArchiveEntry entry)
    {
        var list = new List<(string, string)>();
        int activeTab = 0;
        using Stream s = entry.Open();
        using var r = XmlReader.Create(s, s_readerSettings);
        while (r.Read())
        {
            if (r.NodeType != XmlNodeType.Element) continue;
            if (r.LocalName == "workbookView")
            {
                if (int.TryParse(r.GetAttribute("activeTab"), NumberStyles.Integer, CultureInfo.InvariantCulture, out int tab))
                {
                    activeTab = tab;
                }
            }
            else if (r.LocalName == "sheet")
            {
                string name = r.GetAttribute("name") ?? $"Sheet{list.Count + 1}";
                string relId = r.GetAttribute("id", RelNs) ?? r.GetAttribute("r:id") ?? string.Empty;
                list.Add((name, relId));
            }
        }
        return (list, activeTab);
    }

    private static List<string> ReadSharedStrings(ZipArchiveEntry entry)
    {
        var list = new List<string>();
        using Stream s = entry.Open();
        using var r = XmlReader.Create(s, s_readerSettings);
        bool inSi = false;
        bool inRPh = false;
        bool inText = false;
        var sb = new StringBuilder();

        while (r.Read())
        {
            if (r.NodeType == XmlNodeType.Element)
            {
                if (r.LocalName == "si")
                {
                    inSi = true;
                    inRPh = false;
                    inText = false;
                    sb.Clear();
                    if (r.IsEmptyElement)
                    {
                        list.Add(string.Empty);
                        inSi = false;
                    }
                }
                else if (inSi && r.LocalName == "rPh")
                {
                    if (!r.IsEmptyElement) inRPh = true;
                }
                else if (inSi && !inRPh && r.LocalName == "t")
                {
                    if (!r.IsEmptyElement) inText = true;
                }
            }
            else if (inText && r.NodeType is XmlNodeType.Text or XmlNodeType.Whitespace or XmlNodeType.SignificantWhitespace or XmlNodeType.CDATA)
            {
                sb.Append(r.Value);
            }
            else if (r.NodeType == XmlNodeType.EndElement)
            {
                if (r.LocalName == "t") inText = false;
                else if (r.LocalName == "rPh") inRPh = false;
                else if (r.LocalName == "si" && inSi)
                {
                    list.Add(sb.ToString());
                    inSi = false;
                }
            }
        }
        return list;
    }

    private static StyleReader ReadStyles(ZipArchiveEntry entry)
    {
        var numFmts = new Dictionary<int, string>();
        var fonts = new List<FontInfo>();
        var fills = new List<string?>();
        var borders = new List<bool>();
        var cellXfs = new List<SpreadsheetCellStyle?>();

        using Stream s = entry.Open();
        using var r = XmlReader.Create(s, s_readerSettings);

        string section = string.Empty;
        FontInfo curFont = default;
        string? curFill = null;
        bool curFillSolid = false;
        bool curBorder = false;
        int xfNumFmtId = 0;
        int xfFontId = 0;
        int xfFillId = 0;
        int xfBorderId = 0;
        SpreadsheetHorizontalAlign xfHAlign = SpreadsheetHorizontalAlign.General;
        SpreadsheetVerticalAlign xfVAlign = SpreadsheetVerticalAlign.Middle;
        bool xfWrap = false;
        bool inXf = false;

        while (r.Read())
        {
            if (r.NodeType == XmlNodeType.Element)
            {
                string name = r.LocalName;
                if (name is "numFmts" or "fonts" or "fills" or "borders" or "cellXfs")
                {
                    section = name;
                    continue;
                }

                switch (section)
                {
                    case "numFmts" when name == "numFmt":
                        if (int.TryParse(r.GetAttribute("numFmtId"), NumberStyles.Integer, CultureInfo.InvariantCulture, out int nfId))
                        {
                            string? code = r.GetAttribute("formatCode");
                            if (!string.IsNullOrEmpty(code)) numFmts[nfId] = code;
                        }
                        break;

                    case "fonts":
                        if (name == "font")
                        {
                            curFont = default;
                            if (r.IsEmptyElement) fonts.Add(curFont);
                        }
                        else if (name == "b") curFont.Bold = r.GetAttribute("val") is not ("0" or "false");
                        else if (name == "i") curFont.Italic = r.GetAttribute("val") is not ("0" or "false");
                        else if (name == "u") curFont.Underline = r.GetAttribute("val") is not "none";
                        else if (name == "strike") curFont.Strike = r.GetAttribute("val") is not ("0" or "false");
                        else if (name == "sz" && double.TryParse(r.GetAttribute("val"), NumberStyles.Float, CultureInfo.InvariantCulture, out double sz))
                        {
                            curFont.Size = sz;
                        }
                        else if (name == "color")
                        {
                            curFont.Color = ArgbToCssHex(r.GetAttribute("rgb"));
                        }
                        break;

                    case "fills":
                        if (name == "fill")
                        {
                            curFill = null;
                            curFillSolid = false;
                            if (r.IsEmptyElement) fills.Add(null);
                        }
                        else if (name == "patternFill")
                        {
                            curFillSolid = string.Equals(r.GetAttribute("patternType"), "solid", StringComparison.OrdinalIgnoreCase);
                        }
                        else if (name == "fgColor" && curFillSolid)
                        {
                            curFill = ArgbToCssHex(r.GetAttribute("rgb"));
                        }
                        break;

                    case "borders":
                        if (name == "border")
                        {
                            curBorder = false;
                            if (r.IsEmptyElement) borders.Add(false);
                        }
                        else if (name is "left" or "right" or "top" or "bottom")
                        {
                            if (!string.IsNullOrEmpty(r.GetAttribute("style")))
                            {
                                curBorder = true;
                            }
                        }
                        break;

                    case "cellXfs":
                        if (name == "xf")
                        {
                            inXf = true;
                            int.TryParse(r.GetAttribute("numFmtId"), NumberStyles.Integer, CultureInfo.InvariantCulture, out xfNumFmtId);
                            int.TryParse(r.GetAttribute("fontId"), NumberStyles.Integer, CultureInfo.InvariantCulture, out xfFontId);
                            int.TryParse(r.GetAttribute("fillId"), NumberStyles.Integer, CultureInfo.InvariantCulture, out xfFillId);
                            int.TryParse(r.GetAttribute("borderId"), NumberStyles.Integer, CultureInfo.InvariantCulture, out xfBorderId);
                            xfHAlign = SpreadsheetHorizontalAlign.General;
                            xfVAlign = SpreadsheetVerticalAlign.Middle;
                            xfWrap = false;
                            if (r.IsEmptyElement)
                            {
                                cellXfs.Add(ComposeStyle(xfNumFmtId, xfFontId, xfFillId, xfBorderId, xfHAlign, xfVAlign, xfWrap, numFmts, fonts, fills, borders));
                                inXf = false;
                            }
                        }
                        else if (inXf && name == "alignment")
                        {
                            xfHAlign = r.GetAttribute("horizontal") switch
                            {
                                "left" => SpreadsheetHorizontalAlign.Left,
                                "center" => SpreadsheetHorizontalAlign.Center,
                                "right" => SpreadsheetHorizontalAlign.Right,
                                _ => SpreadsheetHorizontalAlign.General,
                            };
                            xfVAlign = r.GetAttribute("vertical") switch
                            {
                                "top" => SpreadsheetVerticalAlign.Top,
                                "bottom" => SpreadsheetVerticalAlign.Bottom,
                                _ => SpreadsheetVerticalAlign.Middle,
                            };
                            xfWrap = r.GetAttribute("wrapText") is "1" or "true";
                        }
                        break;
                }
            }
            else if (r.NodeType == XmlNodeType.EndElement)
            {
                string name = r.LocalName;
                if (name == section)
                {
                    section = string.Empty;
                }
                else if (section == "fonts" && name == "font")
                {
                    fonts.Add(curFont);
                }
                else if (section == "fills" && name == "fill")
                {
                    fills.Add(curFillSolid ? curFill : null);
                }
                else if (section == "borders" && name == "border")
                {
                    borders.Add(curBorder);
                }
                else if (section == "cellXfs" && name == "xf" && inXf)
                {
                    cellXfs.Add(ComposeStyle(xfNumFmtId, xfFontId, xfFillId, xfBorderId, xfHAlign, xfVAlign, xfWrap, numFmts, fonts, fills, borders));
                    inXf = false;
                }
            }
        }

        return new StyleReader(cellXfs);
    }

    private static SpreadsheetCellStyle? ComposeStyle(
        int numFmtId,
        int fontId,
        int fillId,
        int borderId,
        SpreadsheetHorizontalAlign hAlign,
        SpreadsheetVerticalAlign vAlign,
        bool wrap,
        Dictionary<int, string> numFmts,
        List<FontInfo> fonts,
        List<string?> fills,
        List<bool> borders)
    {
        FontInfo font = fontId >= 0 && fontId < fonts.Count ? fonts[fontId] : default;
        string? fill = fillId >= 0 && fillId < fills.Count ? fills[fillId] : null;
        bool border = borderId >= 0 && borderId < borders.Count && borders[borderId];
        string? format = null;
        if (numFmtId > 0)
        {
            if (numFmts.TryGetValue(numFmtId, out string? customFmt)) format = customFmt;
            else format = BuiltInFormatCode(numFmtId);
        }

        var st = new SpreadsheetCellStyle
        {
            Bold = font.Bold,
            Italic = font.Italic,
            Underline = font.Underline,
            Strikethrough = font.Strike,
            FontSize = font.Size is { } sz && Math.Abs(sz - 11.0) > 0.01 ? sz : null,
            TextColor = font.Color,
            BackgroundColor = fill,
            HorizontalAlign = hAlign,
            VerticalAlign = vAlign,
            WrapText = wrap,
            NumberFormat = format,
            Border = border,
        };
        return st.IsDefault ? null : st;
    }

    private static void ReadWorksheet(
        ZipArchiveEntry entry,
        SpreadsheetSheet sheet,
        List<string> sharedStrings,
        StyleReader styles)
    {
        using Stream s = entry.Open();
        using var r = XmlReader.Create(s, s_readerSettings);

        var sharedFormulas = new Dictionary<int, (SpreadsheetAddress Anchor, string Formula)>();
        int currentRow = -1;
        int nextCol = 0;

        bool inCell = false;
        SpreadsheetAddress cellAddr = default;
        string? cellType = null;
        int cellStyleIdx = 0;
        string? cellFormula = null;
        int? sharedFormulaId = null;
        string? sharedFormulaRef = null;
        string? cellValueText = null;
        var inlineBuf = new StringBuilder();
        var formulaBuf = new StringBuilder();
        var valueBuf = new StringBuilder();
        bool inInline = false;
        bool inInlineText = false;
        bool inFormula = false;
        bool inValue = false;

        while (r.Read())
        {
            if (r.NodeType == XmlNodeType.Element)
            {
                string name = r.LocalName;
                switch (name)
                {
                    case "sheetView":
                        if (r.GetAttribute("showGridLines") is "0" or "false")
                        {
                            sheet.GridLinesVisible = false;
                        }
                        break;

                    case "pane":
                    {
                        string? state = r.GetAttribute("state");
                        if (string.Equals(state, "frozen", StringComparison.OrdinalIgnoreCase) ||
                            string.Equals(state, "frozenSplit", StringComparison.OrdinalIgnoreCase))
                        {
                            int frozenC = 0;
                            int frozenR = 0;
                            if (double.TryParse(r.GetAttribute("xSplit"), NumberStyles.Float, CultureInfo.InvariantCulture, out double xs))
                            {
                                frozenC = (int)Math.Round(xs);
                            }
                            if (double.TryParse(r.GetAttribute("ySplit"), NumberStyles.Float, CultureInfo.InvariantCulture, out double ys))
                            {
                                frozenR = (int)Math.Round(ys);
                            }
                            sheet.SetFreezePanes(frozenR, frozenC);
                        }
                        break;
                    }

                    case "sheetFormatPr":
                        if (double.TryParse(r.GetAttribute("defaultColWidth"), NumberStyles.Float, CultureInfo.InvariantCulture, out double width)
                            && width > 0 && double.IsFinite(width * PixelsPerCharWidth))
                        {
                            sheet.DefaultColumnWidth = width * PixelsPerCharWidth;
                        }
                        if (double.TryParse(r.GetAttribute("defaultRowHeight"), NumberStyles.Float, CultureInfo.InvariantCulture, out double height)
                            && height > 0 && double.IsFinite(height / PointsPerPixel))
                        {
                            sheet.DefaultRowHeight = height / PointsPerPixel;
                        }
                        break;

                    case "col":
                        if (int.TryParse(r.GetAttribute("min"), NumberStyles.Integer, CultureInfo.InvariantCulture, out int minC) &&
                            int.TryParse(r.GetAttribute("max"), NumberStyles.Integer, CultureInfo.InvariantCulture, out int maxC) &&
                            double.TryParse(r.GetAttribute("width"), NumberStyles.Float, CultureInfo.InvariantCulture, out double widthChars))
                        {
                            double px = widthChars * PixelsPerCharWidth;
                            int cappedMax = Math.Min(maxC, minC + 500);
                            for (int c = minC; c <= cappedMax; c++)
                            {
                                sheet.SetColumnWidth(c - 1, px);
                            }
                        }
                        break;

                    case "row":
                        if (int.TryParse(r.GetAttribute("r"), NumberStyles.Integer, CultureInfo.InvariantCulture, out int r1))
                        {
                            currentRow = r1 - 1;
                        }
                        else
                        {
                            currentRow++;
                        }
                        nextCol = 0;
                        if (double.TryParse(r.GetAttribute("ht"), NumberStyles.Float, CultureInfo.InvariantCulture, out double htPt))
                        {
                            sheet.SetRowHeight(currentRow, htPt / PointsPerPixel);
                        }
                        break;

                    case "c":
                    {
                        string? refAttr = r.GetAttribute("r");
                        if (!string.IsNullOrEmpty(refAttr) && SpreadsheetAddress.TryParseA1(refAttr.AsSpan(), out SpreadsheetAddress parsed))
                        {
                            cellAddr = parsed;
                            currentRow = parsed.Row;
                            nextCol = parsed.Column + 1;
                        }
                        else
                        {
                            cellAddr = new SpreadsheetAddress(Math.Max(0, currentRow), nextCol++);
                        }
                        cellType = r.GetAttribute("t");
                        int.TryParse(r.GetAttribute("s"), NumberStyles.Integer, CultureInfo.InvariantCulture, out cellStyleIdx);
                        cellFormula = null;
                        sharedFormulaId = null;
                        sharedFormulaRef = null;
                        cellValueText = null;
                        inlineBuf.Clear();
                        formulaBuf.Clear();
                        valueBuf.Clear();
                        inInline = false;
                        inInlineText = false;
                        inFormula = false;
                        inValue = false;

                        if (r.IsEmptyElement)
                        {
                            CommitImportedCell(sheet, cellAddr, cellType, cellStyleIdx, null, null, null, null, sharedStrings, styles, sharedFormulas);
                        }
                        else
                        {
                            inCell = true;
                        }
                        break;
                    }

                    case "f" when inCell:
                    {
                        string? ft = r.GetAttribute("t");
                        if (string.Equals(ft, "shared", StringComparison.OrdinalIgnoreCase))
                        {
                            if (int.TryParse(r.GetAttribute("si"), NumberStyles.Integer, CultureInfo.InvariantCulture, out int si))
                            {
                                sharedFormulaId = si;
                            }
                            sharedFormulaRef = r.GetAttribute("ref");
                        }
                        formulaBuf.Clear();
                        if (r.IsEmptyElement) cellFormula = string.Empty;
                        else inFormula = true;
                        break;
                    }

                    case "v" when inCell:
                        valueBuf.Clear();
                        if (r.IsEmptyElement) cellValueText = string.Empty;
                        else inValue = true;
                        break;

                    case "is" when inCell:
                        inInline = !r.IsEmptyElement;
                        break;

                    case "t" when inCell && inInline:
                        if (!r.IsEmptyElement) inInlineText = true;
                        break;

                    case "mergeCell":
                    {
                        string? mr = r.GetAttribute("ref");
                        if (!string.IsNullOrEmpty(mr) && SpreadsheetRange.TryParse(mr.AsSpan(), out SpreadsheetRange mRange))
                        {
                            sheet.AddMergeInternal(SpreadsheetMergeRange.FromRange(mRange));
                        }
                        break;
                    }
                }
            }
            else if (r.NodeType is XmlNodeType.Text or XmlNodeType.Whitespace or XmlNodeType.SignificantWhitespace or XmlNodeType.CDATA)
            {
                if (inFormula) formulaBuf.Append(r.Value);
                else if (inValue) valueBuf.Append(r.Value);
                else if (inInlineText) inlineBuf.Append(r.Value);
            }
            else if (r.NodeType == XmlNodeType.EndElement)
            {
                if (r.LocalName == "f" && inFormula)
                {
                    cellFormula = formulaBuf.ToString();
                    inFormula = false;
                }
                else if (r.LocalName == "v" && inValue)
                {
                    cellValueText = valueBuf.ToString();
                    inValue = false;
                }
                else if (r.LocalName == "t" && inInlineText)
                {
                    inInlineText = false;
                }
                else if (r.LocalName == "is" && inInline)
                {
                    inInline = false;
                }
                else if (r.LocalName == "c" && inCell)
                {
                    CommitImportedCell(sheet, cellAddr, cellType, cellStyleIdx, cellFormula, sharedFormulaId, sharedFormulaRef,
                        cellType == "inlineStr" ? inlineBuf.ToString() : cellValueText, sharedStrings, styles, sharedFormulas);
                    inCell = false;
                }
            }
        }
    }

    private static void CommitImportedCell(
        SpreadsheetSheet sheet,
        SpreadsheetAddress addr,
        string? cellType,
        int styleIdx,
        string? formula,
        int? sharedFormulaId,
        string? sharedFormulaRef,
        string? valueText,
        List<string> sharedStrings,
        StyleReader styles,
        Dictionary<int, (SpreadsheetAddress Anchor, string Formula)> sharedFormulas)
    {
        if (!addr.IsValid) return;

        SpreadsheetCellStyle? style = styles.GetStyle(styleIdx);
        string rawInput = string.Empty;
        SpreadsheetValue? cachedValue = null;

        if (formula is not null)
        {
            if (sharedFormulaId.HasValue)
            {
                if (formula.Length > 0)
                {
                    sharedFormulas[sharedFormulaId.Value] = (addr, "=" + formula);
                    rawInput = "=" + formula;
                }
                else if (sharedFormulas.TryGetValue(sharedFormulaId.Value, out var anchorInfo))
                {
                    rawInput = SpreadsheetFormulaParser.ShiftFormula(anchorInfo.Formula, addr.Row - anchorInfo.Anchor.Row, addr.Column - anchorInfo.Anchor.Column);
                }
                _ = sharedFormulaRef;
            }
            else if (formula.Length > 0)
            {
                rawInput = formula.StartsWith('=') ? formula : "=" + formula;
            }

            if (valueText is not null)
            {
                cachedValue = ParseCellValue(cellType, valueText, style, sharedStrings);
            }
        }
        else if (valueText is not null && (valueText.Length > 0 || cellType is "s" or "inlineStr" or "str"))
        {
            SpreadsheetValue val = ParseCellValue(cellType, valueText, style, sharedStrings);
            rawInput = val.Kind switch
            {
                SpreadsheetValueKind.Number => val.Number.ToString("G17", CultureInfo.InvariantCulture),
                SpreadsheetValueKind.Date => val.ToDateTime().ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
                SpreadsheetValueKind.Boolean => val.Bool ? "TRUE" : "FALSE",
                SpreadsheetValueKind.Error => val.Error.Code,
                SpreadsheetValueKind.Text => FormatImportedText(val.Text ?? string.Empty),
                _ => string.Empty,
            };
        }

        if (rawInput.Length == 0 && style is null) return;
        sheet.SetCellSnapshotInternal(addr, new SpreadsheetCellSnapshot(rawInput, style, false, cachedValue));
    }

    private static string FormatImportedText(string text)
    {
        if (text.Length == 0) return string.Empty;
        if (text[0] == '=') return "'" + text;
        SpreadsheetValue probe = SpreadsheetValue.ParseLiteral(text);
        return probe.Kind != SpreadsheetValueKind.Text ? "'" + text : text;
    }

    private static SpreadsheetValue ParseCellValue(string? cellType, string valueText, SpreadsheetCellStyle? style, List<string> sharedStrings)
    {
        switch (cellType)
        {
            case "s":
                if (int.TryParse(valueText, NumberStyles.Integer, CultureInfo.InvariantCulture, out int idx) &&
                    idx >= 0 && idx < sharedStrings.Count)
                {
                    return SpreadsheetValue.FromText(sharedStrings[idx]);
                }
                return SpreadsheetValue.Empty;
            case "inlineStr":
            case "str":
                return SpreadsheetValue.FromText(valueText);
            case "b":
                return SpreadsheetValue.FromBool(valueText is "1" || string.Equals(valueText, "true", StringComparison.OrdinalIgnoreCase));
            case "e":
                return SpreadsheetError.TryParseCode(valueText.AsSpan(), out SpreadsheetErrorKind ek)
                    ? SpreadsheetValue.FromError(ek)
                    : SpreadsheetValue.FromError(SpreadsheetErrorKind.Error);
            default:
                if (double.TryParse(valueText, NumberStyles.Float, CultureInfo.InvariantCulture, out double num) && double.IsFinite(num))
                {
                    return IsDateFormat(style?.NumberFormat)
                        ? SpreadsheetValue.FromSerialDate(num)
                        : SpreadsheetValue.FromNumber(num);
                }
                return SpreadsheetValue.FromText(valueText);
        }
    }

    private static bool IsDateFormat(string? fmt)
    {
        if (string.IsNullOrWhiteSpace(fmt)) return false;
        string lower = fmt.ToLowerInvariant();
        bool inQuotes = false;
        for (int i = 0; i < lower.Length; i++)
        {
            char ch = lower[i];
            if (ch == '"') { inQuotes = !inQuotes; continue; }
            if (inQuotes) continue;
            if (ch == 'y' || ch == 'd') return true;
        }
        return false;
    }

    private static string? BuiltInFormatCode(int numFmtId) => numFmtId switch
    {
        1 => "0",
        2 => "0.00",
        3 => "#,##0",
        4 => "#,##0.00",
        9 => "0%",
        10 => "0.00%",
        14 or 15 or 16 or 17 => "yyyy-MM-dd",
        22 => "yyyy-MM-dd HH:mm",
        49 => "@",
        _ => null,
    };

    private static string? ArgbToCssHex(string? argb)
    {
        if (string.IsNullOrWhiteSpace(argb)) return null;
        string clean = argb.Trim().TrimStart('#');
        if (clean.Length == 8) return "#" + clean[2..].ToUpperInvariant();
        if (clean.Length == 6) return "#" + clean.ToUpperInvariant();
        return null;
    }

    private static string? CssHexToArgb(string? color)
    {
        if (string.IsNullOrWhiteSpace(color)) return null;
        string clean = color.Trim().TrimStart('#');
        if (clean.Length == 6 && IsAllHex(clean)) return "FF" + clean.ToUpperInvariant();
        if (clean.Length == 8 && IsAllHex(clean)) return clean.ToUpperInvariant();
        if (clean.Length == 3 && IsAllHex(clean))
        {
            return $"FF{char.ToUpperInvariant(clean[0])}{char.ToUpperInvariant(clean[0])}" +
                   $"{char.ToUpperInvariant(clean[1])}{char.ToUpperInvariant(clean[1])}" +
                   $"{char.ToUpperInvariant(clean[2])}{char.ToUpperInvariant(clean[2])}";
        }
        return null;
    }

    private static bool IsAllHex(string s)
    {
        for (int i = 0; i < s.Length; i++)
        {
            if (!Uri.IsHexDigit(s[i])) return false;
        }
        return true;
    }

    private static string SanitizeXmlText(string text)
    {
        if (string.IsNullOrEmpty(text)) return string.Empty;
        bool clean = true;
        for (int i = 0; i < text.Length; i++)
        {
            char ch = text[i];
            if ((ch < 0x20 && ch is not ('\t' or '\n' or '\r')) || ch is '\uFFFE' or '\uFFFF')
            {
                clean = false;
                break;
            }
        }
        if (clean) return text;
        var sb = new StringBuilder(text.Length);
        for (int i = 0; i < text.Length; i++)
        {
            char ch = text[i];
            if ((ch < 0x20 && ch is not ('\t' or '\n' or '\r')) || ch is '\uFFFE' or '\uFFFF') continue;
            sb.Append(ch);
        }
        return sb.ToString();
    }

    private static byte[] BuildXml(Action<XmlWriter> write)
    {
        using var ms = new MemoryStream();
        using (var w = XmlWriter.Create(ms, s_writerSettings))
        {
            w.WriteStartDocument(standalone: true);
            write(w);
            w.WriteEndDocument();
        }
        return ms.ToArray();
    }

    private static void WriteEntry(ZipArchive zip, string path, byte[] data)
    {
        ZipArchiveEntry entry = zip.CreateEntry(path, CompressionLevel.Optimal);
        using Stream s = entry.Open();
        s.Write(data);
    }

    private struct FontInfo
    {
        public bool Bold;
        public bool Italic;
        public bool Underline;
        public bool Strike;
        public double? Size;
        public string? Color;
    }

    private sealed class SharedStringWriter
    {
        private readonly Dictionary<string, int> _index = new(StringComparer.Ordinal);
        private readonly List<string> _values = new();

        public int Add(string text)
        {
            string sanitized = SanitizeXmlText(text);
            if (_index.TryGetValue(sanitized, out int existing)) return existing;
            int id = _values.Count;
            _index[sanitized] = id;
            _values.Add(sanitized);
            return id;
        }

        public byte[] ToXmlBytes() => BuildXml(w =>
        {
            w.WriteStartElement("sst", MainNs);
            w.WriteAttributeString("count", _values.Count.ToString(CultureInfo.InvariantCulture));
            w.WriteAttributeString("uniqueCount", _values.Count.ToString(CultureInfo.InvariantCulture));
            for (int i = 0; i < _values.Count; i++)
            {
                w.WriteStartElement("si");
                w.WriteStartElement("t");
                if (_values[i].Length > 0 && (char.IsWhiteSpace(_values[i][0]) || char.IsWhiteSpace(_values[i][^1])))
                {
                    w.WriteAttributeString("xml", "space", null, "preserve");
                }
                w.WriteString(_values[i]);
                w.WriteEndElement();
                w.WriteEndElement();
            }
            w.WriteEndElement();
        });
    }

    private sealed class StyleReader(List<SpreadsheetCellStyle?> cellXfs)
    {
        public static readonly StyleReader Empty = new(new List<SpreadsheetCellStyle?>());

        public SpreadsheetCellStyle? GetStyle(int index)
            => index >= 0 && index < cellXfs.Count ? cellXfs[index] : null;
    }

    private sealed class StyleWriter
    {
        private readonly List<string> _numFmts = new();
        private readonly Dictionary<string, int> _numFmtIds = new(StringComparer.Ordinal);
        private readonly List<FontKey> _fonts = [default];
        private readonly Dictionary<FontKey, int> _fontIds = new() { [default] = 0 };
        private readonly List<string?> _fills = [null, "gray125"];
        private readonly Dictionary<string, int> _fillIds = new(StringComparer.OrdinalIgnoreCase);
        private readonly List<bool> _borders = [false, true];
        private readonly List<XfKey> _xfs = [default];
        private readonly Dictionary<XfKey, int> _xfIds = new() { [default] = 0 };

        public int GetStyleIndex(SpreadsheetCellStyle? style, bool isDate)
        {
            if (style is null && !isDate) return 0;

            int numFmtId = 0;
            if (!string.IsNullOrWhiteSpace(style?.NumberFormat))
            {
                numFmtId = GetOrAddFormat(style.NumberFormat);
            }
            else if (isDate)
            {
                numFmtId = 14; // built-in date
            }

            var fontKey = new FontKey(
                style?.Bold ?? false,
                style?.Italic ?? false,
                style?.Underline ?? false,
                style?.Strikethrough ?? false,
                style?.FontSize,
                CssHexToArgb(style?.TextColor));
            if (!_fontIds.TryGetValue(fontKey, out int fontId))
            {
                fontId = _fonts.Count;
                _fonts.Add(fontKey);
                _fontIds[fontKey] = fontId;
            }

            int fillId = 0;
            string? bgArgb = CssHexToArgb(style?.BackgroundColor);
            if (bgArgb is not null)
            {
                if (!_fillIds.TryGetValue(bgArgb, out fillId))
                {
                    fillId = _fills.Count;
                    _fills.Add(bgArgb);
                    _fillIds[bgArgb] = fillId;
                }
            }

            int borderId = style?.Border == true ? 1 : 0;
            var xfKey = new XfKey(
                numFmtId,
                fontId,
                fillId,
                borderId,
                style?.HorizontalAlign ?? SpreadsheetHorizontalAlign.General,
                style?.VerticalAlign ?? SpreadsheetVerticalAlign.Middle,
                style?.WrapText ?? false);

            if (!_xfIds.TryGetValue(xfKey, out int xfId))
            {
                xfId = _xfs.Count;
                _xfs.Add(xfKey);
                _xfIds[xfKey] = xfId;
            }
            return xfId;
        }

        private int GetOrAddFormat(string code)
        {
            if (_numFmtIds.TryGetValue(code, out int existing)) return existing;
            int builtIn = code switch
            {
                "0" => 1,
                "0.00" => 2,
                "#,##0" => 3,
                "#,##0.00" => 4,
                "0%" => 9,
                "0.00%" => 10,
                "yyyy-MM-dd" => 14,
                "@" => 49,
                _ => 0,
            };
            if (builtIn > 0)
            {
                _numFmtIds[code] = builtIn;
                return builtIn;
            }
            int id = 164 + _numFmts.Count;
            _numFmts.Add(code);
            _numFmtIds[code] = id;
            return id;
        }

        public byte[] ToXmlBytes() => BuildXml(w =>
        {
            w.WriteStartElement("styleSheet", MainNs);

            if (_numFmts.Count > 0)
            {
                w.WriteStartElement("numFmts");
                w.WriteAttributeString("count", _numFmts.Count.ToString(CultureInfo.InvariantCulture));
                for (int i = 0; i < _numFmts.Count; i++)
                {
                    w.WriteStartElement("numFmt");
                    w.WriteAttributeString("numFmtId", (164 + i).ToString(CultureInfo.InvariantCulture));
                    w.WriteAttributeString("formatCode", SanitizeXmlText(_numFmts[i]));
                    w.WriteEndElement();
                }
                w.WriteEndElement();
            }

            w.WriteStartElement("fonts");
            w.WriteAttributeString("count", _fonts.Count.ToString(CultureInfo.InvariantCulture));
            for (int i = 0; i < _fonts.Count; i++)
            {
                FontKey f = _fonts[i];
                w.WriteStartElement("font");
                if (f.Bold) w.WriteElementString("b", string.Empty);
                if (f.Italic) w.WriteElementString("i", string.Empty);
                if (f.Underline) w.WriteElementString("u", string.Empty);
                if (f.Strike) w.WriteElementString("strike", string.Empty);
                w.WriteStartElement("sz");
                w.WriteAttributeString("val", (f.Size ?? 11.0).ToString("0.##", CultureInfo.InvariantCulture));
                w.WriteEndElement();
                if (f.ColorArgb is not null)
                {
                    w.WriteStartElement("color");
                    w.WriteAttributeString("rgb", f.ColorArgb);
                    w.WriteEndElement();
                }
                w.WriteStartElement("name");
                w.WriteAttributeString("val", "Calibri");
                w.WriteEndElement();
                w.WriteEndElement();
            }
            w.WriteEndElement();

            w.WriteStartElement("fills");
            w.WriteAttributeString("count", _fills.Count.ToString(CultureInfo.InvariantCulture));
            for (int i = 0; i < _fills.Count; i++)
            {
                w.WriteStartElement("fill");
                w.WriteStartElement("patternFill");
                if (i == 0)
                {
                    w.WriteAttributeString("patternType", "none");
                }
                else if (i == 1)
                {
                    w.WriteAttributeString("patternType", "gray125");
                }
                else
                {
                    w.WriteAttributeString("patternType", "solid");
                    w.WriteStartElement("fgColor");
                    w.WriteAttributeString("rgb", _fills[i]!);
                    w.WriteEndElement();
                }
                w.WriteEndElement();
                w.WriteEndElement();
            }
            w.WriteEndElement();

            w.WriteStartElement("borders");
            w.WriteAttributeString("count", _borders.Count.ToString(CultureInfo.InvariantCulture));
            // 0: empty border
            w.WriteStartElement("border");
            w.WriteElementString("left", string.Empty);
            w.WriteElementString("right", string.Empty);
            w.WriteElementString("top", string.Empty);
            w.WriteElementString("bottom", string.Empty);
            w.WriteElementString("diagonal", string.Empty);
            w.WriteEndElement();
            // 1: thin border
            w.WriteStartElement("border");
            WriteThinSide(w, "left");
            WriteThinSide(w, "right");
            WriteThinSide(w, "top");
            WriteThinSide(w, "bottom");
            w.WriteElementString("diagonal", string.Empty);
            w.WriteEndElement();
            w.WriteEndElement();

            w.WriteStartElement("cellStyleXfs");
            w.WriteAttributeString("count", "1");
            w.WriteStartElement("xf");
            w.WriteAttributeString("numFmtId", "0");
            w.WriteAttributeString("fontId", "0");
            w.WriteAttributeString("fillId", "0");
            w.WriteAttributeString("borderId", "0");
            w.WriteEndElement();
            w.WriteEndElement();

            w.WriteStartElement("cellXfs");
            w.WriteAttributeString("count", _xfs.Count.ToString(CultureInfo.InvariantCulture));
            for (int i = 0; i < _xfs.Count; i++)
            {
                XfKey x = _xfs[i];
                w.WriteStartElement("xf");
                w.WriteAttributeString("numFmtId", x.NumFmtId.ToString(CultureInfo.InvariantCulture));
                w.WriteAttributeString("fontId", x.FontId.ToString(CultureInfo.InvariantCulture));
                w.WriteAttributeString("fillId", x.FillId.ToString(CultureInfo.InvariantCulture));
                w.WriteAttributeString("borderId", x.BorderId.ToString(CultureInfo.InvariantCulture));
                w.WriteAttributeString("xfId", "0");
                if (x.NumFmtId != 0) w.WriteAttributeString("applyNumberFormat", "1");
                if (x.FontId != 0) w.WriteAttributeString("applyFont", "1");
                if (x.FillId != 0) w.WriteAttributeString("applyFill", "1");
                if (x.BorderId != 0) w.WriteAttributeString("applyBorder", "1");
                bool hasAlign = x.HAlign != SpreadsheetHorizontalAlign.General ||
                                x.VAlign != SpreadsheetVerticalAlign.Middle ||
                                x.Wrap;
                if (hasAlign)
                {
                    w.WriteAttributeString("applyAlignment", "1");
                    w.WriteStartElement("alignment");
                    if (x.HAlign != SpreadsheetHorizontalAlign.General)
                    {
                        w.WriteAttributeString("horizontal", x.HAlign switch
                        {
                            SpreadsheetHorizontalAlign.Left => "left",
                            SpreadsheetHorizontalAlign.Center => "center",
                            SpreadsheetHorizontalAlign.Right => "right",
                            _ => "general",
                        });
                    }
                    if (x.VAlign != SpreadsheetVerticalAlign.Middle)
                    {
                        w.WriteAttributeString("vertical", x.VAlign switch
                        {
                            SpreadsheetVerticalAlign.Top => "top",
                            SpreadsheetVerticalAlign.Bottom => "bottom",
                            _ => "center",
                        });
                    }
                    else
                    {
                        w.WriteAttributeString("vertical", "center");
                    }
                    if (x.Wrap) w.WriteAttributeString("wrapText", "1");
                    w.WriteEndElement();
                }
                w.WriteEndElement();
            }
            w.WriteEndElement();

            w.WriteStartElement("cellStyles");
            w.WriteAttributeString("count", "1");
            w.WriteStartElement("cellStyle");
            w.WriteAttributeString("name", "Normal");
            w.WriteAttributeString("xfId", "0");
            w.WriteAttributeString("builtinId", "0");
            w.WriteEndElement();
            w.WriteEndElement();

            w.WriteEndElement();
        });

        private static void WriteThinSide(XmlWriter w, string name)
        {
            w.WriteStartElement(name);
            w.WriteAttributeString("style", "thin");
            w.WriteStartElement("color");
            w.WriteAttributeString("rgb", "FFD0D7DE");
            w.WriteEndElement();
            w.WriteEndElement();
        }

        private readonly record struct FontKey(bool Bold, bool Italic, bool Underline, bool Strike, double? Size, string? ColorArgb);
        private readonly record struct XfKey(int NumFmtId, int FontId, int FillId, int BorderId, SpreadsheetHorizontalAlign HAlign, SpreadsheetVerticalAlign VAlign, bool Wrap);
    }
}
