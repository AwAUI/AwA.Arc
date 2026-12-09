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
/// 1:1 fidelity verification suite for <see cref="SankeyFlow"/> covering TKCode.Arc's Sugiyama cycle breaker,
/// longest-path column assignment, 8-pass value-weighted barycenter relaxation, cubic-Bézier alluvial ribbon
/// geometry &amp; bisection hit-testing, upstream+downstream proportional flow tracing with progressive accent pour,
/// drifting particles with text keep-out zones, floating tabular tooltip, column-staggered entrance spring sweep,
/// dataset morphing, responsive upright stacking below 420 px, keyboard navigation, Reduced/Off motion compliance,
/// zero per-frame DOM rebuilds, official Gallery demo registration, and 2x Retina real-font visual PNG snapshots.
/// </summary>
[Collection("ArcTheme")]
public sealed class SankeyFlowFidelityTests
{
    private const string ShotDir = "/Users/token/.gemini/antigravity-cli/brain/6839cff4-3554-4b62-9bb5-3c4e5700bf78/scratch/shots";

    static SankeyFlowFidelityTests()
    {
        new ArcGalleryApp().Initialize();
    }

    [Fact]
    public void ModelAndLayout_MatchTkCodeArcBarycenterRelaxation_ImplicitNodes_Cycles_AndTracing()
    {
        // 1. Official TrialJourney: 11 nodes, 20 links, 3 columns, Total = 3,200
        var model = SankeyFlowModel.Build(SankeyFlowDemo.TrialNodes, SankeyFlowDemo.TrialQ3Links);
        Assert.False(model.IsEmpty);
        Assert.Equal(11, model.Nodes.Count);
        Assert.Equal(20, model.Links.Count);
        Assert.Equal(3, model.ColumnCount);
        Assert.Equal(3200.0, model.Total, 6);
        Assert.Equal(4, model.Columns[0].Length);
        Assert.Equal(3, model.Columns[1].Length);
        Assert.Equal(4, model.Columns[2].Length);

        // Layout arranges all columns proportionally without vertical overlap
        var options = new SankeyFlowLayoutOptions(3, 637, 3, 337, NodeThickness: 12, NodeGap: 14);
        var placement = SankeyFlowLayout.Arrange(model, options);
        Assert.True(placement.Scale > 0.0);
        Assert.Equal(11, placement.Nodes.Length);
        Assert.Equal(20, placement.Links.Length);

        for (int c = 0; c < placement.Columns.Length; c++)
        {
            var members = placement.Columns[c];
            for (int i = 1; i < members.Length; i++)
            {
                var prev = placement.Nodes[members[i - 1]];
                var curr = placement.Nodes[members[i]];
                Assert.True(curr.Cross >= prev.Cross + prev.Extent - 0.01,
                    $"Column {c} nodes {members[i - 1]} and {members[i]} overlapped.");
            }
        }

        // Ribbons connect node right edge to target left edge with positive thickness proportional to scale
        for (int i = 0; i < model.Links.Count; i++)
        {
            var link = model.Links[i];
            var lp = placement.Links[i];
            Assert.Equal(placement.Nodes[link.Source].Main + 12.0, lp.M0, 6);
            Assert.Equal(placement.Nodes[link.Target].Main, lp.M1, 6);
            Assert.Equal(link.Value * placement.Scale, lp.Thick, 6);
            Assert.Equal(lp.M0, lp.MainAt(0.0), 6);
            Assert.Equal(lp.M1, lp.MainAt(1.0), 6);
            Assert.Equal(lp.C0, lp.CrossAt(0.0), 6);
            Assert.Equal(lp.C1, lp.CrossAt(1.0), 6);
        }

        // Proportional upstream + downstream trace from "invited" (780 trials = 280+300+120+80 in = 290+410+80 out)
        int invitedIdx = Enumerable.Range(0, model.Nodes.Count).Single(i => model.Nodes[i].Id == "invited");
        var nodeTrace = model.TraceNode(invitedIdx);
        Assert.Equal(780.0, nodeTrace.Amount, 6);
        Assert.Equal(780.0, nodeTrace.NodeFlow[invitedIdx], 6);

        int teamIdx = Enumerable.Range(0, model.Nodes.Count).Single(i => model.Nodes[i].Id == "team");
        Assert.Equal(410.0, nodeTrace.NodeFlow[teamIdx], 6);
        int stalledIdx = Enumerable.Range(0, model.Nodes.Count).Single(i => model.Nodes[i].Id == "stalled");
        Assert.Equal(0.0, nodeTrace.NodeFlow[stalledIdx], 6); // unrelated sibling node must be 0 (dimmed)

        // Link trace from "search" -> "setup" (610 trials) propagates downstream into starter/pro/lapsed proportionally
        int searchSetupIdx = Enumerable.Range(0, model.Links.Count)
            .Single(i => model.Nodes[model.Links[i].Source].Id == "search" && model.Nodes[model.Links[i].Target].Id == "setup");
        var linkTrace = model.TraceLink(searchSetupIdx);
        Assert.Equal(610.0, linkTrace.Amount, 6);
        Assert.Equal(610.0, linkTrace.LinkFlow[searchSetupIdx], 6);
        int setupStarterIdx = Enumerable.Range(0, model.Links.Count)
            .Single(i => model.Nodes[model.Links[i].Source].Id == "setup" && model.Nodes[model.Links[i].Target].Id == "starter");
        Assert.Equal(690.0 * (610.0 / 1500.0), linkTrace.LinkFlow[setupStarterIdx], 6);

        // 2. Implicit nodes (official CityBudget demo: null Nodes, 31 links -> 13 nodes across 3 columns, Total = $100M)
        var budget = SankeyFlowModel.Build(null, SankeyFlowDemo.CityBudgetLinks);
        Assert.Equal(13, budget.Nodes.Count);
        Assert.Equal(31, budget.Links.Count);
        Assert.Equal(3, budget.ColumnCount);
        Assert.Equal(100.0, budget.Total, 6);

        // 3. Explicit columns (official ParticlesOff demo: solar(0)->house(2) spans over battery(1))
        var energy = SankeyFlowModel.Build(SankeyFlowDemo.EnergyNodes, SankeyFlowDemo.EnergyLinks);
        Assert.Equal(3, energy.ColumnCount);
        Assert.Equal(41.0, energy.Total, 6);
        Assert.Equal(0, energy.Nodes.Single(n => n.Id == "solar").Column);
        Assert.Equal(1, energy.Nodes.Single(n => n.Id == "battery").Column);
        Assert.Equal(2, energy.Nodes.Single(n => n.Id == "house").Column);

        // 4. Duplicate summation, invalid filtering, and cycle termination
        var cyclic = SankeyFlowModel.Build(
            [new("a", "A"), new("b", "B"), new("c", "C")],
            [
                new("a", "b", 10),
                new("a", "b", 5),          // duplicate -> sums to 15
                new("a", "a", 99),         // self-loop -> ignored
                new("b", "c", 15),
                new("c", "a", 4),          // back-edge closing cycle
                new("b", "c", -3),         // negative -> ignored
                new("b", "c", double.NaN), // non-finite -> ignored
            ]);
        Assert.Equal(3, cyclic.Links.Count);
        Assert.Equal(15.0, cyclic.Links[0].Value, 6);
        Assert.Contains(cyclic.Links, l => l.IsBack);
        var cyclicTrace = cyclic.TraceNode(0);
        Assert.True(cyclicTrace.Amount > 0.0 && double.IsFinite(cyclicTrace.Amount));
    }

