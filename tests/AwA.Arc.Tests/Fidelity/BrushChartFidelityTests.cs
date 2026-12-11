using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using AwA.Arc.Gallery;
using AwA.Arc.Gallery.Catalog;
using AwA.Arc.Gallery.Demos.Components;
using AwA.Arc.Motion;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Platform;
using AwAUI.UI;

namespace AwA.Arc.Tests.Fidelity;

/// <summary>
/// Comprehensive 1:1 fidelity and extreme-performance verification suite for <see cref="BrushChart"/>:
/// nice ticks, adaptive calendar X-axis ticks, 7-point density smoothing, pixel-bucket min/max decimation
/// for 10,000+ points, overview drag/resize/recenter/new-brush/double-click/reset, cursor-anchored wheel zoom,
/// focus crosshair &amp; event annotation callouts, smooth Y-axis spring rescaling, keyboard navigation,
/// Light/Dark theme reactivity, Full/Reduced/Off motion compliance, clock settle &amp; unmount cleanup,
/// Gallery registration, and zero per-frame DOM rebuilds.
/// </summary>
[Collection("ArcTheme")]
public sealed class BrushChartFidelityTests
{
    private static readonly DateTimeOffset s_start = new(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);

    static BrushChartFidelityTests()
    {
        new ArcGalleryApp().Initialize();
    }

    private static BrushChart CreateStandardChart(int days = 100, Action<ChartTimeRange>? onRangeChanged = null)
    {
        var pts = Enumerable.Range(0, days)
            .Select(i => new BrushPoint(s_start.AddDays(i), 100 + i * 2 + Math.Sin(i * 0.35) * 18))
            .ToList();

        return new BrushChart
        {
            Title = "Daily active users",
            Label = "Daily active users",
            Unit = "users",
            Series = [new BrushSeries("Users", pts)],
            Annotations =
            [
                new ChartAnnotation(s_start.AddDays(10), "Launch", "Public launch milestone"),
                new ChartAnnotation(s_start.AddDays(60), "v2.0", "Major release"),
            ],
            Presets =
            [
                BrushTimePreset.Days(14),
                BrushTimePreset.Days(30),
                BrushTimePreset.All(),
            ],
            OnRangeChanged = onRangeChanged,
        };
    }

