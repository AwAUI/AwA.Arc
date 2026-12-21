using System;
using System.Globalization;
using System.Net;
using System.Text;

namespace AwA.Arc.Reporting;

/// <summary>Options controlling <see cref="ReportHtmlExporter"/> output.</summary>
public sealed class ReportHtmlExportOptions
{
    public bool? IncludeBackgroundForm { get; init; }
    public bool? IncludeCalibrationCrosshairs { get; init; }
}

/// <summary>
/// Semantic printable HTML5 exporter with <c>@page</c> CSS matching paper size, orientation, margins,
/// page-break rules, vector SVG barcodes/lines/checkboxes, and optional 套打 background form overlay.
/// </summary>
public static class ReportHtmlExporter
{
    public static string Export(RenderedReport report, ReportHtmlExportOptions? options = null)
    {
        ArgumentNullException.ThrowIfNull(report);
        options ??= new ReportHtmlExportOptions();

        (double pageW, double pageH) = report.PageSettings.GetDimensionsMm();
        string orientation = report.PageSettings.Orientation == ReportOrientation.Landscape ? "landscape" : "portrait";
        string title = WebUtility.HtmlEncode(string.IsNullOrWhiteSpace(report.Title) ? "Report" : report.Title);

        var sb = new StringBuilder(8192);
        sb.Append("<!DOCTYPE html>\n<html lang=\"en\">\n<head>\n<meta charset=\"utf-8\"/>\n");
        sb.Append(CultureInfo.InvariantCulture, $"<title>{title}</title>\n<style>\n");
        sb.Append(CultureInfo.InvariantCulture, $"@page {{ size: {pageW:0.##}mm {pageH:0.##}mm; margin: 0; }}\n");
        sb.Append("* { box-sizing: border-box; }\n");
        sb.Append("body { margin: 0; padding: 12px; background: #e2e8f0; font-family: Helvetica, Arial, sans-serif; color: #0f172a; }\n");
        sb.Append(".report-page { position: relative; background: #ffffff; margin: 0 auto 12px auto; overflow: hidden; box-shadow: 0 2px 10px rgba(15,23,42,.12); page-break-after: always; break-after: page; }\n");
        sb.Append(".report-page:last-child { page-break-after: auto; break-after: auto; }\n");
        sb.Append(".report-bg { position: absolute; inset: 0; width: 100%; height: 100%; object-fit: fill; pointer-events: none; }\n");
        sb.Append(".report-el { position: absolute; }\n");
        sb.Append("@media print { body { padding: 0; background: #ffffff; } .report-page { margin: 0; box-shadow: none; } }\n");
        sb.Append(CultureInfo.InvariantCulture, $"/* orientation: {orientation} */\n</style>\n</head>\n<body>\n");
        sb.Append(CultureInfo.InvariantCulture, $"<article role=\"document\" aria-label=\"{title}\">\n");

        for (int p = 0; p < report.Pages.Count; p++)
        {
            RenderedPage page = report.Pages[p];
            sb.Append(CultureInfo.InvariantCulture,
                $"<section class=\"report-page\" aria-label=\"Page {page.PageNumber} of {report.TotalPages}\" " +
                $"style=\"width:{page.WidthMm:0.##}mm;height:{page.HeightMm:0.##}mm;\">\n");

            RenderedBackgroundForm? bg = page.BackgroundForm ?? report.BackgroundForm;
            bool drawBg = bg is not null
                          && !string.IsNullOrWhiteSpace(bg.Base64)
                          && (options.IncludeBackgroundForm ?? (report.CalibrationPreview ? bg.ShowOnPreview : bg.ShowOnPrint));
            if (drawBg && bg is not null)
            {
                string src = bg.Base64!.StartsWith("data:", StringComparison.OrdinalIgnoreCase)
                    ? bg.Base64
                    : $"data:{bg.MimeType};base64,{bg.Base64}";
                sb.Append(CultureInfo.InvariantCulture,
                    $"<img class=\"report-bg\" src=\"{WebUtility.HtmlEncode(src)}\" alt=\"Background form\" style=\"opacity:{bg.Opacity:0.##};\"/>\n");
            }

            foreach (RenderedPrimitive prim in page.Primitives)
            {
                switch (prim)
                {
                    case RenderedRect r:
                    {
                        var style = new StringBuilder();
                        style.Append(CultureInfo.InvariantCulture, $"left:{r.XMm:0.##}mm;top:{r.YMm:0.##}mm;width:{r.WidthMm:0.##}mm;height:{r.HeightMm:0.##}mm;");
                        if (!string.IsNullOrWhiteSpace(r.FillColor)) style.Append("background:").Append(r.FillColor).Append(';');
                        if (!string.IsNullOrWhiteSpace(r.BorderColor) && r.BorderWidthMm > 0)
                            style.Append(CultureInfo.InvariantCulture, $"border:{r.BorderWidthMm:0.##}mm solid {r.BorderColor};");
                        if (r.CornerRadiusMm > 0) style.Append(CultureInfo.InvariantCulture, $"border-radius:{r.CornerRadiusMm:0.##}mm;");
                        sb.Append(CultureInfo.InvariantCulture, $"<div class=\"report-el\" style=\"{style}\"></div>\n");
                        break;
                    }
                    case RenderedLine line:
                    {
                        string dash = line.Dashed ? " stroke-dasharray=\"3 2\"" : string.Empty;
                        sb.Append(CultureInfo.InvariantCulture,
                            $"<svg class=\"report-el\" style=\"left:0;top:0;width:{page.WidthMm:0.##}mm;height:{page.HeightMm:0.##}mm;pointer-events:none;\" " +
                            $"viewBox=\"0 0 {page.WidthMm:0.##} {page.HeightMm:0.##}\">" +
                            $"<line x1=\"{line.X1Mm:0.##}\" y1=\"{line.Y1Mm:0.##}\" x2=\"{line.X2Mm:0.##}\" y2=\"{line.Y2Mm:0.##}\" " +
                            $"stroke=\"{WebUtility.HtmlEncode(line.Color)}\" stroke-width=\"{line.WidthMm:0.##}\"{dash}/></svg>\n");
                        break;
                    }
                    case RenderedText t:
                    {
                        string align = t.Align switch
                        {
                            ReportHorizontalAlign.Right => "right",
                            ReportHorizontalAlign.Center => "center",
                            _ => "left",
                        };
                        string justify = t.Align switch
                        {
                            ReportHorizontalAlign.Right => "flex-end",
                            ReportHorizontalAlign.Center => "center",
                            _ => "flex-start",
                        };
                        string vAlign = t.VerticalAlign switch
                        {
                            ReportVerticalAlign.Top => "flex-start",
                            ReportVerticalAlign.Bottom => "flex-end",
                            _ => "center",
                        };
                        var style = new StringBuilder();
                        style.Append(CultureInfo.InvariantCulture,
                            $"left:{t.XMm:0.##}mm;top:{t.YMm:0.##}mm;width:{t.WidthMm:0.##}mm;height:{t.HeightMm:0.##}mm;" +
                            $"display:flex;align-items:{vAlign};justify-content:{justify};text-align:{align};" +
                            $"padding:{t.PaddingMm:0.##}mm;font-family:{WebUtility.HtmlEncode(t.FontFamily)},Arial,sans-serif;" +
                            $"font-size:{t.FontSizePt:0.##}pt;color:{WebUtility.HtmlEncode(t.ForegroundColor)};overflow:hidden;");
                        if (t.Bold) style.Append("font-weight:700;");
                        if (t.Italic) style.Append("font-style:italic;");
                        if (t.Underline) style.Append("text-decoration:underline;");
                        if (!t.WordWrap) style.Append("white-space:nowrap;");
                        if (!string.IsNullOrWhiteSpace(t.BackgroundColor)) style.Append("background:").Append(WebUtility.HtmlEncode(t.BackgroundColor)).Append(';');
                        if (!string.IsNullOrWhiteSpace(t.BorderColor) && t.BorderWidthMm > 0)
                            style.Append(CultureInfo.InvariantCulture, $"border:{t.BorderWidthMm:0.##}mm solid {WebUtility.HtmlEncode(t.BorderColor)};");
                        sb.Append(CultureInfo.InvariantCulture, $"<div class=\"report-el\" style=\"{style}\">{WebUtility.HtmlEncode(t.Text)}</div>\n");
                        break;
                    }
                    case RenderedCheckBox cb:
                    {
                        double boxMm = Math.Min(4.2, Math.Max(2.8, Math.Min(cb.WidthMm, cb.HeightMm) * 0.72));
                        string checkSvg = cb.IsChecked
                            ? $"<svg viewBox=\"0 0 12 12\" style=\"width:100%;height:100%;\"><path d=\"M2 6.5L5 9.5L10 2.5\" fill=\"none\" stroke=\"{WebUtility.HtmlEncode(cb.ForegroundColor)}\" stroke-width=\"1.8\"/></svg>"
                            : string.Empty;
                        sb.Append(CultureInfo.InvariantCulture,
                            $"<div class=\"report-el\" style=\"left:{cb.XMm:0.##}mm;top:{cb.YMm:0.##}mm;width:{cb.WidthMm:0.##}mm;height:{cb.HeightMm:0.##}mm;display:flex;align-items:center;gap:1.5mm;font-size:{cb.FontSizePt:0.##}pt;color:{WebUtility.HtmlEncode(cb.ForegroundColor)};\">" +
                            $"<span style=\"display:inline-flex;width:{boxMm:0.##}mm;height:{boxMm:0.##}mm;border:{Math.Max(0.2, cb.BorderWidthMm):0.##}mm solid {WebUtility.HtmlEncode(cb.BorderColor)};background:#fff;\">{checkSvg}</span>" +
                            $"{WebUtility.HtmlEncode(cb.Label ?? string.Empty)}</div>\n");
                        break;
                    }
                    case RenderedImage img:
                    {
                        if (!string.IsNullOrWhiteSpace(img.ImageBase64))
                        {
                            string src = img.ImageBase64.StartsWith("data:", StringComparison.OrdinalIgnoreCase)
                                ? img.ImageBase64
                                : $"data:{img.MimeType};base64,{img.ImageBase64}";
                            string fit = img.PreserveAspectRatio ? "contain" : "fill";
                            sb.Append(CultureInfo.InvariantCulture,
                                $"<img class=\"report-el\" src=\"{WebUtility.HtmlEncode(src)}\" alt=\"{WebUtility.HtmlEncode(img.Label ?? "Image")}\" " +
                                $"style=\"left:{img.XMm:0.##}mm;top:{img.YMm:0.##}mm;width:{img.WidthMm:0.##}mm;height:{img.HeightMm:0.##}mm;object-fit:{fit};opacity:{img.Opacity:0.##};\"/>\n");
                        }
                        else
                        {
                            sb.Append(CultureInfo.InvariantCulture,
                                $"<div class=\"report-el\" style=\"left:{img.XMm:0.##}mm;top:{img.YMm:0.##}mm;width:{img.WidthMm:0.##}mm;height:{img.HeightMm:0.##}mm;border:0.25mm dashed #94a3b8;background:#f8fafc;display:flex;align-items:center;justify-content:center;font-size:7pt;color:#64748b;\">{WebUtility.HtmlEncode(img.Label ?? "Image")}</div>\n");
                        }
                        break;
                    }
                    case RenderedBarcode bc:
                    {
                        sb.Append(BuildBarcodeHtml(bc));
                        break;
                    }
                }
            }

            bool drawCrosshairs = options.IncludeCalibrationCrosshairs ?? page.HasCalibrationCrosshairs;
            if (drawCrosshairs)
            {
                sb.Append(BuildCrosshairsSvg(page.WidthMm, page.HeightMm));
            }

            sb.Append("</section>\n");
        }

        sb.Append("</article>\n</body>\n</html>\n");
        return sb.ToString();
    }

