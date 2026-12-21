using System;
using System.Collections.Generic;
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
/// 1:1 fidelity verification suite for <see cref="RaceBarChart"/> covering TKCode.Arc's continuous-time
/// leaderboard physics, spring-interpolated rank slot overtakes, dynamic X-axis nice-tick crossfading,
/// large faded rolling period watermark, crisp tabular value counters &amp; group legend, hover spotlight &amp;
/// 3-row floating tooltip, narrow inside-bar label contrast, play/pause/replay/speed/scrubber timeline controls,
/// keyboard navigation, Reduced/Off motion compliance, zero per-frame DOM rebuilds, official Gallery demo
/// registration, and 2x Retina real-font visual PNG snapshots.
/// </summary>
[Collection("ArcTheme")]
public sealed partial class RaceBarChartFidelityTests
{
    private const string ShotDir = "/Users/token/.gemini/antigravity-cli/brain/6839cff4-3554-4b62-9bb5-3c4e5700bf78/scratch/shots";

    static RaceBarChartFidelityTests()
    {
        new ArcGalleryApp().Initialize();
    }

    [Fact]
    public void EngineMath_NiceTicks_StableTies_PassByLabelOpacity_AndContrast_MatchTkCodeArc1To1()
    {
        // 1. NiceStep & TickStepFor climb the 1-2-5 ladder so ticks fit within requested count
        Assert.Equal(200.0, RaceBarMath.NiceStep(1000.0, 5), 6);
        Assert.Equal(200.0, RaceBarMath.TickStepFor(1000.0, 5), 6);
        Assert.True(950.0 / RaceBarMath.TickStepFor(950.0, 4) <= 4.0 + 1e-9);
        Assert.True(1800.0 / RaceBarMath.TickStepFor(1800.0, 5) <= 5.0 + 1e-9);

        // 2. Stable tie-breaking & 4-group hue rule on a mounted RaceBarChart under Off motion
        using (var host = new ArcTestHost(width: 640f, height: 320f))
        {
            ArcThemeManager.Apply(ArcThemeState.Default with { MotionLevel = ArcMotionLevel.Off });
            try
            {
                var chart = new RaceBarChart
                {
                    Label = "Tie breaking",
                    BarCount = 4,
                    Items =
                    [
                        new RaceBarItem("alpha", "Alpha", "g1"),
                        new RaceBarItem("beta", "Beta", "g2"),
                        new RaceBarItem("gamma", "Gamma", "g5"),
                        new RaceBarItem("delta", "Delta"),
                    ],
                    Frames =
                    [
                        new RaceBarFrame("P1", [new RaceBarValue("alpha", 100), new RaceBarValue("beta", 100), new RaceBarValue("gamma", 100), new RaceBarValue("delta", 50)]),
                        new RaceBarFrame("P2", [new RaceBarValue("alpha", 100), new RaceBarValue("beta", 200), new RaceBarValue("gamma", 100), new RaceBarValue("delta", 100)]),
                    ],
                    Groups =
                    [
                        new RaceBarGroup("g1", "G1"),
                        new RaceBarGroup("g2", "G2"),
                        new RaceBarGroup("g3", "G3"),
                        new RaceBarGroup("g4", "G4"),
                        new RaceBarGroup("g5", "G5"),
                    ],
                };
                host.Mount(chart);

                Assert.Equal(0, chart.RankOf("alpha"));
                Assert.Equal(1, chart.RankOf("beta"));
                Assert.Equal(2, chart.RankOf("gamma"));
                Assert.Equal(3, chart.RankOf("delta"));

                // Hue rule: first 4 groups -> 0..3, 5th group or ungrouped -> -1 (neutral)
                Assert.Equal(0, chart.HueOf("alpha"));
                Assert.Equal(1, chart.HueOf("beta"));
                Assert.Equal(-1, chart.HueOf("gamma"));
                Assert.Equal(-1, chart.HueOf("delta"));

                // Move to P2 and back to P1 -> ties keep exact Items order
                chart.SeekTo(1);
                Assert.Equal(0, chart.RankOf("beta"));
                Assert.Equal(1, chart.RankOf("alpha"));
                Assert.Equal(2, chart.RankOf("gamma"));
                Assert.Equal(3, chart.RankOf("delta"));

                chart.SeekTo(0);
                Assert.Equal(0, chart.RankOf("alpha"));
                Assert.Equal(1, chart.RankOf("beta"));
                Assert.Equal(2, chart.RankOf("gamma"));
                Assert.Equal(3, chart.RankOf("delta"));
            }
            finally
            {
                ArcThemeManager.Apply(ArcThemeState.Default);
            }
        }

        // 3. LabelOpacity pass-by fade: leader is always 1.0, lower-ranked bar within 0.8 rows fades smoothly
        double[] rows = [0.2, 0.0];
        double[] presence = [1.0, 1.0];
        int[] order = [1, 0]; // item 1 is rank 0 at row 0.0; item 0 is rank 1 at row 0.2 (dist = 0.2 < 0.8)
        Assert.Equal(1.0, RaceBarMath.LabelOpacity(rows, presence, order, 0), 6);
        Assert.Equal(0.25, RaceBarMath.LabelOpacity(rows, presence, order, 1), 6);

        // 4. KeyOf leading-digit quantization: exact on whole period, quantized mid-flight
        Assert.NotEqual(RaceBarMath.KeyOf(1234.5, exact: true, digits: 3), RaceBarMath.KeyOf(1234.6, exact: true, digits: 3));
        Assert.Equal(RaceBarMath.KeyOf(1231.0, exact: false, digits: 3), RaceBarMath.KeyOf(1234.0, exact: false, digits: 3));

        // 5. OnBarColor automatic contrast: dark ink on bright yellow/white, white ink on dark indigo/black
        Assert.Equal(Color.FromRgb(0x14, 0x14, 0x16), RaceBarMath.OnBarColor(Color.FromRgb(245, 220, 80)));
        Assert.Equal(Color.White, RaceBarMath.OnBarColor(Color.FromRgb(30, 40, 120)));
    }

