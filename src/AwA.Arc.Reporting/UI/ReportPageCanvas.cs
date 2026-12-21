using System;
using System.Collections.Generic;
using System.Globalization;
using System.Runtime.InteropServices;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.UI;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Reporting;

/// <summary>
/// Renders a single <see cref="RenderedPage"/> as a scaled physical paper surface using a retained
/// <see cref="DrawingSurface"/> for crisp vector barcodes, QR/DataMatrix codes, lines, checkboxes,
/// background guides, and calibration crosshairs, layered with positioned AwAUI text/rect elements.
/// </summary>
public sealed partial class ReportPageCanvas : Component
{
    private readonly Action<DrawingSurfacePaintContext> _drawVectors;
    private RenderedPage? _paintPage;
    private double _paintZoom = 1.0;
    private bool _paintBgPlaceholder;
    private bool _paintCrosshairs;
    private double _paintBgOpacity = 0.45;
    private int _paintSig;
    private int _paintVersion;

    public ReportPageCanvas()
    {
        _drawVectors = PaintVectors;
    }

    public RenderedPage? Page { get; set; }
    public double Zoom { get; set; } = 1.0;
    public bool ShowBackgroundForm { get; set; } = true;
    public bool ShowCalibrationCrosshairs { get; set; }
    public RenderedBackgroundForm? BackgroundForm { get; set; }
    public string? Class { get; set; }

    protected override Node Build()
    {
        RenderedPage? page = Page;
        if (page is null)
        {
            return new Div { Class = "h-20 w-20 bg-surface" };
        }

        double zoom = Math.Clamp(Zoom, 0.25, 3.0);
        double pxPerMm = ReportUnits.Px96PerMm * zoom;
        float widthPx = (float)(page.WidthMm * pxPerMm);
        float heightPx = (float)(page.HeightMm * pxPerMm);

        RenderedBackgroundForm? bg = page.BackgroundForm ?? BackgroundForm;
        bool showBg = ShowBackgroundForm && bg is not null && !string.IsNullOrWhiteSpace(bg.Base64);
        bool showCrosshairs = ShowCalibrationCrosshairs || page.HasCalibrationCrosshairs;

        var sig = new HashCode();
        sig.Add(page);
        sig.Add(Math.Round(zoom * 1000.0));
        sig.Add(showBg);
        sig.Add(showCrosshairs);
        int nextSig = sig.ToHashCode();
        if (_paintVersion == 0 || nextSig != _paintSig)
        {
            _paintSig = nextSig;
            _paintVersion++;
        }

        _paintPage = page;
        _paintZoom = zoom;
        _paintBgPlaceholder = showBg;
        _paintCrosshairs = showCrosshairs;
        _paintBgOpacity = bg?.Opacity ?? 0.45;

        var vectorSurface = new DrawingSurface(_drawVectors)
        {
            Key = "__arc-rpt-vectors",
            Width = widthPx,
            Height = heightPx,
            PaintVersion = _paintVersion,
            AlwaysRepaint = false,
            Class = "block pointer-events-none",
            Style = string.Format(CultureInfo.InvariantCulture, "width:{0:0.##}px;height:{1:0.##}px;", widthPx, heightPx),
        };

        var children = new NodeList(page.Primitives.Count + 4) { vectorSurface };

        // Optional background form indicator badge (since DrawingSurface already renders guide grid/tint)
        if (showBg)
        {
            var bgTag = new Div
            {
                Class = "pointer-events-none absolute left-1.5 top-1.5 rounded-control border border-warning/40 bg-warning-subtle px-1.5 py-0.5 text-[9px] font-medium text-warning",
                Children = [new UIText("Form Overlay")],
            };
            bgTag.Attributes["data-slot"] = "arc-report-bg-overlay";
            children.Add(bgTag);
        }

        // Positioned text, checkbox labels, barcode human-readable text, and image placeholders
        for (int i = 0; i < page.Primitives.Count; i++)
        {
            switch (page.Primitives[i])
            {
                case RenderedText t:
                    children.Add(BuildTextNode(t, pxPerMm, zoom));
                    break;
                case RenderedCheckBox cb when !string.IsNullOrEmpty(cb.Label):
                    children.Add(BuildCheckBoxLabel(cb, pxPerMm, zoom));
                    break;
                case RenderedBarcode bc when bc.ShowText && !string.IsNullOrEmpty(bc.DisplayText):
                    children.Add(BuildBarcodeCaption(bc, pxPerMm, zoom));
                    break;
                case RenderedImage img:
                    children.Add(BuildImagePlaceholder(img, pxPerMm));
                    break;
            }
        }

        var root = new Div
        {
            Class = ReportUiParts.Cn("arc-rpt-paper relative shrink-0 overflow-hidden border border-border bg-white", Class),
            Style = string.Format(CultureInfo.InvariantCulture, "width:{0:0.##}px;height:{1:0.##}px;background-color:#FFFFFF;", widthPx, heightPx),
            Children = children,
        };
        root.Attributes["data-slot"] = "arc-report-page";
        root.Attributes["data-page-number"] = page.PageNumber.ToString(CultureInfo.InvariantCulture);
        root.Attributes["aria-label"] = $"Page {page.PageNumber}";
        return root;
    }

