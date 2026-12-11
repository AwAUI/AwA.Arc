using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using AwA.Arc;
using AwA.Arc.Gallery.Catalog;
using AwA.Arc.Motion;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Platform;
using AwAUI.UI;

namespace AwA.Arc.Tests.Fidelity;

[Collection("ArcTheme")]
public sealed class PageViewerFidelityTests
{
    [Fact]
    public void Tokens_LayoutEngine_And_Rotation_MatchOfficialSpecification()
    {
        // 1:1 TKCode.Arc PageViewerToken constants
        Assert.Equal(48.0, PageViewerTokens.ToolbarHeight);
        Assert.Equal(8.0, PageViewerTokens.ToolbarPaddingX);
        Assert.Equal(12.0, PageViewerTokens.PageSpacing);
        Assert.Equal(24.0, PageViewerTokens.CanvasPadding);
        Assert.Equal(8.0, PageViewerTokens.CanvasPaddingNarrow);
        Assert.Equal(640.0, PageViewerTokens.NarrowCanvasWidth);
        Assert.Equal(520.0, PageViewerTokens.NarrowToolbarWidth);
        Assert.Equal(56.0, PageViewerTokens.PageNumberBoxWidth);
        Assert.Equal(72.0, PageViewerTokens.ZoomMenuWidth);
        Assert.Equal(12.0, PageViewerTokens.PlaceholderRadius);
        Assert.Equal(40.0, PageViewerTokens.ArrowKeyStep);
        Assert.Equal(192L * 1024 * 1024, PageViewerTokens.DefaultRenderCacheBytes);
        Assert.Equal(16_000_000L, PageViewerTokens.MaxBasePixels);
        Assert.Equal(120, PageViewerTokens.SettleDelayMs);

        // Light & Dark OKLCH palettes both preserve crisp white paper (#FFFFFF)
        var light = PageViewerTokens.ResolvePalette(
            ArcDesignTokens.Compute(ArcThemeState.Default with { Appearance = ArcAppearance.Light }));
        var dark = PageViewerTokens.ResolvePalette(
            ArcDesignTokens.Compute(ArcThemeState.Default with { Appearance = ArcAppearance.Dark }));
        Assert.False(light.IsDark);
        Assert.True(dark.IsDark);
        Assert.Equal(Color.White, light.PaperFill);
        Assert.Equal(Color.White, dark.PaperFill);
        Assert.NotEqual(light.CanvasBackdrop, dark.CanvasBackdrop);
        Assert.NotEqual(light.PaperShadowKey, dark.PaperShadowKey);

        // PageLayoutEngine O(log n) across Single, Continuous, and TwoPage spreads
        var layout = new PageLayoutEngine
        {
            Padding = 24.0,
            Spacing = 12.0,
            Zoom = 1.0,
            Mode = PageLayoutMode.Continuous,
        };
        layout.SetPages(100, _ => new Size(400f, 500f));
        Assert.Equal(100, layout.PageCount);

        var (first, last) = layout.GetVisibleRange(0, 600, 600);
        Assert.Equal(0, first);
        Assert.Equal(1, last);

        // Jump deep to page 50 in O(log n)
        var p50 = layout.GetPageRect(50, new Size(800f, 600f));
        Assert.Equal(50, layout.PageIndexAt(p50.Y + 100, 600));
        Assert.True(layout.HitTest(new Point(p50.X + 20f, p50.Y + 20f), new Size(800f, 600f), out int hitPage, out var ptInPage));
        Assert.Equal(50, hitPage);
        Assert.Equal(20f, ptInPage.X, precision: 2);
        Assert.Equal(20f, ptInPage.Y, precision: 2);

        // TwoPage spread layout: pages (0, 1) share the same row Y, page 1 is to the right of page 0
        layout.Mode = PageLayoutMode.TwoPage;
        var spreadLeft = layout.GetPageRect(0, new Size(1000f, 600f));
        var spreadRight = layout.GetPageRect(1, new Size(1000f, 600f));
        Assert.Equal(spreadLeft.Y, spreadRight.Y, precision: 2);
        Assert.True(spreadRight.X > spreadLeft.Right);
        Assert.Equal(12.0, spreadRight.X - spreadLeft.Right, precision: 2);

        // Fit modes compute exact zoom factors
        double? fitWidthTwoPage = layout.GetFitZoom(PageFitMode.Width, new Size(1000f, 600f));
        Assert.NotNull(fitWidthTwoPage);
        Assert.Equal((1000.0 - 48.0 - 12.0) / 800.0, fitWidthTwoPage!.Value, precision: 4);

        // Rotation 90° swaps width & height
        layout.Mode = PageLayoutMode.Single;
        layout.RotationDegrees = 90;
        var rotSize = layout.GetPageSize(0);
        Assert.Equal(500f, rotSize.Width);
        Assert.Equal(400f, rotSize.Height);
        Assert.Equal(180, PageRotationHelper.RotateClockwise(90));
        Assert.Equal(0, PageRotationHelper.RotateCounterClockwise(90));

        // Zoom step table
        Assert.Equal(1.25, PageLayoutEngine.NextZoomStep(1.0));
        Assert.Equal(0.75, PageLayoutEngine.PreviousZoomStep(1.0));
    }

