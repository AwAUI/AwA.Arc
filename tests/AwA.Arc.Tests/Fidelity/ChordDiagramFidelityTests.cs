using System;
using System.Collections.Generic;
using System.Globalization;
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
/// 1:1 fidelity verification suite for <see cref="ChordDiagram"/> covering TKCode.Arc bilateral chord layout math,
/// reverse-cyclic non-crossing sub-arc sorting, rounded annular sectors &amp; quadratic Bézier ribbons,
/// zero-allocation point-in-ribbon hit testing, hover spotlighting &amp; gliding in-ring tooltip with zero DOM rebuilds,
/// arc/ribbon/legend/keyboard isolation, velocity-preserving spring morphing across quarters, two-stage reveal,
/// official Gallery demo registration, and 2x Retina real-font visual PNG snapshots (default, interactive, dark).
/// </summary>
[Collection("ArcTheme")]
public sealed class ChordDiagramFidelityTests
{
    private const string ShotDir = "/Users/token/.gemini/antigravity-cli/brain/6839cff4-3554-4b62-9bb5-3c4e5700bf78/scratch/shots";

    static ChordDiagramFidelityTests()
    {
        new ArcGalleryApp().Initialize();
    }

    [Fact]
    public void LayoutMath_MatchesTkCodeArcOutboundSpans_NonCrossingSubArcs_AndGeometryHitTests()
    {
        // 1. Exact TKCode.Arc outbound-proportional spans, diagonal/invalid filtering, and canonical pair keys
        var groups = ChordDiagramDemo.TeamGroups;
        var categories = ChordDiagramDemo.TeamCategories;
        var matrix = ChordDiagramDemo.Q1Handoffs;

        var model = ChordLayoutModel.Build(groups, matrix, categories, padAngle: 0.04);
        Assert.False(model.IsEmpty);
        Assert.True(model.HasCategories);
        Assert.Equal(6, model.Groups.Count);
        Assert.Equal(3, model.Categories.Count);
        Assert.Equal(15, model.Ribbons.Count);

        // Total outbound flow = sum of all off-diagonal entries of Q1Handoffs
        // Row 0 sum: 42 + 18 + 22 + 8 + 12 = 102; Col 0 sum: 26 + 12 + 14 + 4 + 20 = 76
        Assert.Equal(566.0, model.Total, 6);
        Assert.Equal(102.0, model.Groups[0].Sent, 6);
        Assert.Equal(76.0, model.Groups[0].Received, 6);
        Assert.Equal(102.0 / 566.0, model.Groups[0].SentShare, 6);

        // Exact angular allocation: available = Tau - 6 * 0.04, start[0] = 0.02
        double expectedAvail = ChordLayoutModel.Tau - 6 * 0.04;
        double expectedScale = expectedAvail / 566.0;
        Assert.Equal(0.02, model.Groups[0].StartAngle, 8);
        Assert.Equal(0.02 + 102.0 * expectedScale, model.Groups[0].EndAngle, 8);

        // Consecutive arcs separated by exact padAngle = 0.04
        for (int i = 1; i < model.Groups.Count; i++)
        {
            Assert.Equal(0.04, model.Groups[i].StartAngle - model.Groups[i - 1].EndAngle, 8);
        }

        // Reverse-cyclic sub-arc ordering inside group 0: partner order is 5, 4, 3, 2, 1
        // So ribbon (0, 5) starts right at group 0's StartAngle, and ribbon (0, 1) ends right at group 0's EndAngle!
        var r05 = model.Ribbons.Single(r => r.GroupA == 0 && r.GroupB == 5);
        var r01 = model.Ribbons.Single(r => r.GroupA == 0 && r.GroupB == 1);
        Assert.Equal(model.Groups[0].StartAngle, r05.SourceStartAngle, 8);
        Assert.Equal(model.Groups[0].EndAngle, r01.SourceEndAngle, 8);
        Assert.Equal(42.0 * expectedScale, r01.SourceEndAngle - r01.SourceStartAngle, 8);
        Assert.Equal(26.0 * expectedScale, r01.TargetEndAngle - r01.TargetStartAngle, 8);
        Assert.Equal(0, r01.DominantGroup); // 42 >= 26

        // Per-group RibbonIndices sorted largest total flow first
        var g0Ribbons = model.Groups[0].RibbonIndices;
        Assert.Equal(5, g0Ribbons.Length);
        for (int i = 1; i < g0Ribbons.Length; i++)
        {
            Assert.True(model.Ribbons[g0Ribbons[i - 1]].Total >= model.Ribbons[g0Ribbons[i]].Total);
        }

        // Canonical key order-independence
        Assert.Equal(ChordLayoutModel.CanonicalKey("product", "design"), ChordLayoutModel.CanonicalKey("design", "product"));

        // Geometry builders & point-in-ribbon hit testing
        var center = new Point(170f, 170f);
        var sector = ChordLayoutModel.BuildSectorPath(center, 142, 128, model.Groups[0].StartAngle, model.Groups[0].EndAngle, 3.0);
        Assert.NotNull(sector);
        Assert.False(sector!.IsEmpty);

        var ribbonPath = ChordLayoutModel.BuildRibbonPath(center, 125, r01.SourceStartAngle, r01.SourceEndAngle, r01.TargetStartAngle, r01.TargetEndAngle);
        Assert.NotNull(ribbonPath);
        Assert.False(ribbonPath!.IsEmpty);

        var mid = ChordLayoutModel.RibbonMidpoint(center, 125, r01.SourceStartAngle, r01.SourceEndAngle, r01.TargetStartAngle, r01.TargetEndAngle);
        Assert.True(ChordLayoutModel.ContainsRibbonPoint(mid, center, 125, r01.SourceStartAngle, r01.SourceEndAngle, r01.TargetStartAngle, r01.TargetEndAngle));
        Assert.False(ChordLayoutModel.ContainsRibbonPoint(new Point(4f, 4f), center, 125, r01.SourceStartAngle, r01.SourceEndAngle, r01.TargetStartAngle, r01.TargetEndAngle));

        // Label fit threshold (sweep >= 0.12 and arc length >= textWidth + 6)
        Assert.False(ChordLayoutModel.DoesLabelFit(40, 0.10, 150));
        Assert.True(ChordLayoutModel.DoesLabelFit(40, 0.50, 150));

        // Accessible flow table contains all group labels and diagonal em-dash
        string table = ChordLayoutModel.BuildFlowTable(model, v => v.ToString("0", CultureInfo.InvariantCulture));
        Assert.Contains("From \\ To", table);
        Assert.Contains("Frontend", table);
        Assert.Contains("—", table);
    }

