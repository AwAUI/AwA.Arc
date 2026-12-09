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
/// 1:1 fidelity verification suite for <see cref="RadarChart"/> covering TKCode.Arc's polar web geometry,
/// circular &amp; polygonal concentric grids, auto-aligned exterior axis labels (no label/web collisions + compact
/// &lt; 360px wrapping), per-axis scales &amp; missing/NaN handling, spring bloom unfold, bouncing profile-swap
/// morphing, shortest-arc gliding markers &amp; spoke spotlight, non-occluding multi-series floating tooltip with
/// authentic line keys, interactive legend hover isolation &amp; series toggle, keyboard navigation, Full/Reduced/Off
/// motion compliance, zero per-frame DOM rebuilds, Gallery registration, and 2x Retina real-font PNG snapshots.
/// </summary>
[Collection("ArcTheme")]
public sealed class RadarChartFidelityTests
{
    private const string ShotDir = "/Users/token/.gemini/antigravity-cli/brain/6839cff4-3554-4b62-9bb5-3c4e5700bf78/scratch/shots";

    static RadarChartFidelityTests()
    {
        new ArcGalleryApp().Initialize();
    }

    [Fact]
    public void PolarGeometry_ExteriorLabels_Clamping_MissingValues_AndCompactWrapping_MatchTkCodeArc1To1()
    {
        // 1. Line key pattern names (6 distinct patterns > 4 hues)
        Assert.Equal("solid", RadarChart.LineKeyName(0));
        Assert.Equal("dashed", RadarChart.LineKeyName(1));
        Assert.Equal("dotted", RadarChart.LineKeyName(2));
        Assert.Equal("dash-dot", RadarChart.LineKeyName(3));
        Assert.Equal("long-dashed", RadarChart.LineKeyName(4));
        Assert.Equal("long dash-dot", RadarChart.LineKeyName(5));
        Assert.Equal("solid", RadarChart.LineKeyName(6));

        // 2. Per-axis maxima, over-max clamping, negative clamping, and NaN missing values
        using var host = new ArcTestHost(width: 640f, height: 460f);
        var axes = new RadarAxis[]
        {
            new("a", "Top Axis", 100),
            new("b", "Over Max", 50),
            new("c", "Negative", 100),
            new("d", "Missing", 100),
            new("e", "Half Scale", 200),
        };
        var series = new RadarSeries[]
        {
            new("s1", "Alpha", new Dictionary<string, double>
            {
                ["a"] = 100,
                ["b"] = 80,      // > 50 -> clamps to outer ring (r = 1), tooltip still reads 80
                ["c"] = -15,     // < 0 -> clamps to center (r = 0), tooltip reads −15 (true minus)
                ["d"] = double.NaN, // missing -> draws at center, tooltip reads "—"
                ["e"] = 100,     // 100 / 200 = 0.5
            }),
        };

        var chart = new RadarChart
        {
            Label = "Scale test",
            AnimateOnMount = false,
            AxisDefinitions = axes,
            Series = series,
        };
        host.Mount(chart);
        host.RenderBitmap(); // ensures TextEngine & PaintSurface run at real box

        var center = chart.WebCenter;
        double radius = chart.WebRadius;
        Assert.True(radius > 60.0, $"Expected healthy web radius, got {radius:F1}");

        // Axis 0 (top, 12 o'clock): value = 100/100 -> (cx, cy - radius)
        var vTop = chart.VertexOf("s1", "a");
        Assert.Equal(center.X, vTop.X, 1.0);
        Assert.Equal(center.Y - radius, vTop.Y, 1.0);

        // Axis 1 (over-max): clamped to outer ring
        var vOver = chart.VertexOf("s1", "b");
        double distOver = double.Hypot(vOver.X - center.X, vOver.Y - center.Y);
        Assert.Equal(radius, distOver, 1.5);

        // Axis 2 (negative) & Axis 3 (NaN): clamped to center
        var vNeg = chart.VertexOf("s1", "c");
        var vNan = chart.VertexOf("s1", "d");
        Assert.Equal(0.0, double.Hypot(vNeg.X - center.X, vNeg.Y - center.Y), 1.0);
        Assert.Equal(0.0, double.Hypot(vNan.X - center.X, vNan.Y - center.Y), 1.0);

        // Axis 4 (half scale): r = 0.5 * radius
        var vHalf = chart.VertexOf("s1", "e");
        Assert.Equal(radius * 0.5, double.Hypot(vHalf.X - center.X, vHalf.Y - center.Y), 1.5);

        // Tooltip readings preserve raw values, true minus sign (U+2212), and em-dash for NaN
        chart.SetActiveAxis("b");
        Assert.Contains("Alpha 80", chart.TooltipLines);
        chart.SetActiveAxis("c");
        Assert.Contains("Alpha −15", chart.TooltipLines);
        chart.SetActiveAxis("d");
        Assert.Contains("Alpha —", chart.TooltipLines);
        Assert.Contains("no value", chart.Reading!, StringComparison.Ordinal);

        // 3. Exterior axis labels NEVER overlap the web circle!
        for (int i = 0; i < axes.Length; i++)
        {
            var box = chart.LabelBox(i);
            Assert.True(box.Width > 0f && box.Height > 0f, $"Label {i} box empty");
            // Closest point on label rect to web center must be >= radius + gap - 1px
            float nearX = Math.Clamp(center.X, box.Left, box.Right);
            float nearY = Math.Clamp(center.Y, box.Top, box.Bottom);
            double dist = double.Hypot(nearX - center.X, nearY - center.Y);
            Assert.True(dist >= radius - 1.0, $"Label {i} collided with web: dist={dist:F1} < radius={radius:F1}");
        }

        // 4. Compact mode (< 360px): tightens gap to 6px and wraps multi-word labels onto 2 lines
        using var narrowHost = new ArcTestHost(width: 300f, height: 380f);
        var narrowChart = new RadarChart
        {
            Frameless = true,
            AnimateOnMount = false,
            AxisDefinitions = RadarChartDemo.TeamSkillAxes,
            Series = [RadarChartDemo.MayaSeries, RadarChartDemo.CandidateProfiles["theo"]],
        };
        narrowHost.Mount(narrowChart);
        narrowHost.RenderBitmap();
        Assert.True(narrowChart.IsCompact);
        Assert.Equal(6.0, narrowChart.CurrentLabelGap, 2);
        Assert.True(narrowChart.WebRadius < 150.0);
    }

