using System;
using System.Collections.Generic;
using System.Linq;
using AwA.Arc.Gallery;
using AwA.Arc.Gallery.Catalog;
using AwA.Arc.Gallery.Demos.Components;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Platform;
using AwAUI.UI;

namespace AwA.Arc.Tests.Fidelity;

/// <summary>
/// 1:1 fidelity &amp; extreme-performance verification suite for <see cref="SlopeChart"/> covering:
/// TKCode.Arc cluster-centered label collision relaxation (<c>Spread</c> + <c>SlopeLabelLayout.Relax</c>),
/// column layout &amp; formatting, staggered spring reveal entrance, 4D morph-spring dataset transitions
/// with rolling rank arrows, directional &amp; HighlightKey semantic coloring, hover/click spotlight
/// isolation with inline delta pill &amp; spring-gliding tooltip, full keyboard navigation
/// (↑/↓/←/→/Home/End/Enter/Escape), Light/Dark OKLCH theming, Full/Reduced/Off motion compliance,
/// Gallery registration, and ZERO per-frame DOM rebuilds.
/// </summary>
[Collection("ArcTheme")]
public sealed class SlopeChartFidelityTests
{
    static SlopeChartFidelityTests()
    {
        new ArcGalleryApp().Initialize();
    }

    private static SlopeChart CreateChannelChart() => new()
    {
        Label = "Conversion",
        StartLabel = "Q1",
        EndLabel = "Q2",
        Items =
        [
            new SlopeItem("search", "Search", 3, 5),
            new SlopeItem("email", "Email", 6, 4),
            new SlopeItem("social", "Social", 2, 3),
        ],
    };

    [Fact]
    public void Spread_CollisionRelaxation_Formatting_AndColumns_MatchTkCodeArc1To1()
    {
        // 1. Exact TKCode.Arc Spread tests: colliding labels push apart around their center
        double[] spread = SlopeChartMath.Spread([100, 105, 300], 20, 8, 400);
        Assert.Equal(20.0, spread[1] - spread[0], 9);
        Assert.Equal(102.5, (spread[0] + spread[1]) * 0.5, 9);
        Assert.Equal(300.0, spread[2], 9);

        double[] clamped = SlopeChartMath.Spread([2, 4], 20, 8, 400);
        Assert.Equal(8.0, clamped[0], 9);
        Assert.Equal(28.0, clamped[1], 9);

        // 2. Extreme overcrowding still stays strictly inside [low, high] and preserves order
        double[] crowded = SlopeChartMath.Spread([50, 50, 50, 50, 50, 50], 30, 10, 110);
        for (int i = 0; i < crowded.Length; i++)
        {
            Assert.InRange(crowded[i], 10.0, 110.0);
            if (i > 0) Assert.True(crowded[i] >= crowded[i - 1] - 1e-6);
        }

        // 3. Backward-compatible SlopeLabelLayout.Relax (both allocating and zero-alloc Span overloads)
        float[] targets = [50f, 52f, 53f, 54f];
        float[] relaxed = SlopeLabelLayout.Relax(targets, 20f, 200f, minGap: 16f);
        Span<float> spanOut = stackalloc float[4];
        SlopeLabelLayout.Relax(targets, spanOut, 20f, 200f, minGap: 16f);
        for (int i = 0; i < relaxed.Length; i++)
        {
            Assert.Equal(relaxed[i], spanOut[i], 4);
            Assert.InRange(relaxed[i], 20f, 200f);
            if (i > 0) Assert.True(relaxed[i] - relaxed[i - 1] >= 15.9f);
        }

        // 4. Value, change, and rank descriptions match TKCode.Arc
        Assert.Equal("−5", SlopeChartMath.FormatValue(-5, null));
        Assert.Equal("1,250.5", SlopeChartMath.FormatValue(1250.5, null));
        Assert.Equal("+2", SlopeChartMath.FormatChange(new SlopeItem("a", "A", 3, 5), null, null));
        Assert.Equal("−2", SlopeChartMath.FormatChange(new SlopeItem("b", "B", 6, 4), null, null));
        Assert.Equal("same rank", SlopeChartMath.FormatRankDescription(2, 2));
        Assert.Equal("up 2 to rank 1", SlopeChartMath.FormatRankDescription(3, 1));
        Assert.Equal("down 1 to rank 2", SlopeChartMath.FormatRankDescription(1, 2));

        // 5. Column rail geometry matches TKCode.Arc wide & narrow breakpoints
        var (wx0, wx1) = SlopeChartMath.Columns(560, 440, isRankVisible: true);
        Assert.Equal(168.0, wx0, 6);
        Assert.Equal(560.0 - 96.0, wx1, 6);

        var (nx0, nx1) = SlopeChartMath.Columns(380, 440, isRankVisible: false);
        Assert.Equal(132.0, nx0, 6);
        Assert.Equal(380.0 - 52.0, nx1, 6);
    }

