using System;
using System.Collections.Generic;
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
/// 1:1 fidelity &amp; extreme-performance verification suite for <see cref="BarChart"/> covering:
/// nice-number 1–2–5 value ticks, smart non-overlapping category axis stride, staggered mount spring wave,
/// smooth hover spotlight + crosshair + velocity-preserving spring tooltip glide, multi-series grouped &amp;
/// stacked modes with interactive legend collapse/preview, horizontal orientation, keyboard navigation,
/// Light/Dark theme reactivity, Full/Reduced/Off motion compliance, clean clock settlement &amp; unmount disposal,
/// zero per-frame DOM rebuilds, and Gallery <c>[ModuleInitializer]</c> registration.
/// </summary>
[Collection("ArcTheme")]
public sealed class BarChartFidelityTests
{
    static BarChartFidelityTests()
    {
        new ArcGalleryApp().Initialize();
    }

    [Fact]
    public void NiceTicks125_LabelStride_AndColorShades_MatchSpecification()
    {
        // 1. Nice-number 1-2-5 ladder ticks
        var t74 = BarChartMath.ComputeNiceTicks(74.0, maxRows: 4);
        Assert.Equal(0.0, t74.Min);
        Assert.Equal(20.0, t74.Step);
        Assert.Equal([0.0, 20.0, 40.0, 60.0, 80.0], t74.Ticks);

        var t360 = BarChartMath.ComputeNiceTicks(360.0, maxRows: 4);
        Assert.Equal(100.0, t360.Step);
        Assert.Equal([0.0, 100.0, 200.0, 300.0, 400.0], t360.Ticks);

        var t034 = BarChartMath.ComputeNiceTicks(0.34, maxRows: 4);
        Assert.Equal(0.1, t034.Step);
        Assert.Equal([0.0, 0.1, 0.2, 0.3, 0.4], t034.Ticks);

        // Zero / negative input stays safe
        var tZero = BarChartMath.ComputeNiceTicks(0.0);
        Assert.True(tZero.Max >= 1.0 && tZero.Ticks.Length >= 2);

        // Clean removes IEEE-754 noise
        Assert.Equal(0.3, BarChartMath.Clean(0.1 + 0.2));

        // 2. Category axis label stride always keeps latest bar and prevents collisions
        double[] widths = new double[30];
        Array.Fill(widths, 38.0);
        var picks = new List<int>();
        var shifts = new List<double>();
        BarChartMath.PickBarAxisLabels(30, widths, plotWidth: 320.0, minGap: 10.0, picks, shifts);
        Assert.True(picks.Count >= 2 && picks.Count <= 8);
        Assert.Equal(29, picks[^1]); // Latest bar always labeled
        Assert.Equal(picks.Count, shifts.Count);

        // Verify zero overlap between consecutive picked labels
        double slot = 320.0 / 30.0;
        for (int i = 1; i < picks.Count; i++)
        {
            double prevRight = (picks[i - 1] + 0.5) * slot - 19.0 + shifts[i - 1] + 38.0;
            double currLeft = (picks[i] + 0.5) * slot - 19.0 + shifts[i];
            Assert.True(currLeft >= prevRight + 9.5, $"Labels {picks[i - 1]} and {picks[i]} overlapped.");
        }

        // 3. OKLab resting and dimmed shades differ cleanly from base accent in both Light and Dark themes
        ArcThemeManager.Apply(ArcThemeState.Default);
        var lightTokens = ArcThemeManager.Tokens;
        var lightRest = BarChartMath.RestingShade(lightTokens.Accent, lightTokens);
        var lightDim = BarChartMath.DimmedShade(lightTokens.Accent, lightTokens);
        Assert.NotEqual(lightTokens.Accent, lightRest);
        Assert.NotEqual(lightRest, lightDim);

        ArcThemeManager.Apply(ArcThemeState.Default with { Appearance = ArcAppearance.Dark });
        try
        {
            var darkTokens = ArcThemeManager.Tokens;
            var darkRest = BarChartMath.RestingShade(darkTokens.Accent, darkTokens);
            var darkDim = BarChartMath.DimmedShade(darkTokens.Accent, darkTokens);
            Assert.NotEqual(darkRest, darkDim);
            Assert.NotEqual(lightRest, darkRest);
        }
        finally
        {
            ArcThemeManager.Apply(ArcThemeState.Default);
        }
    }

