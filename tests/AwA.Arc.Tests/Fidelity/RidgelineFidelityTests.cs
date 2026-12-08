using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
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
/// 1:1 fidelity verification suite for <see cref="Ridgeline"/> covering TKCode.Arc Gaussian KDE math,
/// per-series Silverman bandwidth, nice domain rounding, front-most overlapping ridge picking,
/// elevated lens ridge with Q1–Q3 middle-half highlight, non-hovered ridge dimming to 0.38,
/// keyboard navigation (↑/↓/←/→/Home/End/Escape), Zurich↔Lisbon 0.7s spring morphing,
/// zero per-frame DOM rebuilds, Gallery demo registration, and real-font 2x Retina PNG visual snapshots.
/// </summary>
[Collection("ArcTheme")]
public sealed class RidgelineFidelityTests
{
    private const string ShotDir = "/Users/token/.gemini/antigravity-cli/brain/6839cff4-3554-4b62-9bb5-3c4e5700bf78/scratch/shots";

    static RidgelineFidelityTests()
    {
        new ArcGalleryApp().Initialize();
    }

    [Fact]
    public void GaussianKde_SilvermanBandwidth_NiceStep_AndFormatting_MatchTkCodeArc1To1()
    {
        double[] values = [3.1, 4.5, 5.2, 6.0, 6.4, 7.1, 7.8, 8.2, 9.0, 10.4, 11.2, 12.5];
        var stats = RidgelineStats.Of(values);

        Assert.Equal(12, stats.Count);
        Assert.Equal(3.1, stats.Min, 6);
        Assert.Equal(12.5, stats.Max, 6);
        Assert.Equal(7.45, stats.Median, 4);
        Assert.True(stats.Q1 < stats.Median && stats.Median < stats.Q3);

        // Exact Silverman formula: 0.9 * min(sd, IQR/1.34) * n^(-0.2)
        double mean = values.Average();
        double sd = Math.Sqrt(values.Sum(v => (v - mean) * (v - mean)) / (values.Length - 1));
        double iqrSpread = (stats.Q3 - stats.Q1) / 1.34;
        double expectedBw = 0.9 * Math.Min(sd, iqrSpread) * Math.Pow(values.Length, -0.2);
        Assert.Equal(expectedBw, stats.SilvermanBandwidth(), 10);

        // 96-point Gaussian KDE integrates close to 1.0 over wide support
        double[] xs = new double[RidgelineMath.Samples];
        double[] ys = new double[RidgelineMath.Samples];
        double lo = stats.Min - 4.0 * expectedBw;
        double hi = stats.Max + 4.0 * expectedBw;
        stats.SampleDensity(lo, hi, expectedBw, xs, ys);
        double dx = (hi - lo) / (RidgelineMath.Samples - 1);
        double area = ys.Sum() * dx;
        Assert.InRange(area, 0.95, 1.05);
        Assert.All(ys, y => Assert.True(y >= 0.0));

        // NiceStep 1/2/5 * 10^n
        Assert.Equal(5.0, RidgelineMath.NiceStep(40.0, 7));
        Assert.Equal(10.0, RidgelineMath.NiceStep(40.0, 4));
        Assert.Equal(50.0, RidgelineMath.NiceStep(260.0, 5));

        // True Unicode minus sign and unit suffix
        Assert.Equal("−5°C", RidgelineMath.FormatValue(-5, null, "°C"));
        Assert.Equal("0°C", RidgelineMath.FormatValue(-0.0, null, "°C"));
        Assert.Equal("1,250.5 ms", RidgelineMath.FormatValue(1250.5, null, " ms"));
        Assert.Equal("50%", RidgelineMath.Percent(0.5));
    }

