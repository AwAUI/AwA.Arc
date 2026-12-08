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
using ArcButton = AwA.Arc.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Special.Tests.Fidelity;

[Collection("SpecialTheme")]
public sealed class InfiniteMoodboardFidelityTests
{
    private const string ShotDir = "/Users/token/.gemini/antigravity-cli/brain/6839cff4-3554-4b62-9bb5-3c4e5700bf78/scratch/shots";

    [Fact]
    public void InfiniteMoodboard_ToroidalTiling_HasZeroOverlap_AndNonRepeatingNeighbors()
    {
        var items = InfiniteMoodboardArtwork.CreateEditorialStudies();
        int count = items.Count;
        int stride = InfiniteMoodboardTiling.ChooseRowStride(count);
        var (periodX, periodY) = InfiniteMoodboardTiling.PeriodCells(count);

        Assert.Equal(count, periodX);
        Assert.Equal(count, periodY);

        var rects = new List<(MoodboardCellKey Cell, Rect WorldRect, int Index)>();
        for (int cy = -5; cy <= 5; cy++)
        {
            for (int cx = -5; cx <= 5; cx++)
            {
                int idx = InfiniteMoodboardTiling.ItemIndexForCell(cx, cy, count, stride);
                var item = items[idx];
                var geom = InfiniteMoodboardTiling.ComputeCell(cx, cy, count, stride, 188, 208, 18, item.AspectRatio);
                rects.Add((geom.Cell, geom.WorldRect, idx));

                // Verify adjacent & diagonal neighbors never repeat the same item when count >= 4
                int rightIdx = InfiniteMoodboardTiling.ItemIndexForCell(cx + 1, cy, count, stride);
                int downIdx = InfiniteMoodboardTiling.ItemIndexForCell(cx, cy + 1, count, stride);
                int diag1Idx = InfiniteMoodboardTiling.ItemIndexForCell(cx + 1, cy + 1, count, stride);
                int diag2Idx = InfiniteMoodboardTiling.ItemIndexForCell(cx - 1, cy + 1, count, stride);
                Assert.NotEqual(idx, rightIdx);
                Assert.NotEqual(idx, downIdx);
                Assert.NotEqual(idx, diag1Idx);
                Assert.NotEqual(idx, diag2Idx);
            }
        }

        // Verify zero overlap across all 121 cells
        for (int i = 0; i < rects.Count; i++)
        {
            for (int j = i + 1; j < rects.Count; j++)
            {
                Rect ra = rects[i].WorldRect;
                Rect rb = rects[j].WorldRect;
                bool overlaps = ra.Left < rb.Right && ra.Right > rb.Left && ra.Top < rb.Bottom && ra.Bottom > rb.Top;
                Assert.False(overlaps,
                    $"Cells {rects[i].Cell} ({ra}) and {rects[j].Cell} ({rb}) overlap!");
            }
        }

        // Verify exact toroidal periodicity
        var a = InfiniteMoodboardTiling.ComputeCell(2, -3, count, stride, 188, 208, 18, 1.0);
        var b = InfiniteMoodboardTiling.ComputeCell(2 + periodX, -3 + periodY, count, stride, 188, 208, 18, 1.0);
        Assert.Equal(a.VisibleIndex, b.VisibleIndex);
        Assert.Equal(a.Depth, b.Depth, 6);
        Assert.Equal(a.WorldRect.Width, b.WorldRect.Width, 3);
        Assert.Equal(a.WorldRect.Height, b.WorldRect.Height, 3);
    }