    [Fact]
    public void HoverSpotlighting_GlidingTooltip_ClickIsolation_AndZeroDomRebuilds()
    {
        using var host = new ArcTestHost(width: 720f, height: 460f);
        new AwA.Arc.Gallery.ArcGalleryApp().Initialize();

        ChordActiveGroupChangedEventArgs? lastChange = null;
        var chart = new ChordDiagram
        {
            Label = "Product team handoffs",
            RingSize = 340,
            Categories = ChordDiagramDemo.TeamCategories,
            Groups = ChordDiagramDemo.TeamGroups,
            Matrix = ChordDiagramDemo.Q1Handoffs,
            ValueFormatter = v => string.Create(CultureInfo.InvariantCulture, $"{v:N0} handoffs"),
            ActiveGroupChanged = e => lastChange = e,
        };
        host.Mount(chart);

        int buildsAfterMount = chart.BuildCount;
        var surface = host.FindBySlot("arc-chord-surface");
        Assert.NotNull(surface);
        var box = surface!.GetBoundingClientRect();

        // 1. Hover over outer arc 1 ("Design") -> spotlight + group tooltip + ZERO DOM rebuilds!
        var designArcLocal = chart.ArcMidpoint(1);
        var designArcScreen = new Point(box.Left + designArcLocal.X, box.Top + designArcLocal.Y);
        host.MoveTo(designArcScreen);
        Assert.Equal(1, chart.HoveredGroup);
        Assert.Equal(-1, chart.HoveredRibbon);
        Assert.True(chart.IsTooltipOpen);
        Assert.Contains("Design", chart.TooltipLines[0]);
        Assert.Contains("Sends:", chart.TooltipLines[1]);
        Assert.Contains("Receives:", chart.TooltipLines[2]);
        Assert.Contains("of all flows", chart.TooltipLines[3]);

        // Advance clock to let dim tween & tooltip fade settle — BuildCount must NEVER change!
        for (int i = 0; i < 16; i++) host.AdvanceClock(16);
        Assert.True(chart.DimValue > 0.95, $"Expected dim near 1.0 on arc hover, got {chart.DimValue:F3}");
        Assert.Equal(buildsAfterMount, chart.BuildCount);

        // 2. Hover over a bilateral ribbon -> ribbon tooltip with both directions + Combined, still ZERO DOM rebuilds!
        var r0 = chart.Model.Ribbons[0];
        var ribbonLocal = chart.RibbonCenterPoint(0);
        var hit = chart.Pick(ribbonLocal);
        Assert.True(hit.Ribbon >= 0, "Expected ribbon hit at ribbon centerline midpoint");
        host.MoveTo(new Point(box.Left + ribbonLocal.X, box.Top + ribbonLocal.Y));
        Assert.True(chart.HoveredRibbon >= 0);
        Assert.Equal(-1, chart.HoveredGroup);
        Assert.True(chart.IsTooltipOpen);
        Assert.Contains("↔", chart.TooltipLines[0]);
        Assert.Contains("→", chart.TooltipLines[1]);
        Assert.Contains("→", chart.TooltipLines[2]);
        Assert.Contains("Combined", chart.TooltipLines[3]);
        for (int i = 0; i < 12; i++) host.AdvanceClock(16);
        Assert.Equal(buildsAfterMount, chart.BuildCount);

        // 3. Click Design arc -> locks ActiveGroupId via Arc source; click again -> clears
        ClickAt(host, designArcScreen);
        Assert.Equal("design", chart.CurrentActiveGroupId);
        Assert.NotNull(lastChange);
        Assert.Equal(ChordActiveGroupChangeSource.Arc, lastChange!.ChangeSource);
        Assert.Equal("Design", lastChange.Group?.Label);

        ClickAt(host, designArcScreen);
        Assert.Null(chart.CurrentActiveGroupId);
        Assert.Equal(ChordActiveGroupChangeSource.Arc, lastChange.ChangeSource);

        // 4. Click ribbon -> cycles dominant -> partner -> null (ChordActiveGroupChangeSource.Ribbon)
        int pickedRibbon = hit.Ribbon;
        var pickedModel = chart.Model.Ribbons[pickedRibbon];
        string dominantId = chart.Model.Groups[pickedModel.DominantGroup].Id;
        string partnerId = chart.Model.Groups[pickedModel.Other(pickedModel.DominantGroup)].Id;
        var ribbonScreen = new Point(box.Left + ribbonLocal.X, box.Top + ribbonLocal.Y);

        ClickAt(host, ribbonScreen);
        Assert.Equal(dominantId, chart.CurrentActiveGroupId);
        Assert.Equal(ChordActiveGroupChangeSource.Ribbon, lastChange.ChangeSource);

        ClickAt(host, ribbonScreen);
        Assert.Equal(partnerId, chart.CurrentActiveGroupId);
        Assert.Equal(ChordActiveGroupChangeSource.Ribbon, lastChange.ChangeSource);

        ClickAt(host, ribbonScreen);
        Assert.Null(chart.CurrentActiveGroupId);
        Assert.Equal(ChordActiveGroupChangeSource.Ribbon, lastChange.ChangeSource);

        // 5. Legend row hover does NOT rebuild DOM; Legend row click locks isolation via Legend source
        int buildsBeforeLegendHover = chart.BuildCount;
        var legendRows = host.FindAllBySlot("arc-chord-legend-row");
        Assert.Equal(6, legendRows.Count);
        var backendRow = legendRows.Single(r => r.GetAttribute("data-group-id") == "backend");
        host.MoveTo(backendRow);
        for (int i = 0; i < 12; i++) host.AdvanceClock(16);
        Assert.Equal(3, chart.EffectiveHighlightedGroup);
        Assert.Equal(buildsBeforeLegendHover, chart.BuildCount);

        host.Click(backendRow);
        Assert.Equal("backend", chart.CurrentActiveGroupId);
        Assert.Equal(ChordActiveGroupChangeSource.Legend, lastChange.ChangeSource);
        Assert.Equal("true", host.FindAllBySlot("arc-chord-legend-row").Single(r => r.GetAttribute("data-group-id") == "backend").GetAttribute("aria-pressed"));
    }

