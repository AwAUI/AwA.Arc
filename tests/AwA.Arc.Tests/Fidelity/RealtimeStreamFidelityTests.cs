using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using AwA.Arc.AdvancedCharts;
using AwA.Arc.Fonts;
using AwA.Arc.Gallery;
using AwA.Arc.Gallery.Catalog;
using AwA.Arc.Gallery.Demos.Components;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Imaging;
using AwAUI.Platform;
using AwAUI.Render;
using AwAUI.Text;
using AwAUI.UI;

namespace AwA.Arc.Tests.Fidelity;

/// <summary>
/// 1:1 fidelity verification suite for <see cref="RealtimeStream"/> covering TKCode.Arc's
/// O(1) <see cref="RealtimeStreamBuffer"/>, <see cref="RealtimeStreamMath.AxisFor"/> nice-step headroom,
/// <see cref="RealtimeStreamMath.ChooseTimeStep"/>, <see cref="RealtimeStreamMath.PopScale"/> overshoot,
/// Fritsch-Carlson monotone splines, cached reading-fixed geometry (zero rebuilds per scrolling frame),
/// hover/touch/keyboard crosshair scrubbing &amp; hold/glide resume, Reduced/Off motion compliance,
/// zero per-frame DOM rebuilds, official Gallery registration, and 2x Retina real-font visual PNG snapshots.
/// </summary>
[Collection("ArcTheme")]
public sealed partial class RealtimeStreamFidelityTests
{
    private const string ShotDir = "/Users/token/.gemini/antigravity-cli/brain/6839cff4-3554-4b62-9bb5-3c4e5700bf78/scratch/shots";
    private static readonly DateTimeOffset s_anchor = new(2026, 11, 8, 14, 30, 0, TimeSpan.Zero);

    static RealtimeStreamFidelityTests()
    {
        new ArcGalleryApp().Initialize();
    }

    [Fact]
    public void Buffer_AxisFor_TimeStep_PopScale_AndFormatting_MatchTkCodeArc1To1()
    {
        // 1. RealtimeStreamBuffer: O(1) append, rejects non-finite & out-of-order, binary search & drop
        var buf = new RealtimeStreamBuffer();
        Assert.False(buf.Add(100, double.NaN, null));
        Assert.False(buf.Add(100, double.PositiveInfinity, null));
        Assert.True(buf.Add(100, 10.0, null));
        Assert.False(buf.Add(99, 12.0, null)); // older than LastTicks rejected
        Assert.True(buf.Add(200, 20.0, "Spike"));
        Assert.True(buf.Add(300, 15.0, null));
        Assert.Equal(3, buf.Count);
        Assert.Equal(0, buf.LowerBound(50));
        Assert.Equal(1, buf.LowerBound(200));
        Assert.Equal(2, buf.UpperBound(200));
        Assert.Equal("Spike", buf.TagAt(1));

        buf.DropFirst(1);
        Assert.Equal(2, buf.Count);
        Assert.Equal(1, buf.Dropped);
        Assert.Equal(200, buf.FirstTicks);
        Assert.Equal("Spike", buf.TagAt(0));

        // Grow beyond initial 256 capacity and compact
        for (int i = 0; i < 320; i++)
        {
            Assert.True(buf.Add(400 + i * 10, i, null));
        }
        Assert.Equal(322, buf.Count);
        buf.DropFirst(250);
        Assert.Equal(72, buf.Count);
        Assert.Equal(251, buf.Dropped);

        // 2. AxisFor: fixed ends, non-negative clamp, nice headroom
        Assert.Equal((0.0, 500.0), RealtimeStreamMath.AxisFor(120, 440, 0, 500));
        var (loPos, hiPos) = RealtimeStreamMath.AxisFor(2, 18, null, null);
        Assert.Equal(0.0, loPos);
        Assert.True(hiPos >= 20.0);

        var (loNeg, hiNeg) = RealtimeStreamMath.AxisFor(-15, 15, null, null);
        Assert.True(loNeg < -15);
        Assert.True(hiNeg > 15);

        // 3. ChooseTimeStep picks shortest round step with enough breathing room
        Assert.Equal(5.0, RealtimeStreamMath.ChooseTimeStep(30.0, 520.0, 52.0, 28.0));
        Assert.Equal(10.0, RealtimeStreamMath.ChooseTimeStep(30.0, 260.0, 52.0, 28.0));

        // 4. PopScale: starts at 0, overshoots > 1 mid-flight, settles cleanly at 1
        Assert.Equal(0.0, RealtimeStreamMath.PopScale(0.0), 6);
        Assert.True(RealtimeStreamMath.PopScale(0.55) > 1.04, "PopScale must overshoot > 1.0 mid-flight");
        Assert.Equal(1.0, RealtimeStreamMath.PopScale(1.0), 6);

        // 5. Grouped formatting uses en-US commas & true Unicode minus
        Assert.Equal("1,240.5", RealtimeStreamMath.Grouped(1240.5));
        Assert.Equal("−42.5", RealtimeStreamMath.Grouped(-42.5));

        // 6. Fritsch-Carlson monotone tangents produce zero slope on flat plateau (no overshoot!)
        float[] xs = [0f, 10f, 20f, 30f, 40f];
        float[] ys = [10f, 50f, 50f, 50f, 20f];
        float[] ms = new float[5];
        RealtimeStreamMath.ComputeMonotoneTangents(xs, ys, ms);
        Assert.Equal(0f, ms[1], 5);
        Assert.Equal(0f, ms[2], 5);
        Assert.Equal(0f, ms[3], 5);
    }