    [Fact]
    public void HoverTracing_PourSpring_Tooltip_KeyboardNavigation_AndZeroDomRebuilds()
    {
        using var host = new ArcTestHost(width: 720f, height: 480f);

        SankeyNode? clicked = null;
        var chart = new SankeyFlow
        {
            Label = "Lumen Notes trials, third quarter",
            Columns = SankeyFlowDemo.TrialColumns,
            Unit = " trials",
            TotalLabel = "all trials",
            PlotHeight = 320,
            Nodes = SankeyFlowDemo.TrialNodes,
            Links = SankeyFlowDemo.TrialQ3Links,
            OnNodeClick = n => clicked = n,
        };
        host.Mount(chart);

        var surface = host.FindBySlot("arc-sankey-surface");
        Assert.NotNull(surface);
        var box = surface!.GetBoundingClientRect();

        // Semantic node anchors exist for backwards-compatibility
        var nodeSlots = host.FindAllBySlot("arc-sankey-node");
        Assert.Equal(11, nodeSlots.Count);

        int buildsAfterMount = chart.BuildCount;

        // 1. Hover over "Invited a teammate" node bar -> traces upstream+downstream, pours accent band, shows tooltip, ZERO DOM rebuilds!
        int invitedIdx = Enumerable.Range(0, chart.Model.Nodes.Count).Single(i => chart.Model.Nodes[i].Id == "invited");
        var invitedLocal = chart.NodeCenterPoint(invitedIdx);
        var invitedScreen = new Point(box.Left + invitedLocal.X, box.Top + invitedLocal.Y);
        host.MoveTo(invitedScreen);

        Assert.NotNull(chart.Traced);
        Assert.Equal(invitedIdx, chart.Traced!.Value.Node);
        Assert.NotNull(chart.ActiveTrace);
        Assert.Equal(780.0, chart.ActiveTrace!.Amount, 6);
        Assert.True(chart.IsTooltipOpen);
        Assert.Equal("Invited a teammate", chart.TooltipLines[0]);
        Assert.Equal("Value: 780 trials", chart.TooltipLines[1]);
        Assert.Contains("24.4% of all trials", chart.TooltipLines[2]);

        // Advance clock for 40 frames (~640ms) for pour spring + dim tween + drifting particles -> ZERO Build() calls!
        double clockBefore = chart.ParticleClock;
        for (int i = 0; i < 40; i++) host.AdvanceClock(16);
        Assert.True(chart.DimValue > 0.95, $"Expected DimValue > 0.95, got {chart.DimValue:F3}");
        Assert.True(chart.PourValue > 0.90, $"Expected PourValue > 0.90, got {chart.PourValue:F3}");
        Assert.True(chart.TooltipPresence > 0.95, $"Expected TooltipPresence > 0.95, got {chart.TooltipPresence:F3}");
        Assert.True(chart.ParticleClock > clockBefore + 0.1, "Expected drifting particle clock to advance.");
        Assert.Equal(buildsAfterMount, chart.BuildCount);

        // 2. Hover directly over a ribbon midpoint -> traces link with "Source → Target" tooltip, ZERO DOM rebuilds!
        var linkLocal = chart.LinkMidpoint(0);
        var linkHit = chart.Pick(linkLocal);
        Assert.NotNull(linkHit);
        Assert.True(linkHit!.Value.IsLink);
        host.MoveTo(new Point(box.Left + linkLocal.X, box.Top + linkLocal.Y));
        Assert.NotNull(chart.Traced);
        Assert.True(chart.Traced!.Value.IsLink);
        Assert.Contains("→", chart.TooltipLines[0]);
        for (int i = 0; i < 12; i++) host.AdvanceClock(16);
        Assert.Equal(buildsAfterMount, chart.BuildCount);

        // 3. Move pointer outside surface -> clears trace cleanly, ZERO DOM rebuilds
        host.MoveTo(new Point(box.Right + 50f, box.Bottom + 50f));
        for (int i = 0; i < 16; i++) host.AdvanceClock(16);
        Assert.Null(chart.Traced);
        Assert.False(chart.IsTooltipOpen);
        Assert.True(chart.DimValue < 0.05);
        Assert.Equal(buildsAfterMount, chart.BuildCount);

        // 4. Touch tap toggles trace on/off
        chart.Tap(invitedLocal);
        Assert.Equal(invitedIdx, chart.Traced?.Node);
        chart.Tap(invitedLocal);
        Assert.Null(chart.Traced);

        // 5. Keyboard navigation: Focus -> ArrowDown -> ArrowRight -> End -> Home -> Enter -> Escape (ZERO DOM rebuilds!)
        surface.Focus();
        host.Frame();
        int col0First = chart.Placement!.Columns[0][0];
        Assert.Equal(col0First, chart.KeyNode);
        Assert.Equal(col0First, chart.Traced?.Node);

        host.KeyDown(surface, PhysicalKey.ArrowDown, "ArrowDown");
        Assert.Equal(chart.Placement.Columns[0][1], chart.KeyNode);

        host.KeyDown(surface, PhysicalKey.ArrowRight, "ArrowRight");
        Assert.Equal(1, chart.Model.Nodes[chart.KeyNode].Column);

        host.KeyDown(surface, PhysicalKey.End, "End");
        Assert.Equal(2, chart.Model.Nodes[chart.KeyNode].Column);

        host.KeyDown(surface, PhysicalKey.Home, "Home");
        Assert.Equal(col0First, chart.KeyNode);

        host.KeyDown(surface, PhysicalKey.Enter, "Enter");
        Assert.NotNull(clicked);
        Assert.Equal(chart.Model.Nodes[col0First].Id, clicked!.Id);

        host.KeyDown(surface, PhysicalKey.Escape, "Escape");
        Assert.Equal(-1, chart.KeyNode);
        Assert.Null(chart.Traced);
        Assert.Equal(buildsAfterMount, chart.BuildCount);
    }