    [Fact]
    public void ContinuousPlayback_SpringOvertakes_HoverTooltip_Scrubbing_Keyboard_AndZeroDomRebuilds()
    {
        using var host = new ArcTestHost(width: 720f, height: 460f);

        RaceBarFrameChangedEventArgs? lastFrameEvt = null;
        RaceBarPlayingChangedEventArgs? lastPlayEvt = null;

        var chart = new RaceBarChart
        {
            Label = "Rooftop solar installations by district, cumulative",
            BarCount = 8,
            HighlightId = "larkfield",
            IsAutoPlay = false,
            ShowSpeedControl = true,
            FrameDuration = TimeSpan.FromMilliseconds(800),
            Groups = RaceBarChartDemo.TopRegionGroups,
            Items = RaceBarChartDemo.TopRegionItems,
            Frames = RaceBarChartDemo.TopRegionFrames,
            FrameChanged = e => lastFrameEvt = e,
            PlayingChanged = e => lastPlayEvt = e,
        };
        host.Mount(chart);

        var stage = host.FindBySlot("arc-race-stage");
        var playBtn = host.FindBySlot("arc-race-play");
        var slider = host.FindBySlot("arc-race-slider");
        Assert.NotNull(stage);
        Assert.NotNull(playBtn);
        Assert.NotNull(slider);
        Assert.Equal(4, chart.LegendCount);
        Assert.Equal("Jan", chart.CurrentPeriod);
        Assert.Equal(0, chart.RankOf("sandgate")); // Jan leader is Sandgate (150)

        // 1. Start playback via Play button -> 1 discrete Build for Play->Pause icon, then ZERO Build() calls across 120 animation frames!
        host.Click(playBtn!);
        Assert.True(chart.CurrentIsPlaying);
        Assert.NotNull(lastPlayEvt);
        Assert.True(lastPlayEvt!.IsPlaying);

        int buildsAfterPlayStart = chart.BuildCount;
        bool sawFractionalPosition = false;
        bool sawSpringMidOvertake = false;

        // Advance through ~6 months of continuous playback (4800 ms)
        for (int f = 0; f < 300; f++)
        {
            host.AdvanceClock(16);
            double pos = chart.CurrentPosition;
            if (Math.Abs(pos - Math.Round(pos)) > 0.05)
            {
                sawFractionalPosition = true;
            }
            double larkRow = chart.RowPositionOf("larkfield");
            if (Math.Abs(larkRow - Math.Round(larkRow)) > 0.05)
            {
                sawSpringMidOvertake = true;
            }
        }

        Assert.True(sawFractionalPosition, "Expected continuous fractional timeline position during playback");
        Assert.True(sawSpringMidOvertake, "Expected smooth spring-interpolated fractional Y row position during overtakes");
        Assert.True(chart.CurrentFrameIndex >= 5, $"Expected to have advanced past month 5, got {chart.CurrentFrameIndex}");
        Assert.NotNull(lastFrameEvt);
        Assert.True(
            buildsAfterPlayStart == chart.BuildCount,
            $"Expected BuildCount={buildsAfterPlayStart}, got {chart.BuildCount} (playing={chart.CurrentIsPlaying}, frame={chart.CurrentFrameIndex}, pos={chart.CurrentPosition:F3}, narrow={chart.IsNarrow})");

        // 2. Pause mid-period -> glides cleanly to the next whole period boundary without snapping between periods!
        host.Click(host.FindBySlot("arc-race-play")!);
        Assert.False(chart.CurrentIsPlaying);
        int pausedTarget = chart.CurrentFrameIndex;
        int buildsAfterPause = chart.BuildCount;
        for (int i = 0; i < 60; i++) host.AdvanceClock(16);
        Assert.Equal(pausedTarget, chart.CurrentPosition, 2);
        Assert.Equal(buildsAfterPause, chart.BuildCount);

        // 3. Hover rank 0 bar -> activates reading, shows 3-row floating tooltip, dims other bars to 0.42, ZERO DOM rebuilds!
        var stageBox = stage!.GetBoundingClientRect();
        var topBarLocal = chart.PointOfRank(0);
        host.MoveTo(new Point(stageBox.Left + topBarLocal.X, stageBox.Top + topBarLocal.Y));
        for (int i = 0; i < 25; i++) host.AdvanceClock(16);

        Assert.NotNull(chart.ReadingItemId);
        Assert.True(chart.IsTooltipOpen);
        Assert.True(chart.TooltipPresence > 0.95);
        Assert.Equal(3, chart.TooltipLines.Count);
        Assert.Contains("Rank 1 of 12", chart.TooltipLines[2]);
        // Non-reading item dimmed smoothly to 0.42
        string readingId = chart.ReadingItemId!;
        string otherId = RaceBarChartDemo.TopRegionItems.First(i => i.Id != readingId).Id;
        Assert.Equal(0.42, chart.DimOf(otherId), 2);
        Assert.Equal(buildsAfterPause, chart.BuildCount);

        // 4. Keyboard navigation: ArrowDown reads rank 1, Escape clears reading, ArrowRight/Left step periods, End/Home jump!
        host.KeyDown(stage, PhysicalKey.ArrowDown, "ArrowDown");
        for (int i = 0; i < 15; i++) host.AdvanceClock(16);
        Assert.NotEqual(readingId, chart.ReadingItemId);
        Assert.Contains("Rank 2 of 12", chart.TooltipLines[2]);

        host.KeyDown(stage, PhysicalKey.Escape, "Escape");
        for (int i = 0; i < 20; i++) host.AdvanceClock(16);
        Assert.Null(chart.ReadingItemId);
        Assert.False(chart.IsTooltipOpen);

        int beforeStep = chart.CurrentFrameIndex;
        host.KeyDown(stage, PhysicalKey.ArrowLeft, "ArrowLeft");
        Assert.Equal(Math.Max(0, beforeStep - 1), chart.CurrentFrameIndex);
        host.KeyDown(stage, PhysicalKey.Home, "Home");
        Assert.Equal(0, chart.CurrentFrameIndex);
        host.KeyDown(stage, PhysicalKey.End, "End");
        Assert.Equal(11, chart.CurrentFrameIndex);
        for (int i = 0; i < 80; i++) host.AdvanceClock(16);
        Assert.Equal(0, chart.RankOf("larkfield")); // By Dec, Larkfield leads!
        Assert.Equal("Dec", chart.CurrentPeriod);

        // Pressing Space on the last period replays from period 0!
        host.KeyDown(stage, PhysicalKey.Space, "Space");
        Assert.True(chart.CurrentIsPlaying);
        Assert.Equal(0, chart.CurrentFrameIndex);

        // 5. Speed control pill cycles 1× -> 1.5× -> 2× -> 0.5×
        var speedBtn = host.FindBySlot("arc-race-speed");
        Assert.NotNull(speedBtn);
        Assert.Equal("1×", speedBtn!.TextContent);
        host.Click(speedBtn);
        Assert.Equal("1.5×", host.FindBySlot("arc-race-speed")!.TextContent);
        host.Click(host.FindBySlot("arc-race-speed")!);
        Assert.Equal("2×", host.FindBySlot("arc-race-speed")!.TextContent);

        // 6. Pointer drag scrubbing on timeline stops playback and lands smoothly on target period
        var tlBox = host.FindBySlot("arc-race-slider")!.GetBoundingClientRect();
        var scrubPt = new Point(tlBox.Left + tlBox.Width * 0.5f, tlBox.Top + tlBox.Height * 0.5f);
        host.PointerDown(scrubPt);
        Assert.False(chart.CurrentIsPlaying);
        host.PointerUp(scrubPt);
        for (int i = 0; i < 60; i++) host.AdvanceClock(16);
        Assert.InRange(chart.CurrentFrameIndex, 5, 6);
    }

