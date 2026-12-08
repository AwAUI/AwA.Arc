using System;
using System.Collections.Generic;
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
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Special.Tests.Fidelity;

[Collection("SpecialTheme")]
public sealed class PageCurlFidelityTests
{
    private const string ShotDir = "/Users/token/.gemini/antigravity-cli/brain/6839cff4-3554-4b62-9bb5-3c4e5700bf78/scratch/shots";
    private const double W = 280.0;
    private const double H = 400.0;

    private static double Area(ReadOnlySpan<CurlPoint> polygon, int count)
    {
        double sum = 0.0;
        for (int i = 0; i < count; i++)
        {
            var a = polygon[i];
            var b = polygon[(i + 1) % count];
            sum += a.X * b.Y - b.X * a.Y;
        }
        return Math.Abs(sum) / 2.0;
    }

    // ------------------------------------------------------------------ Pure Geometry (1:1 TKCode.Arc Parity)

    [Theory]
    [InlineData(0, 1)]
    [InlineData(1, 1)]
    [InlineData(2, 2)]
    [InlineData(8, 5)]
    [InlineData(9, 5)]
    public void PageCurlGeometry_SpreadCount_MatchesOfficialFormula(int pages, int expectedSpreads)
    {
        Assert.Equal(expectedSpreads, PageCurlGeometry.SpreadCount(pages));
    }

    [Fact]
    public void PageCurlGeometry_SpreadLayoutAndBookOffset_CentersLoneCovers()
    {
        Assert.Equal(0, PageCurlGeometry.LeftPage(0, 8));
        Assert.Equal(1, PageCurlGeometry.RightPage(0, 8));
        Assert.Equal(2, PageCurlGeometry.LeftPage(1, 8));
        Assert.Equal(3, PageCurlGeometry.RightPage(1, 8));
        Assert.Equal(8, PageCurlGeometry.LeftPage(4, 8));
        Assert.Equal(0, PageCurlGeometry.RightPage(4, 8));
        Assert.Equal(8, PageCurlGeometry.LeftPage(4, 9));
        Assert.Equal(9, PageCurlGeometry.RightPage(4, 9));

        Assert.Equal(-W / 2.0, PageCurlGeometry.BookOffset(0, 8, W), 6);
        Assert.Equal(0.0, PageCurlGeometry.BookOffset(2, 8, W), 6);
        Assert.Equal(W / 2.0, PageCurlGeometry.BookOffset(4, 8, W), 6);
        Assert.Equal(0.0, PageCurlGeometry.BookOffset(4, 9, W), 6);
    }

    [Fact]
    public void PageCurlGeometry_FoldIsPerpendicularBisector_AndFlapMatrixIsUnmirroredRotation()
    {
        var corner = new CurlPoint(2 * W, H);
        var pointer = new CurlPoint(2 * W - 170, H - 110);
        var fold = PageCurlGeometry.Fold(corner, pointer, W);
        Assert.True(fold.IsValid);
        Assert.Equal(0.0, fold.Side(fold.Mid), 9);
        Assert.True(fold.Side(corner) < 0.0);
        Assert.True(fold.Side(pointer) > 0.0);
        Assert.Equal(-fold.Side(pointer), fold.Side(corner), 9);

        var reflectedCorner = PageCurlGeometry.Reflect(fold, corner);
        Assert.Equal(pointer.X, reflectedCorner.X, 9);
        Assert.Equal(pointer.Y, reflectedCorner.Y, 9);

        // Two reflections compose into a pure rotation + translation (determinant == +1)
        var matrix = PageCurlGeometry.FlapMatrix(fold, W, new CurlPoint(0, 0));
        double det = (double)matrix.M11 * matrix.M22 - (double)matrix.M12 * matrix.M21;
        Assert.Equal(1.0, det, 5);

        var local = new CurlPoint(90, 140);
        var viaMatrix = Vector2.Transform(new Vector2((float)local.X, (float)local.Y), matrix);
        var direct = PageCurlGeometry.Flap(fold, W, new CurlPoint(0, 0), local);
        Assert.Equal(direct.X, viaMatrix.X, 3);
        Assert.Equal(direct.Y, viaMatrix.Y, 3);

        // Fully turned flap maps back page onto itself
        var fullFold = PageCurlGeometry.Fold(corner, PageCurlGeometry.FarCorner(corner, W), W);
        var fullMatrix = PageCurlGeometry.FlapMatrix(fullFold, W, new CurlPoint(0, 0));
        var restingPt = Vector2.Transform(new Vector2(37f, 211f), fullMatrix);
        Assert.Equal(37.0, restingPt.X, 3);
        Assert.Equal(211.0, restingPt.Y, 3);
    }