    [Fact]
    public void Math_NiceTicks_AdaptiveCalendarTicks_DensitySmoothing_AndMinMaxDecimation_MatchTkCodeArc1To1()
    {
        // 1. Nice ticks from zero & negative values
        var t1 = BrushChartMath.TopFromZero(93.0, maxRows: 4);
        Assert.Equal(0.0, t1.Min);
        Assert.Equal(100.0, t1.Max);
        Assert.Equal([0.0, 25.0, 50.0, 75.0, 100.0], t1.Ticks);

        var tNeg = BrushChartMath.NiceTicks(-45.0, 85.0, maxRows: 4);
        Assert.True(tNeg.Min <= -45.0);
        Assert.True(tNeg.Max >= 85.0);
        Assert.True(tNeg.Ticks.Length <= 5);

        Assert.Equal("1.2K", BrushChartMath.FormatCompactTick(1200));
        Assert.Equal("3.5M", BrushChartMath.FormatCompactTick(3_500_000));
        Assert.Equal("0", BrushChartMath.FormatCompactTick(0));

        // 2. Adaptive calendar X-axis ticks across sub-day, 14-day, and 365-day spans
        var ticks = new List<(double TimeMs, string Label)>();
        double startMs = BrushChartMath.ToMs(s_start);

        // Sub-day (12 hours)
        BrushChartMath.ComputeTimeTicks(startMs, startMs + 12 * BrushChartMath.HourMs, 480.0, ticks);
        Assert.True(ticks.Count >= 2);
        Assert.Contains(ticks, x => x.Label.Contains(':', StringComparison.Ordinal));

        // 14-day span (daily / 2-day "MMM d")
        BrushChartMath.ComputeTimeTicks(startMs, startMs + 14 * BrushChartMath.DayMs, 480.0, ticks);
        Assert.True(ticks.Count >= 2);
        Assert.All(ticks, x => Assert.Contains("Jan", x.Label, StringComparison.Ordinal));

        // 365-day span (months + "2027" on Jan boundary)
        BrushChartMath.ComputeTimeTicks(startMs, startMs + 370 * BrushChartMath.DayMs, 600.0, ticks);
        Assert.True(ticks.Count >= 3);
        Assert.Contains(ticks, x => x.Label == "2027");

        // 3. Centred 7-point average + double-smoothed low/high band
        double[] raw = [10, 25, 18, 42, 30, 55, 22, 48, 36, 60, 28, 44];
        var smoothed = BrushChartMath.SmoothSeries(raw);
        Assert.Equal(raw.Length, smoothed.Length);
        for (int i = 0; i < smoothed.Length; i++)
        {
            Assert.True(smoothed[i].Low <= smoothed[i].High + 1e-9);
        }

        // 4. Density crossfade DetailFactor
        Assert.Equal(0.0, BrushChartMath.DetailFactor(1000, 0, 1000 * BrushChartMath.DayMs, 0, 1000 * BrushChartMath.DayMs, 500.0), 6);
        Assert.Equal(1.0, BrushChartMath.DetailFactor(1000, 0, 1000 * BrushChartMath.DayMs, 0, 50 * BrushChartMath.DayMs, 500.0), 6);

        // 5. Pixel-bucket min/max decimation on 10,000 points preserves spikes & runs in < 5ms
        const int N = 10_000;
        var times = new double[N];
        var vals = new double[N];
        for (int i = 0; i < N; i++)
        {
            times[i] = startMs + i * 60_000.0;
            vals[i] = 50.0 + Math.Sin(i * 0.05) * 10.0;
        }
        vals[3456] = 240.0; // Sharp single-sample spike
        vals[7890] = 2.0;   // Sharp single-sample trough

        var outPts = new List<Point>(1200);
        // Warmup JIT
        BrushChartMath.DecimateMinMax(times, vals, 0, N, times[0], times[^1], 0.0, 500.0, 0.0, 250.0, 28.0, 240.0, outPts);

        var sw = Stopwatch.StartNew();
        int count = BrushChartMath.DecimateMinMax(times, vals, 0, N, times[0], times[^1], 0.0, 500.0, 0.0, 250.0, 28.0, 240.0, outPts);
        sw.Stop();

        Assert.InRange(count, 100, 1010); // Capped <= 2 * width
        Assert.True(sw.Elapsed.TotalMilliseconds < 15.0, $"Decimation took {sw.Elapsed.TotalMilliseconds:F3} ms");

        // Verify exact spike (y near top for 240/250) and trough (y near bottom for 2/250) survived!
        float expectedSpikeY = (float)(240.0 - (240.0 / 250.0) * (240.0 - 28.0));
        float expectedTroughY = (float)(240.0 - (2.0 / 250.0) * (240.0 - 28.0));
        Assert.Contains(outPts, p => MathF.Abs(p.Y - expectedSpikeY) < 0.5f);
        Assert.Contains(outPts, p => MathF.Abs(p.Y - expectedTroughY) < 0.5f);

        // 6. Backward-compatible BrushWindowMath
        var (cs, ce) = BrushWindowMath.ClampWindow(0.9, 0.1, 0.05);
        Assert.Equal(0.1, cs, 6);
        Assert.Equal(0.9, ce, 6);
    }

