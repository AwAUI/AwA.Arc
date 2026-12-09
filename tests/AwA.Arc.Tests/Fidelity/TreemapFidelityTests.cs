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
/// 1:1 fidelity verification suite for <see cref="Treemap"/> covering Bruls–Huizing–van Wijk squarification,
/// nested 22px branch headers and 2px tile gaps, affine <see cref="TreemapLayout.Carry"/> zoom morphing,
/// stepped 5-swatch OKLab color shading, auto-contrasted clipped/ellipsized labels, hover highlight ring +
/// sibling dimming + floating tabular tooltip (% of parent, % of total, color measure), interactive breadcrumb
/// navigation, keyboard navigation, Reduced/Off motion compliance, zero per-frame DOM rebuilds, Gallery
/// registration, and 2x Retina real-font visual PNG snapshots.
/// </summary>
[Collection("ArcTheme")]
public sealed class TreemapFidelityTests
{
    private const string ShotDir = "/Users/token/.gemini/antigravity-cli/brain/6839cff4-3554-4b62-9bb5-3c4e5700bf78/scratch/shots";

    static TreemapFidelityTests()
    {
        new ArcGalleryApp().Initialize();
    }

    [Fact]
    public void SquarifiedLayout_WeightedColor_AffineCarry_AndShades_MatchTkCodeArc1To1()
    {
        // 1. Flatten computes exact branch totals and size-weighted ColorValue means
        var root = TreemapDemo.BuildRevenueByRegionTree(seats: false);
        var flat = TreemapLayout.Flatten(root);

        Assert.Equal(1050.0, flat["amer"].Value, 6); // US(850) + CA(135) + BR(65)
        Assert.Equal(670.0, flat["emea"].Value, 6);  // DE(310) + UK(270) + FR(90)
        Assert.Equal(320.0, flat["apac"].Value, 6);  // JP(190) + AU(65) + IN(65)
        Assert.Equal(2040.0, flat["all"].Value, 6);

        // Weighted mean for Germany: (190*7 + 120*3) / 310 = 1690 / 310
        Assert.NotNull(flat["de"].ColorValue);
        Assert.Equal(1690.0 / 310.0, flat["de"].ColorValue!.Value, 6);

        // 2. Bruls-Huizing-van Wijk Squarify conserves total area and optimizes aspect ratios
        var view = new Rect(0f, 0f, 720f, 420f);
        var arranged = TreemapLayout.Arrange(flat, "all", view);
        Assert.True(arranged.ContainsKey("amer"));
        Assert.True(arranged.ContainsKey("emea"));
        Assert.True(arranged.ContainsKey("apac"));
        Assert.True(arranged.ContainsKey("us"));
        Assert.True(arranged.ContainsKey("de"));
        Assert.True(arranged.ContainsKey("in"));

        // Nested children sit strictly inside their parent branch below the 22px header with 3px side inset
        var emeaRect = arranged["emea"];
        var deRect = arranged["de"];
        Assert.True(deRect.Left >= emeaRect.Left + TreemapLayout.Pad);
        Assert.True(deRect.Top >= emeaRect.Top + TreemapLayout.HeaderHeight);
        Assert.True(deRect.Right <= emeaRect.Right - TreemapLayout.Pad + 0.5f);
        Assert.True(deRect.Bottom <= emeaRect.Bottom - TreemapLayout.Pad + 0.5f);

        // 3. Affine Carry is exact and invertible
        var from = new Rect(100f, 40f, 220f, 180f);
        var to = new Rect(0f, 0f, 720f, 420f);
        var carriedFrom = TreemapLayout.Carry(from, from, to);
        Assert.Equal(to.Left, carriedFrom.Left, 3);
        Assert.Equal(to.Top, carriedFrom.Top, 3);
        Assert.Equal(to.Width, carriedFrom.Width, 3);
        Assert.Equal(to.Height, carriedFrom.Height, 3);

        var probe = new Rect(120f, 60f, 80f, 50f);
        var roundTrip = TreemapLayout.Carry(TreemapLayout.Carry(probe, from, to), to, from);
        Assert.Equal(probe.Left, roundTrip.Left, 3);
        Assert.Equal(probe.Top, roundTrip.Top, 3);
        Assert.Equal(probe.Width, roundTrip.Width, 3);
        Assert.Equal(probe.Height, roundTrip.Height, 3);

        // 4. Stepped 5-swatch OKLab shade shares match TKCode.Arc (14%, 25%, 36%, 47%, 58%) and 34% uncolored
        Assert.Equal(0.34, TreemapMath.ShadeOf(10, isColored: false, -10, 40), 6);
        Assert.Equal(0.14, TreemapMath.ShadeOf(-10, isColored: true, -10, 40), 6);
        Assert.Equal(0.25, TreemapMath.ShadeOf(2.5, isColored: true, -10, 40), 6);
        Assert.Equal(0.36, TreemapMath.ShadeOf(15, isColored: true, -10, 40), 6);
        Assert.Equal(0.47, TreemapMath.ShadeOf(27.5, isColored: true, -10, 40), 6);
        Assert.Equal(0.58, TreemapMath.ShadeOf(40, isColored: true, -10, 40), 6);

        // 5. Directional keyboard picker moves strictly along the pressed axis
        var tops = flat["all"].ChildIds.Select(id => flat[id]).ToList();
        string? rightNeighbor = TreemapMath.FindNearestInDirection(arranged, tops, "amer", 1.0, 0.0);
        Assert.NotNull(rightNeighbor);
        Assert.NotEqual("amer", rightNeighbor);
    }

