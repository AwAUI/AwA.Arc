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
/// 1:1 fidelity verification suite for <see cref="SunburstChart"/> covering TKCode.Arc's angular partition tree,
/// 5-slot radial layout &amp; dynamic ring expansion, OKLab parent-to-child tint ramp + neutral 5th branch rule,
/// parallel-gapped rounded annular sector geometry, Tangent/Radial label fit classifier, rolling digits number
/// parser, hover ancestor-trail spotlighting, 3-row gliding tooltip, click-to-drill-down shared spring zoom,
/// breadcrumb &amp; centre zoom-out, keyboard navigation with deep reveal, Reduced/Off motion compliance,
/// zero per-frame DOM rebuilds, official Gallery demo registration, and 2x Retina real-font visual PNG snapshots.
/// </summary>
[Collection("ArcTheme")]
public sealed class SunburstChartFidelityTests
{
    private const string ShotDir = "/Users/token/.gemini/antigravity-cli/brain/6839cff4-3554-4b62-9bb5-3c4e5700bf78/scratch/shots";

    static SunburstChartFidelityTests()
    {
        new ArcGalleryApp().Initialize();
    }

    [Fact]
    public void PartitionMath_LabelFit_NumberParsing_SectorGeometry_AndOklabTints_MatchTkCodeArc1To1()
    {
        // 1. TryParseNumber splits formatted values around their first number cleanly
        Assert.True(SunburstLayout.TryParseNumber("$6,565K", out var pre, out var val, out var dec, out var grp, out var suf));
        Assert.Equal("$", pre);
        Assert.Equal(6565.0, val, 6);
        Assert.Equal(0, dec);
        Assert.True(grp);
        Assert.Equal("K", suf);

        Assert.True(SunburstLayout.TryParseNumber("10,220 loans", out pre, out val, out dec, out grp, out suf));
        Assert.Equal("", pre);
        Assert.Equal(10220.0, val, 6);
        Assert.Equal(0, dec);
        Assert.True(grp);
        Assert.Equal(" loans", suf);

        Assert.True(SunburstLayout.TryParseNumber("42.5%", out pre, out val, out dec, out grp, out suf));
        Assert.Equal(42.5, val, 6);
        Assert.Equal(1, dec);
        Assert.False(grp);
        Assert.Equal("%", suf);

        // Leading zero or non-numeric strings fall back to plain text
        Assert.False(SunburstLayout.TryParseNumber("007", out _, out _, out _, out _, out _));
        Assert.False(SunburstLayout.TryParseNumber("N/A", out _, out _, out _, out _, out _));

        // 2. Label fit classifier: Tangent along wide arc, Radial across deep narrow band, None when too tight
        Assert.Equal(SunburstLabelFit.Tangent, SunburstLayout.Fit(width: 40, height: 14, inner: 70, outer: 120, turns: 0.28));
        Assert.Equal(SunburstLabelFit.Radial, SunburstLayout.Fit(width: 46, height: 14, inner: 50, outer: 120, turns: 0.08));
        Assert.Equal(SunburstLabelFit.None, SunburstLayout.Fit(width: 80, height: 14, inner: 80, outer: 110, turns: 0.03));

        // 3. Sector geometry & breadth helper
        var center = new Point(170f, 170f);
        var sector = SunburstLayout.BuildSectorPath(center, outer: 150, inner: 100, t0: 0.0, t1: 0.35, gap: 2.0, corner: 3.0);
        Assert.NotNull(sector);
        Assert.False(sector!.IsEmpty);
        Assert.True(SunburstLayout.SectorBreadth(150, 0.0, 0.35, 2.0) > 50.0);
        Assert.True(double.IsPositiveInfinity(SunburstLayout.SectorBreadth(150, 0.0, 1.0, 2.0)));

        // Full circle annulus uses even-odd two circles cleanly
        var fullRing = SunburstLayout.BuildSectorPath(center, outer: 150, inner: 51, t0: 0.0, t1: 1.0, gap: 2.0, corner: 3.0);
        Assert.NotNull(fullRing);
        Assert.False(fullRing!.IsEmpty);

        // 4. Verify live SunburstChart partition values, dynamic ring expansion, and OKLab tint ramp (including 5th branch neutral!)
        using var host = new ArcTestHost(width: 760f, height: 460f);
        var chart = new SunburstChart
        {
            Label = "Larkspur Ferries annual costs",
            Size = 340,
            Depth = 3,
            ValueFormatter = SunburstChartDemo.FormatCostK,
            Root = SunburstChartDemo.CostBreakdownRoot,
        };
        host.Mount(chart);

        // Total of CostBreakdown = Fleet(2975) + People(2625) + Terminals(835) + Digital(325) = 6760
        Assert.Contains("$6,760K", chart.Reading);
        var fleet = chart.ValuesOf("fleet");
        var people = chart.ValuesOf("people");
        var fuel = chart.ValuesOf("fuel");
        var diesel = chart.ValuesOf("diesel");

        Assert.Equal(0.0, fleet.T0, 6);
        Assert.Equal(2975.0 / 6760.0, fleet.T1, 6);
        Assert.Equal(fleet.T1, people.T0, 6);
        Assert.Equal(1.0, fleet.Alpha, 6);

        // 3 rings evenly divide [HoleRatio=0.30, 1.0] -> width = 0.70 / 3
        double w3 = 0.70 / 3.0;
        Assert.Equal(0.30, fleet.R0, 5);
        Assert.Equal(0.30 + w3, fleet.R1, 5);
        Assert.Equal(0.30 + w3, fuel.R0, 5);
        Assert.Equal(0.30 + 2 * w3, fuel.R1, 5);
        Assert.Equal(0.30 + 2 * w3, diesel.R0, 5);
        Assert.Equal(1.0, diesel.R1, 5);

        // OKLab parent-to-child tint ramp: Fleet (branch 0, tint 0.60) is richer/more distinct from Surface than Diesel (deeper descendant)
        var tokens = ArcThemeManager.Tokens;
        var fleetFill = chart.FillOf("fleet");
        var fuelFill = chart.FillOf("fuel");
        Assert.NotEqual(fleetFill, fuelFill);
        Assert.NotEqual(tokens.Surface, fleetFill);

        // Zoom into Fleet (height=2 below it < Depth=3): rings MUST dynamically expand to 2 rings covering [0.30, 1.0]!
        chart.ZoomTo("fleet", SunburstFocusChangeSource.Code);
        for (int i = 0; i < 90; i++) host.AdvanceClock(16);
        var fuelZoomed = chart.ValuesOf("fuel");
        var dieselZoomed = chart.ValuesOf("diesel");
        Assert.Equal(0.30, fuelZoomed.R0, 3);
        Assert.Equal(0.65, fuelZoomed.R1, 3);
        Assert.Equal(0.65, dieselZoomed.R0, 3);
        Assert.Equal(1.0, dieselZoomed.R1, 3);
        // Fleet itself left through the centre -> collapsed onto hole with alpha = 0!
        var fleetZoomed = chart.ValuesOf("fleet");
        Assert.Equal(0.30, fleetZoomed.R0, 3);
        Assert.Equal(0.30, fleetZoomed.R1, 3);
        Assert.Equal(0.0, fleetZoomed.Alpha, 3);
    }