    [Fact]
    public void ReducedAndOffMotion_NarrowMode_ControlledTimeline_EmptyState_AndGalleryRegistration()
    {
        // 1. Verify official Gallery registration via [ModuleInitializer]
        var entry = GalleryCatalog.AllComponents.Single(e => e.Slug == "race-bar-chart");
        var spec = ComponentDemoRegistry.Get(entry);
        Assert.True(spec.Examples.Count >= 4);
        Assert.Equal("Rooftop solar installations by district", spec.Examples[0].Title);
        Assert.NotNull(spec.Examples[0].Playground);
        Assert.True(spec.ApiProps.Count >= 14);

        // 2. Reduced motion: IsAutoPlay is ignored; manual Play steps discretely per FrameDuration with no fractional interpolation
        using (var host = new ArcTestHost(width: 720f, height: 420f))
        {
            ArcThemeManager.Apply(ArcThemeState.Default with { MotionLevel = ArcMotionLevel.Reduced });
            try
            {
                var chart = new RaceBarChart
                {
                    Label = "Reduced motion race",
                    IsAutoPlay = true,
                    FrameDuration = TimeSpan.FromMilliseconds(400),
                    Items = RaceBarChartDemo.BranchItems,
                    Frames = RaceBarChartDemo.BranchFrames,
                };
                host.Mount(chart);
                Assert.False(chart.CurrentIsPlaying);
                Assert.Equal(0, chart.CurrentFrameIndex);

                chart.Play();
                Assert.True(chart.CurrentIsPlaying);
                host.AdvanceClock(200);
                // Halfway through duration: still exact integer 0 (no interpolation!)
                Assert.Equal(0.0, chart.CurrentPosition, 6);
                host.AdvanceClock(240);
                Assert.Equal(1, chart.CurrentFrameIndex);
                Assert.Equal(1.0, chart.CurrentPosition, 6);
            }
            finally
            {
                ArcThemeManager.Apply(ArcThemeState.Default);
            }
        }

        // 3. Off motion: SeekTo snaps instantaneously with IsSettled == true
        using (var host = new ArcTestHost(width: 720f, height: 420f))
        {
            ArcThemeManager.Apply(ArcThemeState.Default with { MotionLevel = ArcMotionLevel.Off });
            try
            {
                var chart = new RaceBarChart
                {
                    Label = "Off motion race",
                    Items = RaceBarChartDemo.BranchItems,
                    Frames = RaceBarChartDemo.BranchFrames,
                };
                host.Mount(chart);
                chart.SeekTo(5);
                Assert.Equal(5, chart.CurrentFrameIndex);
                Assert.Equal(5.0, chart.CurrentPosition, 6);
                Assert.True(chart.IsSettled);
            }
            finally
            {
                ArcThemeManager.Apply(ArcThemeState.Default);
            }
        }

        // 4. Narrow mode (< 400px): hides first/last period labels and places leader name inside bar!
        using (var host = new ArcTestHost(width: 340f, height: 380f))
        {
            var narrowChart = new RaceBarChart
            {
                Label = "Narrow districts",
                BarCount = 5,
                DefaultFrameIndex = 7,
                Frameless = true,
                Groups = RaceBarChartDemo.TopRegionGroups,
                Items = RaceBarChartDemo.TopRegionItems,
                Frames = RaceBarChartDemo.TopRegionFrames,
            };
            host.Mount(narrowChart);
            using var bmp = host.RenderBitmap();
            host.Frame();
            Assert.True(narrowChart.IsNarrow);
            Assert.Null(host.FindBySlot("arc-race-first-period"));
            Assert.Null(host.FindBySlot("arc-race-last-period"));
            Assert.True(narrowChart.NameIsInside("pinehollow") || narrowChart.NameIsInside("larkfield"));
        }

        // 5. ControlledTimelineDemo buttons drive FrameIndex and leader status line
        using (var host = new ArcTestHost(width: 740f, height: 480f))
        {
            host.Mount(new RaceBarChartDemo.ControlledTimelineDemo());
            var lastBtn = host.FindAll(e => e.Tag == "button" && e.TextContent == "Last quarter").First();
            host.Click(lastBtn);
            for (int i = 0; i < 60; i++) host.AdvanceClock(16);
            var logText = host.FindAll(e => e.TextContent.Contains("leads", StringComparison.Ordinal)).Last();
            Assert.Equal("Q4 2026: Harbour Road leads", logText.TextContent);
            Assert.Empty(host.Diagnostics);
        }

        // 6. Empty state renders cleanly with disabled Play button
        using (var host = new ArcTestHost(width: 560f, height: 320f))
        {
            host.Mount(new RaceBarChart
            {
                Label = "Empty race",
                EmptyLabel = "No data yet",
                Frames = Array.Empty<RaceBarFrame>(),
            });
            Assert.Equal("true", host.FindBySlot("arc-race-bar-chart")?.GetAttribute("data-empty"));
            Assert.NotNull(host.FindBySlot("arc-race-play")?.GetAttribute("disabled"));
            using var bmp = host.RenderBitmap();
            Assert.True(ArcTestHost.CountNonColorPixels(bmp, Color.White) > 500);
        }
    }