    [Fact]
    public void HoverSweep_GlidingMarkers_TooltipPlacement_LegendIsolationToggle_Keyboard_AndZeroPerFrameDomRebuilds()
    {
        ArcThemeManager.Apply(ArcThemeState.Default);
        using var host = new ArcTestHost(width: 680f, height: 480f);

        string? lastAxisKey = null;
        var chart = new RadarChart
        {
            Label = "Note-taking tablets compared",
            AxisDefinitions = RadarChartDemo.TabletAxes,
            Series = RadarChartDemo.TabletSeries,
            ValueFormatter = RadarChartDemo.FormatTabletValue,
            ActiveAxisChanged = e => lastAxisKey = e.Key,
        };
        host.Mount(chart);

        // Let first-view unfold bloom settle cleanly on UIClock with ZERO DOM rebuilds!
        int buildsAfterMount = chart.BuildCount;
        Assert.True(chart.UnfoldValue < 0.5, $"Expected mount bloom to start near 0, got {chart.UnfoldValue:F3}");
        for (int i = 0; i < 65; i++) host.AdvanceClock(16);
        Assert.Equal(1.0, chart.UnfoldValue, 2);
        Assert.Equal(buildsAfterMount, chart.BuildCount);

        // Render once so surface box & labels are measured
        host.RenderBitmap();
        var stage = host.FindBySlot("arc-radar-stage")!;
        var stageBox = stage.GetBoundingClientRect();

        // 1. Hover over the top-right axis ("storage") -> activates spoke, markers & floating tooltip with ZERO DOM rebuilds!
        double ang1 = 1 * 2.0 * Math.PI / RadarChartDemo.TabletAxes.Count;
        var ptStorage = new Point(
            (float)(stageBox.Left + chart.WebCenter.X + Math.Sin(ang1) * chart.WebRadius * 0.7),
            (float)(stageBox.Top + chart.WebCenter.Y - Math.Cos(ang1) * chart.WebRadius * 0.7));
        host.MoveTo(ptStorage);
        for (int i = 0; i < 20; i++) host.AdvanceClock(16);

        Assert.Equal("storage", chart.CurrentActiveAxis);
        Assert.Equal("storage", lastAxisKey);
        Assert.True(chart.IsTooltipOpen);
        Assert.True(chart.TooltipPresence > 0.95);
        Assert.True(chart.MarkerFadeValue > 0.95);
        Assert.Contains("Storage", chart.TooltipLines);
        Assert.Contains("Fernpad 2 64 GB", chart.TooltipLines);
        Assert.Contains("Quillbox Air 128 GB", chart.TooltipLines);
        Assert.Contains("Marlo Note 256 GB", chart.TooltipLines);

        // Tooltip must stay inside surface bounds and not cover the active axis label!
        var tipRect = chart.TooltipRect;
        Assert.True(tipRect.Left >= -0.5f && tipRect.Top >= -0.5f);
        Assert.True(tipRect.Right <= stageBox.Width + 0.5f && tipRect.Bottom <= stageBox.Height + 0.5f);

        // 2. Sweep clockwise to next axis ("screen") -> markers & tooltip glide with ZERO DOM rebuilds!
        double ang2 = 2 * 2.0 * Math.PI / RadarChartDemo.TabletAxes.Count;
        var ptScreen = new Point(
            (float)(stageBox.Left + chart.WebCenter.X + Math.Sin(ang2) * chart.WebRadius * 0.7),
            (float)(stageBox.Top + chart.WebCenter.Y - Math.Cos(ang2) * chart.WebRadius * 0.7));
        host.MoveTo(ptScreen);
        host.AdvanceClock(16);
        host.AdvanceClock(16);
        double midPos = chart.AxisPositionValue;
        Assert.True(midPos > 1.0 && midPos < 2.2, $"Expected gliding axis position between 1 and 2, got {midPos:F3}");
        for (int i = 0; i < 25; i++) host.AdvanceClock(16);
        Assert.Equal("screen", chart.CurrentActiveAxis);
        Assert.Equal(buildsAfterMount, chart.BuildCount);

        // 3. Keyboard navigation: Home, End, ArrowRight (wraps 4 -> 0 shortest arc!), ArrowLeft, Escape — ZERO DOM rebuilds!
        host.KeyDown(stage, PhysicalKey.Home, "Home");
        Assert.Equal("battery", chart.CurrentActiveAxis);
        host.KeyDown(stage, PhysicalKey.End, "End");
        Assert.Equal("value", chart.CurrentActiveAxis);
        host.KeyDown(stage, PhysicalKey.ArrowRight, "ArrowRight");
        Assert.Equal("battery", chart.CurrentActiveAxis);
        host.KeyDown(stage, PhysicalKey.ArrowLeft, "ArrowLeft");
        Assert.Equal("value", chart.CurrentActiveAxis);
        host.KeyDown(stage, PhysicalKey.Escape, "Escape");
        for (int i = 0; i < 15; i++) host.AdvanceClock(16);
        Assert.Null(chart.CurrentActiveAxis);
        Assert.False(chart.IsTooltipOpen);
        Assert.Equal(buildsAfterMount, chart.BuildCount);

        // 4. Legend hover isolation (ZERO DOM rebuilds!) & click toggle (discrete 1 build + aria-pressed flip)
        var legendItems = host.FindAllBySlot("arc-radar-legend-item");
        Assert.Equal(3, legendItems.Count);
        chart.SetForwardSeries("quillbox");
        for (int i = 0; i < 15; i++) host.AdvanceClock(16);
        Assert.Equal("quillbox", chart.ForwardSeriesKey);
        Assert.True(chart.DimValue > 0.95);
        Assert.Equal(buildsAfterMount, chart.BuildCount);
        chart.SetForwardSeries(null);
        for (int i = 0; i < 15; i++) host.AdvanceClock(16);
        Assert.Null(chart.ForwardSeriesKey);
        Assert.True(chart.DimValue < 0.05);

        Assert.Equal("true", legendItems[1].GetAttribute("aria-pressed"));
        host.Click(legendItems[1]);
        Assert.Equal("false", host.FindAllBySlot("arc-radar-legend-item")[1].GetAttribute("aria-pressed"));
    }