    private static Node BuildTextNode(RenderedText t, double pxPerMm, double zoom)
    {
        float left = (float)(t.XMm * pxPerMm);
        float top = (float)(t.YMm * pxPerMm);
        float width = Math.Max(1f, (float)(t.WidthMm * pxPerMm));
        float height = Math.Max(1f, (float)(t.HeightMm * pxPerMm));
        float fontPx = (float)Math.Max(5.0, t.FontSizePt * (96.0 / 72.0) * zoom);
        float padPx = (float)Math.Max(0.0, t.PaddingMm * pxPerMm);

        string hAlign = t.Align switch
        {
            ReportHorizontalAlign.Right => "justify-end text-right",
            ReportHorizontalAlign.Center => "justify-center text-center",
            _ => "justify-start text-left",
        };
        string vAlign = t.VerticalAlign switch
        {
            ReportVerticalAlign.Top => "items-start",
            ReportVerticalAlign.Bottom => "items-end",
            _ => "items-center",
        };

        var style = string.Format(
            CultureInfo.InvariantCulture,
            "left:{0:0.##}px;top:{1:0.##}px;width:{2:0.##}px;height:{3:0.##}px;padding:{4:0.##}px;font-size:{5:0.##}px;color:{6};line-height:1.2;",
            left, top, width, height, padPx, fontPx, t.ForegroundColor);

        if (t.Bold) style += "font-weight:700;";
        if (t.Italic) style += "font-style:italic;";
        if (t.Underline) style += "text-decoration:underline;";
        if (!t.WordWrap) style += "white-space:nowrap;";

        return new Div
        {
            Class = ReportUiParts.Cn("pointer-events-none absolute flex overflow-hidden", hAlign, vAlign),
            Style = style,
            Children = [new UIText(t.Text)],
        };
    }

    private static Node BuildCheckBoxLabel(RenderedCheckBox cb, double pxPerMm, double zoom)
    {
        double boxMm = Math.Min(4.2, Math.Max(2.8, Math.Min(cb.WidthMm, cb.HeightMm) * 0.72));
        float left = (float)((cb.XMm + boxMm + 1.5) * pxPerMm);
        float top = (float)(cb.YMm * pxPerMm);
        float width = Math.Max(1f, (float)((cb.WidthMm - boxMm - 1.5) * pxPerMm));
        float height = Math.Max(1f, (float)(cb.HeightMm * pxPerMm));
        float fontPx = (float)Math.Max(5.0, cb.FontSizePt * (96.0 / 72.0) * zoom);

        return new Div
        {
            Class = "pointer-events-none absolute flex items-center overflow-hidden",
            Style = string.Format(
                CultureInfo.InvariantCulture,
                "left:{0:0.##}px;top:{1:0.##}px;width:{2:0.##}px;height:{3:0.##}px;font-size:{4:0.##}px;color:{5};",
                left, top, width, height, fontPx, cb.ForegroundColor),
            Children = [new UIText(cb.Label ?? string.Empty)],
        };
    }