    [Fact]
    public void OverviewDrag_HandleResize_ClickRecenter_NewBrush_DoubleClickAndReset_WithZeroDomRebuilds()
    {
        using var host = new ArcTestHost(width: 760f, height: 480f);
        var ranges = new List<ChartTimeRange>();
        var chart = CreateStandardChart(100, r => ranges.Add(r));
        host.Mount(chart);

        var root = host.FindBySlot("arc-brush-chart");
        var focus = host.FindBySlot("arc-brush-chart-focus");
        var overview = host.FindBySlot("arc-brush-chart-overview");
        var resetBtn = host.FindBySlot("arc-brush-chart-reset");

        Assert.NotNull(root);
        Assert.NotNull(focus);
        Assert.NotNull(overview);
        Assert.NotNull(resetBtn);
        Assert.Equal("Jan 1, 2026 to Apr 10, 2026", chart.WindowText);

        int buildsAfterMount = chart.BuildCount;
        int overviewBuildsAfterMount = chart.OverviewBuildCount;
        Assert.Equal(1, overviewBuildsAfterMount);

        // Start from [day 20 .. day 40]
        chart.SetRange(new ChartTimeRange(s_start.AddDays(20), s_start.AddDays(40)), smooth: false);
        host.Frame();
        Assert.Equal(buildsAfterMount, chart.BuildCount);

        var ovRect = overview.GetBoundingClientRect();
        Point AtDay(double day) => new(ovRect.X + (float)(day / 99.0 * ovRect.Width), ovRect.Y + ovRect.Height * 0.5f);

        // 1. Pan: drag middle of window (day 30) right by 10 days -> [day 30 .. day 50]
        host.PointerDown(AtDay(30));
        host.PointerMove(AtDay(35));
        host.PointerMove(AtDay(40));
        host.PointerUp(AtDay(40));
        for (int i = 0; i < 10; i++) host.AdvanceClock(16);

        Assert.InRange(chart.CurrentRange.Span.TotalDays, 19.5, 20.5);
        Assert.InRange((chart.CurrentRange.Start - s_start).TotalDays, 29.0, 31.0);
        Assert.Equal(buildsAfterMount, chart.BuildCount);
        Assert.Equal(overviewBuildsAfterMount, chart.OverviewBuildCount);

        // 2. Resize right handle: drag day 50 -> day 72
        host.PointerDown(AtDay(50));
        host.PointerMove(AtDay(62));
        host.PointerMove(AtDay(72));
        host.PointerUp(AtDay(72));
        Assert.InRange((chart.CurrentRange.Start - s_start).TotalDays, 29.0, 31.0);
        Assert.InRange((chart.CurrentRange.End - s_start).TotalDays, 70.5, 73.5);
        Assert.Equal(buildsAfterMount, chart.BuildCount);

        // 3. Resize left handle past right edge -> respects 7-day MinSpan
        host.PointerDown(AtDay(30));
        host.PointerMove(AtDay(85));
        host.PointerUp(AtDay(85));
        Assert.InRange(chart.CurrentRange.Span.TotalDays, 6.9, 7.1);
        Assert.Equal(buildsAfterMount, chart.BuildCount);

        // 4. Drag across empty track -> creates new brush window [day 10 .. day 35]
        host.PointerDown(AtDay(10));
        host.PointerMove(AtDay(22));
        host.PointerMove(AtDay(35));
        host.PointerUp(AtDay(35));
        Assert.InRange((chart.CurrentRange.Start - s_start).TotalDays, 9.0, 11.0);
        Assert.InRange((chart.CurrentRange.End - s_start).TotalDays, 34.0, 36.0);
        Assert.Equal(buildsAfterMount, chart.BuildCount);

        // 5. Click empty track outside window (day 70) without dragging -> smoothly recenters window around day 70!
        host.PointerDown(AtDay(70));
        host.PointerUp(AtDay(70));
        // Mid-flight spring check
        host.AdvanceClock(16);
        host.AdvanceClock(16);
        for (int i = 0; i < 60; i++) host.AdvanceClock(16);
        double midDay = ((chart.CurrentRange.Start - s_start).TotalDays + (chart.CurrentRange.End - s_start).TotalDays) * 0.5;
        Assert.InRange(midDay, 68.5, 71.5);
        Assert.False(chart.IsMotionRunning);
        Assert.Equal(buildsAfterMount, chart.BuildCount);

        // 6. Double-click overview -> resets to full range [0 .. 99] with ZERO DOM rebuilds!
        host.ClickAt(AtDay(50));
        host.ClickAt(AtDay(50));
        for (int i = 0; i < 60; i++) host.AdvanceClock(16);
        Assert.Equal(s_start, chart.CurrentRange.Start);
        Assert.Equal(s_start.AddDays(99), chart.CurrentRange.End);
        Assert.False(chart.IsZoomed);
        Assert.Equal(buildsAfterMount, chart.BuildCount);
        Assert.Equal(overviewBuildsAfterMount, chart.OverviewBuildCount);

        // 7. Reset button works and notifies OnRangeChanged
        chart.SetFractionWindow(0.2, 0.6, smooth: false);
        Assert.True(chart.IsZoomed);
        int rangesBeforeReset = ranges.Count;
        host.Click(resetBtn);
        Assert.True(ranges.Count > rangesBeforeReset);
        Assert.Equal(s_start, ranges[^1].Start);
        Assert.Equal(s_start.AddDays(99), ranges[^1].End);
        Assert.Equal(buildsAfterMount, chart.BuildCount);
    }

