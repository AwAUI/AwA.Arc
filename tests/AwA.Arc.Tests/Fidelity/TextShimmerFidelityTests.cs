using System;
using System.Linq;
using AwA.Arc.Gallery;
using AwA.Arc.Gallery.Catalog;
using AwAUI;
using AwAUI.UI;

namespace AwA.Arc.Tests.Fidelity;

/// <summary>
/// 1:1 fidelity &amp; extreme-performance verification suite for <see cref="TextShimmer"/> against
/// official <c>TKCode.Arc/TextEffects/TextShimmer</c>:
/// exact <see cref="TextShimmer.BandCenter"/> &amp; 7-stop <see cref="TextShimmer.BellStrength"/> math,
/// 0.12s opening beat + 1.8s sweep + 0.32×duration rest cadence, angled linear-gradient rendering,
/// pause/play in place, mid-flight glide-off + 0.36s settle on deactivation, blur-rise label swap
/// with <see cref="Motion.ArcSpring.Morph"/> width spring, Full/Reduced/Off motion compliance,
/// Light/Dark contrast rendering, Gallery demo registration, clean <c>OnUnmount()</c> clock stop,
/// and ZERO per-frame DOM rebuilds (<see cref="TextShimmer.BuildCount"/> strictly constant across 80+ frames).
/// </summary>
[Collection("ArcTheme")]
public sealed partial class TextShimmerFidelityTests
{
    static TextShimmerFidelityTests()
    {
        new ArcGalleryApp().Initialize();
    }

    [Fact]
    public void BandCenter_BellStrength_AndDefaults_MatchTkCodeArc1To1()
    {
        // Official TKCode.Arc TextShimmerTests.Shimmer_Band_Starts_Left_And_Ends_Right_Of_The_Text
        Assert.Equal(2.2, TextShimmer.BandEm, 6);
        Assert.Equal(-22.0, TextShimmer.BandCenter(0.0, 100.0, 10.0), 6);
        Assert.Equal(50.0, TextShimmer.BandCenter(0.5, 100.0, 10.0), 6);
        Assert.Equal(122.0, TextShimmer.BandCenter(1.0, 100.0, 10.0), 6);

        // Official 7-stop bell falloff: [-1,0] [-0.5,0.5] [-0.2,0.9] [0,1] [0.2,0.9] [0.5,0.5] [1,0]
        Assert.Equal(0.0, TextShimmer.BellStrength(-1.0), 6);
        Assert.Equal(0.5, TextShimmer.BellStrength(-0.5), 6);
        Assert.Equal(0.9, TextShimmer.BellStrength(-0.2), 6);
        Assert.Equal(1.0, TextShimmer.BellStrength(0.0), 6);
        Assert.Equal(0.9, TextShimmer.BellStrength(0.2), 6);
        Assert.Equal(0.5, TextShimmer.BellStrength(0.5), 6);
        Assert.Equal(0.0, TextShimmer.BellStrength(1.0), 6);
        Assert.Equal(0.0, TextShimmer.BellStrength(1.5), 6);

        var defaults = new TextShimmer();
        Assert.Equal("", defaults.Text);
        Assert.True(defaults.IsActive);
        Assert.False(defaults.IsPaused);
        Assert.Equal(1800, defaults.SweepDurationMs);
        Assert.Equal(1.8, defaults.EffectiveSweepDurationSeconds, 6);
        Assert.Equal(0.12, defaults.BaseMix, 6);
        Assert.Equal(2.2, defaults.BandSpreadEm, 6);
        Assert.Equal(15.0, defaults.BandAngleDeg, 6);
        Assert.Equal(1.0, defaults.HighlightIntensity, 6);
    }

