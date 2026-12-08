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
/// 1:1 fidelity verification suite for <see cref="RulerSlider"/> covering TKCode.Arc physics
/// (iOS rubber-band stretch, flick inertia coasting, stretch slope, exponential decay),
/// pointer drag capture, tap-to-glide, double-click reset, horizontal wheel scrub + settle timer,
/// keyboard navigation, zero per-frame DOM rebuilds, Gallery demo registration, and 2x Retina
/// real-font visual PNG snapshots (default, interactive, dark theme).
/// </summary>
[Collection("ArcTheme")]
public sealed class RulerSliderFidelityTests
{
    private const string ShotDir = "/Users/token/.gemini/antigravity-cli/brain/6839cff4-3554-4b62-9bb5-3c4e5700bf78/scratch/shots";

    static RulerSliderFidelityTests()
    {
        new ArcGalleryApp().Initialize();
    }

    [Fact]
    public void PhysicsMath_MatchesTkCodeArcRubberBand_StretchSlope_AndFormatting()
    {
        // RubberBand exact iOS formula: (1 - 1 / (x * 0.55 / 44 + 1)) * 44
        Assert.Equal(0.0, RulerSliderPhysics.RubberBandApply(0.0), 10);
        double stretch80 = RulerSliderPhysics.RubberBandApply(80.0);
        double expected80 = (1.0 - 1.0 / (80.0 * 0.55 / 44.0 + 1.0)) * 44.0; // exactly 22.0 px
        Assert.Equal(expected80, stretch80, 10);
        Assert.Equal(-expected80, RulerSliderPhysics.RubberBandApply(-80.0), 10);
        Assert.True(RulerSliderPhysics.RubberBandApply(10_000.0) < RulerSliderPhysics.Stretch);

        // StretchSlope: 1.0 inside bounds, 0.55 * (1 - s / L)^2 outside bounds
        double perPixel = 10.0; // UnitsPerTick=100, Spacing=10
        Assert.Equal(1.0, RulerSliderPhysics.StretchSlope(500.0, 1000.0, perPixel), 10);
        double slopeHalf = RulerSliderPhysics.StretchSlope(-22.0 * perPixel, 1000.0, perPixel);
        Assert.Equal(0.55 * 0.25, slopeHalf, 10);

        // Label formatting drops unnecessary decimals on major intervals (0.5 step, MajorEvery=10 -> major interval 5 -> "30", "35")
        Assert.Equal("72.5", RulerSliderPhysics.FormatValue(72.5, 1, null));
        Assert.Equal("35", RulerSliderPhysics.FormatMajorLabel(35.0, 0.5, 10, 1, null));
        Assert.Equal("$1,500", RulerSliderPhysics.FormatMajorLabel(1500.0, 50.0, 5, 0, v => $"${v:N0}"));

        // SliderNumberText parser splits currency & grouped numbers for RollingDigits
        Assert.True(RulerSliderPhysics.TryParseNumberText("$1,500", out string pfx, out double num, out int dec, out bool grp, out string sfx));
        Assert.Equal("$", pfx);
        Assert.Equal(1500.0, num);
        Assert.Equal(0, dec);
        Assert.True(grp);
        Assert.Equal(string.Empty, sfx);
    }

