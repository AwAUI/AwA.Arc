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
/// 1:1 fidelity verification suite for <see cref="ElasticSlider"/> covering TKCode.Arc physics
/// (iOS 26 px rubber-band stretch, volume-conserving press thickening &amp; stretch thinning,
/// 0.5 s / 0.42 bounce snap-back spring, 1.28x thumb swell, soft-spring velocity-swaying value tag,
/// 7 px magnetic detents with 1 -> 2.1 -> 1 tick pop, clickable mark labels, keyboard stepping + limit wall bounce),
/// zero per-frame DOM rebuilds, Gallery demo registration, and 2x Retina real-font visual PNG snapshots.
/// </summary>
[Collection("ArcTheme")]
public sealed class ElasticSliderFidelityTests
{
    private const string ShotDir = "/Users/token/.gemini/antigravity-cli/brain/6839cff4-3554-4b62-9bb5-3c4e5700bf78/scratch/shots";

    static ElasticSliderFidelityTests()
    {
        new ArcGalleryApp().Initialize();
    }

    [Fact]
    public void PhysicsMath_MatchesTkCodeArcRubberBand_VolumeConservation_Sway_AndPulse()
    {
        // 1. Exact iOS rubber-band formula: sign(d) * (1 - 1 / (|d| * 0.55 / 26 + 1)) * 26
        Assert.Equal(0.0, ElasticSliderPhysics.Rubber(0.0), 10);
        double d = 52.0;
        double expected = (1.0 - 1.0 / (d * 0.55 / 26.0 + 1.0)) * 26.0;
        Assert.Equal(expected, ElasticSliderPhysics.Rubber(d), 10);
        Assert.Equal(-expected, ElasticSliderPhysics.Rubber(-d), 10);
        Assert.True(ElasticSliderPhysics.Rubber(50_000.0) < ElasticSliderPhysics.Stretch);

        // 2. Track volume-conserving geometry: scaleX = 1 + |over| / width; scaleY = (1 + press * 0.45) * (1 - |over| / 26 * 0.32)
        Assert.Equal(1.0, ElasticSliderPhysics.ComputeScaleX(0.0, 300.0), 10);
        Assert.Equal(1.0 + 13.0 / 300.0, ElasticSliderPhysics.ComputeScaleX(13.0, 300.0), 10);
        Assert.Equal(1.45, ElasticSliderPhysics.ComputeScaleY(press: 1.0, over: 0.0), 10);
        Assert.Equal(1.45 * (1.0 - 0.32), ElasticSliderPhysics.ComputeScaleY(press: 1.0, over: 26.0), 10);
        Assert.Equal(1.0 - 0.16, ElasticSliderPhysics.ComputeScaleY(press: 0.0, over: -13.0), 10);

        // 3. Tag sway angle clamped to [-11, 11] degrees
        Assert.Equal(0.0, ElasticSliderPhysics.ComputeSwayAngle(0.0, 300.0), 10);
        double expectedAngle = -2000.0 / 1000.0 * 300.0 * 0.009; // -5.4 deg
        Assert.Equal(expectedAngle, ElasticSliderPhysics.ComputeSwayAngle(2000.0, 300.0), 10);
        Assert.Equal(-11.0, ElasticSliderPhysics.ComputeSwayAngle(50_000.0, 300.0), 10);
        Assert.Equal(11.0, ElasticSliderPhysics.ComputeSwayAngle(-50_000.0, 300.0), 10);

        // 4. Detent tick pop curve: 1 -> 2.1 -> 1 over 0.34 s
        Assert.Equal(1.0, ElasticSliderPhysics.ComputePulseScale(0.0), 10);
        Assert.Equal(2.1, ElasticSliderPhysics.ComputePulseScale(0.5), 6);
        Assert.Equal(1.0, ElasticSliderPhysics.ComputePulseScale(1.0), 10);

        // 5. Decimals, snap, default large step
        Assert.Equal(1, ElasticSliderPhysics.DecimalsOf(0.1));
        Assert.Equal(2, ElasticSliderPhysics.DecimalsOf(0.25));
        Assert.Equal(1.0, ElasticSliderPhysics.Snap(0.96, 0.5, 3.0, 0.1, 1), 10);
        Assert.Equal(0.3, ElasticSliderPhysics.DefaultLargeStep(0.5, 3.0, 0.1, 1), 10);
    }