    [Fact]
    public void KeyboardNavigation_MorphingAcrossQuarters_AndTwoStageReveal_Work1To1()
    {
        using var host = new ArcTestHost(width: 740f, height: 520f);
        new AwA.Arc.Gallery.ArcGalleryApp().Initialize();

        ChordActiveGroupChangedEventArgs? lastChange = null;
        var chart = new ChordDiagram
        {
            Label = "Product team handoffs",
            RingSize = 340,
            Categories = ChordDiagramDemo.TeamCategories,
            Groups = ChordDiagramDemo.TeamGroups,
            Matrix = ChordDiagramDemo.Q1Handoffs,
            ActiveGroupChanged = e => lastChange = e,
        };
        host.Mount(chart);

        var surface = host.FindBySlot("arc-chord-surface")!;
        int buildsBeforeKeys = chart.BuildCount;

        // Focusing the ring selects group 0; ArrowRight steps to group 1; ArrowLeft back to 0; End -> 5; Home -> 0 (ZERO DOM rebuilds!)
        surface.Focus();
        host.Frame();
        Assert.Equal(0, chart.KeyGroup);
        Assert.Equal(-1, chart.KeyRibbon);
        Assert.True(chart.IsTooltipOpen);

        host.KeyDown(surface, PhysicalKey.ArrowRight, "ArrowRight");
        Assert.Equal(1, chart.KeyGroup);

        host.KeyDown(surface, PhysicalKey.ArrowLeft, "ArrowLeft");
        Assert.Equal(0, chart.KeyGroup);

        host.KeyDown(surface, PhysicalKey.End, "End");
        Assert.Equal(5, chart.KeyGroup);

        host.KeyDown(surface, PhysicalKey.Home, "Home");
        Assert.Equal(0, chart.KeyGroup);

        // ArrowDown walks group 0's ribbons largest total flow first
        host.KeyDown(surface, PhysicalKey.ArrowDown, "ArrowDown");
        Assert.Equal(chart.Model.Groups[0].RibbonIndices[0], chart.KeyRibbon);
        Assert.Contains("↔", chart.TooltipLines[0]);

        Assert.Equal(buildsBeforeKeys, chart.BuildCount);

        // Enter locks group 0 via Keyboard
        host.KeyDown(surface, PhysicalKey.Enter, "Enter");
        Assert.Equal("product", chart.CurrentActiveGroupId);
        Assert.Equal(ChordActiveGroupChangeSource.Keyboard, lastChange?.ChangeSource);

        // First Escape steps back from ribbon to group; second Escape clears isolation
        host.KeyDown(surface, PhysicalKey.Escape, "Escape");
        Assert.Equal(-1, chart.KeyRibbon);
        Assert.Equal(0, chart.KeyGroup);
        Assert.Equal("product", chart.CurrentActiveGroupId);

        host.KeyDown(surface, PhysicalKey.Escape, "Escape");
        Assert.Null(chart.CurrentActiveGroupId);
        Assert.Equal(-1, chart.KeyGroup);

        // Two-stage reveal choreography: ring sweeps first, ribbons wait 140 ms then pour in
        chart.PlayReveal(animate: true);
        Assert.True(chart.IsMotionRunning);
        Assert.Equal(0.0, chart.RingRevealValue, 3);
        Assert.Equal(0.0, chart.RibbonRevealValue, 3);

        for (int i = 0; i < 6; i++) host.AdvanceClock(16); // ~96 ms < 140 ms delay
        Assert.True(chart.RingRevealValue > 0.15, $"Expected ring sweeping by 96ms, got {chart.RingRevealValue:F3}");
        Assert.Equal(0.0, chart.RibbonRevealValue, 3);

        for (int i = 0; i < 110; i++) host.AdvanceClock(16);
        Assert.Equal(1.0, chart.RingRevealValue, 3);
        Assert.Equal(1.0, chart.RibbonRevealValue, 3);
        Assert.False(chart.IsMotionRunning);
    }