    [Fact]
    public void SingleSeries_StaggeredMountSpring_HoverSpotlight_TooltipGlide_Keyboard_AndZeroDomRebuilds()
    {
        using var host = new ArcTestHost(width: 680f, height: 380f);
        var data = new ChartDatum[]
        {
            new("Mon", 30),
            new("Tue", 50),
            new("Wed", 20),
            new("Thu", 60),
            new("Fri", 45),
            new("Sat", 35),
            new("Sun", 40),
        };

        int? lastActive = null;
        var chart = new BarChart
        {
            Label = "Active minutes",
            Period = "Sep 15–21, 2026",
            Unit = "min",
            ShowHeadline = true,
            ShowAverage = true,
            ShowGrid = true,
            ShowLabels = true,
            AnimateOnMount = true,
            Width = 520f,
            Height = 200f,
            Data = data,
            OnActiveChanged = (idx, _) => lastActive = idx,
        };
        host.Mount(chart);

        int buildsAfterMount = chart.BuildCount;
        Assert.Equal(40.0, chart.Average, 6);
        Assert.True(chart.IsMotionRunning, "Mount staggered wave should start animation clock.");

        // Mid-wave check: first bar starts growing before the last bar (staggered wave)
        host.AdvanceClock(80);
        double firstMid = chart.BarValueAt(0);
        double lastMid = chart.BarValueAt(6);
        Assert.True(firstMid > 1.0, $"Expected first bar to be growing mid-wave, got {firstMid:F2}");
        Assert.True(firstMid / 30.0 > lastMid / 40.0, $"Expected left-to-right wave (first ratio={firstMid / 30.0:F2}, last ratio={lastMid / 40.0:F2}).");
        Assert.Equal(buildsAfterMount, chart.BuildCount);

        // Advance until settled -> all bars reach exact target and animation clock stops cleanly!
        for (int i = 0; i < 80; i++) host.AdvanceClock(16);
        Assert.False(chart.IsMotionRunning, "Animation clock must stop immediately upon spring settlement.");
        for (int i = 0; i < data.Length; i++)
        {
            Assert.Equal(data[i].Value, chart.BarValueAt(i), 2);
        }
        Assert.Equal(buildsAfterMount, chart.BuildCount);

        // Resting headline shows Daily average 40 min
        var headline = host.FindBySlot("arc-bar-chart-headline");
        Assert.NotNull(headline);
        Assert.Contains("Daily average", headline!.TextContent, StringComparison.Ordinal);
        Assert.Contains("40", headline.TextContent, StringComparison.Ordinal);

        // Hover leftmost bar -> spotlight + crosshair + tooltip open + headline switches to Total / Mon
        var surface = host.FindBySlot("arc-bar-chart-surface")!;
        var box = surface.GetBoundingClientRect();
        var leftPt = new Point(box.X + 32f, box.Y + box.Height * 0.5f);
        var rightPt = new Point(box.X + box.Width - 76f, box.Y + box.Height * 0.5f);

        host.MoveTo(leftPt);
        host.AdvanceClock(200);
        Assert.Equal(0, chart.ActiveIndex);
        Assert.Equal(0, lastActive);
        Assert.True(chart.ScrubOpacity > 0.9);
        Assert.Contains("Total", headline.TextContent, StringComparison.Ordinal);
        Assert.Contains("Mon", headline.TextContent, StringComparison.Ordinal);
        Assert.Equal(buildsAfterMount, chart.BuildCount);

        var tipLeft = host.FindBySlot("arc-chart-tooltip");
        Assert.NotNull(tipLeft);
        float xLeft = tipLeft!.BoundingRect.X;

        // Move hover to rightmost bar -> tooltip glides smoothly with ZERO BarChart builds & ZERO per-frame tooltip builds!
        host.MoveTo(rightPt);
        int tipBuildsAfterMove = chart.TooltipBuildCount;
        host.AdvanceClock(48);
        float xMid = host.FindBySlot("arc-chart-tooltip")!.BoundingRect.X;
        for (int i = 0; i < 30; i++) host.AdvanceClock(16);
        float xRight = host.FindBySlot("arc-chart-tooltip")!.BoundingRect.X;

        Assert.Equal(6, chart.ActiveIndex);
        Assert.True(xRight > xLeft + 150f, $"Expected tooltip to glide right (left={xLeft}, right={xRight}).");
        Assert.InRange(xMid, xLeft + 5f, xRight - 5f);
        Assert.Equal(buildsAfterMount, chart.BuildCount);
        Assert.Equal(tipBuildsAfterMove, chart.TooltipBuildCount);

        // Keyboard navigation (Home, ArrowRight, End, PageDown, Escape) with ZERO BarChart DOM rebuilds!
        var plot = host.FindBySlot("arc-bar-chart-plot")!;
        host.KeyDown(plot, PhysicalKey.Home, "Home");
        Assert.Equal(0, chart.ActiveIndex);
        host.KeyDown(plot, PhysicalKey.ArrowRight, "ArrowRight");
        Assert.Equal(1, chart.ActiveIndex);
        host.KeyDown(plot, PhysicalKey.End, "End");
        Assert.Equal(6, chart.ActiveIndex);
        host.KeyDown(plot, PhysicalKey.ArrowLeft, "ArrowLeft");
        Assert.Equal(5, chart.ActiveIndex);
        host.KeyDown(plot, PhysicalKey.PageDown, "PageDown");
        Assert.Equal(0, chart.ActiveIndex);
        host.KeyDown(plot, PhysicalKey.Escape, "Escape");
        for (int i = 0; i < 20; i++) host.AdvanceClock(16);
        Assert.Null(chart.ActiveIndex);
        Assert.False(chart.IsMotionRunning);
        Assert.Equal(buildsAfterMount, chart.BuildCount);

        // Summary & data table match TKCode.Arc contract
        Assert.Contains("Active minutes", chart.Summary, StringComparison.Ordinal);
        Assert.Contains("Highest Thu, 60 min", chart.Summary, StringComparison.Ordinal);
        Assert.Contains("Lowest Wed, 20 min", chart.Summary, StringComparison.Ordinal);
        Assert.Contains("Day\tActive minutes", chart.DataTableText, StringComparison.Ordinal);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void MultiSeries_Grouped_And_Stacked_LegendToggle_AndHorizontalOrientation()
    {
        var (months, series) = BarChartDemo.BuildQuarterlyRevenueData();

        // 1. Grouped multi-series + interactive legend toggle
        using (var host = new ArcTestHost(width: 680f, height: 420f))
        {
            IReadOnlyList<string>? lastHidden = null;
            var grouped = new BarChart
            {
                Title = "Revenue",
                Unit = "k",
                Mode = BarChartMode.Grouped,
                ShowLegend = true,
                AnimateOnMount = false,
                Width = 560f,
                Height = 220f,
                Labels = months,
                Series = series,
                OnHiddenSeriesChanged = h => lastHidden = h,
            };
            host.Mount(grouped);

            Assert.Equal("grouped", host.FindBySlot("arc-bar-chart")?.GetAttribute("data-mode"));
            // Max single value is 112 -> 1-2-5 ladder with 4 rows yields step 50 -> max 150
            Assert.Equal(150.0, grouped.CurrentTicks.Max);

            // Toggle Enterprise series off -> collapses smoothly to 0 and rescales axis down (max becomes 74 -> 80)!
            var entPill = host.FindAllBySlot("arc-bar-chart-legend-item").First(e => e.TextContent == "Enterprise");
            Assert.Equal("true", entPill.GetAttribute("aria-pressed"));
            host.Click(entPill);
            Assert.Equal("false", entPill.GetAttribute("aria-pressed"));
            Assert.NotNull(lastHidden);
            Assert.Contains("enterprise", lastHidden!);

            int buildsAfterClick = grouped.BuildCount;
            for (int i = 0; i < 60; i++) host.AdvanceClock(16);
            Assert.Equal(0.0, grouped.PresenceOf("enterprise"), 3);
            Assert.Equal(80.0, grouped.CurrentTicks.Max);
            Assert.False(grouped.IsMotionRunning);
            Assert.Equal(buildsAfterClick, grouped.BuildCount);

            using var bmp = host.RenderBitmap();
            Assert.True(ArcTestHost.CountNonColorPixels(bmp, Color.White) > 3000);
            Assert.Empty(host.Diagnostics);
        }

        // 2. Stacked multi-series
        using (var host = new ArcTestHost(width: 680f, height: 420f))
        {
            var stacked = new BarChart
            {
                Mode = BarChartMode.Stacked,
                ShowLegend = true,
                ShowValueLabels = true,
                AnimateOnMount = false,
                Width = 560f,
                Height = 220f,
                Labels = months,
                Series = series,
            };
            host.Mount(stacked);

            Assert.Equal("stacked", host.FindBySlot("arc-bar-chart")?.GetAttribute("data-mode"));
            // Peak stacked total in Jun is 112 + 74 + 46 = 232 -> 1-2-5 ladder step 100 -> max 300
            Assert.Equal(300.0, stacked.CurrentTicks.Max);

            var surface = host.FindBySlot("arc-bar-chart-surface")!;
            var box = surface.GetBoundingClientRect();
            host.MoveTo(new Point(box.X + box.Width * 0.5f, box.Y + box.Height * 0.5f));
            host.AdvanceClock(200);
            var tip = host.FindBySlot("arc-chart-tooltip");
            Assert.NotNull(tip);
            Assert.Contains("Total", tip!.TextContent, StringComparison.Ordinal);

            using var bmp = host.RenderBitmap();
            Assert.True(ArcTestHost.CountNonColorPixels(bmp, Color.White) > 3000);
            Assert.Empty(host.Diagnostics);
        }

        // 3. Horizontal orientation with value labels and dashed grid
        using (var host = new ArcTestHost(width: 680f, height: 360f))
        {
            var horiz = new BarChart
            {
                Title = "Latency",
                Unit = "ms",
                Orientation = BarChartOrientation.Horizontal,
                ShowValueLabels = true,
                ShowAverage = true,
                DashedGrid = true,
                AnimateOnMount = false,
                Width = 520f,
                Height = 230f,
                Data = BarChartDemo.BuildLatencyData(),
            };
            host.Mount(horiz);

            Assert.Equal("horizontal", host.FindBySlot("arc-bar-chart")?.GetAttribute("data-orientation"));
            var surface = host.FindBySlot("arc-bar-chart-surface")!;
            var box = surface.GetBoundingClientRect();

            // Hover top row (index 0) and bottom row (index 5)
            host.MoveTo(new Point(box.X + box.Width * 0.5f, box.Y + 20f));
            host.AdvanceClock(180);
            Assert.Equal(0, horiz.ActiveIndex);

            host.MoveTo(new Point(box.X + box.Width * 0.5f, box.Y + box.Height - 34f));
            host.AdvanceClock(180);
            Assert.Equal(5, horiz.ActiveIndex);

            using var bmp = host.RenderBitmap();
            Assert.True(ArcTestHost.CountNonColorPixels(bmp, Color.White) > 3000);
            Assert.Empty(host.Diagnostics);
        }
    }

    [Fact]
    public void MotionLevels_Reduced_And_Off_AndUnmountStopsClock()
    {
        // Reduced motion: snaps bar heights immediately without running mount spring loop
        ArcThemeManager.Apply(ArcThemeState.Default with { MotionLevel = ArcMotionLevel.Reduced });
        try
        {
            using var host = new ArcTestHost(width: 560f, height: 320f, resetTheme: false);
            var chart = new BarChart
            {
                Width = 420f,
                Height = 180f,
                AnimateOnMount = true,
                Data = [new("A", 25), new("B", 75), new("C", 50)],
            };
            host.Mount(chart);
            Assert.False(chart.IsMotionRunning);
            Assert.Equal(25.0, chart.BarValueAt(0), 4);
            Assert.Equal(75.0, chart.BarValueAt(1), 4);
            Assert.Equal(50.0, chart.BarValueAt(2), 4);
        }
        finally
        {
            ArcThemeManager.Apply(ArcThemeState.Default);
        }

        // Off motion: instant hover tooltip without running clock
        ArcThemeManager.Apply(ArcThemeState.Default with { MotionLevel = ArcMotionLevel.Off });
        try
        {
            using var host = new ArcTestHost(width: 560f, height: 320f, resetTheme: false);
            var chart = new BarChart
            {
                Width = 420f,
                Height = 180f,
                AnimateOnMount = true,
                Data = [new("A", 25), new("B", 75), new("C", 50)],
            };
            host.Mount(chart);
            var surface = host.FindBySlot("arc-bar-chart-surface")!;
            var box = surface.GetBoundingClientRect();
            host.MoveTo(new Point(box.X + 40f, box.Y + 80f));
            Assert.Equal(0, chart.ActiveIndex);
            Assert.Equal(1.0, chart.TooltipOpacity, 3);
            Assert.False(chart.IsMotionRunning);
        }
        finally
        {
            ArcThemeManager.Apply(ArcThemeState.Default);
        }

        // Unmount mid-flight immediately stops animation clock
        ArcThemeManager.Apply(ArcThemeState.Default);
        using (var host = new ArcTestHost(width: 560f, height: 320f))
        {
            var chart = new BarChart
            {
                Width = 420f,
                Height = 180f,
                AnimateOnMount = true,
                Data = [new("A", 25), new("B", 75), new("C", 50)],
            };
            host.Mount(chart);
            Assert.True(chart.IsMotionRunning);

            // Replace root with empty Div -> unmounts BarChart
            host.Mount(new Div());
            Assert.False(chart.IsMotionRunning);
        }
    }

    [Fact]
    public void ThemeReactivity_LightAndDark_AndGalleryDemoRegistration_WorkEndToEnd()
    {
        // 1. Verify Gallery [ModuleInitializer] override registration
        var entry = GalleryCatalog.AllComponents.Single(e => e.Slug == "bar-chart");
        var spec = ComponentDemoRegistry.Get(entry);
        Assert.True(spec.Examples.Count >= 4);
        Assert.Equal("Active minutes & range zoom", spec.Examples[0].Title);
        Assert.NotNull(spec.Examples[0].Playground);
        Assert.True(spec.ApiProps.Count >= 14);

        // 2. Mount ActiveMinutesDemo and switch 7 -> 14 -> 30 days
        using (var host = new ArcTestHost(width: 720f, height: 420f))
        {
            host.Mount(new BarChartDemo.ActiveMinutesDemo());
            for (int i = 0; i < 60; i++) host.AdvanceClock(16);

            var btn14 = host.FindAll(e => e.Tag == "button" && e.TextContent == "14 days").First();
            host.Click(btn14);
            for (int i = 0; i < 60; i++) host.AdvanceClock(16);

            var btn30 = host.FindAll(e => e.Tag == "button" && e.TextContent == "30 days").First();
            host.Click(btn30);
            for (int i = 0; i < 60; i++) host.AdvanceClock(16);

            using var lightBmp = host.RenderBitmap(ArcThemeManager.Tokens.Background);
            int lightNonBg = ArcTestHost.CountNonColorPixels(lightBmp, ArcThemeManager.Tokens.Background);
            Assert.True(lightNonBg > 4000);

            // Switch to Dark theme dynamically and verify re-render cleanly
            ArcThemeManager.Apply(ArcThemeState.Default with { Appearance = ArcAppearance.Dark });
            try
            {
                host.Frame();
                using var darkBmp = host.RenderBitmap(ArcThemeManager.Tokens.Background);
                int darkNonBg = ArcTestHost.CountNonColorPixels(darkBmp, ArcThemeManager.Tokens.Background);
                Assert.True(darkNonBg > 4000);
            }
            finally
            {
                ArcThemeManager.Apply(ArcThemeState.Default);
            }
            Assert.Empty(host.Diagnostics);
        }

        // 3. Mount MultiSeriesDemo and toggle Grouped <-> Stacked
        using (var host = new ArcTestHost(width: 720f, height: 420f))
        {
            host.Mount(new BarChartDemo.MultiSeriesDemo());
            for (int i = 0; i < 40; i++) host.AdvanceClock(16);

            var stackedBtn = host.FindAll(e => e.Tag == "button" && e.TextContent == "Stacked").First();
            host.Click(stackedBtn);
            Assert.Equal("stacked", host.FindBySlot("arc-bar-chart")?.GetAttribute("data-mode"));
            for (int i = 0; i < 40; i++) host.AdvanceClock(16);

            using var bmp = host.RenderBitmap();
            Assert.True(ArcTestHost.CountNonColorPixels(bmp, Color.White) > 4000);
            Assert.Empty(host.Diagnostics);
        }
    }
}
