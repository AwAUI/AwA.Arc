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
/// 1:1 fidelity verification suite for <see cref="Streamgraph"/> covering TKCode.Arc's 161-point
/// monotone cubic resampling, inside-out layer ordering, Byron &amp; Wattenberg Wiggle / Silhouette / Zero
/// baseline solvers with least-squares leveling, hover crosshair + spotlighting + floating tooltip,
/// interactive legend preview &amp; presence thinning, spring baseline &amp; range morphing, keyboard navigation,
/// zero per-frame DOM rebuilds, Gallery registration, and 2x Retina real-font visual PNG snapshots.
/// </summary>
[Collection("ArcTheme")]
public sealed class StreamgraphFidelityTests
{
    private const string ShotDir = "/Users/token/.gemini/antigravity-cli/brain/6839cff4-3554-4b62-9bb5-3c4e5700bf78/scratch/shots";

    static StreamgraphFidelityTests()
    {
        new ArcGalleryApp().Initialize();
    }

    [Fact]
    public void ByronWattenbergMath_Resample_InsideOutOrder_AndLeveling_MatchTkCodeArc1To1()
    {
        // 1. Inside-out stack order: layer 0 sits in center, odds append above, evens prepend below
        Assert.Equal([4, 2, 0, 1, 3], StreamgraphMath.StackOrder(5, StreamOffset.Wiggle));
        Assert.Equal([4, 2, 0, 1, 3], StreamgraphMath.StackOrder(5, StreamOffset.Silhouette));
        Assert.Equal([0, 1, 2, 3, 4], StreamgraphMath.StackOrder(5, StreamOffset.Zero));

        // 2. Monotone cubic 161-point resampling preserves endpoints, never overshoots, clamps negatives to 0
        double[] raw = [10, 40, 40, 15, -5, 60];
        double[] resampled = StreamgraphMath.Resample(raw, StreamgraphMath.Samples);
        Assert.Equal(StreamgraphMath.Samples, resampled.Length);
        Assert.Equal(10.0, resampled[0], 6);
        Assert.Equal(60.0, resampled[^1], 6);
        Assert.All(resampled, v => Assert.InRange(v, 0.0, 60.0));
        // Flat segment [1..2] at 40 must remain flat (monotone property, zero overshoot!)
        for (int k = 32; k <= 64; k++)
        {
            Assert.Equal(40.0, resampled[k], 6);
        }

        // 3. Wiggle baseline least-squares leveling: mean center == 0 and linear slope == 0
        var (_, series) = StreamgraphDemo.BuildTopicsData(26);
        int count = series.Length;
        int samples = StreamgraphMath.Samples;
        var scaled = new double[count * samples];
        var totals = new double[samples];
        for (int s = 0; s < count; s++)
        {
            double[] vals = [.. series[s].Values];
            StreamgraphMath.ResampleInto(vals, scaled.AsSpan(s * samples, samples));
            for (int j = 0; j < samples; j++) totals[j] += scaled[s * samples + j];
        }

        var stack = StreamgraphMath.StackOrder(count, StreamOffset.Wiggle);
        var baseline = new double[samples];
        StreamgraphMath.ComputeBaseline(StreamOffset.Wiggle, stack, scaled, totals, baseline, samples);

        double mx = (samples - 1) * 0.5;
        double meanCenter = 0.0;
        double slopeNum = 0.0;
        for (int j = 0; j < samples; j++)
        {
            double center = baseline[j] + totals[j] * 0.5;
            meanCenter += center;
            slopeNum += (j - mx) * center;
        }
        meanCenter /= samples;
        Assert.Equal(0.0, meanCenter, 8);
        Assert.Equal(0.0, slopeNum, 6);

        // 4. Silhouette centers exactly at -total / 2; Zero is identically 0
        StreamgraphMath.ComputeBaseline(StreamOffset.Silhouette, stack, scaled, totals, baseline, samples);
        for (int j = 0; j < samples; j++)
        {
            Assert.Equal(-totals[j] * 0.5, baseline[j], 10);
        }

        var zeroOrder = StreamgraphMath.StackOrder(count, StreamOffset.Zero);
        StreamgraphMath.ComputeBaseline(StreamOffset.Zero, zeroOrder, scaled, totals, baseline, samples);
        Assert.All(baseline, b => Assert.Equal(0.0, b, 10));

        // 5. Category axis picker always includes the latest label and respects 72px spacing
        var (labels26, _) = StreamgraphDemo.BuildTopicsData(26);
        var picks = new List<int>();
        StreamgraphMath.PickCategoryAxisLabels(labels26, 600.0, 72.0, picks);
        Assert.True(picks.Count >= 2 && picks.Count <= 9);
        Assert.Equal(labels26.Length - 1, picks[^1]);
    }