    [Fact]
    public void HoverLift_Dimming_KeyboardNavigation_AndZeroDomRebuilds_Work1To1()
    {
        using var host = new ArcTestHost(width: 620f, height: 560f);
        string? lastActiveId = null;
        int callbackCount = 0;

        var chart = new Ridgeline
        {
            Label = "Daily highs in Zurich",
            Unit = "°C",
            DomainMinimum = -5,
            DomainMaximum = 35,
            Series = RidgelineDemo.ZurichHighs,
            OnActiveChanged = (id, _) =>
            {
                lastActiveId = id;
                callbackCount++;
            },
        };

        host.Mount(chart);
        int buildsAfterMount = chart.BuildCount;
        Assert.Equal((-5.0, 35.0), chart.Domain);
        Assert.Contains("Daily highs in Zurich", chart.Summary, StringComparison.Ordinal);

        var surface = host.FindBySlot("arc-ridgeline-surface");
        Assert.NotNull(surface);
        var box = surface.GetBoundingClientRect();

        // Hover over July (row index 6, median ~25°C -> frac 30/40 = 0.75 across plot)
        double top = Math.Ceiling((2.4 - 1.0) * 30.0) + 6.0 + 8.0; // 56
        float hoverX = box.Left + 52f + (box.Width - 56f) * 0.75f;
        float hoverY = box.Top + (float)(top + 6.5 * 30.0);
        host.MoveTo(new Point(hoverX, hoverY));

        Assert.NotNull(chart.CurrentActiveId);
        Assert.NotNull(chart.CursorValue);
        Assert.NotNull(chart.Reading);
        Assert.Contains("at or below", chart.Reading, StringComparison.Ordinal);
        Assert.Equal(chart.CurrentActiveId, lastActiveId);
        Assert.True(callbackCount >= 1);

        // Step clock to settle lift, dimming, and tooltip presence springs — ZERO DOM rebuilds!
        for (int i = 0; i < 45; i++)
        {
            host.AdvanceClock(16);
        }

        Assert.Equal(buildsAfterMount, chart.BuildCount);
        string liftedId = chart.CurrentActiveId!;
        Assert.InRange(chart.LensLiftProgress, 0.95, 1.02);
        Assert.InRange(chart.LensOpacityValue, 0.98, 1.0);
        Assert.InRange(chart.TooltipPresenceValue, 0.98, 1.0);
        Assert.InRange(chart.RidgeOpacityOf(liftedId), 0.0, 0.02);

        // Non-hovered ridges dim to exactly 0.38
        string otherId = liftedId == "jan" ? "dec" : "jan";
        Assert.InRange(chart.RidgeOpacityOf(otherId), 0.36, 0.40);

        // Keyboard navigation: Home -> Jan, ArrowDown -> Feb, ArrowRight -> nudges cursor, Escape -> clears
        host.KeyDown(surface, PhysicalKey.Home, "Home");
        Assert.Equal("jan", chart.CurrentActiveId);

        host.KeyDown(surface, PhysicalKey.ArrowDown, "ArrowDown");
        Assert.Equal("feb", chart.CurrentActiveId);

        double beforeCursor = chart.CursorValue!.Value;
        host.KeyDown(surface, PhysicalKey.ArrowRight, "ArrowRight");
        Assert.True(chart.CursorValue!.Value > beforeCursor, "ArrowRight should nudge cursor right by one tick step.");

        host.KeyDown(surface, PhysicalKey.End, "End");
        Assert.Equal("dec", chart.CurrentActiveId);

        host.KeyDown(surface, PhysicalKey.Escape, "Escape");
        Assert.Null(chart.CurrentActiveId);
        Assert.Null(chart.CursorValue);

        for (int i = 0; i < 45; i++)
        {
            host.AdvanceClock(16);
        }

        // Everything settled back to rest with ZERO DOM rebuilds!
        Assert.Equal(buildsAfterMount, chart.BuildCount);
        Assert.InRange(chart.LensOpacityValue, 0.0, 0.02);
        Assert.InRange(chart.RidgeOpacityOf("jan"), 0.98, 1.0);
    }

