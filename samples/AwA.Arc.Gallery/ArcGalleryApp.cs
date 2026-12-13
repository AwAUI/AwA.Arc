using AwA.Arc.Gallery.Shell;
using AwAUI;
using AwAUI.Platform;
using AwAUI.UI;

namespace AwA.Arc.Gallery;

/// <summary>
/// Cross-platform entry point for the AwA.Arc component gallery (modeled 1:1 on ArcGallery).
/// Extension package stylesheets are registered lazily on demand when a page from that package is opened,
/// keeping startup instant and avoiding redundant CSS cascade overhead.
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
        ArcBundleControls.Register();
        ArcControls.Register();
#if !ARC_BUNDLE_CORE && !ARC_BUNDLE_AI && !ARC_BUNDLE_BLOCKS
        ArcHighlighting.Enable();
#endif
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
