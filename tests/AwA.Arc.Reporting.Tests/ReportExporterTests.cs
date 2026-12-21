using System.IO.Compression;
using System.Text;
using System.Xml.Linq;
using AwA.Arc.Qr;
using AwA.Arc.Reporting;

namespace AwA.Arc.Reporting.Tests;

public sealed class ReportExporterTests
{
    private static (ReportDefinition Def, ReportDataSource Ds, RenderedReport Rendered) BuildFixture()
    {
        // Generate a real valid PNG using AwA.Arc.QrCode's zero-dependency PngEncoder!
        QrMatrix qr = QrEncoder.Encode("AWA-PNG-TEST");
        byte[] pngBytes = qr.ToPng(new QrPngOptions { ModuleSize = 2, QuietZoneModules = 1 });

        var def = new ReportDefinition
        {
            Title = "Export Fixture",
            PageSettings = new ReportPageSettings
            {
                PaperSize = ReportPaperSize.A4,
                Orientation = ReportOrientation.Landscape,
                Margins = new ReportMargins(10, 12, 10, 12),
            },
            Bands =
            [
                new ReportBand
                {
                    Kind = ReportBandKind.ReportHeader,
                    HeightMm = 28,
                    Elements =
                    [
                        new ReportElement { Kind = ReportElementKind.Text, Text = "Hello, \"World\" & <PDF>", XMm = 0, YMm = 0, WidthMm = 90, HeightMm = 8, Bold = true },
                        new ReportElement { Kind = ReportElementKind.Line, XMm = 0, YMm = 9, WidthMm = 100, HeightMm = 1, Dashed = true },
                        new ReportElement { Kind = ReportElementKind.Rect, XMm = 105, YMm = 0, WidthMm = 20, HeightMm = 10, BackgroundColor = "#EEF2F7", BorderColor = "#334155", BorderWidthMm = 0.3, CornerRadiusMm = 1.5 },
                        new ReportElement { Kind = ReportElementKind.CheckBox, XMm = 130, YMm = 1, WidthMm = 28, HeightMm = 7, Checked = true, Text = "Approved" },
                        new ReportElement { Kind = ReportElementKind.Barcode, BarcodeType = ReportBarcodeType.Code128, Text = "INV-99", XMm = 0, YMm = 12, WidthMm = 45, HeightMm = 14 },
                        new ReportElement { Kind = ReportElementKind.Image, XMm = 50, YMm = 12, WidthMm = 14, HeightMm = 14, ImageBase64 = Convert.ToBase64String(pngBytes), ImageMimeType = "image/png" },
                    ],
                },
                new ReportBand
                {
                    Kind = ReportBandKind.GroupHeader,
                    GroupLevel = 0,
                    GroupExpression = "[Group]",
                    HeightMm = 7,
                    Elements = [new ReportElement { Kind = ReportElementKind.Field, Expression = "[Group]", WidthMm = 60, HeightMm = 6 }],
                },
                new ReportBand
                {
                    Kind = ReportBandKind.Detail,
                    HeightMm = 8,
                    Elements =
                    [
                        new ReportElement { Name = "Product", Kind = ReportElementKind.Field, Expression = "[Product]", XMm = 0, WidthMm = 70, HeightMm = 6 },
                        new ReportElement { Name = "Qty", Kind = ReportElementKind.Field, Expression = "[Qty]", XMm = 75, WidthMm = 25, HeightMm = 6 },
                        new ReportElement { Name = "Price", Kind = ReportElementKind.Field, Expression = "[Price]", XMm = 105, WidthMm = 30, HeightMm = 6, Format = "N2" },
                        new ReportElement { Name = "Active", Kind = ReportElementKind.Field, Expression = "[Active]", XMm = 140, WidthMm = 20, HeightMm = 6 },
                    ],
                },
            ],
        };

        var rows = new List<IDictionary<string, object?>>
        {
            new Dictionary<string, object?> { ["Group"] = "A", ["Product"] = "Widget, \"Pro\"\nEdition", ["Qty"] = 3, ["Price"] = 19.99m, ["Active"] = true },
            new Dictionary<string, object?> { ["Group"] = "B", ["Product"] = "Gadget", ["Qty"] = 7, ["Price"] = 42.50m, ["Active"] = false },
        };

        var ds = ReportDataSource.FromDictionaries(rows);
        return (def, ds, ReportEngine.Render(def, ds));
    }