    [Fact]
    public void DragCapture_RubberBandOverscroll_FlickCoasting_AndZeroDomRebuilds()
    {
        using var host = new ArcTestHost(width: 520f, height: 220f);
        var changed = new List<double>();
        var committed = new List<double>();
        var slider = new RulerSlider
        {
            Label = "Height",
            Unit = "cm",
            Minimum = 120,
            Maximum = 220,
            SmallChange = 1,
            MajorEvery = 10,
            TickSpacing = 10f,
            DefaultValue = 172,
            ValueChanged = v => changed.Add(v),
            ValueCommitted = v => committed.Add(v),
        };
        host.Mount(slider);
        int buildsAfterMount = slider.BuildCount;
        Assert.Equal(1, buildsAfterMount);

        var tape = host.FindBySlot("arc-ruler-tape");
        Assert.NotNull(tape);
        var box = tape.GetBoundingClientRect();
        float midX = box.Center.X;
        float midY = box.Center.Y;

        // 1. Drag left by 50 px (5 ticks at 10px spacing) -> value rises from 172 to 177
        host.PointerDown(new Point(midX, midY));
        host.PointerMove(new Point(midX - 50f, midY));
        Assert.True(slider.IsDragging);
        Assert.Equal(177.0, slider.CurrentValue);

        // 2. Pause >= 60ms before release so velocity decays to 0 -> settles cleanly on 177.0 & fires ValueCommitted
        host.AdvanceClock(120);
        host.PointerUp(new Point(midX - 50f, midY));
        for (int i = 0; i < 60 && slider.IsAnimating; i++) host.AdvanceClock(16);
        Assert.False(slider.IsDragging);
        Assert.False(slider.IsCoasting);
        Assert.Equal(177.0, slider.CurrentValue);
        Assert.NotEmpty(committed);
        Assert.Equal(177.0, committed[^1]);

        // 3. Programmatic flick release: verify exponential coasting moves multiple ticks and lands cleanly
        double beforeFlick = slider.CurrentValue;
        slider.Release(velocityUnitsPerSec: 1500.0); // 15 ticks/sec * 0.42s = +6.3 -> +6 ticks
        Assert.True(slider.IsCoasting);
        host.AdvanceClock(48);
        Assert.True(slider.ShownValue > beforeFlick, "Tape should be coasting forward mid-flight.");
        for (int i = 0; i < 120 && slider.IsAnimating; i++) host.AdvanceClock(16);
        Assert.False(slider.IsCoasting);
        Assert.Equal(beforeFlick + 6.0, slider.CurrentValue);
        Assert.Equal(slider.CurrentValue, committed[^1]);

        // 4. Rubber-band overscroll past Minimum (120): drag far right past min
        using var minHost = new ArcTestHost(width: 520f, height: 220f);
        var minSlider = new RulerSlider
        {
            Label = "Height",
            Unit = "cm",
            Minimum = 120,
            Maximum = 220,
            DefaultValue = 122,
            TickSpacing = 10f,
        };
        minHost.Mount(minSlider);
        int minBuilds = minSlider.BuildCount;
        var minTape = minHost.FindBySlot("arc-ruler-tape")!;
        var minBox = minTape.GetBoundingClientRect();
        minHost.PointerDown(minBox.Center);
        minHost.PointerMove(new Point(minBox.Center.X + 120f, minBox.Center.Y));
        Assert.Equal(120.0, minSlider.CurrentValue);
        Assert.True(minSlider.ShownValue < 120.0, $"Expected rubber-band ShownValue < 120, got {minSlider.ShownValue:F2}");
        Assert.True(minSlider.TapeOffset > -RulerSliderPhysics.Stretch && minSlider.TapeOffset < 0.0);

        // Release -> BandSpring pulls back home to 120.0
        minHost.PointerUp(new Point(minBox.Center.X + 120f, minBox.Center.Y));
        for (int i = 0; i < 90 && minSlider.IsAnimating; i++) minHost.AdvanceClock(16);
        Assert.Equal(120.0, minSlider.CurrentValue);
        Assert.Equal(120.0, minSlider.ShownValue, 2);

        // ZERO DOM rebuilds across the entire drag, rubber-band, coast, and rolling-digits animation!
        Assert.Equal(buildsAfterMount, slider.BuildCount);
        Assert.Equal(minBuilds, minSlider.BuildCount);
    }

