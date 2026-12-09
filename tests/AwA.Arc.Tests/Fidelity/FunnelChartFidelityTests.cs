using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using AwA.Arc.AdvancedCharts;
using AwA.Arc.Fonts;
using AwA.Arc.Gallery;
using AwA.Arc.Gallery.Catalog;
using AwA.Arc.Gallery.Demos.Components;
using AwA.Arc.Motion;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Imaging;
using AwAUI.Platform;
using AwAUI.Render;
using AwAUI.Text;
using AwAUI.UI;

namespace AwA.Arc.Tests.Fidelity;

/// <summary>
/// 1:1 fidelity verification suite for <see cref="FunnelChart"/> covering TKCode.Arc's monotonic
/// <see cref="FunnelModel"/>, gapped split &amp; isolated segment spring morphing, smoothstep plateau-to-plateau
/// S-curve geometry, zero-allocation 40-dot <see cref="FunnelFlowSim"/> drop-off stream, gliding column highlight,
/// floating swatch breakdown tooltip, rolling tabular readouts, Auto/Horizontal/Vertical orientation,
/// keyboard navigation, Reduced/Off motion compliance, zero per-frame DOM rebuilds, Gallery registration,
/// and 2x Retina real-font PNG snapshots.
/// </summary>
[Collection("ArcTheme")]
public sealed class FunnelChartFidelityTests
{
    private const string ShotDir = "/Users/token/.gemini/antigravity-cli/brain/6839cff4-3554-4b62-9bb5-3c4e5700bf78/scratch/shots";

    static FunnelChartFidelityTests()
    {
        new ArcGalleryApp().Initialize();
    }

    [Fact]
    public void FunnelModel_MonotonicClamping_RetentionDropOff_AndViewTargets_MatchTkCodeArc1To1()
    {
        // 1. Monotonic clamping: a later stage cannot exceed the prior stage (drop-off is never negative)
        var nonMono = new FunnelModel(
            [
                new FunnelStage("a", "Step A", 100),
                new FunnelStage("b", "Step B", 150),
                new FunnelStage("c", "Step C", 40),
            ],
            []);
        Assert.Equal(100.0, nonMono.CountAt("total", 0), 6);
        Assert.Equal(100.0, nonMono.CountAt("total", 1), 6);
        Assert.Equal(0.0, nonMono.DropOff("total", 1), 6);
        Assert.Equal(60.0, nonMono.DropOff("total", 2), 6);
        Assert.Equal(0.4, nonMono.FromFirst("total", 2), 6);
        Assert.Equal(0.6, nonMono.ExitChance(0, 2), 6);

        // 2. Official SignupFunnel model (5 stages x 3 segments)
        var model = new FunnelModel(FunnelChartDemo.SignupStages, FunnelChartDemo.SignupSegments);
        Assert.Equal(5, model.StageCount);
        Assert.Equal(3, model.LayerCount);
        Assert.Equal(3 * 5 * 2 + 1, model.SpringLength);

        // Stage 0 total = 5200 + 3100 + 1540 = 9840; stage 1 total = 3120 + 1420 + 1110 = 5650
        Assert.Equal(9840.0, model.CountAt("total", 0), 6);
        Assert.Equal(5650.0, model.CountAt("total", 1), 6);
        Assert.Equal(4190.0, model.DropOff("total", 1), 6);
        Assert.Equal(5650.0 / 9840.0, model.FromPrevious("total", 1), 6);
        Assert.Equal(838.0 / 9840.0, model.FromFirst("total", 4), 6);

        // ResolveView rules
        Assert.Equal("total", model.ResolveView(null));
        Assert.Equal("total", model.ResolveView("unknown"));
        Assert.Equal("split", model.ResolveView("split"));
        Assert.Equal("friends", model.ResolveView("friends"));
        Assert.Equal(2, model.IsolatedLayer("friends"));

        // 3. FillTargets: Total (contiguous, SplitAmount == 0, total thickness == 1.0 at stage 0)
        var target = new double[model.SpringLength];
        model.FillTargets(target, "total", gap: 0.03);
        Assert.Equal(0.0, target[^1], 8);
        double totalThick0 = 0.0;
        for (int k = 0; k < 3; k++)
        {
            int idx = FunnelModel.SpringIndex(k, 0, 5);
            totalThick0 += target[idx + 1] - target[idx];
            if (k > 0)
            {
                int prevIdx = FunnelModel.SpringIndex(k - 1, 0, 5);
                Assert.Equal(target[prevIdx + 1], target[idx], 8); // zero gap in total view
            }
        }
        Assert.Equal(1.0, totalThick0, 6);

        // 4. FillTargets: Split (exact 0.03 gap between adjacent bands, SplitAmount == 1)
        model.FillTargets(target, "split", gap: 0.03);
        Assert.Equal(1.0, target[^1], 8);
        int i0 = FunnelModel.SpringIndex(0, 0, 5);
        int i1 = FunnelModel.SpringIndex(1, 0, 5);
        int i2 = FunnelModel.SpringIndex(2, 0, 5);
        Assert.Equal(0.03, target[i1] - target[i0 + 1], 8);
        Assert.Equal(0.03, target[i2] - target[i1 + 1], 8);

        // 5. FillTargets: Isolated "friends" (layer 2 spans [-0.5, +0.5], layers 0 & 1 collapse to [0, 0])
        model.FillTargets(target, "friends", gap: 0.03);
        Assert.Equal(1.0, target[^1], 8);
        Assert.Equal(0.0, target[i0 + 1] - target[i0], 8);
        Assert.Equal(0.0, target[i1 + 1] - target[i1], 8);
        Assert.Equal(-0.5, target[i2], 8);
        Assert.Equal(0.5, target[i2 + 1], 8);

        // 6. Smoothstep S-curve edge evaluation: flat across plateau around stage center, exact midpoint at boundary
        FunnelChart.EvaluateEdges(target, 5, 2, along: 0.5, out double low0, out double high0);
        FunnelChart.EvaluateEdges(target, 5, 2, along: 0.65, out double low0b, out double high0b);
        Assert.Equal(low0, low0b, 8);
        Assert.Equal(high0, high0b, 8);
        FunnelChart.EvaluateEdges(target, 5, 2, along: 1.5, out double low1, out double high1);
        FunnelChart.EvaluateEdges(target, 5, 2, along: 1.0, out double lowMid, out double highMid);
        Assert.Equal((low0 + low1) * 0.5, lowMid, 6);
        Assert.Equal((high0 + high1) * 0.5, highMid, 6);

        // 7. FunnelFlowSim warms up deterministically and maintains live dots
        var sim = new FunnelFlowSim(seed: 7);
        sim.SetModel(model, "total");
        sim.WarmUp();
        Assert.True(sim.AliveCount >= 15, $"Expected warmed-up dot stream, got {sim.AliveCount}");
    }

