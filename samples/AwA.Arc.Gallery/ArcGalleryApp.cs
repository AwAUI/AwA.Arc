using AwA.Arc.A2UI;
using AwA.Arc.AdvancedCharts;
using AwA.Arc.Audio;
using AwA.Arc.Blocks;
using AwA.Arc.DataGrid;
using AwA.Arc.Dock;
using AwA.Arc.Gallery.Shell;
using AwA.Arc.Graphics3D;
using AwA.Arc.Mobile;
using AwA.Arc.Pdf;
using AwA.Arc.Pro;
using AwA.Arc.Ribbon;
using AwA.Arc.RichTextEditor;
using AwA.Arc.Special;
using AwA.Arc.Special.Ai;
using AwA.Arc.Terminal;
using AwA.Arc.Video;
using AwA.Arc.Workflow;
using AwAUI;
using AwAUI.Platform;
using AwAUI.UI;

namespace AwA.Arc.Gallery;

/// <summary>
/// Cross-platform entry point for the AwA.Arc component gallery (modeled 1:1 on ArcGallery).
/// </summary>
public sealed class ArcGalleryApp : Application
{
    public ArcGalleryApp(string? initialPage = null, bool dark = false)
    {
        InitialPage = initialPage;
        Dark = dark;
    }

    public ArcGalleryApp() : this(null, false)
    {
    }

    public string? InitialPage { get; }
    public bool Dark { get; }

    public override void Initialize()
    {
        ArcControls.Register();
        ArcHighlighting.Enable();
        ArcProControls.Register();
        ArcAdvancedChartsControls.Register();
        ArcSpecialControls.Register();
        ArcSpecialAiControls.Register();
        ArcBlocksControls.Register();
        ArcMobileControls.Register();
        ArcDockControls.Register();
        ArcRibbonControls.Register();
        ArcWorkflowControls.Register();
        ArcRichTextEditorControls.Register();
        ArcDataGridControls.Register();
        ArcA2UIControls.Register();
        ArcTerminalControls.Register();
        ArcPdfControls.Register();
        ArcAudioControls.Register();
        ArcVideoControls.Register();
        ArcGraphics3DControls.Register();
        ArcTheme.Register();
        GalleryTailwind.Register();
    }

    public override void OnFrameworkInitializationCompleted()
    {
        var shell = new GalleryShell
        {
            InitialPage = InitialPage,
            InitialDark = Dark,
        };

        switch (Lifetime)
        {
            case DesktopApplicationLifetime desktop:
                desktop.MainWindow = new Window(new WindowOptions
                {
                    Title = "AwA.Arc — Component Gallery",
                    Size = new Size(1380, 880),
                })
                {
                    Content = shell,
                };
                break;
            case SingleViewApplicationLifetime singleView:
                singleView.MainView = shell;
                break;
        }
    }
}
