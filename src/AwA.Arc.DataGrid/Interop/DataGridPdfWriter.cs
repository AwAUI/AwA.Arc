using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;

namespace AwA.Arc.DataGrid;

/// <summary>
/// Minimal zero-dependency pure-C# PDF 1.4 writer for printable DataGrid reports.
/// Supports A4/Letter/Legal paper sizes, Portrait/Landscape orientation, margins, repeating table headers,
/// totals row, multi-page pagination, page numbers, and proper xref byte offsets.
/// </summary>
public static class DataGridPdfWriter
{
    public static byte[] Write(
        IReadOnlyList<DataGridColumn> columns,
        IReadOnlyList<DataGridRow> rows,
        DataGridStore store,
        DataGridPrintOptions? options = null,
        IReadOnlyDictionary<string, decimal?>? totals = null,
        CultureInfo? culture = null)
    {
        using var ms = new MemoryStream();
        Write(ms, columns, rows, store, options, totals, culture);
        return ms.ToArray();
    }

    public static void Write(
        Stream stream,
        IReadOnlyList<DataGridColumn> columns,
        IReadOnlyList<DataGridRow> rows,
        DataGridStore store,
        DataGridPrintOptions? options = null,
        IReadOnlyDictionary<string, decimal?>? totals = null,
        CultureInfo? culture = null)
    {
        ArgumentNullException.ThrowIfNull(stream);
        ArgumentNullException.ThrowIfNull(columns);
        ArgumentNullException.ThrowIfNull(rows);
        ArgumentNullException.ThrowIfNull(store);

        options ??= new DataGridPrintOptions();
        culture ??= CultureInfo.InvariantCulture;

        (double pageW, double pageH) = options.GetPageDimensionsPoints();
        double margin = Math.Clamp(options.MarginPoints, 12.0, Math.Min(pageW, pageH) * 0.25);
        double usableW = Math.Max(100.0, pageW - margin * 2.0);
        double fontSize = Math.Clamp(options.FontSizePoints, 6.0, 16.0);
        double rowH = Math.Max(13.0, fontSize * 2.0);
        double headerH = rowH + 4.0;
        double titleH = string.IsNullOrWhiteSpace(options.Title) ? 0.0 : 24.0;

        // Column widths scaled proportionally to fit page width when FitToWidth is enabled
        double[] colWidths = new double[columns.Count];
        double totalRawW = 0.0;
        for (int c = 0; c < columns.Count; c++)
        {
            double w = Math.Max(36.0, columns[c].Width);
            colWidths[c] = w;
            totalRawW += w;
        }
        if (totalRawW > 0.0 && (options.FitToWidth || totalRawW > usableW))
        {
            double scale = usableW / totalRawW;
            for (int c = 0; c < colWidths.Length; c++) colWidths[c] *= scale;
        }

        double footerReserve = options.ShowPageNumbers ? 20.0 : 4.0;
        int rowsFirstPage = Math.Max(1, (int)Math.Floor((pageH - margin * 2.0 - titleH - headerH - footerReserve) / rowH));
        int rowsNextPage = Math.Max(1, (int)Math.Floor((pageH - margin * 2.0 - (options.RepeatHeaders ? headerH : 0.0) - footerReserve) / rowH));

        // Build page slices
        var pageSlices = new List<(int Start, int Count, bool IsFirst, bool IncludeTotals)>();
        bool hasTotals = options.ShowTotals && totals is not null && totals.Count > 0 && rows.Count > 0;
        if (rows.Count == 0)
        {
            pageSlices.Add((0, 0, true, false));
        }
        else
        {
            int idx = 0;
            bool first = true;
            while (idx < rows.Count)
            {
                int cap = first ? rowsFirstPage : rowsNextPage;
                int count = Math.Min(cap, rows.Count - idx);
                bool last = idx + count >= rows.Count;
                pageSlices.Add((idx, count, first, last && hasTotals));
                idx += count;
                first = false;
            }
        }

        // Build content streams per page
        var pageStreams = new List<string>(pageSlices.Count);
        for (int p = 0; p < pageSlices.Count; p++)
        {
            var slice = pageSlices[p];
            var sb = new StringBuilder(2048);
            double yTop = pageH - margin;

            if (slice.IsFirst && !string.IsNullOrWhiteSpace(options.Title))
            {
                double titleY = yTop - 14.0;
                sb.Append("BT /F2 12 Tf 0.08 0.08 0.1 rg ");
                sb.Append(CultureInfo.InvariantCulture, $"{margin:0.##} {titleY:0.##} Td ({EscapePdfLiteral(options.Title)}) Tj ET\n");
                yTop -= titleH;
            }

            if (columns.Count > 0 && (slice.IsFirst || options.RepeatHeaders))
            {
                double hdrBottom = yTop - headerH;
                sb.Append(CultureInfo.InvariantCulture, $"0.94 0.95 0.96 rg {margin:0.##} {hdrBottom:0.##} {usableW:0.##} {headerH:0.##} re f\n");
                if (options.ShowGridLines)
                {
                    sb.Append(CultureInfo.InvariantCulture, $"0.78 0.8 0.84 RG 0.5 w {margin:0.##} {hdrBottom:0.##} {usableW:0.##} {headerH:0.##} re S\n");
                }
                double x = margin;
                for (int c = 0; c < columns.Count; c++)
                {
                    double cw = colWidths[c];
                    string text = TruncateToFit(columns[c].Header, cw - 6.0, fontSize);
                    double tx = AlignTextX(x, cw, text, fontSize, columns[c].EffectiveAlign);
                    double ty = hdrBottom + (headerH - fontSize) * 0.5 + 1.0;
                    sb.Append("BT /F2 ");
                    sb.Append(CultureInfo.InvariantCulture, $"{fontSize:0.##} Tf 0.12 0.14 0.18 rg {tx:0.##} {ty:0.##} Td ({EscapePdfLiteral(text)}) Tj ET\n");
                    if (options.ShowGridLines && c > 0)
                    {
                        sb.Append(CultureInfo.InvariantCulture, $"{x:0.##} {hdrBottom:0.##} m {x:0.##} {yTop:0.##} l S\n");
                    }
                    x += cw;
                }
                yTop = hdrBottom;
            }

            for (int r = 0; r < slice.Count; r++)
            {
                DataGridRow row = rows[slice.Start + r];
                double rBottom = yTop - rowH;
                if (r % 2 == 1)
                {
                    sb.Append(CultureInfo.InvariantCulture, $"0.98 0.985 0.99 rg {margin:0.##} {rBottom:0.##} {usableW:0.##} {rowH:0.##} re f\n");
                }
                if (options.ShowGridLines)
                {
                    sb.Append(CultureInfo.InvariantCulture, $"0.86 0.88 0.91 RG 0.35 w {margin:0.##} {rBottom:0.##} m {margin + usableW:0.##} {rBottom:0.##} l S\n");
                }

                double x = margin;
                for (int c = 0; c < columns.Count; c++)
                {
                    DataGridColumn col = columns[c];
                    double cw = colWidths[c];
                    string raw = store.GetFormattedValue(row.Id, col.Key, culture);
                    string text = TruncateToFit(raw, cw - 6.0, fontSize);
                    double tx = AlignTextX(x, cw, text, fontSize, col.EffectiveAlign);
                    double ty = rBottom + (rowH - fontSize) * 0.5 + 1.0;
                    sb.Append("BT /F1 ");
                    sb.Append(CultureInfo.InvariantCulture, $"{fontSize:0.##} Tf 0.18 0.2 0.24 rg {tx:0.##} {ty:0.##} Td ({EscapePdfLiteral(text)}) Tj ET\n");
                    x += cw;
                }
                yTop = rBottom;
            }

            if (slice.IncludeTotals && totals is not null)
            {
                double tBottom = Math.Max(margin + footerReserve, yTop - rowH);
                sb.Append(CultureInfo.InvariantCulture, $"0.93 0.94 0.96 rg {margin:0.##} {tBottom:0.##} {usableW:0.##} {rowH:0.##} re f\n");
                double x = margin;
                for (int c = 0; c < columns.Count; c++)
                {
                    DataGridColumn col = columns[c];
                    double cw = colWidths[c];
                    string text = string.Empty;
                    if (totals.TryGetValue(col.Key, out decimal? aggVal) && aggVal.HasValue)
                    {
                        DataGridAggregate aggKind = col.Aggregate != DataGridAggregate.None
                            ? col.Aggregate
                            : DataGridAggregates.DefaultFor(col.ColumnType);
                        text = DataGridValueFormat.FormatAggregate(aggVal.Value, col, aggKind, culture);
                    }
                    else if (c == 0)
                    {
                        text = $"Total ({rows.Count})";
                    }
                    if (text.Length > 0)
                    {
                        string fit = TruncateToFit(text, cw - 6.0, fontSize);
                        double tx = AlignTextX(x, cw, fit, fontSize, col.EffectiveAlign);
                        double ty = tBottom + (rowH - fontSize) * 0.5 + 1.0;
                        sb.Append("BT /F2 ");
                        sb.Append(CultureInfo.InvariantCulture, $"{fontSize:0.##} Tf 0.08 0.1 0.14 rg {tx:0.##} {ty:0.##} Td ({EscapePdfLiteral(fit)}) Tj ET\n");
                    }
                    x += cw;
                }
            }

            if (options.ShowPageNumbers)
            {
                string pageLbl = FormattableString.Invariant($"Page {p + 1} of {pageSlices.Count}");
                double py = margin * 0.5;
                double px = pageW - margin - pageLbl.Length * 3.8;
                sb.Append("BT /F1 7.5 Tf 0.45 0.48 0.52 rg ");
                sb.Append(CultureInfo.InvariantCulture, $"{px:0.##} {py:0.##} Td ({EscapePdfLiteral(pageLbl)}) Tj ET\n");
            }

            pageStreams.Add(sb.ToString());
        }

        // Write PDF 1.4 objects with exact xref byte offsets
        Encoding latin = Encoding.Latin1;
        var offsets = new List<long> { 0 };
        void WriteRaw(string s)
        {
            byte[] b = latin.GetBytes(s);
            stream.Write(b, 0, b.Length);
        }

        WriteRaw("%PDF-1.4\n%\xE2\xE3\xCF\xD3\n");

        // Object 1: Catalog, Object 2: Pages, Object 3: Font F1 (Helvetica), Object 4: Font F2 (Helvetica-Bold)
        int firstPageObjId = 5;
        var pageObjIds = new int[pageStreams.Count];
        for (int i = 0; i < pageStreams.Count; i++) pageObjIds[i] = firstPageObjId + i * 2;

        // 1: Catalog
        offsets.Add(stream.Position);
        WriteRaw("1 0 obj\n<< /Type /Catalog /Pages 2 0 R >>\nendobj\n");

        // 2: Pages
        offsets.Add(stream.Position);
        WriteRaw("2 0 obj\n<< /Type /Pages /Kids [");
        for (int i = 0; i < pageObjIds.Length; i++)
        {
            if (i > 0) WriteRaw(" ");
            WriteRaw(string.Format(CultureInfo.InvariantCulture, "{0} 0 R", pageObjIds[i]));
        }
        WriteRaw(string.Format(CultureInfo.InvariantCulture, "] /Count {0} >>\nendobj\n", pageObjIds.Length));

        // 3: Helvetica
        offsets.Add(stream.Position);
        WriteRaw("3 0 obj\n<< /Type /Font /Subtype /Type1 /BaseFont /Helvetica /Encoding /WinAnsiEncoding >>\nendobj\n");

        // 4: Helvetica-Bold
        offsets.Add(stream.Position);
        WriteRaw("4 0 obj\n<< /Type /Font /Subtype /Type1 /BaseFont /Helvetica-Bold /Encoding /WinAnsiEncoding >>\nendobj\n");

        // Pages & Content streams
        for (int i = 0; i < pageStreams.Count; i++)
        {
            int pageId = pageObjIds[i];
            int contentId = pageId + 1;
            byte[] contentBytes = latin.GetBytes(pageStreams[i]);

            offsets.Add(stream.Position);
            WriteRaw(string.Format(CultureInfo.InvariantCulture,
                "{0} 0 obj\n<< /Type /Page /Parent 2 0 R /MediaBox [0 0 {1:0.##} {2:0.##}] " +
                "/Resources << /Font << /F1 3 0 R /F2 4 0 R >> >> /Contents {3} 0 R >>\nendobj\n",
                pageId, pageW, pageH, contentId));

            offsets.Add(stream.Position);
            WriteRaw(string.Format(CultureInfo.InvariantCulture, "{0} 0 obj\n<< /Length {1} >>\nstream\n", contentId, contentBytes.Length));
            stream.Write(contentBytes, 0, contentBytes.Length);
            WriteRaw("\nendstream\nendobj\n");
        }

        long xrefStart = stream.Position;
        WriteRaw(string.Format(CultureInfo.InvariantCulture, "xref\n0 {0}\n", offsets.Count));
        WriteRaw("0000000000 65535 f \n");
        for (int i = 1; i < offsets.Count; i++)
        {
            WriteRaw(string.Format(CultureInfo.InvariantCulture, "{0:D10} 00000 n \n", offsets[i]));
        }

        WriteRaw(string.Format(CultureInfo.InvariantCulture,
            "trailer\n<< /Size {0} /Root 1 0 R >>\nstartxref\n{1}\n%%EOF\n", offsets.Count, xrefStart));
    }