    [Fact]
    public void PageRenderScheduler_LRU_Eviction_And_VisibleProtection()
    {
        var layout = new PageLayoutEngine { Mode = PageLayoutMode.Continuous, Zoom = 1.0, Padding = 10.0, Spacing = 10.0 };
        using var source = new SyntheticBitmapPageSource(pageCount: 20, pageWidth: 100, pageHeight: 100);
        layout.SetPages(source.PageCount, source.GetPageSize);

        // Budget allows ~3 bitmaps of 100x100x4 = 40,000 bytes each (120,000 bytes)
        var scheduler = new PageRenderScheduler(layout)
        {
            SettleDelay = TimeSpan.Zero,
            Budget = 130_000L,
        };
        scheduler.SetSource(source);

        // View pages 0..1 -> renders 0, 1 (visible) and 2 (prefetch) = 3 bitmaps
        scheduler.Update(new PageViewState(0, 1, 1.0, 1.0, new Rect(0, 0, 200, 220)));
        scheduler.GetBitmaps(0, out var b0, out _);
        scheduler.GetBitmaps(1, out var b1, out _);
        Assert.NotNull(b0);
        Assert.NotNull(b1);
        Assert.True(scheduler.CachedBytes <= 130_000L);

        // Scroll to pages 10..11 -> pages 0..2 evicted by LRU, pages 10..11 cached and protected
        scheduler.Update(new PageViewState(10, 11, 1.0, 1.0, new Rect(0, 1100, 200, 220)));
        scheduler.GetBitmaps(10, out var b10, out _);
        scheduler.GetBitmaps(11, out var b11, out _);
        Assert.NotNull(b10);
        Assert.NotNull(b11);
        Assert.True(scheduler.CachedBytes <= 130_000L);

        // Even with Budget = 0, currently drawn visible pages 10..11 are NEVER evicted
        scheduler.Budget = 0L;
        scheduler.GetBitmaps(10, out var b10Still, out _);
        scheduler.GetBitmaps(11, out var b11Still, out _);
        Assert.NotNull(b10Still);
        Assert.NotNull(b11Still);

        // Reset disposes and clears all cached bitmaps
        scheduler.Reset();
        Assert.Equal(0, scheduler.CachedCount);
        Assert.Equal(0L, scheduler.CachedBytes);
    }

