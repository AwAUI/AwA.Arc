using System;
using System.Collections.Generic;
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
/// 1:1 fidelity verification suite for <see cref="RangeHistogramSlider"/> covering TKCode.Arc domain/binning/rubber
/// math, clipped partial-bar lighting, cached single-path reuse, zero per-frame DOM rebuilds, 1.18x thumb lift,
/// rising 1 px hairline guide, 9 px bar-edge snapping, 2 px stacked-thumb disambiguation, band dragging, keyboard
/// stepping with bar-edge walk and limit-bump strain, Gallery registration, and 2x real-font PNG snapshots.
/// </summary>
[Collection("ArcTheme")]
public sealed class RangeHistogramSliderFidelityTests
{
    private const string ShotDir = "/Users/token/.gemini/antigravity-cli/brain/6839cff4-3554-4b62-9bb5-3c4e5700bf78/scratch/shots";

    static RangeHistogramSliderFidelityTests()
    {
        new ArcGalleryApp().Initialize();
    }

    [Fact]
    public void Domain_Histogram_Rubber_AndBarEdgeMath_MatchTkCodeArc1To1()
    {
        // Domain: min floored & never above 0; max ceiled
        RangeHistogramMath.ComputeDomain([45.2, 119.3], null, null, 1.0, out double min, out double max);
        Assert.Equal(0.0, min);
        Assert.Equal(120.0, max);

        RangeHistogramMath.ComputeDomain([-12.3, 40.2], null, null, 1.0, out double negMin, out double negMax);
        Assert.Equal(-13.0, negMin);
        Assert.Equal(41.0, negMax);

        // Histogram binning includes maximum in last bin
        int[] counts = RangeHistogramMath.Histogram([0, 24.9, 25, 50, 100], 0, 100, 4, out int tallest);
        Assert.Equal([2, 1, 1, 1], counts);
        Assert.Equal(2, tallest);

        // Rubber resistance: zero at 0, odd-symmetric, asymptotically bounded by limit
        Assert.Equal(0.0, RangeHistogramMath.Rubber(0.0, 10.0), 10);
        double rPos = RangeHistogramMath.Rubber(40.0, 10.0);
        double rNeg = RangeHistogramMath.Rubber(-40.0, 10.0);
        Assert.Equal(-rPos, rNeg, 10);
        Assert.True(rPos > 6.5 && rPos < 10.0);
        Assert.True(RangeHistogramMath.Rubber(10_000.0, 10.0) < 10.0);

        // Velocity projection (0.099) & bar-edge walking
        Assert.Equal(9.9, RangeHistogramMath.Project(100.0), 10);
        Assert.Equal(50.0, RangeHistogramMath.EdgeFrom(25.0, 0.0, 25.0, +1), 10);
        Assert.Equal(0.0, RangeHistogramMath.EdgeFrom(25.0, 0.0, 25.0, -1), 10);
        Assert.Equal(50.0, RangeHistogramMath.EdgeFrom(30.0, 0.0, 25.0, +1), 10);
        Assert.Equal(25.0, RangeHistogramMath.EdgeFrom(30.0, 0.0, 25.0, -1), 10);
    }

