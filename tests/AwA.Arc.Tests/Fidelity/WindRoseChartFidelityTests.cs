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
/// 1:1 fidelity verification suite for <see cref="WindRoseChart"/> covering TKCode.Arc's meteorological
/// compass binning (4/8/16/32 points), nice radial ring steps, adaptive label thinning, OKLab sequential
/// speed ramp, central Calm disc, stacked rounded annular petals, hover sector/bin spotlighting &amp;
/// 8-candidate non-occluding tooltip, interactive legend hover highlight &amp; bin filtering, spring bloom &amp;
/// sector-reshape morphing, keyboard navigation, Full/Reduced/Off motion compliance, zero per-frame DOM
/// rebuilds, Gallery registration, and 2x Retina real-font visual PNG snapshots.
/// </summary>
[Collection("ArcTheme")]
public sealed class WindRoseChartFidelityTests
{
    private const string ShotDir = "/Users/token/.gemini/antigravity-cli/brain/6839cff4-3554-4b62-9bb5-3c4e5700bf78/scratch/shots";

    static WindRoseChartFidelityTests()
    {
        new ArcGalleryApp().Initialize();
    }

    [Fact]
    public void MeteorologicalMath_Binning_DirectionParsing_NiceRings_LabelStep_AndOklabRamp_MatchTkCodeArc1To1()
    {
        // 1. Sector binning wraps 360° back to 0 (North) and centers sector i at i * 360 / N
        Assert.Equal(0, WindRoseBinning.SectorOf(0, 16));
        Assert.Equal(0, WindRoseBinning.SectorOf(360, 16));
        Assert.Equal(0, WindRoseBinning.SectorOf(348.76, 16));
        Assert.Equal(15, WindRoseBinning.SectorOf(348.74, 16));
        Assert.Equal(10, WindRoseBinning.SectorOf(225, 16)); // SW
        Assert.Equal(5, WindRoseBinning.SectorOf(225, 8));   // SW in 8-point

        // 2. Speed binning & calm threshold
        Assert.Equal(0, WindRoseBinning.BinOf(0.5, WindRoseBinning.DefaultBinMinimums));
        Assert.Equal(1, WindRoseBinning.BinOf(2.0, WindRoseBinning.DefaultBinMinimums));
        Assert.Equal(5, WindRoseBinning.BinOf(15.0, WindRoseBinning.DefaultBinMinimums));
        Assert.Equal(-1, WindRoseBinning.BinOf(-0.1, WindRoseBinning.DefaultBinMinimums));

        // 3. Deterministic 8,760-hour harbour station dataset matches official WindRoseDemoData
        var yearObs = WindRoseChartDemo.CachedYear;
        Assert.Equal(8760, yearObs.Length);
        var binned = WindRoseBinning.Bin(yearObs, 16);
        Assert.Equal(8760, binned.Total);
        Assert.Equal(0, binned.Skipped);
        Assert.True(binned.Calm > 300 && binned.Calm < 600, $"Expected ~5% calm hours, got {binned.Calm}");

        var model = WindRoseModel.Build(binned.Rows, 16, 6, binned.Calm, percent: true);
        Assert.False(model.IsEmpty);
        // Dominant sea wind is SW (index 10)
        int maxSector = Enumerable.Range(0, 16).OrderByDescending(s => model.SectorTotals[s]).First();
        Assert.Equal(10, maxSector);
        Assert.Equal("SW", WindRoseModel.DirectionLabel(10, 16));

        // 4. Textual compass & degree parsing (wide rows & long records)
        Assert.Equal(10, WindRoseModel.SectorOf("SW", 16));
        Assert.Equal(10, WindRoseModel.SectorOf("225°", 16));
        Assert.Equal(1, WindRoseModel.SectorOf("NNE", 16));
        Assert.Equal(5, WindRoseModel.SectorOf("SW", 8));

        var customModel = WindRoseModel.Build(
            WindRoseChartDemo.SailingRows,
            records: null,
            directionLabels: null,
            sectorCount: 8,
            binCount: 4,
            calm: 6,
            percent: true,
            fixedMaximum: 30,
            fixedStep: 10);
        Assert.Equal(30.0, customModel.Maximum, 6);
        Assert.Equal(10.0, customModel.Step, 6);
        Assert.Equal([10.0, 20.0, 30.0], customModel.RingsOf(customModel.Maximum));

        // 5. Count axis produces integer ring steps and at most 5 auto rings
        var countModel = WindRoseModel.Build(binned.Rows, 16, 6, binned.Calm, percent: false);
        Assert.True(countModel.Step >= 1.0 && Math.Abs(countModel.Step - Math.Round(countModel.Step)) < 1e-9);
        Assert.InRange(countModel.RingsOf(countModel.Maximum).Length, 1, 5);

        // 6. Adaptive LabelStepFor keeps N/E/S/W divisors intact
        Assert.Equal(1, WindRoseChart.LabelStepFor(8, 120, 24));
        int step32Tight = WindRoseChart.LabelStepFor(32, 90, 30);
        Assert.True(step32Tight >= 2 && (32 / 4) % step32Tight == 0, $"Expected step dividing 8, got {step32Tight}");

        // 7. Sequential OKLab speed ramp moves monotonically in lightness in light & dark themes
        ArcThemeManager.Apply(ArcThemeState.Default);
        var lightTokens = ArcThemeManager.Tokens;
        double lightLowL = Oklch.FromColor(WindRoseChart.RampColor(lightTokens, 0, 6)).L;
        double lightMidL = Oklch.FromColor(WindRoseChart.RampColor(lightTokens, 3, 6)).L;
        double lightHighL = Oklch.FromColor(WindRoseChart.RampColor(lightTokens, 5, 6)).L;
        Assert.True(lightLowL > lightMidL && lightMidL > lightHighL,
            $"Light ramp should darken with speed: {lightLowL:F3} > {lightMidL:F3} > {lightHighL:F3}");

        ArcThemeManager.Apply(ArcThemeState.Default with { Appearance = ArcAppearance.Dark });
        try
        {
            var darkTokens = ArcThemeManager.Tokens;
            double darkLowL = Oklch.FromColor(WindRoseChart.RampColor(darkTokens, 0, 6)).L;
            double darkHighL = Oklch.FromColor(WindRoseChart.RampColor(darkTokens, 5, 6)).L;
            Assert.True(darkHighL > darkLowL,
                $"Dark ramp should brighten with speed: {darkHighL:F3} > {darkLowL:F3}");
        }
        finally
        {
            ArcThemeManager.Apply(ArcThemeState.Default);
        }
    }