    [Fact]
    public void DragCapture_RubberBandOverscroll_IconPush_SwayTag_SnapBack_AndZeroDomRebuilds()
    {
        using var host = new ArcTestHost(width: 480f, height: 220f);
        var changed = new List<double>();
        var committed = new List<double>();

        var slider = new ElasticSlider
        {
            Label = "Volume",
            DefaultValue = 40,
            Minimum = 0,
            Maximum = 100,
            SmallChange = 1,
            StartIcon = ArcIcons.Minus,
            EndIcon = ArcIcons.Volume2,
            ValueFormatter = v => $"{v:0}%",
            ValueChanged = v => changed.Add(v),
            ValueCommitted = v => committed.Add(v),
        };
        host.Mount(new Div { Class = "w-[360px] p-6", Children = [slider] });

        int buildsAfterMount = slider.BuildCount;
        Assert.Equal(1, buildsAfterMount);

        var rail = host.FindBySlot("arc-elastic-slider-rail")!;
        var leading = host.FindBySlot("arc-elastic-slider-leading")!;
        var trailing = host.FindBySlot("arc-elastic-slider-trailing")!;
        var box = rail.GetBoundingClientRect();
        float midY = box.Center.Y;

        // 1. Grab near the thumb (at 40% along track) and drag right briskly
        float thumb40X = box.Left + 12f + 0.40f * (box.Width - 24f);
        host.PointerDown(new Point(thumb40X, midY));
        Assert.True(slider.IsDragging);
        Assert.True(slider.IsTagShown);

        for (int i = 0; i < 4; i++) host.AdvanceClock(16);
        Assert.True(slider.ThumbScale > 1.10, $"Expected thumb to swell during drag, got {slider.ThumbScale:F3}");
        Assert.True(slider.Press > 0.35, $"Expected track press thickening, got {slider.Press:F3}");

        // Move fast toward 75% to build sway velocity
        float x75 = box.Left + 12f + 0.75f * (box.Width - 24f);
        host.PointerMove(new Point(x75, midY));
        host.AdvanceClock(16);
        Assert.True(slider.CurrentValue >= 70 && slider.CurrentValue <= 80);
        Assert.True(Math.Abs(slider.SwayVelocity) > 10.0, $"Expected swaying tag velocity, got {slider.SwayVelocity:F2}");

        // 2. Overscroll past 100% (right end) -> rubber-band stretch + trailing icon pushed outward
        host.PointerMove(new Point(box.Right + 110f, midY));
        Assert.Equal(100.0, slider.CurrentValue);
        Assert.True(slider.Over > 5.0 && slider.Over < ElasticSliderPhysics.Stretch, $"Expected positive stretch, got {slider.Over:F2}");
        Assert.NotNull(trailing.GetStyleOverride("transform"));
        Assert.Null(leading.GetStyleOverride("transform"));

        // 3. Overscroll past 0% (left end) -> negative rubber-band stretch + leading icon pushed outward
        host.PointerMove(new Point(box.Left - 110f, midY));
        Assert.Equal(0.0, slider.CurrentValue);
        Assert.True(slider.Over < -5.0 && slider.Over > -ElasticSliderPhysics.Stretch, $"Expected negative stretch, got {slider.Over:F2}");
        Assert.NotNull(leading.GetStyleOverride("transform"));
        Assert.Null(trailing.GetStyleOverride("transform"));

        // 4. Release -> SnapBackSpring returns stretch to 0, thumb returns to 1.0, ValueCommitted fires once
        int commitsBefore = committed.Count;
        host.PointerUp(new Point(box.Left - 110f, midY));
        Assert.False(slider.IsDragging);
        Assert.Equal(commitsBefore + 1, committed.Count);
        Assert.Equal(0.0, committed[^1]);
        Assert.True(slider.IsTagShown, "Value tag should linger for 700 ms after release.");

        // Step animations through snap-back + 700 ms linger + tag exit
        for (int i = 0; i < 120; i++)
        {
            host.AdvanceClock(16);
        }
        Assert.Equal(0.0, slider.Over, 2);
        Assert.Equal(1.0, slider.ThumbScale, 2);
        Assert.Equal(0.0, slider.Press, 2);
        Assert.False(slider.IsTagShown);
        Assert.Equal(1.0, slider.ReadoutOpacity, 2);
        Assert.Null(leading.GetStyleOverride("transform"));
        Assert.Null(trailing.GetStyleOverride("transform"));

        // ZERO DOM rebuilds across the entire drag, stretch, sway, snap-back, and linger lifecycle!
        Assert.Equal(buildsAfterMount, slider.BuildCount);
    }

