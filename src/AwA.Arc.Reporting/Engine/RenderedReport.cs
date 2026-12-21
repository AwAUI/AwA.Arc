using System;
using System.Collections.Generic;

namespace AwA.Arc.Reporting;

/// <summary>Base class for immutable positioned primitives inside a <see cref="RenderedPage"/>.</summary>
public abstract class RenderedPrimitive
{
    protected RenderedPrimitive(ReportBandKind bandKind, string? elementId)
    {
        BandKind = bandKind;
        ElementId = elementId;
    }

    public ReportBandKind BandKind { get; }
    public string? ElementId { get; }

    /// <summary>Returns a copy translated and scaled by calibration parameters.</summary>
    internal abstract RenderedPrimitive ApplyTransform(double offsetXMm, double offsetYMm, double scaleX, double scaleY);
}

public sealed class RenderedText : RenderedPrimitive
{
    public RenderedText(
        ReportBandKind bandKind,
        string? elementId,
        double xMm,
        double yMm,
        double widthMm,
        double heightMm,
        string text,
        string fontFamily = "Helvetica",
        double fontSizePt = 9.5,
        bool bold = false,
        bool italic = false,
        bool underline = false,
        string foregroundColor = "#0F172A",
        string? backgroundColor = null,
        string? borderColor = null,
        double borderWidthMm = 0.0,
        ReportHorizontalAlign align = ReportHorizontalAlign.Left,
        ReportVerticalAlign verticalAlign = ReportVerticalAlign.Middle,
        double paddingMm = 1.0,
        bool wordWrap = true)
        : base(bandKind, elementId)
    {
        XMm = xMm;
        YMm = yMm;
        WidthMm = widthMm;
        HeightMm = heightMm;
        Text = text;
        FontFamily = fontFamily;
        FontSizePt = fontSizePt;
        Bold = bold;
        Italic = italic;
        Underline = underline;
        ForegroundColor = foregroundColor;
        BackgroundColor = backgroundColor;
        BorderColor = borderColor;
        BorderWidthMm = borderWidthMm;
        Align = align;
        VerticalAlign = verticalAlign;
        PaddingMm = paddingMm;
        WordWrap = wordWrap;
    }

    public double XMm { get; }
    public double YMm { get; }
    public double WidthMm { get; }
    public double HeightMm { get; }
    public string Text { get; internal set; }
    public string FontFamily { get; }
    public double FontSizePt { get; }
    public bool Bold { get; }
    public bool Italic { get; }
    public bool Underline { get; }
    public string ForegroundColor { get; }
    public string? BackgroundColor { get; }
    public string? BorderColor { get; }
    public double BorderWidthMm { get; }
    public ReportHorizontalAlign Align { get; }
    public ReportVerticalAlign VerticalAlign { get; }
    public double PaddingMm { get; }
    public bool WordWrap { get; }

    internal override RenderedPrimitive ApplyTransform(double offsetXMm, double offsetYMm, double scaleX, double scaleY)
        => new RenderedText(
            BandKind,
            ElementId,
            XMm * scaleX + offsetXMm,
            YMm * scaleY + offsetYMm,
            WidthMm * scaleX,
            HeightMm * scaleY,
            Text,
            FontFamily,
            FontSizePt * ((scaleX + scaleY) * 0.5),
            Bold,
            Italic,
            Underline,
            ForegroundColor,
            BackgroundColor,
            BorderColor,
            BorderWidthMm * ((scaleX + scaleY) * 0.5),
            Align,
            VerticalAlign,
            PaddingMm * scaleX,
            WordWrap);
}

public sealed class RenderedLine : RenderedPrimitive
{
    public RenderedLine(
        ReportBandKind bandKind,
        string? elementId,
        double x1Mm,
        double y1Mm,
        double x2Mm,
        double y2Mm,
        string color = "#334155",
        double widthMm = 0.35,
        bool dashed = false)
        : base(bandKind, elementId)
    {
        X1Mm = x1Mm;
        Y1Mm = y1Mm;
        X2Mm = x2Mm;
        Y2Mm = y2Mm;
        Color = color;
        WidthMm = widthMm;
        Dashed = dashed;
    }

    public double X1Mm { get; }
    public double Y1Mm { get; }
    public double X2Mm { get; }
    public double Y2Mm { get; }
    public string Color { get; }
    public double WidthMm { get; }
    public bool Dashed { get; }

    internal override RenderedPrimitive ApplyTransform(double offsetXMm, double offsetYMm, double scaleX, double scaleY)
        => new RenderedLine(
            BandKind,
            ElementId,
            X1Mm * scaleX + offsetXMm,
            Y1Mm * scaleY + offsetYMm,
            X2Mm * scaleX + offsetXMm,
            Y2Mm * scaleY + offsetYMm,
            Color,
            WidthMm * ((scaleX + scaleY) * 0.5),
            Dashed);
}

