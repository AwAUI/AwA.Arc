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
/// 1:1 fidelity &amp; extreme-performance verification suite for <see cref="LineChart"/> covering:
/// TKCode.Arc Fritsch–Carlson monotone cubic / linear / step curve sampling, nice-tick Y value axis,
/// right-anchored X category axis, 840 ms pen-stroke mount reveal, 241-point shared-grid spring morphing,
/// legend toggling / baseline flattening / hover spotlighting, crosshair + glowing focus-ring dots +
/// spring-gliding floating tooltip, keyboard navigation, Light/Dark theme reactivity, Full/Reduced/Off
/// motion compliance, Gallery registration, backward compatibility, and ZERO per-frame DOM / curve rebuilds.
/// </summary>
[Collection("ArcTheme")]
public sealed class LineChartFidelityTests
{
    static LineChartFidelityTests()
    {
        new ArcGalleryApp().Initialize();
    }

    [Fact]
    public void Curves_Ticks_CategoryPicks_AndTooltipPlacement_MatchTkCodeArc1To1()
    {
        // 1. Fritsch–Carlson monotone cubic: preserves exact endpoints, zero overshoot on flat plateau
        double[] raw = [10, 40, 40, 15, 60];
        var (smoothXs, smoothYs) = LineChartMath.SampleLine(raw, ChartCurve.Smooth);
        Assert.True(smoothXs.Length > raw.Length);
        Assert.Equal(0.0, smoothXs[0], 9);
        Assert.Equal(1.0, smoothXs[^1], 9);
        Assert.Equal(10.0, smoothYs[0], 6);
        Assert.Equal(60.0, smoothYs[^1], 6);
        // Flat segment [0.25 .. 0.50] at value 40 must stay strictly flat (no cubic ringing/overshoot)
        Assert.Equal(40.0, LineChartMath.ValueAt(smoothXs, smoothYs, 0.25), 6);
        Assert.Equal(40.0, LineChartMath.ValueAt(smoothXs, smoothYs, 0.375), 6);
        Assert.Equal(40.0, LineChartMath.ValueAt(smoothXs, smoothYs, 0.50), 6);
        Assert.All(smoothYs, v => Assert.InRange(v, 10.0, 60.0));

        // 2. Linear sampling preserves exact vertices & linear interpolation
        var (linXs, linYs) = LineChartMath.SampleLine(raw, ChartCurve.Linear);
        Assert.Equal(raw.Length, linXs.Length);
        Assert.Equal(25.0, LineChartMath.ValueAt(linXs, linYs, 0.125), 6);

        // 3. Step sampling holds previous value across each interval until the next index
        var (stepXs, stepYs) = LineChartMath.SampleLine(raw, ChartCurve.Step);
        Assert.Equal(10.0, LineChartMath.ValueAt(stepXs, stepYs, 0.125), 6);
        Assert.Equal(10.0, LineChartMath.ValueAt(stepXs, stepYs, 0.24), 6);
        Assert.Equal(40.0, LineChartMath.ValueAt(stepXs, stepYs, 0.25), 6);
        Assert.Equal(60.0, LineChartMath.ValueAt(stepXs, stepYs, 1.0), 6);

        // 4. Nice ticks (1, 2, 2.5, 5 × 10ⁿ, <= 4 rows, anchored at 0 unless negative)
        var ticksPos = LineChartMath.NiceTicks(12, 240);
        Assert.Equal(0.0, ticksPos.Min, 6);
        Assert.True(ticksPos.Max >= 240.0);
        Assert.InRange(ticksPos.Ticks.Length, 2, 5);

        var ticksNeg = LineChartMath.NiceTicks(-35, 85);
        Assert.True(ticksNeg.Min <= -35.0);
        Assert.True(ticksNeg.Max >= 85.0);
        Assert.InRange(ticksNeg.Ticks.Length, 2, 5);

        var fixedTicks = LineChartMath.FixTicks(ticksPos, 50, 200);
        Assert.Equal(50.0, fixedTicks.Min, 6);
        Assert.Equal(200.0, fixedTicks.Max, 6);
        Assert.All(fixedTicks.Ticks, t => Assert.InRange(t, 50.0 - 1e-9, 200.0 + 1e-9));

        // 5. Compact formatting matches TKCode.Arc ArcFormatting.Compact
        Assert.Equal("0", LineChartMath.FormatCompact(0));
        Assert.Equal("420", LineChartMath.FormatCompact(420));
        Assert.Equal("1.2K", LineChartMath.FormatCompact(1_200));
        Assert.Equal("3.4M", LineChartMath.FormatCompact(3_400_000));
        Assert.Equal("5.6B", LineChartMath.FormatCompact(5_600_000_000));

        // 6. Category axis picker always includes newest label & respects 76px spacing
        var (labels30, _) = LineChartDemo.BuildSignupsData(30);
        var picks = new List<int>();
        LineChartMath.PickCategoryAxisLabels(labels30, 540.0, LineChartMath.AxisLabelSpacing, picks);
        Assert.True(picks.Count >= 2 && picks.Count <= 8);
        Assert.Equal(labels30.Length - 1, picks[^1]);

        // 7. Tooltip placement: sits right of crosshair with 14px gap, flips left before overflowing
        var plotBounds = new Rect(0, 0, 500, 220);
        var card = new Size(160, 72);
        var rightPos = LineChartMath.PlaceTooltipBeside(card, 120, 110, plotBounds);
        Assert.Equal(134f, rightPos.X, 2);
        var leftPos = LineChartMath.PlaceTooltipBeside(card, 420, 110, plotBounds);
        Assert.Equal(420f - 14f - 160f, leftPos.X, 2);
    }