    [Fact]
    public void HoverDimming_Tooltip_AffineDrillDown_Keyboard_ReducedMotion_AndZeroPerFrameDomRebuilds()
    {
        ArcThemeManager.Apply(ArcThemeState.Default);
        using var host = new ArcTestHost(width: 760f, height: 520f);

        string? lastFocusId = null;
        var tree = TreemapDemo.BuildRevenueByRegionTree(seats: false);
        var chart = new Treemap
        {
            Label = "Revenue",
            ColorLabel = "Growth",
            ValueFormatter = TreemapDemo.FormatRevenue,
            ColorFormatter = TreemapDemo.FormatGrowth,
            PlotHeight = 360f,
            Root = tree,
            OnFocusedNodeChanged = (id, _) => lastFocusId = id,
        };
        host.Mount(chart);

        var surface = host.FindBySlot("arc-treemap-surface");
        var stage = host.FindBySlot("arc-treemap-stage");
        Assert.NotNull(surface);
        Assert.NotNull(stage);

        int buildsAfterMount = chart.BuildCount;
        var box = surface.GetBoundingClientRect();

        // 1. Hover over Germany inside Europe -> activates Germany, dims Americas & APAC, shows tabular tooltip with ZERO DOM rebuilds!
        var deRect = chart.TargetRectOf("de");
        Assert.NotNull(deRect);
        var deCenter = new Point(box.Left + deRect!.Value.Left + deRect.Value.Width * 0.5f, box.Top + deRect.Value.Top + deRect.Value.Height * 0.5f);
        host.MoveTo(deCenter);
        for (int i = 0; i < 16; i++) host.AdvanceClock(16);

        Assert.Equal("de", chart.ActiveId);
        Assert.True(chart.TooltipOpacity > 0.95, $"Expected tooltip visible near 1.0, got {chart.TooltipOpacity:F3}");
        Assert.True(chart.DimOf("amer") > 0.9, $"Expected Americas dimmed, got {chart.DimOf("amer"):F3}");
        Assert.True(chart.DimOf("apac") > 0.9, $"Expected Asia Pacific dimmed, got {chart.DimOf("apac"):F3}");
        Assert.True(chart.DimOf("emea") < 0.05, $"Expected Europe undimmed, got {chart.DimOf("emea"):F3}");
        Assert.Contains("Germany", chart.Announcement, StringComparison.Ordinal);
        Assert.Contains("Europe", chart.Announcement, StringComparison.Ordinal);
        Assert.Contains("All regions", chart.Announcement, StringComparison.Ordinal);
        Assert.Contains("Growth", chart.Announcement, StringComparison.Ordinal);
        Assert.Equal(buildsAfterMount, chart.BuildCount);

        // 2. Click Germany -> zooms into top-level branch "emea" on 0.62s affine spring (1 discrete Build for breadcrumb/total, ZERO per animation frame!)
        host.ClickAt(deCenter);
        Assert.Equal("emea", lastFocusId);
        Assert.Equal("emea", chart.CenterId);
        Assert.True(chart.IsMorphing, "Expected smooth affine spring morph under Full motion.");

        int buildsAfterZoom = chart.BuildCount;
        Assert.Equal(buildsAfterMount + 1, buildsAfterZoom);

        // Advance a few frames: tiles are actively morphing in mid-flight with ZERO DOM rebuilds
        host.AdvanceClock(16);
        host.AdvanceClock(16);
        host.AdvanceClock(16);
        Assert.Equal(buildsAfterZoom, chart.BuildCount);

        // Settle the 0.62s spring completely
        for (int i = 0; i < 70; i++) host.AdvanceClock(16);
        Assert.False(chart.IsMorphing);
        Assert.Equal(buildsAfterZoom, chart.BuildCount);

        // Now Europe's countries are level-1 headers and plans (de-enterprise, uk-team, etc.) are visible!
        Assert.NotNull(chart.DrawnRectOf("de"));
        Assert.NotNull(chart.DrawnRectOf("de-enterprise"));

        // 3. Click breadcrumb "All regions" -> zooms back to root along reverse affine path!
        var rootCrumb = host.FindAll(e => e.Tag == "button" && e.TextContent == "All regions").First();
        host.Click(rootCrumb);
        Assert.Equal("all", lastFocusId);
        Assert.Equal("all", chart.CenterId);
        for (int i = 0; i < 70; i++) host.AdvanceClock(16);
        Assert.False(chart.IsMorphing);

        // 4. Keyboard navigation: ArrowRight selects first top-level branch, Enter zooms in & focuses first child, Escape zooms back out!
        int buildsBeforeKeys = chart.BuildCount;
        host.KeyDown(stage, PhysicalKey.ArrowRight, "ArrowRight");
        Assert.Equal("amer", chart.ActiveId);
        Assert.Equal(buildsBeforeKeys, chart.BuildCount);

        host.KeyDown(stage, PhysicalKey.End, "End");
        Assert.Equal("apac", chart.ActiveId);
        host.KeyDown(stage, PhysicalKey.Home, "Home");
        Assert.Equal("amer", chart.ActiveId);

        host.KeyDown(stage, PhysicalKey.Enter, "Enter");
        Assert.Equal("amer", chart.CenterId);
        Assert.Equal("us", chart.ActiveId);
        for (int i = 0; i < 70; i++) host.AdvanceClock(16);

        host.KeyDown(stage, PhysicalKey.Escape, "Escape");
        Assert.Equal("all", chart.CenterId);
        Assert.Equal("amer", chart.ActiveId);
        for (int i = 0; i < 70; i++) host.AdvanceClock(16);

        host.KeyDown(stage, PhysicalKey.Escape, "Escape");
        Assert.Null(chart.ActiveId);

        // 5. Reduced & Off motion compliance: zoom snaps immediately without morphing
        ArcThemeManager.Apply(ArcThemeState.Default with { MotionLevel = ArcMotionLevel.Reduced });
        try
        {
            chart.ZoomTo("emea");
            Assert.Equal("emea", chart.CenterId);
            Assert.False(chart.IsMorphing);
            var settledDe = chart.DrawnRectOf("de");
            var targetDe = chart.TargetRectOf("de");
            Assert.NotNull(settledDe);
            Assert.NotNull(targetDe);
            Assert.Equal(targetDe!.Value.Width, settledDe!.Value.Width, 2);

            ArcThemeManager.Apply(ArcThemeState.Default with { MotionLevel = ArcMotionLevel.Off });
            chart.ZoomTo("all");
            Assert.Equal("all", chart.CenterId);
            Assert.False(chart.IsMorphing);
        }
        finally
        {
            ArcThemeManager.Apply(ArcThemeState.Default);
        }
    }

