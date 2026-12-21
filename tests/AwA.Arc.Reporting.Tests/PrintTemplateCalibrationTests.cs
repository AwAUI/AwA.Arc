using AwA.Arc.Reporting;

namespace AwA.Arc.Reporting.Tests;

public sealed class PrintTemplateCalibrationTests
{
    [Fact]
    public void Render_AppliesOffsetAndScaleCalibration_ToEveryPrimitiveAcrossPages()
    {
        var report = new ReportDefinition
        {
            Title = "Pre-Printed Invoice",
            PageSettings = new ReportPageSettings
            {
                PaperSize = ReportPaperSize.Custom,
                CustomWidthMm = 180,
                CustomHeightMm = 90,
                Margins = new ReportMargins(10, 10, 10, 10),
            },
            Bands =
            [
                new ReportBand
                {
                    Kind = ReportBandKind.PageHeader,
                    HeightMm = 8,
                    Elements =
                    [
                        new ReportElement { Id = "hdr-el", Kind = ReportElementKind.Text, XMm = 5, YMm = 1, WidthMm = 50, HeightMm = 6, Text = "INVOICE" },
                    ],
                },
                new ReportBand
                {
                    Kind = ReportBandKind.Detail,
                    HeightMm = 18,
                    Elements =
                    [
                        new ReportElement { Id = "dt-el", Kind = ReportElementKind.Field, XMm = 10, YMm = 2, WidthMm = 60, HeightMm = 8, Expression = "[Item]" },
                    ],
                },
            ],
        };

        // Minimal valid 1x1 PNG (RGBA)
        byte[] samplePng = Convert.FromBase64String("iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAADUlEQVR42mNk+M9QDwADhgGAWjR9awAAAABJRU5ErkJggg==");

        var template = new PrintTemplateDefinition
        {
            Name = "Tax Form",
            PageSettings = report.PageSettings.Clone(),
            OffsetXMm = 3.5,
            OffsetYMm = -2.0,
            ScaleX = 1.02,
            ScaleY = 0.98,
            BackgroundImageBase64 = Convert.ToBase64String(samplePng),
            ShowBackgroundOnPreview = true,
            ShowBackgroundOnPrint = false,
            ShowCalibrationCrosshairs = true,
            Report = report,
        };

        var ds = ReportDataSource.FromDictionaries(
            Enumerable.Range(1, 6).Select(i => (IDictionary<string, object?>)new Dictionary<string, object?> { ["Item"] = $"Line {i}" }));

        RenderedReport baseRendered = ReportEngine.Render(report, ds);
        RenderedReport calPreview = ReportEngine.Render(template, ds, calibrationPreview: true);
        RenderedReport printOutput = ReportEngine.Render(template, ds, calibrationPreview: false);

        Assert.True(calPreview.TotalPages >= 2);
        Assert.Equal(baseRendered.TotalPages, calPreview.TotalPages);
        Assert.True(calPreview.CalibrationPreview);
        Assert.False(printOutput.CalibrationPreview);
        Assert.NotNull(calPreview.BackgroundForm);
        Assert.True(calPreview.Pages[0].HasCalibrationCrosshairs);
        Assert.False(printOutput.Pages[0].HasCalibrationCrosshairs);

        // Verify exact coordinate transform on every page's header element
        for (int p = 0; p < baseRendered.TotalPages; p++)
        {
            RenderedText bHdr = baseRendered.Pages[p].Primitives.OfType<RenderedText>().First(t => t.ElementId == "hdr-el");
            RenderedText cHdr = calPreview.Pages[p].Primitives.OfType<RenderedText>().First(t => t.ElementId == "hdr-el");
            Assert.Equal(bHdr.XMm * 1.02 + 3.5, cHdr.XMm, 3);
            Assert.Equal(bHdr.YMm * 0.98 - 2.0, cHdr.YMm, 3);
            Assert.Equal(bHdr.WidthMm * 1.02, cHdr.WidthMm, 3);
            Assert.Equal(bHdr.HeightMm * 0.98, cHdr.HeightMm, 3);
        }

        // Verify HTML toggles background form properly between calibration preview and print mode
        string previewHtml = ReportHtmlExporter.Export(calPreview);
        string printHtml = ReportHtmlExporter.Export(printOutput);
        Assert.Contains("report-bg", previewHtml, StringComparison.Ordinal);
        Assert.DoesNotContain("class=\"report-bg\"", printHtml, StringComparison.Ordinal);
    }
}