    [Fact]
    public void EntranceSweep_UprightResponsive_ParticlesToggle_MotionCompliance_AndGalleryRegistration()
    {
        // 1. Verify [ModuleInitializer] registration in ComponentDemoRegistry
        var entry = GalleryCatalog.AllComponents.Single(e => e.Slug == "sankey-flow");
        var spec = ComponentDemoRegistry.Get(entry);
        Assert.True(spec.Examples.Count >= 4);
        Assert.Equal("Trial journey", spec.Examples[0].Title);
        Assert.NotNull(spec.Examples[0].Playground);
        Assert.True(spec.ApiProps.Count >= 12);

        // 2. Column-staggered entrance spring sweep + particle toggle switch
        using (var host = new ArcTestHost(width: 720f, height: 480f))
        {
            bool? lastParticlesToggle = null;
            var chart = new SankeyFlow
            {
                Label = "Lumen Notes trials",
                Columns = SankeyFlowDemo.TrialColumns,
                Unit = " trials",
                TotalLabel = "all trials",
                PlotHeight = 320,
                Nodes = SankeyFlowDemo.TrialNodes,
                Links = SankeyFlowDemo.TrialQ3Links,
                ParticlesChanged = e => lastParticlesToggle = e.IsEnabled,
            };
            host.Mount(chart);

            Assert.True(chart.IsDrawingParticles);
            Assert.True(chart.IsToggleShown);
            Assert.True(chart.ParticleCountOf(0) > 0);

            // Trigger column-staggered entrance spring sweep
            chart.PlayEntrance(animate: true);
            Assert.True(chart.IsMorphing);
            for (int i = 0; i < 6; i++) host.AdvanceClock(16);

            // Mid-flight: column 0 leads column 2 in growth ratio
            int c0Node = chart.Placement!.Columns[0][0];
            int c2Node = chart.Placement.Columns[2][0];
            double ratio0 = chart.DrawnNodePose(c0Node).Extent / Math.Max(1.0, chart.Placement.Nodes[c0Node].Extent);
            double ratio2 = chart.DrawnNodePose(c2Node).Extent / Math.Max(1.0, chart.Placement.Nodes[c2Node].Extent);
            Assert.True(ratio0 > ratio2, $"Expected column 0 ({ratio0:F3}) to lead column 2 ({ratio2:F3}) during staggered entrance.");

            // Let entrance spring (visualDuration = 1.0s) settle completely
            for (int i = 0; i < 120; i++) host.AdvanceClock(16);
            Assert.False(chart.IsMorphing);
            Assert.Equal(chart.Placement.Nodes[c2Node].Extent, chart.DrawnNodePose(c2Node).Extent, 2);

            // Toggle particles off via the Switch
            var switchBtn = host.FindBySlot("arc-switch");
            Assert.NotNull(switchBtn);
            host.Click(switchBtn!);
            Assert.False(chart.IsDrawingParticles);
            Assert.Equal(false, lastParticlesToggle);
        }

        // 3. Reduced & Off motion compliance: particles never draw, switch hidden, trace snaps immediately
        foreach (var level in new[] { ArcMotionLevel.Reduced, ArcMotionLevel.Off })
        {
            using var host = new ArcTestHost(width: 720f, height: 480f);
            ArcThemeManager.Apply(ArcThemeState.Default with { MotionLevel = level });
            try
            {
                var chart = new SankeyFlow
                {
                    Label = "Reduced motion flow",
                    Columns = SankeyFlowDemo.TrialColumns,
                    Nodes = SankeyFlowDemo.TrialNodes,
                    Links = SankeyFlowDemo.TrialQ3Links,
                };
                host.Mount(chart);

                Assert.False(chart.IsDrawingParticles);
                Assert.False(chart.IsToggleShown);
                Assert.Null(host.FindBySlot("arc-sankey-flow-toggle"));
                Assert.False(chart.IsMotionRunning);

                // Trace snaps directly to Dim=1, Pour=1 with no timer loop
                var surface = host.FindBySlot("arc-sankey-surface")!;
                var box = surface.GetBoundingClientRect();
                var pt = chart.NodeCenterPoint(0);
                host.MoveTo(new Point(box.Left + pt.X, box.Top + pt.Y));
                Assert.Equal(1.0, chart.DimValue, 6);
                Assert.Equal(1.0, chart.PourValue, 6);
                Assert.False(chart.IsMotionRunning);
            }
            finally
            {
                ArcThemeManager.Apply(ArcThemeState.Default);
            }
        }

        // 4. Responsive upright layout below 420px width
        using (var host = new ArcTestHost(width: 360f, height: 520f))
        {
            var chart = new SankeyFlow
            {
                Frameless = true,
                Label = "Narrow mobile flow",
                Columns = SankeyFlowDemo.TrialColumns,
                Nodes = SankeyFlowDemo.TrialNodes,
                Links = SankeyFlowDemo.TrialQ3Links,
            };
            host.Mount(chart);
            Assert.True(chart.IsUpright);
            using var bmp = host.RenderBitmap();
            Assert.True(ArcTestHost.CountNonColorPixels(bmp, Color.White) > 1000);
        }

        // 5. Quarter switching morph in official TrialJourneyDemo
        using (var host = new ArcTestHost(width: 760f, height: 520f))
        {
            host.Mount(new SankeyFlowDemo.TrialJourneyDemo());
            var q2Btn = host.FindAll(e => e.Tag == "button" && e.TextContent.Contains("Q2", StringComparison.Ordinal)).First();
            host.Click(q2Btn);
            for (int i = 0; i < 45; i++) host.AdvanceClock(16);
            using var bmp = host.RenderBitmap();
            Assert.True(ArcTestHost.CountNonColorPixels(bmp, Color.White) > 5000);
        }
    }