    [Fact]
    public void Detents_TickPop_ClickableMarkLabels_AndKeyboardWallBounce()
    {
        using var host = new ArcTestHost(width: 480f, height: 220f);
        var committed = new List<double>();

        var slider = new ElasticSlider
        {
            Label = "Brightness",
            DefaultValue = 20,
            Minimum = 0,
            Maximum = 100,
            SmallChange = 5,
            Marks =
            [
                new SliderMark(0, "Off"),
                new SliderMark(25, "25"),
                new SliderMark(50, "50"),
                new SliderMark(75, "75"),
                new SliderMark(100, "Max"),
            ],
            ValueCommitted = v => committed.Add(v),
        };
        host.Mount(new Div { Class = "w-[360px] p-6", Children = [slider] });

        var rail = host.FindBySlot("arc-elastic-slider-rail")!;
        var control = host.FindBySlot("arc-elastic-slider-control")!;
        var marksSurface = host.FindBySlot("arc-elastic-slider-marks")!;
        var box = rail.GetBoundingClientRect();
        float trackW = box.Width - 24f;

        // 1. Drag to 4px away from mark 50 (inside 7 px detent reach) -> clicks to 50 and triggers tick pop!
        float xStart = box.Left + 12f + 0.20f * trackW;
        float xNear50 = box.Left + 12f + 0.50f * trackW - 4f;
        host.PointerDown(new Point(xStart, box.Center.Y));
        host.PointerMove(new Point(xNear50, box.Center.Y));
        Assert.Equal(50.0, slider.CurrentValue);

        host.AdvanceClock(64);
        Assert.True(slider.TickScale(2) > 1.2, $"Expected detent tick #2 to pop > 1.2x, got {slider.TickScale(2):F2}");
        host.PointerUp(new Point(xNear50, box.Center.Y));
        for (int i = 0; i < 80; i++) host.AdvanceClock(16);

        // 2. Click the "75" mark label directly under the track -> springs to 75 and commits
        var marksBox = marksSurface.GetBoundingClientRect();
        float x75Label = marksBox.Left + 12f + 0.75f * (marksBox.Width - 24f);
        host.ClickAt(new Point(x75Label, marksBox.Center.Y));
        Assert.Equal(75.0, slider.CurrentValue);
        Assert.Equal(75.0, committed[^1]);

        // 3. Keyboard stepping: ArrowRight (+5 -> 80), Shift+ArrowRight (+10 -> 90), End (100)
        host.KeyDown(control, PhysicalKey.ArrowRight, "ArrowRight");
        Assert.Equal(80.0, slider.CurrentValue);
        host.KeyDown(control, PhysicalKey.ArrowRight, "ArrowRight", KeyModifiers.Shift);
        Assert.Equal(90.0, slider.CurrentValue);
        host.KeyDown(control, PhysicalKey.End, "End");
        Assert.Equal(100.0, slider.CurrentValue);

        // 4. ArrowRight at Maximum: value stays 100, does NOT commit, AND track bounces outward!
        int commitsAtMax = committed.Count;
        host.KeyDown(control, PhysicalKey.ArrowRight, "ArrowRight");
        Assert.Equal(100.0, slider.CurrentValue);
        Assert.Equal(commitsAtMax, committed.Count);
        host.AdvanceClock(32);
        Assert.True(slider.Over > 1.0, $"Expected positive wall-bounce stretch at max, got {slider.Over:F2}");

        for (int i = 0; i < 80; i++) host.AdvanceClock(16);
        Assert.Equal(0.0, slider.Over, 2);
    }

    [Fact]
    public void GalleryDemoRegistration_IncludesAllOfficialArcGallerySections()
    {
        var entry = GalleryCatalog.AllComponents.Single(e => e.Slug == "elastic-slider");
        var spec = ComponentDemoRegistry.Get(entry);
        Assert.True(spec.Examples.Count >= 5);
        Assert.Equal("Rubber band", spec.Examples[0].Title);
        Assert.Equal("Detents", spec.Examples[1].Title);
        Assert.Equal("Steps and format", spec.Examples[2].Title);
        Assert.Equal("Photo editor adjustments", spec.Examples[3].Title);
        Assert.Equal("Disabled", spec.Examples[4].Title);
        Assert.NotNull(spec.Examples[0].Playground);
        Assert.True(spec.ApiProps.Count >= 15);
    }