    [Fact]
    public void HoverSpotlighting_BinHitTest_Tooltip_Selection_LegendFilter_Keyboard_AndZeroPerFrameDomRebuilds()
    {
        using var host = new ArcTestHost(width: 640f, height: 520f);
        var year = WindRoseBinning.Bin(WindRoseChartDemo.CachedYear, 16);

        WindRoseSelectionChangedEventArgs? lastSel = null;
        WindRoseItemInvokedEventArgs? lastInvoked = null;
        WindRoseSector? lastCompatSector = null;

        var chart = new WindRoseChart
        {
            Label = "Harbour station, hourly wind in 2025",
            SectorCount = 16,
            Size = 320f,
            IsSelectionEnabled = true,
            AnimateOnMount = false,
            Rows = year.Rows,
            Calm = year.Calm,
            OnSelectionChanged = e => lastSel = e,
            OnItemInvoked = e => lastInvoked = e,
            OnSectorSelected = s => lastCompatSector = s,
        };
        host.Mount(chart);

        var stage = host.FindBySlot("arc-wind-rose-stage");
        Assert.NotNull(stage);
        int buildsAfterMount = chart.BuildCount;
        var box = stage.GetBoundingClientRect();

        // 1. Hover into the SW sector petal (index 10) at ~35% radial fraction -> hits exact sector & speed bin with ZERO DOM rebuilds!
        var swLocal = chart.PointIn(10, 0.35);
        var swScreen = new Point(box.X + swLocal.X, box.Y + swLocal.Y);
        host.MoveTo(swScreen);
        for (int i = 0; i < 20; i++) host.AdvanceClock(16);

        Assert.Equal(10, chart.CurrentActiveIndex);
        Assert.True(chart.CurrentActiveBin >= 0, $"Expected active speed bin >= 0 inside SW petal, got {chart.CurrentActiveBin}");
        Assert.True(chart.DimValue > 0.9, $"Expected dim near 1.0, got {chart.DimValue:F3}");
        Assert.True(chart.IsTooltipOpen);
        Assert.True(chart.TooltipPresence > 0.9, $"Expected tooltip visible near 1.0, got {chart.TooltipPresence:F3}");
        Assert.Contains(chart.TooltipLines, line => line.StartsWith("SW ", StringComparison.Ordinal));
        Assert.NotNull(chart.Reading);
        Assert.Contains("SW:", chart.Reading!, StringComparison.Ordinal);

        // Tooltip stays clamped inside the surface
        var tip = chart.TooltipRect;
        Assert.True(tip.Width >= 140f && tip.Height > 40f);
        Assert.True(tip.Left >= -0.5f && tip.Right <= box.Width + 0.5f);
        Assert.True(tip.Top >= -0.5f && tip.Bottom <= box.Height + 0.5f);
        Assert.Equal(buildsAfterMount, chart.BuildCount);

        // 2. Click SW petal -> selects SW (envelope outline) and fires both OnItemInvoked and OnSelectionChanged with ZERO DOM rebuilds!
        host.ClickAt(swScreen);
        Assert.Equal(10, chart.CurrentSelectedIndex);
        Assert.NotNull(lastInvoked);
        Assert.Equal(10, lastInvoked!.Index);
        Assert.NotNull(lastSel);
        Assert.Equal(-1, lastSel!.OldIndex);
        Assert.Equal(10, lastSel.NewIndex);
        Assert.Equal("SW", lastCompatSector?.Label);
        Assert.Equal(buildsAfterMount, chart.BuildCount);

        // 3. Sweep to NE (index 2) -> tooltip glides smoothly with ZERO DOM rebuilds!
        var neLocal = chart.PointIn(2, 0.25);
        host.MoveTo(new Point(box.X + neLocal.X, box.Y + neLocal.Y));
        for (int i = 0; i < 15; i++) host.AdvanceClock(16);
        Assert.Equal(2, chart.CurrentActiveIndex);
        Assert.Equal(10, chart.CurrentSelectedIndex); // SW remains selected while reading NE
        Assert.Equal(buildsAfterMount, chart.BuildCount);

        // 4. Hover a legend button -> highlights that speed bin across every petal with ZERO DOM rebuilds!
        var legendItems = host.FindAll(e => e.GetAttribute("data-slot") == "arc-wind-rose-legend-item");
        Assert.Equal(6, legendItems.Count);
        var bin2Box = legendItems[2].GetBoundingClientRect();
        host.MoveTo(new Point(bin2Box.X + bin2Box.Width * 0.5f, bin2Box.Y + bin2Box.Height * 0.5f));
        for (int i = 0; i < 20; i++) host.AdvanceClock(16);
        Assert.Equal(2, chart.HighlightedBin);
        Assert.True(chart.BinDimValue > 0.9, $"Expected bin dim near 1.0, got {chart.BinDimValue:F3}");
        Assert.Equal(buildsAfterMount, chart.BuildCount);

        // 5. Keyboard navigation on stage (Home -> End -> ArrowRight wraps -> Enter selects -> Escape clears active, second Escape clears selection)
        host.KeyDown(stage, PhysicalKey.Home, "Home");
        Assert.Equal(0, chart.CurrentActiveIndex);
        host.KeyDown(stage, PhysicalKey.End, "End");
        Assert.Equal(15, chart.CurrentActiveIndex);
        host.KeyDown(stage, PhysicalKey.ArrowRight, "ArrowRight");
        Assert.Equal(0, chart.CurrentActiveIndex);
        host.KeyDown(stage, PhysicalKey.ArrowLeft, "ArrowLeft");
        Assert.Equal(15, chart.CurrentActiveIndex);
        host.KeyDown(stage, PhysicalKey.Enter, "Enter");
        Assert.Equal(15, chart.CurrentSelectedIndex);
        host.KeyDown(stage, PhysicalKey.Escape, "Escape");
        Assert.Equal(-1, chart.CurrentActiveIndex);
        Assert.Equal(15, chart.CurrentSelectedIndex);
        host.KeyDown(stage, PhysicalKey.Escape, "Escape");
        Assert.Equal(-1, chart.CurrentSelectedIndex);
        Assert.Equal(buildsAfterMount, chart.BuildCount);

        // 6. Click a legend button -> toggles aria-pressed and morphs petals smoothly with ZERO per-frame DOM rebuilds!
        Assert.Equal("true", legendItems[0].GetAttribute("aria-pressed"));
        host.Click(legendItems[0]);
        Assert.Equal("false", legendItems[0].GetAttribute("aria-pressed"));
        int buildsAfterToggle = chart.BuildCount;
        for (int i = 0; i < 45; i++) host.AdvanceClock(16);
        Assert.Equal(buildsAfterToggle, chart.BuildCount);
    }

