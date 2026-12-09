using System;
using System.Collections.Generic;
using System.IO;
using AwA.Arc;
using AwA.Arc.Motion;
using AwA.Arc.Special;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Platform;
using AwAUI.Render;
using AwAUI.Text;
using AwAUI.Text.Testing;
using AwAUI.UI;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Special.Tests.Fidelity;

[Collection("SpecialTheme")]
public sealed class LightboxGalleryFidelityTests
{
    private const string ShotDir = "/Users/token/.gemini/antigravity-cli/brain/6839cff4-3554-4b62-9bb5-3c4e5700bf78/scratch/shots";

    [Fact]
    public void GridMath_MatchesOfficialResponsiveColumnsAndTileGeometry()
    {
        // Auto-fit: floor((width + spacing) / (minTile + spacing))
        Assert.Equal(4, LightboxGalleryGridMath.ColumnsFor(640, 0, 140, 8));
        Assert.Equal(3, LightboxGalleryGridMath.ColumnsFor(560, 0, 160, 8));
        Assert.Equal(1, LightboxGalleryGridMath.ColumnsFor(120, 0, 160, 8));
        Assert.Equal(3, LightboxGalleryGridMath.ColumnsFor(double.NaN, 0, 160, 8));
        Assert.Equal(5, LightboxGalleryGridMath.ColumnsFor(300, 5, 160, 8));

        // 3 columns of 3:2 tiles at 640px width with 8px spacing: tileW = (640 - 16) / 3 = 208, tileH = 208 / 1.5
        var (w, h, cols) = LightboxGalleryGridMath.ComputeTile(640, 3, 160, 1.5, 8);
        Assert.Equal(3, cols);
        Assert.Equal(208.0, w, 3);
        Assert.Equal(208.0 / 1.5, h, 3);

        // 12 tiles -> 4 rows
        double totalH = LightboxGalleryGridMath.ComputeGridHeight(12, 640, 3, 160, 1.5, 8);
        Assert.Equal(4 * h + 3 * 8.0, totalH, 3);
    }

    [Fact]
    public void PanZoom_KeepsAnchorFixed_InterpolatesWithoutDrift_AndClampsToViewport()
    {
        var anchor = (X: 310.0, Y: 215.0);
        var zoomed = LightboxPanZoom.Identity.ZoomBy(2.5, anchor.X, anchor.Y, 1.0, 4.0);
        Assert.Equal(2.5, zoomed.Zoom, 4);

        // The world point under anchor before zoom stays at the exact same screen point after zoom.
        var (sx, sy) = zoomed.WorldToScreen(anchor.X, anchor.Y);
        Assert.Equal(anchor.X, sx, 4);
        Assert.Equal(anchor.Y, sy, 4);

        // Mid-interpolation (t = 0.5) MUST ALSO keep the anchor stationary (unlike naive origin lerp).
        var mid = LightboxPanZoom.Interpolate(LightboxPanZoom.Identity, zoomed, 0.5);
        var (mx, my) = mid.WorldToScreen(anchor.X, anchor.Y);
        Assert.Equal(anchor.X, mx, 4);
        Assert.Equal(anchor.Y, my, 4);

        // Clamp keeps smaller photo centered and larger photo covering viewport edges.
        var viewport = new Size(800f, 600f);
        var photo = new Rect(100f, 100f, 600f, 400f);
        var overPanned = LightboxPanZoom.Identity.ZoomBy(2.5, 400.0, 300.0, 1.0, 4.0).PanBy(2000.0, -2000.0);
        var clamped = LightboxPanZoom.Clamp(overPanned, photo, viewport);
        Rect screen = clamped.WorldToScreen(photo);
        Assert.True(screen.Left <= 0.01f, $"Expected Left <= 0, got {screen.Left}");
        Assert.True(screen.Right >= viewport.Width - 0.01f, $"Expected Right >= viewport width, got {screen.Right}");
        Assert.True(screen.Top <= 0.01f, $"Expected Top <= 0, got {screen.Top}");
        Assert.True(screen.Bottom >= viewport.Height - 0.01f, $"Expected Bottom >= viewport height, got {screen.Bottom}");
    }

