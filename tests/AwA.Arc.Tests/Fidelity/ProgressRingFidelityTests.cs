using System;
using System.IO;
using System.Linq;
using AwA.Arc.Fonts;
using AwA.Arc.Gallery;
using AwA.Arc.Gallery.Catalog;
using AwA.Arc.Gallery.Demos.Components;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Imaging;
using AwAUI.Render;
using AwAUI.Text;
using AwAUI.UI;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Tests.Fidelity;

/// <summary>
/// 1:1 fidelity verification suite for <see cref="ProgressRing"/> covering TKCode.Arc tokens &amp; math,
/// <see cref="Motion.ArcSpring.Smooth"/> determinate sweep, 200 ms delayed Success crossfade &amp; Lucide checkmark reveal,
/// variable-sweep indeterminate comet orbit, reduced-motion <c>ArcBusyPulse</c> breathing, zero per-frame DOM rebuilds,
/// Gallery demo registration, and real-font 2x Retina PNG snapshots (default, interactive/mid-animation, dark theme).
/// </summary>
[Collection("ArcTheme")]
public sealed partial class ProgressRingFidelityTests
{
    private const string ShotDir = "/Users/token/.gemini/antigravity-cli/brain/6839cff4-3554-4b62-9bb5-3c4e5700bf78/scratch/shots";

    static ProgressRingFidelityTests()
    {
        new ArcGalleryApp().Initialize();
    }

    [Fact]
    public void MathAndTokens_MatchTkCodeArcProgressRing_1To1()
    {
        // ComputePercentage: clamping, AwayFromZero rounding, NaN and invalid-range safety
        Assert.Equal(0, ProgressRing.ComputePercentage(-10, 0, 100));
        Assert.Equal(100, ProgressRing.ComputePercentage(150, 0, 100));
        Assert.Equal(60, ProgressRing.ComputePercentage(3, 0, 5));
        Assert.Equal(50, ProgressRing.ComputePercentage(0.5, 0, 1));
        Assert.Equal(0, ProgressRing.ComputePercentage(double.NaN, 0, 100));
        Assert.Equal(50, ProgressRing.ComputePercentage(50, 0, 0)); // invalid range -> min + 100

        // Comfortable ProgressRingToken metrics (exact ProgressRingToken.cs values)
        var sm = ProgressRingMath.ResolveMetrics(ControlSize.Small, ArcDensity.Comfortable, null, null);
        var md = ProgressRingMath.ResolveMetrics(ControlSize.Medium, ArcDensity.Comfortable, null, null);
        var lg = ProgressRingMath.ResolveMetrics(ControlSize.Large, ArcDensity.Comfortable, null, null);
        Assert.Equal((20f, 2f, 9f, 10f, 8f), (sm.Diameter, sm.StrokeWidth, sm.ValueFontSize, sm.CheckSize, sm.LabelMarginTop));
        Assert.Equal((40f, 3f, 11f, 16f, 8f), (md.Diameter, md.StrokeWidth, md.ValueFontSize, md.CheckSize, md.LabelMarginTop));
        Assert.Equal((64f, 4f, 14f, 24f, 8f), (lg.Diameter, lg.StrokeWidth, lg.ValueFontSize, lg.CheckSize, lg.LabelMarginTop));

        // Compact ProgressRingToken metrics
        var csm = ProgressRingMath.ResolveMetrics(ControlSize.Small, ArcDensity.Compact, null, null);
        var cmd = ProgressRingMath.ResolveMetrics(ControlSize.Medium, ArcDensity.Compact, null, null);
        var clg = ProgressRingMath.ResolveMetrics(ControlSize.Large, ArcDensity.Compact, null, null);
        Assert.Equal((16f, 2f, 8f, 8f, 6f), (csm.Diameter, csm.StrokeWidth, csm.ValueFontSize, csm.CheckSize, csm.LabelMarginTop));
        Assert.Equal((32f, 2.5f, 10f, 14f, 6f), (cmd.Diameter, cmd.StrokeWidth, cmd.ValueFontSize, cmd.CheckSize, cmd.LabelMarginTop));
        Assert.Equal((52f, 3.5f, 12f, 20f, 6f), (clg.Diameter, clg.StrokeWidth, clg.ValueFontSize, clg.CheckSize, clg.LabelMarginTop));

        // Indeterminate comet equations: TurnSeconds = 1.1, SweepPeriodSeconds = 1.65, range [0.22, 0.72], resting 0.75
        Assert.Equal(0.0, ProgressRingMath.EvaluateIndeterminateAngle(0.0), 6);
        Assert.Equal(180.0, ProgressRingMath.EvaluateIndeterminateAngle(0.55), 6);
        Assert.Equal(ProgressRingMath.MinIndeterminateSweep, ProgressRingMath.EvaluateIndeterminateSweep(0.0, spinning: true), 6);
        Assert.Equal(ProgressRingMath.MaxIndeterminateSweep, ProgressRingMath.EvaluateIndeterminateSweep(0.825, spinning: true), 6);
        Assert.Equal(ProgressRingMath.RestingIndeterminateSweep, ProgressRingMath.EvaluateIndeterminateSweep(0.4, spinning: false), 6);

        // ArcBusyPulse reduced-motion breath: 1 -> 0.45 -> 1 over 1.8 s
        Assert.Equal(1.0, ProgressRingMath.EvaluatePulseOpacity(0.0), 6);
        Assert.Equal(ProgressRingMath.PulseMinOpacity, ProgressRingMath.EvaluatePulseOpacity(0.9), 6);
        Assert.Equal(1.0, ProgressRingMath.EvaluatePulseOpacity(1.8), 6);

        // Cubic-bezier easings stay monotonic on [0, 1]
        Assert.Equal(0.0, ProgressRingMath.EaseStandard(0.0), 6);
        Assert.Equal(1.0, ProgressRingMath.EaseStandard(1.0), 6);
        Assert.True(ProgressRingMath.EaseEnter(0.5) > ProgressRingMath.EaseStandard(0.5));
    }

