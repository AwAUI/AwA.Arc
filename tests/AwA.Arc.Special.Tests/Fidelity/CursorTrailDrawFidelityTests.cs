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

namespace AwA.Arc.Special.Tests.Fidelity;

[Collection("SpecialTheme")]
public sealed class CursorTrailDrawFidelityTests
{
    private const string ShotDir = "/Users/token/.gemini/antigravity-cli/brain/6839cff4-3554-4b62-9bb5-3c4e5700bf78/scratch/shots";

    [Fact]
    public void InkGeometry_TapersEnds_SweepsSharpTurns_AndResamplesEvenly()
    {
        // Single point yields a 16-vertex dot polygon
        var outline = new List<BoardPoint>();
        CursorTrailDrawInkGeometry.Build([new BoardPoint(100, 100)], [8.0], 1, 14.5, 18.0, outline);
        Assert.Equal(16, outline.Count);
        Assert.NotNull(CursorTrailDrawInkGeometry.ToPath(outline));

        // Straight tapered stroke: start width tapers from 0.35x, middle is full width, end tapers to 0.45x
        var line = new List<BoardPoint>();
        var widths = new List<double>();
        for (int i = 0; i <= 40; i++)
        {
            line.Add(new BoardPoint(i * 5.0, 50.0));
            widths.Add(10.0);
        }
        CursorTrailDrawInkGeometry.Build(line, widths, line.Count, 20.0, 20.0, outline);
        Assert.True(outline.Count > 80);
        // First left edge point at x=0 has y offset ~ 10 * 0.5 * 0.35 = 1.75
        Assert.InRange(Math.Abs(outline[0].Y - 50.0), 1.65, 1.85);
        // Midpoint at index 20 has full half-width = 5.0
        Assert.InRange(Math.Abs(outline[20].Y - 50.0), 4.9, 5.1);

        // Sharp reversal turn (Dot < -0.1) adds round turn sweep vertices without collapsing
        var hairpin = new BoardPoint[] { new(0, 0), new(50, 0), new(10, 4) };
        var hairpinW = new double[] { 6.0, 6.0, 6.0 };
        CursorTrailDrawInkGeometry.Build(hairpin, hairpinW, 3, 0, 0, outline);
        Assert.True(outline.Count >= 40, $"Expected sharp-turn sweep vertices, got {outline.Count}");

        // Resampling produces evenly spaced points and linearly interpolated widths
        var resampled = CursorTrailDrawInkGeometry.Resample([new BoardPoint(0, 0), new BoardPoint(100, 0)], 11);
        Assert.Equal(11, resampled.Length);
        Assert.Equal(50.0, resampled[5].X, 4);
        var resampledW = CursorTrailDrawInkGeometry.ResampleWidths([new BoardPoint(0, 0), new BoardPoint(100, 0)], [2.0, 10.0], 5);
        Assert.Equal(6.0, resampledW[2], 4);
    }