    private static Node BuildBarcodeCaption(RenderedBarcode bc, double pxPerMm, double zoom)
    {
        double textH = Math.Min(4.5, bc.HeightMm * 0.28);
        double codeH = Math.Max(2.0, bc.HeightMm - textH);
        float left = (float)(bc.XMm * pxPerMm);
        float top = (float)((bc.YMm + codeH) * pxPerMm);
        float width = Math.Max(1f, (float)(bc.WidthMm * pxPerMm));
        float height = Math.Max(1f, (float)(textH * pxPerMm));
        float fontPx = (float)Math.Max(5.0, 7.0 * (96.0 / 72.0) * zoom);

        return new Div
        {
            Class = "pointer-events-none absolute flex items-center justify-center overflow-hidden whitespace-nowrap font-mono",
            Style = string.Format(
                CultureInfo.InvariantCulture,
                "left:{0:0.##}px;top:{1:0.##}px;width:{2:0.##}px;height:{3:0.##}px;font-size:{4:0.##}px;color:{5};",
                left, top, width, height, fontPx, bc.ForegroundColor),
            Children = [new UIText(bc.DisplayText)],
        };
    }

    private static Node BuildImagePlaceholder(RenderedImage img, double pxPerMm)
    {
        float left = (float)(img.XMm * pxPerMm);
        float top = (float)(img.YMm * pxPerMm);
        float width = Math.Max(1f, (float)(img.WidthMm * pxPerMm));
        float height = Math.Max(1f, (float)(img.HeightMm * pxPerMm));
        string caption = !string.IsNullOrWhiteSpace(img.Label) ? img.Label! : (img.ImageBytes is { Length: > 0 } ? $"IMG ({img.ImageBytes.Length}B)" : "Image");

        return new Div
        {
            Class = "pointer-events-none absolute flex items-center justify-center overflow-hidden border border-dashed border-border-strong bg-surface-muted/40 text-[9px] text-muted",
            Style = string.Format(CultureInfo.InvariantCulture, "left:{0:0.##}px;top:{1:0.##}px;width:{2:0.##}px;height:{3:0.##}px;", left, top, width, height),
            Children = [new UIText(caption) { Class = "truncate px-1" }],
        };
    }