    [Fact]
    public void PdfExporter_ProducesValidPdfWithExactXrefOffsetsVectorShapesBarcodeAndEmbeddedPng()
    {
        (_, _, RenderedReport rendered) = BuildFixture();
        byte[] pdf = ReportPdfExporter.Export(rendered);
        string latin = Encoding.Latin1.GetString(pdf);

        Assert.StartsWith("%PDF-1.4\n", latin, StringComparison.Ordinal);
        Assert.Contains("/Count 1", latin, StringComparison.Ordinal);
        // Landscape A4 = 841.89 x 595.28 pt
        Assert.Contains("/MediaBox [0 0 841.89 595.28]", latin, StringComparison.Ordinal);
        Assert.Contains("/Subtype /Image", latin, StringComparison.Ordinal);
        Assert.Contains("/Filter /FlateDecode", latin, StringComparison.Ordinal);
        Assert.EndsWith("%%EOF\n", latin, StringComparison.Ordinal);

        // Verify startxref and every active xref byte offset points directly to "N 0 obj"
        int sxIdx = latin.LastIndexOf("startxref\n", StringComparison.Ordinal);
        Assert.True(sxIdx > 0);
        int xrefEnd = latin.IndexOf('\n', sxIdx + 10);
        int xrefOffset = int.Parse(latin[(sxIdx + 10)..xrefEnd].Trim());
        Assert.StartsWith("xref\n", latin[xrefOffset..], StringComparison.Ordinal);

        string[] xrefLines = latin[xrefOffset..sxIdx].Split('\n', StringSplitOptions.RemoveEmptyEntries);
        Assert.StartsWith("0000000000 65535 f", xrefLines[2], StringComparison.Ordinal);
        int objNum = 0;
        for (int i = 3; i < xrefLines.Length; i++)
        {
            string line = xrefLines[i];
            if (line.Length < 18) continue;
            objNum++;
            if (line[17] == 'n')
            {
                int offset = int.Parse(line[..10]);
                Assert.StartsWith($"{objNum} 0 obj", latin[offset..], StringComparison.Ordinal);
            }
        }
        Assert.True(objNum >= 8);
    }

    [Fact]
    public void PdfExporter_EmbedsRgbaPngWithSMask_AndCrosshairs_AndRendersMultiplePages()
    {
        byte[] rgbaPng = Convert.FromBase64String("iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAADUlEQVR42mNk+M9QDwADhgGAWjR9awAAAABJRU5ErkJggg==");
        var tpl = new PrintTemplateDefinition
        {
            Name = "RGBA Overlay",
            PageSettings = new ReportPageSettings
            {
                PaperSize = ReportPaperSize.Custom,
                CustomWidthMm = 120,
                CustomHeightMm = 60,
                Margins = ReportMargins.Uniform(6),
            },
            BackgroundImageBase64 = Convert.ToBase64String(rgbaPng),
            ShowBackgroundOnPreview = true,
            ShowBackgroundOnPrint = false,
            ShowCalibrationCrosshairs = true,
            Report = new ReportDefinition
            {
                Title = "MultiPage PDF",
                PageSettings = new ReportPageSettings { PaperSize = ReportPaperSize.Custom, CustomWidthMm = 120, CustomHeightMm = 60, Margins = ReportMargins.Uniform(6) },
                Bands =
                [
                    new ReportBand
                    {
                        Kind = ReportBandKind.Detail,
                        HeightMm = 20,
                        Elements = [new ReportElement { Kind = ReportElementKind.Field, Expression = "[Val]", WidthMm = 80, HeightMm = 10 }],
                    },
                ],
            },
        };
        var ds = ReportDataSource.FromDictionaries(
            Enumerable.Range(1, 6).Select(i => (IDictionary<string, object?>)new Dictionary<string, object?> { ["Val"] = $"V-{i}" }));
        RenderedReport cal = ReportEngine.Render(tpl, ds, calibrationPreview: true);
        Assert.True(cal.TotalPages >= 2);

        byte[] pdf = ReportPdfExporter.Export(cal);
        string latin = Encoding.Latin1.GetString(pdf);
        Assert.Contains($"/Count {cal.TotalPages}", latin, StringComparison.Ordinal);
        Assert.Contains("/SMask ", latin, StringComparison.Ordinal);
        Assert.Contains("0.85 0.2 0.2 RG", latin, StringComparison.Ordinal); // crosshairs stroke
    }

