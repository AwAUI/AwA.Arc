using AwA.Arc.Reporting;

namespace AwA.Arc.Reporting.Tests;

[Collection("ReportingTheme")]
public sealed class ReportControlsTests
{
    private static (ReportDefinition Def, ReportDataSource Ds) CreateMultiPageFixture()
    {
        var def = new ReportDefinition
        {
            Title = "MultiPage Demo",
            PageSettings = new ReportPageSettings
            {
                PaperSize = ReportPaperSize.Custom,
                CustomWidthMm = 180,
                CustomHeightMm = 80,
                Margins = new ReportMargins(8, 8, 8, 8),
            },
            Bands =
            [
                new ReportBand
                {
                    Kind = ReportBandKind.PageHeader,
                    HeightMm = 8,
                    Elements = [new ReportElement { Kind = ReportElementKind.Text, Text = "DEMO HEADER", WidthMm = 80, HeightMm = 6 }],
                },
                new ReportBand
                {
                    Kind = ReportBandKind.Detail,
                    HeightMm = 16,
                    Elements =
                    [
                        new ReportElement { Name = "Item", Kind = ReportElementKind.Field, Expression = "[Item]", WidthMm = 80, HeightMm = 8 },
                        new ReportElement { Kind = ReportElementKind.Barcode, BarcodeType = ReportBarcodeType.QrCode, Expression = "[Item]", XMm = 90, WidthMm = 12, HeightMm = 12 },
                    ],
                },
                new ReportBand
                {
                    Kind = ReportBandKind.PageFooter,
                    HeightMm = 8,
                    Elements = [new ReportElement { Kind = ReportElementKind.Field, Expression = "\"Page \" + PageNumber + \" / \" + TotalPages", WidthMm = 60, HeightMm = 6 }],
                },
            ],
        };
        var rows = Enumerable.Range(1, 8).Select(i => (IDictionary<string, object?>)new Dictionary<string, object?> { ["Item"] = $"ITEM-{i}" });
        return (def, ReportDataSource.FromDictionaries(rows));
    }

    [Fact]
    public void ReportViewer_RendersPages_SupportsZoomNavOverlayExportAndStates()
    {
        (ReportDefinition def, ReportDataSource ds) = CreateMultiPageFixture();
        var tpl = new PrintTemplateDefinition
        {
            Name = "Overlay Template",
            PageSettings = def.PageSettings.Clone(),
            OffsetXMm = 1.5,
            BackgroundImageBase64 = "iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAADUlEQVR42mNk+M9QDwADhgGAWjR9awAAAABJRU5ErkJggg==",
            Report = def,
        };

        var exportedFormats = new List<ReportExportFormat>();
        var viewer = new ReportViewer
        {
            Template = tpl,
            DataSource = ds,
            OnExport = (fmt, _) => exportedFormats.Add(fmt),
        };

        using var host = new ReportingHost(1100, 720);
        host.Mount(viewer);

        Assert.NotNull(host.FindBySlot("arc-report-viewer"));
        Assert.NotNull(host.FindBySlot("arc-report-page"));
        Assert.NotNull(host.FindBySlot("arc-report-bg-overlay"));
        Assert.True(viewer.TotalPages >= 2);
        Assert.Equal(1, viewer.CurrentPageNumber);

        using var bmp = host.RenderBitmap();
        Assert.True(ReportingHost.CountNonColorPixels(bmp, AwAUI.Color.White) > 500);

        // Page navigation
        viewer.NextPage();
        host.Frame();
        Assert.Equal(2, viewer.CurrentPageNumber);
        viewer.PreviousPage();
        host.Frame();
        Assert.Equal(1, viewer.CurrentPageNumber);

        // Zoom / Fit
        viewer.FitWidth(900);
        host.Frame();
        Assert.True(viewer.CurrentZoom > 0.5);
        viewer.FitPage(900, 600);
        host.Frame();
        Assert.True(viewer.CurrentZoom > 0.25);

        // Background overlay toggle
        viewer.ToggleBackgroundForm();
        host.Frame();
        Assert.False(viewer.IsBackgroundVisible);
        Assert.Null(host.FindBySlot("arc-report-bg-overlay"));

        // Print settings panel & Export menu
        viewer.TogglePrintSettings();
        viewer.ToggleExportMenu();
        host.Frame();
        Assert.NotNull(host.FindBySlot("arc-report-print-settings"));
        Assert.NotNull(host.FindBySlot("arc-report-export-menu"));

        Assert.NotNull(viewer.ExportPdf());
        Assert.NotNull(viewer.ExportHtml());
        Assert.NotNull(viewer.ExportCsv());
        Assert.NotNull(viewer.ExportXlsx());
        Assert.Equal([ReportExportFormat.Pdf, ReportExportFormat.Html, ReportExportFormat.Csv, ReportExportFormat.Xlsx], exportedFormats);

        // Loading / Error / Empty states
        viewer.Loading = true;
        host.Root.Mount(new ReportViewer { Loading = true });
        host.Frame();
        Assert.NotNull(host.FindBySlot("arc-report-loading"));

        host.Root.Mount(new ReportViewer { ErrorMessage = "Boom" });
        host.Frame();
        Assert.NotNull(host.FindBySlot("arc-report-error"));

        host.Root.Mount(new ReportViewer());
        host.Frame();
        Assert.NotNull(host.FindBySlot("arc-report-empty"));
    }