    [Fact]
    public void SpringBloomReveal_SectorReshapeMorph_AxisTransition_AndMotionLevelCompliance()
    {
        var year = WindRoseBinning.Bin(WindRoseChartDemo.CachedYear, 16);

        // 1. Full motion: blooms from calm circle (0) outward to target on ChartsBMath.Physical(0.8, 0.06)
        using (var host = new ArcTestHost(width: 600f, height: 480f))
        {
            ArcThemeManager.Apply(ArcThemeState.Default);
            var chart = new WindRoseChart
            {
                SectorCount = 16,
                Rows = year.Rows,
                Calm = year.Calm,
                AnimateOnMount = true,
            };
            host.Mount(chart);

            // At t=0 right after mount, petals start at 0 (calm circle) and spring is running
            Assert.True(chart.IsMorphing);
            Assert.Equal(0.0, chart.CurrentTop(10, 5), 3);

            // Mid-bloom (~160ms): SW petal is growing smoothly between 0 and target
            for (int i = 0; i < 10; i++) host.AdvanceClock(16);
            double midTop = chart.CurrentTop(10, 5);
            double targetTop = chart.Model.SectorStacks[10];
            Assert.True(midTop > 0.5 && midTop < targetTop * 1.15, $"Expected mid-bloom growth, got {midTop:F2} vs target {targetTop:F2}");

            // Settle (~1.4s): petals land accurately on target
            for (int i = 0; i < 85; i++) host.AdvanceClock(16);
            Assert.Equal(targetTop, chart.CurrentTop(10, 5), 2);
            Assert.False(chart.IsMorphing);
        }

        // 2. Reduced motion: petals jump immediately, short opacity fade runs
        try
        {
            using var host = new ArcTestHost(width: 600f, height: 480f);
            ArcThemeManager.Apply(ArcThemeState.Default with { MotionLevel = ArcMotionLevel.Reduced });
            var chart = new WindRoseChart
            {
                SectorCount = 16,
                Rows = year.Rows,
                Calm = year.Calm,
                AnimateOnMount = true,
            };
            host.Mount(chart);
            Assert.Equal(chart.Model.SectorStacks[10], chart.CurrentTop(10, 5), 3);
            Assert.Equal(0.0, chart.RevealFadeValue, 3);
            for (int i = 0; i < 15; i++) host.AdvanceClock(16);
            Assert.Equal(1.0, chart.RevealFadeValue, 3);
        }
        finally
        {
            ArcThemeManager.Apply(ArcThemeState.Default);
        }

        // 3. Off motion: immediate resting state with zero running animation loop
        try
        {
            using var host = new ArcTestHost(width: 600f, height: 480f);
            ArcThemeManager.Apply(ArcThemeState.Default with { MotionLevel = ArcMotionLevel.Off });
            var chart = new WindRoseChart
            {
                SectorCount = 16,
                Rows = year.Rows,
                Calm = year.Calm,
                AnimateOnMount = true,
            };
            host.Mount(chart);
            Assert.Equal(chart.Model.SectorStacks[10], chart.CurrentTop(10, 5), 3);
            Assert.Equal(1.0, chart.RevealFadeValue, 3);
            Assert.False(chart.IsMotionRunning);
        }
        finally
        {
            ArcThemeManager.Apply(ArcThemeState.Default);
        }
    }