    [Fact]
    public void FlightAndGestureMath_MatchOfficialSpecs()
    {
        // Fitted photo rect inside 960x640 with desktop margin (72, 64) -> avail 816x512
        var fittedLandscape = LightboxFlightMath.ComputeFittedPhotoRect(new Size(960f, 640f), 72, 64, 1.5);
        Assert.Equal(512f, fittedLandscape.Height, 2);
        Assert.Equal(768f, fittedLandscape.Width, 2);
        Assert.Equal(96f, fittedLandscape.X, 2);
        Assert.Equal(64f, fittedLandscape.Y, 2);

        // Portrait 2:3 photo inside 960x640 -> height-limited 512, width = 512 * 2/3
        var fittedPortrait = LightboxFlightMath.ComputeFittedPhotoRect(new Size(960f, 640f), 72, 64, 2.0 / 3.0);
        Assert.Equal(512f, fittedPortrait.Height, 2);
        Assert.Equal(512f * (2f / 3f), fittedPortrait.Width, 2);

        // Crop rect preserves aspect ratio without distortion
        var crop = LightboxFlightMath.ComputeCropRect(900, 600, 1.0);
        Assert.Equal(150f, crop.X, 2);
        Assert.Equal(0f, crop.Y, 2);
        Assert.Equal(600f, crop.Width, 2);
        Assert.Equal(600f, crop.Height, 2);

        // Flight corner radius melts linearly from 16px to 0px
        Assert.Equal(16f, LightboxFlightMath.FlightCornerRadius(16, 0.0), 3);
        Assert.Equal(8f, LightboxFlightMath.FlightCornerRadius(16, 0.5), 3);
        Assert.Equal(0f, LightboxFlightMath.FlightCornerRadius(16, 1.0), 3);

        // Dismiss progress, pull shrink, scrim/chrome attenuation
        Assert.Equal(0.5, LightboxFlightMath.DismissProgress(160, 640), 4);
        Assert.Equal(1.0 - 0.09, LightboxFlightMath.PullScale(0.5), 4);
        Assert.Equal(1.0 - 0.375, LightboxFlightMath.ScrimAlpha(1.0, 0.5), 4);
        Assert.Equal(0.5, LightboxFlightMath.ChromeAlpha(1.0, 0.5), 4);

        // Dismiss threshold: > 18% of height OR velocity > 700 px/s in same direction
        Assert.False(LightboxFlightMath.ShouldDismiss(80, 100, 640));
        Assert.True(LightboxFlightMath.ShouldDismiss(130, 0, 640));
        Assert.True(LightboxFlightMath.ShouldDismiss(40, 820, 640));
        Assert.False(LightboxFlightMath.ShouldDismiss(40, -820, 640));

        // Swipe snap point selection (flick velocity > 360 advances one photo)
        Assert.Equal(2, LightboxFlightMath.SelectSwipeTarget(1, 5, -20, -450, 992));
        Assert.Equal(0, LightboxFlightMath.SelectSwipeTarget(1, 5, 20, 450, 992));
        Assert.Equal(1, LightboxFlightMath.SelectSwipeTarget(1, 5, -40, 0, 992));
        Assert.Equal(2, LightboxFlightMath.SelectSwipeTarget(1, 5, -550, 0, 992));
    }