    [Fact]
    public void ReportDesigner_SupportsToolboxMoveResizeCalibrationUndoRedoJsonAndPreview()
    {
        (ReportDefinition def, ReportDataSource ds) = CreateMultiPageFixture();
        var designer = new ReportDesigner
        {
            Report = def,
            DataSource = ds,
            GridSizeMm = 2.0,
            SnapToGrid = true,
        };

        using var host = new ReportingHost(1280, 800);
        host.Mount(designer);

        Assert.NotNull(host.FindBySlot("arc-report-designer"));
        Assert.NotNull(host.FindBySlot("arc-designer-canvas"));
        Assert.NotNull(host.FindBySlot("arc-designer-inspector"));

        using var bmp = host.RenderBitmap();
        Assert.True(ReportingHost.CountNonColorPixels(bmp, AwAUI.Color.White) > 500);

        // Add elements from toolbox API & band types
        ReportElement txt = designer.AddElement(ReportElementKind.Text);
        ReportElement bc = designer.AddElement(ReportElementKind.Barcode);
        ReportBand sub = designer.AddBand(ReportBandKind.Subreport);
        ReportBand ct = designer.AddBand(ReportBandKind.CrossTab);
        host.Frame();

        Assert.Equal(ReportElementKind.Text, txt.Kind);
        Assert.Equal(ReportElementKind.Barcode, bc.Kind);
        Assert.Equal(ReportBandKind.Subreport, sub.Kind);
        Assert.Equal(ReportBandKind.CrossTab, ct.Kind);

        // Move & resize with snap-to-grid (2mm step)
        string bandId = designer.CurrentReport.Bands.First(b => b.Elements.Any(e => e.Id == txt.Id)).Id;
        Assert.True(designer.MoveElement(bandId, txt.Id, 11.3, 5.8));
        Assert.Equal(12.0, designer.CurrentReport.Bands.First(b => b.Id == bandId).Elements.First(e => e.Id == txt.Id).XMm, 2);
        Assert.Equal(6.0, designer.CurrentReport.Bands.First(b => b.Id == bandId).Elements.First(e => e.Id == txt.Id).YMm, 2);

        Assert.True(designer.ResizeElement(bandId, txt.Id, 49.2, 13.1));
        Assert.Equal(50.0, designer.CurrentReport.Bands.First(b => b.Id == bandId).Elements.First(e => e.Id == txt.Id).WidthMm, 2);
        Assert.Equal(14.0, designer.CurrentReport.Bands.First(b => b.Id == bandId).Elements.First(e => e.Id == txt.Id).HeightMm, 2);

        // Pointer drag on canvas element
        var elNodes = host.FindAllBySlot("arc-designer-element");
        Assert.NotEmpty(elNodes);
        host.Drag(elNodes[0], 32f, 16f);

        // Calibration offset update
        designer.UpdateCalibration(2.5, -1.5, 1.01, 0.99);
        host.Frame();
        Assert.NotNull(designer.CurrentTemplate);
        Assert.Equal(2.5, designer.CurrentTemplate!.OffsetXMm, 3);
        Assert.Equal(-1.5, designer.CurrentTemplate.OffsetYMm, 3);

        // Undo / Redo
        Assert.True(designer.CanUndo);
        Assert.True(designer.Undo());
        Assert.Equal(0.0, designer.CurrentTemplate!.OffsetXMm, 3);
        Assert.True(designer.CanRedo);
        Assert.True(designer.Redo());
        Assert.Equal(2.5, designer.CurrentTemplate.OffsetXMm, 3);

        // JSON save / load round-trip
        string saved = designer.SaveJson(indented: false);
        Assert.Contains("offsetXMm", saved, StringComparison.OrdinalIgnoreCase);
        Assert.True(designer.LoadJson(saved));

        // Instant preview toggle
        designer.TogglePreview();
        host.Frame();
        Assert.True(designer.IsPreviewMode);
        Assert.NotNull(host.FindBySlot("arc-report-viewer"));
        Assert.NotNull(host.FindBySlot("arc-report-page"));
    }
}