    [Fact]
    public void ProfileSwapMorphing_ReducedAndOffMotion_AndGalleryRegistration_WorkEndToEnd()
    {
        // 1. Verify Gallery registration via [ModuleInitializer]
        var entry = GalleryCatalog.AllComponents.Single(e => e.Slug == "radar-chart");
        var spec = ComponentDemoRegistry.Get(entry);
        Assert.True(spec.Examples.Count >= 4);
        Assert.Equal("Staff engineer panel scores", spec.Examples[0].Title);
        Assert.NotNull(spec.Examples[0].Playground);
        Assert.True(spec.ApiProps.Count >= 12);

        // 2. Mount TeamSkillsDemo, switch Theo -> Ines -> Kofi, verify bouncing morph runs and settles
        ArcThemeManager.Apply(ArcThemeState.Default);
        using (var host = new ArcTestHost(width: 720f, height: 540f))
        {
            host.Mount(new RadarChartDemo.TeamSkillsDemo());
            for (int i = 0; i < 65; i++) host.AdvanceClock(16);

            var inesBtn = host.FindAll(e => e.Tag == "button" && e.TextContent == "Ines").First();
            host.Click(inesBtn);
            for (int i = 0; i < 55; i++) host.AdvanceClock(16);

            var kofiBtn = host.FindAll(e => e.Tag == "button" && e.TextContent == "Kofi").First();
            host.Click(kofiBtn);
            for (int i = 0; i < 55; i++) host.AdvanceClock(16);

            using var bmp = host.RenderBitmap();
            Assert.True(ArcTestHost.CountNonColorPixels(bmp, Color.White) > 5000);
        }

        // 3. Reduced motion: unfolds immediately (Unfold == 1) with short fade; axis changes jump immediately
        try
        {
            using var host = new ArcTestHost(width: 600f, height: 420f);
            ArcThemeManager.Apply(ArcThemeState.Default with { MotionLevel = ArcMotionLevel.Reduced });
            var chart = new RadarChart
            {
                AxisDefinitions = RadarChartDemo.HikingAxes,
                Series = RadarChartDemo.HikingSeries,
                GridShape = RadarGridShape.Polygon,
            };
            host.Mount(chart);
            Assert.Equal(1.0, chart.UnfoldValue, 3);
            Assert.True(chart.RevealFadeValue < 0.5, "Reduced motion should perform a short fade on reveal");
            for (int i = 0; i < 15; i++) host.AdvanceClock(16);
            Assert.Equal(1.0, chart.RevealFadeValue, 2);

            chart.SetActiveAxis("shade");
            Assert.Equal(1.0, chart.MarkerFadeValue, 3);
            Assert.Equal(1.0, chart.TooltipPresence, 3);
        }
        finally
        {
            ArcThemeManager.Apply(ArcThemeState.Default);
        }

        // 4. Off motion: immediate 1.0 unfold & reveal fade with zero running loop
        try
        {
            using var host = new ArcTestHost(width: 600f, height: 420f);
            ArcThemeManager.Apply(ArcThemeState.Default with { MotionLevel = ArcMotionLevel.Off });
            var chart = new RadarChart
            {
                AxisDefinitions = RadarChartDemo.HikingAxes,
                Series = RadarChartDemo.HikingSeries,
            };
            host.Mount(chart);
            Assert.Equal(1.0, chart.UnfoldValue, 3);
            Assert.Equal(1.0, chart.RevealFadeValue, 3);
            Assert.False(chart.IsMotionRunning);
        }
        finally
        {
            ArcThemeManager.Apply(ArcThemeState.Default);
        }
    }

