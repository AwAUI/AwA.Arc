using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;

namespace AwA.Arc.Reporting;

/// <summary>Declarative band-based report definition with AOT-safe JSON persistence.</summary>
public sealed class ReportDefinition
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N")[..10];
    public string Name { get; set; } = "Untitled Report";
    public string Title { get; set; } = "Report";
    public string? Author { get; set; }
    public string? Description { get; set; }
    public string Version { get; set; } = "1.0";
    public ReportUnit Unit { get; set; } = ReportUnit.Millimeter;
    public ReportPageSettings PageSettings { get; set; } = new();
    public List<ReportBand> Bands { get; set; } = new();
    public Dictionary<string, string> Parameters { get; set; } = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>Creates a starter A4 report containing ReportHeader, PageHeader, Detail, and PageFooter bands.</summary>
    public static ReportDefinition CreateDefault(string title = "Untitled Report") => new()
    {
        Name = title,
        Title = title,
        PageSettings = new ReportPageSettings
        {
            PaperSize = ReportPaperSize.A4,
            Orientation = ReportOrientation.Portrait,
            Margins = new ReportMargins(12, 12, 12, 12),
        },
        Bands =
        [
            new ReportBand
            {
                Id = "rh-1",
                Name = "Report Header",
                Kind = ReportBandKind.ReportHeader,
                HeightMm = 18.0,
                Elements =
                [
                    new ReportElement
                    {
                        Id = "el-title",
                        Name = "Title",
                        Kind = ReportElementKind.Text,
                        XMm = 0,
                        YMm = 2,
                        WidthMm = 140,
                        HeightMm = 10,
                        Text = title,
                        FontSizePt = 16,
                        Bold = true,
                    },
                    new ReportElement
                    {
                        Id = "el-date",
                        Name = "Print Date",
                        Kind = ReportElementKind.Field,
                        XMm = 140,
                        YMm = 4,
                        WidthMm = 46,
                        HeightMm = 7,
                        Expression = "Format(PrintDate, \"yyyy-MM-dd\")",
                        Align = ReportHorizontalAlign.Right,
                        FontSizePt = 8.5,
                        ForegroundColor = "#64748B",
                    },
                ],
            },
            new ReportBand
            {
                Id = "ph-1",
                Name = "Page Header",
                Kind = ReportBandKind.PageHeader,
                HeightMm = 8.0,
                BackgroundColor = "#F8FAFC",
                BorderColor = "#E2E8F0",
                BorderWidthMm = 0.25,
            },
            new ReportBand
            {
                Id = "dt-1",
                Name = "Detail",
                Kind = ReportBandKind.Detail,
                HeightMm = 10.0,
            },
            new ReportBand
            {
                Id = "pf-1",
                Name = "Page Footer",
                Kind = ReportBandKind.PageFooter,
                HeightMm = 8.0,
                Elements =
                [
                    new ReportElement
                    {
                        Id = "el-pagenum",
                        Name = "Page Number",
                        Kind = ReportElementKind.Field,
                        XMm = 130,
                        YMm = 1,
                        WidthMm = 56,
                        HeightMm = 6,
                        Expression = "\"Page \" + PageNumber + \" of \" + TotalPages",
                        Align = ReportHorizontalAlign.Right,
                        FontSizePt = 8,
                        ForegroundColor = "#64748B",
                    },
                ],
            },
        ],
    };

    /// <summary>Serializes this definition to JSON using the AOT-safe source-generated context.</summary>
    public string ToJson(bool indented = false)
        => indented
            ? JsonSerializer.Serialize(this, ReportIndentedJsonContext.Default.ReportDefinition)
            : JsonSerializer.Serialize(this, ReportJsonContext.Default.ReportDefinition);

    /// <summary>Deserializes a <see cref="ReportDefinition"/> from JSON without runtime reflection.</summary>
    public static ReportDefinition? FromJson(string json)
    {
        if (string.IsNullOrWhiteSpace(json)) return null;
        return JsonSerializer.Deserialize(json, ReportJsonContext.Default.ReportDefinition);
    }

    /// <summary>Performs structural validation and returns human-readable diagnostic messages.</summary>
    public List<string> Validate()
    {
        var issues = new List<string>();
        double contentW = PageSettings.GetContentWidthMm();

        if (PageSettings.PaperSize == ReportPaperSize.Custom
            && (PageSettings.CustomWidthMm < 20.0 || PageSettings.CustomHeightMm < 20.0))
        {
            issues.Add("Custom paper dimensions must be at least 20mm x 20mm.");
        }

        foreach (ReportBand band in Bands)
        {
            if (band.HeightMm < 0.0)
            {
                issues.Add($"Band '{band.Name}' ({band.Kind}) has negative height ({band.HeightMm}mm).");
            }
            if (band.Kind == ReportBandKind.GroupHeader && string.IsNullOrWhiteSpace(band.GroupExpression))
            {
                issues.Add($"GroupHeader band '{band.Name}' is missing a GroupExpression.");
            }
            if (band.Kind == ReportBandKind.CrossTab && band.CrossTab is null)
            {
                issues.Add($"CrossTab band '{band.Name}' is missing CrossTab configuration.");
            }
            if (band.Kind == ReportBandKind.Subreport && band.SubreportDefinition is null)
            {
                issues.Add($"Subreport band '{band.Name}' is missing SubreportDefinition.");
            }

            foreach (ReportElement el in band.Elements)
            {
                if (el.WidthMm < 0.0 || el.HeightMm < 0.0)
                {
                    issues.Add($"Element '{el.Name}' in band '{band.Name}' has negative dimensions.");
                }
                if (el.XMm + el.WidthMm > contentW + 0.5)
                {
                    issues.Add($"Element '{el.Name}' extends past printable width ({el.XMm + el.WidthMm:0.##}mm > {contentW:0.##}mm).");
                }
                if (el.Kind == ReportElementKind.Table && el.TableColumns.Count == 0)
                {
                    issues.Add($"Table element '{el.Name}' has no columns configured.");
                }
            }
        }

        return issues;
    }

    public ReportDefinition Clone() => new()
    {
        Id = Id,
        Name = Name,
        Title = Title,
        Author = Author,
        Description = Description,
        Version = Version,
        Unit = Unit,
        PageSettings = PageSettings.Clone(),
        Bands = Bands.Select(static b => b.Clone()).ToList(),
        Parameters = new Dictionary<string, string>(Parameters, StringComparer.OrdinalIgnoreCase),
    };
}
