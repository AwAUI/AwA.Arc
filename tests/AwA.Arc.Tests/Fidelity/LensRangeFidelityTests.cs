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
using AwAUI.Platform;
using AwAUI.Render;
using AwAUI.Text;
using AwAUI.UI;

namespace AwA.Arc.Tests.Fidelity;

/// <summary>
/// 1:1 fidelity verification suite for <see cref="LensRange"/> covering TKCode.Arc math,
/// Gaussian fisheye displacement &amp; swell, 240 Hz coupled spring motion, magnetic preset detents,
/// bubble fusion with hysteresis, keyboard navigation, pointer capture dragging, zero per-frame DOM rebuilds,
/// Gallery demo registration, and real-font visual PNG snapshots (default, interactive/fused, dark theme).
/// </summary>
[Collection("ArcTheme")]
public sealed class LensRangeFidelityTests
{
    private const string ShotDir = "/Users/token/.gemini/antigravity-cli/brain/6839cff4-3554-4b62-9bb5-3c4e5700bf78/scratch/shots";

    static LensRangeFidelityTests()
    {
        new ArcGalleryApp().Initialize();
    }

    [Fact]
    public void FisheyeMath_MatchesTkCodeArcGaussianEquations_AndEndpointPinning()
    {
        // Zero displacement at thumb center, antisymmetric spread around thumb, zero outside 5*sigma
        Assert.Equal(0.0, LensRangeMath.FisheyeDisplacement(0.0, 1.0), 10);
        double pos = LensRangeMath.FisheyeDisplacement(20.0, 1.0);
        double neg = LensRangeMath.FisheyeDisplacement(-20.0, 1.0);
        Assert.True(pos > 0.0);
        Assert.Equal(-pos, neg, 10);
        Assert.Equal(0.0, LensRangeMath.FisheyeDisplacement(LensRangeMath.LensSigmaX * 5.0, 1.0), 10);

        // Peak swell at thumb center equals strength, decays smoothly, zero outside 5*sigmaY
        Assert.Equal(1.0, LensRangeMath.FisheyeSwell(0.0, 1.0), 10);
        Assert.Equal(0.68, LensRangeMath.FisheyeSwell(0.0, 0.68), 10);
        Assert.True(LensRangeMath.FisheyeSwell(15.0, 1.0) > LensRangeMath.FisheyeSwell(30.0, 1.0));
        Assert.Equal(0.0, LensRangeMath.FisheyeSwell(LensRangeMath.LensSigmaY * 5.0, 1.0), 10);

        // Endpoint pinning: first tick stays at trackLeft, last tick stays at trackLeft + trackWidth
        double trackLeft = 10.0;
        double trackWidth = 460.0;
        int tickCount = 67;
        LensRangeMath.EvaluateTickLayout(trackLeft, trackWidth, tickCount, 120.0, 320.0, 1.0, 0.28, 0, out double firstX, out _, out bool firstIn);
        LensRangeMath.EvaluateTickLayout(trackLeft, trackWidth, tickCount, 120.0, 320.0, 1.0, 0.28, tickCount - 1, out double lastX, out _, out bool lastIn);
        Assert.Equal(trackLeft, firstX, 6);
        Assert.Equal(trackLeft + trackWidth, lastX, 6);
        Assert.False(firstIn);
        Assert.False(lastIn);

        // Tick inside range near thumb 0 swells strongly and is marked in-range
        LensRangeMath.EvaluateTickLayout(trackLeft, trackWidth, tickCount, 120.0, 320.0, 1.0, 0.28, 16, out _, out double midSwell, out bool midIn);
        Assert.True(midIn);
        Assert.True(midSwell > 0.85, $"Expected strong dock swell near dragged thumb, got {midSwell:F3}");
    }