    [Fact]
    public void DatasetMorphing_AndGalleryDemoRegistration_WorkEndToEnd()
    {
        var entry = GalleryCatalog.AllComponents.Single(e => e.Slug == "ridgeline");
        var spec = ComponentDemoRegistry.Get(entry);
        Assert.True(spec.Examples.Count >= 3);
        Assert.Equal("Distributions by month", spec.Examples[0].Title);
        Assert.Equal("Untinted", spec.Examples[1].Title);
        Assert.NotNull(spec.Examples[0].Playground);
        Assert.True(spec.ApiProps.Count >= 12);

        // Mount DistributionsByMonthDemo and switch Zurich -> Lisbon to verify smooth spring morphing
        using var host = new ArcTestHost(width: 640f, height: 600f);
        host.Mount(new RidgelineDemo.DistributionsByMonthDemo());

        var surface = host.FindBySlot("arc-ridgeline-surface");
        Assert.NotNull(surface);
        Assert.Equal("Daily highs in Zurich", surface.GetAttribute("aria-label"));

        var lisbonBtn = host.FindAll(e => e.Tag == "button" && e.TextContent == "Lisbon").First();
        host.Click(lisbonBtn);

        surface = host.FindBySlot("arc-ridgeline-surface");
        Assert.NotNull(surface);
        Assert.Equal("Daily highs in Lisbon", surface.GetAttribute("aria-label"));

        // Step the 0.7s morph spring to completion and confirm crisp render
        for (int i = 0; i < 65; i++)
        {
            host.AdvanceClock(16);
        }
        using var bmp = host.RenderBitmap();
        Assert.True(ArcTestHost.CountNonColorPixels(bmp, Color.White) > 5_000);
    }

    [Fact]
    public void VisualSnapshots_RenderDefault_Interactive_AndDarkTheme()
    {
        Directory.CreateDirectory(ShotDir);

        // 1. Default light theme: Zurich 12-month tinted ridgeline + Untinted regional bimodal latency ridgeline
        ArcThemeManager.Apply(ArcThemeState.Default);
        RenderWithRealFonts(
            width: 640f,
            height: 820f,
            clear: ArcThemeManager.Tokens.Background,
            node: new Div
            {
                Class = "flex w-full flex-col items-center gap-6 bg-background p-6",
                Children =
                [
                    new RidgelineDemo.DistributionsByMonthDemo(),
                    new RidgelineDemo.UntintedDemo(),
                ],
            },
            outPath: Path.Combine(ShotDir, "Ridgeline_default.png"));

        // 2. Interactive state: July ridge lifted into lens with Q1–Q3 middle-half highlight,
        //    non-hovered ridges dimmed to 0.38, vertical cursor line, and floating readout tooltip!
        ArcThemeManager.Apply(ArcThemeState.Default);
        RenderInteractiveSnapshot(Path.Combine(ShotDir, "Ridgeline_interactive.png"));

        // 3. Dark theme state: Zurich tinted ridgeline (with lifted August ridge + tooltip) + Untinted demo in dark mode
        ArcThemeManager.Apply(ArcThemeState.Default with { Appearance = ArcAppearance.Dark });
        try
        {
            RenderDarkSnapshot(Path.Combine(ShotDir, "Ridgeline_dark.png"));
        }
        finally
        {
            ArcThemeManager.Apply(ArcThemeState.Default);
        }

        Assert.True(new FileInfo(Path.Combine(ShotDir, "Ridgeline_default.png")).Length > 5_000);
        Assert.True(new FileInfo(Path.Combine(ShotDir, "Ridgeline_interactive.png")).Length > 5_000);
        Assert.True(new FileInfo(Path.Combine(ShotDir, "Ridgeline_dark.png")).Length > 5_000);
    }