    private sealed partial class ControlledRaceHarness : Component
    {
        private State<int>? _frameIndex;
        private State<bool>? _isPlaying;

        public int InitialFrame { get; set; }
        public bool InitialPlaying { get; set; }
        public RaceBarChart? Chart { get; private set; }
        public RaceBarFrameChangedEventArgs? LastFrameEvent { get; private set; }

        public void SetFrame(int next) => (_frameIndex ??= new(InitialFrame)).Value = next;
        public void SetPlaying(bool next) => (_isPlaying ??= new(InitialPlaying)).Value = next;

        protected override Node Build()
        {
            _frameIndex ??= new(InitialFrame);
            _isPlaying ??= new(InitialPlaying);
            var chart = new RaceBarChart
            {
                Label = "Controlled race",
                Items = RaceBarChartDemo.BranchItems,
                Frames = RaceBarChartDemo.BranchFrames,
                IsAutoPlay = false,
                FrameIndex = _frameIndex.Value,
                IsPlaying = _isPlaying.Value,
                FrameChanged = e => LastFrameEvent = e,
            };
            Chart ??= chart;
            return chart;
        }
    }

    [Fact]
    public void ControlledPlaybackProps_SyncCanvasAndDomInSameFrameWithoutBuildWrites()
    {
        using var host = new ArcTestHost(width: 740f, height: 480f);
        ArcThemeManager.Apply(ArcThemeState.Default with { MotionLevel = ArcMotionLevel.Reduced });
        try
        {
            var harness = new ControlledRaceHarness { InitialFrame = 3, InitialPlaying = true };
            host.Root.Mount(harness);
            host.Root.RunFrame();

            Assert.NotNull(harness.Chart);
            Assert.Equal(3, harness.Chart!.CurrentFrameIndex);
            Assert.Equal(3.0, harness.Chart.CurrentPosition, 6);
            Assert.True(harness.Chart.CurrentIsPlaying);
            Assert.Equal(1, harness.Chart.BuildCount);
            Assert.Equal("3", host.FindBySlot("arc-race-slider")?.GetAttribute("aria-valuenow"));
            Assert.Equal("true", host.FindBySlot("arc-race-play")?.GetAttribute("data-playing"));
            Assert.Equal("Pause", host.FindBySlot("arc-race-play")?.GetAttribute("aria-label"));
            Assert.False(host.Root.NeedsFrame);
            Assert.Empty(host.Diagnostics);

            // Switch controlled IsPlaying=false and FrameIndex=last frame in a single frame
            int lastFrame = RaceBarChartDemo.BranchFrames.Count - 1;
            harness.SetPlaying(false);
            harness.SetFrame(lastFrame);
            host.Root.RunFrame();

            Assert.Equal(lastFrame, harness.Chart.CurrentFrameIndex);
            Assert.Equal((double)lastFrame, harness.Chart.CurrentPosition, 6);
            Assert.False(harness.Chart.CurrentIsPlaying);
            Assert.Equal(2, harness.Chart.BuildCount);
            Assert.Equal(lastFrame.ToString(System.Globalization.CultureInfo.InvariantCulture), host.FindBySlot("arc-race-slider")?.GetAttribute("aria-valuenow"));
            Assert.Equal("false", host.FindBySlot("arc-race-play")?.GetAttribute("data-playing"));
            Assert.Equal("Replay from the start", host.FindBySlot("arc-race-play")?.GetAttribute("aria-label"));
            Assert.NotNull(harness.LastFrameEvent);
            Assert.Equal(lastFrame, harness.LastFrameEvent!.Index);
            Assert.False(host.Root.NeedsFrame);
            Assert.Empty(host.Diagnostics);
        }
        finally
        {
            ArcThemeManager.Apply(ArcThemeState.Default);
        }
    }