    private void PaintVectors(DrawingSurfacePaintContext ctx)
    {
        DrawingContext dc = ctx.DrawingContext;
        Rect bounds = ctx.ContentBox;
        RenderedPage? page = _paintPage;
        if (page is null || bounds.Width <= 0 || bounds.Height <= 0) return;

        dc.FillRect(bounds, Color.White);
        double pxPerMm = ReportUnits.Px96PerMm * _paintZoom;

        // Subtle pre-printed form guide grid when 套打 background overlay is enabled
        if (_paintBgPlaceholder)
        {
            float alpha = (float)Math.Clamp(_paintBgOpacity * 0.45, 0.08, 0.45);
            var tint = new Color(0.95f, 0.90f, 0.72f, alpha * 0.55f);
            dc.FillRect(bounds, tint);

            var guideLines = new List<LineSegment>(64);
            var guideColor = new Color(0.75f, 0.58f, 0.22f, alpha);
            double stepMm = 10.0;
            for (double xMm = stepMm; xMm < page.WidthMm; xMm += stepMm)
            {
                float x = bounds.Left + (float)(xMm * pxPerMm);
                guideLines.Add(new LineSegment(new Point(x, bounds.Top), new Point(x, bounds.Bottom)));
            }
            for (double yMm = stepMm; yMm < page.HeightMm; yMm += stepMm)
            {
                float y = bounds.Top + (float)(yMm * pxPerMm);
                guideLines.Add(new LineSegment(new Point(bounds.Left, y), new Point(bounds.Right, y)));
            }
            if (guideLines.Count > 0)
            {
                dc.DrawLines(CollectionsMarshal.AsSpan(guideLines), guideColor, new Stroke(0.75f));
            }
        }

        // Draw vector primitives
        for (int i = 0; i < page.Primitives.Count; i++)
        {
            switch (page.Primitives[i])
            {
                case RenderedRect r:
                    PaintRect(dc, bounds, r.XMm, r.YMm, r.WidthMm, r.HeightMm, r.FillColor, r.BorderColor, r.BorderWidthMm, r.CornerRadiusMm, pxPerMm);
                    break;
                case RenderedText t when !string.IsNullOrWhiteSpace(t.BackgroundColor) || (!string.IsNullOrWhiteSpace(t.BorderColor) && t.BorderWidthMm > 0):
                    PaintRect(dc, bounds, t.XMm, t.YMm, t.WidthMm, t.HeightMm, t.BackgroundColor, t.BorderColor, t.BorderWidthMm, 0.0, pxPerMm);
                    break;
                case RenderedLine line:
                {
                    var p1 = new Point(bounds.Left + (float)(line.X1Mm * pxPerMm), bounds.Top + (float)(line.Y1Mm * pxPerMm));
                    var p2 = new Point(bounds.Left + (float)(line.X2Mm * pxPerMm), bounds.Top + (float)(line.Y2Mm * pxPerMm));
                    Color col = ReportColorParser.ParseColor(line.Color, new Color(0.2f, 0.25f, 0.33f, 1f));
                    dc.DrawLine(p1, p2, col, new Stroke(Math.Max(0.75f, (float)(line.WidthMm * pxPerMm))));
                    break;
                }
                case RenderedCheckBox cb:
                {
                    double boxMm = Math.Min(4.2, Math.Max(2.8, Math.Min(cb.WidthMm, cb.HeightMm) * 0.72));
                    double boxY = cb.YMm + (cb.HeightMm - boxMm) * 0.5;
                    var box = new Rect(
                        bounds.Left + (float)(cb.XMm * pxPerMm),
                        bounds.Top + (float)(boxY * pxPerMm),
                        (float)(boxMm * pxPerMm),
                        (float)(boxMm * pxPerMm));
                    dc.FillRect(box, Color.White);
                    dc.StrokeRect(box, ReportColorParser.ParseColor(cb.BorderColor, Color.Black), new Stroke(Math.Max(0.8f, (float)(cb.BorderWidthMm * pxPerMm))));
                    if (cb.IsChecked)
                    {
                        Color fg = ReportColorParser.ParseColor(cb.ForegroundColor, Color.Black);
                        var stroke = new Stroke(Math.Max(1.2f, box.Width * 0.14f));
                        var p1 = new Point(box.Left + box.Width * 0.2f, box.Top + box.Height * 0.52f);
                        var p2 = new Point(box.Left + box.Width * 0.42f, box.Top + box.Height * 0.76f);
                        var p3 = new Point(box.Left + box.Width * 0.82f, box.Top + box.Height * 0.24f);
                        dc.DrawLine(p1, p2, fg, stroke);
                        dc.DrawLine(p2, p3, fg, stroke);
                    }
                    break;
                }
                case RenderedBarcode bc:
                    PaintBarcode(dc, bounds, bc, pxPerMm);
                    break;
            }
        }

        // Calibration crosshairs (corner + center marks)
        if (_paintCrosshairs)
        {
            var red = new Color(0.86f, 0.15f, 0.15f, 0.85f);
            float off = (float)(5.0 * pxPerMm);
            float arm = (float)(4.0 * pxPerMm);
            var marks = new List<LineSegment>(10);
            void Mark(float cx, float cy)
            {
                marks.Add(new LineSegment(new Point(cx - arm, cy), new Point(cx + arm, cy)));
                marks.Add(new LineSegment(new Point(cx, cy - arm), new Point(cx, cy + arm)));
            }
            Mark(bounds.Left + off, bounds.Top + off);
            Mark(bounds.Right - off, bounds.Top + off);
            Mark(bounds.Left + off, bounds.Bottom - off);
            Mark(bounds.Right - off, bounds.Bottom - off);
            Mark(bounds.Left + bounds.Width * 0.5f, bounds.Top + bounds.Height * 0.5f);
            dc.DrawLines(CollectionsMarshal.AsSpan(marks), red, new Stroke(1.0f));
        }
    }

