using System;

namespace AwA.Arc.Reporting;

/// <summary>Measurement unit for report layout coordinates.</summary>
public enum ReportUnit
{
    Millimeter = 0,
    Point = 1,
}

/// <summary>Standard physical paper sizes supported by reporting and print templates.</summary>
public enum ReportPaperSize
{
    A4 = 0,
    A3 = 1,
    A5 = 2,
    Letter = 3,
    Legal = 4,
    Custom = 5,
}

/// <summary>Page orientation.</summary>
public enum ReportOrientation
{
    Portrait = 0,
    Landscape = 1,
}

/// <summary>Horizontal text alignment.</summary>
public enum ReportHorizontalAlign
{
    Left = 0,
    Center = 1,
    Right = 2,
}

/// <summary>Vertical text alignment.</summary>
public enum ReportVerticalAlign
{
    Top = 0,
    Middle = 1,
    Bottom = 2,
}

/// <summary>Geometric orientation of a <see cref="ReportElementKind.Line"/> element.</summary>
public enum ReportLineOrientation
{
    Horizontal = 0,
    Vertical = 1,
    DiagonalDown = 2,
    DiagonalUp = 3,
}

/// <summary>Barcode / 2D symbology rendered via <c>AwA.Arc.QrCode</c> encoders.</summary>
public enum ReportBarcodeType
{
    QrCode = 0,
    Code128 = 1,
    Ean13 = 2,
    Code39 = 3,
    DataMatrix = 4,
}

/// <summary>Exact physical unit conversion helpers for reporting layouts.</summary>
public static class ReportUnits
{
    /// <summary>Typographic points per millimeter (72 / 25.4).</summary>
    public const double PtPerMm = 72.0 / 25.4;

    /// <summary>Millimeters per typographic point (25.4 / 72).</summary>
    public const double MmPerPt = 25.4 / 72.0;

    /// <summary>CSS pixels per millimeter at 96 DPI (96 / 25.4).</summary>
    public const double Px96PerMm = 96.0 / 25.4;

    /// <summary>Millimeters per inch.</summary>
    public const double MmPerInch = 25.4;

    /// <summary>Converts a value from <paramref name="unit"/> to millimeters.</summary>
    public static double ToMillimeters(double value, ReportUnit unit)
        => unit == ReportUnit.Point ? value * MmPerPt : value;

    /// <summary>Converts a value from <paramref name="unit"/> to typographic points.</summary>
    public static double ToPoints(double value, ReportUnit unit)
        => unit == ReportUnit.Millimeter ? value * PtPerMm : value;

    /// <summary>Converts millimeters to typographic points.</summary>
    public static double MmToPt(double mm) => mm * PtPerMm;

    /// <summary>Converts typographic points to millimeters.</summary>
    public static double PtToMm(double pt) => pt * MmPerPt;

    /// <summary>Converts millimeters to CSS pixels at 96 DPI.</summary>
    public static double MmToPx(double mm) => mm * Px96PerMm;

    /// <summary>Converts millimeters to inches.</summary>
    public static double MmToInches(double mm) => mm / MmPerInch;
}

/// <summary>Page margins specified in millimeters.</summary>
public sealed record ReportMargins
{
    public double TopMm { get; init; } = 10.0;
    public double RightMm { get; init; } = 10.0;
    public double BottomMm { get; init; } = 10.0;
    public double LeftMm { get; init; } = 10.0;

    public ReportMargins() { }

    public ReportMargins(double topMm, double rightMm, double bottomMm, double leftMm)
    {
        TopMm = topMm;
        RightMm = rightMm;
        BottomMm = bottomMm;
        LeftMm = leftMm;
    }

    public static ReportMargins Uniform(double mm) => new(mm, mm, mm, mm);
    public static ReportMargins Zero { get; } = new(0, 0, 0, 0);
}

/// <summary>Physical paper, orientation, margin, and header/footer sizing for a report or print template.</summary>
public sealed class ReportPageSettings
{
    public ReportPaperSize PaperSize { get; set; } = ReportPaperSize.A4;
    public ReportOrientation Orientation { get; set; } = ReportOrientation.Portrait;
    public double CustomWidthMm { get; set; } = 210.0;
    public double CustomHeightMm { get; set; } = 297.0;
    public ReportMargins Margins { get; set; } = new();
    public double PageHeaderHeightMm { get; set; }
    public double PageFooterHeightMm { get; set; }

    /// <summary>Gets the oriented physical page dimensions in millimeters.</summary>
    public (double WidthMm, double HeightMm) GetDimensionsMm()
    {
        (double w, double h) = PaperSize switch
        {
            ReportPaperSize.A3 => (297.0, 420.0),
            ReportPaperSize.A5 => (148.0, 210.0),
            ReportPaperSize.Letter => (215.9, 279.4),
            ReportPaperSize.Legal => (215.9, 355.6),
            ReportPaperSize.Custom => (Math.Max(20.0, CustomWidthMm), Math.Max(20.0, CustomHeightMm)),
            _ => (210.0, 297.0),
        };
        return Orientation == ReportOrientation.Landscape ? (h, w) : (w, h);
    }

    /// <summary>Gets the oriented physical page dimensions in typographic points.</summary>
    public (double WidthPt, double HeightPt) GetDimensionsPt()
    {
        (double wMm, double hMm) = GetDimensionsMm();
        return (ReportUnits.MmToPt(wMm), ReportUnits.MmToPt(hMm));
    }

    /// <summary>Gets the printable content width in millimeters after subtracting horizontal margins.</summary>
    public double GetContentWidthMm()
    {
        (double w, _) = GetDimensionsMm();
        return Math.Max(1.0, w - Math.Max(0.0, Margins.LeftMm) - Math.Max(0.0, Margins.RightMm));
    }

    /// <summary>Gets the printable content height in millimeters after subtracting vertical margins.</summary>
    public double GetContentHeightMm()
    {
        (_, double h) = GetDimensionsMm();
        return Math.Max(1.0, h - Math.Max(0.0, Margins.TopMm) - Math.Max(0.0, Margins.BottomMm));
    }

    /// <summary>Returns the OOXML <c>paperSize</c> code for Excel print setup.</summary>
    public int GetOoxmlPaperSizeCode() => PaperSize switch
    {
        ReportPaperSize.Letter => 1,
        ReportPaperSize.Legal => 5,
        ReportPaperSize.A3 => 8,
        ReportPaperSize.A5 => 11,
        _ => 9, // A4
    };

    public ReportPageSettings Clone() => new()
    {
        PaperSize = PaperSize,
        Orientation = Orientation,
        CustomWidthMm = CustomWidthMm,
        CustomHeightMm = CustomHeightMm,
        Margins = new ReportMargins(Margins.TopMm, Margins.RightMm, Margins.BottomMm, Margins.LeftMm),
        PageHeaderHeightMm = PageHeaderHeightMm,
        PageFooterHeightMm = PageFooterHeightMm,
    };
}
