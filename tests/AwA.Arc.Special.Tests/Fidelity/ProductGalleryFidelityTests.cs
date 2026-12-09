using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Numerics;
using AwA.Arc;
using AwA.Arc.Special;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Platform;
using AwAUI.Render;
using AwAUI.Text;
using AwAUI.Text.Testing;
using AwAUI.UI;

namespace AwA.Arc.Special.Tests.Fidelity;

[Collection("SpecialTheme")]
public sealed class ProductGalleryFidelityTests
{
    private const string ShotDir = "/Users/token/.gemini/antigravity-cli/brain/6839cff4-3554-4b62-9bb5-3c4e5700bf78/scratch/shots";

    [Fact]
    public void ProductGalleryStageMath_MatchesOfficialTokensZoomAndSwipePhysics()
    {
        // Exact official ProductGalleryToken values
        Assert.Equal(64f, ProductGalleryStageMath.ThumbSize);
        Assert.Equal(8f, ProductGalleryStageMath.ThumbSpacing);
        Assert.Equal(12f, ProductGalleryStageMath.StripGap);
        Assert.Equal(16.0, ProductGalleryStageMath.SlideGap);
        Assert.Equal(2f, ProductGalleryStageMath.ThumbRingThickness);
        Assert.Equal(12f, ProductGalleryStageMath.OverlayMargin);
        Assert.Equal(0.72, ProductGalleryStageMath.IdleThumbOpacity, 4);

        // SlideSpring (0.42s critically damped) and FocusSpring (0.18s critically damped)
        Assert.Equal(1.0, ProductGalleryStageMath.SlideSpring.DampingRatio, 4);
        Assert.Equal(1.0, ProductGalleryStageMath.FocusSpring.DampingRatio, 4);

        // Coercions
        Assert.Equal(1.0, ProductGalleryStageMath.CoerceZoomScale(0.2));
        Assert.Equal(6.0, ProductGalleryStageMath.CoerceZoomScale(12.0));
        Assert.Equal(2.0, ProductGalleryStageMath.CoerceZoomScale(double.NaN));
        Assert.Equal(1.0, ProductGalleryStageMath.CoerceAspectRatio(-2.0));
        Assert.Equal(1.25, ProductGalleryStageMath.CoerceAspectRatio(1.25), 4);

        // Pitch = stageWidth + SlideGap
        Assert.Equal(456.0, ProductGalleryStageMath.Pitch(440.0), 4);

        // Zoom transform pins the pointer focus point in place (so edges stay reachable at 0 and 1)
        var mLeft = ProductGalleryStageMath.ComputeZoomMatrix(offset: 0, zoom: 2.5, focusX: 0.0, focusY: 0.0, width: 440, height: 440);
        var pOrigin = Vector2.Transform(new Vector2(0f, 0f), mLeft);
        Assert.Equal(0f, pOrigin.X, 3);
        Assert.Equal(0f, pOrigin.Y, 3);

        var mRight = ProductGalleryStageMath.ComputeZoomMatrix(offset: 0, zoom: 2.5, focusX: 1.0, focusY: 1.0, width: 440, height: 440);
        var pCorner = Vector2.Transform(new Vector2(440f, 440f), mRight);
        Assert.Equal(440f, pCorner.X, 3);
        Assert.Equal(440f, pCorner.Y, 3);

        var mCenter = ProductGalleryStageMath.ComputeZoomMatrix(offset: 20, zoom: 2.0, focusX: 0.5, focusY: 0.5, width: 440, height: 440);
        var pCenter = Vector2.Transform(new Vector2(220f, 220f), mCenter);
        Assert.Equal(240f, pCenter.X, 3);
        Assert.Equal(220f, pCenter.Y, 3);

        // Rubber-band swipe clamping past first and last images
        double pitch = ProductGalleryStageMath.Pitch(440.0);
        double overFirst = ProductGalleryStageMath.ClampSwipeOffset(200.0, selectedIndex: 0, count: 5, pitch, stageWidth: 440.0);
        Assert.True(overFirst > 0.0 && overFirst < 200.0, $"Expected rubber-band resistance past first image, got {overFirst}");

        double overLast = ProductGalleryStageMath.ClampSwipeOffset(-200.0, selectedIndex: 4, count: 5, pitch, stageWidth: 440.0);
        Assert.True(overLast < 0.0 && overLast > -200.0, $"Expected rubber-band resistance past last image, got {overLast}");

        double normalDrag = ProductGalleryStageMath.ClampSwipeOffset(-150.0, selectedIndex: 1, count: 5, pitch, stageWidth: 440.0);
        Assert.Equal(-150.0, normalDrag, 4);

        // Flick momentum target selection
        Assert.Equal(2, ProductGalleryStageMath.ResolveSwipeTarget(-40.0, velocity: -500.0, selectedIndex: 1, count: 5, pitch));
        Assert.Equal(0, ProductGalleryStageMath.ResolveSwipeTarget(40.0, velocity: 500.0, selectedIndex: 1, count: 5, pitch));
        Assert.Equal(1, ProductGalleryStageMath.ResolveSwipeTarget(-40.0, velocity: 0.0, selectedIndex: 1, count: 5, pitch));
        Assert.Equal(2, ProductGalleryStageMath.ResolveSwipeTarget(-260.0, velocity: 0.0, selectedIndex: 1, count: 5, pitch));

        // Uniform fit centers a 1:1 photo inside a 5:4 stage
        var (_, uniformDest) = ProductGalleryStageMath.ComputeFitRects(new Size(900f, 900f), new Rect(0f, 0f, 500f, 400f), ProductGalleryStretch.Uniform);
        Assert.Equal(50f, uniformDest.X, 2);
        Assert.Equal(0f, uniformDest.Y, 2);
        Assert.Equal(400f, uniformDest.Width, 2);
        Assert.Equal(400f, uniformDest.Height, 2);
    }