    [Fact]
    public void HoverHighlight_Tooltip_KeyboardNavigation_RollingMorph_AndZeroPerFrameDomRebuilds()
    {
        ArcThemeManager.Apply(ArcThemeState.Default);
        using var host = new ArcTestHost(width: 760f, height: 420f);

        FunnelActiveIndexChangedEventArgs? lastActive = null;
        FunnelStage? clickedStage = null;

        var chart = new FunnelChart
        {
            Label = "Quillpad signups this quarter",
            Segments = FunnelChartDemo.SignupSegments,
            Stages = FunnelChartDemo.SignupStages,
            OnActiveIndexChanged = e => lastActive = e,
            OnStageClick = s => clickedStage = s,
        };
        host.Mount(chart);

        var surface = host.FindBySlot("arc-funnel-surface");
        var plot = host.FindBySlot("arc-funnel-plot");
        Assert.NotNull(surface);
        Assert.NotNull(plot);
        Assert.Equal(5, host.FindAllBySlot("arc-funnel-stage").Count);
        Assert.Equal("9,840", chart.CountText(0));
        Assert.Equal("100%", chart.RateText(0));
        Assert.Equal(string.Empty, chart.DropText(0));
        Assert.Equal("5,650", chart.CountText(1));
        Assert.Equal("57%", chart.RateText(1));
        Assert.Equal("\u2193 4,190", chart.DropText(1));

        int buildsAfterMount = chart.BuildCount;
        var box = surface.GetBoundingClientRect();
        float colW = box.Width / 5f;

        // 1. Hover stage 1 -> activates highlight & floating tooltip with ZERO DOM rebuilds!
        host.MoveTo(new Point(box.X + colW * 1.5f, box.Y + 180f));
        for (int i = 0; i < 20; i++) host.AdvanceClock(16);

        Assert.Equal(1, chart.CurrentActiveIndex);
        Assert.NotNull(lastActive);
        Assert.Equal(1, lastActive.Index);
        Assert.Equal(5650.0, lastActive.Count, 6);
        Assert.True(chart.IsTooltipOpen);
        Assert.NotNull(chart.TooltipBox);
        Assert.True(chart.TooltipPresence > 0.95);
        Assert.True(chart.HighlightOpacity > 0.95);
        Assert.Equal(buildsAfterMount, chart.BuildCount);

        // 2. Scrub to stage 4 -> tooltip flips left of final column and stays inside chart, ZERO DOM rebuilds!
        host.MoveTo(new Point(box.X + colW * 4.5f, box.Y + 180f));
        for (int i = 0; i < 25; i++) host.AdvanceClock(16);
        Assert.Equal(4, chart.CurrentActiveIndex);
        var tip4 = chart.TooltipBox!.Value;
        Assert.True(tip4.Left >= 0f && tip4.Right <= box.Width + 0.5f, $"Tooltip escaped chart width: {tip4}");
        Assert.True(tip4.Right <= colW * 4f + 0.5f, $"Expected tooltip flipped left of last column, got {tip4}");
        Assert.Equal(buildsAfterMount, chart.BuildCount);

        // 3. Keyboard navigation (Home / ArrowRight / ArrowDown / ArrowLeft / End / Enter / Escape) — ZERO DOM rebuilds!
        host.KeyDown(plot, PhysicalKey.Home, "Home");
        Assert.Equal(0, chart.CurrentActiveIndex);
        host.KeyDown(plot, PhysicalKey.ArrowRight, "ArrowRight");
        Assert.Equal(1, chart.CurrentActiveIndex);
        host.KeyDown(plot, PhysicalKey.ArrowDown, "ArrowDown");
        Assert.Equal(2, chart.CurrentActiveIndex);
        host.KeyDown(plot, PhysicalKey.ArrowLeft, "ArrowLeft");
        Assert.Equal(1, chart.CurrentActiveIndex);
        host.KeyDown(plot, PhysicalKey.End, "End");
        Assert.Equal(4, chart.CurrentActiveIndex);
        host.KeyDown(plot, PhysicalKey.Enter, "Enter");
        Assert.Equal("invite", clickedStage?.Key);
        host.KeyDown(plot, PhysicalKey.Escape, "Escape");
        for (int i = 0; i < 16; i++) host.AdvanceClock(16);
        Assert.Null(chart.CurrentActiveIndex);
        Assert.False(chart.IsTooltipOpen);
        Assert.Equal(buildsAfterMount, chart.BuildCount);

        // 4. View morphing (Total -> Split -> Friends) runs on closed-form springs with ZERO DOM rebuilds!
        chart.SetView("split");
        Assert.True(chart.IsMorphing);
        for (int i = 0; i < 4; i++) host.AdvanceClock(16);
        Assert.True(chart.SplitAmount > 0.05 && chart.SplitAmount < 0.99, $"Expected mid-flight SplitAmount, got {chart.SplitAmount:F3}");
        for (int i = 0; i < 70; i++) host.AdvanceClock(16);
        Assert.Equal(1.0, chart.SplitAmount, 2);
        Assert.True(chart.LayerGap(0, 0) > 0.015, $"Expected visible split gap, got {chart.LayerGap(0, 0):F4}");

        chart.SetView("friends");
        for (int i = 0; i < 70; i++) host.AdvanceClock(16);
        Assert.Equal("1,540", chart.CountText(0));
        Assert.Equal("1,110", chart.CountText(1));
        Assert.Equal(1.0, chart.LayerThickness(2, 0), 2);
        Assert.Equal(0.0, chart.LayerThickness(0, 0), 2);
        Assert.Equal(buildsAfterMount, chart.BuildCount);
    }