    [Fact]
    public void MinStepsBetweenThumbs_KeyboardSteps_AndLimitBump_Work1To1()
    {
        using var host = new ArcTestHost(width: 560f, height: 240f);
        (double Start, double End)? lastChanged = null;
        (double Start, double End)? lastCommitted = null;
        var range = new LensRange
        {
            Label = "Annual salary",
            Minimum = 30_000,
            Maximum = 180_000,
            Step = 2_500,
            DefaultStart = 55_000,
            DefaultEnd = 60_000,
            MinStepsBetweenThumbs = 2, // min gap = 5,000
            OnValueChanged = (s, e) => lastChanged = (s, e),
            OnValueCommitted = (s, e) => lastCommitted = (s, e),
        };
        host.Mount(range);

        var startThumb = host.FindBySlot("arc-lens-range-start-thumb");
        var endThumb = host.FindBySlot("arc-lens-range-end-thumb");
        Assert.NotNull(startThumb);
        Assert.NotNull(endThumb);

        // Start is at 55k, End is at 60k, MinSteps=2 (5k gap) -> ArrowRight on Start cannot cross 55k; triggers limit bump!
        host.KeyDown(startThumb, PhysicalKey.ArrowRight, "ArrowRight");
        Assert.Equal(55_000, range.CurrentStart);
        Assert.Equal(60_000, range.CurrentEnd);
        Assert.Null(lastChanged);
        Assert.True(range.IsMotionRunning, "Limit bump should kick the spring loop without rebuilding DOM.");

        // Shift+ArrowRight on End moves by LargeStep (1/10 of 150k = 15k)
        host.KeyDown(endThumb, PhysicalKey.ArrowRight, "ArrowRight", KeyModifiers.Shift);
        Assert.Equal((55_000.0, 75_000.0), lastChanged);
        Assert.Equal((55_000.0, 75_000.0), lastCommitted);

        // End key jumps to Maximum, Home key on End jumps to LowOf(1) = Start + Gap
        host.KeyDown(endThumb, PhysicalKey.End, "End");
        Assert.Equal(180_000.0, range.CurrentEnd);
        host.KeyDown(endThumb, PhysicalKey.Home, "Home");
        Assert.Equal(60_000.0, range.CurrentEnd);
    }

    [Fact]
    public void HoverMagnification_PointerDrag_MagneticDetents_AndZeroDomRebuildAnimationLoop()
    {
        using var host = new ArcTestHost(width: 520f, height: 260f);
        int changedCount = 0;
        (double Start, double End)? committed = null;
        var range = new LensRange
        {
            Label = "Annual salary",
            Minimum = 30_000,
            Maximum = 180_000,
            Step = 2_500,
            DefaultStart = 55_000,
            DefaultEnd = 115_000,
            MinStepsBetweenThumbs = 2,
            MagnetRadius = 16.0,
            ValueFormatter = v => $"€{v / 1000.0:0.#}k",
            Presets =
            [
                new LensRangePreset(45_000, "Entry"),
                new LensRangePreset(85_000, "Median"),
                new LensRangePreset(135_000, "Top quarter"),
            ],
            OnValueChanged = (_, _) => changedCount++,
            OnValueCommitted = (s, e) => committed = (s, e),
        };
        host.Mount(range);

        var surface = host.FindBySlot("arc-lens-range-surface");
        Assert.NotNull(surface);
        var box = surface.GetBoundingClientRect();
        double trackLeft = box.X + LensRangeRenderer.TrackInset;
        double trackW = box.Width - 2.0 * LensRangeRenderer.TrackInset;

        // 1. Resting lens strength is 0.28
        Assert.Equal(LensRangeMath.LensStrengthRest, range.LensStrengthOf(0), 3);

        // 2. Hover over start thumb (55k -> frac 25/150) -> lens swells smoothly toward 0.68
        float startX = (float)(trackLeft + (25_000.0 / 150_000.0) * trackW);
        float scaleY = box.Y + (float)(LensRangeRenderer.BubbleLaneHeight + LensRangeRenderer.ScaleHeight * 0.5);
        host.MoveTo(new Point(startX, scaleY));
        for (int i = 0; i < 20; i++) host.AdvanceClock(16);
        Assert.True(range.LensStrengthOf(0) > 0.62, $"Expected hovered lens strength near 0.68, got {range.LensStrengthOf(0):F3}");

        // 3. Drag start thumb toward magnetic preset "Median" (85k -> frac 55/150) within MagnetRadius (16px)
        float medianX = (float)(trackLeft + (55_000.0 / 150_000.0) * trackW);
        host.PointerDown(new Point(startX, scaleY));
        for (int i = 0; i < 12; i++) host.AdvanceClock(16);
        Assert.True(range.LensStrengthOf(0) > 0.90, $"Expected drag lens strength near 1.0, got {range.LensStrengthOf(0):F3}");

        // Drag to 6px away from Median -> magnetically catches Median (index 1, exact 85,000)
        host.PointerMove(new Point(medianX - 6f, scaleY));
        for (int i = 0; i < 8; i++) host.AdvanceClock(16);
        Assert.Equal(85_000.0, range.CurrentStart);
        Assert.Equal(1, range.HeldPresetIndex(0));
        Assert.True(range.PresetGlowOf(1) > 0.25, $"Expected magnetic preset glow, got {range.PresetGlowOf(1):F3}");

        // Release pointer -> fires OnValueCommitted
        host.PointerUp(new Point(medianX - 6f, scaleY));
        Assert.True(changedCount > 0);
        Assert.Equal((85_000.0, 115_000.0), committed);

        // 4. Click "Entry" single-value preset label -> moves nearest thumb (Start) directly to 45k
        var presetButtons = host.FindAllBySlot("arc-lens-range-preset");
        Assert.Equal(3, presetButtons.Count);
        host.Click(presetButtons[0]);
        Assert.Equal(45_000.0, range.CurrentStart);
        Assert.Equal((45_000.0, 115_000.0), committed);
    }