    private static string BuildBarcodeHtml(RenderedBarcode bc)
    {
        var sb = new StringBuilder();
        double textH = bc.ShowText && !string.IsNullOrEmpty(bc.DisplayText) ? Math.Min(4.5, bc.HeightMm * 0.28) : 0.0;
        double codeH = Math.Max(2.0, bc.HeightMm - textH);
        sb.Append(CultureInfo.InvariantCulture,
            $"<div class=\"report-el\" style=\"left:{bc.XMm:0.##}mm;top:{bc.YMm:0.##}mm;width:{bc.WidthMm:0.##}mm;height:{bc.HeightMm:0.##}mm;background:{WebUtility.HtmlEncode(bc.BackgroundColor)};display:flex;flex-direction:column;align-items:center;\">");
        if (bc.Modules is not null && bc.MatrixWidth > 0 && bc.MatrixHeight > 0)
        {
            string preserve = bc.MatrixHeight == 1 ? "none" : "xMidYMid meet";
            sb.Append(CultureInfo.InvariantCulture,
                $"<svg viewBox=\"0 0 {bc.MatrixWidth} {bc.MatrixHeight}\" preserveAspectRatio=\"{preserve}\" style=\"width:100%;height:{codeH:0.##}mm;display:block;\">");
            string fg = WebUtility.HtmlEncode(bc.ForegroundColor);
            for (int y = 0; y < bc.MatrixHeight; y++)
            {
                int x = 0;
                while (x < bc.MatrixWidth)
                {
                    if (!bc.Modules[y * bc.MatrixWidth + x]) { x++; continue; }
                    int start = x;
                    while (x < bc.MatrixWidth && bc.Modules[y * bc.MatrixWidth + x]) x++;
                    sb.Append(CultureInfo.InvariantCulture,
                        $"<rect x=\"{start}\" y=\"{y}\" width=\"{x - start}\" height=\"1\" fill=\"{fg}\"/>");
                }
            }
            sb.Append("</svg>");
        }
        if (textH > 0.0)
        {
            sb.Append(CultureInfo.InvariantCulture,
                $"<div style=\"height:{textH:0.##}mm;font-size:6.5pt;line-height:1;display:flex;align-items:center;color:{WebUtility.HtmlEncode(bc.ForegroundColor)};\">{WebUtility.HtmlEncode(bc.DisplayText)}</div>");
        }
        sb.Append("</div>\n");
        return sb.ToString();
    }