    [Fact]
    public void DeterminateSpringSweep_200msDelayedCompleteCheck_AndZeroDomRebuilds()
    {
        ArcThemeManager.Apply(ArcThemeState.Default);
        using var host = new ArcTestHost(width: 240f, height: 200f);

        var harness = new ValueDriverHarness { Initial = 20.0 };
        host.Mount(harness);

        var ring = harness.Ring;
        Assert.NotNull(ring);
        Assert.Equal(20, ring.Percentage);
        Assert.Equal(20.0, ring.ShownPercentage, 3);
        Assert.False(ring.IsComplete);
        Assert.Equal(0.0, ring.Doneness, 3);
        Assert.Equal(0.0, ring.CheckOpacity, 3);

        // Drive Value -> 100: triggers ONE Build() for the prop change, then ZERO Build() calls across animation frames
        harness.SetValue(100.0);
        RunFrames(host.Root);
        int buildsAfterPropChange = ring.BuildCount;
        Assert.True(ring.IsComplete);
        Assert.True(ring.IsAnimationLoopRunning, "Spring & completion animation loop should be running.");

        // Advance 112 ms (< 200 ms delay): arc has started springing up, but completion crossfade & check have NOT started yet
        for (int i = 0; i < 7; i++) host.AdvanceClock(16);
        Assert.True(ring.ShownPercentage > 35.0 && ring.ShownPercentage < 98.0, $"Expected mid-spring sweep, got {ring.ShownPercentage:F2}");
        Assert.Equal(0.0, ring.Doneness, 3);
        Assert.Equal(0.0, ring.CheckOpacity, 3);
        Assert.Equal(buildsAfterPropChange, ring.BuildCount);

        // Advance another 192 ms (total ~304 ms, past 200 ms delay): doneness & check fade are actively transitioning
        for (int i = 0; i < 12; i++) host.AdvanceClock(16);
        Assert.True(ring.Doneness > 0.25 && ring.Doneness < 0.99, $"Expected mid-crossfade Doneness, got {ring.Doneness:F3}");
        Assert.True(ring.CheckOpacity > 0.25 && ring.CheckOpacity < 0.99, $"Expected mid-reveal CheckOpacity, got {ring.CheckOpacity:F3}");
        Assert.True(ring.CheckScale > 0.65, $"Expected snappy check scale-in, got {ring.CheckScale:F3}");
        Assert.Equal(buildsAfterPropChange, ring.BuildCount);

        // Advance another 640 ms (total ~944 ms): all springs and tweens settled cleanly, loop stops, ZERO DOM rebuilds!
        for (int i = 0; i < 40; i++) host.AdvanceClock(16);
        Assert.Equal(100.0, ring.ShownPercentage, 2);
        Assert.Equal(1.0, ring.Doneness, 2);
        Assert.Equal(1.0, ring.CheckOpacity, 2);
        Assert.Equal(1.0, ring.CheckScale, 2);
        Assert.False(ring.IsAnimationLoopRunning, "Animation loop should stop once settled.");
        Assert.Equal(buildsAfterPropChange, ring.BuildCount);
    }