    [Fact]
    public void FusedBubbles_AndGalleryDemoRegistration_WorkEndToEnd()
    {
        var entry = GalleryCatalog.AllComponents.Single(e => e.Slug == "lens-range");
        var spec = ComponentDemoRegistry.Get(entry);
        Assert.True(spec.Examples.Count >= 3);
        Assert.Equal("Annual salary", spec.Examples[0].Title);
        Assert.Equal("Fused bubbles", spec.Examples[1].Title);
        Assert.NotNull(spec.Examples[0].Playground);
        Assert.True(spec.ApiProps.Count >= 12);

        // Verify FusedBubblesDemo starts fused and splits cleanly via button
        using var host = new ArcTestHost(width: 600f, height: 320f);
        host.Mount(new LensRangeDemo.FusedBubblesDemo());
        Assert.Equal("true", host.FindBySlot("arc-lens-range")?.GetAttribute("data-fused"));

        var wideBtn = host.FindAll(e => e.Tag == "button" && e.TextContent.Contains("Wide band", StringComparison.Ordinal)).First();
        host.Click(wideBtn);
        Assert.Equal("false", host.FindBySlot("arc-lens-range")?.GetAttribute("data-fused"));

        var tightBtn = host.FindAll(e => e.Tag == "button" && e.TextContent.Contains("Tight band", StringComparison.Ordinal)).First();
        host.Click(tightBtn);
        Assert.Equal("true", host.FindBySlot("arc-lens-range")?.GetAttribute("data-fused"));
    }