    [Fact]
    public void Defaults_Height_Summary_AndFormatters_MatchTkCodeArc1To1()
    {
        ArcThemeManager.Apply(ArcThemeState.Default);
        using var host = new ArcTestHost(width: 600f, height: 400f);

        var chart = CreateChannelChart();
        Assert.True(chart.IsRankVisible);
        Assert.Equal("No data", chart.EmptyLabel);

        host.Mount(chart);

        Assert.Equal(200.0, chart.PlotHeightResolved, 6);
        Assert.Equal(228f, chart.Height, 1);
        Assert.Equal("Conversion, Q1 to Q2. Search 3 to 5, Email 6 to 4, Social 2 to 3.", chart.Summary);

        // Custom ValueFormatter & ChangeFormatter shape accessible Reading identically to TKCode.Arc
        using var host2 = new ArcTestHost(width: 600f, height: 400f);
        var formatted = new SlopeChart
        {
            Label = "Conversion",
            StartLabel = "Q1",
            EndLabel = "Q2",
            PlotHeight = 300,
            ActiveKey = "social",
            ValueFormatter = v => $"{v:0.0}%",
            ChangeFormatter = (change, _) => $"{change:+0.0;-0.0} pts",
            Items =
            [
                new SlopeItem("search", "Search", 3, 5),
                new SlopeItem("email", "Email", 6, 4),
                new SlopeItem("social", "Social", 2, 3),
            ],
        };
        host2.Mount(formatted);

        Assert.Equal(300.0, formatted.PlotHeightResolved, 6);
        Assert.Equal("Social, Q1 2.0%, Q2 3.0%, +1.0 pts, same rank", formatted.Reading);
    }