    private static string BuildCrosshairsSvg(double w, double h)
    {
        const double off = 5.0;
        const double arm = 4.0;
        var sb = new StringBuilder();
        sb.Append(CultureInfo.InvariantCulture,
            $"<svg class=\"report-el\" style=\"left:0;top:0;width:{w:0.##}mm;height:{h:0.##}mm;pointer-events:none;\" viewBox=\"0 0 {w:0.##} {h:0.##}\">");
        void Mark(double cx, double cy)
            => sb.Append(CultureInfo.InvariantCulture,
                $"<line x1=\"{cx - arm:0.##}\" y1=\"{cy:0.##}\" x2=\"{cx + arm:0.##}\" y2=\"{cy:0.##}\" stroke=\"#dc2626\" stroke-width=\"0.2\"/>" +
                $"<line x1=\"{cx:0.##}\" y1=\"{cy - arm:0.##}\" x2=\"{cx:0.##}\" y2=\"{cy + arm:0.##}\" stroke=\"#dc2626\" stroke-width=\"0.2\"/>");
        Mark(off, off);
        Mark(w - off, off);
        Mark(off, h - off);
        Mark(w - off, h - off);
        Mark(w * 0.5, h * 0.5);
        sb.Append("</svg>\n");
        return sb.ToString();
    }
}