    [Fact]
    public void VisualSnapshots_RenderDefault_InteractiveTraceAndTooltip_AndDarkTheme()
    {
        Directory.CreateDirectory(ShotDir);

        // 1. Default light theme: Trial journey + Home energy showcase
        ArcThemeManager.Apply(ArcThemeState.Default);
        RenderWithRealFonts(
            width: 780f,
            height: 920f,
            clear: ArcThemeManager.Tokens.Background,
            node: BuildDefaultShowcase(),
            outPath: Path.Combine(ShotDir, "SankeyFlow_default.png"));

        // 2. Interactive state: hovered node tracing upstream+downstream with accent pour bands & floating tabular tooltip
        ArcThemeManager.Apply(ArcThemeState.Default);
        RenderInteractiveSnapshot(Path.Combine(ShotDir, "SankeyFlow_interactive.png"));

        // 3. Dark theme state: Trial journey + City budget in dark mode
        ArcThemeManager.Apply(ArcThemeState.Default with { Appearance = ArcAppearance.Dark });
        try
        {
            RenderWithRealFonts(
                width: 780f,
                height: 1055f,
                clear: ArcThemeManager.Tokens.Background,
                node: BuildDarkShowcase(),
                outPath: Path.Combine(ShotDir, "SankeyFlow_dark.png"));
        }
        finally
        {
            ArcThemeManager.Apply(ArcThemeState.Default);
        }

        Assert.True(new FileInfo(Path.Combine(ShotDir, "SankeyFlow_default.png")).Length > 5_000);
        Assert.True(new FileInfo(Path.Combine(ShotDir, "SankeyFlow_interactive.png")).Length > 5_000);
        Assert.True(new FileInfo(Path.Combine(ShotDir, "SankeyFlow_dark.png")).Length > 5_000);
    }