    [Fact]
    public void VisualSnapshots_RenderDefault_Interactive_AndDarkTheme()
    {
        Directory.CreateDirectory(ShotDir);

        // 1. Default light theme: all official ArcGallery ElasticSlider demos
        ArcThemeManager.Apply(ArcThemeState.Default);
        RenderWithRealFonts(
            width: 560f,
            height: 760f,
            clear: ArcThemeManager.Tokens.Background,
            node: BuildGalleryShowcaseStack(),
            outPath: Path.Combine(ShotDir, "ElasticSlider_default.png"));

        // 2. Interactive state: rubber-band stretched right + mid-drag swaying tag + detent pop & focus ring
        ArcThemeManager.Apply(ArcThemeState.Default);
        RenderInteractiveSnapshot(Path.Combine(ShotDir, "ElasticSlider_interactive.png"));

        // 3. Dark theme state: all official ArcGallery ElasticSlider demos in dark mode
        ArcThemeManager.Apply(ArcThemeState.Default with { Appearance = ArcAppearance.Dark });
        try
        {
            RenderWithRealFonts(
                width: 560f,
                height: 760f,
                clear: ArcThemeManager.Tokens.Background,
                node: BuildGalleryShowcaseStack(),
                outPath: Path.Combine(ShotDir, "ElasticSlider_dark.png"));
        }
        finally
        {
            ArcThemeManager.Apply(ArcThemeState.Default);
        }

        Assert.True(new FileInfo(Path.Combine(ShotDir, "ElasticSlider_default.png")).Length > 2_000);
        Assert.True(new FileInfo(Path.Combine(ShotDir, "ElasticSlider_interactive.png")).Length > 2_000);
        Assert.True(new FileInfo(Path.Combine(ShotDir, "ElasticSlider_dark.png")).Length > 2_000);
    }