    [Fact]
    public void Scrolling_GeometryCaching_HoverScrub_Keyboard_AndZeroPerFrameDomRebuilds()
    {
        using var host = new ArcTestHost(width: 720f, height: 340f);
        var points = new ObservableCollection<RealtimeStreamPoint>();
        for (int i = 0; i < 30; i++)
        {
            double v = 130.0 + 20.0 * Math.Sin(i * 0.25);
            string? anom = i == 20 ? "Cache flush" : null;
            if (anom is not null) v += 110.0;
            points.Add(new RealtimeStreamPoint(s_anchor.AddSeconds(i), Math.Round(v), anom));
        }

        var holdEvents = new List<(bool Paused, RealtimeStreamHoldReason Reason)>();
        var spoken = new List<string>();
        var stream = new RealtimeStream
        {
            Label = "Larkspur checkout API, p95 latency",
            Unit = " ms",
            WindowDuration = TimeSpan.FromSeconds(30),
            Interval = TimeSpan.FromSeconds(1),
            Points = points,
            SpokenSink = s => spoken.Add(s),
        };
        stream.PausedChanged += (_, e) => holdEvents.Add((e.IsPaused, e.Reason));

        host.Mount(stream);

        var plot = host.FindBySlot("arc-realtime-plot");
        var toggle = host.FindBySlot("arc-realtime-toggle");
        Assert.NotNull(plot);
        Assert.NotNull(toggle);
        Assert.Equal("true", toggle.GetAttribute("data-running"));

        int buildsAfterMount = stream.BuildCount;

        // Append a new live reading -> view scrolls smoothly over subsequent frames with ZERO DOM rebuilds!
        points.Add(new RealtimeStreamPoint(s_anchor.AddSeconds(30), 152, null));
        long headBefore = stream.HeadTicks;
        for (int i = 0; i < 20; i++)
        {
            host.AdvanceClock(16);
        }
        Assert.True(stream.HeadTicks > headBefore, "HeadTicks should scroll forward smoothly as time advances");
        Assert.Equal(buildsAfterMount, stream.BuildCount);

        // Render once so geometry settles, then advance several scroll frames: GeometryBuilds must NOT increase!
        using (var _ = host.RenderBitmap()) { }
        int geoBuildsBeforeScroll = stream.GeometryBuilds;
        for (int i = 0; i < 12; i++)
        {
            host.AdvanceClock(16);
            using var _ = host.RenderBitmap();
        }
        Assert.Equal(geoBuildsBeforeScroll, stream.GeometryBuilds);
        Assert.Equal(buildsAfterMount, stream.BuildCount);

        // Hover over the plot -> freezes view (Pointer hold), picks nearest visible reading, shows tooltip with ZERO DOM rebuilds!
        var box = plot.GetBoundingClientRect();
        long headAtHoverStart = stream.HeadTicks;
        host.MoveTo(new Point(box.X + box.Width * 0.65f, box.Y + box.Height * 0.5f));
        for (int i = 0; i < 20; i++) host.AdvanceClock(16);

        Assert.True(stream.IsHeld);
        Assert.Contains(holdEvents, h => h.Paused && h.Reason == RealtimeStreamHoldReason.Pointer);
        Assert.True(stream.CursorIndex >= 0);
        Assert.True(stream.TooltipOpacity > 0.9, $"Expected tooltip visible > 0.9, got {stream.TooltipOpacity:F3}");

        // Scrub across plot while held -> head stays frozen and ZERO DOM rebuilds occur!
        host.MoveTo(new Point(box.X + box.Width * 0.35f, box.Y + box.Height * 0.5f));
        for (int i = 0; i < 10; i++) host.AdvanceClock(16);
        Assert.Equal(headAtHoverStart, stream.HeadTicks);
        Assert.Equal(buildsAfterMount, stream.BuildCount);

        // Leave plot -> releases pointer hold, glides back toward live edge
        host.MoveTo(new Point(box.X - 20f, box.Y - 20f));
        for (int i = 0; i < 20; i++) host.AdvanceClock(16);
        Assert.False(stream.IsHeld);
        Assert.Contains(holdEvents, h => !h.Paused && h.Reason == RealtimeStreamHoldReason.Pointer);

        // Keyboard scrubbing: Home -> End -> ArrowLeft -> Escape
        host.KeyDown(plot, PhysicalKey.Home, "Home");
        Assert.True(stream.IsHeld);
        Assert.Equal(stream.VisibleRange.First, stream.CursorIndex);
        Assert.NotEmpty(spoken);

        host.KeyDown(plot, PhysicalKey.End, "End");
        Assert.Equal(stream.VisibleRange.Last, stream.CursorIndex);

        int beforeLeft = stream.CursorIndex;
        host.KeyDown(plot, PhysicalKey.ArrowLeft, "ArrowLeft");
        Assert.Equal(beforeLeft - 1, stream.CursorIndex);

        host.KeyDown(plot, PhysicalKey.Escape, "Escape");
        Assert.False(stream.IsHeld);
        Assert.Equal(-1, stream.CursorIndex);

        // Explicit toggle button click -> toggles data-running to "false"
        host.Click(toggle);
        Assert.True(stream.IsHeld);
        Assert.Equal("false", toggle.GetAttribute("data-running"));
        Assert.Contains(holdEvents, h => h.Paused && h.Reason == RealtimeStreamHoldReason.Request);
    }