    [Fact]
    public void AutoVerticalOrientation_ReducedMotion_AnimateReveal_AndGalleryRegistration_WorkEndToEnd()
    {
        // 1. Verify Gallery registration via [ModuleInitializer]
        var entry = GalleryCatalog.AllComponents.Single(e => e.Slug == "funnel-chart");
        var spec = ComponentDemoRegistry.Get(entry);
        Assert.Equal(3, spec.Examples.Count);
        Assert.Equal("Signup funnel", spec.Examples[0].Title);
        Assert.Equal("Single series", spec.Examples[1].Title);
        Assert.Equal("Vertical orientation", spec.Examples[2].Title);
        Assert.NotNull(spec.Examples[0].Playground);
        Assert.True(spec.ApiProps.Count >= 14);

        // 2. Orientation.Auto switches to vertical below 420px
        using (var narrowHost = new ArcTestHost(width: 360f, height: 600f))
        {
            var narrowChart = new FunnelChart
            {
                Label = "Responsive funnel",
                Orientation = FunnelOrientation.Auto,
                Stages = FunnelChartDemo.HelpChatStages,
            };
            narrowHost.Mount(narrowChart);
            Assert.True(narrowChart.IsVertical, "Expected Auto orientation to switch to Vertical below 420px.");
        }

        // 3. AnimateReveal swells smoothly under Full motion; Reduced & Off snap immediately with flow off
        ArcThemeManager.Apply(ArcThemeState.Default with { MotionLevel = ArcMotionLevel.Full });
        using (var fullHost = new ArcTestHost(width: 680f, height: 380f))
        {
            var revealChart = new FunnelChart
            {
                Label = "Reveal test",
                AnimateReveal = true,
                Stages = FunnelChartDemo.HelpChatStages,
            };
            fullHost.Mount(revealChart);
            Assert.True(revealChart.IsMorphing);
            Assert.True(revealChart.LayerThickness(0, 0) < 0.25, "Expected reveal to begin near center line.");
            for (int i = 0; i < 80; i++) fullHost.AdvanceClock(16);
            Assert.Equal(1.0, revealChart.LayerThickness(0, 0), 2);
            Assert.True(revealChart.IsFlowRunning);
        }

        ArcThemeManager.Apply(ArcThemeState.Default with { MotionLevel = ArcMotionLevel.Reduced });
        try
        {
            using var reducedHost = new ArcTestHost(width: 680f, height: 380f, resetTheme: false);
            var reducedChart = new FunnelChart
            {
                Label = "Reduced motion test",
                AnimateReveal = true,
                Segments = FunnelChartDemo.SignupSegments,
                Stages = FunnelChartDemo.SignupStages,
            };
            reducedHost.Mount(reducedChart);
            Assert.Equal(1.0, reducedChart.LayerThickness(0, 0) + reducedChart.LayerThickness(1, 0) + reducedChart.LayerThickness(2, 0), 2);
            Assert.False(reducedChart.IsFlowRunning, "Flow dots must stay off under Reduced motion.");

            reducedChart.SetView("split");
            Assert.False(reducedChart.IsMorphing, "Band morph must snap instantly under Reduced motion.");
            Assert.Equal(1.0, reducedChart.SplitAmount, 4);

            // Also verify Off motion snaps & keeps flow off
            ArcThemeManager.Apply(ArcThemeState.Default with { MotionLevel = ArcMotionLevel.Off });
            using var offHost = new ArcTestHost(width: 680f, height: 380f, resetTheme: false);
            var offChart = new FunnelChart
            {
                Label = "Off motion test",
                AnimateReveal = true,
                Segments = FunnelChartDemo.SignupSegments,
                Stages = FunnelChartDemo.SignupStages,
            };
            offHost.Mount(offChart);
            Assert.False(offChart.IsFlowRunning, "Flow dots must stay off under Off motion.");
            offChart.SetView("search");
            Assert.False(offChart.IsMorphing, "Band morph must snap instantly under Off motion.");
            Assert.Equal(1.0, offChart.LayerThickness(0, 0), 2);
        }
        finally
        {
            ArcThemeManager.Apply(ArcThemeState.Default);
        }

        // 4. Mount official SignupFunnelShowcase and toggle SegmentedControl views
        using (var demoHost = new ArcTestHost(width: 760f, height: 480f))
        {
            demoHost.Mount(new FunnelChartDemo.SignupFunnelShowcase());
            var splitBtn = demoHost.FindAll(e => e.Tag == "button" && e.TextContent == "Split").First();
            demoHost.Click(splitBtn);
            for (int i = 0; i < 50; i++) demoHost.AdvanceClock(16);
            Assert.Equal("split", demoHost.FindBySlot("arc-funnel-chart")?.GetAttribute("data-view"));

            var friendsBtn = demoHost.FindAll(e => e.Tag == "button" && e.TextContent == "Friends").First();
            demoHost.Click(friendsBtn);
            for (int i = 0; i < 50; i++) demoHost.AdvanceClock(16);
            Assert.Equal("friends", demoHost.FindBySlot("arc-funnel-chart")?.GetAttribute("data-view"));

            using var bmp = demoHost.RenderBitmap();
            Assert.True(ArcTestHost.CountNonColorPixels(bmp, Color.White) > 5000);
        }
    }