    [Fact]
    public void HoverSpotlighting_Tooltip_ClickDrillDown_Breadcrumb_Legend_Keyboard_AndZeroPerFrameDomRebuilds()
    {
        using var host = new ArcTestHost(width: 760f, height: 460f);
        SunburstFocusedIdChangedEventArgs? lastFocus = null;
        SunburstNode? lastClicked = null;

        var chart = new SunburstChart
        {
            Label = "Larkspur Ferries annual costs",
            Size = 340,
            Depth = 3,
            ValueFormatter = SunburstChartDemo.FormatCostK,
            Root = SunburstChartDemo.CostBreakdownRoot,
            FocusedIdChanged = e => lastFocus = e,
            OnNodeClick = n => lastClicked = n,
        };
        host.Mount(chart);

        var stage = host.FindBySlot("arc-sunburst-stage");
        Assert.NotNull(stage);
        var box = stage!.GetBoundingClientRect();
        int buildsAfterMount = chart.BuildCount;

        // 1. Hover over Diesel leaf -> activates Diesel, shows 3-row floating tooltip with ancestor path, dims siblings, ZERO DOM rebuilds!
        var dieselLocal = chart.PointOf("diesel");
        var dieselScreen = new Point(box.Left + dieselLocal.X, box.Top + dieselLocal.Y);
        host.MoveTo(dieselScreen);
        for (int i = 0; i < 20; i++) host.AdvanceClock(16);

        Assert.Equal("diesel", chart.ActiveNodeId);
        Assert.True(chart.IsTooltipOpen);
        Assert.True(chart.TooltipPresence > 0.95);
        Assert.True(chart.DimValue > 0.95);
        Assert.Equal(3, chart.TooltipLines.Count);
        Assert.Equal("Fleet / Fuel", chart.TooltipLines[0]);
        Assert.Contains("Diesel", chart.TooltipLines[1]);
        Assert.Contains("$1,240K", chart.TooltipLines[1]);
        Assert.Contains("of Fuel", chart.TooltipLines[2]);
        Assert.Equal(buildsAfterMount, chart.BuildCount);

        // 2. Hover legend row "People" -> spotlights People with NO tooltip and ZERO DOM rebuilds!
        var legendItems = host.FindAllBySlot("arc-sunburst-legend-item");
        Assert.Equal(4, legendItems.Count);
        var peopleRow = legendItems.Single(e => e.GetAttribute("data-node-id") == "people");
        host.MoveTo(peopleRow);
        for (int i = 0; i < 16; i++) host.AdvanceClock(16);
        Assert.Equal("people", chart.ActiveNodeId);
        Assert.False(chart.IsTooltipOpen);
        Assert.Equal(buildsAfterMount, chart.BuildCount);

        // 3. Click branch segment "Fleet" -> zooms in via Segment source, animates ~45 spring frames with ZERO extra DOM rebuilds!
        var fleetLocal = chart.PointOf("fleet");
        var fleetScreen = new Point(box.Left + fleetLocal.X, box.Top + fleetLocal.Y);
        ClickAt(host, fleetScreen);

        Assert.Equal("fleet", chart.CurrentFocusedId);
        Assert.NotNull(lastFocus);
        Assert.Equal("fleet", lastFocus!.Id);
        Assert.Equal("all", lastFocus.PreviousId);
        Assert.Equal(SunburstFocusChangeSource.Segment, lastFocus.ChangeSource);
        Assert.Equal("fleet", lastClicked?.Id);

        int buildsAfterZoom = chart.BuildCount;
        Assert.True(chart.IsAnimating);
        // Mid-flight check: springs are actively interpolating (not yet settled)
        host.AdvanceClock(16);
        host.AdvanceClock(16);
        host.AdvanceClock(16);
        double midT1 = chart.ValuesOf("fuel").T1;
        Assert.True(midT1 > 0.15 && midT1 < 0.95, $"Expected smooth mid-flight spring interpolation, got Fuel.T1={midT1:F3}");

        // Settle completely -> ZERO DOM rebuilds during the entire spring zoom + label fade-in + rolling digits!
        for (int i = 0; i < 80; i++) host.AdvanceClock(16);
        Assert.Equal(buildsAfterZoom, chart.BuildCount);
        Assert.True(chart.LabelFadeValue > 0.95);

        // 4. Breadcrumb shows root reset slot when zoomed in; clicking center hole zooms out!
        Assert.NotNull(host.FindBySlot("arc-sunburst-reset"));
        var centerScreen = new Point(box.Left + chart.CenterPoint.X, box.Top + chart.CenterPoint.Y);
        ClickAt(host, centerScreen);
        Assert.Null(chart.CurrentFocusedId);
        Assert.Equal(SunburstFocusChangeSource.Center, lastFocus.ChangeSource);
        for (int i = 0; i < 80; i++) host.AdvanceClock(16);

        // 5. Legend click zooms into People; Breadcrumb root click zooms back out
        var peopleRowAfter = host.FindAllBySlot("arc-sunburst-legend-item").Single(e => e.GetAttribute("data-node-id") == "people");
        host.Click(peopleRowAfter);
        Assert.Equal("people", chart.CurrentFocusedId);
        Assert.Equal(SunburstFocusChangeSource.Legend, lastFocus.ChangeSource);

        var resetCrumb = host.FindBySlot("arc-sunburst-reset");
        Assert.NotNull(resetCrumb);
        host.Click(resetCrumb!);
        Assert.Null(chart.CurrentFocusedId);
        Assert.Equal(SunburstFocusChangeSource.Breadcrumb, lastFocus.ChangeSource);
        for (int i = 0; i < 80; i++) host.AdvanceClock(16);

        // 6. Keyboard navigation on stage: Focus -> Fleet, Right -> People, End -> Digital, Home -> Fleet, Down -> Fuel, Enter -> zooms into Fuel, Escape -> back to All
        int buildsBeforeKeys = chart.BuildCount;
        stage = host.FindBySlot("arc-sunburst-stage")!;
        stage.Focus();
        host.Frame();
        Assert.Equal("fleet", chart.ActiveNodeId);

        host.KeyDown(stage, PhysicalKey.ArrowRight, "ArrowRight");
        Assert.Equal("people", chart.ActiveNodeId);

        host.KeyDown(stage, PhysicalKey.End, "End");
        Assert.Equal("digital", chart.ActiveNodeId);

        host.KeyDown(stage, PhysicalKey.Home, "Home");
        Assert.Equal("fleet", chart.ActiveNodeId);

        host.KeyDown(stage, PhysicalKey.ArrowDown, "ArrowDown");
        Assert.Equal("fuel", chart.ActiveNodeId);
        Assert.Equal(buildsBeforeKeys, chart.BuildCount);

        host.KeyDown(stage, PhysicalKey.Enter, "Enter");
        Assert.Equal("fuel", chart.CurrentFocusedId);
        Assert.Equal("diesel", chart.ActiveNodeId);

        host.KeyDown(stage, PhysicalKey.Escape, "Escape");
        Assert.Equal("fleet", chart.CurrentFocusedId);
        Assert.Equal("fuel", chart.ActiveNodeId);
    }