    [Fact]
    public void ZeroPerFrameDomRebuilds_And_100PageVirtualization()
    {
        using var host = new ArcTestHost(width: 720f, height: 520f);
        PageViewer? viewer = null;

        var hundredPages = new PageViewerPage[100];
        for (int i = 0; i < 100; i++)
        {
            hundredPages[i] = new PageViewerPage(
                "doc-" + i.ToString(CultureInfo.InvariantCulture),
                "Page " + (i + 1).ToString(CultureInfo.InvariantCulture),
                Width: 420f,
                Height: 560f);
        }

        host.Mount(new PageViewer
        {
            Pages = hundredPages,
            DefaultLayoutMode = PageLayoutMode.Continuous,
            ViewportHeight = 400f,
            MotionLevel = ArcMotionLevel.Off,
            OnReady = v => viewer = v,
        });

        Assert.NotNull(viewer);
        Assert.Equal(100, viewer!.PageCount);

        // Verify ZERO PaintSurface nodes anywhere in the DOM!
        Assert.Equal(0, CountByTag(host.Root.RootElement, "paint"));

        // 100-page viewport virtualization: only visible pages (1–2) materialized & painted!
        Assert.InRange(viewer.MaterializedOverlayCount, 1, 3);
        Assert.InRange(viewer.LastPaintedPageCount, 1, 3);
        Assert.True(viewer.PaintCount >= 1);

        // Snapshot BuildCount after mount
        int baselineBuilds = viewer.BuildCount;
        int baselinePaints = viewer.PaintCount;

        // 30 continuous scroll steps across the 100-page document -> 0 DOM rebuilds!
        for (int i = 0; i < 30; i++)
        {
            viewer.ScrollBy(0.0, 240.0);
            host.Frame();
        }

        // 10 continuous zoom-in & zoom-out steps -> 0 DOM rebuilds!
        for (int i = 0; i < 5; i++)
        {
            viewer.ZoomBy(1.08);
            host.Frame();
        }
        for (int i = 0; i < 5; i++)
        {
            viewer.ZoomBy(0.92);
            host.Frame();
        }

        Assert.Equal(baselineBuilds, viewer.BuildCount);
        Assert.True(viewer.PaintCount > baselinePaints);
        Assert.InRange(viewer.LastPaintedPageCount, 1, 4);
        Assert.True(viewer.ActivePage > 5);
    }

    [Fact]
    public void Toolbar_PageJump_ZoomMenu_FitModes_TwoPageSpread_And_Rotation()
    {
        using var host = new ArcTestHost(width: 820f, height: 540f);
        PageViewer? viewer = null;
        int lastRotation = 0;
        PageFitMode lastFit = PageFitMode.None;

        var pages = new PageViewerPage[6];
        for (int i = 0; i < 6; i++)
        {
            pages[i] = new PageViewerPage($"p{i}", $"Chapter {i + 1}", Width: 360f, Height: 480f);
        }

        host.Mount(new PageViewer
        {
            Pages = pages,
            ViewportHeight = 400f,
            MotionLevel = ArcMotionLevel.Off,
            RotationChanged = r => lastRotation = r,
            FitModeChanged = f => lastFit = f,
            OnReady = v => viewer = v,
        });

        Assert.NotNull(viewer);
        var root = host.FindBySlot("arc-page-viewer")!;

        // Page jump input: clear "1", type "4" + Enter -> page index 3
        var pageInput = host.FindBySlot("arc-page-viewer-page-input")!;
        host.Click(pageInput);
        host.KeyDown(pageInput, PhysicalKey.End, "End");
        host.KeyDown(pageInput, PhysicalKey.Backspace, "Backspace");
        host.KeyDown(pageInput, PhysicalKey.Delete, "Delete");
        host.TypeText("4");
        host.KeyDown(pageInput, PhysicalKey.Enter, "Enter");
        Assert.Equal(3, viewer!.ActivePage);
        Assert.Equal("3", root.GetAttribute("data-page"));

        // Zoom menu opens on click, selects 150%, then Fit Width, then Reset 100%
        Assert.Null(host.FindBySlot("arc-page-viewer-zoom-menu"));
        host.Click(host.FindBySlot("arc-page-viewer-zoom-menu-trigger")!);
        Assert.NotNull(host.FindBySlot("arc-page-viewer-zoom-menu"));

        var fitWidthBtn = host.FindBySlot("arc-page-viewer-fit-width")!;
        host.Click(fitWidthBtn);
        Assert.Equal(PageFitMode.Width, lastFit);
        Assert.Equal("width", root.GetAttribute("data-fit"));

        host.Click(host.FindBySlot("arc-page-viewer-zoom-reset")!);
        Assert.Equal(1.0, viewer.ActiveZoom, precision: 3);

        // Layout mode cycles Single -> Continuous -> TwoPage -> Single
        Assert.Equal("single", root.GetAttribute("data-layout"));
        host.Click(host.FindBySlot("arc-page-viewer-layout")!);
        Assert.Equal("continuous", root.GetAttribute("data-layout"));
        host.Click(host.FindBySlot("arc-page-viewer-layout")!);
        Assert.Equal("twopage", root.GetAttribute("data-layout"));
        host.Click(host.FindBySlot("arc-page-viewer-layout")!);
        Assert.Equal("single", root.GetAttribute("data-layout"));

        // Rotation CW & CCW (0 -> 90 -> 180 -> 90)
        host.Click(host.FindBySlot("arc-page-viewer-rotate-cw")!);
        Assert.Equal(90, lastRotation);
        Assert.Equal("90", root.GetAttribute("data-rotation"));
        host.Click(host.FindBySlot("arc-page-viewer-rotate-cw")!);
        Assert.Equal(180, lastRotation);
        host.Click(host.FindBySlot("arc-page-viewer-rotate-ccw")!);
        Assert.Equal(90, lastRotation);

        // Pan / Select toggle
        Assert.Equal("select", root.GetAttribute("data-interaction"));
        host.Click(host.FindBySlot("arc-page-viewer-mode")!);
        Assert.Equal("pan", root.GetAttribute("data-interaction"));
    }