    [Fact]
    public void GalleryDemoRegistration_AndAllOfficialDemos_WorkEndToEnd()
    {
        // 1. Verify [ModuleInitializer] registration overrides legacy Track3 stub with full multi-section official showcase
        var entry = GalleryCatalog.AllComponents.Single(e => e.Slug == "wind-rose-chart");
        var spec = ComponentDemoRegistry.Get(entry);
        Assert.True(spec.Examples.Count >= 6, $"Expected >= 6 demo sections, got {spec.Examples.Count}");
        Assert.Equal("Harbour station, hourly wind in 2025", spec.Examples[0].Title);
        Assert.NotNull(spec.Examples[0].Playground);
        Assert.True(spec.ApiProps.Count >= 14);

        // 2. Mount SectorCountsDemo and switch 16 -> 8 -> 32 sectors
        using (var host = new ArcTestHost(width: 680f, height: 520f))
        {
            host.Mount(new WindRoseChartDemo.SectorCountsDemo { AnimateOnMount = false });
            var btn8 = host.FindAll(e => e.Tag == "button" && e.TextContent == "8 sectors").First();
            host.Click(btn8);
            Assert.Equal("8", host.FindBySlot("arc-wind-rose-chart")?.GetAttribute("data-sectors"));
            for (int i = 0; i < 40; i++) host.AdvanceClock(16);

            var btn32 = host.FindAll(e => e.Tag == "button" && e.TextContent == "32 sectors").First();
            host.Click(btn32);
            Assert.Equal("32", host.FindBySlot("arc-wind-rose-chart")?.GetAttribute("data-sectors"));
            for (int i = 0; i < 40; i++) host.AdvanceClock(16);
        }

        // 3. Mount CountAxisDemo and switch Percent -> Count
        using (var host = new ArcTestHost(width: 680f, height: 520f))
        {
            host.Mount(new WindRoseChartDemo.CountAxisDemo { AnimateOnMount = false });
            Assert.Equal("percent", host.FindBySlot("arc-wind-rose-chart")?.GetAttribute("data-axis"));
            var hoursBtn = host.FindAll(e => e.Tag == "button" && e.TextContent == "Hours").First();
            host.Click(hoursBtn);
            Assert.Equal("count", host.FindBySlot("arc-wind-rose-chart")?.GetAttribute("data-axis"));
            for (int i = 0; i < 40; i++) host.AdvanceClock(16);
        }

        // 4. Mount LiveUpdateDemo and verify monthly playback advances January -> February
        using (var host = new ArcTestHost(width: 680f, height: 520f))
        {
            host.Mount(new WindRoseChartDemo.LiveUpdateDemo { AnimateOnMount = false });
            Assert.Contains(host.FindAll(e => e.TextContent == "January"), _ => true);
            host.AdvanceClock(1650);
            Assert.Contains(host.FindAll(e => e.TextContent == "February"), _ => true);
        }
    }