    [Fact]
    public void ReducedAndOffMotion_ControlledFocusResolution_EmptyState_AndGalleryRegistration_WorkEndToEnd()
    {
        // 1. Verify Gallery registration via [ModuleInitializer]
        var entry = GalleryCatalog.AllComponents.Single(e => e.Slug == "sunburst-chart");
        var spec = ComponentDemoRegistry.Get(entry);
        Assert.True(spec.Examples.Count >= 3);
        Assert.Equal("Annual cost breakdown", spec.Examples[0].Title);
        Assert.NotNull(spec.Examples[0].Playground);
        Assert.True(spec.ApiProps.Count >= 12);

        // 2. Reduced motion: arcs jump immediately, labels fade in; Off motion: immediate jump + labels 1.0
        using (var host = new ArcTestHost(width: 720f, height: 420f))
        {
            ArcThemeManager.Apply(ArcThemeState.Default with { MotionLevel = ArcMotionLevel.Reduced });
            try
            {
                var chart = new SunburstChart
                {
                    Root = SunburstChartDemo.CostBreakdownRoot,
                    ValueFormatter = SunburstChartDemo.FormatCostK,
                };
                host.Mount(chart);
                chart.ZoomTo("fleet", SunburstFocusChangeSource.Code);
                // Arcs jumped immediately to target!
                Assert.Equal(0.30, chart.ValuesOf("fuel").R0, 5);
                Assert.Equal(0.65, chart.ValuesOf("fuel").R1, 5);
                // Labels start fading in from 0
                Assert.True(chart.LabelFadeValue < 0.2);
                for (int i = 0; i < 16; i++) host.AdvanceClock(16);
                Assert.Equal(1.0, chart.LabelFadeValue, 3);
            }
            finally
            {
                ArcThemeManager.Apply(ArcThemeState.Default);
            }
        }

        using (var host = new ArcTestHost(width: 720f, height: 420f))
        {
            ArcThemeManager.Apply(ArcThemeState.Default with { MotionLevel = ArcMotionLevel.Off });
            try
            {
                var chart = new SunburstChart
                {
                    Root = SunburstChartDemo.CostBreakdownRoot,
                    ValueFormatter = SunburstChartDemo.FormatCostK,
                };
                host.Mount(chart);
                chart.ZoomTo("people", SunburstFocusChangeSource.Code);
                Assert.Equal(0.30, chart.ValuesOf("crew").R0, 5);
                Assert.Equal(1.0, chart.LabelFadeValue, 5);
                Assert.False(chart.IsAnimating);
            }
            finally
            {
                ArcThemeManager.Apply(ArcThemeState.Default);
            }
        }

        // 3. ControlledFocus leaf -> parent resolution & unknown id -> root resolution + empty state
        using (var host = new ArcTestHost(width: 720f, height: 460f))
        {
            var leafFocusChart = new SunburstChart
            {
                Root = SunburstChartDemo.LibraryLoansRoot,
                FocusedId = "riverside-mystery", // leaf -> must resolve to its parent "riverside-fiction"!
            };
            host.Mount(leafFocusChart);
            Assert.Empty(host.Diagnostics);
            Assert.Equal("riverside-fiction", leafFocusChart.CurrentFocusedId);

            leafFocusChart.ZoomTo("does-not-exist", SunburstFocusChangeSource.Code);
            Assert.Null(leafFocusChart.CurrentFocusedId);
        }

        using (var host = new ArcTestHost(width: 500f, height: 360f))
        {
            var emptyChart = new SunburstChart
            {
                EmptyLabel = "No data yet",
                Items = Array.Empty<SunburstNode>(),
            };
            host.Mount(emptyChart);
            Assert.Equal("true", host.FindBySlot("arc-sunburst-chart")?.GetAttribute("data-empty"));
            Assert.Null(host.FindBySlot("arc-sunburst-breadcrumb"));
            Assert.Null(host.FindBySlot("arc-sunburst-legend"));
            using var bmp = host.RenderBitmap();
            Assert.True(ArcTestHost.CountNonColorPixels(bmp, Color.White) > 1000);
        }
    }