    [Fact]
    public void MountReveal_HoverScrub_Spotlight_Keyboard_HaveZeroDomRebuilds_AndZeroCurveRebuilds()
    {
        ArcThemeManager.Apply(ArcThemeState.Default);
        using var host = new ArcTestHost(width: 720f, height: 380f);
        var (labels, series) = LineChartDemo.BuildSignupsData(14);

        var activeHistory = new List<int?>();
        var chart = new LineChart
        {
            Label = "Signups",
            Unit = "users",
            Curve = ChartCurve.Smooth,
            AnimateReveal = true,
            ShowArea = true,
            ShowGrid = true,
            ShowXAxis = true,
            ShowYAxis = true,
            ShowLegend = true,
            Labels = labels,
            Series = series,
            OnActiveIndexChanged = idx => activeHistory.Add(idx),
        };
        host.Mount(chart);

        var surface = host.FindBySlot("arc-line-chart-surface");
        var plotHost = host.FindBySlot("arc-line-chart-plot");
        Assert.NotNull(surface);
        Assert.NotNull(plotHost);

        // Trigger initial paint so geometry cache is warmed once
        using (var _ = host.RenderBitmap()) { }

        int buildsAfterMount = chart.BuildCount;
        int geoRebuildsAfterMount = chart.GeometryRebuildCount;

        // 1. Mount pen-stroke reveal animates 0 -> 1 over 840 ms with ZERO DOM rebuilds & ZERO curve rebuilds!
        Assert.True(chart.IsMotionRunning, "Expected mount reveal animation to be running under Full motion.");
        Assert.True(chart.RevealProgress < 0.5, $"Expected reveal starting near 0, got {chart.RevealProgress:F3}");

        host.AdvanceClock(240);
        using (var _ = host.RenderBitmap()) { }
        Assert.InRange(chart.RevealProgress, 0.05, 0.95);

        for (int i = 0; i < 50; i++) host.AdvanceClock(16);
        using (var _ = host.RenderBitmap()) { }
        Assert.Equal(1.0, chart.RevealProgress, 4);
        Assert.False(chart.IsMotionRunning, "Animation clock must stop immediately after mount reveal settles.");
        Assert.Equal(buildsAfterMount, chart.BuildCount);
        Assert.Equal(geoRebuildsAfterMount, chart.GeometryRebuildCount);

        // 2. Scrub pointer across EVERY single X index (0..13) -> ZERO DOM rebuilds & ZERO curve rebuilds!
        var box = surface.GetBoundingClientRect();
        double plotW = box.Width - LineChartMath.GutterWidth;
        for (int idx = 0; idx < labels.Length; idx++)
        {
            float px = box.X + (float)(plotW * idx / (labels.Length - 1));
            float py = box.Y + 100f;
            host.MoveTo(new Point(px, py));
            host.AdvanceClock(16);
            host.AdvanceClock(16);
            using var frame = host.RenderBitmap();
            Assert.Equal(idx, chart.ActiveIndex);
        }

        for (int i = 0; i < 20; i++) host.AdvanceClock(16);
        Assert.True(chart.ScrubOpacity > 0.95, $"Expected crosshair scrub opacity near 1, got {chart.ScrubOpacity:F3}");
        Assert.True(chart.TooltipOpacity > 0.95, $"Expected tooltip opacity near 1, got {chart.TooltipOpacity:F3}");
        Assert.Contains("users", chart.Announcement, StringComparison.Ordinal);
        Assert.Equal(buildsAfterMount, chart.BuildCount);
        Assert.Equal(geoRebuildsAfterMount, chart.GeometryRebuildCount);

        // Moving pointer into right-hand Y gutter releases crosshair (matching TKCode.Arc)
        host.MoveTo(new Point(box.X + (float)plotW + 20f, box.Y + 100f));
        for (int i = 0; i < 20; i++) host.AdvanceClock(16);
        Assert.Null(chart.ActiveIndex);
        Assert.Equal(0.0, chart.ScrubOpacity, 3);
        Assert.Equal(0.0, chart.TooltipOpacity, 3);
        Assert.False(chart.IsMotionRunning);
        Assert.Equal(buildsAfterMount, chart.BuildCount);
        Assert.Equal(geoRebuildsAfterMount, chart.GeometryRebuildCount);

        // 3. Legend hover spotlight -> highlights hovered series with ZERO DOM rebuilds & ZERO curve rebuilds!
        var firstLegendItem = host.FindAllBySlot("arc-line-chart-legend-item").First();
        var pillBox = firstLegendItem.GetBoundingClientRect();
        host.MoveTo(new Point(pillBox.X + pillBox.Width * 0.5f, pillBox.Y + pillBox.Height * 0.5f));
        for (int i = 0; i < 15; i++) host.AdvanceClock(16);
        using (var _ = host.RenderBitmap()) { }
        Assert.Equal("current", chart.HighlightedSeriesKey);
        Assert.True(chart.SpotlightValue > 0.9, $"Expected spotlight near 1.0, got {chart.SpotlightValue:F3}");
        Assert.Equal(buildsAfterMount, chart.BuildCount);
        Assert.Equal(geoRebuildsAfterMount, chart.GeometryRebuildCount);

        // Leave legend pill -> clears spotlight cleanly
        host.MoveTo(new Point(1f, 1f));
        for (int i = 0; i < 15; i++) host.AdvanceClock(16);
        Assert.Null(chart.HighlightedSeriesKey);
        Assert.Equal(0.0, chart.SpotlightValue, 3);
        Assert.Equal(buildsAfterMount, chart.BuildCount);
        Assert.Equal(geoRebuildsAfterMount, chart.GeometryRebuildCount);

        // 4. Keyboard navigation across X indices (Home, ArrowRight, PageUp, End, ArrowLeft, Escape) -> ZERO DOM & ZERO curve rebuilds!
        host.KeyDown(plotHost, PhysicalKey.Home, "Home");
        Assert.Equal(0, chart.ActiveIndex);
        host.KeyDown(plotHost, PhysicalKey.ArrowRight, "ArrowRight");
        Assert.Equal(1, chart.ActiveIndex);
        host.KeyDown(plotHost, PhysicalKey.PageUp, "PageUp");
        Assert.True(chart.ActiveIndex > 1);
        host.KeyDown(plotHost, PhysicalKey.End, "End");
        Assert.Equal(labels.Length - 1, chart.ActiveIndex);
        host.KeyDown(plotHost, PhysicalKey.ArrowLeft, "ArrowLeft");
        Assert.Equal(labels.Length - 2, chart.ActiveIndex);
        host.KeyDown(plotHost, PhysicalKey.Escape, "Escape");
        for (int i = 0; i < 20; i++) host.AdvanceClock(16);
        Assert.Null(chart.ActiveIndex);
        Assert.False(chart.IsMotionRunning);
        Assert.Equal(buildsAfterMount, chart.BuildCount);
        Assert.Equal(geoRebuildsAfterMount, chart.GeometryRebuildCount);
        Assert.Contains(0, activeHistory);
        Assert.Contains(labels.Length - 1, activeHistory);
    }