    [Fact]
    public void HoverScrub_Spotlight_LegendFiltering_Keyboard_AndZeroPerFrameDomRebuilds()
    {
        using var host = new ArcTestHost(width: 720f, height: 420f);
        var (labels, series) = StreamgraphDemo.BuildTopicsData(26);

        int? lastIndex = null;
        string? lastKey = null;
        IReadOnlyList<string>? lastHidden = null;

        var chart = new Streamgraph
        {
            Label = "Support tickets by topic",
            Unit = "tickets",
            Offset = StreamOffset.Wiggle,
            ShowDirectLabels = true,
            ShowLegend = true,
            ShowXAxis = true,
            Labels = labels,
            Series = series,
            OnActiveIndexChanged = (idx, key) => { lastIndex = idx; lastKey = key; },
            OnHiddenSeriesChanged = hidden => lastHidden = hidden,
        };
        host.Mount(chart);

        var surface = host.FindBySlot("arc-streamgraph-surface");
        var plotHost = host.FindBySlot("arc-streamgraph-plot");
        Assert.NotNull(surface);
        Assert.NotNull(plotHost);

        int buildsAfterMount = chart.BuildCount;
        var box = surface.GetBoundingClientRect();

        // 1. Hover right in the center of the stream -> isolates a layer, shows crosshair & tooltip with ZERO DOM rebuilds!
        var midPt = new Point(box.X + box.Width * 0.5f, box.Y + 130f);
        host.MoveTo(midPt);
        for (int i = 0; i < 20; i++) host.AdvanceClock(16);

        Assert.NotNull(chart.ActiveIndex);
        Assert.InRange(chart.ActiveIndex!.Value, 11, 14);
        Assert.NotNull(chart.ActiveSeriesKey);
        Assert.Equal(chart.ActiveIndex, lastIndex);
        Assert.Equal(chart.ActiveSeriesKey, lastKey);
        Assert.True(chart.IsolateValue > 0.9, $"Expected isolation near 1.0, got {chart.IsolateValue:F3}");
        Assert.True(chart.CrosshairShown > 0.9, $"Expected crosshair shown near 1.0, got {chart.CrosshairShown:F3}");
        Assert.True(chart.TooltipOpacity > 0.9, $"Expected tooltip visible near 1.0, got {chart.TooltipOpacity:F3}");
        Assert.Contains("tickets", chart.Announcement, StringComparison.Ordinal);

        // Scrub across the stream -> crosshair & tooltip glide smoothly with ZERO Build() calls!
        host.MoveTo(new Point(box.X + box.Width * 0.25f, box.Y + 120f));
        for (int i = 0; i < 15; i++) host.AdvanceClock(16);
        host.MoveTo(new Point(box.X + box.Width * 0.78f, box.Y + 140f));
        for (int i = 0; i < 15; i++) host.AdvanceClock(16);
        Assert.Equal(buildsAfterMount, chart.BuildCount);

        // 2. Keyboard scrubbing & layer isolation (ArrowLeft / ArrowUp / Home / End / Escape)
        host.KeyDown(plotHost, PhysicalKey.Home, "Home");
        Assert.Equal(0, chart.ActiveIndex);
        host.KeyDown(plotHost, PhysicalKey.End, "End");
        Assert.Equal(25, chart.ActiveIndex);
        host.KeyDown(plotHost, PhysicalKey.ArrowLeft, "ArrowLeft");
        Assert.Equal(24, chart.ActiveIndex);
        host.KeyDown(plotHost, PhysicalKey.ArrowUp, "ArrowUp");
        Assert.NotNull(chart.ActiveSeriesKey);
        host.KeyDown(plotHost, PhysicalKey.Escape, "Escape");
        for (int i = 0; i < 15; i++) host.AdvanceClock(16);
        Assert.Null(chart.ActiveIndex);
        Assert.Null(chart.ActiveSeriesKey);
        Assert.Equal(buildsAfterMount, chart.BuildCount);

        // 3. Click legend pill -> smoothly thins layer presence to 0 over spring frames (only 1 discrete Build on click, 0 per animation frame)
        var billingPill = host.FindAll(e => e.GetAttribute("data-slot") == "arc-streamgraph-legend-item" && e.TextContent == "Billing").First();
        Assert.Equal("true", billingPill.GetAttribute("aria-pressed"));
        host.Click(billingPill);
        Assert.Equal("false", billingPill.GetAttribute("aria-pressed"));
        Assert.NotNull(lastHidden);
        Assert.Contains("billing", lastHidden!);

        int buildsAfterToggle = chart.BuildCount;
        // Mid-flight presence should be thinning smoothly between 0 and 1
        host.AdvanceClock(16);
        host.AdvanceClock(16);
        host.AdvanceClock(16);
        double midPresence = chart.PresenceOf("billing");
        Assert.True(midPresence < 0.98, $"Expected Billing presence to be thinning, got {midPresence:F3}");

        for (int i = 0; i < 60; i++) host.AdvanceClock(16);
        Assert.Equal(0.0, chart.PresenceOf("billing"), 3);
        Assert.Equal(buildsAfterToggle, chart.BuildCount);
    }