public sealed class RenderedRect : RenderedPrimitive
{
    public RenderedRect(
        ReportBandKind bandKind,
        string? elementId,
        double xMm,
        double yMm,
        double widthMm,
        double heightMm,
        string? fillColor = null,
        string? borderColor = "#CBD5E1",
        double borderWidthMm = 0.25,
        double cornerRadiusMm = 0.0)
        : base(bandKind, elementId)
    {
        XMm = xMm;
        YMm = yMm;
        WidthMm = widthMm;
        HeightMm = heightMm;
        FillColor = fillColor;
        BorderColor = borderColor;
        BorderWidthMm = borderWidthMm;
        CornerRadiusMm = cornerRadiusMm;
    }

    public double XMm { get; }
    public double YMm { get; }
    public double WidthMm { get; }
    public double HeightMm { get; }
    public string? FillColor { get; }
    public string? BorderColor { get; }
    public double BorderWidthMm { get; }
    public double CornerRadiusMm { get; }

    internal override RenderedPrimitive ApplyTransform(double offsetXMm, double offsetYMm, double scaleX, double scaleY)
        => new RenderedRect(
            BandKind,
            ElementId,
            XMm * scaleX + offsetXMm,
            YMm * scaleY + offsetYMm,
            WidthMm * scaleX,
            HeightMm * scaleY,
            FillColor,
            BorderColor,
            BorderWidthMm * ((scaleX + scaleY) * 0.5),
            CornerRadiusMm * ((scaleX + scaleY) * 0.5));
}

public sealed class RenderedCheckBox : RenderedPrimitive
{
    public RenderedCheckBox(
        ReportBandKind bandKind,
        string? elementId,
        double xMm,
        double yMm,
        double widthMm,
        double heightMm,
        bool isChecked,
        string? label = null,
        double fontSizePt = 9.0,
        string foregroundColor = "#0F172A",
        string borderColor = "#334155",
        double borderWidthMm = 0.3)
        : base(bandKind, elementId)
    {
        XMm = xMm;
        YMm = yMm;
        WidthMm = widthMm;
        HeightMm = heightMm;
        IsChecked = isChecked;
        Label = label;
        FontSizePt = fontSizePt;
        ForegroundColor = foregroundColor;
        BorderColor = borderColor;
        BorderWidthMm = borderWidthMm;
    }

    public double XMm { get; }
    public double YMm { get; }
    public double WidthMm { get; }
    public double HeightMm { get; }
    public bool IsChecked { get; internal set; }
    public string? Label { get; }
    public double FontSizePt { get; }
    public string ForegroundColor { get; }
    public string BorderColor { get; }
    public double BorderWidthMm { get; }

    internal override RenderedPrimitive ApplyTransform(double offsetXMm, double offsetYMm, double scaleX, double scaleY)
        => new RenderedCheckBox(
            BandKind,
            ElementId,
            XMm * scaleX + offsetXMm,
            YMm * scaleY + offsetYMm,
            WidthMm * scaleX,
            HeightMm * scaleY,
            IsChecked,
            Label,
            FontSizePt * ((scaleX + scaleY) * 0.5),
            ForegroundColor,
            BorderColor,
            BorderWidthMm * ((scaleX + scaleY) * 0.5));
}

public sealed class RenderedImage : RenderedPrimitive
{
    public RenderedImage(
        ReportBandKind bandKind,
        string? elementId,
        double xMm,
        double yMm,
        double widthMm,
        double heightMm,
        byte[]? imageBytes,
        string? imageBase64,
        string mimeType = "image/png",
        string? label = null,
        bool preserveAspectRatio = true,
        double opacity = 1.0)
        : base(bandKind, elementId)
    {
        XMm = xMm;
        YMm = yMm;
        WidthMm = widthMm;
        HeightMm = heightMm;
        ImageBytes = imageBytes;
        ImageBase64 = imageBase64;
        MimeType = mimeType;
        Label = label;
        PreserveAspectRatio = preserveAspectRatio;
        Opacity = opacity;
    }

    public double XMm { get; }
    public double YMm { get; }
    public double WidthMm { get; }
    public double HeightMm { get; }
    public byte[]? ImageBytes { get; }
    public string? ImageBase64 { get; }
    public string MimeType { get; }
    public string? Label { get; }
    public bool PreserveAspectRatio { get; }
    public double Opacity { get; }

    internal override RenderedPrimitive ApplyTransform(double offsetXMm, double offsetYMm, double scaleX, double scaleY)
        => new RenderedImage(
            BandKind,
            ElementId,
            XMm * scaleX + offsetXMm,
            YMm * scaleY + offsetYMm,
            WidthMm * scaleX,
            HeightMm * scaleY,
            ImageBytes,
            ImageBase64,
            MimeType,
            Label,
            PreserveAspectRatio,
            Opacity);
}