    [Fact]
    public void MountReveal_HoverSpotlight_ClickPin_KeyboardNav_HaveZeroDomRebuilds()
    {
        ArcThemeManager.Apply(ArcThemeState.Default);
        using var host = new ArcTestHost(width: 640f, height: 420f);

        var activeEvents = new List<string?>();
        var chart = CreateChannelChart();
        chart.OnActiveChanged = (k, _) => activeEvents.Add(k);

        host.Mount(chart);
        int buildsAfterMount = chart.BuildCount;
        Assert.True(buildsAfterMount >= 1);

        // 1. Staggered Full-motion reveal is running immediately after mount
        Assert.True(chart.IsMotionRunning);
        Assert.True(chart.RowDrawProgress("search") < 0.1);

        // Advance clock to complete reveal (0.1 + 0.1 + 0.7 + Snappy settle ~ 1.3s)
        for (int i = 0; i < 110; i++)
        {
            host.AdvanceClock(16);
        }

        Assert.Equal(buildsAfterMount, chart.BuildCount);
        Assert.False(chart.IsMotionRunning, "Animation clock must stop immediately once reveal settles.");
        Assert.Equal(1.0, chart.RowDrawProgress("search"), 3);
        Assert.Equal(1.0, chart.RowDrawProgress("email"), 3);
        Assert.Equal(1.0, chart.RowDrawProgress("social"), 3);

        var surface = host.FindBySlot("arc-slope-chart-surface");
        Assert.NotNull(surface);
        var box = surface.GetBoundingClientRect();

        // 2. Hover beside Email label in the left column (matches TKCode.Arc Pointer_Picks_The_Nearest_Line)
        var (emailStartY, _) = chart.LabelPositionOf("email");
        var emailLabelPt = new Point(box.Left + 100f, box.Top + (float)(SlopeChartMath.Head + emailStartY));
        host.MoveTo(emailLabelPt);

        Assert.Equal("email", chart.CurrentActiveKey);
        Assert.Equal("Email, Q1 6, Q2 4, −2, down 1 to rank 2", chart.Reading);

        // Step hover spotlight, sibling dim, and tooltip presence springs — ZERO DOM rebuilds!
        for (int i = 0; i < 45; i++)
        {
            host.AdvanceClock(16);
        }

        Assert.Equal(buildsAfterMount, chart.BuildCount);
        Assert.False(chart.IsMotionRunning);
        Assert.InRange(chart.RowEmphasisValue("email"), 0.98, 1.0);
        Assert.InRange(chart.RowDimValue("search"), 0.98, 1.0);
        Assert.InRange(chart.RowDimValue("social"), 0.98, 1.0);
        Assert.InRange(chart.TooltipPresenceValue, 0.98, 1.0);

        // 3. Click to pin Email; leaving the chart preserves pinned spotlight; clicking again unpins
        host.ClickAt(emailLabelPt);
        Assert.Equal("email", chart.PinnedKey);
        Assert.Equal("email", chart.CurrentActiveKey);

        host.MoveTo(new Point(box.Right + 20f, box.Bottom + 20f));
        Assert.Equal("email", chart.CurrentActiveKey);
        Assert.Equal("email", chart.PinnedKey);

        host.ClickAt(emailLabelPt);
        Assert.Null(chart.PinnedKey);
        Assert.Null(chart.CurrentActiveKey);

        for (int i = 0; i < 40; i++)
        {
            host.AdvanceClock(16);
        }
        Assert.Equal(buildsAfterMount, chart.BuildCount);
        Assert.InRange(chart.RowDimValue("search"), 0.0, 0.02);
        Assert.InRange(chart.TooltipPresenceValue, 0.0, 0.02);

        // 4. Keyboard navigation in end-value descending order: Search (5) -> Email (4) -> Social (3)
        activeEvents.Clear();
        host.KeyDown(surface, PhysicalKey.Home, "Home");
        Assert.Equal("search", chart.CurrentActiveKey);
        Assert.Equal("Search, Q1 3, Q2 5, +2, up 1 to rank 1", chart.Reading);

        host.KeyDown(surface, PhysicalKey.ArrowDown, "ArrowDown");
        Assert.Equal("email", chart.CurrentActiveKey);

        host.KeyDown(surface, PhysicalKey.End, "End");
        Assert.Equal("social", chart.CurrentActiveKey);

        host.KeyDown(surface, PhysicalKey.ArrowLeft, "ArrowLeft");
        Assert.Equal("email", chart.CurrentActiveKey);
        Assert.Equal("Email, Q1 6, Q2 4, −2, down 1 to rank 2", chart.Reading);

        // Enter pins the keyboard-focused item
        host.KeyDown(surface, PhysicalKey.Enter, "Enter");
        Assert.Equal("email", chart.PinnedKey);

        // Escape clears both active and pinned selection
        host.KeyDown(surface, PhysicalKey.Escape, "Escape");
        Assert.Null(chart.CurrentActiveKey);
        Assert.Null(chart.PinnedKey);

        for (int i = 0; i < 40; i++)
        {
            host.AdvanceClock(16);
        }

        // ZERO DOM rebuilds across the entire mount + reveal + hover + pin + keyboard lifecycle!
        Assert.Equal(buildsAfterMount, chart.BuildCount);
        Assert.False(chart.IsMotionRunning);
        Assert.Equal(["search", "email", "social", "email", "email", null], activeEvents);
    }