    [Fact]
    public void IndeterminateModes_FullComet_ReducedPulse_OffStatic_WithZeroDomRebuilds()
    {
        try
        {
            // 1. Full motion: continuous comet orbit + breathing sweep, ZERO DOM rebuilds
            ArcThemeManager.Apply(ArcThemeState.Default with { MotionLevel = ArcMotionLevel.Full });
            using (var host = new ArcTestHost(width: 180f, height: 180f))
            {
                var ring = new ProgressRing { IsIndeterminate = true, SizePreset = ControlSize.Large, Label = "Loading" };
                host.Mount(ring);
                int initialBuilds = ring.BuildCount;
                Assert.True(ring.IsSpinning);
                Assert.True(ring.IsAnimationLoopRunning);

                double minSweep = double.MaxValue;
                double maxSweep = double.MinValue;
                for (int i = 0; i < 55; i++)
                {
                    host.AdvanceClock(16);
                    minSweep = Math.Min(minSweep, ring.IndeterminateSweep);
                    maxSweep = Math.Max(maxSweep, ring.IndeterminateSweep);
                }

                Assert.True(ring.IndeterminateAngle > 20.0, $"Expected comet rotation, got {ring.IndeterminateAngle:F1}");
                Assert.True(maxSweep - minSweep > 0.35, $"Expected variable comet sweep range, got [{minSweep:F3}, {maxSweep:F3}]");
                Assert.Equal(initialBuilds, ring.BuildCount);
            }

            // 2. Reduced motion: resting 270 deg arc pulsing opacity via ArcBusyPulse (1 -> 0.45 -> 1)
            using (var host = new ArcTestHost(width: 180f, height: 180f, resetTheme: false))
            {
                ArcThemeManager.Apply(ArcThemeState.Default with { MotionLevel = ArcMotionLevel.Reduced });
                var ring = new ProgressRing { IsIndeterminate = true, SizePreset = ControlSize.Medium };
                host.Mount(ring);
                int initialBuilds = ring.BuildCount;
                Assert.True(ring.IsPulsing);
                Assert.False(ring.IsSpinning);
                Assert.Equal(ProgressRingMath.RestingIndeterminateSweep, ring.IndeterminateSweep, 4);

                double lowestOpacity = 1.0;
                for (int i = 0; i < 65; i++)
                {
                    host.AdvanceClock(16);
                    lowestOpacity = Math.Min(lowestOpacity, ring.PulseOpacity);
                }
                Assert.True(lowestOpacity < 0.50, $"Expected reduced-motion opacity dip near 0.45, got {lowestOpacity:F3}");
                Assert.Equal(initialBuilds, ring.BuildCount);
            }

            // 3. Motion Off: static resting arc, no timer loop running
            using (var host = new ArcTestHost(width: 180f, height: 180f, resetTheme: false))
            {
                ArcThemeManager.Apply(ArcThemeState.Default with { MotionLevel = ArcMotionLevel.Off });
                var ring = new ProgressRing { IsIndeterminate = true, SizePreset = ControlSize.Medium };
                host.Mount(ring);
                Assert.False(ring.IsAnimationLoopRunning);
                Assert.Equal(ProgressRingMath.RestingIndeterminateSweep, ring.IndeterminateSweep, 4);
                Assert.Equal(1.0, ring.PulseOpacity, 4);
            }
        }
        finally
        {
            ArcThemeManager.Apply(ArcThemeState.Default);
        }
    }