    [Fact]
    public void TapToGlide_DoubleClickReset_WheelScrub_AndKeyboardStepping()
    {
        using var host = new ArcTestHost(width: 520f, height: 220f);
        double? lastCommitted = null;
        var slider = new RulerSlider
        {
            Label = "Monthly budget",
            Minimum = 0,
            Maximum = 5000,
            SmallChange = 50,
            LargeChange = 1000,
            MajorEvery = 5,
            TickSpacing = 10f,
            DefaultValue = 1500,
            ValueFormatter = v => $"${v:N0}",
            ValueCommitted = v => lastCommitted = v,
        };
        host.Mount(slider);

        var control = host.FindBySlot("arc-ruler-control")!;
        var tape = host.FindBySlot("arc-ruler-tape")!;
        var box = tape.GetBoundingClientRect();

        // 1. Keyboard: ArrowRight (+50), Shift+ArrowRight (+1000), PageDown (-1000), Home (0), End (5000)
        host.KeyDown(control, PhysicalKey.ArrowRight, "ArrowRight");
        Assert.Equal(1550.0, slider.CurrentValue);
        Assert.Equal(1550.0, lastCommitted);

        host.KeyDown(control, PhysicalKey.ArrowRight, "ArrowRight", KeyModifiers.Shift);
        Assert.Equal(2550.0, slider.CurrentValue);

        host.KeyDown(control, PhysicalKey.PageDown, "PageDown");
        Assert.Equal(1550.0, slider.CurrentValue);

        host.KeyDown(control, PhysicalKey.Home, "Home");
        Assert.Equal(0.0, slider.CurrentValue);

        host.KeyDown(control, PhysicalKey.End, "End");
        Assert.Equal(5000.0, slider.CurrentValue);

        // 2. Tap 40px left of center (4 ticks down = -200 -> 4800)
        for (int i = 0; i < 60 && slider.IsAnimating; i++) host.AdvanceClock(16);
        var tapPt = new Point(box.Center.X - 40f, box.Center.Y);
        host.ClickAt(tapPt);
        Assert.Equal(4800.0, slider.CurrentValue);

        // 3. Second rapid tap at the same spot -> double-click reset back to DefaultValue (1500)
        host.AdvanceClock(80);
        host.ClickAt(tapPt);
        Assert.Equal(1500.0, slider.CurrentValue);
        for (int i = 0; i < 60 && slider.IsAnimating; i++) host.AdvanceClock(16);

        // 4. Horizontal wheel scrub moves tape; vertical wheel is ignored
        host.Root.Input.DispatchPointer(new RawPointerEvent(
            RawPointerEventType.Wheel, PointerType.Mouse, 1, box.Center,
            PointerButtons.None, PointerButtons.None, KeyModifiers.None, host.Clock.Now,
            wheelDeltaX: 0f, wheelDeltaY: 40f));
        host.Frame();
        Assert.Equal(1500.0, slider.CurrentValue);

        // Positive horizontal scroll (Note: AwAUI negates raw wheelDeltaX to DOM WheelEvent.DeltaX)
        host.Root.Input.DispatchPointer(new RawPointerEvent(
            RawPointerEventType.Wheel, PointerType.Mouse, 1, box.Center,
            PointerButtons.None, PointerButtons.None, KeyModifiers.None, host.Clock.Now + TimeSpan.FromMilliseconds(16),
            wheelDeltaX: -30f, wheelDeltaY: 0f));
        host.Frame();
        Assert.NotEqual(1500.0, slider.CurrentValue);
        host.AdvanceClock(150); // triggers 120ms wheel settle timer
        Assert.Equal(slider.CurrentValue, lastCommitted);
    }

    [Fact]
    public void GalleryDemoRegistration_IncludesAllOfficialArcGallerySections()
    {
        var entry = GalleryCatalog.AllComponents.Single(e => e.Slug == "ruler-slider");
        var spec = ComponentDemoRegistry.Get(entry);
        Assert.True(spec.Examples.Count >= 4);
        Assert.Equal("Height", spec.Examples[0].Title);
        Assert.Equal("Steps, ticks and spacing", spec.Examples[1].Title);
        Assert.Equal("Formatting", spec.Examples[2].Title);
        Assert.Equal("Disabled", spec.Examples[3].Title);
        Assert.NotNull(spec.Examples[0].Playground);
        Assert.True(spec.ApiProps.Count >= 12);
    }