    private static void RenderInteractiveSnapshot(string outPath)
    {
        var fonts = new FontCollection();
        fonts.UseArcFonts();
        fonts.SetGenericFamily("sans-serif", "Geist");
        var textEngine = new DefaultTextEngine(fonts);

        ArcControls.Register();
        ArcTheme.Register();
        var pipeline = new RenderPipeline(textEngine) { IncludeAppStyleSheets = true };
        pipeline.SetViewport(new Size(640f, 560f), 2f);
        var clock = new ManualUIClock();
        using var backend = new SoftwareRenderBackend();
        var root = new UIRoot { Pipeline = pipeline, Clock = clock };
        ArcTheme.Attach(root);

        var chart = new Ridgeline
        {
            Label = "Daily highs in Zurich",
            Unit = "°C",
            DomainMinimum = -5,
            DomainMaximum = 35,
            Series = RidgelineDemo.ZurichHighs,
        };

        root.Mount(new Div
        {
            Class = "flex w-full flex-col items-center bg-background p-6",
            Children =
            [
                new Div
                {
                    Class = "flex w-full max-w-[580px] flex-col rounded-panel border border-border bg-surface p-5",
                    Children = [chart],
                },
            ],
        });
        RunFrames(root);

        var surface = FindAll(root.RootElement, e => e.GetAttribute("data-slot") == "arc-ridgeline-surface").First();
        var box = surface.GetBoundingClientRect();

        // Hover directly on July's warm peak (~25°C, row index 6) so the lens lifts, middle half highlights,
        // neighbor ridges dim to 0.38, cursor line cuts vertically, and tooltip floats cleanly to the left!
        double top = Math.Ceiling((2.4 - 1.0) * 30.0) + 6.0 + 8.0;
        float hoverX = box.Left + 52f + (box.Width - 56f) * 0.74f;
        float hoverY = box.Top + (float)(top + 6.6 * 30.0);

        root.Input.DispatchPointer(new RawPointerEvent(
            RawPointerEventType.Move, PointerType.Mouse, 1,
            new Point(hoverX, hoverY),
            PointerButtons.None, PointerButtons.None, KeyModifiers.None,
            TimeSpan.FromMilliseconds(16)));

        for (int i = 0; i < 45; i++)
        {
            clock.Advance(TimeSpan.FromMilliseconds(16));
            RunFrames(root);
        }

        Assert.NotNull(chart.CurrentActiveId);
        Assert.True(chart.LensLiftProgress > 0.95);
        Assert.True(chart.TooltipPresenceValue > 0.95);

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
        pipeline.SetViewport(new Size(640f, 800f), 2f);
        var clock = new ManualUIClock();
        using var backend = new SoftwareRenderBackend();
        var root = new UIRoot { Pipeline = pipeline, Clock = clock };
        ArcTheme.Attach(root);

        var darkZurich = new Ridgeline
        {
            Label = "Daily highs in Zurich",
            Unit = "°C",
            DomainMinimum = -5,
            DomainMaximum = 35,
            Series = RidgelineDemo.ZurichHighs,
        };

        root.Mount(new Div
        {
            Class = "flex w-full flex-col items-center gap-6 bg-background p-6",
            Children =
            [
                new Div
                {
                    Class = "flex w-full max-w-[580px] flex-col rounded-panel border border-border bg-surface p-5",
                    Children = [darkZurich],
                },
                new RidgelineDemo.UntintedDemo(),
            ],
        });
        RunFrames(root);

        // Hover May ridge on the top dark chart to verify dark-mode tooltip, lift, and contrast
        var surfaces = FindAll(root.RootElement, e => e.GetAttribute("data-slot") == "arc-ridgeline-surface");
        var box = surfaces[0].GetBoundingClientRect();
        double top = Math.Ceiling((2.4 - 1.0) * 30.0) + 6.0 + 8.0;
        float hoverX = box.Left + 52f + (box.Width - 56f) * 0.58f;
        float hoverY = box.Top + (float)(top + 4.6 * 30.0);

        root.Input.DispatchPointer(new RawPointerEvent(
            RawPointerEventType.Move, PointerType.Mouse, 1,
            new Point(hoverX, hoverY),
            PointerButtons.None, PointerButtons.None, KeyModifiers.None,
            TimeSpan.FromMilliseconds(16)));

        for (int i = 0; i < 45; i++)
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
