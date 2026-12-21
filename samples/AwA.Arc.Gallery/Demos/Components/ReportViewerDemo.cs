using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using AwA.Arc.Gallery.Catalog;
using AwA.Arc.Reporting;
using AwAUI.UI;

namespace AwA.Arc.Gallery.Demos.Components;

public static partial class ReportViewerDemo
{
    #pragma warning disable CA2255
    [ModuleInitializer]
    #pragma warning restore CA2255
    internal static void Register() => ComponentDemoRegistry.RegisterComponent("report-viewer", BuildSpec);

    internal static (ReportDefinition Def, ReportDataSource Ds) CreateSampleReport()
    {
        var def = new ReportDefinition
        {
            Title = "Dispatch Summary",
            PageSettings = new ReportPageSettings
            {
                PaperSize = ReportPaperSize.Custom,
                CustomWidthMm = 180,
                CustomHeightMm = 92,
                Margins = new ReportMargins(8, 8, 8, 8),
            },
            Bands =
            [
                new ReportBand
                {
                    Kind = ReportBandKind.PageHeader,
                    HeightMm = 10,
                    Elements =
                    [
                        new ReportElement { Kind = ReportElementKind.Text, Text = "DISPATCH SUMMARY", WidthMm = 110, HeightMm = 7 },
                    ],
                },
                new ReportBand
                {
                    Kind = ReportBandKind.Detail,
                    HeightMm = 14,
                    Elements =
                    [
                        new ReportElement { Name = "Item", Kind = ReportElementKind.Field, Expression = "[Item]", WidthMm = 80, HeightMm = 7 },
                        new ReportElement { Name = "Qty", Kind = ReportElementKind.Field, Expression = "[Qty]", XMm = 86, WidthMm = 30, HeightMm = 7 },
                        new ReportElement { Kind = ReportElementKind.Barcode, BarcodeType = ReportBarcodeType.QrCode, Expression = "[Item]", XMm = 132, WidthMm = 11, HeightMm = 11 },
                    ],
                },
                new ReportBand
                {
                    Kind = ReportBandKind.PageFooter,
                    HeightMm = 8,
                    Elements =
                    [
                        new ReportElement { Kind = ReportElementKind.Field, Expression = "\"Page \" + PageNumber + \" / \" + TotalPages", WidthMm = 70, HeightMm = 6 },
                    ],
                },
            ],
        };

        var rows = Enumerable.Range(1, 8)
            .Select(i => (IDictionary<string, object?>)new Dictionary<string, object?>
            {
                ["Item"] = $"PKG-2026-{i:000}",
                ["Qty"] = $"{i * 5} pcs",
            });
        return (def, ReportDataSource.FromDictionaries(rows));
    }

    public static ComponentPageSpec BuildSpec()
    {
        ArcReportingControls.Register();
        return new(
            [
                new(
                    "Multi-page report previewer",
                    "Navigate paginated band reports with zoom/fit controls, pre-printed form overlay toggles, print settings, and PDF/HTML/CSV/XLSX export.",
                    toasts => new ViewerPreview { Toasts = toasts },
                    """
                    using AwA.Arc.Reporting;

                    ArcReportingControls.Register();
                    new ReportViewer
                    {
                        Report = definition,
                        DataSource = dataSource,
                        InitialZoom = 0.85,
                        OnExport = (format, bytes) => SaveFile(format, bytes),
                    };
                    """,
                    IsHero: true),
            ],
            [
                new("Report / Template", "ReportDefinition? / PrintTemplateDefinition?", "null", "Band report definition or pre-printed overlay template."),
                new("DataSource", "ReportDataSource?", "null", "Reflection-free tabular data source bound to band expressions."),
                new("InitialZoom", "double", "0.85", "Starting zoom factor clamped between 0.25 and 3.0."),
                new("ShowPrintSettings", "bool", "false", "Opens the collapsible print settings panel on mount."),
                new("OnExport", "Action<ReportExportFormat, byte[]>?", "null", "Receives exported PDF/HTML/CSV/XLSX payload bytes."),
            ]);
    }

    private sealed partial class ViewerPreview : Component
    {
        private readonly ReportDefinition _def;
        private readonly ReportDataSource _ds;
        public ToastStore? Toasts { get; set; }

        public ViewerPreview()
        {
            (_def, _ds) = CreateSampleReport();
        }

        protected override Node Build() => new ReportViewer
        {
            Class = "w-full",
            Report = _def,
            DataSource = _ds,
            ViewportHeightPx = 460.0,
            OnExport = (fmt, bytes) => Toasts?.Show(new ToastOptions
            {
                Title = $"Exported {fmt}",
                Description = $"{bytes.Length:N0} bytes",
                Tone = ToastTone.Success,
                DurationMs = 2000,
            }),
        };
    }
}