    [Fact]
    public void Drag_Lift_RisingGuide_RubberBand_SnapToBins_AndZeroDomRebuilds()
    {
        using var host = new ArcTestHost(width: 500f, height: 220f);
        (double Lo, double Hi)? lastChanged = null;
        (double Lo, double Hi)? lastCommitted = null;

        var slider = new RangeHistogramSlider
        {
            Label = "Price per night",
            Data = RangeHistogramSliderDemo.PriceData,
            Minimum = 0,
            Maximum = 600,
            Step = 5,
            Bins = 12, // 50 per bin -> bar edges at 0, 50, 100, 150, ...
            SnapToBins = true,
            DefaultLowerValue = 100,
            DefaultUpperValue = 350,
            ValueFormatter = v => $"${v:N0}",
            RangeChanged = (a, b) => lastChanged = (a, b),
            ValueCommitted = (a, b) => lastCommitted = (a, b),
        };
        host.Mount(slider);
        using (host.RenderBitmap()) { }

        Assert.Equal(1, slider.BuildCount);
        var initialBarsPath = slider.BarsPath;
        Assert.NotNull(initialBarsPath);

        var surface = host.FindBySlot("arc-range-histogram-surface");
        Assert.NotNull(surface);
        var box = surface.GetBoundingClientRect();
        float thumbD = 22f;
        float trackLeft = box.X + thumbD * 0.5f;
        float trackW = box.Width - thumbD;
        float trackY = box.Y + 76f + 18f;

        // 1. Grab lower thumb at value 100 (frac 100/600)
        float loX = trackLeft + (100f / 600f) * trackW;
        host.PointerDown(new Point(loX, trackY));
        for (int i = 0; i < 16; i++) host.AdvanceClock(16);

        Assert.True(slider.LiftOf(0) > 1.12, $"Expected held thumb lift near 1.18, got {slider.LiftOf(0):F3}");
        var (_, guideOp, guideScale) = slider.GuideOf(0);
        Assert.True(guideOp > 0.90, $"Expected visible hairline guide while held, got opacity {guideOp:F3}");
        Assert.True(guideScale > 0.90, $"Expected risen hairline guide while held, got scale {guideScale:F3}");

        // 2. Pull 40px past the left limit -> rubber-band stretch pulls ShownPosition(0) negative without exceeding 10px
        host.PointerMove(new Point(trackLeft - 40f, trackY));
        Assert.True(slider.ShownPosition(0) < 0.0, "Expected rubber-band overscroll past minimum.");
        double stretchPx = -slider.ShownPosition(0) / RangeHistogramMath.TrackSpan * trackW;
        Assert.True(stretchPx > 4.0 && stretchPx < RangeHistogramMath.Stretch, $"Expected rubber stretch in (4, 10)px, got {stretchPx:F2}px");
        Assert.Equal(0.0, slider.CurrentLower);

        // 3. Drag to 4px right of bar edge 150 (within 9px BinSnapPixels reach) and pause -> release snaps onto 150!
        float edge150X = trackLeft + (150f / 600f) * trackW;
        var snapPt = new Point(edge150X + 4f, trackY);
        host.PointerMove(snapPt);
        HoldAt(host, snapPt);
        host.PointerUp(snapPt);
        for (int i = 0; i < 30; i++) host.AdvanceClock(16);
        using (host.RenderBitmap()) { }

        Assert.Equal(150.0, slider.CurrentLower);
        Assert.Equal((150.0, 350.0), lastChanged);
        Assert.Equal((150.0, 350.0), lastCommitted);
        Assert.Equal(1.0, slider.LiftOf(0), 2);
        Assert.True(slider.GuideOf(0).Opacity < 0.02);

        // Zero DOM rebuilds & exact same cached VectorPath instance reused!
        Assert.Equal(1, slider.BuildCount);
        Assert.Same(initialBarsPath, slider.BarsPath);
    }

    [Fact]
    public void ClickOnChart_StackedThumbs_BandDrag_AndKeyboardWithLimitBump_Work1To1()
    {
        using var host = new ArcTestHost(width: 500f, height: 220f);
        (double Lo, double Hi)? committed = null;
        var slider = new RangeHistogramSlider
        {
            Label = "Latency",
            Data = [10, 20, 30, 40, 50, 60, 70, 80, 90, 100],
            Minimum = 0,
            Maximum = 100,
            Step = 5,
            Bins = 10, // bar edges every 10
            MinStepsBetweenThumbs = 1, // Gap = 5
            SnapToBins = false,
            DefaultLowerValue = 50,
            DefaultUpperValue = 55, // Stacked at Gap = 5
            AllowBandDrag = true,
            ValueCommitted = (a, b) => committed = (a, b),
        };
        host.Mount(slider);
        using (host.RenderBitmap()) { }

        var surface = host.FindBySlot("arc-range-histogram-surface")!;
        var box = surface.GetBoundingClientRect();
        float trackLeft = box.X + 11f;
        float trackW = box.Width - 22f;
        float trackY = box.Y + 76f + 18f;
        float chartY = box.Y + 30f;

        // 1. Stacked thumbs: press on stacked thumb pair, move left -> grabs lower thumb (0)
        float x50 = trackLeft + 0.50f * trackW;
        host.PointerDown(new Point(x50, trackY));
        host.PointerMove(new Point(x50 - 1f, trackY)); // < 2px StackedPickDistance -> still undecided
        Assert.Equal(50.0, slider.CurrentLower);
        var x30Pt = new Point(trackLeft + 0.30f * trackW, trackY);
        host.PointerMove(x30Pt); // moves left -> picks lower thumb
        HoldAt(host, x30Pt);
        host.PointerUp(x30Pt);
        Assert.Equal(30.0, slider.CurrentLower);
        Assert.Equal(55.0, slider.CurrentUpper);

        // 2. Click on chart right of upper thumb -> springs nearest thumb (upper) to 80
        float x80 = trackLeft + 0.80f * trackW;
        host.PointerDown(new Point(x80, chartY));
        host.AdvanceClock(80);
        host.PointerUp(new Point(x80, chartY));
        for (int i = 0; i < 20; i++) host.AdvanceClock(16);
        Assert.Equal(80.0, slider.CurrentUpper);
        Assert.Equal((30.0, 80.0), committed);

        // 3. Band drag inside active range (at 55 -> 45, stationary release): shifts both thumbs by -10 preserving 50-unit span!
        float x55 = trackLeft + 0.55f * trackW;
        float x45 = trackLeft + 0.45f * trackW;
        var bandEndPt = new Point(x45, chartY);
        host.PointerDown(new Point(x55, chartY));
        host.PointerMove(bandEndPt);
        HoldAt(host, bandEndPt);
        host.PointerUp(bandEndPt);
        for (int i = 0; i < 20; i++) host.AdvanceClock(16);
        Assert.Equal(20.0, slider.CurrentLower);
        Assert.Equal(70.0, slider.CurrentUpper);

        // 3b. Fast flick on upper thumb carries momentum up to one bar (10 units) further!
        float x70 = trackLeft + 0.70f * trackW;
        float x75 = trackLeft + 0.75f * trackW;
        host.PointerDown(new Point(x70, trackY));
        host.PointerMove(new Point(x75, trackY)); // fast 16ms flick -> velocity carries +1 bin (+10)
        host.PointerUp(new Point(x75, trackY));
        for (int i = 0; i < 20; i++) host.AdvanceClock(16);
        Assert.Equal(85.0, slider.CurrentUpper);

        // 4. Keyboard: Shift+ArrowRight on lower thumb walks to next bar edge (30); Home jumps to 0; ArrowLeft at 0 triggers limit bump!
        var loThumb = host.FindBySlot("arc-range-histogram-lower")!;
        host.KeyDown(loThumb, PhysicalKey.ArrowRight, "ArrowRight", KeyModifiers.Shift);
        Assert.Equal(30.0, slider.CurrentLower);

        host.KeyDown(loThumb, PhysicalKey.Home, "Home");
        Assert.Equal(0.0, slider.CurrentLower);
        for (int i = 0; i < 30; i++) host.AdvanceClock(16);

        committed = null;
        host.KeyDown(loThumb, PhysicalKey.ArrowLeft, "ArrowLeft");
        Assert.Equal(0.0, slider.CurrentLower);
        Assert.Null(committed);
        Assert.True(slider.IsMotionRunning, "Pressing ArrowLeft at minimum should trigger Morph limit-bump strain.");
        Assert.Equal(1, slider.BuildCount);
    }

