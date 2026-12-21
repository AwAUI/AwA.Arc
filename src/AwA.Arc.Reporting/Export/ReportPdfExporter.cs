using System;
using System.Buffers.Binary;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Text;

namespace AwA.Arc.Reporting;

/// <summary>Options controlling <see cref="ReportPdfExporter"/> output.</summary>
public sealed class ReportPdfExportOptions
{
    /// <summary>Overrides whether a template's pre-printed background form guide image is embedded.</summary>
    public bool? IncludeBackgroundForm { get; init; }

    /// <summary>Overrides whether calibration crosshairs are drawn on pages.</summary>
    public bool? IncludeCalibrationCrosshairs { get; init; }
}

/// <summary>
/// Zero-dependency pure-C# PDF 1.4 multi-page vector writer for <see cref="RenderedReport"/>.
/// Renders vector rectangles, rounded rectangles, solid/dashed lines, checkboxes, 1D/2D barcodes,
/// aligned/wrapped text, embedded PNG (via pure-.NET <see cref="ZLibStream"/>) and JPEG images,
/// optional 套打 background form overlay, calibration crosshairs, and exact xref byte offsets.
/// </summary>
public static class ReportPdfExporter
{
    public static byte[] Export(RenderedReport report, ReportPdfExportOptions? options = null)
    {
        using var ms = new MemoryStream();
        Write(ms, report, options);
        return ms.ToArray();
    }

    public static void Write(Stream stream, RenderedReport report, ReportPdfExportOptions? options = null)
    {
        ArgumentNullException.ThrowIfNull(stream);
        ArgumentNullException.ThrowIfNull(report);

        options ??= new ReportPdfExportOptions();
        var writer = new PdfBuilder();

        // Reserve fixed object IDs: 1 = Catalog, 2 = Pages, 3..6 = Standard Type1 Helvetica fonts
        int catalogId = writer.ReserveObject();
        int pagesId = writer.ReserveObject();
        int fRegular = writer.ReserveObject();
        int fBold = writer.ReserveObject();
        int fItalic = writer.ReserveObject();
        int fBoldItalic = writer.ReserveObject();

        // Deduplicate embedded images across pages by content hash/length.
        var imageCache = new Dictionary<string, PdfImageRef>(StringComparer.Ordinal);
        int nextImageNum = 1;

        PdfImageRef? RegisterImage(byte[]? bytes, string? cacheKey)
        {
            if (bytes is null || bytes.Length == 0) return null;
            string key = cacheKey ?? Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(bytes));
            if (imageCache.TryGetValue(key, out PdfImageRef? existing)) return existing;

            if (!TryDecodeImageForPdf(bytes, out DecodedPdfImage? decoded) || decoded is null)
            {
                return null;
            }

            int smaskId = 0;
            if (decoded.AlphaZlib is { Length: > 0 } alpha)
            {
                smaskId = writer.ReserveObject();
                var smaskDict = string.Format(
                    CultureInfo.InvariantCulture,
                    "<< /Type /XObject /Subtype /Image /Width {0} /Height {1} /ColorSpace /DeviceGray /BitsPerComponent 8 /Filter /FlateDecode /Length {2} >>",
                    decoded.Width, decoded.Height, alpha.Length);
                writer.SetStreamObject(smaskId, smaskDict, alpha);
            }

            int imgObjId = writer.ReserveObject();
            string filter = decoded.IsJpeg ? "/DCTDecode" : "/FlateDecode";
            string colorSpace = decoded.Components == 1 ? "/DeviceGray" : "/DeviceRGB";
            string smaskEntry = smaskId > 0 ? string.Format(CultureInfo.InvariantCulture, " /SMask {0} 0 R", smaskId) : string.Empty;
            var imgDict = string.Format(
                CultureInfo.InvariantCulture,
                "<< /Type /XObject /Subtype /Image /Width {0} /Height {1} /ColorSpace {2} /BitsPerComponent 8 /Filter {3}{4} /Length {5} >>",
                decoded.Width, decoded.Height, colorSpace, filter, smaskEntry, decoded.Data.Length);
            writer.SetStreamObject(imgObjId, imgDict, decoded.Data);

            var imgRef = new PdfImageRef($"Im{nextImageNum++}", imgObjId);
            imageCache[key] = imgRef;
            return imgRef;
        }