    [Fact]
    public void ProductGallery_HoverZoom_SlideSpring_TouchSwipe_Keyboard_ZeroDomRebuilds()
    {
        using var host = new SpecialTestHost(width: 640f, height: 680f);
        ProductGallery? gallery = null;
        int lastSelected = -1;
        bool? lastZoom = null;

        host.Mount(new Div
        {
            Class = "flex w-full items-center justify-center p-8",
            Children =
            [
                new ProductGallery
                {
                    MaxWidth = 440f,
                    ZoomScale = 2.2,
                    Label = "Speckled stoneware mug",
                    Images = ProductGallerySamples.OatMug,
                    OnReady = g => gallery = g,
                    OnSelectionChanged = (idx, _) => lastSelected = idx,
                    OnZoomChanged = z => lastZoom = z,
                },
            ],
        });

        Assert.NotNull(gallery);
        var rootBefore = host.FindBySlot("arc-product-gallery")!;
        var thumbsBefore = host.FindAllBySlot("arc-product-gallery-thumb");
        var surfacesBefore = host.FindAll(static e => e is DrawingSurfaceElement);
        Assert.Equal(5, thumbsBefore.Count);
        Assert.Equal(7, surfacesBefore.Count); // 1 stage + 1 counter + 5 thumbs
        Assert.Equal("0", rootBefore.GetAttribute("data-selected-index"));
        Assert.Equal("1 / 5", host.FindBySlot("arc-product-gallery-counter")!.GetAttribute("data-text"));
        Assert.Equal("0", thumbsBefore[0].GetAttribute("tabindex"));
        Assert.Equal("-1", thumbsBefore[1].GetAttribute("tabindex"));

        // 1. Click thumbnail 3 (glaze detail): triggers slide spring (jump across 0 -> 3) with zero DOM rebuilds
        host.Click(thumbsBefore[3]);
        Assert.Equal(3, lastSelected);
        Assert.Equal("3", rootBefore.GetAttribute("data-selected-index"));
        Assert.Equal("4 / 5", host.FindBySlot("arc-product-gallery-counter")!.GetAttribute("data-text"));
        Assert.Equal("0", thumbsBefore[3].GetAttribute("tabindex"));
        Assert.Equal("-1", thumbsBefore[0].GetAttribute("tabindex"));
        Assert.True(Math.Abs(gallery!.CurrentOffset) > 100.0, $"Expected active slide offset immediately after jump, got {gallery.CurrentOffset}");

        for (int i = 0; i < 64; i++)
        {
            host.AdvanceClock(16);
        }
        Assert.Equal(0.0, gallery.CurrentOffset, 2);
        AssertSameElements(surfacesBefore, host.FindAll(static e => e is DrawingSurfaceElement));
        AssertSameElements(thumbsBefore, host.FindAllBySlot("arc-product-gallery-thumb"));

        // 2. Hover over stage triggers zoom-in toward pointer & tracks focus via spring
        var stageFrame = host.FindBySlot("arc-product-gallery-stage-frame")!;
        var stageRect = stageFrame.GetBoundingClientRect();
        var enterPt = new Point(stageRect.Left + stageRect.Width * 0.25f, stageRect.Top + stageRect.Height * 0.30f);
        host.MoveTo(enterPt);
        Assert.True(gallery.IsZoomed);
        Assert.Equal(true, lastZoom);
        Assert.Equal("true", rootBefore.GetAttribute("data-zoomed"));
        Assert.Equal("crosshair", stageFrame.GetStyleOverride("cursor"));

        for (int i = 0; i < 20; i++)
        {
            host.AdvanceClock(16);
        }
        Assert.InRange(gallery.CurrentZoom, 2.15, 2.21);
        Assert.InRange(gallery.CurrentFocus.X, 0.22f, 0.28f);

        // Move pointer to bottom-right quadrant; FocusSpring tracks it smoothly
        var panPt = new Point(stageRect.Left + stageRect.Width * 0.80f, stageRect.Top + stageRect.Height * 0.75f);
        host.MoveTo(panPt);
        for (int i = 0; i < 20; i++)
        {
            host.AdvanceClock(16);
        }
        Assert.InRange(gallery.CurrentFocus.X, 0.75f, 0.85f);
        Assert.InRange(gallery.CurrentFocus.Y, 0.70f, 0.80f);
        AssertSameElements(surfacesBefore, host.FindAll(static e => e is DrawingSurfaceElement));

        // Leave gallery -> zoom smoothly returns to 1.0
        host.MoveTo(new Point(2f, 2f));
        for (int i = 0; i < 16; i++)
        {
            host.AdvanceClock(16);
        }
        Assert.False(gallery.IsZoomed);
        Assert.Equal(false, lastZoom);
        Assert.Equal(1.0, gallery.CurrentZoom, 3);

        // 3. Touch swipe left -> advances from index 3 to 4
        var touchStart = new Point(stageRect.Center.X + 80f, stageRect.Center.Y);
        var touchMid = new Point(stageRect.Center.X - 20f, stageRect.Center.Y);
        var touchEnd = new Point(stageRect.Center.X - 140f, stageRect.Center.Y);
        host.Root.Input.DispatchPointer(new RawPointerEvent(RawPointerEventType.Down, PointerType.Touch, 9, touchStart, PointerButtons.Left, PointerButtons.Left, KeyModifiers.None, TimeSpan.FromMilliseconds(100)));
        host.AdvanceClock(16);
        host.Root.Input.DispatchPointer(new RawPointerEvent(RawPointerEventType.Move, PointerType.Touch, 9, touchMid, PointerButtons.None, PointerButtons.Left, KeyModifiers.None, TimeSpan.FromMilliseconds(116)));
        Assert.True(gallery.IsSwiping);
        Assert.True(gallery.CurrentOffset < -50.0);
        host.AdvanceClock(16);
        host.Root.Input.DispatchPointer(new RawPointerEvent(RawPointerEventType.Move, PointerType.Touch, 9, touchEnd, PointerButtons.None, PointerButtons.Left, KeyModifiers.None, TimeSpan.FromMilliseconds(132)));
        host.Root.Input.DispatchPointer(new RawPointerEvent(RawPointerEventType.Up, PointerType.Touch, 9, touchEnd, PointerButtons.Left, PointerButtons.None, KeyModifiers.None, TimeSpan.FromMilliseconds(132)));
        for (int i = 0; i < 45; i++)
        {
            host.AdvanceClock(16);
        }
        Assert.Equal(4, lastSelected);
        Assert.Equal("5 / 5", host.FindBySlot("arc-product-gallery-counter")!.GetAttribute("data-text"));

        // 4. Keyboard navigation: ArrowLeft -> 3, Home -> 0, End -> 4, ArrowLeft -> 3
        var stageEl = host.FindBySlot("arc-product-gallery-stage")!;
        stageEl.Focus();
        host.KeyDown(stageEl, PhysicalKey.ArrowLeft, "ArrowLeft");
        Assert.Equal(3, gallery.CurrentSelectedIndex);
        host.KeyDown(stageEl, PhysicalKey.Home, "Home");
        Assert.Equal(0, gallery.CurrentSelectedIndex);
        host.KeyDown(stageEl, PhysicalKey.End, "End");
        Assert.Equal(4, gallery.CurrentSelectedIndex);

        // Previous button click steps back to 3
        var prevBtn = host.FindBySlot("arc-product-gallery-prev")!;
        host.Click(prevBtn);
        Assert.Equal(3, gallery.CurrentSelectedIndex);

        for (int i = 0; i < 45; i++)
        {
            host.AdvanceClock(16);
        }

        AssertSameElements(surfacesBefore, host.FindAll(static e => e is DrawingSurfaceElement));
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void ProductGallery_ReducedAndOffMotion_CrossfadesAndSnapsZoom()
    {
        using var host = new SpecialTestHost(width: 600f, height: 640f);
        ProductGallery? reducedGallery = null;

        host.Mount(new Div
        {
            Class = "flex w-full items-center justify-center p-6",
            Children =
            [
                new ProductGallery
                {
                    MotionLevel = ArcMotionLevel.Reduced,
                    ZoomScale = 2.4,
                    OnReady = g => reducedGallery = g,
                },
            ],
        });

        Assert.NotNull(reducedGallery);
        var thumbs = host.FindAllBySlot("arc-product-gallery-thumb");
        host.Click(thumbs[2]);

        // Reduced motion cross-fades in place without sliding
        Assert.Equal(0.0, reducedGallery!.CurrentOffset, 4);
        Assert.Equal(0.0, reducedGallery.CurrentFade, 4);
        for (int i = 0; i < 14; i++)
        {
            host.AdvanceClock(16);
        }
        Assert.Equal(1.0, reducedGallery.CurrentFade, 3);

        // Hover zoom jumps immediately under reduced motion (does not animate)
        var frame = host.FindBySlot("arc-product-gallery-stage-frame")!;
        var rect = frame.GetBoundingClientRect();
        host.MoveTo(new Point(rect.Center.X, rect.Center.Y));
        Assert.True(reducedGallery.IsZoomed);
        Assert.Equal(2.4, reducedGallery.CurrentZoom, 3);

        // Escape exits zoom immediately
        var stage = host.FindBySlot("arc-product-gallery-stage")!;
        host.KeyDown(stage, PhysicalKey.Escape, "Escape");
        Assert.False(reducedGallery.IsZoomed);
        Assert.Equal(1.0, reducedGallery.CurrentZoom, 3);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void ProductGallery_BitmapSupport_LeftStripVerticalKeys_AndSingleImageMode()
    {
        using var host = new SpecialTestHost(width: 700f, height: 560f);
        using var bmp1 = CreateSolidBitmap(64, 64, new Color(0.22f, 0.45f, 0.62f, 1f));
        using var bmp2 = CreateSolidBitmap(64, 64, new Color(0.76f, 0.42f, 0.30f, 1f));
        ProductGallery? leftGallery = null;

        host.Mount(new Div
        {
            Class = "flex flex-col gap-4 p-4",
            Children =
            [
                new ProductGallery
                {
                    ThumbnailPlacement = ProductGalleryThumbnailPlacement.Left,
                    AspectRatio = 1.25,
                    MaxWidth = 560f,
                    Images =
                    [
                        new ProductGalleryImage { Id = "b1", Title = "Blue", Source = bmp1, Thumbnail = bmp1 },
                        new ProductGalleryImage { Id = "b2", Title = "Rust", Source = bmp2, Thumbnail = bmp2 },
                    ],
                    OnReady = g => leftGallery = g,
                },
            ],
        });

        Assert.NotNull(leftGallery);
        var thumbs = host.FindAllBySlot("arc-product-gallery-thumb");
        Assert.Equal(2, thumbs.Count);

        // Vertical thumbnail strip uses ArrowDown / ArrowUp inside the strip
        thumbs[0].Focus();
        host.KeyDown(thumbs[0], PhysicalKey.ArrowDown, "ArrowDown");
        Assert.Equal(1, leftGallery!.CurrentSelectedIndex);
        host.KeyDown(thumbs[1], PhysicalKey.ArrowUp, "ArrowUp");
        Assert.Equal(0, leftGallery.CurrentSelectedIndex);

        using var render = host.RenderBitmap();
        Assert.True(SpecialTestHost.CountNonColorPixels(render, Color.White) > 500);
        Assert.Empty(host.Diagnostics);

        // Single-image mode hides strip and counter pill
        using var singleHost = new SpecialTestHost(width: 520f, height: 520f);
        singleHost.Mount(new ProductGallery
        {
            Images = [new ProductGalleryImage { Id = "solo", Title = "Solo", Source = bmp1 }],
        });
        var singleRoot = singleHost.FindBySlot("arc-product-gallery")!;
        Assert.Equal("true", singleRoot.GetAttribute("data-single"));
        Assert.Empty(singleHost.Diagnostics);
    }

    [Fact]
    public void ProductGallery_RenderVisualVerificationScreenshots()
    {
        Directory.CreateDirectory(ShotDir);

        // 1. Default Light state: Preview (440px square Oat mug, bottom thumbs) + ThumbnailsLeft (560px 5:4 stage, left vertical thumbs)
        RenderVisualShot(
            Path.Combine(ShotDir, "ProductGallery_default.png"),
            width: 1120f,
            height: 600f,
            appearance: ArcAppearance.Light,
            rootNode: new Div
            {
                Class = "flex h-full w-full items-start justify-center bg-background p-8",
                Style = "gap: 40px;",
                Children =
                [
                    new ProductGallery
                    {
                        MaxWidth = 440f,
                        Label = "Speckled stoneware mug",
                        Images = ProductGallerySamples.OatMug,
                    },
                    new ProductGallery
                    {
                        MaxWidth = 560f,
                        ThumbnailPlacement = ProductGalleryThumbnailPlacement.Left,
                        AspectRatio = 1.25,
                        ZoomScale = 2.5,
                        DefaultSelectedIndex = 1,
                        Label = "Speckled stoneware mug",
                        Images = ProductGallerySamples.OatMug,
                    },
                ],
            });

        // 2. Interactive Light state:
        //    Left: Active 2.5x hover-zoomed glaze detail (glaze speckles + drip line magnified under pointer, overlays faded out)
        //    Right: Tide mug variant hovered on thumbnail strip (arrows visible at opacity 1, active accent ring on thumb #2, counter "3 / 5")
        RenderVisualShot(
            Path.Combine(ShotDir, "ProductGallery_interactive.png"),
            width: 1020f,
            height: 600f,
            appearance: ArcAppearance.Light,
            rootNode: new Div
            {
                Class = "flex h-full w-full items-start justify-center bg-background p-8",
                Style = "gap: 44px;",
                Children =
                [
                    new ProductGallery
                    {
                        MaxWidth = 440f,
                        ZoomScale = 2.5,
                        DefaultSelectedIndex = 3,
                        Label = "Speckled stoneware mug — glaze detail zoomed",
                        Images = ProductGallerySamples.OatMug,
                    },
                    new ProductGallery
                    {
                        MaxWidth = 440f,
                        DefaultSelectedIndex = 2,
                        Label = "Speckled stoneware mug — Tide glaze",
                        Images = ProductGallerySamples.TideMug,
                    },
                ],
            },
            interact: (root, clock, runFrame) =>
            {
                var galleries = FindAllBySlot(root.RootElement, "arc-product-gallery");

                // Hover left gallery's stage to trigger full 2.5x glaze zoom & fade overlays out
                var leftFrame = FindFirstBySlot(galleries[0], "arc-product-gallery-stage-frame")!;
                var lr = leftFrame.GetBoundingClientRect();
                var zoomPt = new Point(lr.Left + lr.Width * 0.56f, lr.Top + lr.Height * 0.44f);
                root.Input.DispatchPointer(new RawPointerEvent(
                    RawPointerEventType.Move, PointerType.Mouse, 1, zoomPt,
                    PointerButtons.None, PointerButtons.None, KeyModifiers.None, TimeSpan.FromMilliseconds(16)));
                runFrame();
                for (int i = 0; i < 24; i++)
                {
                    clock.Advance(TimeSpan.FromMilliseconds(16));
                    runFrame();
                }

                // Focus right gallery's stage so arrows fade in at opacity 1 while counter pill "3 / 5" stays crisp
                var rightStage = FindFirstBySlot(galleries[1], "arc-product-gallery-stage")!;
                rightStage.Focus();
                runFrame();
                for (int i = 0; i < 20; i++)
                {
                    clock.Advance(TimeSpan.FromMilliseconds(16));
                    runFrame();
                }
            });

        // 3. Dark theme state:
        //    Left: Terracotta stoneware mug (View 4 steaming on table, bottom strip)
        //    Right: Tide stoneware mug (ThumbnailsLeft, 5:4 wider stage, View 0 front profile)
        RenderVisualShot(
            Path.Combine(ShotDir, "ProductGallery_dark.png"),
            width: 1120f,
            height: 600f,
            appearance: ArcAppearance.Dark,
            rootNode: new Div
            {
                Class = "flex h-full w-full items-start justify-center bg-background p-8",
                Style = "gap: 40px;",
                Children =
                [
                    new ProductGallery
                    {
                        MaxWidth = 440f,
                        DefaultSelectedIndex = 4,
                        Label = "Speckled stoneware mug — Terracotta",
                        Images = ProductGallerySamples.TerracottaMug,
                    },
                    new ProductGallery
                    {
                        MaxWidth = 560f,
                        ThumbnailPlacement = ProductGalleryThumbnailPlacement.Left,
                        AspectRatio = 1.25,
                        DefaultSelectedIndex = 0,
                        Label = "Speckled stoneware mug — Tide",
                        Images = ProductGallerySamples.TideMug,
                    },
                ],
            });

        Assert.True(File.Exists(Path.Combine(ShotDir, "ProductGallery_default.png")));
        Assert.True(File.Exists(Path.Combine(ShotDir, "ProductGallery_interactive.png")));
        Assert.True(File.Exists(Path.Combine(ShotDir, "ProductGallery_dark.png")));
    }

    private static Bitmap CreateSolidBitmap(int width, int height, Color color)
    {
        byte r = (byte)Math.Clamp((int)MathF.Round(color.R * 255f), 0, 255);
        byte g = (byte)Math.Clamp((int)MathF.Round(color.G * 255f), 0, 255);
        byte b = (byte)Math.Clamp((int)MathF.Round(color.B * 255f), 0, 255);
        byte a = (byte)Math.Clamp((int)MathF.Round(color.A * 255f), 0, 255);
        var bmp = new Bitmap(new PixelSize(width, height), PixelFormat.Rgba8888);
        for (int y = 0; y < height; y++)
        {
            var row = bmp.GetRow(y);
            for (int x = 0; x < width; x++)
            {
                int o = x * 4;
                row[o] = r;
                row[o + 1] = g;
                row[o + 2] = b;
                row[o + 3] = a;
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
                // Fall back to next candidate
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

    private static Element? FindFirstBySlot(Element root, string slot)
    {
        var list = FindAllBySlot(root, slot);
        return list.Count > 0 ? list[0] : null;
    }
}