    [Fact]
    public void GalleryDemoRegistration_ProvidesOfficialSectionsAndPlayground()
    {
        var entry = GalleryCatalog.AllComponents.Single(e => e.Slug == "range-histogram-slider");
        var spec = ComponentDemoRegistry.Get(entry);

        Assert.True(spec.Examples.Count >= 4);
        Assert.Equal("Price per night", spec.Examples[0].Title);
        Assert.True(spec.Examples[0].IsHero);
        Assert.NotNull(spec.Examples[0].Playground);
        Assert.Equal("Disabled", spec.Examples[^1].Title);
        Assert.True(spec.ApiProps.Count >= 14);
    }

    [Fact]
    public void VisualSnapshots_RenderDefault_Interactive_AndDarkTheme()
    {
        Directory.CreateDirectory(ShotDir);

        // 1. Default light theme: PriceFilter hero + FreeThumbs + Disabled stacked cleanly
        ArcThemeManager.Apply(ArcThemeState.Default);
        RenderWithRealFonts(
            width: 560f,
            height: 680f,
            clear: ArcThemeManager.Tokens.Background,
            node: BuildShowcaseStack(),
            outPath: Path.Combine(ShotDir, "RangeHistogramSlider_default.png"));

        // 2. Interactive state: held lower thumb lifted 1.18x + rising 1px hairline guide cutting through a bar
        //    + second slider showing keyboard focus ring + inline match count
        ArcThemeManager.Apply(ArcThemeState.Default);
        RenderInteractiveSnapshot(Path.Combine(ShotDir, "RangeHistogramSlider_interactive.png"));

        // 3. Dark theme state
        ArcThemeManager.Apply(ArcThemeState.Default with { Appearance = ArcAppearance.Dark });
        try
        {
            RenderWithRealFonts(
                width: 560f,
                height: 680f,
                clear: ArcThemeManager.Tokens.Background,
                node: BuildShowcaseStack(),
                outPath: Path.Combine(ShotDir, "RangeHistogramSlider_dark.png"));
        }
        finally
        {
            ArcThemeManager.Apply(ArcThemeState.Default);
        }

        Assert.True(new FileInfo(Path.Combine(ShotDir, "RangeHistogramSlider_default.png")).Length > 2_000);
        Assert.True(new FileInfo(Path.Combine(ShotDir, "RangeHistogramSlider_interactive.png")).Length > 2_000);
        Assert.True(new FileInfo(Path.Combine(ShotDir, "RangeHistogramSlider_dark.png")).Length > 2_000);
    }

