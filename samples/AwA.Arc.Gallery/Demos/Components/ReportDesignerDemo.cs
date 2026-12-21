using System.Runtime.CompilerServices;
using AwA.Arc.Gallery.Catalog;
using AwA.Arc.Reporting;
using AwAUI.UI;

namespace AwA.Arc.Gallery.Demos.Components;

public static partial class ReportDesignerDemo
{
    #pragma warning disable CA2255
    [ModuleInitializer]
    #pragma warning restore CA2255
    internal static void Register() => ComponentDemoRegistry.RegisterComponent("report-designer", BuildSpec);

    public static ComponentPageSpec BuildSpec()
    {
        ArcReportingControls.Register();
        return new(
            [
                new(
                    "Visual band & element designer",
                    "Drag/resize elements with snap-to-grid, inspect properties, calibrate overlay X/Y offsets, undo/redo via AOT JSON snapshots, and toggle live preview.",
                    _ => new DesignerPreview(),
                    """
                    using AwA.Arc.Reporting;

                    ArcReportingControls.Register();
                    new ReportDesigner
                    {
                        Report = definition,
                        DataSource = dataSource,
                        GridSizeMm = 2.0,
                        SnapToGrid = true,
                        OnReportChanged = updated => SaveDraft(updated),
                    };
                    """,
                    IsHero: true),
            ],
            [
                new("Report / Template", "ReportDefinition? / PrintTemplateDefinition?", "null", "Editable report definition and optional overlay calibration template."),
                new("DataSource", "ReportDataSource?", "null", "Sample data used when toggling live preview."),
                new("GridSizeMm", "double", "2.0", "Snap grid step in millimeters."),
                new("SnapToGrid", "bool", "true", "Snaps drag-move and resize operations to GridSizeMm."),
                new("OnReportChanged / OnJsonSaved", "Action<...>", "null", "Persistence callbacks invoked on edits or JSON save."),
            ]);
    }

    private sealed partial class DesignerPreview : Component
    {
        private readonly ReportDefinition _def;
        private readonly ReportDataSource _ds;

        public DesignerPreview()
        {
            (_def, _ds) = ReportViewerDemo.CreateSampleReport();
        }

        protected override Node Build() => new ReportDesigner
        {
            Class = "w-full",
            Report = _def,
            DataSource = _ds,
            GridSizeMm = 2.0,
            SnapToGrid = true,
        };
    }
}