    [Fact]
    public void DatasetMorphing_RemovingActiveItem_AndMotionLevels_Work1To1()
    {
        // 1. Reduced motion: lines jump immediately to 1.0, while whole-chart reveal fades 0 -> 1 cleanly
        ArcThemeManager.Apply(ArcThemeState.Default with { MotionLevel = ArcMotionLevel.Reduced });
        try
        {
            using var reducedHost = new ArcTestHost(width: 600f, height: 360f, resetTheme: false);
            var reducedChart = CreateChannelChart();
            reducedHost.Mount(reducedChart);

            Assert.Equal(1.0, reducedChart.RowDrawProgress("search"), 6);
            Assert.True(reducedChart.RevealFadeValue < 0.2);
            Assert.True(reducedChart.IsMotionRunning);

            for (int i = 0; i < 20; i++)
            {
                reducedHost.AdvanceClock(16);
            }
            Assert.Equal(1.0, reducedChart.RevealFadeValue, 3);
            Assert.False(reducedChart.IsMotionRunning);
        }
        finally
        {
            ArcThemeManager.Apply(ArcThemeState.Default);
        }

        // 2. Off motion: everything jumps immediately, clock NEVER starts
        ArcThemeManager.Apply(ArcThemeState.Default with { MotionLevel = ArcMotionLevel.Off });
        try
        {
            using var offHost = new ArcTestHost(width: 600f, height: 360f, resetTheme: false);
            var offChart = CreateChannelChart();
            offHost.Mount(offChart);

            Assert.Equal(1.0, offChart.RowDrawProgress("search"), 6);
            Assert.Equal(1.0, offChart.RevealFadeValue, 6);
            Assert.False(offChart.IsMotionRunning);
        }
        finally
        {
            ArcThemeManager.Apply(ArcThemeState.Default);
        }

        // 3. Dataset morphing & removing the active item clears reading
        ArcThemeManager.Apply(ArcThemeState.Default);
        using var morphHost = new ArcTestHost(width: 640f, height: 420f);
        var modeState = new State<int>(0);
        string? lastActiveFromCallback = "unset";

        morphHost.Mount(() =>
        {
            int mode = modeState.Value;
            IReadOnlyList<SlopeItem> items = mode switch
            {
                0 => SlopeChartDemo.ChannelQ1Q2,
                1 => SlopeChartDemo.ChannelQ2Q3,
                _ => [new SlopeItem("search", "Organic search", 5.8, 6.9)],
            };

            return new SlopeChart
            {
                Label = "Channels",
                StartLabel = mode == 0 ? "Q1" : "Q2",
                EndLabel = mode == 0 ? "Q2" : "Q3",
                HighlightKey = "search",
                Items = items,
                OnActiveChanged = (k, _) => lastActiveFromCallback = k,
            };
        });

        // Settle initial reveal
        for (int i = 0; i < 120; i++)
        {
            morphHost.AdvanceClock(16);
        }

        // Select "email" via keyboard before switching datasets (Search is rank 1 at 5.8, Direct is rank 2 at 5.0, Email is rank 3 at 4.9)
        var surf = morphHost.FindBySlot("arc-slope-chart-surface")!;
        morphHost.KeyDown(surf, PhysicalKey.Home, "Home");
        morphHost.KeyDown(surf, PhysicalKey.ArrowDown, "ArrowDown");
        morphHost.KeyDown(surf, PhysicalKey.ArrowDown, "ArrowDown");
        Assert.Equal("email", lastActiveFromCallback);

        // Switch to Q2 -> Q3 (morph spring + rank roll)
        modeState.Value = 1;
        morphHost.Frame();
        for (int i = 0; i < 65; i++)
        {
            morphHost.AdvanceClock(16);
        }

        // Switch to single-item dataset removing "email" — active reading must clear!
        modeState.Value = 2;
        morphHost.Frame();
        Assert.Null(lastActiveFromCallback);
        using var bmp = morphHost.RenderBitmap();
        Assert.True(ArcTestHost.CountNonColorPixels(bmp, Color.White) > 500);
    }