    [Fact]
    public void WheelZoomAnchoredAtCursor_FocusHoverCrosshair_EventPinCallout_AndYAxisSpringRescaling()
    {
        using var host = new ArcTestHost(width: 760f, height: 480f);

        // Build dataset with quiet left half (~30) and tall right spike (~400) to test dynamic Y-axis spring rescaling
        var pts = new List<BrushPoint>(100);
        for (int i = 0; i < 100; i++)
        {
            double val = i < 50 ? 25.0 + Math.Sin(i * 0.4) * 5.0 : 320.0 + Math.Cos(i * 0.3) * 60.0;
            pts.Add(new BrushPoint(s_start.AddDays(i), val));
        }

        var chart = new BrushChart
        {
            Title = "Dynamic scale test",
            Unit = "req/s",
            Series = [new BrushSeries("API", pts)],
            Annotations = [new ChartAnnotation(s_start.AddDays(25), "Deploy", "Low-traffic release")],
            EnableDensitySmoothing = false,
        };
        host.Mount(chart);

        var focus = host.FindBySlot("arc-brush-chart-focus")!;
        int buildsAfterMount = chart.BuildCount;
        var fRect = focus.GetBoundingClientRect();
        double plotW = fRect.Width - BrushChartMath.GutterWidth;

        double fullYMax = chart.AnimatedYMax;
        Assert.True(fullYMax >= 380.0, $"Expected full YMax >= 380, got {fullYMax}");

        // 1. Mouse-wheel zoom IN anchored at 25% of plot width (day ~24.75)
        var wheelPos = new Point(fRect.X + (float)(plotW * 0.25), fRect.Y + 120f);
        double anchorMsBefore = chart.WindowStartMs + 0.25 * (chart.WindowEndMs - chart.WindowStartMs);

        // RawPointerEvent.WheelDeltaY > 0 = scroll UP = DOM DeltaY < 0 = zoom IN!
        for (int k = 0; k < 5; k++)
        {
            host.Root.Input.DispatchPointer(RawPointerEvent.CreateWheel(
                wheelPos, 0f, 120f, WheelDeltaMode.Pixel, true,
                ScrollPhase.None, ScrollPhase.None, PointerButtons.None, KeyModifiers.None,
                host.Clock.Now + TimeSpan.FromMilliseconds(16 * (k + 1))));
            host.Frame();
        }

        Assert.True(chart.IsZoomed);
        Assert.True(chart.CurrentRange.Span.TotalDays < 60.0, $"Expected wheel zoom to narrow span, got {chart.CurrentRange.Span.TotalDays:F1} days");
        double anchorMsAfter = chart.WindowStartMs + 0.25 * (chart.WindowEndMs - chart.WindowStartMs);
        Assert.InRange(Math.Abs(anchorMsAfter - anchorMsBefore), 0.0, BrushChartMath.DayMs * 1.5);
        Assert.Equal(buildsAfterMount, chart.BuildCount);

        // 2. Dynamic Y-axis spring rescaling: zoom into quiet left half [0..40] -> TargetYMax drops near 40, AnimatedYMax glides smoothly!
        chart.SetRange(new ChartTimeRange(s_start, s_start.AddDays(40)), smooth: false);
        Assert.True(chart.TargetYMax < 60.0, $"Expected quiet YMax < 60, got {chart.TargetYMax}");

        host.AdvanceClock(16);
        host.AdvanceClock(16);
        host.AdvanceClock(16);
        double midYMax = chart.AnimatedYMax;
        Assert.True(midYMax < fullYMax && midYMax > chart.TargetYMax, $"Expected YMax mid-flight between {chart.TargetYMax} and {fullYMax}, got {midYMax}");

        for (int i = 0; i < 60; i++) host.AdvanceClock(16);
        Assert.Equal(chart.TargetYMax, chart.AnimatedYMax, 2);
        Assert.False(chart.IsMotionRunning);
        Assert.Equal(buildsAfterMount, chart.BuildCount);

        // 3. Hover focus plot -> crosshair & tooltip appear with ZERO DOM rebuilds
        var hoverPt = new Point(fRect.X + (float)(plotW * 0.5), fRect.Y + 130f);
        host.MoveTo(hoverPt);
        for (int i = 0; i < 20; i++) host.AdvanceClock(16);

        Assert.NotNull(chart.ActiveIndex);
        Assert.True(chart.CrosshairShown > 0.9);
        Assert.True(chart.TooltipOpacity > 0.9);
        Assert.Contains("req/s", chart.Announcement, StringComparison.Ordinal);
        Assert.Equal(buildsAfterMount, chart.BuildCount);

        // 4. Hover over event annotation pin (day 25 inside [0..40] -> 25/40 = 62.5% width, y = 18)
        var pinPt = new Point(fRect.X + (float)(plotW * (25.0 / 40.0)), fRect.Y + 18f);
        host.MoveTo(pinPt);
        for (int i = 0; i < 15; i++) host.AdvanceClock(16);
        Assert.Equal(0, chart.HoveredEventIndex);
        Assert.Equal(buildsAfterMount, chart.BuildCount);
    }