    [Fact]
    public void Accessibility_GalleryRegistration_AndDeterminateDemoInteraction_WorkEndToEnd()
    {
        ArcThemeManager.Apply(ArcThemeState.Default);
        var entry = GalleryCatalog.AllComponents.Single(e => e.Slug == "progress-ring");
        var spec = ComponentDemoRegistry.Get(entry);
        Assert.True(spec.Examples.Count >= 4);
        Assert.Equal("Overview", spec.Examples[0].Title);
        Assert.Equal("Sizes", spec.Examples[1].Title);
        Assert.Equal("Determinate progress", spec.Examples[2].Title);
        Assert.Equal("Custom content", spec.Examples[3].Title);
        Assert.NotNull(spec.Examples[0].Playground);
        Assert.True(spec.ApiProps.Count >= 12);

        // Verify OverviewDemo accessibility attributes
        using (var host = new ArcTestHost(width: 480f, height: 220f))
        {
            host.Mount(new ProgressRingDemo.OverviewDemo());
            var rings = host.FindAllBySlot("arc-progress-ring");
            Assert.Equal(3, rings.Count);
            Assert.Equal("true", rings[0].GetAttribute("data-indeterminate"));
            Assert.Equal("Loading", rings[0].GetAttribute("aria-valuetext"));
            Assert.Equal("68", rings[1].GetAttribute("aria-valuenow"));
            Assert.Equal("68%", rings[1].GetAttribute("aria-valuetext"));
            Assert.Equal("false", rings[1].GetAttribute("data-complete"));
            Assert.Equal("100", rings[2].GetAttribute("aria-valuenow"));
            Assert.Equal("100%", rings[2].GetAttribute("aria-valuetext"));
            Assert.Equal("true", rings[2].GetAttribute("data-complete"));
        }

        // Verify DeterminateDemo preset buttons update both Medium and Large rings to 100% complete
        using (var host = new ArcTestHost(width: 420f, height: 260f))
        {
            host.Mount(new ProgressRingDemo.DeterminateDemo());
            var rings = host.FindAllBySlot("arc-progress-ring");
            Assert.Equal(2, rings.Count);
            Assert.Equal("64", rings[0].GetAttribute("aria-valuenow"));
            Assert.Equal("64", rings[1].GetAttribute("aria-valuenow"));

            var btn100 = host.FindAll(e => e.Tag == "button" && e.TextContent == "100%").First();
            host.Click(btn100);
            Assert.Equal("true", rings[0].GetAttribute("data-complete"));
            Assert.Equal("true", rings[1].GetAttribute("data-complete"));
        }
    }