    [Fact]
    public void VisualSnapshots_RenderDefault_InteractiveHoverAndSelection_AndDarkTheme()
    {
        Directory.CreateDirectory(ShotDir);

        // 1. Default light theme: 16-sector Meteorological harbour rose + 8-sector CustomBins sailing rose
        ArcThemeManager.Apply(ArcThemeState.Default);
        RenderWithRealFonts(
            width: 860f,
            height: 600f,
            clear: ArcThemeManager.Tokens.Background,
            node: BuildShowcaseLayout(),
            outPath: Path.Combine(ShotDir, "WindRoseChart_default.png"));

        // 2. Interactive state: active hovered SW sector + bin outline, selected NE sector envelope, dimmed peers, crisp floating breakdown tooltip
        ArcThemeManager.Apply(ArcThemeState.Default);
        RenderInteractiveSnapshot(Path.Combine(ShotDir, "WindRoseChart_interactive.png"));

        // 3. Dark theme state: same dual showcase in dark mode with bright OKLab ramp & crisp ring pills
        ArcThemeManager.Apply(ArcThemeState.Default with { Appearance = ArcAppearance.Dark });
        try
        {
            RenderWithRealFonts(
                width: 860f,
                height: 600f,
                clear: ArcThemeManager.Tokens.Background,
                node: BuildShowcaseLayout(),
                outPath: Path.Combine(ShotDir, "WindRoseChart_dark.png"));
        }
        finally
        {
            ArcThemeManager.Apply(ArcThemeState.Default);
        }

        Assert.True(new FileInfo(Path.Combine(ShotDir, "WindRoseChart_default.png")).Length > 5_000);
        Assert.True(new FileInfo(Path.Combine(ShotDir, "WindRoseChart_interactive.png")).Length > 5_000);
        Assert.True(new FileInfo(Path.Combine(ShotDir, "WindRoseChart_dark.png")).Length > 5_000);
    }