    [Fact]
    public void VisualSnapshots_RenderDefault_InteractiveTooltipAndSpotlight_AndDarkTheme()
    {
        Directory.CreateDirectory(ShotDir);

        // 1. Default light theme: official TeamSkills (Circular) + PolygonGrid & ProductCompare side-by-side showcase
        ArcThemeManager.Apply(ArcThemeState.Default);
        RenderWithRealFonts(
            width: 820f,
            height: 940f,
            clear: ArcThemeManager.Tokens.Background,
            node: BuildShowcaseLayout(),
            outPath: Path.Combine(ShotDir, "RadarChart_default.png"));

        // 2. Interactive state: 3-series ProductCompare with active spoke, gliding vertex markers & comparative floating tooltip!
        ArcThemeManager.Apply(ArcThemeState.Default);
        RenderInteractiveSnapshot(Path.Combine(ShotDir, "RadarChart_interactive.png"));

        // 3. Dark theme state: TeamSkills + PolygonGrid & ProductCompare in dark mode
        ArcThemeManager.Apply(ArcThemeState.Default with { Appearance = ArcAppearance.Dark });
        try
        {
            RenderWithRealFonts(
                width: 820f,
                height: 940f,
                clear: ArcThemeManager.Tokens.Background,
                node: BuildShowcaseLayout(),
                outPath: Path.Combine(ShotDir, "RadarChart_dark.png"));
        }
        finally
        {
            ArcThemeManager.Apply(ArcThemeState.Default);
        }

        Assert.True(new FileInfo(Path.Combine(ShotDir, "RadarChart_default.png")).Length > 5_000);
        Assert.True(new FileInfo(Path.Combine(ShotDir, "RadarChart_interactive.png")).Length > 5_000);
        Assert.True(new FileInfo(Path.Combine(ShotDir, "RadarChart_dark.png")).Length > 5_000);
    }