    [Fact]
    public void InfiniteMoodboard_PointerDragAndFling_CoastsWithMomentum_DepthTrail_AndZeroDomRebuilds()
    {
        using var host = new SpecialTestHost(width: 820f, height: 500f);
        InfiniteMoodboard? board = null;
        host.Mount(new Div
        {
            Class = "w-full p-4",
            Children =
            [
                new InfiniteMoodboard
                {
                    Height = 420f,
                    CellWidth = 188f,
                    CellHeight = 208f,
                    Gap = 18f,
                    OnReady = b => board = b,
                },
            ],
        });

        Assert.NotNull(board);
        var surfaceBefore = host.FindAll(static e => e is DrawingSurfaceElement)[0];
        var viewport = host.FindBySlot("arc-infinite-moodboard")!;
        var rect = viewport.GetBoundingClientRect();

        // Perform a fast drag flick across the canvas
        float sx = rect.Left + 460f;
        float sy = rect.Top + 260f;
        host.PointerDown(new Point(sx, sy));
        host.AdvanceClock(16);
        host.PointerMove(new Point(sx - 60f, sy - 32f));
        host.AdvanceClock(16);
        host.PointerMove(new Point(sx - 130f, sy - 70f));
        host.AdvanceClock(16);
        host.PointerMove(new Point(sx - 210f, sy - 110f));

        Assert.True(board!.IsDraggingBoard);
        Assert.Equal("true", viewport.GetAttribute("data-dragging"));
        Point panAtRelease = board.PanOffset;
        Assert.True(panAtRelease.X < -180f, $"Expected negative X pan after dragging left, got {panAtRelease}");

        host.PointerUp(new Point(sx - 210f, sy - 110f));
        Assert.False(board.IsDraggingBoard);
        Assert.True(InfiniteMoodboardPhysics.Hypot(board.Velocity.X, board.Velocity.Y) > 100.0, $"Expected positive release speed, got {board.Velocity}");

        // Advance clock 10 frames: momentum coasting must move pan farther and produce non-zero trail & tilt
        for (int i = 0; i < 10; i++)
        {
            host.AdvanceClock(16);
        }

        Point panMidCoast = board.PanOffset;
        Assert.True(panMidCoast.X < panAtRelease.X - 20f, $"Expected coasting beyond {panAtRelease.X}, got {panMidCoast.X}");
        Assert.True(InfiniteMoodboardPhysics.Hypot(board.TrailOffset.X, board.TrailOffset.Y) > 1.0, "Expected depth parallax trail during fast coast.");
        Assert.True(Math.Abs(board.TiltRadians) > 0.0005, "Expected subtle velocity tilt during horizontal coast.");

        // Advance until fully settled
        for (int i = 0; i < 180; i++)
        {
            host.AdvanceClock(16);
        }

        Assert.Equal(Point.Zero, board.Velocity);
        Assert.Equal(Point.Zero, board.TrailOffset);
        Assert.Equal(0.0, board.TiltRadians, 6);

        // Zero DOM rebuilds: exact same DrawingSurfaceElement instance throughout
        var surfaceAfter = host.FindAll(static e => e is DrawingSurfaceElement)[0];
        Assert.Same(surfaceBefore, surfaceAfter);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void InfiniteMoodboard_WheelPan_AndCursorCenteredZoom_LockWorldPoint()
    {
        using var host = new SpecialTestHost(width: 820f, height: 500f);
        InfiniteMoodboard? board = null;
        host.Mount(new Div
        {
            Class = "w-full p-4",
            Children =
            [
                new InfiniteMoodboard
                {
                    Height = 420f,
                    OnReady = b => board = b,
                },
            ],
        });

        Assert.NotNull(board);
        var viewport = host.FindBySlot("arc-infinite-moodboard")!;
        var rect = viewport.GetBoundingClientRect();

        // Normal wheel pan (RawPointerEvent deltaY negative = scroll down -> WheelEvent.DeltaY positive -> PanOffset.Y negative)
        var pt = new Point(rect.Left + 320f, rect.Top + 180f);
        host.Root.Input.DispatchPointer(RawPointerEvent.CreateWheel(
            pt, -24f, -60f, WheelDeltaMode.Pixel, precise: true,
            ScrollPhase.None, ScrollPhase.None, PointerButtons.None, KeyModifiers.None, TimeSpan.FromMilliseconds(16)));
        host.Frame();
        Assert.True(board!.PanOffset.Y < -10f, $"Expected vertical wheel pan, got {board.PanOffset}");

        // Ctrl+Wheel cursor-centered zoom (positive RawPointerEvent deltaY = scroll up -> WheelEvent.DeltaY negative -> zoom in)
        Point localPivot = new(pt.X - rect.Left, pt.Y - rect.Top);
        double worldXBefore = (localPivot.X - board.PanOffset.X) / board.CanvasZoom;
        double worldYBefore = (localPivot.Y - board.PanOffset.Y) / board.CanvasZoom;

        host.Root.Input.DispatchPointer(RawPointerEvent.CreateWheel(
            pt, 0f, 120f, WheelDeltaMode.Pixel, precise: true,
            ScrollPhase.None, ScrollPhase.None, PointerButtons.None, KeyModifiers.Control, TimeSpan.FromMilliseconds(32)));
        host.Frame();

        Assert.True(board.CanvasZoom > 1.1, $"Expected zoom-in > 1.1, got {board.CanvasZoom}");
        double worldXAfter = (localPivot.X - board.PanOffset.X) / board.CanvasZoom;
        double worldYAfter = (localPivot.Y - board.PanOffset.Y) / board.CanvasZoom;
        Assert.True(Math.Abs(worldXBefore - worldXAfter) < 0.75, $"Cursor world X drifted: {worldXBefore} -> {worldXAfter}");
        Assert.True(Math.Abs(worldYBefore - worldYAfter) < 0.75, $"Cursor world Y drifted: {worldYBefore} -> {worldYAfter}");
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void InfiniteMoodboard_ClickTile_ExpandsWithSpringMorph_NavigatesAndClosesCleanly()
    {
        using var host = new SpecialTestHost(width: 820f, height: 500f);
        InfiniteMoodboard? board = null;
        MoodboardItem? invokedItem = null;
        MoodboardItem? selectedItem = null;
        host.Mount(new Div
        {
            Class = "w-full p-4",
            Children =
            [
                new InfiniteMoodboard
                {
                    Height = 420f,
                    CellWidth = 188f,
                    CellHeight = 208f,
                    Gap = 18f,
                    OnReady = b => board = b,
                    OnItemInvoked = (item, _) => invokedItem = item,
                    OnSelectionChanged = (_, next) => selectedItem = next,
                },
            ],
        });

        Assert.NotNull(board);
        var surfaceBefore = host.FindAll(static e => e is DrawingSurfaceElement)[0];
        var viewport = host.FindBySlot("arc-infinite-moodboard")!;
        var rect = viewport.GetBoundingClientRect();

        // Click a cell directly using computed tile center for cell (1, 0)
        var items = InfiniteMoodboardArtwork.CreateEditorialStudies();
        int stride = InfiniteMoodboardTiling.ChooseRowStride(items.Count);
        int idx10 = InfiniteMoodboardTiling.ItemIndexForCell(1, 0, items.Count, stride);
        var geom10 = InfiniteMoodboardTiling.ComputeCell(1, 0, items.Count, stride, 188, 208, 18, items[idx10].AspectRatio);
        var clickPt = new Point(
            rect.Left + geom10.WorldRect.X + geom10.WorldRect.Width * 0.5f,
            rect.Top + geom10.WorldRect.Y + geom10.WorldRect.Height * 0.5f);

        host.PointerDown(clickPt);
        host.PointerUp(clickPt);

        Assert.NotNull(invokedItem);
        Assert.NotNull(selectedItem);
        Assert.True(board!.IsExpanded);
        Assert.Equal("true", viewport.GetAttribute("data-open"));

        // Spring morph advances smoothly from ~0 to 1
        for (int i = 0; i < 45; i++)
        {
            host.AdvanceClock(16);
        }
        Assert.True(board.ExpansionProgress > 0.95, $"Expected expanded progress near 1, got {board.ExpansionProgress}");
        Assert.NotNull(host.FindBySlot("arc-infinite-moodboard-detail"));
        Assert.Same(surfaceBefore, host.FindAll(static e => e is DrawingSurfaceElement)[0]);

        // Navigate next via keyboard ArrowRight
        var beforeNav = selectedItem;
        host.KeyDown(viewport, "ArrowRight");
        Assert.NotSame(beforeNav, selectedItem);

        // Close via Escape and let close spring land cleanly
        host.KeyDown(viewport, "Escape");
        Assert.False(board.IsExpanded);
        Assert.Null(selectedItem);

        for (int i = 0; i < 45; i++)
        {
            host.AdvanceClock(16);
        }
        Assert.Equal(0.0, board.ExpansionProgress, 3);
        Assert.Null(board.ShownExpandedItem);
        Assert.Same(surfaceBefore, host.FindAll(static e => e is DrawingSurfaceElement)[0]);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void InfiniteMoodboard_PullDownToDismiss_SpringsBackWhenShort_AndClosesPastThreshold()
    {
        using var host = new SpecialTestHost(width: 820f, height: 500f);
        InfiniteMoodboard? board = null;
        var studies = InfiniteMoodboardArtwork.CreateEditorialStudies();
        host.Mount(new Div
        {
            Class = "w-full p-4",
            Children =
            [
                new InfiniteMoodboard
                {
                    Height = 420f,
                    Items = studies,
                    OnReady = b => board = b,
                },
            ],
        });

        Assert.NotNull(board);
        board!.Open(studies[1]);
        for (int i = 0; i < 50; i++) host.AdvanceClock(16);
        using var _ = host.RenderBitmap(); // populate CurrentExpandedRect

        var viewport = host.FindBySlot("arc-infinite-moodboard")!;
        var vpRect = viewport.GetBoundingClientRect();
        var cardRect = board.CurrentExpandedRect;
        Assert.True(cardRect.Width > 80f && cardRect.Height > 80f);

        float cx = vpRect.Left + cardRect.X + cardRect.Width * 0.5f;
        float cy = vpRect.Top + cardRect.Y + cardRect.Height * 0.5f;

        // Short pull (30px < 88px threshold) -> stays open & springs back
        host.PointerDown(new Point(cx, cy));
        host.AdvanceClock(80);
        host.PointerMove(new Point(cx, cy + 30f));
        host.AdvanceClock(80);
        host.PointerUp(new Point(cx, cy + 30f));
        for (int i = 0; i < 30; i++) host.AdvanceClock(16);
        Assert.True(board.IsExpanded);

        // Long pull (115px >= 88px threshold) -> closes!
        host.PointerDown(new Point(cx, cy));
        host.AdvanceClock(16);
        host.PointerMove(new Point(cx, cy + 60f));
        host.AdvanceClock(16);
        host.PointerMove(new Point(cx, cy + 115f));
        host.PointerUp(new Point(cx, cy + 115f));
        Assert.False(board.IsExpanded);

        for (int i = 0; i < 45; i++) host.AdvanceClock(16);
        Assert.Null(board.ShownExpandedItem);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void InfiniteMoodboard_ReducedMotion_DisablesCoastingAndTilt_AndCrossfades()
    {
        using var host = new SpecialTestHost(width: 820f, height: 500f);
        ArcThemeManager.Apply(ArcThemeState.Default with { MotionLevel = ArcMotionLevel.Reduced });
        InfiniteMoodboard? board = null;
        var studies = InfiniteMoodboardArtwork.CreateEditorialStudies();
        host.Mount(new Div
        {
            Class = "w-full p-4",
            Children =
            [
                new InfiniteMoodboard
                {
                    Height = 420f,
                    Items = studies,
                    OnReady = b => board = b,
                },
            ],
        });

        Assert.NotNull(board);
        board!.StartMomentum(new Point(1500f, 900f));
        Assert.Equal(Point.Zero, board.Velocity);
        Assert.Equal(0.0, board.TiltRadians);

        board.Open(studies[0]);
        for (int i = 0; i < 16; i++) host.AdvanceClock(16);
        Assert.Equal(1.0, board.ExpansionProgress, 3);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void InfiniteMoodboard_RenderVisualVerificationScreenshots()
    {
        Directory.CreateDirectory(ShotDir);
        var studies = InfiniteMoodboardArtwork.CreateEditorialStudies();

        // 1. Default Light state: faithful official ArcGallery Preview.axaml board
        RenderVisualShot(
            Path.Combine(ShotDir, "InfiniteMoodboard_default.png"),
            width: 820f,
            height: 492f,
            appearance: ArcAppearance.Light,
            rootNode: new Div
            {
                Class = "flex w-full flex-col gap-3 bg-background p-5",
                Children =
                [
                    new InfiniteMoodboard
                    {
                        Height = 420f,
                        CellWidth = 188f,
                        CellHeight = 208f,
                        Gap = 18f,
                        Label = "Studio reference board",
                        Items = studies,
                    },
                    new Div
                    {
                        Class = "flex items-center justify-between gap-3",
                        Children =
                        [
                            new UIText("Drag or flick to roam the endless canvas. Click any study to expand it full frame.")
                            {
                                Class = "text-xs text-muted",
                            },
                            new ArcButton
                            {
                                Variant = ButtonVariant.Ghost,
                                Size = ControlSize.Small,
                                Children = [new UIText("Reset view")],
                            },
                        ],
                    },
                ],
            });

        // 2. Interactive state: top = panned & zoomed canvas mid-coast (depth trail + hovered lift),
        //    bottom = expanded shared-element lightbox with blurred receding board, Close/Prev/Next & caption pill!
        InfiniteMoodboard? pannedBoard = null;
        InfiniteMoodboard? expandedBoard = null;
        RenderVisualShot(
            Path.Combine(ShotDir, "InfiniteMoodboard_interactive.png"),
            width: 820f,
            height: 820f,
            appearance: ArcAppearance.Light,
            rootNode: new Div
            {
                Class = "flex w-full flex-col gap-4 bg-background p-5",
                Children =
                [
                    new InfiniteMoodboard
                    {
                        Height = 370f,
                        CellWidth = 188f,
                        CellHeight = 208f,
                        Gap = 18f,
                        Items = studies,
                        OnReady = b => pannedBoard = b,
                    },
                    new InfiniteMoodboard
                    {
                        Height = 390f,
                        CellWidth = 188f,
                        CellHeight = 208f,
                        Gap = 18f,
                        Items = studies,
                        OnReady = b => expandedBoard = b,
                    },
                ],
            },
            interact: (root, clock, runFrames) =>
            {
                // Top board: pan + slight zoom + active coasting velocity for visible tilt/parallax
                pannedBoard?.PanBy(-145f, -72f);
                pannedBoard?.SetZoom(1.15);
                pannedBoard?.StartMomentum(new Point(-950f, -240f));
                for (int i = 0; i < 6; i++)
                {
                    clock.Advance(TimeSpan.FromMilliseconds(16));
                    runFrames();
                }

                // Bottom board: open Harbour dusk (index 1) and settle spring open
                expandedBoard?.Open(studies[1]);
                for (int i = 0; i < 45; i++)
                {
                    clock.Advance(TimeSpan.FromMilliseconds(16));
                    runFrames();
                }
            });

        // 3. Dark theme state: browsing board + expanded lightbox in Dark appearance
        InfiniteMoodboard? darkExpanded = null;
        RenderVisualShot(
            Path.Combine(ShotDir, "InfiniteMoodboard_dark.png"),
            width: 820f,
            height: 820f,
            appearance: ArcAppearance.Dark,
            rootNode: new Div
            {
                Class = "flex w-full flex-col gap-4 bg-background p-5",
                Children =
                [
                    new InfiniteMoodboard
                    {
                        Height = 370f,
                        CellWidth = 188f,
                        CellHeight = 208f,
                        Gap = 18f,
                        Items = studies,
                    },
                    new InfiniteMoodboard
                    {
                        Height = 390f,
                        CellWidth = 188f,
                        CellHeight = 208f,
                        Gap = 18f,
                        Items = studies,
                        OnReady = b => darkExpanded = b,
                    },
                ],
            },
            interact: (_, clock, runFrames) =>
            {
                darkExpanded?.Open(studies[3]); // Glasshouse ferns
                for (int i = 0; i < 45; i++)
                {
                    clock.Advance(TimeSpan.FromMilliseconds(16));
                    runFrames();
                }
            });

        Assert.True(File.Exists(Path.Combine(ShotDir, "InfiniteMoodboard_default.png")));
        Assert.True(File.Exists(Path.Combine(ShotDir, "InfiniteMoodboard_interactive.png")));
        Assert.True(File.Exists(Path.Combine(ShotDir, "InfiniteMoodboard_dark.png")));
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
                // Fall back to next candidate or TestTextEngine
            }
        }
        return new TestTextEngine();
    }
}