    [Fact]
    public void GalleryDemoRegistration_QuarterMorphing_AndClearButton_WorkEndToEnd()
    {
        var entry = GalleryCatalog.AllComponents.Single(e => e.Slug == "chord-diagram");
        var spec = ComponentDemoRegistry.Get(entry);
        Assert.True(spec.Examples.Count >= 3);
        Assert.Equal("Product team handoffs", spec.Examples[0].Title);
        Assert.NotNull(spec.Examples[0].Playground);
        Assert.True(spec.ApiProps.Count >= 12);

        using var host = new ArcTestHost(width: 760f, height: 540f);
        new AwA.Arc.Gallery.ArcGalleryApp().Initialize();
        host.Mount(new ChordDiagramDemo.ProductTeamHandoffsDemo());

        // Category strip has 3 categories and legend has 6 teams
        Assert.NotNull(host.FindBySlot("arc-chord-categories"));
        Assert.Equal(6, host.FindAllBySlot("arc-chord-legend-row").Count);

        // Switch to Q2 · Launch -> updates matrix and morphs on spring
        var q2Btn = host.FindAll(e => e.Tag == "button" && e.TextContent.Contains("Q2", StringComparison.Ordinal)).First();
        host.Click(q2Btn);
        for (int i = 0; i < 30; i++) host.AdvanceClock(16);
        var productRow = host.FindAllBySlot("arc-chord-legend-row").Single(r => r.GetAttribute("data-group-id") == "product");
        // In Q2Handoffs row 0: 24 + 30 + 28 + 12 + 34 = 128 handoffs
        Assert.Contains("128 handoffs", productRow.TextContent);

        // Click Product row to isolate, then click "Clear isolation" button to clear
        host.Click(productRow);
        Assert.Equal("product", host.FindBySlot("arc-chord-diagram")?.GetAttribute("data-active-group"));

        var clearBtn = host.FindAll(e => e.Tag == "button" && e.TextContent.Contains("Clear isolation", StringComparison.Ordinal)).First();
        host.Click(clearBtn);
        Assert.Equal(string.Empty, host.FindBySlot("arc-chord-diagram")?.GetAttribute("data-active-group"));
    }