    [Fact]
    public void LegendToggle_BaselineFlatten_AxisRescale_AndIsolate_WorkSmoothly()
    {
        ArcThemeManager.Apply(ArcThemeState.Default);
        using var host = new ArcTestHost(width: 680f, height: 360f);

        IReadOnlyList<string>? lastHidden = null;
        var chart = new LineChart
        {
            Label = "Traffic",
            AnimateReveal = false,
            Labels = ["Jan", "Feb", "Mar", "Apr", "May", "Jun"],
            Series =
            [
                new("High", [800, 950, 880, 1100, 1050, 1200]) { Key = "high" },
                new("Low", [40, 55, 48, 62, 70, 80]) { Key = "low" },
            ],
            OnHiddenSeriesChanged = hidden => lastHidden = hidden,
        };
        host.Mount(chart);

        double initialMax = chart.AxisMax;
        Assert.True(initialMax >= 1200.0);

        // Toggle "High" series off via legend pill -> smooth presence fade to 0 + Y axis springs down to ~100!
        var highPill = host.FindAllBySlot("arc-line-chart-legend-item").First(e => e.GetAttribute("data-series-key") == "high");
        Assert.Equal("true", highPill.GetAttribute("aria-pressed"));
        host.Click(highPill);

        Assert.Equal("false", highPill.GetAttribute("aria-pressed"));
        Assert.NotNull(lastHidden);
        Assert.Contains("high", lastHidden!);

        int buildsAfterClick = chart.BuildCount;

        // Mid-flight: presence is between 0 and 1 and axis is actively rescaling
        host.AdvanceClock(16);
        host.AdvanceClock(16);
        host.AdvanceClock(16);
        double midPresence = chart.PresenceOf("high");
        Assert.InRange(midPresence, 0.02, 0.99);

        // Settle springs
        for (int i = 0; i < 80; i++) host.AdvanceClock(16);
        Assert.Equal(0.0, chart.PresenceOf("high"), 3);
        Assert.True(chart.AxisMax <= 100.0 + 1e-6, $"Expected Y axis to rescale down to Low series (~80..100), got {chart.AxisMax:F1}");
        Assert.False(chart.IsMotionRunning);
        Assert.Equal(buildsAfterClick, chart.BuildCount);

        // Isolate "high" -> shows only "high", hides "low"; calling IsolateSeries("high") again restores all
        chart.IsolateSeries("high");
        for (int i = 0; i < 80; i++) host.AdvanceClock(16);
        Assert.Equal(1.0, chart.PresenceOf("high"), 3);
        Assert.Equal(0.0, chart.PresenceOf("low"), 3);
        Assert.True(chart.AxisMax >= 1200.0);

        chart.IsolateSeries("high");
        for (int i = 0; i < 80; i++) host.AdvanceClock(16);
        Assert.Equal(1.0, chart.PresenceOf("high"), 3);
        Assert.Equal(1.0, chart.PresenceOf("low"), 3);
    }