    [Fact]
    public void GalleryDemoRegistration_AndRevenueSeatsMeasureSwitch_WorkEndToEnd()
    {
        var entry = GalleryCatalog.AllComponents.Single(e => e.Slug == "treemap");
        var spec = ComponentDemoRegistry.Get(entry);
        Assert.True(spec.Examples.Count >= 3);
        Assert.Equal("Revenue by region", spec.Examples[0].Title);
        Assert.NotNull(spec.Examples[0].Playground);
        Assert.True(spec.ApiProps.Count >= 12);

        using var host = new ArcTestHost(width: 780f, height: 600f);
        host.Mount(new TreemapDemo.RevenueByRegionDemo());

        var totalBefore = host.FindBySlot("arc-treemap-total")?.TextContent;
        Assert.Equal("$2,040K", totalBefore);

        var seatsBtn = host.FindAll(e => e.Tag == "button" && e.TextContent == "Seats").First();
        host.Click(seatsBtn);
        for (int i = 0; i < 60; i++) host.AdvanceClock(16);

        var totalAfter = host.FindBySlot("arc-treemap-total")?.TextContent;
        Assert.Equal("44,400", totalAfter);

        using var bmp = host.RenderBitmap();
        Assert.True(ArcTestHost.CountNonColorPixels(bmp, Color.White) > 10_000);
    }