    [Fact]
    public void VisualSnapshots_RenderDefault_InteractiveMidRaceSpotlight_AndDarkTheme()
    {
        Directory.CreateDirectory(ShotDir);

        // 1. Default light theme: TopRegions (at Sep showing full color groups, watermark, nice ticks, Larkfield highlight) + RisingAndFalling
        ArcThemeManager.Apply(ArcThemeState.Default);
        RenderWithRealFonts(
            width: 820f,
            height: 890f,
            clear: ArcThemeManager.Tokens.Background,
            node: BuildDefaultShowcase(),
            outPath: Path.Combine(ShotDir, "RaceBarChart_default.png"));

        // 2. Interactive state: mid-race overtake + hover spotlight on Larkfield with crisp 3-row floating tooltip + speed control + narrow 340px card
        ArcThemeManager.Apply(ArcThemeState.Default);
        RenderInteractiveSnapshot(Path.Combine(ShotDir, "RaceBarChart_interactive.png"));

        // 3. Dark theme state: TopRegions with active hover spotlight & tooltip + ControlledTimeline with external buttons
        ArcThemeManager.Apply(ArcThemeState.Default with { Appearance = ArcAppearance.Dark });
        try
        {
            RenderDarkSnapshot(Path.Combine(ShotDir, "RaceBarChart_dark.png"));
        }
        finally
        {
            ArcThemeManager.Apply(ArcThemeState.Default);
        }

        Assert.True(new FileInfo(Path.Combine(ShotDir, "RaceBarChart_default.png")).Length > 5_000);
        Assert.True(new FileInfo(Path.Combine(ShotDir, "RaceBarChart_interactive.png")).Length > 5_000);
        Assert.True(new FileInfo(Path.Combine(ShotDir, "RaceBarChart_dark.png")).Length > 5_000);
    }