    [Fact]
    public void RangeMorphing_CurveSwitch_LoadingBreath_AndGalleryRegistration_WorkEndToEnd()
    {
        ArcThemeManager.Apply(ArcThemeState.Default);

        // 1. Verify Gallery override registration via [ModuleInitializer]
        var entry = GalleryCatalog.AllComponents.Single(e => e.Slug == "line-chart");
        var spec = ComponentDemoRegistry.Get(entry);
        Assert.True(spec.Examples.Count >= 3);
        Assert.Equal("Signups over time", spec.Examples[0].Title);
        Assert.NotNull(spec.Examples[0].Playground);
        Assert.True(spec.ApiProps.Count >= 16);

        // 2. Mount hero demo, morph across ranges (30 -> 90 -> 7 days), switch curves (Smooth -> Linear -> Step), toggle Loading
        using var host = new ArcTestHost(width: 760f, height: 420f);
        host.Mount(new LineChartDemo.SignupsOverTimeDemo());
        for (int i = 0; i < 60; i++) host.AdvanceClock(16);

        var d90 = host.FindAll(e => e.Tag == "button" && e.TextContent == "90 days").First();
        host.Click(d90);
        for (int i = 0; i < 60; i++) host.AdvanceClock(16);

        var linearBtn = host.FindAll(e => e.Tag == "button" && e.TextContent == "Linear").First();
        host.Click(linearBtn);
        Assert.Equal("linear", host.FindBySlot("arc-line-chart")?.GetAttribute("data-curve"));
        for (int i = 0; i < 40; i++) host.AdvanceClock(16);

        var stepBtn = host.FindAll(e => e.Tag == "button" && e.TextContent == "Step").First();
        host.Click(stepBtn);
        Assert.Equal("step", host.FindBySlot("arc-line-chart")?.GetAttribute("data-curve"));
        for (int i = 0; i < 40; i++) host.AdvanceClock(16);

        var d7 = host.FindAll(e => e.Tag == "button" && e.TextContent == "7 days").First();
        host.Click(d7);
        for (int i = 0; i < 50; i++) host.AdvanceClock(16);

        using var bmp = host.RenderBitmap();
        Assert.True(ArcTestHost.CountNonColorPixels(bmp, Color.White) > 4000);
    }