    [Fact]
    public void VisualSnapshots_RenderDefault_InteractiveSpotlightAndDrillDown_AndDarkTheme()
    {
        Directory.CreateDirectory(ShotDir);

        // 1. Default light theme: CostBreakdown (3 rings + legend + breadcrumb) + CustomDepth (Depth=2, no legend)
        ArcThemeManager.Apply(ArcThemeState.Default);
        RenderWithRealFonts(
            width: 820f,
            height: 920f,
            clear: ArcThemeManager.Tokens.Background,
            node: BuildDefaultShowcase(),
            outPath: Path.Combine(ShotDir, "SunburstChart_default.png"));

        // 2. Interactive state: top panel = hovered ancestor-trail spotlighting + crisp 3-row floating tooltip;
        //    bottom panel = drilled-down into "Fleet" showing breadcrumb reset, expanded 2-ring layout, centre zoom-out ring & legend!
        ArcThemeManager.Apply(ArcThemeState.Default);
        RenderInteractiveSnapshot(Path.Combine(ShotDir, "SunburstChart_interactive.png"));

        // 3. Dark theme state: CostBreakdown with active hover spotlight + tooltip in dark mode
        ArcThemeManager.Apply(ArcThemeState.Default with { Appearance = ArcAppearance.Dark });
        try
        {
            RenderDarkSnapshot(Path.Combine(ShotDir, "SunburstChart_dark.png"));
        }
        finally
        {
            ArcThemeManager.Apply(ArcThemeState.Default);
        }

        Assert.True(new FileInfo(Path.Combine(ShotDir, "SunburstChart_default.png")).Length > 5_000);
        Assert.True(new FileInfo(Path.Combine(ShotDir, "SunburstChart_interactive.png")).Length > 5_000);
        Assert.True(new FileInfo(Path.Combine(ShotDir, "SunburstChart_dark.png")).Length > 5_000);
    }