    [Fact]
    public void KeyboardShortcuts_ImagePageSource_And_PageLayer()
    {
        using var host = new ArcTestHost(width: 720f, height: 500f);
        PageViewer? viewer = null;

        using var bmp1 = CreateCheckerBitmap(120, 160, new Color(0.2f, 0.45f, 0.9f, 1f));
        using var bmp2 = CreateCheckerBitmap(120, 160, new Color(0.1f, 0.7f, 0.45f, 1f));
        using var bmp3 = CreateCheckerBitmap(120, 160, new Color(0.85f, 0.4f, 0.2f, 1f));
        var imgSource = new ImagePageSource(new[] { bmp1, bmp2, bmp3 });

        var layer = new RecordingPageLayer();

        host.Mount(new PageViewer
        {
            PageSource = imgSource,
            DefaultLayoutMode = PageLayoutMode.Single,
            ViewportHeight = 380f,
            MotionLevel = ArcMotionLevel.Off,
            OnReady = v =>
            {
                viewer = v;
                v.AddLayer(layer);
            },
        });

        host.Frame();
        Assert.NotNull(viewer);
        Assert.Equal(3, viewer!.PageCount);
        Assert.True(layer.RenderCalls > 0);
        Assert.Equal(0, CountByTag(host.Root.RootElement, "paint"));

        // Keyboard shortcuts on focused viewport
        var viewport = host.FindBySlot("arc-page-viewer-viewport")!;
        host.KeyDown(viewport, PhysicalKey.PageDown, "PageDown");
        Assert.Equal(1, viewer.ActivePage);
        host.KeyDown(viewport, PhysicalKey.End, "End");
        Assert.Equal(2, viewer.ActivePage);
        host.KeyDown(viewport, PhysicalKey.Home, "Home");
        Assert.Equal(0, viewer.ActivePage);
        host.KeyDown(viewport, PhysicalKey.Equal, "+");
        Assert.Equal(1.25, viewer.ActiveZoom, precision: 3);
        host.KeyDown(viewport, PhysicalKey.Minus, "-");
        Assert.Equal(1.0, viewer.ActiveZoom, precision: 3);
        host.KeyDown(viewport, PhysicalKey.KeyR, "r");
        Assert.Equal(90, viewer.ActiveRotation);
    }