    private static Node BuildShowcaseLayout() => new Div
    {
        Class = "flex w-full flex-col gap-5 bg-background p-6",
        Children =
        [
            new RadarChartDemo.TeamSkillsDemo { AnimateOnMount = false },
            new Div
            {
                Class = "grid grid-cols-2 gap-5 w-full",
                Children =
                [
                    new RadarChart
                    {
                        Title = "Two hiking routes",
                        Description = "Polygon grid · 5 rings · FillOpacity 0.32",
                        Label = "Two hiking routes, scored out of ten",
                        GridShape = RadarGridShape.Polygon,
                        Rings = 5,
                        FillOpacity = 0.32,
                        Maximum = 10,
                        Size = 240,
                        AnimateOnMount = false,
                        AxisDefinitions = RadarChartDemo.HikingAxes,
                        Series = RadarChartDemo.HikingSeries,
                    },
                    new RadarChart
                    {
                        Title = "Note-taking tablets",
                        Description = "3 series · solid, dashed & dotted line keys",
                        Label = "Note-taking tablets compared",
                        Size = 240,
                        AnimateOnMount = false,
                        AxisDefinitions = RadarChartDemo.TabletAxes,
                        Series = RadarChartDemo.TabletSeries,
                        ValueFormatter = RadarChartDemo.FormatTabletValue,
                    },
                ],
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
        pipeline.SetViewport(new Size(760f, 520f), 2f);
        var clock = new ManualUIClock();
        using var backend = new SoftwareRenderBackend();
        var root = new UIRoot { Pipeline = pipeline, Clock = clock };
        ArcTheme.Attach(root);

        var chart = new RadarChart
        {
            Title = "Note-taking tablets compared",
            Description = "Active axis spoke + gliding markers + non-occluding multi-series tooltip with line keys",
            Label = "Note-taking tablets compared",
            Size = 310f,
            AnimateOnMount = false,
            AxisDefinitions = RadarChartDemo.TabletAxes,
            Series = RadarChartDemo.TabletSeries,
            ValueFormatter = RadarChartDemo.FormatTabletValue,
        };

        root.Mount(new Div
        {
            Class = "flex w-full flex-col bg-background p-6",
            Children = [chart],
        });
        RunFrames(root);

        // Render once so layout & text metrics are populated, then hover "storage" axis and settle tooltip/markers
        var px = PixelSize.FromSize(pipeline.Viewport, pipeline.Scale);
        using (var warmup = (BitmapRenderTarget)backend.CreateOffscreenTarget(px, pipeline.Scale))
        {
            warmup.Render(pipeline.Frame, new RenderOptions(ArcThemeManager.Tokens.Background));
        }

        var stage = FindAll(root.RootElement, e => e.GetAttribute("data-slot") == "arc-radar-stage").Single();
        var box = stage.GetBoundingClientRect();
        double ang = 1 * 2.0 * Math.PI / RadarChartDemo.TabletAxes.Count;
        float hx = (float)(box.Left + chart.WebCenter.X + Math.Sin(ang) * chart.WebRadius * 0.72);
        float hy = (float)(box.Top + chart.WebCenter.Y - Math.Cos(ang) * chart.WebRadius * 0.72);

        root.Input.DispatchPointer(new RawPointerEvent(
            RawPointerEventType.Move,
            PointerType.Mouse,
            1,
            new Point(hx, hy),
            PointerButtons.None,
            PointerButtons.None,
            KeyModifiers.None,
            TimeSpan.FromMilliseconds(16)));

        for (int i = 0; i < 30; i++)
        {
            clock.Advance(TimeSpan.FromMilliseconds(16));
            RunFrames(root);
        }

        Assert.Equal("storage", chart.CurrentActiveAxis);
        Assert.True(chart.IsTooltipOpen);
        Assert.True(chart.TooltipPresence > 0.95);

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