    private static double AlignTextX(double cellX, double cellW, string text, double fontSize, DataGridAlign align)
    {
        double estWidth = text.Length * fontSize * 0.52;
        return align switch
        {
            DataGridAlign.Right => Math.Max(cellX + 3.0, cellX + cellW - 3.0 - estWidth),
            DataGridAlign.Center => Math.Max(cellX + 3.0, cellX + (cellW - estWidth) * 0.5),
            _ => cellX + 3.0,
        };
    }

    private static string TruncateToFit(string text, double maxW, double fontSize)
    {
        if (string.IsNullOrEmpty(text)) return string.Empty;
        int maxChars = Math.Max(1, (int)Math.Floor(maxW / Math.Max(3.0, fontSize * 0.52)));
        string clean = text.Replace("\r", " ", StringComparison.Ordinal).Replace("\n", " ", StringComparison.Ordinal);
        return clean.Length <= maxChars ? clean : (maxChars > 2 ? clean[..(maxChars - 1)] + "." : clean[..maxChars]);
    }

    private static string EscapePdfLiteral(string text)
    {
        var sb = new StringBuilder(text.Length);
        for (int i = 0; i < text.Length; i++)
        {
            char ch = text[i];
            if (ch == '\\') sb.Append("\\\\");
            else if (ch == '(') sb.Append("\\(");
            else if (ch == ')') sb.Append("\\)");
            else if (ch >= 32 && ch <= 126) sb.Append(ch);
            else if (ch >= 160 && ch <= 255) sb.Append(ch);
            else sb.Append('?');
        }
        return sb.ToString();
    }
}