    [Fact]
    public void MotionCompliance_ZeroIdleTimers_And_GalleryDemoRegistration()
    {
        using var host = new ArcTestHost(width: 720f, height: 500f);
        PageViewer? viewer = null;

        host.Mount(new PageViewer
        {
            Pages =
            [
                new("a", "Page A", 360f, 460f),
                new("b", "Page B", 360f, 460f),
            ],
            DefaultLayoutMode = PageLayoutMode.Continuous,
            ViewportHeight = 360f,
            MotionLevel = ArcMotionLevel.Full,
            OnReady = v => viewer = v,
        });

        Assert.NotNull(viewer);
        // Idle at rest: zero running animation loops
        Assert.False(viewer!.IsAnimating);

        // Trigger spring zoom in Full motion, flush the toolbar label commit, then verify 0 DOM rebuilds across all spring frames!
        viewer.ZoomIn();
        Assert.True(viewer.IsAnimating);
        host.Frame();
        int buildsDuringSpring = viewer.BuildCount;
        for (int i = 0; i < 120 && viewer.IsAnimating; i++)
        {
            host.AdvanceClock(16);
        }
        Assert.False(viewer.IsAnimating);
        Assert.Equal(buildsDuringSpring, viewer.BuildCount);
        Assert.Equal(1.25, viewer.DisplayZoom, precision: 2);

        // Gallery demo registration + Light & Dark theme rendering check
        var entry = GalleryCatalog.AllComponents.Single(c => c.Slug == "page-viewer");
        var spec = ComponentDemoRegistry.Get(entry);
        Assert.NotNull(spec);
        Assert.True(spec.Examples.Count >= 3);
        Assert.NotNull(spec.Examples[0].Playground);

        var playground = spec.Examples[0].Playground!;
        var defaults = new Dictionary<string, object>(StringComparer.Ordinal);
        foreach (var knob in playground.Knobs)
        {
            defaults[knob.Name] = knob.DefaultValue;
        }
        var toasts = new ToastStore();

        using (var lightHost = new ArcTestHost(width: 720f, height: 520f))
        {
            ArcThemeManager.ApplyToRoot(lightHost.Root, ArcThemeState.Default with { Appearance = ArcAppearance.Light });
            lightHost.Mount(playground.CreatePreview(defaults, toasts));
            Assert.NotEmpty(lightHost.FindAllBySlot("arc-page-viewer"));
            Assert.Equal(0, CountByTag(lightHost.Root.RootElement, "paint"));
            using var bmpLight = lightHost.RenderBitmap();
            Assert.True(ArcTestHost.CountNonColorPixels(bmpLight, Color.White) > 500);
        }

        using (var darkHost = new ArcTestHost(width: 720f, height: 520f))
        {
            ArcThemeManager.ApplyToRoot(darkHost.Root, ArcThemeState.Default with { Appearance = ArcAppearance.Dark });
            darkHost.Mount(playground.CreatePreview(defaults, toasts));
            Assert.NotEmpty(darkHost.FindAllBySlot("arc-page-viewer"));
            Assert.Equal(0, CountByTag(darkHost.Root.RootElement, "paint"));
            using var bmpDark = darkHost.RenderBitmap();
            Assert.True(ArcTestHost.CountNonColorPixels(bmpDark, Color.Black) > 500);
        }
    }

    // ---- Test Helpers ----

    private static int CountByTag(Element root, string tag)
    {
        int count = string.Equals(root.Tag, tag, StringComparison.Ordinal) ? 1 : 0;
        foreach (var child in root.Children)
        {
            if (child is Element el)
            {
                count += CountByTag(el, tag);
            }
        }
        return count;
    }

    private static Bitmap CreateCheckerBitmap(int w, int h, Color accent)
    {
        var bmp = new Bitmap(new PixelSize(w, h));
        bmp.Clear(accent);
        return bmp;
    }

    private sealed class SyntheticBitmapPageSource : IPageSource, IDisposable
    {
        private readonly int _count;
        private readonly int _w;
        private readonly int _h;

        public SyntheticBitmapPageSource(int pageCount, int pageWidth, int pageHeight)
        {
            _count = pageCount;
            _w = pageWidth;
            _h = pageHeight;
        }

        public int PageCount => _count;
        public event EventHandler? PagesChanged;

        public Size GetPageSize(int pageIndex) => new(_w, _h);

        public ValueTask<PageImage?> RenderAsync(PageRenderRequest request, CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var bmp = new Bitmap(request.TargetSize);
            bmp.Clear(new Color(0.95f, 0.96f, 0.98f, 1f));
            return ValueTask.FromResult<PageImage?>(new PageImage(bmp, ownsBitmap: true));
        }

        public void RaiseChanged() => PagesChanged?.Invoke(this, EventArgs.Empty);
        public void Dispose() { }
    }

    private sealed class RecordingPageLayer : PageLayer
    {
        public int RenderCalls { get; private set; }

        protected internal override void Render(DrawingContext context, in PageLayerContext page)
        {
            RenderCalls++;
            context.FillRect(new Rect(page.PageBounds.X + 8f, page.PageBounds.Y + 8f, 24f, 6f), new Color(0.18f, 0.42f, 1f, 0.4f));
        }
    }
}