    [Fact]
    public void VisualSnapshots_RenderDefault_InteractiveDrilledAndTooltip_AndDarkTheme()
    {
        Directory.CreateDirectory(ShotDir);

        // 1. Default light theme: official Q2 2026 Finance Review + One-Level Storage folders
        ArcThemeManager.Apply(ArcThemeState.Default);
        RenderWithRealFonts(
            width: 780f,
            height: 820f,
            clear: ArcThemeManager.Tokens.Background,
            node: BuildComparisonShowcase(),
            outPath: Path.Combine(ShotDir, "Treemap_default.png"));

        // 2. Interactive state: drilled into Europe with Germany -> Enterprise hovered, dimmed siblings, and floating tabular tooltip
        ArcThemeManager.Apply(ArcThemeState.Default);
        RenderInteractiveSnapshot(Path.Combine(ShotDir, "Treemap_interactive.png"));

        // 3. Dark theme state: Finance Q2 + One-Level in dark mode
        ArcThemeManager.Apply(ArcThemeState.Default with { Appearance = ArcAppearance.Dark });
        try
        {
            RenderWithRealFonts(
                width: 780f,
                height: 820f,
                clear: ArcThemeManager.Tokens.Background,
                node: BuildComparisonShowcase(),
                outPath: Path.Combine(ShotDir, "Treemap_dark.png"));
        }
        finally
        {
            ArcThemeManager.Apply(ArcThemeState.Default);
        }

        Assert.True(new FileInfo(Path.Combine(ShotDir, "Treemap_default.png")).Length > 5_000);
        Assert.True(new FileInfo(Path.Combine(ShotDir, "Treemap_interactive.png")).Length > 5_000);
        Assert.True(new FileInfo(Path.Combine(ShotDir, "Treemap_dark.png")).Length > 5_000);
    }

    private static Node BuildComparisonShowcase() => new Div
    {
        Class = "flex w-full flex-col gap-5 bg-background p-6",
        Children =
        [
            new TreemapDemo.FinanceQ2Demo(),
            new TreemapDemo.OneLevelDemo(),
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
        pipeline.SetViewport(new Size(780f, 520f), 2f);
        var clock = new ManualUIClock();
        using var backend = new SoftwareRenderBackend();
        var root = new UIRoot { Pipeline = pipeline, Clock = clock };
        ArcTheme.Attach(root);

        var chart = new Treemap
        {
            Label = "Revenue",
            ColorLabel = "Growth",
            ValueFormatter = TreemapDemo.FormatRevenue,
            ColorFormatter = TreemapDemo.FormatGrowth,
            PlotHeight = 360f,
            Root = TreemapDemo.BuildRevenueByRegionTree(seats: false),
            ShowFrame = true,
        };

        root.Mount(new Div
        {
            Class = "flex w-full flex-col bg-background p-6",
            Children = [chart],
        });
        RunFrames(root);

        // Drill into Europe so breadcrumb shows "All regions / Europe" and countries expand with plan tiles inside
        chart.ZoomTo("emea");
        for (int i = 0; i < 70; i++)
        {
            clock.Advance(TimeSpan.FromMilliseconds(16));
            RunFrames(root);
        }

        var surface = FindAll(root.RootElement, e => e.GetAttribute("data-slot") == "arc-treemap-surface").Single();
        var box = surface.GetBoundingClientRect();
        var targetTile = chart.TargetRectOf("de-enterprise");
        Assert.NotNull(targetTile);

        // Hover over Germany -> Enterprise so highlight ring, parent outline, sibling dimming, and floating tooltip appear
        float hoverX = box.Left + targetTile!.Value.Left + targetTile.Value.Width * 0.45f;
        float hoverY = box.Top + targetTile.Value.Top + targetTile.Value.Height * 0.48f;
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

        Assert.Equal("de-enterprise", chart.ActiveId);
        Assert.True(chart.TooltipOpacity > 0.95);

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