        // Build each page
        var pageIds = new List<int>(report.Pages.Count);
        for (int p = 0; p < report.Pages.Count; p++)
        {
            RenderedPage page = report.Pages[p];
            double pageWPt = ReportUnits.MmToPt(page.WidthMm);
            double pageHPt = ReportUnits.MmToPt(page.HeightMm);
            var sb = new StringBuilder(4096);
            var pageImages = new List<PdfImageRef>();

            void UseImage(PdfImageRef img)
            {
                if (!pageImages.Contains(img)) pageImages.Add(img);
            }

            // Optional 套打 background form image
            RenderedBackgroundForm? bg = page.BackgroundForm ?? report.BackgroundForm;
            bool drawBg = bg is not null
                          && (options.IncludeBackgroundForm ?? (report.CalibrationPreview ? bg.ShowOnPreview : bg.ShowOnPrint));
            if (drawBg && bg?.Bytes is { Length: > 0 })
            {
                PdfImageRef? bgRef = RegisterImage(bg.Bytes, bg.Base64);
                if (bgRef is not null)
                {
                    UseImage(bgRef);
                    sb.Append(CultureInfo.InvariantCulture, $"q {pageWPt:0.##} 0 0 {pageHPt:0.##} 0 0 cm /{bgRef.Name} Do Q\n");
                }
            }

            // Optional calibration crosshairs
            bool drawCrosshairs = options.IncludeCalibrationCrosshairs ?? page.HasCalibrationCrosshairs;
            if (drawCrosshairs)
            {
                DrawCrosshairs(sb, page.WidthMm, page.HeightMm);
            }

            // Primitives
            foreach (RenderedPrimitive prim in page.Primitives)
            {
                switch (prim)
                {
                    case RenderedRect rect:
                        DrawRect(sb, page.HeightMm, rect);
                        break;
                    case RenderedLine line:
                        DrawLine(sb, page.HeightMm, line);
                        break;
                    case RenderedCheckBox cb:
                        DrawCheckBox(sb, page.HeightMm, cb);
                        break;
                    case RenderedBarcode bc:
                        DrawBarcode(sb, page.HeightMm, bc);
                        break;
                    case RenderedImage img:
                    {
                        PdfImageRef? imgRef = RegisterImage(img.ImageBytes, img.ImageBase64);
                        if (imgRef is not null)
                        {
                            UseImage(imgRef);
                            double xPt = ReportUnits.MmToPt(img.XMm);
                            double hPt = ReportUnits.MmToPt(Math.Max(0.1, img.HeightMm));
                            double wPt = ReportUnits.MmToPt(Math.Max(0.1, img.WidthMm));
                            double yPt = ReportUnits.MmToPt(page.HeightMm - img.YMm - img.HeightMm);
                            sb.Append(CultureInfo.InvariantCulture, $"q {wPt:0.##} 0 0 {hPt:0.##} {xPt:0.##} {yPt:0.##} cm /{imgRef.Name} Do Q\n");
                        }
                        else
                        {
                            DrawRect(sb, page.HeightMm, new RenderedRect(
                                img.BandKind, img.ElementId, img.XMm, img.YMm, img.WidthMm, img.HeightMm,
                                "#F8FAFC", "#94A3B8", 0.25));
                            if (!string.IsNullOrEmpty(img.Label))
                            {
                                DrawText(sb, page.HeightMm, new RenderedText(
                                    img.BandKind, img.ElementId, img.XMm, img.YMm, img.WidthMm, img.HeightMm,
                                    img.Label, fontSizePt: 7.5, foregroundColor: "#64748B", align: ReportHorizontalAlign.Center));
                            }
                        }
                        break;
                    }
                    case RenderedText text:
                        DrawText(sb, page.HeightMm, text);
                        break;
                }
            }

            int contentId = writer.ReserveObject();
            byte[] contentBytes = Encoding.Latin1.GetBytes(sb.ToString());
            writer.SetStreamObject(contentId, string.Format(CultureInfo.InvariantCulture, "<< /Length {0} >>", contentBytes.Length), contentBytes);

            int pageId = writer.ReserveObject();
            var res = new StringBuilder("<< /Font << /F1 ");
            res.Append(CultureInfo.InvariantCulture, $"{fRegular} 0 R /F2 {fBold} 0 R /F3 {fItalic} 0 R /F4 {fBoldItalic} 0 R >>");
            if (pageImages.Count > 0)
            {
                res.Append(" /XObject <<");
                foreach (PdfImageRef imgRef in pageImages)
                {
                    res.Append(CultureInfo.InvariantCulture, $" /{imgRef.Name} {imgRef.ObjectId} 0 R");
                }
                res.Append(" >>");
            }
            res.Append(" >>");

            writer.SetStringObject(pageId, string.Format(
                CultureInfo.InvariantCulture,
                "<< /Type /Page /Parent {0} 0 R /MediaBox [0 0 {1:0.##} {2:0.##}] /Resources {3} /Contents {4} 0 R >>",
                pagesId, pageWPt, pageHPt, res, contentId));
            pageIds.Add(pageId);
        }