    [Fact]
    public void HtmlExporter_ProducesSemanticPrintableHtmlWithPageRulesSvgAndEscaping()
    {
        (_, _, RenderedReport rendered) = BuildFixture();
        string html = ReportHtmlExporter.Export(rendered);

        Assert.StartsWith("<!DOCTYPE html>", html, StringComparison.Ordinal);
        Assert.Contains("@page { size: 297mm 210mm; margin: 0; }", html, StringComparison.Ordinal);
        Assert.Contains("page-break-after: always", html, StringComparison.Ordinal);
        Assert.Contains("role=\"document\"", html, StringComparison.Ordinal);
        Assert.Contains("<svg", html, StringComparison.Ordinal);
        Assert.Contains("data:image/png;base64,", html, StringComparison.Ordinal);
        Assert.Contains("&lt;PDF&gt;", html, StringComparison.Ordinal);
        Assert.Contains("&amp;", html, StringComparison.Ordinal);
    }

    [Fact]
    public void CsvExporter_EscapesRfc4180FieldsAndSupportsBom()
    {
        (ReportDefinition def, ReportDataSource ds, _) = BuildFixture();
        string csv = ReportCsvExporter.Export(def, ds, includeBom: true);

        Assert.StartsWith("\uFEFFProduct,Qty,Price,Active\r\n", csv, StringComparison.Ordinal);
        Assert.Contains("\"Widget, \"\"Pro\"\"\nEdition\",3,19.99,true\r\n", csv, StringComparison.Ordinal);
        Assert.Contains("Gadget,7,42.50,false\r\n", csv, StringComparison.Ordinal);
    }

    [Fact]
    public void XlsxExporter_ProducesWellFormedOoxmlWithTypedCellsGroupsAndPrintSetup()
    {
        (ReportDefinition def, ReportDataSource ds, _) = BuildFixture();
        byte[] xlsx = ReportXlsxExporter.Export(def, ds, new ReportXlsxExportOptions { SheetName = "Sales/2026" });

        using var ms = new MemoryStream(xlsx);
        using var zip = new ZipArchive(ms, ZipArchiveMode.Read);

        string[] requiredEntries = ["[Content_Types].xml", "_rels/.rels", "xl/workbook.xml", "xl/_rels/workbook.xml.rels", "xl/styles.xml", "xl/worksheets/sheet1.xml"];
        foreach (string name in requiredEntries)
        {
            ZipArchiveEntry? entry = zip.GetEntry(name);
            Assert.NotNull(entry);
            using Stream s = entry!.Open();
            _ = XDocument.Load(s); // Ensures well-formed XML
        }

        using var sheetStream = zip.GetEntry("xl/worksheets/sheet1.xml")!.Open();
        using var reader = new StreamReader(sheetStream, Encoding.UTF8);
        string sheetXml = reader.ReadToEnd();

        Assert.Contains("outlineLevel=\"1\"", sheetXml, StringComparison.Ordinal);
        Assert.Contains("t=\"b\"", sheetXml, StringComparison.Ordinal);
        Assert.Contains("<v>19.99</v>", sheetXml, StringComparison.Ordinal);
        Assert.Contains("<pageSetup paperSize=\"9\" orientation=\"landscape\"", sheetXml, StringComparison.Ordinal);
        Assert.Contains("<pageMargins ", sheetXml, StringComparison.Ordinal);
    }
}