    [Fact]
    public void EmptyState_AndReducedOffMotion_Behave1To1WithTkCodeArc()
    {
        // 1. Empty state when UseBuiltInFeed = false
        using (var host = new ArcTestHost(width: 680f, height: 300f))
        {
            var stream = new RealtimeStream
            {
                Label = "Ingest queue",
                Unit = " msg/s",
                UseBuiltInFeed = false,
                EmptyLabel = "Waiting for data",
            };
            host.Mount(stream);
            Assert.True(stream.IsEmpty);
            Assert.Contains("Waiting for data", stream.Summary, StringComparison.Ordinal);

            // Imperative Append transitions cleanly out of empty state
            stream.Append(s_anchor, 84.0, "Warmup");
            Assert.False(stream.IsEmpty);
            Assert.Equal(1, stream.PointCount);
            Assert.Equal(1, stream.MarkerCount);
        }

        // 2. Reduced & Off motion: snaps head, axis, and markers immediately without running scroll loop
        foreach (var level in new[] { ArcMotionLevel.Reduced, ArcMotionLevel.Off })
        {
            using var host = new ArcTestHost(width: 680f, height: 300f);
            ArcThemeManager.Apply(ArcThemeState.Default with { MotionLevel = level });
            try
            {
                var stream = new RealtimeStream
                {
                    Label = "Reduced motion feed",
                    Unit = " ms",
                    UseBuiltInFeed = false,
                };
                host.Mount(stream);
                stream.Append(s_anchor, 100.0);
                stream.Append(s_anchor.AddSeconds(1), 240.0, "Spike");

                Assert.Equal(stream.LastTicks, stream.HeadTicks);
                Assert.Equal(stream.TargetHigh, stream.AxisHigh, 6);
                Assert.Equal(1.0, stream.MarkerProgressAt(0), 6);
                Assert.False(stream.IsLoopRunning);
            }
            finally
            {
                ArcThemeManager.Apply(ArcThemeState.Default);
            }
        }
    }