        // Handle empty report gracefully (1 blank page)
        if (pageIds.Count == 0)
        {
            (double wPt, double hPt) = report.PageSettings.GetDimensionsPt();
            int emptyContentId = writer.ReserveObject();
            writer.SetStreamObject(emptyContentId, "<< /Length 0 >>", []);
            int emptyPageId = writer.ReserveObject();
            writer.SetStringObject(emptyPageId, string.Format(
                CultureInfo.InvariantCulture,
                "<< /Type /Page /Parent {0} 0 R /MediaBox [0 0 {1:0.##} {2:0.##}] /Resources << /Font << /F1 {3} 0 R >> >> /Contents {4} 0 R >>",
                pagesId, wPt, hPt, fRegular, emptyContentId));
            pageIds.Add(emptyPageId);
        }

        // Populate reserved catalog, pages, and font objects
        writer.SetStringObject(catalogId, string.Format(CultureInfo.InvariantCulture, "<< /Type /Catalog /Pages {0} 0 R >>", pagesId));
        var kids = new StringBuilder();
        for (int i = 0; i < pageIds.Count; i++)
        {
            if (i > 0) kids.Append(' ');
            kids.Append(CultureInfo.InvariantCulture, $"{pageIds[i]} 0 R");
        }
        writer.SetStringObject(pagesId, string.Format(CultureInfo.InvariantCulture, "<< /Type /Pages /Kids [{0}] /Count {1} >>", kids, pageIds.Count));
        writer.SetStringObject(fRegular, "<< /Type /Font /Subtype /Type1 /BaseFont /Helvetica /Encoding /WinAnsiEncoding >>");
        writer.SetStringObject(fBold, "<< /Type /Font /Subtype /Type1 /BaseFont /Helvetica-Bold /Encoding /WinAnsiEncoding >>");
        writer.SetStringObject(fItalic, "<< /Type /Font /Subtype /Type1 /BaseFont /Helvetica-Oblique /Encoding /WinAnsiEncoding >>");
        writer.SetStringObject(fBoldItalic, "<< /Type /Font /Subtype /Type1 /BaseFont /Helvetica-BoldOblique /Encoding /WinAnsiEncoding >>");