    [Fact]
    public void Recognizer_SnapsAllSevenShapes_AndKeepsFreehandSquiggles()
    {
        // 1. Line snapped to horizontal (within 7 degrees)
        var roughLine = new List<BoardPoint>();
        for (int i = 0; i <= 20; i++)
        {
            double t = i / 20.0;
            roughLine.Add(new BoardPoint(100 + t * 300, 200 + t * 12 + Math.Sin(t * Math.PI * 2) * 1.5));
        }
        var line = CursorTrailDrawRecognizer.Recognize(roughLine);
        Assert.NotNull(line);
        Assert.Equal(CursorTrailDrawShape.Line, line!.Value.Shape);
        Assert.Equal(0.0, line.Value.Angle, 4);

        // 2. Circle
        var roughCircle = new List<BoardPoint>();
        for (int i = 0; i <= 64; i++)
        {
            double a = i / 64.0 * Math.PI * 2.0 * 1.03;
            roughCircle.Add(new BoardPoint(500 + Math.Cos(a) * 110, 300 + Math.Sin(a) * 105));
        }
        var circle = CursorTrailDrawRecognizer.Recognize(roughCircle);
        Assert.NotNull(circle);
        Assert.Equal(CursorTrailDrawShape.Circle, circle!.Value.Shape);

        // 3. Ellipse (aspect > 1.22)
        var roughEllipse = new List<BoardPoint>();
        for (int i = 0; i <= 64; i++)
        {
            double a = i / 64.0 * Math.PI * 2.0;
            roughEllipse.Add(new BoardPoint(500 + Math.Cos(a) * 180, 300 + Math.Sin(a) * 80));
        }
        var ellipse = CursorTrailDrawRecognizer.Recognize(roughEllipse);
        Assert.NotNull(ellipse);
        Assert.Equal(CursorTrailDrawShape.Ellipse, ellipse!.Value.Shape);

        // 4. Square
        var roughSquare = PolyStroke([new(100, 100), new(260, 102), new(258, 260), new(102, 258), new(100, 104)]);
        var sq = CursorTrailDrawRecognizer.Recognize(roughSquare);
        Assert.NotNull(sq);
        Assert.Equal(CursorTrailDrawShape.Square, sq!.Value.Shape);

        // 5. Rectangle
        var roughRect = PolyStroke([new(100, 100), new(380, 103), new(378, 250), new(102, 248), new(101, 105)]);
        var rect = CursorTrailDrawRecognizer.Recognize(roughRect);
        Assert.NotNull(rect);
        Assert.Equal(CursorTrailDrawShape.Rectangle, rect!.Value.Shape);

        // 6. Triangle
        var roughTri = PolyStroke([new(300, 100), new(460, 320), new(140, 318), new(300, 104)]);
        var tri = CursorTrailDrawRecognizer.Recognize(roughTri);
        Assert.NotNull(tri);
        Assert.Equal(CursorTrailDrawShape.Triangle, tri!.Value.Shape);

        // 7. Non-rectangular Quad (trapezoid)
        var roughQuad = PolyStroke([new(200, 120), new(380, 120), new(480, 310), new(110, 310), new(202, 124)]);
        var quad = CursorTrailDrawRecognizer.Recognize(roughQuad);
        Assert.NotNull(quad);
        Assert.Equal(CursorTrailDrawShape.Quad, quad!.Value.Shape);

        // 8. Freehand S-curve squiggle stays freehand (null)
        var squiggle = new List<BoardPoint>();
        for (int i = 0; i <= 40; i++)
        {
            double t = i / 40.0;
            squiggle.Add(new BoardPoint(100 + t * 400, 300 + Math.Sin(t * Math.PI * 3.0) * 90));
        }
        Assert.Null(CursorTrailDrawRecognizer.Recognize(squiggle));
    }