    private static void PaintRect(
        DrawingContext dc,
        Rect origin,
        double xMm,
        double yMm,
        double wMm,
        double hMm,
        string? fillHex,
        string? borderHex,
        double borderWidthMm,
        double cornerRadiusMm,
        double pxPerMm)
    {
        var rect = new Rect(
            origin.Left + (float)(xMm * pxPerMm),
            origin.Top + (float)(yMm * pxPerMm),
            Math.Max(0.5f, (float)(wMm * pxPerMm)),
            Math.Max(0.5f, (float)(hMm * pxPerMm)));
        float radius = (float)(cornerRadiusMm * pxPerMm);

        if (!string.IsNullOrWhiteSpace(fillHex))
        {
            Color fill = ReportColorParser.ParseColor(fillHex, Color.White);
            if (radius > 0.5f) dc.FillRoundRect(new RoundRect(rect, radius), fill);
            else dc.FillRect(rect, fill);
        }
        if (!string.IsNullOrWhiteSpace(borderHex) && borderWidthMm > 0.0)
        {
            Color border = ReportColorParser.ParseColor(borderHex, new Color(0.8f, 0.84f, 0.88f, 1f));
            var stroke = new Stroke(Math.Max(0.5f, (float)(borderWidthMm * pxPerMm)));
            if (radius > 0.5f) dc.StrokeRoundRect(new RoundRect(rect, radius), border, stroke);
            else dc.StrokeRect(rect, border, stroke);
        }
    }

    private static void PaintBarcode(DrawingContext dc, Rect origin, RenderedBarcode bc, double pxPerMm)
    {
        double textH = bc.ShowText && !string.IsNullOrEmpty(bc.DisplayText) ? Math.Min(4.5, bc.HeightMm * 0.28) : 0.0;
        double codeH = Math.Max(2.0, bc.HeightMm - textH);

        var bgRect = new Rect(
            origin.Left + (float)(bc.XMm * pxPerMm),
            origin.Top + (float)(bc.YMm * pxPerMm),
            (float)(bc.WidthMm * pxPerMm),
            (float)(bc.HeightMm * pxPerMm));
        dc.FillRect(bgRect, ReportColorParser.ParseColor(bc.BackgroundColor, Color.White));

        if (bc.Modules is null || bc.MatrixWidth <= 0 || bc.MatrixHeight <= 0)
        {
            dc.StrokeRect(bgRect, new Color(0.8f, 0.84f, 0.88f, 1f), new Stroke(1f));
            return;
        }

        Color fg = ReportColorParser.ParseColor(bc.ForegroundColor, Color.Black);
        var rects = new List<Rect>(bc.MatrixWidth * 2);

        if (bc.MatrixHeight == 1)
        {
            double modW = bc.WidthMm / bc.MatrixWidth;
            float y = origin.Top + (float)(bc.YMm * pxPerMm);
            float h = (float)(codeH * pxPerMm);
            int x = 0;
            while (x < bc.MatrixWidth)
            {
                if (!bc.Modules[x]) { x++; continue; }
                int start = x;
                while (x < bc.MatrixWidth && bc.Modules[x]) x++;
                rects.Add(new Rect(
                    origin.Left + (float)((bc.XMm + start * modW) * pxPerMm),
                    y,
                    Math.Max(0.5f, (float)((x - start) * modW * pxPerMm)),
                    h));
            }
        }
        else
        {
            double side = Math.Min(bc.WidthMm, codeH);
            double ox = bc.XMm + (bc.WidthMm - side) * 0.5;
            double oy = bc.YMm + (codeH - side) * 0.5;
            double modW = side / bc.MatrixWidth;
            double modH = side / bc.MatrixHeight;
            for (int my = 0; my < bc.MatrixHeight; my++)
            {
                int mx = 0;
                float y = origin.Top + (float)((oy + my * modH) * pxPerMm);
                float h = (float)(modH * pxPerMm) + 0.25f;
                while (mx < bc.MatrixWidth)
                {
                    if (!bc.Modules[my * bc.MatrixWidth + mx]) { mx++; continue; }
                    int start = mx;
                    while (mx < bc.MatrixWidth && bc.Modules[my * bc.MatrixWidth + mx]) mx++;
                    rects.Add(new Rect(
                        origin.Left + (float)((ox + start * modW) * pxPerMm),
                        y,
                        (float)((mx - start) * modW * pxPerMm) + 0.25f,
                        h));
                }
            }
        }

        if (rects.Count > 0)
        {
            dc.FillRects(CollectionsMarshal.AsSpan(rects), fg);
        }
    }
}