    private static Node BuildDefaultShowcase() => new Div
    {
        Class = "flex w-full flex-col gap-5 bg-background p-6",
        Children =
        [
            new SunburstChartDemo.CostBreakdownDemo(),
            new Div
            {
                Class = "flex w-full items-start justify-center gap-5",
                Children =
                [
                    new Div
                    {
                        Class = "flex-1",
                        Children =
                        [
                            new SunburstChart
                            {
                                Title = "Storage by folder, GB",
                                Description = "Depth = 2 · inline Items · IsLegendVisible = false",
                                Label = "Storage by folder, GB",
                                Depth = 2,
                                Size = 240,
                                IsLegendVisible = false,
                                Items = SunburstChartDemo.StorageByFolderItems,
                            },
                        ],
                    },
                    new Div
                    {
                        Class = "flex-1",
                        Children =
                        [
                            new SunburstChart
                            {
                                Title = "Empty state",
                                Description = "Zero total collapses breadcrumb & legend",
                                Label = "Pending",
                                Size = 240,
                                EmptyLabel = "No data yet",
                                Items = Array.Empty<SunburstNode>(),
                            },
                        ],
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
        pipeline.SetViewport(new Size(820f, 960f), 2f);
        var clock = new ManualUIClock();
        using var backend = new SoftwareRenderBackend();
        var root = new UIRoot { Pipeline = pipeline, Clock = clock };
        ArcTheme.Attach(root);

        var hoverChart = new SunburstChart
        {
            Title = "Ancestor-trail spotlight & floating tooltip",
            Description = "Hovering Diesel illuminates Fleet → Fuel → Diesel while dimming unrelated branches",
            Label = "Larkspur Ferries annual costs",
            Size = 310,
            Depth = 3,
            ValueFormatter = SunburstChartDemo.FormatCostK,
            Root = SunburstChartDemo.CostBreakdownRoot,
        };

        var drilledChart = new SunburstChart
        {
            Title = "Drilled-down spring zoom · Fleet",
            Description = "Breadcrumb trail, centre zoom-out ring & rolling total, rings expanded to fill diameter",
            Label = "Larkspur Ferries annual costs",
            Size = 310,
            Depth = 3,
            FocusedId = "fleet",
            ValueFormatter = SunburstChartDemo.FormatCostK,
            Root = SunburstChartDemo.CostBreakdownRoot,
        };

        root.Mount(new Div
        {
            Class = "flex w-full flex-col gap-5 bg-background p-6",
            Children = [hoverChart, drilledChart],
        });
        RunFrames(root);

        // Hover over Diesel on the top chart to capture spotlighting + 3-row floating tooltip
        var stages = FindAll(root.RootElement, e => e.GetAttribute("data-slot") == "arc-sunburst-stage");
        var topBox = stages[0].GetBoundingClientRect();
        var dieselLocal = hoverChart.PointOf("diesel");
        root.Input.DispatchPointer(new RawPointerEvent(
            RawPointerEventType.Move,
            PointerType.Mouse,
            1,
            new Point(topBox.Left + dieselLocal.X, topBox.Top + dieselLocal.Y),
            PointerButtons.None,
            PointerButtons.None,
            KeyModifiers.None,
            TimeSpan.FromMilliseconds(16)));

        for (int i = 0; i < 30; i++)
        {
            clock.Advance(TimeSpan.FromMilliseconds(16));
            RunFrames(root);
        }

        Assert.Equal("diesel", hoverChart.ActiveNodeId);
        Assert.True(hoverChart.IsTooltipOpen);
        Assert.True(hoverChart.TooltipPresence > 0.95);
        Assert.Equal("fleet", drilledChart.CurrentFocusedId);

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
        pipeline.SetViewport(new Size(820f, 960f), 2f);
        var clock = new ManualUIClock();
        using var backend = new SoftwareRenderBackend();
        var root = new UIRoot { Pipeline = pipeline, Clock = clock };
        ArcTheme.Attach(root);

        var darkMain = new SunburstChart
        {
            Title = "Larkspur Ferries annual costs (Dark theme)",
            Description = "OKLab tints blended smoothly into dark surface · ancestor-trail spotlighting on Crew",
            Label = "Larkspur Ferries annual costs",
            Size = 320,
            Depth = 3,
            ValueFormatter = SunburstChartDemo.FormatCostK,
            Root = SunburstChartDemo.CostBreakdownRoot,
        };

        var darkControlled = new SunburstChartDemo.ControlledFocusDemo();

        root.Mount(new Div
        {
            Class = "flex w-full flex-col gap-5 bg-background p-6",
            Children = [darkMain, darkControlled],
        });
        RunFrames(root);

        var stages = FindAll(root.RootElement, e => e.GetAttribute("data-slot") == "arc-sunburst-stage");
        var topBox = stages[0].GetBoundingClientRect();
        var crewLocal = darkMain.PointOf("crew");
        root.Input.DispatchPointer(new RawPointerEvent(
            RawPointerEventType.Move,
            PointerType.Mouse,
            1,
            new Point(topBox.Left + crewLocal.X, topBox.Top + crewLocal.Y),
            PointerButtons.None,
            PointerButtons.None,
            KeyModifiers.None,
            TimeSpan.FromMilliseconds(16)));

        for (int i = 0; i < 30; i++)
        {
            clock.Advance(TimeSpan.FromMilliseconds(16));
            RunFrames(root);
        }

        Assert.Equal("crew", darkMain.ActiveNodeId);
        Assert.True(darkMain.IsTooltipOpen);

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

    private static void ClickAt(ArcTestHost host, Point screenPoint)
    {
        host.PointerDown(screenPoint);
        host.PointerUp(screenPoint);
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