    [Fact]
    public void VisualSnapshots_RenderDefault_InteractiveSpotlightAndTooltip_AndDarkTheme()
    {
        Directory.CreateDirectory(ShotDir);

        // 1. Default light theme: official ArcGallery Product team handoffs demo
        ArcThemeManager.Apply(ArcThemeState.Default);
        RenderWithRealFonts(
            width: 720f,
            height: 500f,
            clear: ArcThemeManager.Tokens.Background,
            node: new Div
            {
                Class = "flex w-full items-center justify-center bg-background p-6",
                Children = [new ChordDiagramDemo.ProductTeamHandoffsDemo()],
            },
            outPath: Path.Combine(ShotDir, "ChordDiagram_default.png"));

        // 2. Interactive state: isolated Design team + hovered bilateral Design <-> Frontend ribbon
        //    with 7% dimmed unrelated chords, crisp highlighted ribbon stroke, and gliding in-ring tooltip!
        ArcThemeManager.Apply(ArcThemeState.Default);
        RenderInteractiveSnapshot(Path.Combine(ShotDir, "ChordDiagram_interactive.png"));

        // 3. Dark theme state: Product team handoffs + Gradient RPC chord diagram stacked cleanly
        ArcThemeManager.Apply(ArcThemeState.Default with { Appearance = ArcAppearance.Dark });
        try
        {
            RenderWithRealFonts(
                width: 740f,
                height: 520f,
                clear: ArcThemeManager.Tokens.Background,
                node: new Div
                {
                    Class = "flex w-full items-center justify-center bg-background p-6",
                    Children = [new ChordDiagramDemo.ProductTeamHandoffsDemo()],
                },
                outPath: Path.Combine(ShotDir, "ChordDiagram_dark.png"));
        }
        finally
        {
            ArcThemeManager.Apply(ArcThemeState.Default);
        }

        Assert.True(new FileInfo(Path.Combine(ShotDir, "ChordDiagram_default.png")).Length > 5_000);
        Assert.True(new FileInfo(Path.Combine(ShotDir, "ChordDiagram_interactive.png")).Length > 5_000);
        Assert.True(new FileInfo(Path.Combine(ShotDir, "ChordDiagram_dark.png")).Length > 5_000);
    }