    [Fact]
    public void LightDarkThemes_DirectionalExplicitColors_AndGalleryDemoRegistration_WorkEndToEnd()
    {
        // 1. Verify [ModuleInitializer] Gallery override registration for "slope-chart"
        var entry = GalleryCatalog.AllComponents.Single(e => e.Slug == "slope-chart");
        var spec = ComponentDemoRegistry.Get(entry);
        Assert.True(spec.Examples.Count >= 3);
        Assert.Equal("Conversion rate by channel", spec.Examples[0].Title);
        Assert.NotNull(spec.Examples[0].Playground);
        Assert.True(spec.ApiProps.Count >= 14);

        // 2. Mount Hero demo & switch Q1 -> Q2 to Q2 -> Q3
        ArcThemeManager.Apply(ArcThemeState.Default);
        using (var galleryHost = new ArcTestHost(width: 680f, height: 480f))
        {
            galleryHost.Mount(new SlopeChartDemo.ChannelConversionDemo());
            for (int i = 0; i < 110; i++) galleryHost.AdvanceClock(16);

            var surface = galleryHost.FindBySlot("arc-slope-chart-surface");
            Assert.NotNull(surface);
            Assert.Equal("Conversion rate Q1 to Q2", surface.GetAttribute("aria-label"));

            var q2q3Btn = galleryHost.FindAll(e => e.Tag == "button" && e.TextContent == "Q2 → Q3").First();
            galleryHost.Click(q2q3Btn);
            for (int i = 0; i < 65; i++) galleryHost.AdvanceClock(16);

            surface = galleryHost.FindBySlot("arc-slope-chart-surface");
            Assert.NotNull(surface);
            Assert.Equal("Conversion rate Q2 to Q3", surface.GetAttribute("aria-label"));

            using var lightBmp = galleryHost.RenderBitmap(ArcThemeManager.Tokens.Background);
            Assert.True(ArcTestHost.CountNonColorPixels(lightBmp, ArcThemeManager.Tokens.Background) > 2_000);
        }

        // 3. Dark theme + directional + explicit color + flat item + spotlight pill & tooltip render cleanly
        ArcThemeManager.Apply(ArcThemeState.Default with { Appearance = ArcAppearance.Dark });
        try
        {
            using var darkHost = new ArcTestHost(width: 620f, height: 380f, resetTheme: false);
            var chart = new SlopeChart
            {
                Title = "Performance delta",
                Description = "Directional semantic colors + explicit override",
                StartLabel = "v1",
                EndLabel = "v2",
                ColorMode = SlopeColorMode.Directional,
                ShowDeltaPill = true,
                AnimateReveal = false,
                Items =
                [
                    new SlopeItem("up", "Latency score", 62, 94),
                    new SlopeItem("down", "Legacy bundle", 85, 58),
                    new SlopeItem("flat", "Memory floor", 70, 70),
                    new SlopeItem("custom", "Custom brand", 40, 78, Color.FromRgba(99, 102, 241, 255)),
                ],
            };
            darkHost.Mount(chart);

            var surface = darkHost.FindBySlot("arc-slope-chart-surface")!;
            darkHost.KeyDown(surface, PhysicalKey.Home, "Home");
            for (int i = 0; i < 40; i++) darkHost.AdvanceClock(16);

            Assert.Equal("up", chart.CurrentActiveKey);
            using var darkBmp = darkHost.RenderBitmap(ArcThemeManager.Tokens.Background);
            Assert.True(ArcTestHost.CountNonColorPixels(darkBmp, ArcThemeManager.Tokens.Background) > 2_000);
            Assert.Empty(darkHost.Diagnostics);
        }
        finally
        {
            ArcThemeManager.Apply(ArcThemeState.Default);
        }
    }
}