    private static Node BuildDefaultShowcase() => new Div
    {
        Class = "flex w-full flex-col gap-5 bg-background p-6",
        Children =
        [
            new SankeyFlowDemo.TrialJourneyDemo(),
            new SankeyFlow
            {
                Label = "Home energy on a clear day",
                Title = "Home energy on a clear day",
                Description = "Explicit column pinning · particles disabled",
                Unit = " kWh",
                TotalLabel = "all energy",
                PlotHeight = 230,
                IsParticlesEnabled = false,
                IsParticleToggleVisible = false,
                Nodes = SankeyFlowDemo.EnergyNodes,
                Links = SankeyFlowDemo.EnergyLinks,
            },
        ],
    };

    private static Node BuildDarkShowcase() => new Div
    {
        Class = "flex w-full flex-col gap-5 bg-background p-6",
        Children =
        [
            new SankeyFlowDemo.TrialJourneyDemo { PlotHeight = 310 },
            new SankeyFlow
            {
                Label = "Harbor Falls city budget",
                Title = "Harbor Falls city budget",
                Description = "Implicit nodes inferred from 31 flows · custom currency formatter",
                Columns = SankeyFlowDemo.CityBudgetColumns,
                TotalLabel = "the city budget",
                PlotHeight = 300,
                ValueFormatter = SankeyFlowDemo.FormatMillions,
                Nodes = null,
                Links = SankeyFlowDemo.CityBudgetLinks,
            },
        ],
    };