    [Fact]
    public void VisualSnapshots_RenderDefault_InteractiveMidAnimation_AndDarkTheme()
    {
        Directory.CreateDirectory(ShotDir);

        // 1. Default light theme: all official ArcGallery sections cleanly presented
        ArcThemeManager.Apply(ArcThemeState.Default);
        RenderWithRealFonts(
            width: 680f,
            height: 860f,
            clear: ArcThemeManager.Tokens.Background,
            node: BuildShowcaseBoard("ProgressRing — Light Theme (Official ArcGallery)"),
            outPath: Path.Combine(ShotDir, "ProgressRing_default.png"),
            advanceSteps: 22);

        // 2. Interactive / live mid-animation state: comet orbit snapshots, mid-spring sweep,
        //    mid-completion 200ms crossfade + check reveal, and reduced-motion breathing pulse
        ArcThemeManager.Apply(ArcThemeState.Default);
        RenderInteractiveMidAnimationSnapshot(Path.Combine(ShotDir, "ProgressRing_interactive.png"));

        // 3. Dark theme: full official ArcGallery showcase in dark mode
        ArcThemeManager.Apply(ArcThemeState.Default with { Appearance = ArcAppearance.Dark });
        try
        {
            RenderWithRealFonts(
                width: 680f,
                height: 860f,
                clear: ArcThemeManager.Tokens.Background,
                node: BuildShowcaseBoard("ProgressRing — Dark Theme (Official ArcGallery)"),
                outPath: Path.Combine(ShotDir, "ProgressRing_dark.png"),
                advanceSteps: 22);
        }
        finally
        {
            ArcThemeManager.Apply(ArcThemeState.Default);
        }

        Assert.True(new FileInfo(Path.Combine(ShotDir, "ProgressRing_default.png")).Length > 2_000);
        Assert.True(new FileInfo(Path.Combine(ShotDir, "ProgressRing_interactive.png")).Length > 2_000);
        Assert.True(new FileInfo(Path.Combine(ShotDir, "ProgressRing_dark.png")).Length > 2_000);
    }

    private static Node BuildShowcaseBoard(string heading) => new Div
    {
        Class = "flex w-full flex-col gap-5 bg-background p-6",
        Children =
        [
            new UIText(heading) { Class = "text-sm font-semibold text-foreground" },
            BuildCard("Overview", new ProgressRingDemo.OverviewDemo()),
            new Div
            {
                Class = "grid grid-cols-2 gap-4",
                Children =
                [
                    BuildCard("Sizes (Small / Medium / Large)", new ProgressRingDemo.SizesDemo()),
                    BuildCard("Custom content", new ProgressRingDemo.CustomContentDemo()),
                ],
            },
            BuildCard("Determinate progress", new ProgressRingDemo.DeterminateDemo()),
            BuildCard("Semantic tones", new ProgressRingDemo.TonesDemo()),
        ],
    };

    private static Node BuildCard(string title, Node body) => new Div
    {
        Class = "flex flex-col items-center gap-4 rounded-panel border border-border bg-surface p-5",
        Children =
        [
            new UIText(title) { Class = "self-start text-xs font-medium text-muted" },
            body,
        ],
    };