    [Theory]
    [InlineData(2 * W, H, 2 * W - 150, H - 60)]
    [InlineData(2 * W, 0, 2 * W - 60, 120)]
    [InlineData(2 * W, H, W + 40, H - 200)]
    [InlineData(0, H, 130, H - 50)]
    public void PageCurlGeometry_ClipToSide_ConservesSheetArea(double cx, double cy, double px, double py)
    {
        int dir = cx > W ? 1 : -1;
        double sx = dir > 0 ? W : 0.0;
        var fold = PageCurlGeometry.Fold(new CurlPoint(cx, cy), new CurlPoint(px, py), W);
        Span<CurlPoint> flap = stackalloc CurlPoint[PageCurlGeometry.MaxVertices];
        Span<CurlPoint> keep = stackalloc CurlPoint[PageCurlGeometry.MaxVertices];
        int flapCount = PageCurlGeometry.ClipToSide(sx, 0.0, W, H, fold, flap: true, flap);
        int keepCount = PageCurlGeometry.ClipToSide(sx, 0.0, W, H, fold, flap: false, keep);
        Assert.True(flapCount >= 3);
        Assert.True(keepCount >= 3);
        Assert.Equal(W * H, Area(flap, flapCount) + Area(keep, keepCount), 4);
    }

    [Fact]
    public void PageCurlGeometry_ClampAndArcAndProgress_MatchOfficialMath()
    {
        var corner = new CurlPoint(2 * W, H);
        var clamped = PageCurlGeometry.ClampPointer(corner, new CurlPoint(-900, -500), W);
        double distFromSpine = Math.Sqrt((clamped.X - W) * (clamped.X - W) + (clamped.Y - H) * (clamped.Y - H));
        Assert.Equal(W, distFromSpine, 6);

        Assert.Equal(0.0, PageCurlGeometry.Progress(1, corner, corner, W), 6);
        Assert.Equal(0.5, PageCurlGeometry.Progress(1, corner, new CurlPoint(W, H), W), 6);
        Assert.Equal(1.0, PageCurlGeometry.Progress(1, corner, new CurlPoint(0, H), W), 6);
        Assert.Equal(0.0, PageCurlGeometry.Progress(1, corner, new CurlPoint(2 * W + 40, H), W), 6);

        var arcMid = PageCurlGeometry.ArcPoint(corner, bottom: true, 0.5, W, H);
        Assert.True(arcMid.Y < H - 50.0);
    }

    [Fact]
    public void PageCurlVelocityTracker_ComputesSteadyVelocity_AndDropsStaleSamples()
    {
        var vt = new PageCurlVelocityTracker();
        vt.AddSample(new CurlPoint(400, 300), TimeSpan.FromMilliseconds(0));
        vt.AddSample(new CurlPoint(360, 300), TimeSpan.FromMilliseconds(20));
        vt.AddSample(new CurlPoint(320, 300), TimeSpan.FromMilliseconds(40));
        var v = vt.GetVelocity(TimeSpan.FromMilliseconds(50));
        Assert.Equal(-2000.0, v.X, 1);

        // Stale (> 60 ms after newest sample) returns zero momentum
        var stale = vt.GetVelocity(TimeSpan.FromMilliseconds(120));
        Assert.Equal(0.0, stale.X, 6);
    }

    // ------------------------------------------------------------------ Component Physics & Interaction

