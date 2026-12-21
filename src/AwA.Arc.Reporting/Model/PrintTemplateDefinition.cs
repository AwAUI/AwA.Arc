using System;
using System.Text.Json;

namespace AwA.Arc.Reporting;

/// <summary>
/// Pre-printed form overlay print template (套打) combining paper geometry, background form guide,
/// physical X/Y calibration offsets, X/Y scale compensation, positioning grid, and a dynamic report layout.
/// </summary>
public sealed class PrintTemplateDefinition
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N")[..10];
    public string Name { get; set; } = "Print Template";
    public string? Description { get; set; }
    public string Version { get; set; } = "1.0";

    public ReportPageSettings PageSettings { get; set; } = new();

    // Calibration offsets & scale compensation (mm and unitless scale factors)
    public double OffsetXMm { get; set; }
    public double OffsetYMm { get; set; }
    public double ScaleX { get; set; } = 1.0;
    public double ScaleY { get; set; } = 1.0;

    // Optional scanned pre-printed background form overlay guide
    public string? BackgroundImageBase64 { get; set; }
    public string BackgroundImageMimeType { get; set; } = "image/png";
    public double BackgroundImageOpacity { get; set; } = 0.45;
    public bool ShowBackgroundOnPreview { get; set; } = true;
    /// <summary>False by default for 套打 so pre-printed paper stock is not over-printed with the guide image.</summary>
    public bool ShowBackgroundOnPrint { get; set; }

    // Positioning grid & calibration marks
    public double GridSizeMm { get; set; } = 5.0;
    public bool SnapToGrid { get; set; } = true;
    public bool ShowGrid { get; set; } = true;
    public bool ShowCalibrationCrosshairs { get; set; } = true;

    // Dynamic detail region descriptor for pre-printed forms
    public double DetailRegionStartYMm { get; set; }
    public double DetailRegionHeightMm { get; set; }
    public double DetailRowHeightMm { get; set; } = 7.0;
    public bool RepeatDetailHeaders { get; set; } = true;

    /// <summary>Band-based report definition containing positioned fields and dynamic detail/table regions.</summary>
    public ReportDefinition Report { get; set; } = ReportDefinition.CreateDefault("Print Template");

    /// <summary>Builds a normalized <see cref="ReportDefinition"/> synchronized with this template's <see cref="PageSettings"/>.</summary>
    public ReportDefinition ToReportDefinition()
    {
        var clone = Report.Clone();
        clone.PageSettings = PageSettings.Clone();
        if (string.IsNullOrWhiteSpace(clone.Title))
        {
            clone.Title = Name;
        }
        return clone;
    }

    /// <summary>Applies calibration offset and scale transform to a coordinate in millimeters.</summary>
    public (double XMm, double YMm) TransformPointMm(double xMm, double yMm)
    {
        double sx = ScaleX > 0.01 ? ScaleX : 1.0;
        double sy = ScaleY > 0.01 ? ScaleY : 1.0;
        return (xMm * sx + OffsetXMm, yMm * sy + OffsetYMm);
    }

    /// <summary>Serializes this print template to JSON using the AOT-safe source-generated context.</summary>
    public string ToJson(bool indented = false)
        => indented
            ? JsonSerializer.Serialize(this, ReportIndentedJsonContext.Default.PrintTemplateDefinition)
            : JsonSerializer.Serialize(this, ReportJsonContext.Default.PrintTemplateDefinition);

    /// <summary>Deserializes a <see cref="PrintTemplateDefinition"/> from JSON without runtime reflection.</summary>
    public static PrintTemplateDefinition? FromJson(string json)
    {
        if (string.IsNullOrWhiteSpace(json)) return null;
        return JsonSerializer.Deserialize(json, ReportJsonContext.Default.PrintTemplateDefinition);
    }

    public PrintTemplateDefinition Clone() => new()
    {
        Id = Id,
        Name = Name,
        Description = Description,
        Version = Version,
        PageSettings = PageSettings.Clone(),
        OffsetXMm = OffsetXMm,
        OffsetYMm = OffsetYMm,
        ScaleX = ScaleX,
        ScaleY = ScaleY,
        BackgroundImageBase64 = BackgroundImageBase64,
        BackgroundImageMimeType = BackgroundImageMimeType,
        BackgroundImageOpacity = BackgroundImageOpacity,
        ShowBackgroundOnPreview = ShowBackgroundOnPreview,
        ShowBackgroundOnPrint = ShowBackgroundOnPrint,
        GridSizeMm = GridSizeMm,
        SnapToGrid = SnapToGrid,
        ShowGrid = ShowGrid,
        ShowCalibrationCrosshairs = ShowCalibrationCrosshairs,
        DetailRegionStartYMm = DetailRegionStartYMm,
        DetailRegionHeightMm = DetailRegionHeightMm,
        DetailRowHeightMm = DetailRowHeightMm,
        RepeatDetailHeaders = RepeatDetailHeaders,
        Report = Report.Clone(),
    };
}