    [Fact]
    public void BaselineAndRangeMorphing_AndGalleryDemoRegistration_WorkEndToEnd()
    {
        // 1. Verify Gallery registration via [ModuleInitializer]
        var entry = GalleryCatalog.AllComponents.Single(e => e.Slug == "streamgraph");
        var spec = ComponentDemoRegistry.Get(entry);
        Assert.True(spec.Examples.Count >= 3);
        Assert.Equal("Support tickets by topic", spec.Examples[0].Title);
        Assert.NotNull(spec.Examples[0].Playground);
        Assert.True(spec.ApiProps.Count >= 12);

        // 2. Mount TopicsOverTimeDemo, switch ranges (26 -> 52 weeks) and baselines (Wiggle -> Silhouette -> Zero)
        using var host = new ArcTestHost(width: 760f, height: 460f);
        host.Mount(new StreamgraphDemo.TopicsOverTimeDemo());

        var silhouetteBtn = host.FindAll(e => e.Tag == "button" && e.TextContent == "Silhouette").First();
        host.Click(silhouetteBtn);
        Assert.Equal("silhouette", host.FindBySlot("arc-streamgraph")?.GetAttribute("data-offset"));
        for (int i = 0; i < 40; i++) host.AdvanceClock(16);

        var zeroBtn = host.FindAll(e => e.Tag == "button" && e.TextContent == "Zero").First();
        host.Click(zeroBtn);
        Assert.Equal("zero", host.FindBySlot("arc-streamgraph")?.GetAttribute("data-offset"));
        for (int i = 0; i < 40; i++) host.AdvanceClock(16);

        var w52Btn = host.FindAll(e => e.Tag == "button" && e.TextContent == "52 weeks").First();
        host.Click(w52Btn);
        for (int i = 0; i < 40; i++) host.AdvanceClock(16);

        using var bmp = host.RenderBitmap();
        Assert.True(ArcTestHost.CountNonColorPixels(bmp, Color.White) > 5000);
    }