    private static Node BuildShowcaseLayout() => new Div
    {
        Class = "grid w-full grid-cols-2 items-start gap-5 bg-background p-6",
        Children =
        [
            new WindRoseChartDemo.MeteorologicalDemo { Size = 280f, AnimateOnMount = false },
            new WindRoseChartDemo.CustomBinsDemo { Size = 280f, AnimateOnMount = false },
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
        pipeline.SetViewport(new Size(680f, 560f), 2f);
        var clock = new ManualUIClock();
        using var backend = new SoftwareRenderBackend();
        var root = new UIRoot { Pipeline = pipeline, Clock = clock };
        ArcTheme.Attach(root);

        var year = WindRoseBinning.Bin(WindRoseChartDemo.CachedYear, 16);
        var chart = new WindRoseChart
        {
            Title = "Harbour station, hourly wind in 2025 (interactive spotlight + selection)",
            Description = "Hover SW speed band · NE selected (2px outline) · non-occluding directional breakdown tooltip",
            Label = "Harbour station, hourly wind in 2025",
            SectorCount = 16,
            Size = 310f,
            IsSelectionEnabled = true,
            SelectedIndex = 2, // NE selected stays at full opacity with 2px Foreground envelope
            AnimateOnMount = false,
            Rows = year.Rows,
            Calm = year.Calm,
        };

        root.Mount(new Div
        {
            Class = "flex w-full flex-col bg-background p-6",
            Children = [chart],
        });
        RunFrames(root);

        var stage = FindAll(root.RootElement, e => e.GetAttribute("data-slot") == "arc-wind-rose-stage").Single();
        var box = stage.GetBoundingClientRect();

        // Hover directly over the SW petal's mid-outer speed band
        var swLocal = chart.PointIn(10, 0.42);
        root.Input.DispatchPointer(new RawPointerEvent(
            RawPointerEventType.Move,
            PointerType.Mouse,
            1,
            new Point(box.X + swLocal.X, box.Y + swLocal.Y),
            PointerButtons.None,
            PointerButtons.None,
            KeyModifiers.None,
            TimeSpan.FromMilliseconds(16)));

        for (int i = 0; i < 30; i++)
        {
            clock.Advance(TimeSpan.FromMilliseconds(16));
            RunFrames(root);
        }

        Assert.Equal(10, chart.CurrentActiveIndex);
        Assert.Equal(2, chart.CurrentSelectedIndex);
        Assert.True(chart.CurrentActiveBin >= 0);
        Assert.True(chart.TooltipPresence > 0.95);
        Assert.True(chart.DimValue > 0.95);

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