    [Fact]
    public void VisualSnapshots_RenderDefault_InteractiveSplitTooltip_AndDarkTheme()
    {
        Directory.CreateDirectory(ShotDir);

        // 1. Default light theme: official SignupFunnel (Total with flowing dots) + SingleSeries ("chats") + Vertical orientation
        ArcThemeManager.Apply(ArcThemeState.Default);
        RenderWithRealFonts(
            width: 780f,
            height: 820f,
            clear: ArcThemeManager.Tokens.Background,
            node: BuildDefaultShowcase(),
            outPath: Path.Combine(ShotDir, "FunnelChart_default.png"));

        // 2. Interactive state: SignupFunnel in Split view (Search/Ads/Friends gapped bands + colored dots + active hover highlight + full swatch tooltip!)
        ArcThemeManager.Apply(ArcThemeState.Default);
        RenderInteractiveSnapshot(
            isDark: false,
            outPath: Path.Combine(ShotDir, "FunnelChart_interactive.png"));

        // 3. Dark theme state: Split view with active hover highlight & floating tooltip + SingleSeries in dark mode
        ArcThemeManager.Apply(ArcThemeState.Default with { Appearance = ArcAppearance.Dark });
        try
        {
            RenderInteractiveSnapshot(
                isDark: true,
                outPath: Path.Combine(ShotDir, "FunnelChart_dark.png"));
        }
        finally
        {
            ArcThemeManager.Apply(ArcThemeState.Default);
        }

        Assert.True(new FileInfo(Path.Combine(ShotDir, "FunnelChart_default.png")).Length > 5_000);
        Assert.True(new FileInfo(Path.Combine(ShotDir, "FunnelChart_interactive.png")).Length > 5_000);
        Assert.True(new FileInfo(Path.Combine(ShotDir, "FunnelChart_dark.png")).Length > 5_000);
    }