    [Fact]
    public void LightboxGallery_FlightOpen_Navigation_ZoomPan_Swipe_PullDismiss_ZeroPerFrameDomRebuilds()
    {
        using var host = new SpecialTestHost(width: 960f, height: 640f);
        int lastIdx = -1;
        LightboxGalleryImage? lastImg = null;
        bool lastZoomed = false;
        LightboxGallery? gallery = null;

        host.Mount(new Div
        {
            Class = "flex w-full justify-center p-6",
            Children =
            [
                new LightboxGallery
                {
                    MaxWidth = 640.0,
                    MinTileWidth = 140.0,
                    OnReady = g => gallery = g,
                    OnOpenIndexChanged = (idx, img) =>
                    {
                        lastIdx = idx;
                        lastImg = img;
                    },
                    OnZoomChanged = z => lastZoomed = z,
                },
            ],
        });

        Assert.NotNull(gallery);
        var root = host.FindBySlot("arc-lightbox-gallery")!;
        var tiles = host.FindAllBySlot("arc-lightbox-gallery-tile");
        Assert.Equal(12, tiles.Count);
        Assert.Equal("false", root.GetAttribute("data-open"));

        // 1. Tile hover smoothly scales tile media with ZERO DOM rebuilds.
        var surfacesInitial = host.FindAll(static e => e is DrawingSurfaceElement);
        host.MoveTo(tiles[1]);
        for (int i = 0; i < 12; i++) host.AdvanceClock(16);
        AssertSameElements(surfacesInitial, host.FindAll(static e => e is DrawingSurfaceElement));

        // 2. Click tile 1 -> opens lightbox and starts shared-element flight (progress 0 -> 1).
        host.Click(tiles[1]);
        Assert.Equal(1, lastIdx);
        Assert.NotNull(lastImg);
        Assert.Equal("true", root.GetAttribute("data-open"));
        var viewer = host.FindBySlot("arc-lightbox-gallery-viewer")!;
        var viewportBefore = host.FindBySlot("arc-lightbox-gallery-viewport")!;
        Assert.IsType<DrawingSurfaceElement>(viewportBefore);

        // Mid-flight check: progress strictly between 0 and 1, same DrawingSurfaceElement retained!
        for (int i = 0; i < 6; i++) host.AdvanceClock(16);
        Assert.InRange(gallery!.FlightProgress, 0.05, 0.99);
        Assert.Same(viewportBefore, host.FindBySlot("arc-lightbox-gallery-viewport"));

        // Settle open flight.
        for (int i = 0; i < 50; i++) host.AdvanceClock(16);
        Assert.Equal(1.0, gallery.FlightProgress, 2);
        Assert.Equal(1.0, gallery.ScrimProgress, 2);
        Assert.Equal(1.0, gallery.ChromeProgress, 2);
        Assert.Same(viewportBefore, host.FindBySlot("arc-lightbox-gallery-viewport"));

        // 3. Keyboard navigation: ArrowRight -> 2, ArrowLeft -> 1, End -> 11, Home -> 0.
        host.KeyDown(viewer, PhysicalKey.ArrowRight, "ArrowRight");
        Assert.Equal(2, lastIdx);
        for (int i = 0; i < 70; i++) host.AdvanceClock(16);
        Assert.Equal(0.0, gallery.SlideOffset, 1);
        Assert.Same(viewportBefore, host.FindBySlot("arc-lightbox-gallery-viewport"));

        host.KeyDown(viewer, PhysicalKey.ArrowLeft, "ArrowLeft");
        Assert.Equal(1, lastIdx);
        for (int i = 0; i < 70; i++) host.AdvanceClock(16);

        host.KeyDown(viewer, PhysicalKey.End, "End");
        Assert.Equal(11, lastIdx);
        for (int i = 0; i < 70; i++) host.AdvanceClock(16);

        host.KeyDown(viewer, PhysicalKey.Home, "Home");
        Assert.Equal(0, lastIdx);
        for (int i = 0; i < 70; i++) host.AdvanceClock(16);

        // 4. Double-click photo center zooms to 2.5x with zero per-frame DOM rebuilds.
        var center = new Point(480f, 320f);
        host.ClickAt(center);
        host.AdvanceClock(64);
        host.ClickAt(center);
        Assert.True(lastZoomed);
        Assert.True(gallery.IsZoomed);
        for (int i = 0; i < 35; i++) host.AdvanceClock(16);
        Assert.InRange(gallery.CurrentView.Zoom, 2.45, 2.55);
        Assert.Same(viewportBefore, host.FindBySlot("arc-lightbox-gallery-viewport"));

        // 5. Drag while zoomed pans without closing or rebuilding DOM.
        var originBeforePan = gallery.CurrentView.OriginX;
        host.PointerDown(center);
        host.AdvanceClock(16);
        host.PointerMove(new Point(center.X - 60f, center.Y - 30f));
        host.AdvanceClock(16);
        host.PointerUp(new Point(center.X - 60f, center.Y - 30f));
        for (int i = 0; i < 30; i++) host.AdvanceClock(16);
        Assert.NotEqual(originBeforePan, gallery.CurrentView.OriginX);
        Assert.Same(viewportBefore, host.FindBySlot("arc-lightbox-gallery-viewport"));

        // 6. Key '0' resets zoom back to 1.0x.
        host.KeyDown(viewer, PhysicalKey.Digit0, "0");
        Assert.False(lastZoomed);
        for (int i = 0; i < 35; i++) host.AdvanceClock(16);
        Assert.InRange(gallery.CurrentView.Zoom, 0.99, 1.01);

        // 7. Horizontal swipe left advances from 0 -> 1.
        host.PointerDown(new Point(640f, 320f));
        host.AdvanceClock(16);
        host.PointerMove(new Point(420f, 322f));
        host.AdvanceClock(16);
        host.PointerMove(new Point(220f, 324f));
        host.AdvanceClock(16);
        host.PointerUp(new Point(220f, 324f));
        Assert.Equal(1, lastIdx);
        for (int i = 0; i < 70; i++) host.AdvanceClock(16);
        Assert.Equal(0.0, gallery.SlideOffset, 1);

        // 8. Slow small vertical pull snaps back; large/fast vertical pull dismisses lightbox.
        host.PointerDown(new Point(480f, 300f));
        host.AdvanceClock(100);
        host.PointerMove(new Point(480f, 320f));
        host.AdvanceClock(100);
        host.PointerMove(new Point(480f, 340f));
        host.AdvanceClock(100);
        host.PointerUp(new Point(480f, 340f));
        Assert.True(gallery.IsOpen);
        for (int i = 0; i < 60; i++) host.AdvanceClock(16);
        Assert.Equal(0.0, gallery.DismissOffset, 1);

        // Large vertical pull (> 18% of 640 = 115.2px) closes lightbox & flies back into tile 1.
        host.PointerDown(new Point(480f, 220f));
        host.AdvanceClock(16);
        host.PointerMove(new Point(480f, 360f));
        host.AdvanceClock(16);
        host.PointerMove(new Point(480f, 420f));
        host.AdvanceClock(16);
        host.PointerUp(new Point(480f, 420f));
        Assert.Equal(-1, lastIdx);
        Assert.Null(lastImg);
        for (int i = 0; i < 50; i++) host.AdvanceClock(16);
        Assert.False(gallery.IsOpen);
        Assert.Null(host.FindBySlot("arc-lightbox-gallery-viewer"));

        // 9. Clicking dark backdrop beside photo closes lightbox.
        gallery.Open(0);
        host.Frame();
        for (int i = 0; i < 45; i++) host.AdvanceClock(16);
        Assert.True(gallery.IsOpen);
        host.ClickAt(new Point(12f, 320f)); // left margin beside photo
        Assert.Equal(-1, lastIdx);
        for (int i = 0; i < 50; i++) host.AdvanceClock(16);
        Assert.False(gallery.IsOpen);

        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void LightboxGallery_ReducedAndOffMotion_ComplyWithMotionLevels()
    {
        // Reduced motion: fades instead of flying, tile hover does not scale.
        using (var host = new SpecialTestHost(width: 900f, height: 600f))
        {
            LightboxGallery? gallery = null;
            host.Mount(new LightboxGallery
            {
                MotionLevel = ArcMotionLevel.Reduced,
                OnReady = g => gallery = g,
            });
            var tiles = host.FindAllBySlot("arc-lightbox-gallery-tile");
            host.Click(tiles[2]);
            Assert.NotNull(gallery);
            Assert.Equal(1.0, gallery!.FlightProgress, 3); // no flight, fades instead
            Assert.True(gallery.ScrimProgress < 1.0);
            for (int i = 0; i < 20; i++) host.AdvanceClock(16);
            Assert.Equal(1.0, gallery.ScrimProgress, 2);

            gallery.ShowNext();
            host.Frame();
            Assert.Equal(0.0, gallery.SlideOffset, 3); // cross-fades instead of sliding
            for (int i = 0; i < 20; i++) host.AdvanceClock(16);

            gallery.Close();
            host.Frame();
            for (int i = 0; i < 20; i++) host.AdvanceClock(16);
            Assert.False(gallery.IsOpen);
            Assert.Empty(host.Diagnostics);
        }

        // Motion Off: snaps immediately in 0ms.
        using (var host = new SpecialTestHost(width: 900f, height: 600f))
        {
            LightboxGallery? gallery = null;
            host.Mount(new LightboxGallery
            {
                MotionLevel = ArcMotionLevel.Off,
                OnReady = g => gallery = g,
            });
            gallery!.Open(3);
            host.Frame();
            Assert.Equal(1.0, gallery.FlightProgress, 3);
            Assert.Equal(1.0, gallery.ScrimProgress, 3);
            Assert.Equal(1.0, gallery.ChromeProgress, 3);
            gallery.Close();
            host.Frame();
            Assert.False(gallery.IsOpen);
            Assert.Null(host.FindBySlot("arc-lightbox-gallery-viewer"));
            Assert.Empty(host.Diagnostics);
        }
    }

    [Fact]
    public void LightboxGallery_SupportsRealBitmapsAndFilmstrip()
    {
        var bmp = CreateCheckerBitmap(64, 48);
        using var host = new SpecialTestHost(width: 800f, height: 560f);
        host.Mount(new LightboxGallery
        {
            ShowFilmstrip = true,
            DefaultOpenIndex = 0,
            Images =
            [
                new LightboxGalleryImage { Id = "bmp-1", Title = "Studio Sample", Caption = "Custom bitmap image", Source = bmp },
                new LightboxGalleryImage { Id = "bmp-2", Title = "Aurora", Caption = "Second image", SceneIndex = 9, AspectRatio = 2.0 },
            ],
        });

        Assert.NotNull(host.FindBySlot("arc-lightbox-gallery-filmstrip"));
        Assert.Equal(2, host.FindAllBySlot("arc-lightbox-gallery-filmstrip-item").Count);
        using var rendered = host.RenderBitmap();
        Assert.True(SpecialTestHost.CountNonColorPixels(rendered, Color.White) > 5000);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void LightboxGallery_RenderVisualVerificationScreenshots()
    {
        Directory.CreateDirectory(ShotDir);

        // 1. Default Light state: Official 4-column square Preview grid (12 ArcGallery landscapes, 640px max-width).
        RenderVisualShot(
            Path.Combine(ShotDir, "LightboxGallery_default.png"),
            width: 760f,
            height: 600f,
            appearance: ArcAppearance.Light,
            rootNode: new Div
            {
                Class = "flex h-full w-full flex-col items-center justify-center bg-background p-8 gap-4",
                Children =
                [
                    new LightboxGallery
                    {
                        MaxWidth = 640.0,
                        MinTileWidth = 140.0,
                        Label = "Walking trip photos",
                    },
                ],
            });

        // 2. Interactive state: Open lightbox viewer over the grid with blurred dark scrim, full-frame Harbour dusk photo,
        //    crisp 2 / 12 counter, raised circular PhotosIconButton discs (ZoomOut, ZoomIn, Close, Prev, Next), and caption.
        RenderVisualShot(
            Path.Combine(ShotDir, "LightboxGallery_interactive.png"),
            width: 960f,
            height: 620f,
            appearance: ArcAppearance.Light,
            rootNode: new Div
            {
                Class = "flex h-full w-full items-center justify-center bg-background p-8",
                Children =
                [
                    new LightboxGallery
                    {
                        MaxWidth = 640.0,
                        MinTileWidth = 140.0,
                        Label = "Walking trip photos",
                    },
                ],
            },
            interact: (root, clock, runFrame) =>
            {
                var tiles = FindAllBySlot(root.RootElement, "arc-lightbox-gallery-tile");
                var targetTile = tiles[1]; // Harbour dusk (portrait 600x800 opened from square tile!)
                var pt = targetTile.GetBoundingClientRect().Center;
                root.Input.DispatchPointer(new RawPointerEvent(RawPointerEventType.Move, PointerType.Mouse, 1, pt, PointerButtons.None, PointerButtons.None, KeyModifiers.None, TimeSpan.FromMilliseconds(16)));
                root.Input.DispatchPointer(new RawPointerEvent(RawPointerEventType.Down, PointerType.Mouse, 1, pt, PointerButtons.Left, PointerButtons.Left, KeyModifiers.None, TimeSpan.FromMilliseconds(32)));
                root.Input.DispatchPointer(new RawPointerEvent(RawPointerEventType.Up, PointerType.Mouse, 1, pt, PointerButtons.Left, PointerButtons.None, KeyModifiers.None, TimeSpan.FromMilliseconds(48)));
                runFrame();
                // Advance through the 0.46s shared-element open spring so full lightbox & chrome settle crisply.
                for (int i = 0; i < 48; i++)
                {
                    clock.Advance(TimeSpan.FromMilliseconds(16));
                    runFrame();
                }
            });

        // 3. Dark theme state: Official 3-column 3:2 WideTiles grid in Dark mode with tile 4 (Night pass) hovered.
        RenderVisualShot(
            Path.Combine(ShotDir, "LightboxGallery_dark.png"),
            width: 760f,
            height: 640f,
            appearance: ArcAppearance.Dark,
            rootNode: new Div
            {
                Class = "flex h-full w-full flex-col items-center justify-center bg-background p-8 gap-4",
                Children =
                [
                    new LightboxGallery
                    {
                        MaxWidth = 640.0,
                        Columns = 3,
                        TileAspectRatio = 1.5,
                        MaxZoom = 6.0,
                        Label = "Walking trip photos",
                    },
                ],
            },
            interact: (root, clock, runFrame) =>
            {
                var tiles = FindAllBySlot(root.RootElement, "arc-lightbox-gallery-tile");
                var pt = tiles[4].GetBoundingClientRect().Center;
                root.Input.DispatchPointer(new RawPointerEvent(RawPointerEventType.Move, PointerType.Mouse, 1, pt, PointerButtons.None, PointerButtons.None, KeyModifiers.None, TimeSpan.FromMilliseconds(16)));
                runFrame();
                for (int i = 0; i < 20; i++)
                {
                    clock.Advance(TimeSpan.FromMilliseconds(16));
                    runFrame();
                }
            });

        Assert.True(File.Exists(Path.Combine(ShotDir, "LightboxGallery_default.png")));
        Assert.True(File.Exists(Path.Combine(ShotDir, "LightboxGallery_interactive.png")));
        Assert.True(File.Exists(Path.Combine(ShotDir, "LightboxGallery_dark.png")));
    }

    private static Bitmap CreateCheckerBitmap(int width, int height)
    {
        var bmp = new Bitmap(new PixelSize(width, height));
        for (int y = 0; y < height; y++)
        {
            var row = bmp.GetRow(y);
            for (int x = 0; x < width; x++)
            {
                bool light = ((x / 8) + (y / 8)) % 2 == 0;
                int offset = x * 4;
                row[offset + 0] = light ? (byte)230 : (byte)45;
                row[offset + 1] = light ? (byte)215 : (byte)95;
                row[offset + 2] = light ? (byte)190 : (byte)145;
                row[offset + 3] = 255;
            }
        }
        return bmp;
    }

    private static void AssertSameElements(IReadOnlyList<Element> expected, IReadOnlyList<Element> actual)
    {
        Assert.Equal(expected.Count, actual.Count);
        for (int i = 0; i < expected.Count; i++)
        {
            Assert.Same(expected[i], actual[i]);
        }
    }

    private static void RenderVisualShot(
        string outputPath,
        float width,
        float height,
        ArcAppearance appearance,
        Node rootNode,
        Action<UIRoot, ManualUIClock, Action>? interact = null)
    {
        ArcControls.Register();
        ArcTheme.Register();
        ArcSpecialControls.Register();
        ArcThemeManager.Apply(ArcThemeState.Default with { Appearance = appearance });

        const float scale = 2f;
        var textEngine = CreateShotTextEngine();
        var pipeline = new RenderPipeline(textEngine) { IncludeAppStyleSheets = true };
        pipeline.SetViewport(new Size(width, height), scale);
        var clock = new ManualUIClock();
        using var backend = new SoftwareRenderBackend();
        var root = new UIRoot { Pipeline = pipeline, Clock = clock };
        var diagnostics = new List<UIDiagnostic>();
        root.Diagnostic += diagnostics.Add;
        ArcTheme.Attach(root);

        void RunFrames()
        {
            for (int i = 0; i < 20; i++)
            {
                root.RunFrame();
                if (!root.NeedsFrame) return;
            }
        }

        try
        {
            root.Mount(rootNode);
            RunFrames();
            interact?.Invoke(root, clock, RunFrames);
            RunFrames();

            var px = PixelSize.FromSize(pipeline.Viewport, scale);
            using var target = (BitmapRenderTarget)backend.CreateOffscreenTarget(px, scale);
            target.Render(pipeline.Frame, new RenderOptions(ArcThemeManager.PeekTokens().Background));
            File.WriteAllBytes(outputPath, AwAUI.Imaging.PngCodec.Encode(target.Bitmap));
            Assert.Empty(diagnostics);
        }
        finally
        {
            root.Unmount();
        }
    }

    private static TextEngine CreateShotTextEngine()
    {
        string[] candidates =
        [
            "/System/Library/Fonts/SFNS.ttf",
            "/System/Library/Fonts/Helvetica.ttc",
            "/System/Library/Fonts/Supplemental/Arial.ttf",
        ];
        foreach (string path in candidates)
        {
            if (!File.Exists(path)) continue;
            try
            {
                var fc = new FontCollection();
                fc.Register(File.ReadAllBytes(path));
                if (fc.FamilyNames.Count > 0)
                {
                    string[] families = [.. fc.FamilyNames];
                    fc.SetGenericFamily("sans-serif", families);
                    fc.SetGenericFamily("system-ui", families);
                    fc.SetGenericFamily("ui-sans-serif", families);
                    fc.SetGenericFamily("monospace", families);
                    return new DefaultTextEngine(fc, defaultFontFamilies: families);
                }
            }
            catch
            {
                // Fall back to next candidate.
            }
        }
        return new TestTextEngine();
    }

    private static List<Element> FindAllBySlot(Element root, string slot)
    {
        var result = new List<Element>();
        var stack = new Stack<Element>();
        stack.Push(root);
        while (stack.Count > 0)
        {
            var e = stack.Pop();
            if (string.Equals(e.GetAttribute("data-slot"), slot, StringComparison.Ordinal))
            {
                result.Add(e);
            }
            for (int i = e.Children.Count - 1; i >= 0; i--)
            {
                stack.Push(e.Children[i]);
            }
        }
        return result;
    }
}