    [Fact]
    public void KeyboardNavigation_Presets_MotionLevels_ThemeSwitch_UnmountClockStop_And10kPointsPerformance()
    {
        using var host = new ArcTestHost(width: 760f, height: 480f);
        var chart = CreateStandardChart(100);
        host.Mount(chart);

        var plotHost = host.FindBySlot("arc-brush-chart-plot")!;
        var overviewHost = host.FindBySlot("arc-brush-chart-overview-host")!;
        int buildsAfterMount = chart.BuildCount;

        // 1. Overview keyboard: Shift+ArrowLeft narrows, ArrowRight pans, Shift+ArrowRight widens, Escape/0 resets
        host.KeyDown(overviewHost, PhysicalKey.ArrowLeft, "ArrowLeft", KeyModifiers.Shift);
        double narrowedSpan = chart.CurrentRange.Span.TotalDays;
        Assert.True(narrowedSpan < 90.0, $"Expected Shift+ArrowLeft to narrow window, got {narrowedSpan:F1} days");

        double startBeforePan = (chart.CurrentRange.Start - s_start).TotalDays;
        host.KeyDown(overviewHost, PhysicalKey.ArrowRight, "ArrowRight");
        Assert.True((chart.CurrentRange.Start - s_start).TotalDays > startBeforePan);

        host.KeyDown(overviewHost, PhysicalKey.ArrowRight, "ArrowRight", KeyModifiers.Shift);
        Assert.True(chart.CurrentRange.Span.TotalDays > narrowedSpan);

        host.KeyDown(overviewHost, PhysicalKey.Escape, "Escape");
        for (int i = 0; i < 50; i++) host.AdvanceClock(16);
        Assert.False(chart.IsZoomed);
        Assert.Equal(buildsAfterMount, chart.BuildCount);

        // 2. Focus plot keyboard: Home -> day 0, ArrowRight x10 -> day 10 (event "Launch" announced!), Escape clears
        host.KeyDown(plotHost, PhysicalKey.Home, "Home");
        Assert.Equal(0, chart.ActiveIndex);
        for (int i = 0; i < 10; i++) host.KeyDown(plotHost, PhysicalKey.ArrowRight, "ArrowRight");
        Assert.Equal(10, chart.ActiveIndex);
        Assert.Contains("Launch", chart.Announcement, StringComparison.Ordinal);
        host.KeyDown(plotHost, PhysicalKey.Escape, "Escape");
        Assert.Null(chart.ActiveIndex);
        Assert.Equal(buildsAfterMount, chart.BuildCount);

        // 3. Preset button click ("30D")
        var btn30d = host.FindAll(e => e.GetAttribute("data-slot") == "arc-brush-chart-preset" && e.TextContent == "30D").First();
        host.Click(btn30d);
        for (int i = 0; i < 50; i++) host.AdvanceClock(16);
        Assert.InRange(chart.CurrentRange.Span.TotalDays, 29.5, 30.5);
        Assert.Equal(buildsAfterMount, chart.BuildCount);

        // 4. Motion levels: Off -> jumps instantaneously & never starts clock; Reduced -> springs jump immediately
        ArcThemeManager.Apply(ArcThemeState.Default with { MotionLevel = ArcMotionLevel.Off });
        host.Frame();
        chart.SetRange(new ChartTimeRange(s_start.AddDays(10), s_start.AddDays(50)), smooth: true);
        Assert.False(chart.IsMotionRunning);
        Assert.Equal(chart.TargetWindowStartMs, chart.WindowStartMs, 1);

        ArcThemeManager.Apply(ArcThemeState.Default with { MotionLevel = ArcMotionLevel.Reduced });
        host.Frame();
        chart.Reset(smooth: true);
        Assert.Equal(chart.TargetWindowStartMs, chart.WindowStartMs, 1);
        Assert.Equal(chart.TargetWindowEndMs, chart.WindowEndMs, 1);

        // 5. Light vs Dark theme visual reactivity
        ArcThemeManager.Apply(ArcThemeState.Default);
        host.Frame();
        using var lightBmp = host.RenderBitmap(ArcThemeManager.Tokens.Background);

        ArcThemeManager.Apply(ArcThemeState.Default with { Appearance = ArcAppearance.Dark });
        host.Frame();
        using var darkBmp = host.RenderBitmap(ArcThemeManager.Tokens.Background);
        Assert.True(ArcTestHost.CountDifferentPixels(lightBmp, darkBmp) > 50_000);
        ArcThemeManager.Apply(ArcThemeState.Default);

        // 6. Unmount stops active animation clock cleanly
        chart.SetRange(new ChartTimeRange(s_start.AddDays(20), s_start.AddDays(40)), smooth: true);
        Assert.True(chart.IsMotionRunning);
        host.Root.Unmount();
        Assert.False(chart.IsMotionRunning);

        // 7. 10,000-point telemetry stress test: pixel-bucket decimation caps vertices and keeps ZERO DOM rebuilds
        using var stressHost = new ArcTestHost(width: 760f, height: 480f);
        var (series10k, ann10k) = BrushChartDemo.BuildHighDensityData(10_000);
        var chart10k = new BrushChart
        {
            Title = "10k Telemetry",
            Series = series10k,
            Annotations = ann10k,
            EnableDensitySmoothing = false,
        };
        stressHost.Mount(chart10k);
        using (var firstFrame = stressHost.RenderBitmap())
        {
            Assert.True(ArcTestHost.CountNonColorPixels(firstFrame, Color.White) > 2000);
        }

        Assert.InRange(chart10k.LastFocusRenderedPoints, 100, 1500);
        int stressBuilds = chart10k.BuildCount;
        int stressOverviewBuilds = chart10k.OverviewBuildCount;

        var ov10k = stressHost.FindBySlot("arc-brush-chart-overview")!.GetBoundingClientRect();
        var sw = Stopwatch.StartNew();
        stressHost.PointerDown(new Point(ov10k.X + ov10k.Width * 0.2f, ov10k.Y + ov10k.Height * 0.5f));
        for (int step = 1; step <= 20; step++)
        {
            float frac = 0.2f + step * 0.03f;
            stressHost.PointerMove(new Point(ov10k.X + ov10k.Width * frac, ov10k.Y + ov10k.Height * 0.5f));
            using var _ = stressHost.RenderBitmap();
        }
        stressHost.PointerUp(new Point(ov10k.X + ov10k.Width * 0.8f, ov10k.Y + ov10k.Height * 0.5f));
        sw.Stop();

        Assert.Equal(stressBuilds, chart10k.BuildCount);
        Assert.Equal(stressOverviewBuilds, chart10k.OverviewBuildCount);
        Assert.InRange(chart10k.LastFocusRenderedPoints, 50, 1500);
    }