    private static Node BuildDefaultShowcase() => new Div
    {
        Class = "flex w-full flex-col gap-5 bg-background p-6",
        Children =
        [
            new RaceBarChart
            {
                Title = "Rooftop solar installations by district",
                Description = "Cumulative monthly totals · 4 regional groups · Larkfield highlighted",
                Label = "Rooftop solar installations by district, cumulative",
                BarCount = 8,
                DefaultFrameIndex = 8, // Sep
                HighlightId = "larkfield",
                IsAutoPlay = false,
                Groups = RaceBarChartDemo.TopRegionGroups,
                Items = RaceBarChartDemo.TopRegionItems,
                Frames = RaceBarChartDemo.TopRegionFrames,
            },
            new RaceBarChart
            {
                Title = "Weekly listeners by radio show",
                Description = "Non-cumulative weekly audience · single Series1 hue without groups",
                Label = "Weekly listeners by radio show",
                BarCount = 6,
                DefaultFrameIndex = 5, // Week 6
                IsAutoPlay = false,
                IsLooping = true,
                Items = RaceBarChartDemo.RadioShowItems,
                Frames = RaceBarChartDemo.RadioShowFrames,
            },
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
        pipeline.SetViewport(new Size(820f, 900f), 2f);
        var clock = new ManualUIClock();
        using var backend = new SoftwareRenderBackend();
        var root = new UIRoot { Pipeline = pipeline, Clock = clock };
        ArcTheme.Attach(root);

        var liveChart = new RaceBarChart
        {
            Title = "Mid-race spotlight & 3-row floating tooltip",
            Description = "Hovering Larkfield dims neighboring rows to 42% · speed control & continuous scrubber active",
            Label = "Rooftop solar installations by district, cumulative",
            BarCount = 8,
            DefaultFrameIndex = 6, // Start at Jul, advance into mid-Aug overtake!
            HighlightId = "larkfield",
            ShowSpeedControl = true,
            IsAutoPlay = false,
            FrameDuration = TimeSpan.FromMilliseconds(1000),
            Groups = RaceBarChartDemo.TopRegionGroups,
            Items = RaceBarChartDemo.TopRegionItems,
            Frames = RaceBarChartDemo.TopRegionFrames,
        };

        var narrowChart = new RaceBarChart
        {
            Title = "Narrow responsive card (350 px)",
            Description = "Names glide inside bars with luminance contrast",
            Label = "Narrow districts",
            BarCount = 5,
            DefaultFrameIndex = 9, // Oct
            HighlightId = "larkfield",
            IsAutoPlay = false,
            Groups = RaceBarChartDemo.TopRegionGroups,
            Items = RaceBarChartDemo.TopRegionItems,
            Frames = RaceBarChartDemo.TopRegionFrames,
        };

        var emptyChart = new RaceBarChart
        {
            Title = "Empty state",
            Description = "Centered EmptyLabel & disabled timeline",
            Label = "Pending",
            BarCount = 5,
            EmptyLabel = "No data yet",
            Frames = Array.Empty<RaceBarFrame>(),
        };

        root.Mount(new Div
        {
            Class = "flex w-full flex-col gap-5 bg-background p-6",
            Children =
            [
                liveChart,
                new Div
                {
                    Class = "flex w-full items-start gap-5",
                    Children =
                    [
                        new Div { Class = "w-[360px] shrink-0", Children = [narrowChart] },
                        new Div { Class = "flex-1 min-w-0", Children = [emptyChart] },
                    ],
                },
            ],
        });
        RunFrames(root);

        // Advance smoothly from Jul (6) into Oct (9) mid-glide, then hover rank 1 (or Larkfield) to show spotlight + floating tooltip!
        liveChart.SeekTo(9);
        for (int i = 0; i < 20; i++)
        {
            clock.Advance(TimeSpan.FromMilliseconds(16));
            RunFrames(root);
        }

        var stages = FindAll(root.RootElement, e => e.GetAttribute("data-slot") == "arc-race-stage");
        var topBox = stages[0].GetBoundingClientRect();
        int larkRank = Math.Clamp(liveChart.RankOf("larkfield"), 0, 7);
        var hoverLocal = liveChart.PointOfRank(larkRank);

        root.Input.DispatchPointer(new RawPointerEvent(
            RawPointerEventType.Move,
            PointerType.Mouse,
            1,
            new Point(topBox.Left + hoverLocal.X, topBox.Top + hoverLocal.Y),
            PointerButtons.None,
            PointerButtons.None,
            KeyModifiers.None,
            TimeSpan.FromMilliseconds(16)));

        for (int i = 0; i < 24; i++)
        {
            clock.Advance(TimeSpan.FromMilliseconds(16));
            RunFrames(root);
        }

        Assert.NotNull(liveChart.ReadingItemId);
        Assert.True(liveChart.IsTooltipOpen);
        Assert.True(liveChart.TooltipPresence > 0.95);

        var px = PixelSize.FromSize(pipeline.Viewport, pipeline.Scale);
        using var target = (BitmapRenderTarget)backend.CreateOffscreenTarget(px, pipeline.Scale);
        target.Render(pipeline.Frame, new RenderOptions(ArcThemeManager.Tokens.Background));
        File.WriteAllBytes(outPath, PngCodec.Encode(target.Bitmap));
        root.Unmount();
    }

    private static void RenderDarkSnapshot(string outPath)
    {
        var fonts = new FontCollection();
        fonts.UseArcFonts();
        fonts.SetGenericFamily("sans-serif", "Geist");
        var textEngine = new DefaultTextEngine(fonts);

        ArcControls.Register();
        ArcTheme.Register();
        var pipeline = new RenderPipeline(textEngine) { IncludeAppStyleSheets = true };
        pipeline.SetViewport(new Size(820f, 960f), 2f);
        var clock = new ManualUIClock();
        using var backend = new SoftwareRenderBackend();
        var root = new UIRoot { Pipeline = pipeline, Clock = clock };
        ArcTheme.Attach(root);

        var darkMain = new RaceBarChart
        {
            Title = "Rooftop solar installations by district (Dark theme)",
            Description = "Hover spotlight & raised floating tooltip · subtle gridlines & muted watermark",
            Label = "Rooftop solar installations by district, cumulative",
            BarCount = 8,
            DefaultFrameIndex = 11, // Dec (final leaderboard, Replay icon!)
            HighlightId = "larkfield",
            ShowSpeedControl = true,
            IsAutoPlay = false,
            Groups = RaceBarChartDemo.TopRegionGroups,
            Items = RaceBarChartDemo.TopRegionItems,
            Frames = RaceBarChartDemo.TopRegionFrames,
        };

        var darkControlled = new RaceBarChartDemo.ControlledTimelineDemo();

        root.Mount(new Div
        {
            Class = "flex w-full flex-col gap-5 bg-background p-6",
            Children = [darkMain, darkControlled],
        });
        RunFrames(root);

        var stages = FindAll(root.RootElement, e => e.GetAttribute("data-slot") == "arc-race-stage");
        var topBox = stages[0].GetBoundingClientRect();
        var rank1Local = darkMain.PointOfRank(1);
        root.Input.DispatchPointer(new RawPointerEvent(
            RawPointerEventType.Move,
            PointerType.Mouse,
            1,
            new Point(topBox.Left + rank1Local.X, topBox.Top + rank1Local.Y),
            PointerButtons.None,
            PointerButtons.None,
            KeyModifiers.None,
            TimeSpan.FromMilliseconds(16)));

        for (int i = 0; i < 28; i++)
        {
            clock.Advance(TimeSpan.FromMilliseconds(16));
            RunFrames(root);
        }

        Assert.NotNull(darkMain.ReadingItemId);
        Assert.True(darkMain.IsTooltipOpen);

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