    private static Node BuildDefaultShowcase() => new Div
    {
        Class = "flex w-full flex-col gap-5 bg-background p-6",
        Children =
        [
            new FunnelChartDemo.SignupFunnelShowcase(),
            new Div
            {
                Class = "w-full rounded-panel border border-border bg-surface p-6",
                Children =
                [
                    new FunnelChart
                    {
                        Label = "Help chat outcomes in June",
                        Unit = "chats",
                        BandHeight = 160f,
                        Stages = FunnelChartDemo.HelpChatStages,
                    },
                ],
            },
        ],
    };

    private static void RenderInteractiveSnapshot(bool isDark, string outPath)
    {
        var fonts = new FontCollection();
        fonts.UseArcFonts();
        fonts.SetGenericFamily("sans-serif", "Geist");
        var textEngine = new DefaultTextEngine(fonts);

        ArcControls.Register();
        ArcTheme.Register();
        float height = isDark ? 930f : 476f;
        var pipeline = new RenderPipeline(textEngine) { IncludeAppStyleSheets = true };
        pipeline.SetViewport(new Size(780f, height), 2f);
        var clock = new ManualUIClock();
        using var backend = new SoftwareRenderBackend();
        var root = new UIRoot { Pipeline = pipeline, Clock = clock };
        ArcTheme.Attach(root);

        var splitShowcase = new FunnelChartDemo.SignupFunnelShowcase { InitialView = "split" };
        var rootChildren = new NodeList { splitShowcase };
        if (isDark)
        {
            rootChildren.Add(new Div
            {
                Class = "flex w-full justify-center rounded-panel border border-border bg-surface p-6",
                Children =
                [
                    new FunnelChart
                    {
                        Label = "Pottery course completion",
                        Orientation = FunnelOrientation.Vertical,
                        IsFlowEnabled = false,
                        Width = 420f,
                        VerticalRowHeight = 76f,
                        Stages = FunnelChartDemo.PotteryCourseStages,
                    },
                ],
            });
        }

        root.Mount(new Div
        {
            Class = "flex w-full flex-col gap-5 bg-background p-6",
            Children = rootChildren,
        });
        RunFrames(root);

        // Advance flow a few frames so dots are mid-stream, then hover stage 1 ("Created an account")
        for (int i = 0; i < 6; i++)
        {
            clock.Advance(TimeSpan.FromMilliseconds(16));
            RunFrames(root);
        }

        var surface = FindAll(root.RootElement, e => e.GetAttribute("data-slot") == "arc-funnel-surface").First();
        var box = surface.GetBoundingClientRect();
        float colW = box.Width / 5f;
        float hoverX = box.X + colW * 1.5f;
        float hoverY = box.Y + 200f;

        root.Input.DispatchPointer(new RawPointerEvent(
            RawPointerEventType.Move,
            PointerType.Mouse,
            1,
            new Point(hoverX, hoverY),
            PointerButtons.None,
            PointerButtons.None,
            KeyModifiers.None,
            TimeSpan.FromMilliseconds(120)));

        for (int i = 0; i < 25; i++)
        {
            clock.Advance(TimeSpan.FromMilliseconds(16));
            RunFrames(root);
        }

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

        for (int i = 0; i < 8; i++)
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