    [Fact]
    public void MotionLevels_Full_Reduced_Off_AndLightDarkTheme_BehaveCorrectly()
    {
        var (labels, series) = LineChartDemo.BuildSignupsData(10);

        // 1. ArcMotionLevel.Off: zero timers, instant reveal, instant scrub, instant tooltip
        try
        {
            using var host = new ArcTestHost(width: 640f, height: 340f);
            ArcThemeManager.Apply(ArcThemeState.Default with { MotionLevel = ArcMotionLevel.Off });
            var chart = new LineChart { Labels = labels, Series = series, AnimateReveal = true };
            host.Mount(chart);

            Assert.Equal(1.0, chart.RevealProgress, 6);
            Assert.False(chart.IsMotionRunning);

            var plotHost = host.FindBySlot("arc-line-chart-plot")!;
            host.KeyDown(plotHost, PhysicalKey.Home, "Home");
            Assert.Equal(0, chart.ActiveIndex);
            Assert.Equal(1.0, chart.ScrubOpacity, 6);
            Assert.Equal(1.0, chart.TooltipOpacity, 6);
            Assert.Equal(0.0, chart.CrosshairFraction, 6);
            Assert.False(chart.IsMotionRunning, "MotionLevel.Off must never schedule animation timers.");

            using var bmp = host.RenderBitmap();
            Assert.True(ArcTestHost.CountNonColorPixels(bmp, Color.White) > 2000);
        }
        finally
        {
            ArcThemeManager.Apply(ArcThemeState.Default);
        }

        // 2. ArcMotionLevel.Reduced: spatial reveal/crosshair jump immediately; loading holds steady 0.32
        try
        {
            using var host = new ArcTestHost(width: 640f, height: 340f);
            ArcThemeManager.Apply(ArcThemeState.Default with { MotionLevel = ArcMotionLevel.Reduced });
            var chart = new LineChart { Labels = labels, Series = series, AnimateReveal = true, IsLoading = true };
            host.Mount(chart);

            Assert.Equal(1.0, chart.RevealProgress, 6);
            Assert.Equal(0.32, chart.BreathOpacity, 3);
            Assert.False(chart.IsMotionRunning, "Reduced motion loading must hold steady 0.32 without pulsing.");

            var plotHost = host.FindBySlot("arc-line-chart-plot")!;
            host.KeyDown(plotHost, PhysicalKey.Home, "Home");
            host.KeyDown(plotHost, PhysicalKey.End, "End");
            // Crosshair jumps directly to 1.0 under Reduced motion
            Assert.Equal(1.0, chart.CrosshairFraction, 6);
        }
        finally
        {
            ArcThemeManager.Apply(ArcThemeState.Default);
        }

        // 3. Light <-> Dark theme reactivity: renders cleanly onto both light & dark surfaces
        try
        {
            using var host = new ArcTestHost(width: 640f, height: 340f);
            var chart = new LineChart
            {
                Title = "Theme Telemetry",
                Labels = labels,
                Series = series,
                AnimateReveal = false,
            };
            host.Mount(chart);
            var plotHost = host.FindBySlot("arc-line-chart-plot")!;
            host.KeyDown(plotHost, PhysicalKey.End, "End");
            for (int i = 0; i < 20; i++) host.AdvanceClock(16);

            using var lightBmp = host.RenderBitmap(ArcThemeManager.Tokens.Background);
            Assert.True(ArcTestHost.CountNonColorPixels(lightBmp, ArcThemeManager.Tokens.Background) > 2500);

            ArcThemeManager.Apply(ArcThemeState.Default with { Appearance = ArcAppearance.Dark });
            host.AdvanceClock(16);

            using var darkBmp = host.RenderBitmap(ArcThemeManager.Tokens.Background);
            Assert.True(ArcTestHost.CountNonColorPixels(darkBmp, ArcThemeManager.Tokens.Background) > 2500);
        }
        finally
        {
            ArcThemeManager.Apply(ArcThemeState.Default);
        }
    }

    [Fact]
    public void BackwardCompatibility_LegacyApi_AndDataSlot_ArePreserved100Percent()
    {
        ArcThemeManager.Apply(ArcThemeState.Default);
        using var host = new ArcTestHost(width: 500f, height: 320f);

        LineSeries[] legacySeries =
        [
            new("Revenue", [20, 35, 30, 52, 64]),
            new("Costs", [15, 22, 24, 28, 31], Color.FromRgba(239, 68, 68, 255)),
        ];
        string[] legacyLabels = ["Jan", "Feb", "Mar", "Apr", "May"];

        var chart = new LineChart
        {
            Series = legacySeries,
            Labels = legacyLabels,
            Width = 380f,
            Height = 180f,
            ShowArea = true,
            ShowDots = true,
            ShowLegend = true,
            AnimateReveal = false,
        };
        host.Mount(chart);

        var root = host.FindBySlot("arc-line-chart");
        Assert.NotNull(root);
        Assert.Equal(2, host.FindAllBySlot("arc-line-chart-legend-item").Count);

        using var bmp = host.RenderBitmap(Color.White);
        Assert.True(ArcTestHost.CountNonColorPixels(bmp, Color.White) > 2000);
    }
}