    [Fact]
    public void GalleryDemoRegistration_AndAllOfficialDemos_MountAndInteractCleanly()
    {
        var entry = GalleryCatalog.AllComponents.Single(e => e.Slug == "realtime-stream");
        var spec = ComponentDemoRegistry.Get(entry);
        Assert.True(spec.Examples.Count >= 4);
        Assert.Equal("Service latency", spec.Examples[0].Title);
        Assert.NotNull(spec.Examples[0].Playground);
        Assert.True(spec.ApiProps.Count >= 15);

        // Mount ControlledPauseDemo and toggle Switch -> logs "Held (Request)."
        using var host = new ArcTestHost(width: 720f, height: 340f);
        host.Mount(new RealtimeStreamDemo.ControlledPauseDemo { AnchorTime = s_anchor });
        var sw = host.FindBySlot("arc-switch");
        Assert.NotNull(sw);
        host.Click(sw);
        Assert.Contains("Held (Request).", host.Root.RootElement.TextContent, StringComparison.Ordinal);
        Assert.Empty(host.Diagnostics);

        // Mount QueueDepthDemo and verify non-empty visual pixels
        using var qHost = new ArcTestHost(width: 720f, height: 320f);
        qHost.Mount(new RealtimeStreamDemo.QueueDepthDemo { AnchorTime = s_anchor });
        for (int i = 0; i < 6; i++) qHost.AdvanceClock(16);
        using var bmp = qHost.RenderBitmap();
        Assert.True(ArcTestHost.CountNonColorPixels(bmp, Color.White) > 5000);
    }

    private sealed partial class ControlledPauseHarness : Component
    {
        private State<bool>? _paused;

        public bool InitialPaused { get; set; }
        public RealtimeStream? Stream { get; private set; }
        public List<RealtimeStreamPausedChangedEventArgs> Events { get; } = [];

        public void SetPaused(bool next) => (_paused ??= new(InitialPaused)).Value = next;

        protected override Node Build()
        {
            _paused ??= new(InitialPaused);
            var stream = new RealtimeStream
            {
                Label = "Controlled stream",
                IsPaused = _paused.Value,
                IsPauseOnHover = false,
                OnPausedChanged = e => Events.Add(e),
            };
            Stream ??= stream;
            return stream;
        }
    }

    [Fact]
    public void ControlledPause_SyncsInSameFrameWithoutBuildWrites()
    {
        using var host = new ArcTestHost(width: 720f, height: 320f);
        ArcThemeManager.Apply(ArcThemeState.Default with { MotionLevel = ArcMotionLevel.Reduced });
        try
        {
            var harness = new ControlledPauseHarness { InitialPaused = true };
            host.Root.Mount(harness);
            host.Root.RunFrame();

            Assert.NotNull(harness.Stream);
            Assert.True(harness.Stream!.IsHeld);
            Assert.Equal(1, harness.Stream.BuildCount);
            Assert.Equal("true", host.FindBySlot("arc-realtime-toggle")?.GetAttribute("aria-pressed"));
            Assert.False(host.Root.NeedsFrame);
            Assert.Empty(host.Diagnostics);

            harness.SetPaused(false);
            host.Root.RunFrame();

            Assert.False(harness.Stream.IsHeld);
            Assert.Equal(2, harness.Stream.BuildCount);
            Assert.Equal("false", host.FindBySlot("arc-realtime-toggle")?.GetAttribute("aria-pressed"));
            Assert.Single(harness.Events);
            Assert.False(harness.Events[0].IsPaused);
            Assert.False(host.Root.NeedsFrame);
            Assert.Empty(host.Diagnostics);

            harness.SetPaused(true);
            host.Root.RunFrame();

            Assert.True(harness.Stream.IsHeld);
            Assert.Equal(3, harness.Stream.BuildCount);
            Assert.Equal("true", host.FindBySlot("arc-realtime-toggle")?.GetAttribute("aria-pressed"));
            Assert.Equal(2, harness.Events.Count);
            Assert.True(harness.Events[1].IsPaused);
            Assert.False(host.Root.NeedsFrame);
            Assert.Empty(host.Diagnostics);
        }
        finally
        {
            ArcThemeManager.Apply(ArcThemeState.Default);
        }
    }