    [Fact]
    public void VisualSnapshots_RenderDefault_Interactive_AndDarkTheme()
    {
        Directory.CreateDirectory(ShotDir);

        // 1. Default light theme: all 4 official ArcGallery RulerSlider demos stacked cleanly
        ArcThemeManager.Apply(ArcThemeState.Default);
        RenderWithRealFonts(
            width: 560f,
            height: 700f,
            clear: ArcThemeManager.Tokens.Background,
            node: BuildGalleryShowcaseStack(),
            outPath: Path.Combine(ShotDir, "RulerSlider_default.png"));

        // 2. Interactive state: rubber-band overscroll past minimum + mid-coast rolling digits
        ArcThemeManager.Apply(ArcThemeState.Default);
        RenderInteractiveSnapshot(Path.Combine(ShotDir, "RulerSlider_interactive.png"));

        // 3. Dark theme state: all 4 official ArcGallery RulerSlider demos in dark mode
        ArcThemeManager.Apply(ArcThemeState.Default with { Appearance = ArcAppearance.Dark });
        try
        {
            RenderWithRealFonts(
                width: 560f,
                height: 700f,
                clear: ArcThemeManager.Tokens.Background,
                node: BuildGalleryShowcaseStack(),
                outPath: Path.Combine(ShotDir, "RulerSlider_dark.png"));
        }
        finally
        {
            ArcThemeManager.Apply(ArcThemeState.Default);
        }

        Assert.True(new FileInfo(Path.Combine(ShotDir, "RulerSlider_default.png")).Length > 2_000);
        Assert.True(new FileInfo(Path.Combine(ShotDir, "RulerSlider_interactive.png")).Length > 2_000);
        Assert.True(new FileInfo(Path.Combine(ShotDir, "RulerSlider_dark.png")).Length > 2_000);
    }

    private static Node BuildGalleryShowcaseStack() => new Div
    {
        Class = "flex w-full flex-col items-center gap-7 bg-background p-6",
        Children =
        [
            new RulerSlider
            {
                Label = "Height",
                Unit = "cm",
                Minimum = 120,
                Maximum = 220,
                DefaultValue = 172,
                Class = "max-w-[460px]",
            },
            new RulerSliderDemo.FineStepsDemo(),
            new RulerSliderDemo.FormattedDemo(),
            new RulerSliderDemo.DisabledDemo(),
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

        var stretchedSlider = new RulerSlider
        {
            Label = "Height (rubber-band pulled past 120 cm)",
            Unit = "cm",
            Minimum = 120,
            Maximum = 220,
            DefaultValue = 120,
            TickSpacing = 10f,
            Class = "max-w-[460px]",
        };

        var coastingSlider = new RulerSlider
        {
            Label = "Monthly budget (mid-flick coast & rolling digits)",
            Minimum = 0,
            Maximum = 5000,
            SmallChange = 50,
            LargeChange = 1000,
            MajorEvery = 5,
            DefaultValue = 1500,
            ValueFormatter = v => $"${v:N0}",
            Class = "max-w-[460px]",
        };

        root.Mount(new Div
        {
            Class = "flex w-full flex-col items-center gap-8 bg-background p-6",
            Children = [stretchedSlider, coastingSlider],
        });
        RunFrames(root);

        var tapes = FindAll(root.RootElement, e => e.GetAttribute("data-slot") == "arc-ruler-tape");
        Assert.Equal(2, tapes.Count);

        // Pull first slider past its minimum so rubber-band stretch is clearly visible
        var box0 = tapes[0].GetBoundingClientRect();
        TimeSpan t = TimeSpan.FromMilliseconds(16);
        root.Input.DispatchPointer(new RawPointerEvent(RawPointerEventType.Down, PointerType.Mouse, 1, box0.Center, PointerButtons.Left, PointerButtons.Left, KeyModifiers.None, t));
        root.Input.DispatchPointer(new RawPointerEvent(RawPointerEventType.Move, PointerType.Mouse, 1, new Point(box0.Center.X + 140f, box0.Center.Y), PointerButtons.None, PointerButtons.Left, KeyModifiers.None, t + TimeSpan.FromMilliseconds(16)));
        RunFrames(root);

        // Kick second slider into a live flick coast so digits are mid-roll and ticks are mid-slide
        coastingSlider.Release(velocityUnitsPerSec: 2600.0);
        for (int i = 0; i < 4; i++)
        {
            clock.Advance(TimeSpan.FromMilliseconds(16));
            RunFrames(root);
        }

        Assert.True(stretchedSlider.IsDragging);
        Assert.True(stretchedSlider.ShownValue < 120.0);
        Assert.True(coastingSlider.IsCoasting);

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