    private static Node BuildShowcaseStack() => new Div
    {
        Class = "flex w-full flex-col items-center gap-5 bg-background p-6",
        Children =
        [
            new Div
            {
                Class = "flex w-full max-w-[500px] flex-col rounded-panel border border-border bg-surface p-5",
                Children = [new RangeHistogramSliderDemo.PriceFilterDemo()],
            },
            new Div
            {
                Class = "flex w-full max-w-[500px] flex-col rounded-panel border border-border bg-surface p-5",
                Children = [new RangeHistogramSliderDemo.FreeThumbsDemo()],
            },
            new Div
            {
                Class = "flex w-full max-w-[500px] flex-col rounded-panel border border-border bg-surface p-5",
                Children = [new RangeHistogramSliderDemo.DisabledDemo()],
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
        pipeline.SetViewport(new Size(560f, 440f), 2f);
        var clock = new ManualUIClock();
        using var backend = new SoftwareRenderBackend();
        var root = new UIRoot { Pipeline = pipeline, Clock = clock };
        ArcTheme.Attach(root);

        var activeSlider = new RangeHistogramSlider
        {
            Label = "Price per night (dragging mid-bar)",
            Data = RangeHistogramSliderDemo.PriceData,
            Minimum = 0,
            Maximum = 600,
            Step = 5,
            Bins = 32,
            DefaultLowerValue = 120,
            DefaultUpperValue = 380,
            ValueFormatter = v => $"${v:N0}",
        };

        var focusedSlider = new RangeHistogramSlider
        {
            Label = "Price window (keyboard focus + match count)",
            Data = RangeHistogramSliderDemo.PriceData,
            Minimum = 0,
            Maximum = 600,
            Step = 5,
            Bins = 24,
            DefaultLowerValue = 100,
            DefaultUpperValue = 280,
            ShowMatchCount = true,
            AllowBandDrag = true,
            ValueFormatter = v => $"${v:N0}",
        };

        root.Mount(new Div
        {
            Class = "flex w-full flex-col items-center gap-6 bg-background p-6",
            Children =
            [
                new Div
                {
                    Class = "flex w-full max-w-[500px] flex-col rounded-panel border border-border bg-surface p-5",
                    Children = [activeSlider],
                },
                new Div
                {
                    Class = "flex w-full max-w-[500px] flex-col rounded-panel border border-border bg-surface p-5",
                    Children = [focusedSlider],
                },
            ],
        });
        RunFrames(root);

        var surfaces = FindAll(root.RootElement, e => e.GetAttribute("data-slot") == "arc-range-histogram-surface");
        Assert.Equal(2, surfaces.Count);

        // Grab thumb 0 on first slider and drag to $145 (cutting directly through the peak $140 cluster bar!)
        var box0 = surfaces[0].GetBoundingClientRect();
        float trackLeft0 = box0.X + 11f;
        float trackW0 = box0.Width - 22f;
        float startX = trackLeft0 + (120f / 600f) * trackW0;
        float midBarX = trackLeft0 + (142f / 600f) * trackW0;
        float trackY0 = box0.Y + 76f + 18f;

        TimeSpan t = TimeSpan.FromMilliseconds(16);
        root.Input.DispatchPointer(new RawPointerEvent(RawPointerEventType.Down, PointerType.Mouse, 1, new Point(startX, trackY0), PointerButtons.Left, PointerButtons.Left, KeyModifiers.None, t));
        root.Input.DispatchPointer(new RawPointerEvent(RawPointerEventType.Move, PointerType.Mouse, 1, new Point(midBarX, trackY0), PointerButtons.None, PointerButtons.Left, KeyModifiers.None, t += TimeSpan.FromMilliseconds(16)));

        // Focus & press ArrowRight on second slider's upper thumb so the focus ring renders clearly
        var upperThumbs = FindAll(root.RootElement, e => e.GetAttribute("data-slot") == "arc-range-histogram-upper");
        Assert.Equal(2, upperThumbs.Count);
        upperThumbs[1].Focus();
        root.Input.DispatchKey(new RawKeyEvent(RawKeyEventType.Down, PhysicalKey.ArrowRight, KeyModifiers.None, false, 0, t += TimeSpan.FromMilliseconds(16), "ArrowRight"));

        // Advance clock so lift hits 1.18 and hairline guide rises to full height & opacity
        for (int i = 0; i < 18; i++)
        {
            clock.Advance(TimeSpan.FromMilliseconds(16));
            RunFrames(root);
        }

        Assert.True(activeSlider.LiftOf(0) > 1.12);
        Assert.True(activeSlider.GuideOf(0).Opacity > 0.90);
        Assert.True(activeSlider.GuideOf(0).Scale > 0.90);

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

    private static void HoldAt(ArcTestHost host, Point point)
    {
        for (int i = 0; i < 6; i++)
        {
            host.PointerMove(point);
        }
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
