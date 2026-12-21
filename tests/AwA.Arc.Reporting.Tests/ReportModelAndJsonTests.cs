using AwA.Arc.Reporting;

namespace AwA.Arc.Reporting.Tests;

public sealed class ReportModelAndJsonTests
{
    [Theory]
    [InlineData(ReportPaperSize.A4, ReportOrientation.Portrait, 210.0, 297.0)]
    [InlineData(ReportPaperSize.A4, ReportOrientation.Landscape, 297.0, 210.0)]
    [InlineData(ReportPaperSize.A3, ReportOrientation.Portrait, 297.0, 420.0)]
    [InlineData(ReportPaperSize.A5, ReportOrientation.Portrait, 148.0, 210.0)]
    [InlineData(ReportPaperSize.Letter, ReportOrientation.Portrait, 215.9, 279.4)]
    [InlineData(ReportPaperSize.Legal, ReportOrientation.Landscape, 355.6, 215.9)]
    public void PageSettings_ReturnsExpectedDimensionsMm(
        ReportPaperSize size,
        ReportOrientation orientation,
        double expectedW,
        double expectedH)
    {
        var ps = new ReportPageSettings { PaperSize = size, Orientation = orientation };
        (double w, double h) = ps.GetDimensionsMm();
        Assert.Equal(expectedW, w, 2);
        Assert.Equal(expectedH, h, 2);

        (double wPt, double hPt) = ps.GetDimensionsPt();
        Assert.Equal(ReportUnits.MmToPt(expectedW), wPt, 2);
        Assert.Equal(ReportUnits.MmToPt(expectedH), hPt, 2);
    }

    [Fact]
    public void CustomPaperSize_AndUnitConversions_AreExact()
    {
        var ps = new ReportPageSettings
        {
            PaperSize = ReportPaperSize.Custom,
            CustomWidthMm = 180,
            CustomHeightMm = 240,
            Margins = new ReportMargins(10, 15, 10, 15),
        };
        Assert.Equal((180.0, 240.0), ps.GetDimensionsMm());
        Assert.Equal(150.0, ps.GetContentWidthMm(), 2);
        Assert.Equal(220.0, ps.GetContentHeightMm(), 2);
        Assert.Equal(25.4, ReportUnits.ToMillimeters(72.0, ReportUnit.Point), 4);
        Assert.Equal(72.0, ReportUnits.ToPoints(25.4, ReportUnit.Millimeter), 4);
    }

    [Fact]
    public void ReportDefinition_JsonRoundTrip_PreservesAllBandsAndElements()
    {
        var sub = new ReportDefinition
        {
            Id = "sub-1",
            Name = "Items Subreport",
            Bands =
            [
                new ReportBand
                {
                    Id = "sub-dt",
                    Kind = ReportBandKind.Detail,
                    HeightMm = 6,
                    Elements =
                    [
                        new ReportElement { Id = "s-f1", Kind = ReportElementKind.Field, Expression = "[Sku]", WidthMm = 40, HeightMm = 5 },
                    ],
                },
            ],
        };

        var report = new ReportDefinition
        {
            Id = "rpt-1",
            Name = "Invoice Report",
            Title = "Monthly Invoice",
            Author = "AwA.Arc",
            PageSettings = new ReportPageSettings
            {
                PaperSize = ReportPaperSize.Letter,
                Orientation = ReportOrientation.Landscape,
                Margins = new ReportMargins(8, 10, 12, 10),
            },
            Parameters = new Dictionary<string, string> { ["Company"] = "Acme Corp" },
            Bands =
            [
                new ReportBand
                {
                    Id = "rh",
                    Kind = ReportBandKind.ReportHeader,
                    HeightMm = 20,
                    Elements =
                    [
                        new ReportElement { Id = "e-txt", Kind = ReportElementKind.Text, Text = "Title", Bold = true, FontSizePt = 16 },
                        new ReportElement { Id = "e-fld", Kind = ReportElementKind.Field, Expression = "[Customer.Name]", Format = null },
                        new ReportElement { Id = "e-img", Kind = ReportElementKind.Image, ImageBase64 = "AQID", ImageMimeType = "image/png" },
                        new ReportElement { Id = "e-line", Kind = ReportElementKind.Line, LineOrientation = ReportLineOrientation.Horizontal, Dashed = true, StrokeWidthMm = 0.5 },
                        new ReportElement { Id = "e-rect", Kind = ReportElementKind.Rect, BackgroundColor = "#EEF2F7", WidthMm = 30, HeightMm = 10, CornerRadiusMm = 2 },
                        new ReportElement { Id = "e-cb", Kind = ReportElementKind.CheckBox, Text = "Verified", Checked = true },
                        new ReportElement { Id = "e-bc", Kind = ReportElementKind.Barcode, BarcodeType = ReportBarcodeType.Code128, Text = "INV-12345" },
                        new ReportElement
                        {
                            Id = "e-tbl",
                            Kind = ReportElementKind.Table,
                            RepeatHeaderOnNewPage = true,
                            TableColumns =
                            [
                                new ReportTableColumn { Header = "Item", Expression = "[Item]", WidthMm = 50 },
                                new ReportTableColumn { Header = "Total", Expression = "[Total]", WidthMm = 30, Align = ReportHorizontalAlign.Right, Format = "N2", FooterExpression = "Sum([Total])" },
                            ],
                        },
                    ],
                },
                new ReportBand { Id = "gh", Kind = ReportBandKind.GroupHeader, GroupLevel = 0, GroupExpression = "[Region]", RepeatOnEveryPage = true },
                new ReportBand { Id = "sr", Kind = ReportBandKind.Subreport, SubreportDataKey = "Lines", SubreportDefinition = sub },
                new ReportBand
                {
                    Id = "ct",
                    Kind = ReportBandKind.CrossTab,
                    CrossTab = new CrossTabDefinition { RowField = "Region", ColumnField = "Quarter", ValueField = "Revenue", Aggregate = CrossTabAggregate.Sum },
                },
            ],
        };

        string json = report.ToJson(indented: true);
        ReportDefinition? parsed = ReportDefinition.FromJson(json);

        Assert.NotNull(parsed);
        Assert.Equal("Monthly Invoice", parsed!.Title);
        Assert.Equal(ReportPaperSize.Letter, parsed.PageSettings.PaperSize);
        Assert.Equal(ReportOrientation.Landscape, parsed.PageSettings.Orientation);
        Assert.Equal("Acme Corp", parsed.Parameters["Company"]);
        Assert.Equal(4, parsed.Bands.Count);
        Assert.Equal(8, parsed.Bands[0].Elements.Count);
        Assert.Equal(ReportBarcodeType.Code128, parsed.Bands[0].Elements[6].BarcodeType);
        Assert.Equal(2, parsed.Bands[0].Elements[7].TableColumns.Count);
        Assert.True(parsed.Bands[1].RepeatOnEveryPage);
        Assert.NotNull(parsed.Bands[2].SubreportDefinition);
        Assert.Equal("Lines", parsed.Bands[2].SubreportDataKey);
        Assert.Equal(CrossTabAggregate.Sum, parsed.Bands[3].CrossTab?.Aggregate);
    }