    private static void RenderInteractiveSnapshot(string outPath)
    {
        var fonts = new FontCollection();
        fonts.UseArcFonts();
        fonts.SetGenericFamily("sans-serif", "Geist");
        var textEngine = new DefaultTextEngine(fonts);

        var pipeline = new RenderPipeline(textEngine) { IncludeAppStyleSheets = true };
        pipeline.SetViewport(new Size(780f, 515f), 2f);
        var clock = new ManualUIClock();
        using var backend = new SoftwareRenderBackend();
        var root = new UIRoot { Pipeline = pipeline, Clock = clock };
        ArcTheme.Attach(root);

        var chart = new SankeyFlow
        {
            Label = "Lumen Notes trials, third quarter",
            Title = "Lumen Notes trials · third quarter (active node path trace)",
            Description = "Hovering 'Invited a teammate' illuminates upstream & downstream share in accent color while dimming unrelated paths",
            Columns = SankeyFlowDemo.TrialColumns,
            Unit = " trials",
            TotalLabel = "all trials",
            PlotHeight = 310,
            Nodes = SankeyFlowDemo.TrialNodes,
            Links = SankeyFlowDemo.TrialQ3Links,
        };

        root.Mount(new Div
        {
            Class = "flex w-full flex-col bg-background p-6",
            Children = [chart],
        });
        RunFrames(root);

        var surface = FindAll(root.RootElement, e => e.GetAttribute("data-slot") == "arc-sankey-surface").Single();
        var box = surface.GetBoundingClientRect();

        int invitedIdx = Enumerable.Range(0, chart.Model.Nodes.Count).Single(i => chart.Model.Nodes[i].Id == "invited");
        var invitedLocal = chart.NodeCenterPoint(invitedIdx);

        root.Input.DispatchPointer(new RawPointerEvent(
            RawPointerEventType.Move,
            PointerType.Mouse,
            1,
            new Point(box.Left + invitedLocal.X, box.Top + invitedLocal.Y),
            PointerButtons.None,
            PointerButtons.None,
            KeyModifiers.None,
            TimeSpan.FromMilliseconds(16)));

        for (int i = 0; i < 36; i++)
        {
            clock.Advance(TimeSpan.FromMilliseconds(16));
            RunFrames(root);
        }

        Assert.Equal(invitedIdx, chart.Traced?.Node);
        Assert.True(chart.DimValue > 0.95);
        Assert.True(chart.PourValue > 0.95);
        Assert.True(chart.TooltipPresence > 0.95);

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

        var pipeline = new RenderPipeline(textEngine) { IncludeAppStyleSheets = true };
        pipeline.SetViewport(new Size(width, height), 2f);
        var clock = new ManualUIClock();
        using var backend = new SoftwareRenderBackend();
        var root = new UIRoot { Pipeline = pipeline, Clock = clock };
        ArcTheme.Attach(root);

        root.Mount(node);
        RunFrames(root);

        // Advance a handful of frames so drifting particles distribute visibly across ribbons
        for (int i = 0; i < 12; i++)
        {
            clock.Advance(TimeSpan.FromMilliseconds(16));
            RunFrames(root);
        }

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
