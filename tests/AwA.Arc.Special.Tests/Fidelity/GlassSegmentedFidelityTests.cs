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
public sealed class GlassSegmentedFidelityTests
{
    private const string ShotDir = "/Users/token/.gemini/antigravity-cli/brain/6839cff4-3554-4b62-9bb5-3c4e5700bf78/scratch/shots";

    private static readonly IReadOnlyList<GlassSegment> s_timeSegments =
    [
        new GlassSegment { Value = "day", Label = "Day" },
        new GlassSegment { Value = "week", Label = "Week" },
        new GlassSegment { Value = "month", Label = "Month" },
        new GlassSegment { Value = "year", Label = "Year" },
    ];

    private static readonly IReadOnlyList<GlassSegment> s_iconSegments =
    [
        new GlassSegment { Value = "light", Label = "Light", Icon = ArcIcons.Sun },
        new GlassSegment { Value = "dark", Label = "Dark", Icon = ArcIcons.Moon },
        new GlassSegment { Value = "auto", Label = "Auto", Icon = ArcIcons.SunMoon, IsEnabled = false },
        new GlassSegment { Value = "screen", Label = "Screen", Icon = ArcIcons.Monitor },
    ];

    private static readonly IReadOnlyList<string> s_speedItems = ["0.5×", "1×", "1.5×", "2×"];