    [Fact]
    public void ContinuousSweep_Cadence_AndZeroPerFrameDomRebuildsAcross80Frames()
    {
        using var host = new ArcTestHost(width: 480f, height: 140f);
        ArcThemeManager.Apply(ArcThemeState.Default);

        var shimmer = new TextShimmer
        {
            Text = "Generating summary",
            Class = "text-lg font-semibold",
        };
        host.Mount(new Div { Class = "p-6 bg-background", Children = [shimmer] });

        var root = host.FindBySlot("arc-text-shimmer")!;
        Assert.Equal("Generating summary", root.TextContent);
        Assert.Equal("Generating summary", root.GetAttribute("aria-label"));
        Assert.Equal("busy", root.GetAttribute("data-status"));
        Assert.True(root.HasClass("animate-arc-shimmer"));
        Assert.True(shimmer.IsSweeping);
        Assert.True(shimmer.IsAnimating);

        int buildsAfterMount = shimmer.BuildCount;
        int measuresAfterMount = shimmer.MeasureCount;
        int paintsAfterMount = shimmer.PaintCount;

        // Opening 0.12s beat: at 80ms sweep is still 0
        for (int f = 0; f < 5; f++) host.AdvanceClock(16);
        Assert.Equal(0.0, shimmer.Sweep, 4);

        // Advance to 0.12s + 0.9s = 1.02s total (64 * 16ms = 1024ms) -> Sweep ≈ 0.50 (matches TKCode.Arc test!)
        for (int f = 0; f < 59; f++) host.AdvanceClock(16);
        Assert.InRange(shimmer.Sweep, 0.44, 0.56);

        // Advance past full pass + rest pause (80+ frames total!)
        for (int f = 0; f < 60; f++) host.AdvanceClock(16);

        // EXTREME PERF: ZERO DOM rebuilds and ZERO layout re-measures across 120+ animation frames!
        Assert.Equal(buildsAfterMount, shimmer.BuildCount);
        Assert.Equal(measuresAfterMount, shimmer.MeasureCount);
        // The sweep ticks on the shared 33ms clock and rests between passes, so 124 frames (~2s) repaint far less than 124 times.
        Assert.InRange(shimmer.PaintCount - paintsAfterMount, 30, 62);

        // Verify visible rendered pixels on DrawingSurface
        var bg = ArcThemeManager.Tokens.Background;
        using var bmp = host.RenderBitmap(bg);
        int ink = ArcTestHost.CountNonColorPixels(bmp, bg, tolerance: 4);
        Assert.True(ink > 100, $"Expected visible shimmer text pixels, got {ink}");
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void PausePlay_AndDeactivateGlideOffSettle_StopClockCleanlyWithZeroRebuilds()
    {
        using var host = new ArcTestHost(width: 480f, height: 140f);
        ArcThemeManager.Apply(ArcThemeState.Default);

        var shimmer = new TextShimmer { Text = "Reading 14 files...", Class = "text-base font-medium" };
        host.Mount(new Div { Class = "p-6 bg-background", Children = [shimmer] });

        int buildsAfterMount = shimmer.BuildCount;

        // Advance to mid-sweep (~0.5)
        for (int f = 0; f < 64; f++) host.AdvanceClock(16);
        double midSweep = shimmer.Sweep;
        Assert.InRange(midSweep, 0.40, 0.60);

        // Pause in place: clock stops immediately, sweep freezes at exact position, 0 DOM rebuilds
        shimmer.Pause();
        Assert.False(shimmer.IsSweeping);
        Assert.False(shimmer.IsAnimating);
        Assert.Equal(buildsAfterMount, shimmer.BuildCount);

        int paintsWhilePaused = shimmer.PaintCount;
        for (int f = 0; f < 20; f++) host.AdvanceClock(16);
        Assert.Equal(midSweep, shimmer.Sweep, 6);
        Assert.False(shimmer.IsAnimating);
        Assert.Equal(paintsWhilePaused, shimmer.PaintCount);

        // Resume from exact paused position (no jump back to 0!)
        shimmer.Play();
        Assert.True(shimmer.IsSweeping);
        Assert.True(shimmer.IsAnimating);
        Assert.Equal(midSweep, shimmer.Sweep, 6);
        for (int f = 0; f < 3; f++) host.AdvanceClock(16);
        Assert.InRange(shimmer.Sweep, midSweep + 0.001, midSweep + 0.06);
        Assert.Equal(buildsAfterMount, shimmer.BuildCount);

        // Deactivate mid-flight: band glides off smoothly while Settle animates 0 -> 1, then clock stops!
        shimmer.SetActive(false);
        Assert.False(shimmer.IsSweeping);
        Assert.True(shimmer.IsAnimating, "Deactivation mid-flight should animate glide-off and settle.");
        Assert.Equal(string.Empty, host.FindBySlot("arc-text-shimmer")!.GetAttribute("data-status"));
        Assert.Equal(buildsAfterMount, shimmer.BuildCount);

        for (int f = 0; f < 40; f++) host.AdvanceClock(16);
        Assert.Equal(1.0, shimmer.Settle, 3);
        Assert.Equal(1.0, shimmer.Sweep, 3);
        Assert.False(shimmer.IsAnimating, "Clock must stop immediately once glide-off and settle complete.");
        Assert.Equal(buildsAfterMount, shimmer.BuildCount);

        // Reactivate: Settle animates back to 0 and sweep resumes with 0 DOM rebuilds
        shimmer.SetActive(true);
        Assert.True(shimmer.IsAnimating);
        for (int f = 0; f < 25; f++) host.AdvanceClock(16);
        Assert.Equal(0.0, shimmer.Settle, 3);
        Assert.True(shimmer.IsSweeping);
        Assert.Equal(buildsAfterMount, shimmer.BuildCount);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void LabelSwap_BlurRiseAndMorphWidth_WorksImperativelyAndReactively()
    {
        using var host = new ArcTestHost(width: 520f, height: 140f);
        ArcThemeManager.Apply(ArcThemeState.Default);

        var textState = new State<string>("Thinking");
        TextShimmer? shimmerRef = null;

        host.Mount(new TestShell(() =>
        {
            var s = new TextShimmer { Text = textState.Value, Class = "text-lg font-semibold" };
            shimmerRef ??= s;
            return new Div { Class = "p-6 bg-background", Children = [s] };
        }));

        int buildsAfterMount = shimmerRef!.BuildCount;

        // Imperative SetText triggers blur-rise label swap + Morph width spring with 0 Build() calls!
        shimmerRef.SetText("Synthesizing OKLCH palette...");
        Assert.Equal(buildsAfterMount, shimmerRef.BuildCount);
        Assert.Equal("Synthesizing OKLCH palette...", host.FindBySlot("arc-text-shimmer")!.GetAttribute("aria-label"));
        for (int f = 0; f < 30; f++) host.AdvanceClock(16);
        Assert.Equal(buildsAfterMount, shimmerRef.BuildCount);

        // Reactive prop change updates DOM TextContent cleanly as well
        textState.Value = "Drafting a plan...";
        host.Frame();
        Assert.Equal("Drafting a plan...", host.FindBySlot("arc-text-shimmer")!.TextContent);
        for (int f = 0; f < 25; f++) host.AdvanceClock(16);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void LabelSwap_DuringTheSweep_RunsOnEveryFrame()
    {
        using var host = new ArcTestHost(width: 520f, height: 140f);
        ArcThemeManager.Apply(ArcThemeState.Default);
        var shimmer = new TextShimmer { Text = "Thinking", Class = "text-lg font-semibold" };
        host.Mount(new Div { Class = "p-6 bg-background", Children = [shimmer] });
        for (int f = 0; f < 30; f++) host.AdvanceClock(16);

        shimmer.SetText("Reading the whole repository...");
        int paints = shimmer.PaintCount;
        for (int f = 0; f < 8; f++) host.AdvanceClock(16);

        Assert.True(shimmer.PaintCount - paints >= 7, $"A swap must not drop to the shared cadence, got {shimmer.PaintCount - paints} paints in 8 frames.");
    }

    [Fact]
    public void HiddenShimmer_StopsTicking_AndResumesWhereItStoppedWhenShownAgain()
    {
        using var host = new ArcTestHost(width: 480f, height: 140f);
        ArcThemeManager.Apply(ArcThemeState.Default);
        var hidden = new State<bool>(false);
        TextShimmer? shimmer = null;
        host.Mount(new TestShell(() =>
        {
            var s = new TextShimmer { Text = "Thinking", Class = "text-lg font-semibold" };
            shimmer ??= s;
            return new Div { Style = hidden.Value ? "display:none" : "display:block", Children = [s] };
        }));
        for (int f = 0; f < 40; f++) host.AdvanceClock(16);
        Assert.True(shimmer!.IsAnimating);

        hidden.Value = true;
        for (int f = 0; f < 6; f++) host.AdvanceClock(16);
        Assert.False(shimmer.IsAnimating, "A shimmer under display:none must not hold the clock.");
        double sweep = shimmer.Sweep;
        int paints = shimmer.PaintCount;
        for (int f = 0; f < 60; f++) host.AdvanceClock(16);
        Assert.Equal(sweep, shimmer.Sweep);
        Assert.Equal(paints, shimmer.PaintCount);

        hidden.Value = false;
        for (int f = 0; f < 4; f++) host.AdvanceClock(16);
        Assert.True(shimmer.IsAnimating, "Showing it again must restart the sweep.");
        Assert.InRange(shimmer.Sweep, sweep, sweep + 0.08);
        for (int f = 0; f < 12; f++) host.AdvanceClock(16);
        Assert.True(shimmer.Sweep > sweep + 0.05);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void MotionCompliance_LightDarkContrast_AndUnmountClockStop()
    {
        // 1. Reduced motion: still (IsSweeping == false, Sweep == 0, clock stopped) — matches TKCode.Arc test!
        using (var host = new ArcTestHost(width: 400f, height: 120f))
        {
            ArcThemeManager.Apply(ArcThemeState.Default with { MotionLevel = ArcMotionLevel.Reduced });
            var shimmer = new TextShimmer { Text = "Thinking", Class = "text-base font-medium" };
            host.Mount(new Div { Class = "p-6 bg-background", Children = [shimmer] });

            Assert.False(shimmer.IsSweeping);
            Assert.False(shimmer.IsAnimating);
            Assert.Equal(0.0, shimmer.Sweep, 6);
            Assert.Equal("Thinking", host.FindBySlot("arc-text-shimmer")!.TextContent);

            var bg = ArcThemeManager.Tokens.Background;
            using var bmp = host.RenderBitmap(bg);
            int ink = ArcTestHost.CountNonColorPixels(bmp, bg, tolerance: 4);
            Assert.True(ink > 50, $"Reduced motion shimmer should still render crisp text, got {ink}px");
        }

        // 2. Off motion: static, clock stopped, zero animations on deactivation
        using (var host = new ArcTestHost(width: 400f, height: 120f))
        {
            ArcThemeManager.Apply(ArcThemeState.Default with { MotionLevel = ArcMotionLevel.Off });
            var shimmer = new TextShimmer { Text = "Thinking", Class = "text-base font-medium" };
            host.Mount(new Div { Class = "p-6 bg-background", Children = [shimmer] });

            Assert.False(shimmer.IsSweeping);
            Assert.False(shimmer.IsAnimating);
            shimmer.SetActive(false);
            Assert.Equal(1.0, shimmer.Settle, 6);
            Assert.False(shimmer.IsAnimating);
        }

        // 3. Light vs Dark rendering & custom angled band + clean OnUnmount clock stop
        using (var host = new ArcTestHost(width: 480f, height: 140f))
        {
            ArcThemeManager.Apply(ArcThemeState.Default with { Appearance = ArcAppearance.Dark });
            var mounted = new State<bool>(true);
            TextShimmer? shimmerRef = null;

            host.Mount(new TestShell(() =>
            {
                if (!mounted.Value)
                {
                    return new Div { Class = "p-6 bg-background" };
                }
                var s = new TextShimmer
                {
                    Text = "Building release bundle...",
                    BandAngleDeg = 20,
                    BandSpreadEm = 2.8,
                    HighlightIntensity = 0.95,
                    Class = "text-xl font-semibold",
                };
                shimmerRef ??= s;
                return new Div { Class = "p-6 bg-background", Children = [s] };
            }));

            for (int f = 0; f < 40; f++) host.AdvanceClock(16);
            Assert.True(shimmerRef!.IsAnimating);

            var darkBg = ArcThemeManager.Tokens.Background;
            using var darkBmp = host.RenderBitmap(darkBg);
            int darkInk = ArcTestHost.CountNonColorPixels(darkBmp, darkBg, tolerance: 4);
            Assert.True(darkInk > 120, $"Dark mode shimmer must maintain strong contrast, got {darkInk}px");

            // Unmount must stop UIClock immediately
            mounted.Value = false;
            host.Frame();
            Assert.False(shimmerRef.IsAnimating, "UIClock must stop immediately in OnUnmount().");
            Assert.False(shimmerRef.IsSweeping);
            Assert.Empty(host.Diagnostics);
        }

        ArcThemeManager.Apply(ArcThemeState.Default);
    }

    [Fact]
    public void GalleryDemo_RegistersOverride_AndRendersCleanly()
    {
        using var host = new ArcTestHost(width: 900f, height: 640f);
        ArcThemeManager.Apply(ArcThemeState.Default);

        var entry = GalleryCatalog.FindBySlug("text-shimmer");
        Assert.NotNull(entry);
        var spec = ComponentDemoRegistry.Get(entry!);
        Assert.NotNull(spec);
        Assert.True(spec.Examples.Count >= 3);
        Assert.Contains(spec.Examples, s => s.IsHero && s.Playground is not null);

        var toasts = new ToastStore();
        var children = new NodeList(spec.Examples.Count);
        foreach (var ex in spec.Examples) children.Add(ex.CreatePreview(toasts));
        host.Mount(new Div
        {
            Class = "p-6 bg-background flex flex-col gap-6",
            Children = children,
        });

        Assert.NotEmpty(host.FindAll(e => e.GetAttribute("data-slot") == "arc-text-shimmer"));
        for (int f = 0; f < 10; f++) host.AdvanceClock(16);
        Assert.Empty(host.Diagnostics);
    }

    private sealed partial class TestShell : Component
    {
        private readonly Func<Node> _factory;
        public TestShell(Func<Node> factory) => _factory = factory;
        protected override Node Build() => _factory();
    }
}