    [Fact]
    public void PrintTemplateDefinition_JsonRoundTrip_PreservesCalibrationAndOverlay()
    {
        var template = new PrintTemplateDefinition
        {
            Id = "tpl-tax-01",
            Name = "Tax Invoice Overlay",
            OffsetXMm = 2.5,
            OffsetYMm = -1.75,
            ScaleX = 1.005,
            ScaleY = 0.996,
            BackgroundImageBase64 = "iVBORw0KGgo=",
            BackgroundImageOpacity = 0.35,
            ShowBackgroundOnPreview = true,
            ShowBackgroundOnPrint = false,
            GridSizeMm = 2.5,
            DetailRegionStartYMm = 80,
            DetailRegionHeightMm = 120,
            DetailRowHeightMm = 6.5,
            RepeatDetailHeaders = true,
        };

        string json = template.ToJson(indented: true);
        PrintTemplateDefinition? loaded = PrintTemplateDefinition.FromJson(json);

        Assert.NotNull(loaded);
        Assert.Equal("Tax Invoice Overlay", loaded!.Name);
        Assert.Equal(2.5, loaded.OffsetXMm, 4);
        Assert.Equal(-1.75, loaded.OffsetYMm, 4);
        Assert.Equal(1.005, loaded.ScaleX, 4);
        Assert.Equal(0.996, loaded.ScaleY, 4);
        Assert.Equal(0.35, loaded.BackgroundImageOpacity, 4);
        Assert.True(loaded.ShowBackgroundOnPreview);
        Assert.False(loaded.ShowBackgroundOnPrint);
        Assert.Equal(80, loaded.DetailRegionStartYMm, 2);
    }

    [Fact]
    public void Validate_FlagsMissingGroupExpressionAndOverflow()
    {
        var report = new ReportDefinition
        {
            PageSettings = new ReportPageSettings { PaperSize = ReportPaperSize.A4, Margins = ReportMargins.Uniform(10) },
            Bands =
            [
                new ReportBand
                {
                    Name = "BadGroup",
                    Kind = ReportBandKind.GroupHeader,
                    Elements =
                    [
                        new ReportElement { Name = "WideBox", XMm = 180, WidthMm = 40 },
                    ],
                },
            ],
        };

        List<string> issues = report.Validate();
        Assert.Contains(issues, static i => i.Contains("GroupExpression", StringComparison.OrdinalIgnoreCase));
        Assert.Contains(issues, static i => i.Contains("printable width", StringComparison.OrdinalIgnoreCase));
    }
}
