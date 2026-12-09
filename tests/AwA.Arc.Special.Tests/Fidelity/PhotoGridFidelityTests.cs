using System;
using System.Collections.Generic;
using System.IO;
using AwA.Arc;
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
public sealed class PhotoGridFidelityTests
{
    private const string ShotDir = "/Users/token/.gemini/antigravity-cli/brain/6839cff4-3554-4b62-9bb5-3c4e5700bf78/scratch/shots";

    [Fact]
    public void LayoutEngine_JustifiedAndMasonry_MatchOfficialArcPackingMath()
    {
        // 1. Justified: complete rows fill exact width; trailing row keeps target rowHeight
        double[] ratios = [1.5, 0.75, 1.5, 1.7857, 1.0, 1.5];
        var rects = new Rect[ratios.Length];
        var cols = new double[8];
        double totalH = PhotoGridLayoutEngine.Arrange(
            ratios,
            rects,
            width: 760,
            spacing: 6,
            PhotoGridLayout.Justified,
            rowHeight: 150,
            columnWidth: 220,
            selected: -1,
            selectedMaxHeight: 520,
            cols);

        Assert.True(totalH > 250);
        // Row 0: ratios 1.5 + 0.75 + 1.5 + 1.7857 = 5.5357 -> 5.5357 * 150 + 18 = 848.35 >= 760
        Assert.Equal(0f, rects[0].X, 2);
        Assert.Equal(rects[0].Y, rects[3].Y, 2);
        Assert.Equal(rects[0].Height, rects[3].Height, 2);
        Assert.InRange(MathF.Abs(rects[3].Right - 760f), 0f, 0.25f);
        // Trailing row (indices 4 and 5): keeps target rowHeight = 150
        Assert.Equal(150f, rects[4].Height, 2);
        Assert.Equal(150f, rects[5].Height, 2);
        Assert.True(rects[4].Top > rects[0].Bottom);

        // 2. Justified with selected photo: closes prior row, centres selected photo on own row clamped by maxHeight
        double selTotalH = PhotoGridLayoutEngine.Arrange(
            ratios,
            rects,
            width: 760,
            spacing: 6,
            PhotoGridLayout.Justified,
            rowHeight: 150,
            columnWidth: 220,
            selected: 1, // portrait 0.75
            selectedMaxHeight: 360,
            cols);

        Assert.True(selTotalH > totalH);
        // Selected portrait photo (ratio 0.75) clamped by maxHeight=360 -> w = 270, centred at (760 - 270) / 2 = 245
        Assert.Equal(360f, rects[1].Height, 1);
        Assert.Equal(270f, rects[1].Width, 1);
        Assert.Equal(245f, rects[1].X, 1);
        Assert.True(rects[1].Top >= rects[0].Bottom + 5.5f);
        Assert.True(rects[2].Top >= rects[1].Bottom + 5.5f);

        // 3. Masonry column count formula & shortest-column placement
        Assert.Equal(4, PhotoGridLayoutEngine.ColumnCount(width: 760, spacing: 8, columnWidth: 170));
        double masonryH = PhotoGridLayoutEngine.Arrange(
            ratios,
            rects,
            width: 760,
            spacing: 8,
            PhotoGridLayout.Masonry,
            rowHeight: 150,
            columnWidth: 170,
            selected: -1,
            selectedMaxHeight: 520,
            cols);
        Assert.True(masonryH > 200);
        float expectedColW = (760f - 8f * 3f) / 4f; // 184
        for (int i = 0; i < rects.Length; i++)
        {
            Assert.Equal(expectedColW, rects[i].Width, 2);
        }

        // 4. Masonry with selected photo: spans below tallest column so far
        PhotoGridLayoutEngine.Arrange(
            ratios,
            rects,
            width: 760,
            spacing: 8,
            PhotoGridLayout.Masonry,
            rowHeight: 150,
            columnWidth: 170,
            selected: 3,
            selectedMaxHeight: 320,
            cols);
        float maxBefore = MathF.Max(rects[0].Bottom, MathF.Max(rects[1].Bottom, rects[2].Bottom));
        Assert.True(rects[3].Top >= maxBefore + 7.5f, $"Expected selected masonry tile top ({rects[3].Top}) below tallest prior column ({maxBefore}).");
        Assert.True(rects[4].Top >= rects[3].Bottom + 7.5f);

        // 5. Spatial Neighbour lookup finds nearest row above/below and most horizontally aligned tile
        PhotoGridLayoutEngine.Arrange(
            ratios,
            rects,
            width: 760,
            spacing: 6,
            PhotoGridLayout.Justified,
            rowHeight: 150,
            columnWidth: 220,
            selected: -1,
            selectedMaxHeight: 520,
            cols);
        int below0 = PhotoGridLayoutEngine.Neighbour(rects, 0, up: false);
        Assert.Equal(4, below0);
        int above4 = PhotoGridLayoutEngine.Neighbour(rects, 4, up: true);
        Assert.Equal(0, above4);

        // 6. Standard reduced-motion ease cubic-bezier(0.22, 1, 0.36, 1)
        Assert.Equal(0.0, PhotoGridLayoutEngine.EvaluateStandardEase(0.0), 6);
        Assert.Equal(1.0, PhotoGridLayoutEngine.EvaluateStandardEase(1.0), 6);
        Assert.True(PhotoGridLayoutEngine.EvaluateStandardEase(0.5) > 0.85);
    }