    [Fact]
    public void VisualSnapshots_RenderDefault_InteractiveCrosshairAndTooltip_AndDarkTheme()
    {
        Directory.CreateDirectory(ShotDir);

        // 1. Default light theme: official TopicsOverTime (26 weeks, Wiggle) + Silhouette comparison
        ArcThemeManager.Apply(ArcThemeState.Default);
        RenderWithRealFonts(
            width: 760f,
            height: 760f,
            clear: ArcThemeManager.Tokens.Background,
            node: BuildComparisonShowcase(),
            outPath: Path.Combine(ShotDir, "Streamgraph_default.png"));

        // 2. Interactive state: active crosshair, spotlighted Performance layer, dimmed neighbors, crisp floating tooltip!
        ArcThemeManager.Apply(ArcThemeState.Default);
        RenderInteractiveSnapshot(Path.Combine(ShotDir, "Streamgraph_interactive.png"));

        // 3. Dark theme state: TopicsOverTime + Silhouette in dark mode
        ArcThemeManager.Apply(ArcThemeState.Default with { Appearance = ArcAppearance.Dark });
        try
        {
            RenderWithRealFonts(
                width: 760f,
                height: 760f,
                clear: ArcThemeManager.Tokens.Background,
                node: BuildComparisonShowcase(),
                outPath: Path.Combine(ShotDir, "Streamgraph_dark.png"));
        }
        finally
        {
            ArcThemeManager.Apply(ArcThemeState.Default);
        }

        Assert.True(new FileInfo(Path.Combine(ShotDir, "Streamgraph_default.png")).Length > 5_000);
        Assert.True(new FileInfo(Path.Combine(ShotDir, "Streamgraph_interactive.png")).Length > 5_000);
        Assert.True(new FileInfo(Path.Combine(ShotDir, "Streamgraph_dark.png")).Length > 5_000);
    }

    private static Node BuildComparisonShowcase()
    {
        var (labels, series) = StreamgraphDemo.BuildTopicsData(26);
        return new Div
        {
            Class = "flex w-full flex-col gap-5 bg-background p-6",
            Children =
            [
                new StreamgraphDemo.TopicsOverTimeDemo(),
                new Div
                {
                    Class = "flex w-full flex-col rounded-panel border border-border bg-surface p-5",
                    Children =
                    [
                        new Streamgraph
                        {
                            Title = "Silhouette baseline",
                            Description = "Centered symmetrically around the horizontal midpoint",
                            ShowFrame = false,
                            Unit = "tickets",
                            Offset = StreamOffset.Silhouette,
                            Height = 165f,
                            ShowLegend = false,
                            ShowDirectLabels = true,
                            ShowXAxis = true,
                            Labels = labels,
                            Series = series,
                        },
                    ],
                },
            ],
        };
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
        pipeline.SetViewport(new Size(760f, 440f), 2f);
        var clock = new ManualUIClock();
        using var backend = new SoftwareRenderBackend();
        var root = new UIRoot { Pipeline = pipeline, Clock = clock };
        ArcTheme.Attach(root);

        var (labels, series) = StreamgraphDemo.BuildTopicsData(26);
        var chart = new Streamgraph
        {
            Title = "Support tickets by topic (hover spotlight + floating readout)",
            Description = "Crosshair scrubbing week by week · active layer at full chroma · neighbors dimmed to 34%",
            Unit = "tickets",
            Offset = StreamOffset.Wiggle,
            Height = 260f,
            ShowLegend = true,
            ShowDirectLabels = true,
            ShowXAxis = true,
            Labels = labels,
            Series = series,
        };

        root.Mount(new Div
        {
            Class = "flex w-full flex-col bg-background p-6",
            Children = [chart],
        });
        RunFrames(root);

        var surface = FindAll(root.RootElement, e => e.GetAttribute("data-slot") == "arc-streamgraph-surface").Single();
        var box = surface.GetBoundingClientRect();

        // Hover at ~42% across the stream, vertically hitting the center Billing layer
        float hoverX = box.X + box.Width * 0.42f;
        float hoverY = box.Y + 132f;
        root.Input.DispatchPointer(new RawPointerEvent(
            RawPointerEventType.Move,
            PointerType.Mouse,
            1,
            new Point(hoverX, hoverY),
            PointerButtons.None,
            PointerButtons.None,
            KeyModifiers.None,
            TimeSpan.FromMilliseconds(16)));

        for (int i = 0; i < 30; i++)
        {
            clock.Advance(TimeSpan.FromMilliseconds(16));
            RunFrames(root);
        }

        Assert.NotNull(chart.ActiveIndex);
        Assert.NotNull(chart.ActiveSeriesKey);
        Assert.True(chart.TooltipOpacity > 0.95);
        Assert.True(chart.IsolateValue > 0.95);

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