    [Fact]
    public void PageCurl_DragCorner_FoldsAndTurnsOnFarRelease_OrSnapsBackOnShortDrag_WithZeroDomRebuilds()
    {
        using var host = new SpecialTestHost(width: 720f, height: 600f);
        PageCurl? book = null;
        var seenSpreads = new List<int>();

        host.Mount(new Div
        {
            Class = "flex items-center justify-center p-12",
            Children =
            [
                new PageCurl
                {
                    Width = 520f,
                    Tease = false,
                    OnReady = b => book = b,
                    OnSpreadChanged = s => seenSpreads.Add(s),
                    Children = BuildSlowMorningsPages(),
                },
            ],
        });

        Assert.NotNull(book);
        Assert.Equal(8, book!.PageCount);
        Assert.Equal(5, book.SpreadCount);
        Assert.Equal(0, book.ShownSpread);
        Assert.Equal(260f, book.PageSize.Width, 0.5f);
        Assert.Equal((float)(260.0 / 0.72), book.PageSize.Height, 0.5f);

        var bookEl = host.FindBySlot("arc-page-curl-book")!;
        var surfaceBefore = host.FindBySlot("arc-page-curl-surface") as DrawingSurfaceElement;
        Assert.NotNull(surfaceBefore);

        var rect = bookEl.GetBoundingClientRect();
        float w = book.PageSize.Width;
        float h = book.PageSize.Height;

        // Cover is centered: spans [0.5*w .. 1.5*w] inside bookEl. Grab near bottom-right corner.
        var grab = new Point(rect.Left + 1.5f * w - 18f, rect.Top + h - 18f);
        host.PointerDown(grab);
        host.PointerMove(new Point(grab.X - 40f, grab.Y - 12f));
        host.PointerMove(new Point(grab.X - 90f, grab.Y - 30f));

        Assert.True(book.IsDragging);
        Assert.True(book.TurnProgress > 0.05 && book.TurnProgress < 0.5);
        Assert.True(book.IsHintDismissed);
        Assert.Same(surfaceBefore, host.FindBySlot("arc-page-curl-surface"));

        // Pause >60ms past the last pointer sample (drop velocity) and release -> short slow drag snaps back to cover (spread 0)
        // Note: SpecialTestHost._inputTime starts at 0 and advances +16ms per pointer call (now 64ms) while Clock.Now is still 0.
        host.AdvanceClock(160);
        host.PointerUp(new Point(grab.X - 90f, grab.Y - 30f));
        for (int i = 0; i < 60; i++) host.AdvanceClock(16);

        Assert.False(book.IsTurning);
        Assert.Equal(0, book.ShownSpread);
        Assert.Empty(seenSpreads);
        Assert.Same(surfaceBefore, host.FindBySlot("arc-page-curl-surface"));

        // Now drag far across the spine (> 50%) and release -> turns to spread 1!
        host.PointerDown(grab);
        host.PointerMove(new Point(grab.X - 100f, grab.Y - 25f));
        host.PointerMove(new Point(grab.X - 1.5f * w, grab.Y - 15f));
        Assert.True(book.TurnProgress > 0.5);
        host.PointerUp(new Point(grab.X - 1.5f * w, grab.Y - 15f));
        for (int i = 0; i < 70; i++) host.AdvanceClock(16);

        Assert.False(book.IsTurning);
        Assert.Equal(1, book.ShownSpread);
        Assert.Equal([1], seenSpreads);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void PageCurl_HoverPeek_Chevron_Tease_Keyboard_AndReducedMotion()
    {
        using var host = new SpecialTestHost(width: 720f, height: 600f);
        PageCurl? book = null;
        var seen = new List<int>();

        host.Mount(new Div
        {
            Class = "flex items-center justify-center p-12",
            Children =
            [
                new PageCurl
                {
                    Width = 520f,
                    Tease = true,
                    OnReady = b => book = b,
                    OnSpreadChanged = s => seen.Add(s),
                    Children = BuildSlowMorningsPages(),
                },
            ],
        });

        Assert.NotNull(book);
        // Mount tease fires after 32 ms and lifts the cover corner (~0.25)
        host.AdvanceClock(40);
        for (int i = 0; i < 20; i++) host.AdvanceClock(16);
        Assert.True(book!.TeaseCount >= 1);
        Assert.True(book.PeekAmount > 0.15, $"Expected mount tease lift > 0.15, got {book.PeekAmount:F3}");
        Assert.Equal(1, book.PeekDirection);

        // Wait for 950 ms hold + settle back down
        for (int i = 0; i < 100; i++) host.AdvanceClock(16);
        Assert.True(book.PeekAmount < 0.01);

        // Hover bottom-right corner -> corner peeks smoothly
        var bookEl = host.FindBySlot("arc-page-curl-book")!;
        var rect = bookEl.GetBoundingClientRect();
        float w = book.PageSize.Width;
        float h = book.PageSize.Height;
        host.MoveTo(new Point(rect.Left + 1.5f * w - 16f, rect.Top + h - 16f));
        for (int i = 0; i < 25; i++) host.AdvanceClock(16);
        Assert.True(book.PeekAmount > 0.05);
        Assert.Equal(1, book.PeekDirection);

        // Move to middle of right page -> peek lays down and chevron shows on right
        host.MoveTo(new Point(rect.Left + 1.25f * w, rect.Top + h * 0.5f));
        for (int i = 0; i < 40; i++) host.AdvanceClock(16);
        Assert.True(book.PeekAmount < 0.01);
        Assert.Equal(1, book.Chevron.Direction);
        Assert.True(book.Chevron.Opacity > 0.8);

        // Keyboard navigation: ArrowRight, PageDown, ArrowLeft, PageUp
        host.KeyDown(bookEl, "ArrowRight");
        for (int i = 0; i < 45; i++) host.AdvanceClock(16);
        Assert.Equal(1, book.ShownSpread);

        host.KeyDown(bookEl, "PageDown");
        for (int i = 0; i < 45; i++) host.AdvanceClock(16);
        Assert.Equal(2, book.ShownSpread);

        host.KeyDown(bookEl, "ArrowLeft");
        for (int i = 0; i < 45; i++) host.AdvanceClock(16);
        Assert.Equal(1, book.ShownSpread);

        host.KeyDown(bookEl, "PageUp");
        for (int i = 0; i < 45; i++) host.AdvanceClock(16);
        Assert.Equal(0, book.ShownSpread);
        Assert.Equal([1, 2, 1, 0], seen);

        // Reduced motion skips curl & tease completely
        using var reducedHost = new SpecialTestHost(width: 640f, height: 500f);
        PageCurl? reducedBook = null;
        reducedHost.Mount(new PageCurl
        {
            Width = 480f,
            Tease = true,
            MotionLevelOverride = ArcMotionLevel.Reduced,
            OnReady = b => reducedBook = b,
            Items = ["Ferns", "Lavender", "Mint", "Thyme"],
            Hint = null,
        });
        reducedHost.AdvanceClock(100);
        Assert.Equal(0, reducedBook!.TeaseCount);
        Assert.True(reducedBook.NextSpread());
        Assert.False(reducedBook.IsTurning);
        Assert.Equal(1, reducedBook.ShownSpread);
        Assert.Empty(host.Diagnostics);
        Assert.Empty(reducedHost.Diagnostics);
    }

    [Fact]
    public void PageCurl_NullHint_TakesNoExtraVerticalRoom()
    {
        using var host = new SpecialTestHost(width: 700f, height: 900f);
        host.Mount(new Div
        {
            Class = "flex flex-col items-center gap-6 p-4",
            Children =
            [
                new PageCurl { Width = 360f, Hint = "Drag the corner", Tease = false, ShowControls = false },
                new PageCurl { Width = 360f, Hint = null, Tease = false, ShowControls = false },
            ],
        });

        var books = host.FindAllBySlot("arc-page-curl-book");
        Assert.Equal(2, books.Count);
        float diff = books[0].GetBoundingClientRect().Height - books[1].GetBoundingClientRect().Height;
        Assert.True(diff > 28f, $"Expected Hint area height ~34px, got delta={diff:F1}px");
        Assert.Empty(host.Diagnostics);
    }

    // ------------------------------------------------------------------ Mandatory 2x Retina Visual Verification

    [Fact]
    public void PageCurl_RenderVisualVerificationScreenshots()
    {
        Directory.CreateDirectory(ShotDir);

        // 1. Default Light state: Slow mornings closed cover (centered with hint + controls) + Compact Menu booklet
        RenderVisualShot(
            Path.Combine(ShotDir, "PageCurl_default.png"),
            width: 860f,
            height: 540f,
            appearance: ArcAppearance.Light,
            rootNode: new Div
            {
                Class = "flex h-full w-full items-center justify-center gap-8 bg-background px-8 py-6",
                Children =
                [
                    new Div
                    {
                        Class = "flex flex-col items-center justify-center rounded-panel border border-border-subtle bg-surface/60 px-6",
                        Style = "padding-top: 44px; padding-bottom: 16px; overflow: visible;",
                        Children =
                        [
                            new PageCurl
                            {
                                Label = "Slow mornings",
                                Width = 460f,
                                PageAspect = 0.72,
                                Hint = "Drag the corner",
                                Tease = false,
                                ShowControls = true,
                                Children = BuildSlowMorningsPages(),
                            },
                        ],
                    },
                    new Div
                    {
                        Class = "flex flex-col items-center justify-center gap-3 rounded-panel border border-border-subtle bg-surface/60 p-6",
                        Style = "overflow: visible;",
                        Children =
                        [
                            new UIText("Compact (PageAspect 0.9)") { Class = "text-xs font-medium text-muted" },
                            BuildCompactMenuBook(),
                        ],
                    },
                ],
            });

        // 2. Interactive mid-curl state (Light): Open spread (pages 2–3) actively dragging bottom-right corner
        //    halfway across the book — showcasing clipped front sheet, uncovered plate 4/5 with fold shadow,
        //    7-pass downward cast shadow, affine-reflected unmirrored back page 4, and lit cylindrical curl!
        RenderVisualShot(
            Path.Combine(ShotDir, "PageCurl_interactive.png"),
            width: 720f,
            height: 540f,
            appearance: ArcAppearance.Light,
            rootNode: new Div
            {
                Class = "flex h-full w-full items-center justify-center bg-background px-8",
                Style = "padding-top: 52px; padding-bottom: 20px; overflow: visible;",
                Children =
                [
                    new PageCurl
                    {
                        Label = "Slow mornings",
                        Width = 520f,
                        PageAspect = 0.72,
                        Spread = 1,
                        Hint = null,
                        Tease = false,
                        ShowControls = true,
                        Children = BuildSlowMorningsPages(),
                    },
                ],
            },
            interact: (root, clock, runFrames) =>
            {
                var bookEl = FindFirstBySlot(root.RootElement, "arc-page-curl-book")!;
                var rect = bookEl.GetBoundingClientRect();
                float w = rect.Width * 0.5f;
                float h = rect.Height;
                // Grab bottom-right corner of page 3 and pull diagonally toward upper-left across the spine
                var start = new Point(rect.Left + 2f * w - 16f, rect.Top + h - 16f);
                var step1 = new Point(start.X - 30f, start.Y - 12f);
                var midDrag = new Point(rect.Left + w - 24f, rect.Top + h - 124f);

                DispatchPointer(root, RawPointerEventType.Move, start, PointerButtons.None, PointerButtons.None, 16);
                runFrames();
                DispatchPointer(root, RawPointerEventType.Down, start, PointerButtons.Left, PointerButtons.Left, 32);
                runFrames();
                DispatchPointer(root, RawPointerEventType.Move, step1, PointerButtons.None, PointerButtons.Left, 48);
                runFrames();
                DispatchPointer(root, RawPointerEventType.Move, midDrag, PointerButtons.None, PointerButtons.Left, 64);
                runFrames();
            });

        // 3. Dark theme state: Open spread mid-curl on dark surface showcasing dark paper, crease shadow,
        //    calibrated specular cylindrical curl highlight, and dark controls bar!
        RenderVisualShot(
            Path.Combine(ShotDir, "PageCurl_dark.png"),
            width: 720f,
            height: 540f,
            appearance: ArcAppearance.Dark,
            rootNode: new Div
            {
                Class = "flex h-full w-full items-center justify-center bg-background px-8",
                Style = "padding-top: 52px; padding-bottom: 20px; overflow: visible;",
                Children =
                [
                    new PageCurl
                    {
                        Label = "Slow mornings",
                        Width = 520f,
                        PageAspect = 0.72,
                        Spread = 1,
                        Hint = null,
                        Tease = false,
                        ShowControls = true,
                        Children = BuildSlowMorningsPages(),
                    },
                ],
            },
            interact: (root, clock, runFrames) =>
            {
                var bookEl = FindFirstBySlot(root.RootElement, "arc-page-curl-book")!;
                var rect = bookEl.GetBoundingClientRect();
                float w = rect.Width * 0.5f;
                float h = rect.Height;
                var start = new Point(rect.Left + 2f * w - 16f, rect.Top + h - 16f);
                var step1 = new Point(start.X - 28f, start.Y - 10f);
                var midDrag = new Point(rect.Left + w - 14f, rect.Top + h - 116f);

                DispatchPointer(root, RawPointerEventType.Move, start, PointerButtons.None, PointerButtons.None, 16);
                runFrames();
                DispatchPointer(root, RawPointerEventType.Down, start, PointerButtons.Left, PointerButtons.Left, 32);
                runFrames();
                DispatchPointer(root, RawPointerEventType.Move, step1, PointerButtons.None, PointerButtons.Left, 48);
                runFrames();
                DispatchPointer(root, RawPointerEventType.Move, midDrag, PointerButtons.None, PointerButtons.Left, 64);
                runFrames();
            });

        Assert.True(File.Exists(Path.Combine(ShotDir, "PageCurl_default.png")));
        Assert.True(File.Exists(Path.Combine(ShotDir, "PageCurl_interactive.png")));
        Assert.True(File.Exists(Path.Combine(ShotDir, "PageCurl_dark.png")));
    }

    // ------------------------------------------------------------------ Helpers

    private static void DispatchPointer(UIRoot root, RawPointerEventType type, Point pt, PointerButtons changed, PointerButtons buttons, int ms)
    {
        root.Input.DispatchPointer(new RawPointerEvent(type, PointerType.Mouse, 1, pt, changed, buttons, KeyModifiers.None, TimeSpan.FromMilliseconds(ms)));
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

        // Wire live SubtreeSnapshotProvider so PageCurl captures real 2x page bitmaps with real font rendering!
        root.SubtreeSnapshotProvider = (element, scaleOverride, clear, exclude) =>
        {
            if (element is null) return null;
            var list = pipeline.TryRecordSubtreeDisplayList(element, exclude, out var bounds);
            if (list is null || list.IsEmpty || bounds.IsEmpty) return null;
            float s = scaleOverride is > 0f ? scaleOverride.Value : pipeline.Scale;
            var pxSize = PixelSize.FromSize(new Size(bounds.Width, bounds.Height), s);
            if (pxSize.IsEmpty) return null;
            using var offscreen = (BitmapRenderTarget)backend.CreateOffscreenTarget(pxSize, s);
            offscreen.Render(list, new RenderOptions(clear ?? Color.Transparent));
            var copy = new Bitmap(pxSize);
            offscreen.Bitmap.CopyTo(copy);
            return copy;
        };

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

            // Guard against blank page snapshots: ensure rich ink/artwork pixels appear inside the book area
            if (interact is not null)
            {
                var paper = ArcThemeManager.PeekTokens().SurfaceRaised;
                int leftInk = CountNonColorPixelsInRect(target.Bitmap, new Rect(120f * scale, 120f * scale, 220f * scale, 260f * scale), paper, tolerance: 18);
                int rightInk = CountNonColorPixelsInRect(target.Bitmap, new Rect(380f * scale, 120f * scale, 220f * scale, 260f * scale), paper, tolerance: 18);
                Assert.True(leftInk > 1500, $"Expected visible essay typography on left flat page during curl, got {leftInk} ink pixels.");
                Assert.True(rightInk > 8000, $"Expected visible plates & curled back-flap artwork on right spread during curl, got {rightInk} ink pixels.");
            }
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

    private static int CountNonColorPixelsInRect(Bitmap bitmap, Rect region, Color reference, byte tolerance)
    {
        byte refR = (byte)Math.Clamp((int)MathF.Round(reference.R * 255f), 0, 255);
        byte refG = (byte)Math.Clamp((int)MathF.Round(reference.G * 255f), 0, 255);
        byte refB = (byte)Math.Clamp((int)MathF.Round(reference.B * 255f), 0, 255);
        int x0 = Math.Clamp((int)region.X, 0, bitmap.Width);
        int y0 = Math.Clamp((int)region.Y, 0, bitmap.Height);
        int x1 = Math.Clamp((int)region.Right, x0, bitmap.Width);
        int y1 = Math.Clamp((int)region.Bottom, y0, bitmap.Height);
        int count = 0;
        for (int y = y0; y < y1; y++)
        {
            var row = bitmap.GetRow(y);
            for (int x = x0; x < x1; x++)
            {
                int o = x * 4;
                byte r = bitmap.Format == PixelFormat.Bgra8888 ? row[o + 2] : row[o];
                byte g = row[o + 1];
                byte b = bitmap.Format == PixelFormat.Bgra8888 ? row[o] : row[o + 2];
                if (Math.Abs(r - refR) > tolerance || Math.Abs(g - refG) > tolerance || Math.Abs(b - refB) > tolerance)
                {
                    count++;
                }
            }
        }
        return count;
    }

    private static Element? FindFirstBySlot(Element root, string slot)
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

    private static Node BuildCompactMenuBook()
    {
        var tokens = ArcThemeManager.PeekTokens();
        return new PageCurl
        {
            Label = "Menu",
            Width = 240f,
            PageAspect = 0.9,
            ShowControls = false,
            Hint = null,
            Tease = false,
            Children =
            [
                new Div
                {
                    Class = "flex h-full w-full flex-col justify-end p-4",
                    Style = FormattableString.Invariant($"background: {ArcSpecialParts.CssColor(tokens.Series4)};"),
                    Children =
                    [
                        new UIText("Menu")
                        {
                            Class = "font-semibold leading-none",
                            Style = FormattableString.Invariant($"font-size: 22px; color: {ArcSpecialParts.CssColor(tokens.AccentForeground)};"),
                        },
                    ],
                },
                new Div
                {
                    Class = "flex h-full w-full flex-col gap-1 p-3",
                    Children =
                    [
                        new UIText("Starters") { Class = "text-sm font-semibold text-foreground" },
                        new UIText("Pickled radish") { Class = "text-xs text-secondary" },
                        new UIText("Warm olives") { Class = "text-xs text-secondary" },
                        new UIText("Brown butter bread") { Class = "text-xs text-secondary" },
                    ],
                },
                new Div
                {
                    Class = "flex h-full w-full flex-col gap-1 p-3",
                    Children =
                    [
                        new UIText("Mains") { Class = "text-sm font-semibold text-foreground" },
                        new UIText("Roast squash") { Class = "text-xs text-secondary" },
                        new UIText("Barley and mushrooms") { Class = "text-xs text-secondary" },
                    ],
                },
            ],
        };
    }

    private static NodeList BuildSlowMorningsPages()
    {
        return
        [
            // 1: Front Cover
            new Div
            {
                Class = "relative h-full w-full overflow-hidden",
                Style = "background: #2B2622;",
                Children =
                [
                    new DrawingSurface(PaintDawnCover)
                    {
                        Width = 260f,
                        Height = 361f,
                        Class = "pointer-events-none absolute inset-0 h-full w-full",
                    },
                    new Div
                    {
                        Class = "pointer-events-none absolute inset-0",
                        Style = "background: linear-gradient(180deg, rgba(0,0,0,0) 45%, rgba(0,0,0,0.69) 100%);",
                    },
                    new Div
                    {
                        Class = "absolute inset-x-0 bottom-0 flex flex-col gap-1",
                        Style = "padding: 0 20px 22px 20px;",
                        Children =
                        [
                            new UIText("No. 07") { Style = "font-size: 11px; color: rgba(255,255,255,0.85);" },
                            new UIText("Slow mornings") { Class = "font-semibold leading-tight", Style = "font-size: 23px; color: #FFFFFF;" },
                        ],
                    },
                ],
            },
            // 2: Essay
            new Div
            {
                Class = "relative flex h-full w-full flex-col justify-center",
                Style = "padding: 22px;",
                Children =
                [
                    new Div
                    {
                        Class = "flex flex-col gap-2.5",
                        Children =
                        [
                            new UIText("Going nowhere, carefully") { Class = "font-semibold leading-snug text-foreground", Style = "font-size: 20px;" },
                            new UIText("Five places to stand still for an hour: a road, a shore, a field and two windows. Nothing happens in them, and that is the point.")
                            {
                                Class = "text-xs leading-relaxed text-secondary",
                            },
                        ],
                    },
                    new UIText("2") { Class = "absolute font-mono text-[11px] tabular-nums text-muted", Style = "right: 22px; bottom: 18px;" },
                ],
            },
            // 3: Plate one
            new Div
            {
                Class = "relative flex h-full w-full flex-col",
                Style = "padding: 22px 20px 18px 20px; gap: 10px;",
                Children =
                [
                    new Div
                    {
                        Class = "w-full overflow-hidden rounded-[2px]",
                        Style = "height: 196px;",
                        Children = [new DrawingSurface(PaintMistRoad) { Width = 220f, Height = 196f, Class = "block h-full w-full" }],
                    },
                    new UIText("Plate one. Taken before anyone else was up.") { Class = "text-[11px] leading-snug text-secondary" },
                    new UIText("3") { Class = "absolute font-mono text-[11px] tabular-nums text-muted", Style = "right: 22px; bottom: 18px;" },
                ],
            },
            // 4: Plate two
            new Div
            {
                Class = "relative flex h-full w-full flex-col",
                Style = "padding: 22px 20px 18px 20px; gap: 10px;",
                Children =
                [
                    new Div
                    {
                        Class = "w-full overflow-hidden rounded-[2px]",
                        Style = "height: 230px;",
                        Children = [new DrawingSurface(PaintWarmRoad) { Width = 220f, Height = 230f, Class = "block h-full w-full" }],
                    },
                    new UIText("Plate two. The same view, an hour later.") { Class = "text-[11px] leading-snug text-secondary" },
                    new UIText("4") { Class = "absolute font-mono text-[11px] tabular-nums text-muted", Style = "left: 22px; bottom: 18px;" },
                ],
            },
            // 5: Quote
            new Div
            {
                Class = "relative flex h-full w-full flex-col justify-center",
                Style = "padding: 22px;",
                Children =
                [
                    new Div
                    {
                        Class = "flex flex-col gap-3",
                        Children =
                        [
                            new UIText("\u201CThe best part of the trip was the part where we stopped.\u201D") { Class = "font-semibold leading-snug text-foreground", Style = "font-size: 21px;" },
                            new UIText("Noor Haddad, walker") { Class = "text-[11px] text-secondary" },
                        ],
                    },
                    new UIText("5") { Class = "absolute font-mono text-[11px] tabular-nums text-muted", Style = "right: 22px; bottom: 18px;" },
                ],
            },
            // 6: Full bleed
            new Div
            {
                Class = "relative h-full w-full overflow-hidden",
                Style = "background: linear-gradient(180deg, #525C52 0%, #948F70 48%, #2E3026 100%);",
            },
            // 7: Next issue
            new Div
            {
                Class = "relative flex h-full w-full flex-col justify-center",
                Style = "padding: 22px;",
                Children =
                [
                    new UIText("Next issue") { Class = "font-semibold text-foreground", Style = "font-size: 20px;" },
                    new UIText("Late evenings: porches, platforms and the last bus home.") { Class = "mt-2 text-xs leading-relaxed text-secondary" },
                    new UIText("7") { Class = "absolute font-mono text-[11px] tabular-nums text-muted", Style = "right: 22px; bottom: 18px;" },
                ],
            },
            // 8: Back cover
            new Div
            {
                Class = "relative flex h-full w-full flex-col justify-end",
                Style = "background: #2B2622; padding: 0 20px 22px 20px;",
                Children = [new UIText("Slow mornings \u00B7 No. 07") { Style = "font-size: 11px; color: rgba(255,255,255,0.70);" }],
            },
        ];
    }

    private static void PaintDawnCover(DrawingSurfacePaintContext ctx)
    {
        var dc = ctx.DrawingContext;
        var r = ctx.ContentBox;
        float w = r.Width;
        float h = r.Height;

        var sky = new LinearGradientBrush(
            new Point(0f, 0f),
            new Point(0f, h * 0.65f),
            PageCurlRenderer.ExpandStops16([
                new GradientStop(0.0f, new Color(0.24f, 0.25f, 0.30f, 1f)),
                new GradientStop(0.55f, new Color(0.62f, 0.51f, 0.45f, 1f)),
                new GradientStop(1.0f, new Color(0.89f, 0.74f, 0.59f, 1f)),
            ]));
        dc.FillRect(r, new Paint(sky));

        var sunGlow = new RadialGradientBrush(
            new Point(w * 0.64f, h * 0.44f),
            w * 0.58f,
            PageCurlRenderer.ExpandStops16([
                new GradientStop(0.0f, new Color(1.0f, 0.94f, 0.80f, 0.90f)),
                new GradientStop(0.4f, new Color(0.95f, 0.76f, 0.56f, 0.45f)),
                new GradientStop(1.0f, new Color(0.95f, 0.76f, 0.56f, 0.0f)),
            ]));
        dc.FillCircle(new Point(w * 0.64f, h * 0.44f), w * 0.58f, new Paint(sunGlow));

        var ridge = new PathBuilder();
        ridge.MoveTo(0f, h * 0.60f);
        ridge.LineTo(w * 0.28f, h * 0.52f);
        ridge.LineTo(w * 0.58f, h * 0.58f);
        ridge.LineTo(w * 0.85f, h * 0.53f);
        ridge.LineTo(w, h * 0.56f);
        ridge.LineTo(w, h);
        ridge.LineTo(0f, h);
        ridge.Close();
        dc.FillPath(ridge.ToPath(), new Color(0.29f, 0.25f, 0.24f, 0.82f));

        var sea = new LinearGradientBrush(
            new Point(0f, h * 0.58f),
            new Point(0f, h),
            PageCurlRenderer.ExpandStops16([
                new GradientStop(0.0f, new Color(0.36f, 0.32f, 0.30f, 0.85f)),
                new GradientStop(1.0f, new Color(0.14f, 0.12f, 0.11f, 1f)),
            ]));
        dc.FillRect(new Rect(0f, h * 0.58f, w, h * 0.42f), new Paint(sea));

        dc.Save();
        dc.ClipRect(new Rect(0f, h * 0.58f, w, h * 0.42f));
        var shimmer = new RadialGradientBrush(
            new Point(w * 0.64f, h * 0.60f),
            w * 0.34f,
            PageCurlRenderer.ExpandStops16([
                new GradientStop(0.0f, new Color(1f, 0.90f, 0.72f, 0.32f)),
                new GradientStop(0.45f, new Color(1f, 0.86f, 0.66f, 0.12f)),
                new GradientStop(1.0f, new Color(1f, 0.86f, 0.66f, 0.0f)),
            ]));
        dc.FillCircle(new Point(w * 0.64f, h * 0.60f), w * 0.34f, new Paint(shimmer));
        dc.Restore();

        var scrim = new LinearGradientBrush(
            new Point(0f, h * 0.45f),
            new Point(0f, h),
            PageCurlRenderer.ExpandStops16([
                new GradientStop(0.0f, new Color(0f, 0f, 0f, 0f)),
                new GradientStop(1.0f, new Color(0f, 0f, 0f, 0.68f)),
            ]));
        dc.FillRect(new Rect(0f, h * 0.45f, w, h * 0.55f), new Paint(scrim));
    }

    private static void PaintMistRoad(DrawingSurfacePaintContext ctx)
    {
        var dc = ctx.DrawingContext;
        var r = ctx.ContentBox;
        float w = r.Width;
        float h = r.Height;

        var sky = new LinearGradientBrush(
            new Point(0f, 0f),
            new Point(0f, h),
            PageCurlRenderer.ExpandStops16([
                new GradientStop(0.0f, new Color(0.22f, 0.29f, 0.38f, 1f)),
                new GradientStop(0.55f, new Color(0.56f, 0.64f, 0.70f, 1f)),
                new GradientStop(0.70f, new Color(0.84f, 0.83f, 0.80f, 1f)),
                new GradientStop(1.0f, new Color(0.28f, 0.31f, 0.33f, 1f)),
            ]));
        dc.FillRect(r, new Paint(sky));

        dc.FillRect(new Rect(0f, h * 0.48f, w, h * 0.16f), new Color(0.92f, 0.93f, 0.94f, 0.35f));

        var road = new PathBuilder();
        road.MoveTo(w * 0.44f, h * 0.62f);
        road.LineTo(w * 0.54f, h * 0.62f);
        road.LineTo(w * 0.82f, h);
        road.LineTo(w * 0.16f, h);
        road.Close();
        dc.FillPath(road.ToPath(), new Color(0.20f, 0.22f, 0.25f, 0.88f));

        var trees = new PathBuilder();
        trees.MoveTo(0f, h * 0.64f);
        trees.LineTo(w * 0.15f, h * 0.55f);
        trees.LineTo(w * 0.34f, h * 0.60f);
        trees.LineTo(w * 0.46f, h * 0.62f);
        trees.LineTo(w * 0.46f, h * 0.66f);
        trees.LineTo(0f, h * 0.66f);
        trees.Close();
        dc.FillPath(trees.ToPath(), new Color(0.18f, 0.22f, 0.24f, 0.72f));
    }

    private static void PaintWarmRoad(DrawingSurfacePaintContext ctx)
    {
        var dc = ctx.DrawingContext;
        var r = ctx.ContentBox;
        float w = r.Width;
        float h = r.Height;

        var sky = new LinearGradientBrush(
            new Point(0f, 0f),
            new Point(0f, h),
            PageCurlRenderer.ExpandStops16([
                new GradientStop(0.0f, new Color(0.55f, 0.70f, 0.82f, 1f)),
                new GradientStop(0.52f, new Color(0.93f, 0.86f, 0.74f, 1f)),
                new GradientStop(0.66f, new Color(0.82f, 0.72f, 0.54f, 1f)),
                new GradientStop(1.0f, new Color(0.45f, 0.42f, 0.35f, 1f)),
            ]));
        dc.FillRect(r, new Paint(sky));

        dc.FillCircle(new Point(w * 0.72f, h * 0.28f), w * 0.11f, new Color(1f, 0.97f, 0.88f, 0.92f));

        var road = new PathBuilder();
        road.MoveTo(w * 0.44f, h * 0.62f);
        road.LineTo(w * 0.54f, h * 0.62f);
        road.LineTo(w * 0.82f, h);
        road.LineTo(w * 0.16f, h);
        road.Close();
        dc.FillPath(road.ToPath(), new Color(0.38f, 0.35f, 0.32f, 0.82f));
    }
}