    [Fact]
    public void Physics_SnapKeepAsDrawn_LaserDecay_Keyboard_AndZeroDomRebuilds()
    {
        // Verify exact pressure & tip smoothing curves from TKCode.Arc
        Assert.Equal(1.0, CursorTrailDraw.PressureForSpeed(0.0), 4);
        Assert.Equal(1.0, CursorTrailDraw.PressureForSpeed(200.0), 4);
        Assert.Equal(0.35, CursorTrailDraw.PressureForSpeed(2300.0), 4);
        Assert.InRange(CursorTrailDraw.TipTime(0.5), 0.020, 0.022);

        using var host = new SpecialTestHost(width: 960f, height: 720f);
        var changes = new List<CursorTrailDrawChange>();
        CursorTrailDraw? board = null;

        host.Mount(new Div
        {
            Class = "flex w-full items-center justify-center p-4",
            Children =
            [
                new CursorTrailDraw
                {
                    Label = "Fidelity board",
                    PlaysIntro = false,
                    OnReady = b => board = b,
                    OnItemsChanged = (change, _, _) => changes.Add(change),
                },
            ],
        });

        Assert.NotNull(board);
        var surfaceBefore = host.FindBySlot("arc-cursor-trail-draw-canvas")!;
        var rect = surfaceBefore.GetBoundingClientRect();
        Assert.True(rect.Width > 500f && rect.Height > 300f, $"Unexpected board size: {rect.Width}x{rect.Height}");

        // 1. Draw a rough circle via pointer drag (advancing clock so tip smoothing samples points)
        float cx = rect.Left + rect.Width * 0.5f;
        float cy = rect.Top + rect.Height * 0.45f;
        float r = 72f;
        host.PointerDown(new Point(cx + r, cy));
        for (int i = 1; i <= 40; i++)
        {
            double a = i / 40.0 * Math.PI * 2.0 * 1.02;
            host.AdvanceClock(16);
            host.PointerMove(new Point(cx + (float)Math.Cos(a) * r, cy + (float)Math.Sin(a) * r));
        }
        host.AdvanceClock(16);
        host.PointerUp(new Point(cx + r, cy));

        Assert.Contains(CursorTrailDrawChange.Snapped, changes);
        Assert.Single(board!.Items);
        Assert.Equal(CursorTrailDrawShape.Circle, board.Items[0].Shape);
        Assert.True(board.IsChipShown);

        // Advance clock through snap spring morph & chip entrance — DrawingSurface element stays identical!
        for (int i = 0; i < 30; i++)
        {
            host.AdvanceClock(16);
        }
        Assert.Same(surfaceBefore, host.FindBySlot("arc-cursor-trail-draw-canvas"));
        Assert.True(board.ChipOpacity > 0.9);

        // 2. Click "Keep original" -> reverts cleanly to freehand Stroke with reverse spring morph
        host.Click(host.FindBySlot("arc-cursor-trail-draw-keep")!);
        Assert.Contains(CursorTrailDrawChange.KeptAsDrawn, changes);
        Assert.Equal(CursorTrailDrawShape.Stroke, board.Items[0].Shape);
        Assert.False(board.IsChipShown);
        for (int i = 0; i < 20; i++) host.AdvanceClock(16);
        Assert.Same(surfaceBefore, host.FindBySlot("arc-cursor-trail-draw-canvas"));

        // 3. Switch to Laser via shortcut 'L', sweep, verify trail accumulates then decays to 0
        host.KeyDown(surfaceBefore, PhysicalKey.KeyL, "l");
        Assert.Equal(CursorTrailDrawTool.Laser, board.EffectiveTool);

        host.PointerDown(new Point(rect.Left + 100, rect.Top + 260));
        for (int i = 1; i <= 10; i++)
        {
            host.AdvanceClock(16);
            host.PointerMove(new Point(rect.Left + 100 + i * 24, rect.Top + 260 + (float)Math.Sin(i * 0.4) * 18));
        }
        Assert.True(board.LaserPointCount >= 5);
        host.PointerUp(new Point(rect.Left + 340, rect.Top + 260));
        // Laser adds no committed items
        Assert.Single(board.Items);

        // Let laser fade completely (> 700 ms)
        for (int i = 0; i < 60; i++) host.AdvanceClock(16);
        Assert.Equal(0, board.LaserPointCount);
        Assert.Same(surfaceBefore, host.FindBySlot("arc-cursor-trail-draw-canvas"));

        // 4. Switch back to Pen ('P'), draw via keyboard (Space + hold ArrowRight + Space), then Ctrl+Z undo
        host.KeyDown(surfaceBefore, PhysicalKey.KeyP, "p");
        Assert.Equal(CursorTrailDrawTool.Pen, board.EffectiveTool);
        host.KeyDown(surfaceBefore, PhysicalKey.Space, " ");
        host.Root.Input.DispatchKey(new RawKeyEvent(RawKeyEventType.Down, PhysicalKey.ArrowRight, KeyModifiers.None, false, 0, host.Clock.Now, "ArrowRight"));
        host.Frame();
        for (int i = 0; i < 15; i++) host.AdvanceClock(16);
        host.Root.Input.DispatchKey(new RawKeyEvent(RawKeyEventType.Up, PhysicalKey.ArrowRight, KeyModifiers.None, false, 0, host.Clock.Now, "ArrowRight"));
        host.Frame();
        host.KeyDown(surfaceBefore, PhysicalKey.Space, " ");
        Assert.Equal(2, board.Items.Count);

        host.KeyDown(surfaceBefore, PhysicalKey.KeyZ, "z", KeyModifiers.Control);
        Assert.Single(board.Items);
        Assert.Contains(CursorTrailDrawChange.Undone, changes);
        Assert.Same(surfaceBefore, host.FindBySlot("arc-cursor-trail-draw-canvas"));
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void ReducedMotion_PlacesIntroImmediately_SnapsWithoutMorph_AndLaserDotOnly()
    {
        using var host = new SpecialTestHost(width: 960f, height: 720f);
        CursorTrailDraw? board = null;
        host.Mount(new CursorTrailDraw
        {
            PlaysIntro = true,
            MotionLevelOverride = ArcMotionLevel.Reduced,
            OnReady = b => board = b,
        });

        Assert.NotNull(board);
        // Intro finishes immediately with 3 clean shapes: Rectangle, Circle, Line
        Assert.False(board!.IsIntroPlaying);
        Assert.Equal(3, board.Items.Count);
        Assert.Equal(CursorTrailDrawShape.Rectangle, board.Items[0].Shape);
        Assert.Equal(CursorTrailDrawShape.Circle, board.Items[1].Shape);
        Assert.Equal(CursorTrailDrawShape.Line, board.Items[2].Shape);

        // Laser leaves no trail under Reduced motion
        var canvas = host.FindBySlot("arc-cursor-trail-draw-canvas")!;
        var r = canvas.GetBoundingClientRect();
        host.Click(host.FindBySlot("arc-cursor-trail-draw-laser")!);
        host.PointerDown(new Point(r.Left + 100, r.Top + 100));
        host.PointerMove(new Point(r.Left + 260, r.Top + 160));
        host.PointerUp(new Point(r.Left + 260, r.Top + 160));
        Assert.Equal(0, board.LaserPointCount);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void RenderVisualVerificationScreenshots()
    {
        Directory.CreateDirectory(ShotDir);

        // 1. Default Light state: Official Preview "Release plan sketch" with completed intro sketch (clean box, clean circle, accent line)
        RenderVisualShot(
            Path.Combine(ShotDir, "CursorTrailDraw_default.png"),
            width: 960f,
            height: 660f,
            appearance: ArcAppearance.Light,
            rootNode: new Div
            {
                Class = "flex h-full w-full items-center justify-center bg-background p-6",
                Children =
                [
                    new CursorTrailDraw
                    {
                        Label = "Release plan sketch",
                        MaxWidth = 904f,
                        PlaysIntro = true,
                    },
                ],
            },
            interact: (_, clock, runFrame) =>
            {
                // Advance full intro + full laser fade (~7.0s) so all 3 shapes snap & settle cleanly with zero laser remnant
                for (int i = 0; i < 440; i++)
                {
                    clock.Advance(TimeSpan.FromMilliseconds(16));
                    runFrame();
                }
            });

        // 2. Interactive Light state: Mid-walkthrough with snapped shapes, tapered crimson calligraphy flourish,
        //    floating "Tidied into a circle · Keep original" chip at top, AND live thinning laser trail + cursor!
        CursorTrailDraw? interactiveBoard = null;
        RenderVisualShot(
            Path.Combine(ShotDir, "CursorTrailDraw_interactive.png"),
            width: 960f,
            height: 660f,
            appearance: ArcAppearance.Light,
            rootNode: new Div
            {
                Class = "flex h-full w-full items-center justify-center bg-background p-6",
                Children =
                [
                    new CursorTrailDraw
                    {
                        Label = "Design walkthrough",
                        MaxWidth = 904f,
                        PlaysIntro = true,
                        OnReady = b => interactiveBoard = b,
                    },
                ],
            },
            interact: (root, clock, runFrame) =>
            {
                // Let the intro finish cleanly (~7.0s) so box, circle, and accent line are settled
                for (int i = 0; i < 440; i++)
                {
                    clock.Advance(TimeSpan.FromMilliseconds(16));
                    runFrame();
                }

                // Add a flowing crimson freehand calligraphy S-wave (shows velocity-sensitive width + start/end taper!)
                var canvas = FindBySlot(root.RootElement, "arc-cursor-trail-draw-canvas")!;
                var r = canvas.GetBoundingClientRect();

                var swatches = FindAllBySlot(root.RootElement, "arc-cursor-trail-draw-ink");
                if (swatches.Count >= 3)
                {
                    ClickElement(root, swatches[2], runFrame);
                }

                Point WavePt(double t) => new(
                    r.Left + r.Width * (float)(0.13 + t * 0.34),
                    r.Top + r.Height * (float)(0.74 + Math.Sin(t * Math.PI * 2.5) * 0.055));

                DispatchPointer(root, RawPointerEventType.Down, WavePt(0), PointerButtons.Left, PointerButtons.Left, 7100);
                runFrame();
                for (int step = 1; step <= 32; step++)
                {
                    clock.Advance(TimeSpan.FromMilliseconds(16));
                    DispatchPointer(root, RawPointerEventType.Move, WavePt(step / 32.0), PointerButtons.None, PointerButtons.Left, 7100 + step * 16);
                    runFrame();
                }
                // Brief settle so tip catches up smoothly before lift
                clock.Advance(TimeSpan.FromMilliseconds(32));
                runFrame();
                DispatchPointer(root, RawPointerEventType.Up, WavePt(1.0), PointerButtons.Left, PointerButtons.None, 7700);
                runFrame();

                // Draw a rough triangle in Accent ink so it snaps cleanly & displays the floating "Tidied into a triangle · Keep original" chip!
                if (swatches.Count >= 2)
                {
                    ClickElement(root, swatches[1], runFrame);
                }
                var triPts = new Point[]
                {
                    new(r.Left + r.Width * 0.485f, r.Top + r.Height * 0.24f),
                    new(r.Left + r.Width * 0.56f, r.Top + r.Height * 0.41f),
                    new(r.Left + r.Width * 0.41f, r.Top + r.Height * 0.41f),
                    new(r.Left + r.Width * 0.485f, r.Top + r.Height * 0.25f),
                };
                DispatchPointer(root, RawPointerEventType.Down, triPts[0], PointerButtons.Left, PointerButtons.Left, 7800);
                runFrame();
                int ts = 7816;
                for (int leg = 0; leg < 3; leg++)
                {
                    Point a = triPts[leg];
                    Point b = triPts[leg + 1];
                    for (int k = 1; k <= 10; k++)
                    {
                        float f = k / 10f;
                        clock.Advance(TimeSpan.FromMilliseconds(16));
                        DispatchPointer(root, RawPointerEventType.Move, new Point(a.X + (b.X - a.X) * f, a.Y + (b.Y - a.Y) * f), PointerButtons.None, PointerButtons.Left, ts);
                        ts += 16;
                        runFrame();
                    }
                }
                DispatchPointer(root, RawPointerEventType.Up, triPts[^1], PointerButtons.Left, PointerButtons.None, ts);
                runFrame();

                // Let snap morph settle and floating chip spring cleanly to full opacity (~500ms)
                for (int i = 0; i < 35; i++)
                {
                    clock.Advance(TimeSpan.FromMilliseconds(16));
                    runFrame();
                }

                // Hover cursor slightly to the right of the triangle so pen nib cursor is visible
                DispatchPointer(root, RawPointerEventType.Move, new Point(r.Left + r.Width * 0.58f, r.Top + r.Height * 0.32f), PointerButtons.None, PointerButtons.None, ts + 600);
                runFrame();
                for (int i = 0; i < 10; i++)
                {
                    clock.Advance(TimeSpan.FromMilliseconds(16));
                    runFrame();
                }

                Assert.NotNull(interactiveBoard);
                Assert.True(interactiveBoard!.IsChipShown);
                Assert.True(interactiveBoard.ChipOpacity > 0.95);
            });

        // 3. Dark theme state: Dark appearance with crisp OKLab dark stage, completed intro + active chip + laser sweep
        RenderVisualShot(
            Path.Combine(ShotDir, "CursorTrailDraw_dark.png"),
            width: 960f,
            height: 660f,
            appearance: ArcAppearance.Dark,
            rootNode: new Div
            {
                Class = "flex h-full w-full items-center justify-center bg-background p-6",
                Children =
                [
                    new CursorTrailDraw
                    {
                        Label = "Release plan sketch",
                        MaxWidth = 904f,
                        PlaysIntro = true,
                    },
                ],
            },
            interact: (_, clock, runFrame) =>
            {
                // Advance to 5.65s: box, circle, accent join line snapped, "Tidied into a line" chip visible, laser sweeping under circle!
                for (int i = 0; i < 353; i++)
                {
                    clock.Advance(TimeSpan.FromMilliseconds(16));
                    runFrame();
                }
            });

        Assert.True(File.Exists(Path.Combine(ShotDir, "CursorTrailDraw_default.png")));
        Assert.True(File.Exists(Path.Combine(ShotDir, "CursorTrailDraw_interactive.png")));
        Assert.True(File.Exists(Path.Combine(ShotDir, "CursorTrailDraw_dark.png")));
    }

    private static List<BoardPoint> PolyStroke(BoardPoint[] vertices)
    {
        var pts = new List<BoardPoint>();
        for (int i = 0; i < vertices.Length - 1; i++)
        {
            BoardPoint a = vertices[i];
            BoardPoint b = vertices[i + 1];
            for (int k = 0; k < 16; k++)
            {
                double t = k / 16.0;
                pts.Add(new BoardPoint(a.X + (b.X - a.X) * t, a.Y + (b.Y - a.Y) * t));
            }
        }
        pts.Add(vertices[^1]);
        return pts;
    }

    private static void DispatchPointer(UIRoot root, RawPointerEventType type, Point pos, PointerButtons button, PointerButtons buttons, int ms)
    {
        root.Input.DispatchPointer(new RawPointerEvent(type, PointerType.Mouse, 1, pos, button, buttons, KeyModifiers.None, TimeSpan.FromMilliseconds(ms)));
    }

    private static void ClickElement(UIRoot root, Element el, Action runFrame)
    {
        var b = el.GetBoundingClientRect();
        var pt = b.Center;
        DispatchPointer(root, RawPointerEventType.Down, pt, PointerButtons.Left, PointerButtons.Left, 100);
        runFrame();
        DispatchPointer(root, RawPointerEventType.Up, pt, PointerButtons.Left, PointerButtons.None, 120);
        runFrame();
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
        ArcThemeManager.Apply(ArcThemeState.Default with { Appearance = appearance, AccentPreset = ArcAccentPreset.Blue });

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
            ArcThemeManager.Apply(ArcThemeState.Default);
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
        var list = FindAllBySlot(root, slot);
        return list.Count > 0 ? list[0] : null;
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