    [Fact]
    public void VisualSnapshots_RenderDefault_InteractiveCrosshairAndTooltip_AndDarkTheme()
    {
        Directory.CreateDirectory(ShotDir);

        // 1. Default light theme: ServiceLatency + QueueDepth (fixed 0..500 + Backlog threshold)
        ArcThemeManager.Apply(ArcThemeState.Default);
        RenderWithRealFonts(
            width: 760f,
            height: 760f,
            clear: ArcThemeManager.Tokens.Background,
            node: BuildDefaultShowcase(),
            outPath: Path.Combine(ShotDir, "RealtimeStream_default.png"));

        // 2. Interactive state: Multi-series SLA + anomaly spike under active crosshair & floating tooltip!
        ArcThemeManager.Apply(ArcThemeState.Default);
        RenderInteractiveSnapshot(Path.Combine(ShotDir, "RealtimeStream_interactive.png"));

        // 3. Dark theme state: ServiceLatency + MultiSeries SLA in dark mode
        ArcThemeManager.Apply(ArcThemeState.Default with { Appearance = ArcAppearance.Dark });
        try
        {
            RenderWithRealFonts(
                width: 760f,
                height: 760f,
                clear: ArcThemeManager.Tokens.Background,
                node: BuildDarkShowcase(),
                outPath: Path.Combine(ShotDir, "RealtimeStream_dark.png"));
        }
        finally
        {
            ArcThemeManager.Apply(ArcThemeState.Default);
        }

        Assert.True(new FileInfo(Path.Combine(ShotDir, "RealtimeStream_default.png")).Length > 5_000);
        Assert.True(new FileInfo(Path.Combine(ShotDir, "RealtimeStream_interactive.png")).Length > 5_000);
        Assert.True(new FileInfo(Path.Combine(ShotDir, "RealtimeStream_dark.png")).Length > 5_000);
    }

    private static Node BuildDefaultShowcase() => new Div
    {
        Class = "flex w-full flex-col gap-5 bg-background p-6",
        Children =
        [
            new RealtimeStreamDemo.ServiceLatencyDemo { AnchorTime = s_anchor },
            new RealtimeStreamDemo.QueueDepthDemo { AnchorTime = s_anchor },
        ],
    };

    private static Node BuildDarkShowcase() => new Div
    {
        Class = "flex w-full flex-col gap-5 bg-background p-6",
        Children =
        [
            new RealtimeStreamDemo.ServiceLatencyDemo { AnchorTime = s_anchor },
            new RealtimeStreamDemo.MultiSeriesSlaDemo { AnchorTime = s_anchor },
        ],
    };