    private static Node BuildGalleryShowcaseStack() => new Div
    {
        Class = "flex w-full flex-col items-center gap-6 bg-background p-7",
        Children =
        [
            new ElasticSlider
            {
                Label = "Volume",
                DefaultValue = 40,
                StartIcon = ArcIcons.Minus,
                EndIcon = ArcIcons.Volume2,
                ValueFormatter = v => $"{v:0}%",
                Class = "max-w-[460px]",
            },
            new ElasticSlider
            {
                Label = "Brightness",
                DefaultValue = 50,
                StartIcon = ArcIcons.Moon,
                EndIcon = ArcIcons.Sparkles,
                Marks =
                [
                    new SliderMark(0, "Off"),
                    new SliderMark(25, "25"),
                    new SliderMark(50, "50"),
                    new SliderMark(75, "75"),
                    new SliderMark(100, "Max"),
                ],
                Class = "max-w-[460px]",
            },
            new ElasticSlider
            {
                Label = "Zoom",
                Minimum = 0.5,
                Maximum = 3.0,
                SmallChange = 0.1,
                DefaultValue = 1.0,
                StartIcon = ArcIcons.ZoomOut,
                EndIcon = ArcIcons.ZoomIn,
                ValueFormatter = v => $"{v:0.0}×",
                Marks = [new SliderMark(1), new SliderMark(2)],
                Class = "max-w-[460px]",
            },
            new ElasticSliderDemo.PhotoAdjustmentsDemo(),
            new ElasticSlider
            {
                Label = "Contrast (disabled)",
                DefaultValue = 30,
                Disabled = true,
                Class = "max-w-[460px]",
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
        pipeline.SetViewport(new Size(560f, 480f), 2f);
        var clock = new ManualUIClock();
        using var backend = new SoftwareRenderBackend();
        var root = new UIRoot { Pipeline = pipeline, Clock = clock };
        ArcTheme.Attach(root);

        var stretchedSlider = new ElasticSlider
        {
            Label = "Volume",
            DefaultValue = 100,
            StartIcon = ArcIcons.Minus,
            EndIcon = ArcIcons.Volume2,
            ValueFormatter = v => $"{v:0}%",
            Class = "max-w-[420px]",
        };

        var swayingSlider = new ElasticSlider
        {
            Label = "Output gain",
            DefaultValue = 20,
            StartIcon = ArcIcons.Minus,
            EndIcon = ArcIcons.Volume2,
            ValueFormatter = v => $"{v:0}%",
            Class = "max-w-[420px]",
        };

        var detentSlider = new ElasticSlider
        {
            Label = "Brightness",
            DefaultValue = 25,
            StartIcon = ArcIcons.Moon,
            EndIcon = ArcIcons.Sparkles,
            Marks =
            [
                new SliderMark(0, "Off"),
                new SliderMark(25, "25"),
                new SliderMark(50, "50"),
                new SliderMark(75, "75"),
                new SliderMark(100, "Max"),
            ],
            Class = "max-w-[420px]",
        };

        root.Mount(new Div
        {
            Class = "flex w-full flex-col items-center gap-12 bg-background px-10 py-10",
            Children = [stretchedSlider, swayingSlider, detentSlider],
        });
        RunFrames(root);

        var rails = FindAll(root.RootElement, e => e.GetAttribute("data-slot") == "arc-elastic-slider-rail");
        var controls = FindAll(root.RootElement, e => e.GetAttribute("data-slot") == "arc-elastic-slider-control");
        Assert.Equal(3, rails.Count);

        // 1. Pull slider #1 hard past its right limit so rubber-band stretch, thin track, pushed icon & tag show
        var box0 = rails[0].GetBoundingClientRect();
        TimeSpan t = TimeSpan.FromMilliseconds(16);
        float thumb100X = box0.Right - 12f;
        root.Input.DispatchPointer(new RawPointerEvent(RawPointerEventType.Down, PointerType.Mouse, 1, new Point(thumb100X, box0.Center.Y), PointerButtons.Left, PointerButtons.Left, KeyModifiers.None, t));
        root.Input.DispatchPointer(new RawPointerEvent(RawPointerEventType.Move, PointerType.Mouse, 1, new Point(box0.Right + 130f, box0.Center.Y), PointerButtons.None, PointerButtons.Left, KeyModifiers.None, t + TimeSpan.FromMilliseconds(16)));

        // Advance so thumb swell (1.28x), press thickening, and tag fade-in reach full clarity
        for (int i = 0; i < 12; i++)
        {
            clock.Advance(TimeSpan.FromMilliseconds(16));
            RunFrames(root);
        }

        // 2. Drag slider #2 rapidly to the right so the floating value tag clearly tilts & lags behind
        var box1 = rails[1].GetBoundingClientRect();
        float startX1 = box1.Left + 12f + 0.20f * (box1.Width - 24f);
        float midX1 = box1.Left + 12f + 0.72f * (box1.Width - 24f);
        t = clock.Now;
        root.Input.DispatchPointer(new RawPointerEvent(RawPointerEventType.Down, PointerType.Mouse, 2, new Point(startX1, box1.Center.Y), PointerButtons.Left, PointerButtons.Left, KeyModifiers.None, t));
        for (int i = 0; i < 8; i++)
        {
            clock.Advance(TimeSpan.FromMilliseconds(16));
            RunFrames(root);
        }
        t = clock.Now;
        root.Input.DispatchPointer(new RawPointerEvent(RawPointerEventType.Move, PointerType.Mouse, 2, new Point(midX1, box1.Center.Y), PointerButtons.None, PointerButtons.Left, KeyModifiers.None, t));
        clock.Advance(TimeSpan.FromMilliseconds(16));
        RunFrames(root);
        clock.Advance(TimeSpan.FromMilliseconds(16));
        RunFrames(root);

        // 3. Step slider #3 onto detent 50 via keyboard so the 2px focus ring, value tag, and detent tick pop all show
        controls[2].Focus();
        for (int s = 0; s < 25; s++)
        {
            root.Input.DispatchKey(new RawKeyEvent(RawKeyEventType.Down, PhysicalKey.ArrowRight, KeyModifiers.None, false, 0, clock.Now, "ArrowRight"));
        }
        for (int i = 0; i < 6; i++)
        {
            clock.Advance(TimeSpan.FromMilliseconds(16));
            RunFrames(root);
        }

        Assert.True(stretchedSlider.Over > 12.0, $"Expected stretched Over > 12 px, got {stretchedSlider.Over:F2}");
        Assert.True(swayingSlider.IsTagShown);
        Assert.True(Math.Abs(swayingSlider.SwayVelocity) > 50.0, $"Expected visible sway velocity, got {swayingSlider.SwayVelocity:F2}");
        Assert.Equal(50.0, detentSlider.CurrentValue);
        Assert.True(detentSlider.TagOpacity > 0.5, $"Expected detentSlider TagOpacity > 0.5, got {detentSlider.TagOpacity:F3}");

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