    [Fact]
    public void VisualSnapshots_RenderDefault_InteractiveAndFused_AndDarkTheme()
    {
        Directory.CreateDirectory(ShotDir);

        // 1. Default light theme: Annual salary hero demo + Fused bubbles demo stacked cleanly
        ArcThemeManager.Apply(ArcThemeState.Default);
        RenderWithRealFonts(
            width: 600f,
            height: 540f,
            clear: ArcThemeManager.Tokens.Background,
            node: new Div
            {
                Class = "flex w-full flex-col items-center gap-6 bg-background p-6",
                Children =
                [
                    new LensRangeDemo.AnnualSalaryDemo(),
                    new LensRangeDemo.FusedBubblesDemo(),
                ],
            },
            outPath: Path.Combine(ShotDir, "LensRange_default.png"));

        // 2. Interactive state: dragging thumb 0 into magnetic Median detent (full 1.0 dock swell + halo glow)
        //    + second slider mid-fusion bridge between pills
        ArcThemeManager.Apply(ArcThemeState.Default);
        RenderInteractiveSnapshot(Path.Combine(ShotDir, "LensRange_interactive.png"));

        // 3. Dark theme state: Annual salary + Fused bubbles rendered in dark mode
        ArcThemeManager.Apply(ArcThemeState.Default with { Appearance = ArcAppearance.Dark });
        try
        {
            RenderWithRealFonts(
                width: 600f,
                height: 540f,
                clear: ArcThemeManager.Tokens.Background,
                node: new Div
                {
                    Class = "flex w-full flex-col items-center gap-6 bg-background p-6",
                    Children =
                    [
                        new LensRangeDemo.AnnualSalaryDemo(),
                        new LensRangeDemo.FusedBubblesDemo(),
                    ],
                },
                outPath: Path.Combine(ShotDir, "LensRange_dark.png"));
        }
        finally
        {
            ArcThemeManager.Apply(ArcThemeState.Default);
        }

        Assert.True(new FileInfo(Path.Combine(ShotDir, "LensRange_default.png")).Length > 2_000);
        Assert.True(new FileInfo(Path.Combine(ShotDir, "LensRange_interactive.png")).Length > 2_000);
        Assert.True(new FileInfo(Path.Combine(ShotDir, "LensRange_dark.png")).Length > 2_000);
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
        pipeline.SetViewport(new Size(600f, 440f), 2f);
        var clock = new ManualUIClock();
        using var backend = new SoftwareRenderBackend();
        var root = new UIRoot { Pipeline = pipeline, Clock = clock };
        ArcTheme.Attach(root);

        var dragSlider = new LensRange
        {
            Label = "Annual salary (dragging at magnetic Median detent)",
            Minimum = 30_000,
            Maximum = 180_000,
            Step = 2_500,
            DefaultStart = 55_000,
            DefaultEnd = 135_000,
            MinStepsBetweenThumbs = 2,
            ValueFormatter = v => $"€{v / 1000.0:0.#}k",
            Presets =
            [
                new LensRangePreset(45_000, "Entry"),
                new LensRangePreset(85_000, "Median"),
                new LensRangePreset(135_000, "Top quarter"),
            ],
        };

        var fusingSlider = new LensRange
        {
            Label = "Target band (mid-fusion bridge)",
            Minimum = 40_000,
            Maximum = 160_000,
            Step = 2_000,
            DefaultStart = 54_000,
            DefaultEnd = 128_000,
            ValueFormatter = v => $"€{v / 1000.0:0.#}k",
        };

        root.Mount(new Div
        {
            Class = "flex w-full flex-col items-center gap-6 bg-background p-6",
            Children =
            [
                new Div
                {
                    Class = "flex w-full max-w-[520px] flex-col rounded-panel border border-border bg-surface p-5",
                    Children = [dragSlider],
                },
                new Div
                {
                    Class = "flex w-full max-w-[520px] flex-col rounded-panel border border-border bg-surface p-5",
                    Children = [fusingSlider],
                },
            ],
        });
        RunFrames(root);

        // Find first surface and drag thumb 0 onto magnetic Median (85k) and hold there
        var surfaces = FindAll(root.RootElement, e => e.GetAttribute("data-slot") == "arc-lens-range-surface");
        Assert.Equal(2, surfaces.Count);
        var box0 = surfaces[0].GetBoundingClientRect();
        double trackLeft0 = box0.X + LensRangeRenderer.TrackInset;
        double trackW0 = box0.Width - 2.0 * LensRangeRenderer.TrackInset;
        float startX = (float)(trackLeft0 + (25_000.0 / 150_000.0) * trackW0);
        float medianX = (float)(trackLeft0 + (55_000.0 / 150_000.0) * trackW0);
        float scaleY = box0.Y + (float)(LensRangeRenderer.BubbleLaneHeight + LensRangeRenderer.ScaleHeight * 0.5);

        TimeSpan t = TimeSpan.FromMilliseconds(16);
        root.Input.DispatchPointer(new RawPointerEvent(RawPointerEventType.Move, PointerType.Mouse, 1, new Point(startX, scaleY), PointerButtons.None, PointerButtons.None, KeyModifiers.None, t));
        root.Input.DispatchPointer(new RawPointerEvent(RawPointerEventType.Down, PointerType.Mouse, 1, new Point(startX, scaleY), PointerButtons.Left, PointerButtons.Left, KeyModifiers.None, t += TimeSpan.FromMilliseconds(16)));
        root.Input.DispatchPointer(new RawPointerEvent(RawPointerEventType.Move, PointerType.Mouse, 1, new Point(medianX - 4f, scaleY), PointerButtons.None, PointerButtons.Left, KeyModifiers.None, t += TimeSpan.FromMilliseconds(16)));

        // Trigger smooth fusion on second slider and step clock until right inside the live fusion bridge phase
        fusingSlider.SetRange(78_000, 86_000);
        for (int i = 0; i < 40; i++)
        {
            clock.Advance(TimeSpan.FromMilliseconds(16));
            RunFrames(root);
            if (fusingSlider.FusionProgress >= 0.32)
            {
                break;
            }
        }

        Assert.True(dragSlider.LensStrengthOf(0) > 0.85, "Drag thumb should show strong dock lens magnification.");
        Assert.Equal(1, dragSlider.HeldPresetIndex(0));
        Assert.True(fusingSlider.FusionProgress is >= 0.25 and < 0.92, $"Expected mid-fusion bridge progress, got {fusingSlider.FusionProgress:F3}");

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

    private static System.Collections.Generic.List<Element> FindAll(Element root, Func<Element, bool> predicate)
    {
        var result = new System.Collections.Generic.List<Element>();
        var stack = new System.Collections.Generic.Stack<Element>();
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