    private static void RenderInteractiveMidAnimationSnapshot(string outPath)
    {
        var fonts = new FontCollection();
        fonts.UseArcFonts();
        fonts.SetGenericFamily("sans-serif", "Geist");
        var textEngine = new DefaultTextEngine(fonts);

        ArcControls.Register();
        ArcTheme.Register();
        var pipeline = new RenderPipeline(textEngine) { IncludeAppStyleSheets = true };
        pipeline.SetViewport(new Size(680f, 440f), 2f);
        var clock = new ManualUIClock();
        using var backend = new SoftwareRenderBackend();
        var root = new UIRoot { Pipeline = pipeline, Clock = clock };
        ArcTheme.Attach(root);

        var springHarness = new ValueDriverHarness { Initial = 18.0, SizePreset = ControlSize.Large, Label = "Springing 18% -> 84%" };
        var completeHarness = new ValueDriverHarness { Initial = 45.0, SizePreset = ControlSize.Large, Label = "Completing (mid-check)" };
        var settledComplete = new ProgressRing { Value = 100, SizePreset = ControlSize.Large, IsValueVisible = true, Label = "Settled check" };
        var cometSm = new ProgressRing { IsIndeterminate = true, SizePreset = ControlSize.Small, Label = "Comet SM" };
        var cometMd = new ProgressRing { IsIndeterminate = true, SizePreset = ControlSize.Medium, Label = "Comet MD" };
        var cometLg = new ProgressRing { IsIndeterminate = true, SizePreset = ControlSize.Large, Tone = ProgressRingTone.Success, Label = "Comet LG" };

        root.Mount(new Div
        {
            Class = "flex w-full flex-col gap-5 bg-background p-6",
            Children =
            [
                new UIText("ProgressRing — Interactive Mid-Animation States") { Class = "text-sm font-semibold text-foreground" },
                BuildCard("Live determinate spring & 200ms delayed completion crossfade", new Div
                {
                    Class = "flex flex-row items-center justify-center gap-10",
                    Children = [springHarness, completeHarness, settledComplete],
                }),
                BuildCard("Live variable-sweep indeterminate comet orbit (mid-cycle)", new Div
                {
                    Class = "flex flex-row items-end justify-center gap-10",
                    Children = [cometSm, cometMd, cometLg],
                }),
            ],
        });
        RunFrames(root);

        // Kick both live transitions:
        // 1) completeHarness jumps target to 100% first, advances 176ms, then springHarness kicks to 84%
        //    so at t = 304ms: completeHarness is right inside the 200ms-delayed Success crossfade + blurred check reveal,
        //    springHarness is right mid-sweep (~60%), and indeterminate comets are mid-orbit (~0.48s -> ~55% sweep)!
        completeHarness.SetValue(100.0);
        RunFrames(root);
        for (int i = 0; i < 11; i++)
        {
            clock.Advance(TimeSpan.FromMilliseconds(16));
            RunFrames(root);
        }

        springHarness.SetValue(84.0);
        RunFrames(root);
        for (int i = 0; i < 8; i++)
        {
            clock.Advance(TimeSpan.FromMilliseconds(16));
            RunFrames(root);
        }

        Assert.NotNull(springHarness.Ring);
        Assert.NotNull(completeHarness.Ring);
        Assert.True(springHarness.Ring.ShownPercentage is > 30.0 and < 82.0, $"Expected mid-sweep spring, got {springHarness.Ring.ShownPercentage:F1}");
        Assert.True(completeHarness.Ring.Doneness is > 0.25 and < 0.99, $"Expected mid-crossfade doneness, got {completeHarness.Ring.Doneness:F3}");
        Assert.True(completeHarness.Ring.CheckOpacity is > 0.25 and < 0.99, $"Expected mid-reveal check opacity, got {completeHarness.Ring.CheckOpacity:F3}");
        Assert.True(cometLg.IndeterminateSweep > 0.35, $"Expected expanded comet arc mid-orbit, got {cometLg.IndeterminateSweep:F3}");

        var px = PixelSize.FromSize(pipeline.Viewport, pipeline.Scale);
        using var target = (BitmapRenderTarget)backend.CreateOffscreenTarget(px, pipeline.Scale);
        target.Render(pipeline.Frame, new RenderOptions(ArcThemeManager.Tokens.Background));
        File.WriteAllBytes(outPath, PngCodec.Encode(target.Bitmap));
        root.Unmount();
    }

    private static void RenderWithRealFonts(
        float width,
        float height,
        Color clear,
        Node node,
        string outPath,
        int advanceSteps = 0)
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

        for (int i = 0; i < advanceSteps; i++)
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

    private sealed partial class ValueDriverHarness : Component
    {
        private readonly State<double> _value = new(0.0);
        private bool _seeded;

        public double Initial { get; set; }
        public ControlSize SizePreset { get; set; } = ControlSize.Large;
        public string? Label { get; set; }
        public ProgressRing? Ring { get; private set; }

        public void SetValue(double next) => _value.Value = next;

        protected override Node Build()
        {
            if (!_seeded)
            {
                _seeded = true;
                _value.Value = Initial;
            }
            var node = new ProgressRing
            {
                Value = _value.Value,
                SizePreset = SizePreset,
                IsValueVisible = true,
                Label = Label,
            };
            Ring ??= node;
            return node;
        }
    }
}