public sealed class RenderedBarcode : RenderedPrimitive
{
    public RenderedBarcode(
        ReportBandKind bandKind,
        string? elementId,
        double xMm,
        double yMm,
        double widthMm,
        double heightMm,
        ReportBarcodeType barcodeType,
        string value,
        string displayText,
        bool showText,
        bool[]? modules,
        int matrixWidth,
        int matrixHeight,
        string foregroundColor = "#0F172A",
        string backgroundColor = "#FFFFFF")
        : base(bandKind, elementId)
    {
        XMm = xMm;
        YMm = yMm;
        WidthMm = widthMm;
        HeightMm = heightMm;
        BarcodeType = barcodeType;
        Value = value;
        DisplayText = displayText;
        ShowText = showText;
        Modules = modules;
        MatrixWidth = matrixWidth;
        MatrixHeight = matrixHeight;
        ForegroundColor = foregroundColor;
        BackgroundColor = backgroundColor;
    }

    public double XMm { get; }
    public double YMm { get; }
    public double WidthMm { get; }
    public double HeightMm { get; }
    public ReportBarcodeType BarcodeType { get; }
    public string Value { get; }
    public string DisplayText { get; }
    public bool ShowText { get; }
    public bool[]? Modules { get; }
    public int MatrixWidth { get; }
    public int MatrixHeight { get; }
    public string ForegroundColor { get; }
    public string BackgroundColor { get; }

    public bool GetModule(int x, int y)
    {
        if (Modules is null || (uint)x >= (uint)MatrixWidth || (uint)y >= (uint)MatrixHeight)
        {
            return false;
        }
        return Modules[y * MatrixWidth + x];
    }

    internal override RenderedPrimitive ApplyTransform(double offsetXMm, double offsetYMm, double scaleX, double scaleY)
        => new RenderedBarcode(
            BandKind,
            ElementId,
            XMm * scaleX + offsetXMm,
            YMm * scaleY + offsetYMm,
            WidthMm * scaleX,
            HeightMm * scaleY,
            BarcodeType,
            Value,
            DisplayText,
            ShowText,
            Modules,
            MatrixWidth,
            MatrixHeight,
            ForegroundColor,
            BackgroundColor);
}

/// <summary>Optional pre-printed background form metadata carried for 套打 preview and printing.</summary>
public sealed record RenderedBackgroundForm(
    string? Base64,
    byte[]? Bytes,
    string MimeType,
    double Opacity,
    bool ShowOnPreview,
    bool ShowOnPrint);

/// <summary>Immutable single rendered page containing positioned vector primitives.</summary>
public sealed class RenderedPage
{
    public RenderedPage(
        int pageNumber,
        double widthMm,
        double heightMm,
        ReportMargins margins,
        IReadOnlyList<RenderedPrimitive> primitives,
        IReadOnlyList<IReportRow> rowsOnPage,
        bool hasCalibrationCrosshairs = false,
        RenderedBackgroundForm? backgroundForm = null)
    {
        PageNumber = pageNumber;
        WidthMm = widthMm;
        HeightMm = heightMm;
        Margins = margins;
        Primitives = primitives;
        RowsOnPage = rowsOnPage;
        HasCalibrationCrosshairs = hasCalibrationCrosshairs;
        BackgroundForm = backgroundForm;
    }

    public int PageNumber { get; }
    public double WidthMm { get; }
    public double HeightMm { get; }
    public ReportMargins Margins { get; }
    public IReadOnlyList<RenderedPrimitive> Primitives { get; }
    public IReadOnlyList<IReportRow> RowsOnPage { get; }
    public bool HasCalibrationCrosshairs { get; }
    public RenderedBackgroundForm? BackgroundForm { get; }
}

/// <summary>Immutable paginated report output ready for UI preview or PDF/HTML/CSV/XLSX export.</summary>
public sealed class RenderedReport
{
    public RenderedReport(
        string title,
        string? author,
        DateTimeOffset generatedAt,
        ReportPageSettings pageSettings,
        IReadOnlyList<RenderedPage> pages,
        IReadOnlyList<string> warnings,
        double offsetXMm = 0.0,
        double offsetYMm = 0.0,
        double scaleX = 1.0,
        double scaleY = 1.0,
        RenderedBackgroundForm? backgroundForm = null,
        bool calibrationPreview = false)
    {
        Title = title;
        Author = author;
        GeneratedAt = generatedAt;
        PageSettings = pageSettings;
        Pages = pages;
        Warnings = warnings;
        OffsetXMm = offsetXMm;
        OffsetYMm = offsetYMm;
        ScaleX = scaleX;
        ScaleY = scaleY;
        BackgroundForm = backgroundForm;
        CalibrationPreview = calibrationPreview;
    }

    public string Title { get; }
    public string? Author { get; }
    public DateTimeOffset GeneratedAt { get; }
    public ReportPageSettings PageSettings { get; }
    public IReadOnlyList<RenderedPage> Pages { get; }
    public int TotalPages => Pages.Count;
    public IReadOnlyList<string> Warnings { get; }
    public double OffsetXMm { get; }
    public double OffsetYMm { get; }
    public double ScaleX { get; }
    public double ScaleY { get; }
    public RenderedBackgroundForm? BackgroundForm { get; }
    public bool CalibrationPreview { get; }
}