    private static void RenderInteractiveSnapshot(string outPath)
    {
        var fonts = new FontCollection();
        fonts.UseArcFonts();
        fonts.SetGenericFamily("sans-serif", "Geist");
        var textEngine = new DefaultTextEngine(fonts);

        ArcControls.Register();
        ArcTheme.Register();
        var pipeline = new RenderPipeline(textEngine) { IncludeAppStyleSheets = true };
        pipeline.SetViewport(new Size(760f, 380f), 2f);
        var clock = new ManualUIClock();
        using var backend = new SoftwareRenderBackend();
        var root = new UIRoot { Pipeline = pipeline, Clock = clock };
        ArcTheme.Attach(root);

        var p95 = new ObservableCollection<RealtimeStreamPoint>();
        var p50 = new ObservableCollection<RealtimeStreamPoint>();
        var rng = new Random(9121);
        double phase = 0;
        for (int i = 0; i < 32; i++)
        {
            var t = s_anchor.AddSeconds(i);
            phase += 0.21;
            double v50 = Math.Round(84.0 + 14.0 * Math.Sin(phase * 0.8) + rng.NextDouble() * 8.0);
            double v95 = Math.Round(v50 + 58.0 + 18.0 * Math.Cos(phase) + rng.NextDouble() * 14.0);
            string? anomaly = i == 19 ? "Cache flush" : (i == 26 ? "Retry burst" : null);
            if (anomaly is not null) v95 += i == 19 ? 105.0 : 88.0;
            p50.Add(new RealtimeStreamPoint(t, v50));
            p95.Add(new RealtimeStreamPoint(t, v95, anomaly));
        }

        var chart = new RealtimeStream
        {
            Label = "Checkout API p95",
            Unit = " ms",
            Threshold = 230,
            ThresholdLabel = "SLA 230 ms",
            ThresholdBandMin = 60,
            ThresholdBandMax = 150,
            WindowDuration = TimeSpan.FromSeconds(30),
            Interval = TimeSpan.FromSeconds(1),
            PlotHeight = 200,
            Points = p95,
            ExtraSeries = [new RealtimeStreamSeries("p50", "p50 median", p50)],
        };

        root.Mount(new Div
        {
            Class = "flex w-full flex-col bg-background p-6",
            Children = [chart],
        });
        RunFrames(root);

        // Advance a bit so initial animations settle cleanly
        for (int i = 0; i < 12; i++)
        {
            clock.Advance(TimeSpan.FromMilliseconds(16));
            RunFrames(root);
        }

        var plot = FindAll(root.RootElement, e => e.GetAttribute("data-slot") == "arc-realtime-plot").Single();
        var box = plot.GetBoundingClientRect();

        // Hover directly over the "Cache flush" anomaly spike (index 19 of 0..30 -> ~63% across the plot)
        float hoverX = box.X + 54f + (box.Width - 62f) * (19f / 30f);
        float hoverY = box.Y + box.Height * 0.45f;
        root.Input.DispatchPointer(new RawPointerEvent(
            RawPointerEventType.Move,
            PointerType.Mouse,
            1,
            new Point(hoverX, hoverY),
            PointerButtons.None,
            PointerButtons.None,
            KeyModifiers.None,
            TimeSpan.FromMilliseconds(16)));

        for (int i = 0; i < 45; i++)
        {
            clock.Advance(TimeSpan.FromMilliseconds(16));
            RunFrames(root);
        }

        Assert.True(chart.IsHeld);
        Assert.True(chart.CursorIndex >= 0);
        Assert.True(chart.TooltipOpacity > 0.95);

        var px = PixelSize.FromSize(pipeline.Viewport, pipeline.Scale);
        using var target = (BitmapRenderTarget)backend.CreateOffscreenTarget(px, pipeline.Scale);
        target.Render(pipeline.Frame, new RenderOptions(ArcThemeManager.Tokens.Background));
        File.WriteAllBytes(outPath, PngCodec.Encode(target.Bitmap));
        root.Unmount();
    }

    private static void RenderWithRealFonts(float width, float height, Color clear, Node node, string outPath)
    {
        var fonts = new FontCollection();
        fonts.UseArcFonts();
        fonts.SetGenericFamily("sans-serif", "Geist");
        var textEngine = new DefaultTextEngine(fonts);

        ArcControls.Register();
        ArcTheme.Register();
        var pipeline = new RenderPipeline(textEngine) { IncludeAppStyleSheets = true };
        pipeline.SetViewport(new Size(width, height), 2f);
        var clock = new ManualUIClock();
        using var backend = new SoftwareRenderBackend();
        var root = new UIRoot { Pipeline = pipeline, Clock = clock };
        ArcTheme.Attach(root);

        root.Mount(node);
        RunFrames(root);
        for (int i = 0; i < 12; i++)
        {
            clock.Advance(TimeSpan.FromMilliseconds(16));
            RunFrames(root);
        }

        var px = PixelSize.FromSize(pipeline.Viewport, pipeline.Scale);
        using var target = (BitmapRenderTarget)backend.CreateOffscreenTarget(px, pipeline.Scale);
        target.Render(pipeline.Frame, new RenderOptions(clear));
        File.WriteAllBytes(outPath, PngCodec.Encode(target.Bitmap));
        root.Unmount();
    }

    private static void RunFrames(UIRoot root)
    {
        for (int i = 0; i < 20; i++)
        {
            root.RunFrame();
            if (!root.NeedsFrame) return;
        }
    }

    private static List<Element> FindAll(Element root, Func<Element, bool> predicate)
    {
        var result = new List<Element>();
        var stack = new Stack<Element>();
        stack.Push(root);
        while (stack.Count > 0)
        {
            var e = stack.Pop();
            if (predicate(e)) result.Add(e);
            for (int i = e.Children.Count - 1; i >= 0; i--) stack.Push(e.Children[i]);
        }
        return result;
    }
}