    [Fact]
    public void PhotoGrid_ClickExpand_InterruptedReflow_AndKeyboardNav_ZeroDomRebuilds()
    {
        using var host = new SpecialTestHost(width: 820f, height: 1200f);
        int lastSelected = -1;
        int lastOld = -1;

        var grid = new PhotoGrid
        {
            Layout = PhotoGridLayout.Justified,
            RowHeight = 150f,
            Spacing = 6f,
            Label = "Walking trip photos",
            Photos = PhotoGridArt.GridPhotos,
            OnSelectionChanged = (idx, _) => lastSelected = idx,
            OnSelectionIndicesChanged = (oldIdx, newIdx, _) =>
            {
                lastOld = oldIdx;
                lastSelected = newIdx;
            },
        };

        host.Mount(new Div
        {
            Class = "w-full p-6",
            Style = "max-width: 808px;",
            Children = [grid],
        });

        var stage = host.FindBySlot("arc-photo-grid-stage")!;
        var surfacesBefore = host.FindAll(static e => e is DrawingSurfaceElement);
        Assert.Single(surfacesBefore);
        Assert.Equal(18, grid.Count);
        Assert.Equal(-1, grid.CurrentSelectedIndex);
        Assert.StartsWith("Photo 1 of 18:", grid.NameOf(0), StringComparison.Ordinal);

        // Capture initial rect of tile 1 and click it to expand
        Assert.True(grid.TryGetTileTarget(1, out var tile1Before));
        var surfaceRect = surfacesBefore[0].GetBoundingClientRect();
        var clickPt = new Point(
            surfaceRect.Left + tile1Before.X + tile1Before.Width * 0.5f,
            surfaceRect.Top + tile1Before.Y + tile1Before.Height * 0.5f);

        host.ClickAt(clickPt);
        Assert.Equal(1, lastSelected);
        Assert.Equal(-1, lastOld);
        Assert.Equal(1, grid.CurrentSelectedIndex);
        Assert.True(grid.IsReflowing);

        // Advance partway through the 0.5s critically damped reflow spring (6 frames = 96ms)
        for (int i = 0; i < 6; i++) host.AdvanceClock(16);
        Assert.True(grid.IsReflowing);
        Assert.True(grid.TryGetTileShown(1, out var tile1Mid));
        Assert.True(grid.TryGetTileTarget(1, out var tile1Target));
        Assert.True(tile1Target.Width > tile1Before.Width + 40f, "Selected photo should expand wide on its own row.");
        Assert.True(tile1Mid.Width > tile1Before.Width && tile1Mid.Width < tile1Target.Width,
            $"Expected mid-reflow width ({tile1Mid.Width:F1}) between before ({tile1Before.Width:F1}) and target ({tile1Target.Width:F1}).");

        // Zero DOM rebuilds check!
        var surfacesMid = host.FindAll(static e => e is DrawingSurfaceElement);
        Assert.Single(surfacesMid);
        Assert.Same(surfacesBefore[0], surfacesMid[0]);

        // Interrupted reflow: switch selection via keyboard mid-flight!
        host.KeyDown(stage, "ArrowRight");
        Assert.Equal(2, grid.FocusedIndex);
        host.KeyDown(stage, "Enter");
        Assert.Equal(2, grid.CurrentSelectedIndex);
        Assert.Equal(1, lastOld);
        Assert.True(grid.IsReflowing);

        // Settle spring completely
        for (int i = 0; i < 60; i++) host.AdvanceClock(16);
        Assert.False(grid.IsReflowing);
        Assert.True(grid.TryGetTileShown(2, out var tile2Final));
        Assert.True(grid.TryGetTileTarget(2, out var tile2Target));
        Assert.True(PhotoGridLayoutEngine.Same(tile2Final, tile2Target));

        // Keyboard navigation: Home, End, Escape
        host.KeyDown(stage, "End");
        Assert.Equal(17, grid.FocusedIndex);
        host.KeyDown(stage, "Home");
        Assert.Equal(0, grid.FocusedIndex);
        host.KeyDown(stage, "ArrowDown");
        Assert.True(grid.FocusedIndex > 0);
        host.KeyDown(stage, "Escape");
        Assert.Equal(-1, grid.CurrentSelectedIndex);

        for (int i = 0; i < 50; i++) host.AdvanceClock(16);
        Assert.Same(surfacesBefore[0], host.FindAll(static e => e is DrawingSurfaceElement)[0]);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void PhotoGrid_ObservableCollection_AddRemoveShuffleAndLayoutSwitch_AnimatesCleanly()
    {
        using var host = new SpecialTestHost(width: 820f, height: 1000f);
        var album = PhotoGridArt.NewAlbum();
        var layoutState = new State<PhotoGridLayout>(PhotoGridLayout.Justified);
        PhotoGrid? gridRef = null;

        host.Mount(() =>
        {
            var g = new PhotoGrid
            {
                Key = "reflow-grid",
                Layout = layoutState.Value,
                RowHeight = 120f,
                ColumnWidth = 150f,
                Spacing = 6f,
                Label = "New album",
                Photos = album,
            };
            gridRef ??= g;
            return new Div
            {
                Class = "w-full p-6",
                Style = "max-width: 808px;",
                Children = [g],
            };
        });

        var surfaceBefore = host.FindAll(static e => e is DrawingSurfaceElement)[0];
        Assert.Equal(10, gridRef!.Count);

        // 1. Add a photo at index 2 -> entering grow + fade
        album.Insert(2, PhotoGridArt.GridPhoto(10));
        host.Frame();
        Assert.Equal(11, gridRef.Count);
        Assert.True(gridRef.IsReflowing);
        host.AdvanceClock(32);
        Assert.True(gridRef.TryGetTileOpacity(2, out float enterOpacity));
        Assert.InRange(enterOpacity, 0.01f, 0.99f);

        for (int i = 0; i < 65; i++) host.AdvanceClock(16);
        Assert.False(gridRef.IsReflowing);
        Assert.True(gridRef.TryGetTileOpacity(2, out float enterSettled));
        Assert.Equal(1f, enterSettled, 2);

        // 2. Remove first photo -> leaving tile fades out then cleans up
        album.RemoveAt(0);
        host.Frame();
        Assert.Equal(10, gridRef.Count);
        Assert.Equal(1, gridRef.LeavingCount);
        Assert.True(gridRef.IsReflowing);
        for (int i = 0; i < 65; i++) host.AdvanceClock(16);
        Assert.Equal(0, gridRef.LeavingCount);
        Assert.False(gridRef.IsReflowing);

        // 3. Shuffle (exact official double Move)
        album.Move(album.Count - 1, 0);
        album.Move(album.Count - 1, 3 % album.Count);
        host.Frame();
        Assert.True(gridRef.IsReflowing);
        for (int i = 0; i < 65; i++) host.AdvanceClock(16);
        Assert.False(gridRef.IsReflowing);

        // 4. Switch layout Justified -> Masonry without destroying DrawingSurfaceElement
        layoutState.Value = PhotoGridLayout.Masonry;
        host.Frame();
        Assert.True(gridRef.IsReflowing);
        for (int i = 0; i < 65; i++) host.AdvanceClock(16);
        Assert.False(gridRef.IsReflowing);
        Assert.Same(surfaceBefore, host.FindAll(static e => e is DrawingSurfaceElement)[0]);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void PhotoGrid_ReducedAndOffMotion_AndBitmapAutoAspectRatio_WorkFaithfully()
    {
        // 1. Reduced motion: moved tiles sit at target and cross-fade over 240ms instead of gliding
        using (var host = new SpecialTestHost(width: 820f, height: 900f))
        {
            ArcThemeManager.Apply(ArcThemeState.Default with { MotionLevel = ArcMotionLevel.Reduced });
            var grid = new PhotoGrid
            {
                RowHeight = 150f,
                Photos = PhotoGridArt.GridPhotos,
            };
            host.Mount(new Div { Class = "w-full p-6", Style = "max-width: 808px;", Children = [grid] });

            var stage = host.FindBySlot("arc-photo-grid-stage")!;
            host.KeyDown(stage, "Enter"); // select tile 0
            Assert.True(grid.IsReflowing);
            host.AdvanceClock(64);

            Assert.True(grid.TryGetTileTarget(1, out var target1));
            Assert.True(grid.TryGetTileShown(1, out var shown1));
            Assert.True(PhotoGridLayoutEngine.Same(target1, shown1), "Under Reduced motion, tiles must sit at target without gliding.");
            Assert.True(grid.TryGetTileOpacity(1, out float op1));
            Assert.InRange(op1, 0.05f, 0.99f);

            for (int i = 0; i < 20; i++) host.AdvanceClock(16);
            Assert.False(grid.IsReflowing);
            Assert.True(grid.TryGetTileOpacity(1, out float op1Done));
            Assert.Equal(1f, op1Done, 2);
        }

        // 2. Motion Off: instant snap, zero leaving queue
        using (var host = new SpecialTestHost(width: 820f, height: 900f))
        {
            ArcThemeManager.Apply(ArcThemeState.Default with { MotionLevel = ArcMotionLevel.Off });
            var album = PhotoGridArt.NewAlbum();
            var grid = new PhotoGrid { RowHeight = 120f, Photos = album };
            host.Mount(new Div { Class = "w-full p-6", Style = "max-width: 808px;", Children = [grid] });

            album.RemoveAt(0);
            host.Frame();
            Assert.False(grid.IsReflowing);
            Assert.Equal(0, grid.LeavingCount);
        }

        // 3. Real Bitmap support with AspectRatio = 0 auto-discovers bitmap proportions
        using (var host = new SpecialTestHost(width: 600f, height: 600f))
        {
            using var portraitBmp = new Bitmap(new PixelSize(120, 200)); // 0.6 ratio
            var customPhotos = new[]
            {
                new PhotoGridPhoto { Title = "Portrait Bitmap", Image = portraitBmp, AspectRatio = 0 },
                new PhotoGridPhoto { Title = "Landscape Scene", AspectRatio = 1.6, SceneIndex = 3 },
            };
            var grid = new PhotoGrid { RowHeight = 150f, Photos = customPhotos };
            host.Mount(new Div { Class = "w-full p-4", Style = "max-width: 560px;", Children = [grid] });

            Assert.True(grid.TryGetTileTarget(0, out var bmpRect));
            Assert.InRange(bmpRect.Width / bmpRect.Height, 0.58f, 0.62f);

            using var rendered = host.RenderBitmap();
            Assert.True(SpecialTestHost.CountNonColorPixels(rendered, Color.White) > 500);
            Assert.Empty(host.Diagnostics);
        }
    }

    [Fact]
    public void PhotoGrid_Renders2xRetinaVisualVerificationShots()
    {
        Directory.CreateDirectory(ShotDir);

        // 1. Default Light Mode: Official Preview Justified 18-photo editorial grid
        RenderVisualShot(
            Path.Combine(ShotDir, "PhotoGrid_default.png"),
            width: 840f,
            height: 760f,
            ArcAppearance.Light,
            new Div
            {
                Class = "flex h-full w-full flex-col items-center justify-start bg-background p-6 gap-3",
                Children =
                [
                    new Div
                    {
                        Class = "flex w-full items-baseline justify-between",
                        Style = "max-width: 760px;",
                        Children =
                        [
                            new UIText("PhotoGrid · Justified") { Class = "text-sm font-semibold text-foreground" },
                            new UIText("18 mixed-aspect landscapes · RowHeight 150 · Spacing 6") { Class = "text-xs text-muted" },
                        ],
                    },
                    new Div
                    {
                        Class = "w-full",
                        Style = "max-width: 760px;",
                        Children =
                        [
                            new PhotoGrid
                            {
                                Layout = PhotoGridLayout.Justified,
                                RowHeight = 150f,
                                Spacing = 6f,
                                Label = "Walking trip photos",
                                Photos = PhotoGridArt.GridPhotos,
                            },
                        ],
                    },
                ],
            });

        // 2. Interactive Light Mode: Expanded hero photo with Accent ring + caption bar + hovered neighbour lift
        var interactivePhotos = new List<PhotoGridPhoto>(12);
        for (int i = 0; i < 12; i++) interactivePhotos.Add(PhotoGridArt.GridPhoto(i));

        RenderVisualShot(
            Path.Combine(ShotDir, "PhotoGrid_interactive.png"),
            width: 840f,
            height: 820f,
            ArcAppearance.Light,
            new Div
            {
                Class = "flex h-full w-full flex-col items-center justify-start bg-background p-6 gap-3",
                Children =
                [
                    new Div
                    {
                        Class = "flex w-full items-baseline justify-between",
                        Style = "max-width: 760px;",
                        Children =
                        [
                            new UIText("PhotoGrid · Expanded Hero & Hover Reveal") { Class = "text-sm font-semibold text-foreground" },
                            new UIText("Selected photo opens wide on its own row; hovered tile lifts with caption") { Class = "text-xs text-muted" },
                        ],
                    },
                    new Div
                    {
                        Class = "w-full",
                        Style = "max-width: 760px;",
                        Children =
                        [
                            new PhotoGrid
                            {
                                Layout = PhotoGridLayout.Justified,
                                RowHeight = 140f,
                                Spacing = 6f,
                                DefaultSelectedIndex = 1,
                                SelectedMaxHeight = 340f,
                                Label = "Walking trip photos",
                                Photos = interactivePhotos,
                            },
                        ],
                    },
                ],
            },
            interact: (root, clock, runFrames) =>
            {
                var surface = FindFirstSurface(root.RootElement);
                if (surface is not null)
                {
                    var r = surface.GetBoundingClientRect();
                    // Hover over "Snow peaks" (wide landscape tile in the row right below the expanded hero)
                    var pt = new Point(r.Left + 460f, r.Top + 530f);
                    root.Input.DispatchPointer(new RawPointerEvent(
                        RawPointerEventType.Move,
                        PointerType.Mouse,
                        1,
                        pt,
                        PointerButtons.None,
                        PointerButtons.None,
                        KeyModifiers.None,
                        TimeSpan.FromMilliseconds(16)));
                    for (int i = 0; i < 18; i++)
                    {
                        clock.Advance(TimeSpan.FromMilliseconds(16));
                        runFrames();
                    }
                }
            });

        // 3. Dark Mode: Official Masonry layout with selected spanning hero + keyboard focus ring
        RenderVisualShot(
            Path.Combine(ShotDir, "PhotoGrid_dark.png"),
            width: 840f,
            height: 940f,
            ArcAppearance.Dark,
            new Div
            {
                Class = "flex h-full w-full flex-col items-center justify-start bg-background p-6 gap-3 overflow-hidden",
                Children =
                [
                    new Div
                    {
                        Class = "flex w-full items-baseline justify-between",
                        Style = "max-width: 760px;",
                        Children =
                        [
                            new UIText("PhotoGrid · Masonry Dark") { Class = "text-sm font-semibold text-foreground" },
                            new UIText("ColumnWidth 170 · Spacing 8 · Selected hero spans all columns") { Class = "text-xs text-muted" },
                        ],
                    },
                    new Div
                    {
                        Class = "w-full",
                        Style = "max-width: 760px;",
                        Children =
                        [
                            new PhotoGrid
                            {
                                Layout = PhotoGridLayout.Masonry,
                                ColumnWidth = 170f,
                                Spacing = 8f,
                                DefaultSelectedIndex = 4,
                                SelectedMaxHeight = 290f,
                                Label = "Walking trip photos",
                                Photos = interactivePhotos,
                            },
                        ],
                    },
                ],
            },
            interact: (root, clock, runFrames) =>
            {
                var stage = FindBySlot(root.RootElement, "arc-photo-grid-stage");
                if (stage is not null)
                {
                    stage.Focus();
                    runFrames();
                    root.Input.DispatchKey(new RawKeyEvent(
                        RawKeyEventType.Down,
                        PhysicalKey.ArrowRight,
                        KeyModifiers.None,
                        false,
                        0,
                        TimeSpan.FromMilliseconds(16),
                        "ArrowRight"));
                    runFrames();
                }
            });

        Assert.True(File.Exists(Path.Combine(ShotDir, "PhotoGrid_default.png")));
        Assert.True(File.Exists(Path.Combine(ShotDir, "PhotoGrid_interactive.png")));
        Assert.True(File.Exists(Path.Combine(ShotDir, "PhotoGrid_dark.png")));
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

    private static Element? FindBySlot(Element root, string slot)
    {
        var stack = new Stack<Element>();
        stack.Push(root);
        while (stack.Count > 0)
        {
            var e = stack.Pop();
            if (string.Equals(e.GetAttribute("data-slot"), slot, StringComparison.Ordinal))
            {
                return e;
            }
            for (int i = e.Children.Count - 1; i >= 0; i--)
            {
                stack.Push(e.Children[i]);
            }
        }
        return null;
    }

    private static DrawingSurfaceElement? FindFirstSurface(Element root)
    {
        var stack = new Stack<Element>();
        stack.Push(root);
        while (stack.Count > 0)
        {
            var e = stack.Pop();
            if (e is DrawingSurfaceElement surface)
            {
                return surface;
            }
            for (int i = e.Children.Count - 1; i >= 0; i--)
            {
                stack.Push(e.Children[i]);
            }
        }
        return null;
    }
}