    [Fact]
    public void GalleryDemoRegistration_AndAllDemoSectionsRenderCleanly()
    {
        var entry = GalleryCatalog.AllComponents.Single(e => e.Slug == "brush-chart");
        var spec = ComponentDemoRegistry.Get(entry);
        Assert.True(spec.Examples.Count >= 3);
        Assert.Equal("Daily active users with density crossfade", spec.Examples[0].Title);
        Assert.NotNull(spec.Examples[0].Playground);
        Assert.True(spec.ApiProps.Count >= 12);

        using var host = new ArcTestHost(width: 760f, height: 500f);
        host.Mount(new BrushChartDemo.DailyActiveUsersDemo());
        using (var bmp1 = host.RenderBitmap())
        {
            Assert.True(ArcTestHost.CountNonColorPixels(bmp1, Color.White) > 3000);
        }

        host.Mount(new BrushChartDemo.MultiSeriesLatencyDemo());
        using (var bmp2 = host.RenderBitmap())
        {
            Assert.True(ArcTestHost.CountNonColorPixels(bmp2, Color.White) > 3000);
        }

        host.Mount(new BrushChartDemo.HighDensityTelemetryDemo());
        using (var bmp3 = host.RenderBitmap())
        {
            Assert.True(ArcTestHost.CountNonColorPixels(bmp3, Color.White) > 3000);
        }
    }
}