    [Fact]
    public void GlassSegmented_AlwaysHasSelection_AndLensSitsOnAutoSizedSegment()
    {
        using var host = new SpecialTestHost(width: 640f, height: 260f);
        var control = new GlassSegmented { Segments = s_timeSegments };
        host.Mount(new Div
        {
            Class = "flex h-full w-full items-center justify-center",
            Children = [control],
        });

        var track = host.FindBySlot("arc-glass-segmented")!;
        var segs = host.FindAllBySlot("arc-glass-segmented-segment");
        Assert.Equal(4, segs.Count);
        Assert.Equal(0, control.ActiveSelectedIndex);
        Assert.Equal("true", segs[0].GetAttribute("aria-selected"));
        Assert.Equal("false", segs[1].GetAttribute("aria-selected"));
        Assert.Equal("true", segs[0].GetAttribute("data-under-lens"));
        Assert.Equal("0", segs[0].GetAttribute("tabindex"));
        Assert.Equal("-1", segs[1].GetAttribute("tabindex"));
        Assert.Equal("true", track.GetAttribute("data-frosted"));
        Assert.Equal("false", track.GetAttribute("data-solid"));

        // Auto-sized segments: "Month" should be wider than "Day"
        var dayRect = segs[0].GetBoundingClientRect();
        var monthRect = segs[2].GetBoundingClientRect();
        Assert.True(monthRect.Width > dayRect.Width, $"Expected 'Month' ({monthRect.Width}) to be wider than 'Day' ({dayRect.Width}).");

        // Trigger a software render so Frame 1 paint runs and verifies lens alignment
        using var bmp = host.RenderBitmap(Color.White);
        var trackRect = track.GetBoundingClientRect();
        var expectedLocal = new Rect(dayRect.Left - trackRect.Left, dayRect.Top - trackRect.Top, dayRect.Width, dayRect.Height);
        Assert.InRange(Math.Abs(control.CurrentLensRect.Left - expectedLocal.Left), 0f, 0.5f);
        Assert.InRange(Math.Abs(control.CurrentLensRect.Right - expectedLocal.Right), 0f, 0.5f);
        Assert.InRange(control.CurrentLensOpacity, 0.999, 1.001);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void GlassSegmented_FullMotion_LeadingEdgeRunsAheadToStretchLens_ZeroDomRebuilds()
    {
        using var host = new SpecialTestHost(width: 640f, height: 260f);
        int selectedIdx = -1;
        var control = new GlassSegmented
        {
            Segments = s_timeSegments,
            OnSelect = (i, _) => selectedIdx = i,
        };
        host.Mount(new Div
        {
            Class = "flex h-full w-full items-center justify-center",
            Children = [control],
        });
        using (var _ = host.RenderBitmap(Color.White)) { }

        var track = host.FindBySlot("arc-glass-segmented")!;
        var paneBefore = host.FindBySlot("arc-glass-segmented-pane") as DrawingSurfaceElement;
        var segs = host.FindAllBySlot("arc-glass-segmented-segment");
        Assert.NotNull(paneBefore);

        var trackRect = track.GetBoundingClientRect();
        var fromGlobal = segs[0].GetBoundingClientRect();
        var toGlobal = segs[3].GetBoundingClientRect();
        var from = new Rect(fromGlobal.Left - trackRect.Left, fromGlobal.Top - trackRect.Top, fromGlobal.Width, fromGlobal.Height);
        var to = new Rect(toGlobal.Left - trackRect.Left, toGlobal.Top - trackRect.Top, toGlobal.Width, toGlobal.Height);

        // Click segment 3 ("Year")
        host.Click(segs[3]);
        Assert.Equal(3, selectedIdx);
        Assert.Equal(3, control.ActiveSelectedIndex);

        // Advance ~80ms (5 frames): leading edge (Right) must run ahead of trailing edge (Left), stretching the lens!
        for (int i = 0; i < 5; i++)
        {
            host.AdvanceClock(16);
        }

        var lens = control.CurrentLensRect;
        double leadingProgress = (lens.Right - from.Right) / (to.Right - from.Right);
        double trailingProgress = (lens.Left - from.Left) / (to.Left - from.Left);
        Assert.True(leadingProgress > trailingProgress,
            $"Expected leading edge ({leadingProgress:F3}) to run ahead of trailing edge ({trailingProgress:F3}).");
        Assert.True(lens.Width > MathF.Max(from.Width, to.Width),
            $"Expected mid-flight lens width ({lens.Width:F1}) to stretch beyond both from ({from.Width:F1}) and to ({to.Width:F1}).");
        Assert.Same(paneBefore, host.FindBySlot("arc-glass-segmented-pane"));

        // Advance to settle (2s)
        for (int i = 0; i < 120; i++)
        {
            host.AdvanceClock(16);
        }

        Assert.Same(paneBefore, host.FindBySlot("arc-glass-segmented-pane"));
        Assert.InRange(Math.Abs(control.CurrentLensRect.Left - to.Left), 0f, 0.5f);
        Assert.InRange(Math.Abs(control.CurrentLensRect.Right - to.Right), 0f, 0.5f);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void GlassSegmented_DraggingSelectedLens_SwellsAndScrubsWithZeroDomRebuilds()
    {
        using var host = new SpecialTestHost(width: 640f, height: 260f);
        int selectedIdx = -1;
        var control = new GlassSegmented
        {
            Segments = s_timeSegments,
            OnSelect = (i, _) => selectedIdx = i,
        };
        host.Mount(new Div
        {
            Class = "flex h-full w-full items-center justify-center",
            Children = [control],
        });
        using (var _ = host.RenderBitmap(Color.White)) { }

        var track = host.FindBySlot("arc-glass-segmented")!;
        var paneBefore = host.FindBySlot("arc-glass-segmented-pane") as DrawingSurfaceElement;
        var segs = host.FindAllBySlot("arc-glass-segmented-segment");
        var trackRect = track.GetBoundingClientRect();

        var start = segs[0].GetBoundingClientRect().Center;
        var end = segs[3].GetBoundingClientRect().Center;
        var middle = new Point((start.X + end.X) * 0.5f, start.Y);

        // Press on selected segment 0 -> lens swells
        host.PointerDown(start);
        for (int i = 0; i < 8; i++)
        {
            host.AdvanceClock(16);
        }
        Assert.True(control.CurrentLensLift > 0.3, $"Expected lens swell lift > 0.3 while pressed, got {control.CurrentLensLift:F3}.");

        // Drag to middle -> lens tracks pointer smoothly while ActiveSelectedIndex stays 0 and DOM does not rebuild
        host.PointerMove(middle);
        for (int i = 0; i < 20; i++)
        {
            host.AdvanceClock(16);
        }
        Assert.True(control.IsDragging);
        Assert.Equal("true", track.GetAttribute("data-dragging"));
        Assert.Equal(0, control.ActiveSelectedIndex);
        Assert.Equal(-1, selectedIdx);
        Assert.Same(paneBefore, host.FindBySlot("arc-glass-segmented-pane"));

        float expectedMiddleLocalX = middle.X - trackRect.Left;
        Assert.InRange(Math.Abs(control.CurrentLensRect.Center.X - expectedMiddleLocalX), 0f, 3.0f);
        Assert.True(control.UnderLensIndex is 1 or 2, $"Expected middle drag to highlight segment 1 or 2, got {control.UnderLensIndex}.");

        // Drag to segment 3 and release -> selects segment 3
        host.PointerMove(end);
        for (int i = 0; i < 20; i++)
        {
            host.AdvanceClock(16);
        }
        host.PointerUp(end);
        for (int i = 0; i < 60; i++)
        {
            host.AdvanceClock(16);
        }

        Assert.False(control.IsDragging);
        Assert.Equal(3, control.ActiveSelectedIndex);
        Assert.Equal(3, selectedIdx);
        Assert.True(control.CurrentLensLift < 0.02, $"Expected swell lift to settle to 0, got {control.CurrentLensLift:F3}.");
        Assert.Same(paneBefore, host.FindBySlot("arc-glass-segmented-pane"));
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void GlassSegmented_PressOffSelectionSlidingAway_SelectsNothing()
    {
        using var host = new SpecialTestHost(width: 640f, height: 260f);
        int selectCalls = 0;
        var control = new GlassSegmented
        {
            Segments = s_timeSegments,
            OnSelect = (_, _) => selectCalls++,
        };
        host.Mount(new Div
        {
            Class = "flex h-full w-full items-center justify-center",
            Children = [control],
        });
        using (var _ = host.RenderBitmap(Color.White)) { }

        var segs = host.FindAllBySlot("arc-glass-segmented-segment");
        var start = segs[2].GetBoundingClientRect().Center;
        var away = segs[3].GetBoundingClientRect().Center;

        host.PointerDown(start);
        host.PointerMove(away);
        host.PointerUp(away);

        Assert.Equal(0, control.ActiveSelectedIndex);
        Assert.Equal(0, selectCalls);
        Assert.False(control.IsDragging);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void GlassSegmented_KeyboardNavigation_WrapsSkipsDisabledAndMovesFocus()
    {
        using var host = new SpecialTestHost(width: 640f, height: 260f);
        var control = new GlassSegmented { Segments = s_iconSegments };
        host.Mount(new Div
        {
            Class = "flex h-full w-full items-center justify-center",
            Children = [control],
        });

        var segs = host.FindAllBySlot("arc-glass-segmented-segment");
        Assert.Equal(0, control.ActiveSelectedIndex);

        // ArrowRight: 0 -> 1
        host.KeyDown(segs[0], PhysicalKey.ArrowRight);
        Assert.Equal(1, control.ActiveSelectedIndex);
        Assert.Same(segs[1], host.Focused);

        // ArrowRight: 1 -> skips disabled 2 -> lands on 3
        host.KeyDown(segs[1], PhysicalKey.ArrowRight);
        Assert.Equal(3, control.ActiveSelectedIndex);
        Assert.Same(segs[3], host.Focused);

        // ArrowRight wraps: 3 -> 0
        host.KeyDown(segs[3], PhysicalKey.ArrowRight);
        Assert.Equal(0, control.ActiveSelectedIndex);
        Assert.Same(segs[0], host.Focused);

        // ArrowLeft wraps: 0 -> 3
        host.KeyDown(segs[0], PhysicalKey.ArrowLeft);
        Assert.Equal(3, control.ActiveSelectedIndex);

        // Home -> 0, End -> 3
        host.KeyDown(segs[3], PhysicalKey.Home);
        Assert.Equal(0, control.ActiveSelectedIndex);
        host.KeyDown(segs[0], PhysicalKey.End);
        Assert.Equal(3, control.ActiveSelectedIndex);

        // Only selected segment 3 has TabIndex 0
        segs = host.FindAllBySlot("arc-glass-segmented-segment");
        Assert.Equal("-1", segs[0].GetAttribute("tabindex"));
        Assert.Equal("-1", segs[1].GetAttribute("tabindex"));
        Assert.Equal("-1", segs[2].GetAttribute("tabindex"));
        Assert.Equal("0", segs[3].GetAttribute("tabindex"));
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void GlassSegmented_ReducedMotion_FadesWithoutGliding_AndOffMotionJumps()
    {
        // Reduced motion: fades out, jumps to target, fades back in
        using (var host = new SpecialTestHost(width: 640f, height: 260f))
        {
            ArcThemeManager.Apply(ArcThemeState.Default with { MotionLevel = ArcMotionLevel.Reduced });
            var control = new GlassSegmented { Segments = s_timeSegments };
            host.Mount(new Div
            {
                Class = "flex h-full w-full items-center justify-center",
                Children = [control],
            });
            using (var _ = host.RenderBitmap(Color.White)) { }

            var track = host.FindBySlot("arc-glass-segmented")!;
            var segs = host.FindAllBySlot("arc-glass-segmented-segment");
            var trackRect = track.GetBoundingClientRect();
            var toGlobal = segs[2].GetBoundingClientRect();
            var to = new Rect(toGlobal.Left - trackRect.Left, toGlobal.Top - trackRect.Top, toGlobal.Width, toGlobal.Height);

            host.Click(segs[2]);
            host.AdvanceClock(32);
            Assert.True(control.CurrentLensOpacity < 0.95, $"Expected reduced-motion opacity to fade down, got {control.CurrentLensOpacity:F3}.");

            for (int i = 0; i < 20; i++)
            {
                host.AdvanceClock(16);
            }
            Assert.InRange(Math.Abs(control.CurrentLensRect.Left - to.Left), 0f, 0.5f);
            Assert.InRange(Math.Abs(control.CurrentLensRect.Right - to.Right), 0f, 0.5f);
            Assert.InRange(control.CurrentLensOpacity, 0.999, 1.001);
            Assert.Empty(host.Diagnostics);
        }

        // Off motion: jumps immediately
        using (var host = new SpecialTestHost(width: 640f, height: 260f))
        {
            ArcThemeManager.Apply(ArcThemeState.Default with { MotionLevel = ArcMotionLevel.Off });
            var control = new GlassSegmented { Items = s_speedItems };
            host.Mount(new Div
            {
                Class = "flex h-full w-full items-center justify-center",
                Children = [control],
            });
            using (var _ = host.RenderBitmap(Color.White)) { }

            var track = host.FindBySlot("arc-glass-segmented")!;
            var segs = host.FindAllBySlot("arc-glass-segmented-segment");
            Assert.Equal(4, segs.Count);
            Assert.Equal("1×", segs[1].TextContent);

            var trackRect = track.GetBoundingClientRect();
            var toGlobal = segs[3].GetBoundingClientRect();
            var to = new Rect(toGlobal.Left - trackRect.Left, toGlobal.Top - trackRect.Top, toGlobal.Width, toGlobal.Height);

            host.Click(segs[3]);
            Assert.InRange(Math.Abs(control.CurrentLensRect.Left - to.Left), 0f, 0.5f);
            Assert.InRange(Math.Abs(control.CurrentLensRect.Right - to.Right), 0f, 0.5f);
            Assert.InRange(control.CurrentLensOpacity, 0.999, 1.001);
            Assert.Empty(host.Diagnostics);
        }
    }

    [Fact]
    public void GlassSegmented_FrostedBlursBackdrop_NoBackdropKeepsStripesSharp_ReduceTransparencyIsOpaque()
    {
        double frostedDelta = MeasureStripeEdgeSharpness(noBackdrop: false, reduceTransparency: false);
        double noBackdropDelta = MeasureStripeEdgeSharpness(noBackdrop: true, reduceTransparency: false);
        double solidDelta = MeasureStripeEdgeSharpness(noBackdrop: false, reduceTransparency: true);

        Assert.True(noBackdropDelta > frostedDelta * 1.4,
            $"Expected NoBackdrop edge delta ({noBackdropDelta:F2}) to be substantially sharper than Frosted ({frostedDelta:F2}).");
        Assert.True(solidDelta < 2.0,
            $"Expected ReduceTransparency opaque track to hide stripes completely, got delta={solidDelta:F2}.");
    }

    [Fact]
    public void GlassSegmented_RenderVisualVerificationScreenshots()
    {
        Directory.CreateDirectory(ShotDir);

        // 1. Default Light state: all 3 official ArcGallery scenes (Preview, Icons, Bound)
        RenderVisualShot(
            Path.Combine(ShotDir, "GlassSegmented_default.png"),
            width: 760f,
            height: 670f,
            appearance: ArcAppearance.Light,
            rootNode: new Div
            {
                Class = "flex w-full flex-col gap-4 bg-background p-4",
                Children =
                [
                    BuildPreviewScene(defaultIndex: 1),
                    BuildIconsScene(),
                    BuildBoundScene(selectedIndex: 1),
                ],
            });

        // 2. Interactive state:
        //    - Top: Preview mid-drag scrubbing between Week and Month with swelled lens + pointer sheen
        //    - Middle: Preview mid-flight dual-spring stretched lens gliding from Day -> Year
        //    - Bottom: Optical mode comparison (Frosted vs NoBackdrop vs ReduceTransparency over crisp stripes)
        RenderVisualShot(
            Path.Combine(ShotDir, "GlassSegmented_interactive.png"),
            width: 760f,
            height: 760f,
            appearance: ArcAppearance.Light,
            rootNode: new Div
            {
                Class = "flex w-full flex-col gap-4 bg-background p-4",
                Children =
                [
                    BuildPreviewScene(defaultIndex: 1),
                    BuildPreviewScene(defaultIndex: 0),
                    BuildModesScene(),
                ],
            },
            interact: (root, clock, runFrame) =>
            {
                var tracks = FindAllBySlot(root.RootElement, "arc-glass-segmented");

                // Track 0: press selected segment 1 ("Week") and drag halfway toward segment 2 ("Month") -> swelled scrubbed lens + sheen
                var segs0 = FindAllBySlot(tracks[0], "arc-glass-segmented-segment");
                var pStart = segs0[1].GetBoundingClientRect().Center;
                var pNext = segs0[2].GetBoundingClientRect().Center;
                var pMid = new Point((pStart.X + pNext.X) * 0.52f, pStart.Y);
                root.Input.DispatchPointer(new RawPointerEvent(RawPointerEventType.Move, PointerType.Mouse, 1, pStart, PointerButtons.None, PointerButtons.None, KeyModifiers.None, TimeSpan.FromMilliseconds(16)));
                root.Input.DispatchPointer(new RawPointerEvent(RawPointerEventType.Down, PointerType.Mouse, 1, pStart, PointerButtons.Left, PointerButtons.Left, KeyModifiers.None, TimeSpan.FromMilliseconds(32)));
                runFrame();
                for (int i = 0; i < 6; i++)
                {
                    clock.Advance(TimeSpan.FromMilliseconds(16));
                    runFrame();
                }
                root.Input.DispatchPointer(new RawPointerEvent(RawPointerEventType.Move, PointerType.Mouse, 1, pMid, PointerButtons.None, PointerButtons.Left, KeyModifiers.None, TimeSpan.FromMilliseconds(140)));
                runFrame();
                for (int i = 0; i < 12; i++)
                {
                    clock.Advance(TimeSpan.FromMilliseconds(16));
                    runFrame();
                }

                // Track 1: click segment 3 ("Year") from segment 0 ("Day") and capture ~80ms mid-flight stretched lens!
                var segs1 = FindAllBySlot(tracks[1], "arc-glass-segmented-segment");
                var pTarget = segs1[3].GetBoundingClientRect().Center;
                root.Input.DispatchPointer(new RawPointerEvent(RawPointerEventType.Move, PointerType.Mouse, 2, pTarget, PointerButtons.None, PointerButtons.None, KeyModifiers.None, TimeSpan.FromMilliseconds(340)));
                root.Input.DispatchPointer(new RawPointerEvent(RawPointerEventType.Down, PointerType.Mouse, 2, pTarget, PointerButtons.Left, PointerButtons.Left, KeyModifiers.None, TimeSpan.FromMilliseconds(356)));
                root.Input.DispatchPointer(new RawPointerEvent(RawPointerEventType.Up, PointerType.Mouse, 2, pTarget, PointerButtons.Left, PointerButtons.None, KeyModifiers.None, TimeSpan.FromMilliseconds(372)));
                runFrame();
                for (int i = 0; i < 5; i++)
                {
                    clock.Advance(TimeSpan.FromMilliseconds(16));
                    runFrame();
                }
            });

        // 3. Dark theme state: Preview (with pointer sheen) + Icons + Bound
        RenderVisualShot(
            Path.Combine(ShotDir, "GlassSegmented_dark.png"),
            width: 760f,
            height: 670f,
            appearance: ArcAppearance.Dark,
            rootNode: new Div
            {
                Class = "flex w-full flex-col gap-4 bg-background p-4",
                Children =
                [
                    BuildPreviewScene(defaultIndex: 1),
                    BuildIconsScene(),
                    BuildBoundScene(selectedIndex: 2),
                ],
            },
            interact: (root, clock, runFrame) =>
            {
                var tracks = FindAllBySlot(root.RootElement, "arc-glass-segmented");
                var rect0 = tracks[0].GetBoundingClientRect();
                var pt = new Point(rect0.Left + rect0.Width * 0.34f, rect0.Top + rect0.Height * 0.45f);
                root.Input.DispatchPointer(new RawPointerEvent(RawPointerEventType.Move, PointerType.Mouse, 1, pt, PointerButtons.None, PointerButtons.None, KeyModifiers.None, TimeSpan.FromMilliseconds(16)));
                runFrame();
                for (int i = 0; i < 18; i++)
                {
                    clock.Advance(TimeSpan.FromMilliseconds(16));
                    runFrame();
                }
            });

        Assert.True(File.Exists(Path.Combine(ShotDir, "GlassSegmented_default.png")));
        Assert.True(File.Exists(Path.Combine(ShotDir, "GlassSegmented_interactive.png")));
        Assert.True(File.Exists(Path.Combine(ShotDir, "GlassSegmented_dark.png")));
    }

    private static double MeasureStripeEdgeSharpness(bool noBackdrop, bool reduceTransparency)
    {
        using var host = new SpecialTestHost(width: 520f, height: 180f, scale: 1f);
        host.Mount(new Div
        {
            Class = "relative flex w-full items-center justify-center overflow-hidden",
            Style = "height: 180px; background: #FFFFFF;",
            Children =
            [
                // Hard high-contrast horizontal split right through the center of the segmented track
                new Div { Style = "position: absolute; left: 0; right: 0; top: 0; height: 90px; background: #102A70;" },
                new Div { Style = "position: absolute; left: 0; right: 0; top: 90px; height: 90px; background: #F5D46A;" },
                new Div
                {
                    Class = "relative z-10 flex items-center justify-center",
                    Children =
                    [
                        new GlassSegmented
                        {
                            NoBackdrop = noBackdrop,
                            ReduceTransparency = reduceTransparency,
                            Segments =
                            [
                                new GlassSegment { Value = "a", Label = "          " },
                                new GlassSegment { Value = "b", Label = "          " },
                            ],
                        },
                    ],
                },
            ],
        });

        using var bmp = host.RenderBitmap(Color.White);
        var segs = host.FindAllBySlot("arc-glass-segmented-segment");
        // Sample inside unselected segment 1 (away from text glyphs) across the y=90 stripe seam
        int sampleX = (int)MathF.Round(segs[1].GetBoundingClientRect().Center.X);
        double maxRowDelta = 0.0;
        for (int y = 82; y < 98; y++)
        {
            var r0 = ReadPixelRgb(bmp, sampleX, y);
            var r1 = ReadPixelRgb(bmp, sampleX, y + 1);
            double d = Math.Abs(r0.R - r1.R) + Math.Abs(r0.G - r1.G) + Math.Abs(r0.B - r1.B);
            if (d > maxRowDelta) maxRowDelta = d;
        }
        return maxRowDelta;
    }

    private static (int R, int G, int B) ReadPixelRgb(Bitmap bmp, int x, int y)
    {
        var row = bmp.GetRow(y);
        int off = x * 4;
        return bmp.Format == PixelFormat.Bgra8888
            ? (row[off + 2], row[off + 1], row[off])
            : (row[off], row[off + 1], row[off + 2]);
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
            // Render once before interaction so DrawingSurface initializes Frame-1 lens bounds
            var px = PixelSize.FromSize(pipeline.Viewport, scale);
            using (var warmup = (BitmapRenderTarget)backend.CreateOffscreenTarget(px, scale))
            {
                warmup.Render(pipeline.Frame, new RenderOptions(ArcThemeManager.PeekTokens().Background));
            }

            interact?.Invoke(root, clock, RunFrames);
            RunFrames();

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

    private static Node BuildPreviewScene(int defaultIndex)
    {
        return new Div
        {
            Class = "relative flex w-full items-center justify-center overflow-hidden",
            Style = "height: 240px; border-radius: 14px; background: linear-gradient(90deg, #203A43 0%, #2C5364 100%);",
            Children =
            [
                new Div { Class = "pointer-events-none absolute", Style = "left: 70px; top: 70px; width: 150px; height: 150px; border-radius: 9999px; background: #FFB547;" },
                new Div { Class = "pointer-events-none absolute", Style = "left: 280px; top: 20px; width: 120px; height: 120px; border-radius: 9999px; background: #FF6F61;" },
                new Div { Class = "pointer-events-none absolute", Style = "left: 430px; top: 110px; width: 170px; height: 170px; border-radius: 9999px; background: #7FD1AE;" },
                new Div
                {
                    Class = "relative z-10 flex items-center justify-center",
                    Children = [new GlassSegmented { DefaultSelectedIndex = defaultIndex, Segments = s_timeSegments }],
                },
            ],
        };
    }

    private static Node BuildIconsScene()
    {
        return new Div
        {
            Class = "relative flex w-full items-center justify-center overflow-hidden",
            Style = "height: 180px; border-radius: 14px; background: #EDE6DA;",
            Children =
            [
                new Div { Class = "pointer-events-none absolute", Style = "left: 40px; top: 30px; width: 200px; height: 120px; border-radius: 20px; background: #D97B57;" },
                new Div { Class = "pointer-events-none absolute", Style = "left: 300px; top: 60px; width: 260px; height: 90px; border-radius: 20px; background: #5B7FA6;" },
                new Div
                {
                    Class = "relative z-10 flex items-center justify-center",
                    Children = [new GlassSegmented { Segments = s_iconSegments }],
                },
            ],
        };
    }

    private static Node BuildBoundScene(int selectedIndex)
    {
        string label = s_speedItems[Math.Clamp(selectedIndex, 0, s_speedItems.Count - 1)];
        return new Div
        {
            Class = "flex w-full flex-col",
            Style = "gap: 12px;",
            Children =
            [
                new Div
                {
                    Class = "relative flex w-full items-center justify-center overflow-hidden",
                    Style = "height: 150px; border-radius: 14px; background: linear-gradient(135deg, #C9D6FF 0%, #E2E2E2 100%);",
                    Children =
                    [
                        new Div { Class = "pointer-events-none absolute", Style = "left: 140px; top: 10px; width: 130px; height: 130px; border-radius: 9999px; background: #7A6FF0;" },
                        new Div { Class = "pointer-events-none absolute", Style = "left: 360px; top: 40px; width: 110px; height: 110px; border-radius: 9999px; background: #F07AA8;" },
                        new Div
                        {
                            Class = "relative z-10 flex items-center justify-center",
                            Children = [new GlassSegmented { Items = s_speedItems, DefaultSelectedIndex = selectedIndex }],
                        },
                    ],
                },
                new Div
                {
                    Class = "flex justify-center",
                    Children = [new UIText($"Playback speed: {label}") { Class = "text-sm text-foreground", Style = "opacity: 0.7;" }],
                },
            ],
        };
    }

    private static Node BuildModesScene()
    {
        IReadOnlyList<GlassSegment> segs =
        [
            new GlassSegment { Value = "grid", Label = "Grid" },
            new GlassSegment { Value = "list", Label = "List" },
            new GlassSegment { Value = "board", Label = "Board" },
        ];
        return new Div
        {
            Class = "relative flex w-full items-center justify-center overflow-hidden bg-surface-muted",
            Style = "height: 210px; border-radius: 14px;",
            Children =
            [
                new Div
                {
                    Class = "pointer-events-none absolute inset-x-0 flex flex-col justify-center",
                    Style = "top: 0; bottom: 0; gap: 14px;",
                    Children =
                    [
                        new Div { Style = "height: 18px; width: 100%; background: #4C7DD9;" },
                        new Div { Style = "height: 18px; width: 100%; background: #E3A63B;" },
                        new Div { Style = "height: 18px; width: 100%; background: #47A57A;" },
                        new Div { Style = "height: 18px; width: 100%; background: #C8506B;" },
                    ],
                },
                new Div
                {
                    Class = "relative z-10 flex flex-wrap items-center justify-center",
                    Style = "gap: 18px;",
                    Children =
                    [
                        BuildLabeledMode("Frosted", new GlassSegmented { DefaultSelectedIndex = 0, Segments = segs }),
                        BuildLabeledMode("NoBackdrop", new GlassSegmented { DefaultSelectedIndex = 1, NoBackdrop = true, Segments = segs }),
                        BuildLabeledMode("ReduceTransparency", new GlassSegmented { DefaultSelectedIndex = 2, ReduceTransparency = true, Segments = segs }),
                    ],
                },
            ],
        };
    }

    private static Node BuildLabeledMode(string caption, Node control)
    {
        return new Div
        {
            Class = "flex flex-col items-center gap-2",
            Children =
            [
                control,
                new Div
                {
                    Class = "inline-flex items-center rounded-full border border-border-subtle bg-surface px-2.5 py-0.5",
                    Children = [new UIText(caption) { Class = "text-[11px] font-medium text-foreground" }],
                },
            ],
        };
    }
}