        writer.WriteTo(stream, catalogId);
    }

    // ------------------------------------------------------------------ Drawing helpers

    private static void DrawCrosshairs(StringBuilder sb, double pageWidthMm, double pageHeightMm)
    {
        double w = ReportUnits.MmToPt(pageWidthMm);
        double h = ReportUnits.MmToPt(pageHeightMm);
        double off = ReportUnits.MmToPt(5.0);
        double arm = ReportUnits.MmToPt(4.0);
        sb.Append("q 0.85 0.2 0.2 RG 0.5 w\n");

        void Mark(double cx, double cy)
        {
            sb.Append(CultureInfo.InvariantCulture, $"{cx - arm:0.##} {cy:0.##} m {cx + arm:0.##} {cy:0.##} l S\n");
            sb.Append(CultureInfo.InvariantCulture, $"{cx:0.##} {cy - arm:0.##} m {cx:0.##} {cy + arm:0.##} l S\n");
        }

        Mark(off, off);
        Mark(w - off, off);
        Mark(off, h - off);
        Mark(w - off, h - off);
        Mark(w * 0.5, h * 0.5);
        sb.Append("Q\n");
    }

    private static void DrawRect(StringBuilder sb, double pageHeightMm, RenderedRect r)
    {
        double x = ReportUnits.MmToPt(r.XMm);
        double y = ReportUnits.MmToPt(pageHeightMm - r.YMm - r.HeightMm);
        double w = ReportUnits.MmToPt(Math.Max(0.0, r.WidthMm));
        double h = ReportUnits.MmToPt(Math.Max(0.0, r.HeightMm));
        double rad = Math.Min(ReportUnits.MmToPt(Math.Max(0.0, r.CornerRadiusMm)), Math.Min(w, h) * 0.5);

        bool hasFill = !string.IsNullOrWhiteSpace(r.FillColor);
        bool hasStroke = !string.IsNullOrWhiteSpace(r.BorderColor) && r.BorderWidthMm > 0.0;
        if (!hasFill && !hasStroke) return;

        sb.Append("q ");
        if (hasFill)
        {
            (double fr, double fg, double fb) = ReportColorParser.ParseRgbUnit(r.FillColor, 1, 1, 1);
            sb.Append(CultureInfo.InvariantCulture, $"{fr:0.###} {fg:0.###} {fb:0.###} rg ");
        }
        if (hasStroke)
        {
            (double sr, double sg, double sb2) = ReportColorParser.ParseRgbUnit(r.BorderColor, 0.7, 0.75, 0.8);
            sb.Append(CultureInfo.InvariantCulture, $"{sr:0.###} {sg:0.###} {sb2:0.###} RG {ReportUnits.MmToPt(r.BorderWidthMm):0.##} w ");
        }

        if (rad > 0.2)
        {
            AppendRoundedRectPath(sb, x, y, w, h, rad);
        }
        else
        {
            sb.Append(CultureInfo.InvariantCulture, $"{x:0.##} {y:0.##} {w:0.##} {h:0.##} re ");
        }

        sb.Append(hasFill && hasStroke ? "B Q\n" : hasFill ? "f Q\n" : "S Q\n");
    }

    private static void AppendRoundedRectPath(StringBuilder sb, double x, double y, double w, double h, double r)
    {
        double k = r * 0.55228475;
        sb.Append(CultureInfo.InvariantCulture, $"{x + r:0.##} {y:0.##} m ");
        sb.Append(CultureInfo.InvariantCulture, $"{x + w - r:0.##} {y:0.##} l ");
        sb.Append(CultureInfo.InvariantCulture, $"{x + w - r + k:0.##} {y:0.##} {x + w:0.##} {y + r - k:0.##} {x + w:0.##} {y + r:0.##} c ");
        sb.Append(CultureInfo.InvariantCulture, $"{x + w:0.##} {y + h - r:0.##} l ");
        sb.Append(CultureInfo.InvariantCulture, $"{x + w:0.##} {y + h - r + k:0.##} {x + w - r + k:0.##} {y + h:0.##} {x + w - r:0.##} {y + h:0.##} c ");
        sb.Append(CultureInfo.InvariantCulture, $"{x + r:0.##} {y + h:0.##} l ");
        sb.Append(CultureInfo.InvariantCulture, $"{x + r - k:0.##} {y + h:0.##} {x:0.##} {y + h - r + k:0.##} {x:0.##} {y + h - r:0.##} c ");
        sb.Append(CultureInfo.InvariantCulture, $"{x:0.##} {y + r:0.##} l ");
        sb.Append(CultureInfo.InvariantCulture, $"{x:0.##} {y + r - k:0.##} {x + r - k:0.##} {y:0.##} {x + r:0.##} {y:0.##} c h ");
    }

    private static void DrawLine(StringBuilder sb, double pageHeightMm, RenderedLine line)
    {
        double x1 = ReportUnits.MmToPt(line.X1Mm);
        double y1 = ReportUnits.MmToPt(pageHeightMm - line.Y1Mm);
        double x2 = ReportUnits.MmToPt(line.X2Mm);
        double y2 = ReportUnits.MmToPt(pageHeightMm - line.Y2Mm);
        (double r, double g, double b) = ReportColorParser.ParseRgbUnit(line.Color);
        double w = Math.Max(0.2, ReportUnits.MmToPt(line.WidthMm));
        sb.Append("q ");
        sb.Append(CultureInfo.InvariantCulture, $"{r:0.###} {g:0.###} {b:0.###} RG {w:0.##} w ");
        if (line.Dashed) sb.Append("[3 2] 0 d ");
        sb.Append(CultureInfo.InvariantCulture, $"{x1:0.##} {y1:0.##} m {x2:0.##} {y2:0.##} l S Q\n");
    }

    private static void DrawCheckBox(StringBuilder sb, double pageHeightMm, RenderedCheckBox cb)
    {
        double boxSizeMm = Math.Min(4.2, Math.Max(2.8, Math.Min(cb.WidthMm, cb.HeightMm) * 0.72));
        double boxY = cb.YMm + (cb.HeightMm - boxSizeMm) * 0.5;
        double xPt = ReportUnits.MmToPt(cb.XMm);
        double yPt = ReportUnits.MmToPt(pageHeightMm - boxY - boxSizeMm);
        double sPt = ReportUnits.MmToPt(boxSizeMm);

        (double br, double bg, double bb) = ReportColorParser.ParseRgbUnit(cb.BorderColor);
        sb.Append(CultureInfo.InvariantCulture, $"q {br:0.###} {bg:0.###} {bb:0.###} RG {Math.Max(0.5, ReportUnits.MmToPt(cb.BorderWidthMm)):0.##} w 1 1 1 rg {xPt:0.##} {yPt:0.##} {sPt:0.##} {sPt:0.##} re B ");

        if (cb.IsChecked)
        {
            (double fr, double fg, double fb) = ReportColorParser.ParseRgbUnit(cb.ForegroundColor);
            sb.Append(CultureInfo.InvariantCulture,
                $"{fr:0.###} {fg:0.###} {fb:0.###} RG {Math.Max(0.8, sPt * 0.14):0.##} w " +
                $"{xPt + sPt * 0.2:0.##} {yPt + sPt * 0.52:0.##} m {xPt + sPt * 0.42:0.##} {yPt + sPt * 0.25:0.##} l {xPt + sPt * 0.82:0.##} {yPt + sPt * 0.78:0.##} l S ");
        }
        sb.Append("Q\n");

        if (!string.IsNullOrEmpty(cb.Label))
        {
            DrawText(sb, pageHeightMm, new RenderedText(
                cb.BandKind, cb.ElementId,
                cb.XMm + boxSizeMm + 1.5, cb.YMm,
                Math.Max(1.0, cb.WidthMm - boxSizeMm - 1.5), cb.HeightMm,
                cb.Label, fontSizePt: cb.FontSizePt, foregroundColor: cb.ForegroundColor,
                align: ReportHorizontalAlign.Left, verticalAlign: ReportVerticalAlign.Middle, paddingMm: 0.2));
        }
    }

    private static void DrawBarcode(StringBuilder sb, double pageHeightMm, RenderedBarcode bc)
    {
        double textReserveMm = bc.ShowText && !string.IsNullOrEmpty(bc.DisplayText) ? Math.Min(4.5, bc.HeightMm * 0.28) : 0.0;
        double codeH = Math.Max(2.0, bc.HeightMm - textReserveMm);

        // Background plate
        DrawRect(sb, pageHeightMm, new RenderedRect(
            bc.BandKind, bc.ElementId, bc.XMm, bc.YMm, bc.WidthMm, bc.HeightMm,
            bc.BackgroundColor, null, 0.0));

        if (bc.Modules is not null && bc.MatrixWidth > 0 && bc.MatrixHeight > 0)
        {
            (double fr, double fg, double fb) = ReportColorParser.ParseRgbUnit(bc.ForegroundColor);
            sb.Append(CultureInfo.InvariantCulture, $"q {fr:0.###} {fg:0.###} {fb:0.###} rg\n");

            if (bc.MatrixHeight == 1)
            {
                // 1D linear barcode — merge contiguous dark runs into crisp vector rects
                double modW = bc.WidthMm / bc.MatrixWidth;
                double yPt = ReportUnits.MmToPt(pageHeightMm - bc.YMm - codeH);
                double hPt = ReportUnits.MmToPt(codeH);
                int x = 0;
                while (x < bc.MatrixWidth)
                {
                    if (!bc.Modules[x]) { x++; continue; }
                    int start = x;
                    while (x < bc.MatrixWidth && bc.Modules[x]) x++;
                    double xPt = ReportUnits.MmToPt(bc.XMm + start * modW);
                    double wPt = ReportUnits.MmToPt((x - start) * modW);
                    sb.Append(CultureInfo.InvariantCulture, $"{xPt:0.##} {yPt:0.##} {wPt:0.##} {hPt:0.##} re\n");
                }
            }
            else
            {
                // 2D QR / DataMatrix — square aspect centered inside box
                double side = Math.Min(bc.WidthMm, codeH);
                double ox = bc.XMm + (bc.WidthMm - side) * 0.5;
                double oy = bc.YMm + (codeH - side) * 0.5;
                double modW = side / bc.MatrixWidth;
                double modH = side / bc.MatrixHeight;
                for (int my = 0; my < bc.MatrixHeight; my++)
                {
                    int mx = 0;
                    double yPt = ReportUnits.MmToPt(pageHeightMm - (oy + (my + 1) * modH));
                    double hPt = ReportUnits.MmToPt(modH + 0.02);
                    while (mx < bc.MatrixWidth)
                    {
                        if (!bc.Modules[my * bc.MatrixWidth + mx]) { mx++; continue; }
                        int start = mx;
                        while (mx < bc.MatrixWidth && bc.Modules[my * bc.MatrixWidth + mx]) mx++;
                        double xPt = ReportUnits.MmToPt(ox + start * modW);
                        double wPt = ReportUnits.MmToPt((mx - start) * modW + 0.02);
                        sb.Append(CultureInfo.InvariantCulture, $"{xPt:0.##} {yPt:0.##} {wPt:0.##} {hPt:0.##} re\n");
                    }
                }
            }
            sb.Append("f Q\n");
        }
        else
        {
            DrawRect(sb, pageHeightMm, new RenderedRect(bc.BandKind, bc.ElementId, bc.XMm, bc.YMm, bc.WidthMm, codeH, null, "#CBD5E1", 0.2));
        }

        if (textReserveMm > 0.0)
        {
            DrawText(sb, pageHeightMm, new RenderedText(
                bc.BandKind, bc.ElementId, bc.XMm, bc.YMm + codeH, bc.WidthMm, textReserveMm,
                bc.DisplayText, fontSizePt: 7.0, foregroundColor: bc.ForegroundColor,
                align: ReportHorizontalAlign.Center, verticalAlign: ReportVerticalAlign.Middle, paddingMm: 0.2, wordWrap: false));
        }
    }

    private static void DrawText(StringBuilder sb, double pageHeightMm, RenderedText t)
    {
        if (!string.IsNullOrWhiteSpace(t.BackgroundColor) || (!string.IsNullOrWhiteSpace(t.BorderColor) && t.BorderWidthMm > 0))
        {
            DrawRect(sb, pageHeightMm, new RenderedRect(
                t.BandKind, t.ElementId, t.XMm, t.YMm, t.WidthMm, t.HeightMm,
                t.BackgroundColor, t.BorderColor, t.BorderWidthMm));
        }

        if (string.IsNullOrEmpty(t.Text)) return;

        string fontTag = (t.Bold, t.Italic) switch
        {
            (true, true) => "/F4",
            (true, false) => "/F2",
            (false, true) => "/F3",
            _ => "/F1",
        };

        double fontSize = Math.Clamp(t.FontSizePt, 4.0, 72.0);
        double xPt = ReportUnits.MmToPt(t.XMm + t.PaddingMm);
        double wPt = Math.Max(4.0, ReportUnits.MmToPt(t.WidthMm - t.PaddingMm * 2.0));
        double hPt = ReportUnits.MmToPt(t.HeightMm);
        double topPt = ReportUnits.MmToPt(pageHeightMm - t.YMm);
        double lineH = fontSize * 1.22;

        List<string> lines = t.WordWrap ? WrapText(t.Text, wPt, fontSize) : [t.Text.Replace('\r', ' ').Replace('\n', ' ')];
        double totalTextH = lines.Count * lineH;
        double startY = t.VerticalAlign switch
        {
            ReportVerticalAlign.Top => topPt - fontSize - ReportUnits.MmToPt(Math.Max(0.2, t.PaddingMm * 0.5)),
            ReportVerticalAlign.Bottom => (topPt - hPt) + (totalTextH - fontSize) + ReportUnits.MmToPt(Math.Max(0.2, t.PaddingMm * 0.5)),
            _ => topPt - (hPt - totalTextH) * 0.5 - fontSize * 0.92,
        };

        (double r, double g, double b) = ReportColorParser.ParseRgbUnit(t.ForegroundColor);
        sb.Append(CultureInfo.InvariantCulture, $"q {r:0.###} {g:0.###} {b:0.###} rg\n");

        for (int i = 0; i < lines.Count; i++)
        {
            string line = lines[i];
            double estW = line.Length * fontSize * 0.52;
            double lx = t.Align switch
            {
                ReportHorizontalAlign.Right => xPt + Math.Max(0.0, wPt - estW),
                ReportHorizontalAlign.Center => xPt + Math.Max(0.0, (wPt - estW) * 0.5),
                _ => xPt,
            };
            double ly = startY - i * lineH;
            sb.Append(CultureInfo.InvariantCulture, $"BT {fontTag} {fontSize:0.##} Tf {lx:0.##} {ly:0.##} Td ({EscapePdfLiteral(line)}) Tj ET\n");

            if (t.Underline && line.Length > 0)
            {
                sb.Append(CultureInfo.InvariantCulture, $"{r:0.###} {g:0.###} {b:0.###} RG 0.5 w {lx:0.##} {ly - 1.2:0.##} m {lx + Math.Min(wPt, estW):0.##} {ly - 1.2:0.##} l S\n");
            }
        }
        sb.Append("Q\n");
    }

    private static List<string> WrapText(string text, double maxWidthPt, double fontSizePt)
    {
        var result = new List<string>();
        int maxChars = Math.Max(1, (int)Math.Floor(maxWidthPt / Math.Max(2.5, fontSizePt * 0.52)));
        string[] paragraphs = text.Replace("\r\n", "\n", StringComparison.Ordinal).Split('\n');
        foreach (string para in paragraphs)
        {
            if (para.Length <= maxChars)
            {
                result.Add(para);
                continue;
            }
            string[] words = para.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            if (words.Length == 0)
            {
                result.Add(string.Empty);
                continue;
            }
            var cur = new StringBuilder();
            foreach (string word in words)
            {
                if (cur.Length == 0)
                {
                    cur.Append(word);
                }
                else if (cur.Length + 1 + word.Length <= maxChars)
                {
                    cur.Append(' ').Append(word);
                }
                else
                {
                    result.Add(cur.ToString());
                    cur.Clear();
                    cur.Append(word);
                }
            }
            if (cur.Length > 0) result.Add(cur.ToString());
        }
        return result;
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
            else if (ch is >= (char)32 and <= (char)126) sb.Append(ch);
            else if (ch is >= (char)160 and <= (char)255) sb.Append(ch);
            else sb.Append('?');
        }
        return sb.ToString();
    }

    // ------------------------------------------------------------------ Pure-C# PNG/JPEG image decoder

    private sealed record PdfImageRef(string Name, int ObjectId);
    private sealed record DecodedPdfImage(int Width, int Height, int Components, bool IsJpeg, byte[] Data, byte[]? AlphaZlib);

    private static bool TryDecodeImageForPdf(byte[] bytes, out DecodedPdfImage? image)
    {
        image = null;
        // JPEG magic bytes FF D8 FF -> direct /DCTDecode pass-through
        if (bytes.Length >= 10 && bytes[0] == 0xFF && bytes[1] == 0xD8 && bytes[2] == 0xFF)
        {
            if (TryReadJpegDimensions(bytes, out int jw, out int jh, out int comps))
            {
                image = new DecodedPdfImage(jw, jh, comps == 1 ? 1 : 3, IsJpeg: true, bytes, null);
                return true;
            }
            return false;
        }

        // PNG signature -> pure-C# IHDR + IDAT decode via ZLibStream
        if (bytes.Length >= 33
            && bytes[0] == 0x89 && bytes[1] == 0x50 && bytes[2] == 0x4E && bytes[3] == 0x47
            && bytes[4] == 0x0D && bytes[5] == 0x0A && bytes[6] == 0x1A && bytes[7] == 0x0A)
        {
            return TryDecodePng(bytes, out image);
        }

        return false;
    }

    private static bool TryReadJpegDimensions(byte[] bytes, out int width, out int height, out int components)
    {
        width = 0;
        height = 0;
        components = 3;
        int pos = 2;
        while (pos + 9 < bytes.Length)
        {
            if (bytes[pos] != 0xFF) { pos++; continue; }
            byte marker = bytes[pos + 1];
            pos += 2;
            if (marker is 0xD8 or 0xD9 or 0x01 || marker is >= 0xD0 and <= 0xD7) continue;
            if (pos + 2 > bytes.Length) return false;
            int segLen = BinaryPrimitives.ReadUInt16BigEndian(bytes.AsSpan(pos, 2));
            if (segLen < 2 || pos + segLen > bytes.Length) return false;
            if (marker is 0xC0 or 0xC1 or 0xC2)
            {
                height = BinaryPrimitives.ReadUInt16BigEndian(bytes.AsSpan(pos + 3, 2));
                width = BinaryPrimitives.ReadUInt16BigEndian(bytes.AsSpan(pos + 5, 2));
                components = bytes[pos + 7];
                return width > 0 && height > 0;
            }
            pos += segLen;
        }
        return false;
    }

    private static bool TryDecodePng(byte[] bytes, out DecodedPdfImage? image)
    {
        image = null;
        int width = 0, height = 0;
        byte bitDepth = 0, colorType = 0, interlace = 0;
        using var idat = new MemoryStream();

        int pos = 8;
        while (pos + 12 <= bytes.Length)
        {
            int len = BinaryPrimitives.ReadInt32BigEndian(bytes.AsSpan(pos, 4));
            if (len < 0 || pos + 12 + len > bytes.Length) return false;
            ReadOnlySpan<byte> chunkType = bytes.AsSpan(pos + 4, 4);
            ReadOnlySpan<byte> data = bytes.AsSpan(pos + 8, len);

            if (chunkType.SequenceEqual("IHDR"u8) && len >= 13)
            {
                width = BinaryPrimitives.ReadInt32BigEndian(data[0..4]);
                height = BinaryPrimitives.ReadInt32BigEndian(data[4..8]);
                bitDepth = data[8];
                colorType = data[9];
                interlace = data[12];
            }
            else if (chunkType.SequenceEqual("IDAT"u8))
            {
                idat.Write(data);
            }
            else if (chunkType.SequenceEqual("IEND"u8))
            {
                break;
            }

            pos += 12 + len;
        }

        // Support 8-bit non-interlaced Gray (0), RGB (2), Gray+Alpha (4), RGBA (6).
        if (width <= 0 || height <= 0 || bitDepth != 8 || interlace != 0) return false;
        int bpp = colorType switch { 0 => 1, 2 => 3, 4 => 2, 6 => 4, _ => 0 };
        if (bpp == 0 || idat.Length == 0) return false;

        int stride = checked(width * bpp);
        byte[] raw = new byte[checked((stride + 1) * height)];
        try
        {
            idat.Position = 0;
            using var z = new ZLibStream(idat, CompressionMode.Decompress);
            int totalRead = 0;
            while (totalRead < raw.Length)
            {
                int n = z.Read(raw, totalRead, raw.Length - totalRead);
                if (n == 0) break;
                totalRead += n;
            }
            if (totalRead < raw.Length) return false;
        }
        catch
        {
            return false;
        }

        // Unfilter PNG scanlines (None, Sub, Up, Average, Paeth)
        byte[] pixels = new byte[checked(stride * height)];
        for (int y = 0; y < height; y++)
        {
            byte filter = raw[y * (stride + 1)];
            int src = y * (stride + 1) + 1;
            int dst = y * stride;
            for (int x = 0; x < stride; x++)
            {
                byte cur = raw[src + x];
                byte left = x >= bpp ? pixels[dst + x - bpp] : (byte)0;
                byte up = y > 0 ? pixels[dst - stride + x] : (byte)0;
                byte upLeft = (y > 0 && x >= bpp) ? pixels[dst - stride + x - bpp] : (byte)0;
                pixels[dst + x] = filter switch
                {
                    0 => cur,
                    1 => (byte)(cur + left),
                    2 => (byte)(cur + up),
                    3 => (byte)(cur + ((left + up) >> 1)),
                    4 => (byte)(cur + Paeth(left, up, upLeft)),
                    _ => cur,
                };
            }
        }

        int outComps = colorType is 0 or 4 ? 1 : 3;
        bool hasAlpha = colorType is 4 or 6;
        byte[] colorBytes = new byte[checked(width * height * outComps)];
        byte[]? alphaBytes = hasAlpha ? new byte[checked(width * height)] : null;

        int pixelCount = width * height;
        for (int i = 0; i < pixelCount; i++)
        {
            if (colorType == 0)
            {
                colorBytes[i] = pixels[i];
            }
            else if (colorType == 2)
            {
                colorBytes[i * 3] = pixels[i * 3];
                colorBytes[i * 3 + 1] = pixels[i * 3 + 1];
                colorBytes[i * 3 + 2] = pixels[i * 3 + 2];
            }
            else if (colorType == 4)
            {
                colorBytes[i] = pixels[i * 2];
                alphaBytes![i] = pixels[i * 2 + 1];
            }
            else if (colorType == 6)
            {
                colorBytes[i * 3] = pixels[i * 4];
                colorBytes[i * 3 + 1] = pixels[i * 4 + 1];
                colorBytes[i * 3 + 2] = pixels[i * 4 + 2];
                alphaBytes![i] = pixels[i * 4 + 3];
            }
        }

        byte[] colorZlib = ZLibCompress(colorBytes);
        byte[]? alphaZlib = alphaBytes is not null ? ZLibCompress(alphaBytes) : null;
        image = new DecodedPdfImage(width, height, outComps, IsJpeg: false, colorZlib, alphaZlib);
        return true;
    }

    private static byte Paeth(byte a, byte b, byte c)
    {
        int p = a + b - c;
        int pa = Math.Abs(p - a);
        int pb = Math.Abs(p - b);
        int pc = Math.Abs(p - c);
        if (pa <= pb && pa <= pc) return a;
        if (pb <= pc) return b;
        return c;
    }

    private static byte[] ZLibCompress(byte[] data)
    {
        using var ms = new MemoryStream();
        using (var z = new ZLibStream(ms, CompressionLevel.Fastest, leaveOpen: true))
        {
            z.Write(data, 0, data.Length);
        }
        return ms.ToArray();
    }

    // ------------------------------------------------------------------ PDF Object Writer

    private sealed class PdfBuilder
    {
        private readonly List<(string Dict, byte[]? StreamData)> _objects = new();

        public int ReserveObject()
        {
            _objects.Add((string.Empty, null));
            return _objects.Count; // 1-based
        }

        public void SetStringObject(int id, string dict) => _objects[id - 1] = (dict, null);

        public void SetStreamObject(int id, string dict, byte[] streamData) => _objects[id - 1] = (dict, streamData);

        public void WriteTo(Stream stream, int rootId)
        {
            Encoding latin = Encoding.Latin1;
            long[] offsets = new long[_objects.Count + 1];
            void WriteAscii(string s)
            {
                byte[] b = latin.GetBytes(s);
                stream.Write(b, 0, b.Length);
            }

            WriteAscii("%PDF-1.4\n%\xE2\xE3\xCF\xD3\n");
            for (int i = 0; i < _objects.Count; i++)
            {
                offsets[i + 1] = stream.Position;
                (string dict, byte[]? data) = _objects[i];
                WriteAscii(string.Format(CultureInfo.InvariantCulture, "{0} 0 obj\n{1}\n", i + 1, dict));
                if (data is not null)
                {
                    WriteAscii("stream\n");
                    stream.Write(data, 0, data.Length);
                    WriteAscii("\nendstream\n");
                }
                WriteAscii("endobj\n");
            }

            long xrefStart = stream.Position;
            WriteAscii(string.Format(CultureInfo.InvariantCulture, "xref\n0 {0}\n", _objects.Count + 1));
            WriteAscii("0000000000 65535 f \n");
            for (int i = 1; i <= _objects.Count; i++)
            {
                WriteAscii(string.Format(CultureInfo.InvariantCulture, "{0:D10} 00000 n \n", offsets[i]));
            }
            WriteAscii(string.Format(
                CultureInfo.InvariantCulture,
                "trailer\n<< /Size {0} /Root {1} 0 R >>\nstartxref\n{2}\n%%EOF\n",
                _objects.Count + 1, rootId, xrefStart));
        }
    }
}