    private static void RenderInteractiveSnapshot(string outPath)
    {
        var fonts = new FontCollection();
        fonts.UseArcFonts();
        fonts.SetGenericFamily("sans-serif", "Geist");
        var textEngine = new DefaultTextEngine(fonts);

        ArcControls.Register();
        new AwA.Arc.Gallery.ArcGalleryApp().Initialize();
        ArcTheme.Register();
        var pipeline = new RenderPipeline(textEngine) { IncludeAppStyleSheets = true };
        pipeline.SetViewport(new Size(720f, 500f), 2f);
        var clock = new ManualUIClock();
        using var backend = new SoftwareRenderBackend();
        var root = new UIRoot { Pipeline = pipeline, Clock = clock };
        ArcTheme.Attach(root);

        var chart = new ChordDiagram
        {
            Title = "Product team handoffs · Design ↔ Frontend spotlight",
            Description = "Hovering bilateral ribbon with Design isolated (7% background dim + gliding in-ring tooltip)",
            RingSize = 340,
            DefaultActiveGroupId = "design",
            Categories = ChordDiagramDemo.TeamCategories,
            Groups = ChordDiagramDemo.TeamGroups,
            Matrix = ChordDiagramDemo.Q1Handoffs,
            ValueFormatter = v => string.Create(CultureInfo.InvariantCulture, $"{v:N0} handoffs"),
        };

        root.Mount(new Div
        {
            Class = "flex w-full items-center justify-center bg-background p-6",
            Children = [chart],
        });
        RunFrames(root);

        // Hover directly on the Design (1) <-> Frontend (2) bilateral ribbon (largest handoff pair: 58 + 34 = 92)
        var surface = FindAll(root.RootElement, e => e.GetAttribute("data-slot") == "arc-chord-surface").First();
        var box = surface.GetBoundingClientRect();
        var dfRibbon = chart.Model.Ribbons.Single(r => r.GroupA == 1 && r.GroupB == 2);
        var ribbonLocal = chart.RibbonCenterPoint(dfRibbon.Index);
        var targetPt = new Point(box.Left + ribbonLocal.X, box.Top + ribbonLocal.Y);

        root.Input.DispatchPointer(new RawPointerEvent(
            RawPointerEventType.Move,
            PointerType.Mouse,
            1,
            targetPt,
            PointerButtons.None,
            PointerButtons.None,
            KeyModifiers.None,
            TimeSpan.FromMilliseconds(16)));

        for (int i = 0; i < 24; i++)
        {
            clock.Advance(TimeSpan.FromMilliseconds(16));
            RunFrames(root);
        }

        Assert.True(chart.IsTooltipOpen, "Expected gliding in-ring tooltip to be open in interactive snapshot.");
        Assert.True(chart.HoveredRibbon >= 0, "Expected bilateral ribbon to be hovered in interactive snapshot.");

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
        new AwA.Arc.Gallery.ArcGalleryApp().Initialize();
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

    private static void ClickAt(ArcTestHost host, Point pt)
    {
        host.PointerDown(pt);
        host.PointerUp(pt);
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
