using System;
using System.IO;
using System.Linq;
using AwA.Arc;
using AwA.Arc.Blocks;
using AwA.Arc.Motion;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Platform;
using AwAUI.UI;
using Xunit;

namespace AwA.Arc.BlocksAndMobile.Tests;

[Collection("BlocksAndMobile")]
public sealed class MetricsDashboardFidelityTests
{
    [Fact]
    public void OfficialDataset_MatchesReferenceHaldenAnalytics()
    {
        Assert.Equal(3, MetricsDashboard.DefaultSites.Count);
        Assert.Equal("halden.io", MetricsDashboard.DefaultSites[0].Name);
        Assert.Equal("docs.halden.io", MetricsDashboard.DefaultSites[1].Name);
        Assert.Equal("status.halden.io", MetricsDashboard.DefaultSites[2].Name);

        Assert.Equal(5, MetricsDashboard.AllMetrics.Count);
        Assert.Equal("visitors", MetricsDashboard.AllMetrics[0].Key);
        Assert.Equal("pageviews", MetricsDashboard.AllMetrics[1].Key);
        Assert.Equal("signups", MetricsDashboard.AllMetrics[2].Key);
        Assert.Equal("bounce", MetricsDashboard.AllMetrics[3].Key);
        Assert.True(MetricsDashboard.AllMetrics[3].LowerIsBetter);
        Assert.Equal("duration", MetricsDashboard.AllMetrics[4].Key);

        Assert.Equal(5, MetricsDashboard.AllRangePresets.Count);
        Assert.Equal(6, MetricsDashboard.AllGoals.Count);
        Assert.Equal(4, MetricsDashboard.DefaultSavedViews.Count);
        Assert.Equal("Launch week", MetricsDashboard.DefaultSavedViews[0].Label);
        Assert.Equal("DACH visitors", MetricsDashboard.DefaultSavedViews[3].Label);

        Assert.Equal(new DateTime(2026, 11, 11, 0, 0, 0, DateTimeKind.Utc), MetricsDashboard.DateAtIndex(199));
        Assert.Equal("Oct 13 to Nov 11", MetricsDashboard.FormatRange(new MetricsDateSpan(170, 199)));
        Assert.Equal("2m 28s", MetricsDashboard.FormatDuration(148));
        Assert.Equal("45s", MetricsDashboard.FormatDuration(45));
    }

    [Fact]
    public void ChartScrubbing_BrushZoom_KpiTabs_Compare_And_BreakdownCards_RunAt60Hz_WithZeroRootRebuilds_And_ZeroIdleTimers()
    {
        using var host = new BlocksAndMobileHost(width: 1280f, height: 820f);
        MetricsDashboard? dash = null;

        host.Mount(new MetricsDashboard
        {
            MotionLevel = ArcMotionLevel.Full,
            OnReady = d => dash = d,
        });

        Assert.NotNull(dash);
        Assert.Equal("web", dash!.ActiveSiteId);
        Assert.Equal("overview", dash.ActivePage);
        Assert.Equal("30d", dash.ActiveRange);
        Assert.Equal("visitors", dash.ActiveMetricKey);
        Assert.False(dash.ComparePrevious);
        Assert.Equal(30, dash.SeriesPointCount);
        Assert.False(dash.IsAnimationLoopActive);

        // Verify official sources & pages are computed
        var sources = dash.GetBreakdownRows("source");
        Assert.Contains(sources, r => r.Label == "Direct");
        Assert.Contains(sources, r => r.Label == "Google");
        Assert.Contains(sources, r => r.Label == "Hacker News");
        Assert.Contains(sources, r => r.Label == "GitHub");
        Assert.Contains(sources, r => r.Label == "LinkedIn");
        Assert.Contains(sources, r => r.Label == "Substack");
        Assert.Contains(sources, r => r.Label == "YouTube");
        Assert.Contains(sources, r => r.Label == "Bluesky");

        // Verify root slot and single retained DrawingSurface
        Assert.NotNull(host.FindBySlot("arc-screen-metrics-dashboard"));
        var surfaces = host.FindAll(static e => e is DrawingSurfaceElement);
        Assert.Single(surfaces);
        var surfEl = surfaces[0];

        int buildsBaseline = dash.BuildCount;

        // 1. Idle check: ZERO animation ticks when at rest (including realtime widget!)
        int idleTicks = dash.FrameTickCount;
        for (int i = 0; i < 12; i++)
        {
            host.Clock.Advance(TimeSpan.FromMilliseconds(16));
            host.Frame();
        }
        Assert.Equal(idleTicks, dash.FrameTickCount);
        Assert.False(dash.IsAnimationLoopActive);

        // 2. Click "Page views" KPI tab directly on DrawingSurface -> 60Hz curve morph, 0 root rebuilds
        Assert.True(dash.TryGetKpiTabRect("pageviews", out var pvTab));
        var surfRect = GetBounds(surfEl);
        int paintsBefore = dash.PaintCount;
        host.ClickPoint(CenterOf(surfRect, pvTab));

        Assert.Equal("pageviews", dash.ActiveMetricKey);
        Assert.Equal(buildsBaseline, dash.BuildCount);
        Assert.True(dash.IsAnimationLoopActive);

        AdvanceFrames(host, 95);
        Assert.Equal(buildsBaseline, dash.BuildCount);
        Assert.True(dash.PaintCount > paintsBefore);
        Assert.False(dash.IsAnimationLoopActive); // Zero idle timers after settle!

        // Switch back to Visitors via KPI tab click
        Assert.True(dash.TryGetKpiTabRect("visitors", out var visTab));
        host.ClickPoint(CenterOf(surfRect, visTab));
        Assert.Equal("visitors", dash.ActiveMetricKey);
        AdvanceFrames(host, 95);
        Assert.Equal(buildsBaseline, dash.BuildCount);
        Assert.False(dash.IsAnimationLoopActive);

        // 3. Toggle Compare directly on DrawingSurface
        Assert.True(dash.TryGetCompareToggleRect(out var cmpRect));
        surfRect = GetBounds(surfEl);
        host.ClickPoint(CenterOf(surfRect, cmpRect));
        Assert.True(dash.ComparePrevious);
        Assert.Equal(buildsBaseline, dash.BuildCount);
        AdvanceFrames(host, 65);
        Assert.False(dash.IsAnimationLoopActive);

        // 4. Hover scrubbing directly across plot area on DrawingSurface
        Assert.True(dash.TryGetPlotRect(out var plotRect));
        surfRect = GetBounds(surfEl);
        var hoverPt = new Point(surfRect.X + plotRect.X + plotRect.Width * 0.72f, surfRect.Y + plotRect.Y + plotRect.Height * 0.45f);
        MovePointer(host, hoverPt);
        Assert.NotNull(dash.HoveredPointIndex);
        Assert.InRange(dash.HoveredPointIndex!.Value, 15, 28);
        Assert.Equal(buildsBaseline, dash.BuildCount);

        // 5. Drag-to-zoom brush selection directly on DrawingSurface -> custom range + Reset zoom
        var dragFrom = new Point(surfRect.X + plotRect.X + plotRect.Width * 0.25f, surfRect.Y + plotRect.Y + plotRect.Height * 0.5f);
        var dragTo = new Point(surfRect.X + plotRect.X + plotRect.Width * 0.65f, surfRect.Y + plotRect.Y + plotRect.Height * 0.5f);
        DragPoints(host, dragFrom, dragTo);

        Assert.True(dash.IsZoomed);
        Assert.Equal("custom", dash.ActiveRange);
        Assert.InRange(dash.SeriesPointCount, 8, 18);
        Assert.Equal(buildsBaseline, dash.BuildCount);
        AdvanceFrames(host, 95);
        Assert.False(dash.IsAnimationLoopActive);

        // Click Reset zoom pill directly on DrawingSurface
        Assert.True(dash.TryGetResetZoomRect(out var resetRect));
        surfRect = GetBounds(surfEl);
        host.ClickPoint(CenterOf(surfRect, resetRect));
        Assert.False(dash.IsZoomed);
        Assert.Equal("30d", dash.ActiveRange);
        Assert.Equal(30, dash.SeriesPointCount);
        Assert.Equal(buildsBaseline, dash.BuildCount);
        AdvanceFrames(host, 95);
        Assert.False(dash.IsAnimationLoopActive);

        // 6. Switch breakdown card sub-tab (Pages -> Entry pages) directly on DrawingSurface, verify View All rect, and open Pages drilldown table
        Assert.True(dash.TryGetCardTabRect("pages", "entry", out var entryTab));
        surfRect = GetBounds(surfEl);
        host.ClickPoint(CenterOf(surfRect, entryTab));
        Assert.Equal(buildsBaseline, dash.BuildCount);
        AdvanceFrames(host, 85);
        Assert.False(dash.IsAnimationLoopActive);

        Assert.True(dash.TryGetViewAllRect("pages", out var viewAllPages));
        Assert.True(viewAllPages.Width > 80f && viewAllPages.Height >= 24f);

        var pagesNavBtn = host.FindAll(e => string.Equals(e.GetAttribute("data-nav"), "pages", StringComparison.Ordinal)).FirstOrDefault();
        Assert.NotNull(pagesNavBtn);
        host.Click(pagesNavBtn!);
        Assert.Equal("pages", dash.ActivePage);
        Assert.Equal(buildsBaseline, dash.BuildCount);
        AdvanceFrames(host, 85);
        Assert.False(dash.IsAnimationLoopActive);

        // Click Bounce rate column header on drilldown table -> sorts table with 0 root rebuilds
        Assert.True(dash.TryGetSortHeaderRect("bounce", out var bounceHdr));
        surfRect = GetBounds(surfEl);
        host.ClickPoint(CenterOf(surfRect, bounceHdr));
        Assert.Equal("bounce", dash.TableSortKey);
        Assert.False(dash.TableSortAscending);
        host.ClickPoint(CenterOf(surfRect, bounceHdr));
        Assert.True(dash.TableSortAscending);
        Assert.Equal(buildsBaseline, dash.BuildCount);

        using var bmp = host.RenderBitmap(Color.White);
        Assert.True(BlocksAndMobileHost.CountNonColorPixels(bmp, Color.White) > 10000);
    }

    [Fact]
    public void SidebarSites_SavedViews_RangeMenu_Filters_DetailDrawer_And_Export_WorkWithZeroRootRebuilds()
    {
        using var host = new BlocksAndMobileHost(width: 1280f, height: 820f);
        MetricsDashboard? dash = null;
        host.Mount(new MetricsDashboard
        {
            MotionLevel = ArcMotionLevel.Reduced,
            OnReady = d => dash = d,
        });

        Assert.NotNull(dash);
        int buildsBaseline = dash!.BuildCount;
        double baseVisitors30d = dash.GetSummary("visitors").Value;

        // 1. Open date range dropdown -> pick Last 7 days
        var rangeTrigger = host.FindBySlot("arc-metrics-range-trigger");
        Assert.NotNull(rangeTrigger);
        host.Click(rangeTrigger!);
        Assert.NotNull(host.FindBySlot("arc-metrics-range-menu"));

        var opt7d = host.FindAll(e => string.Equals(e.GetAttribute("data-range"), "7d", StringComparison.Ordinal)).FirstOrDefault();
        Assert.NotNull(opt7d);
        host.Click(opt7d!);
        Assert.Equal("7d", dash.ActiveRange);
        Assert.Equal(7, dash.SeriesPointCount);
        Assert.True(dash.GetSummary("visitors").Value < baseVisitors30d);
        Assert.Equal(buildsBaseline, dash.BuildCount);

        // Switch back to 30d
        dash.SelectRange("30d");
        host.Frame();
        Assert.Equal(30, dash.SeriesPointCount);

        // 2. Open Filter popover -> apply Page is /pricing
        var addFilterBtn = host.FindBySlot("arc-metrics-add-filter");
        Assert.NotNull(addFilterBtn);
        host.Click(addFilterBtn!);
        Assert.NotNull(host.FindBySlot("arc-metrics-filter-popover"));

        var pricingOpt = host.FindAll(e => string.Equals(e.GetAttribute("data-filter-option"), "page:/pricing", StringComparison.Ordinal)).FirstOrDefault();
        Assert.NotNull(pricingOpt);
        host.Click(pricingOpt!);
        Assert.Single(dash.Filters);
        Assert.Equal("/pricing", dash.Filters[0].Id);
        Assert.True(dash.GetSummary("visitors").Value < baseVisitors30d * 0.5);
        Assert.Single(host.FindAllBySlot("arc-metrics-filter-chip"));
        Assert.Equal(buildsBaseline, dash.BuildCount);

        // 3. Click Google row on DrawingSurface -> opens floating right Detail Drawer
        var surfEl = host.FindAll(static e => e is DrawingSurfaceElement).Single();
        Assert.True(dash.TryGetBreakdownRowRect("source:google", out var googleRow));
        var surfRect = GetBounds(surfEl);
        host.ClickPoint(CenterOf(surfRect, googleRow));

        Assert.NotNull(dash.SelectedDetail);
        Assert.Equal("google", dash.SelectedDetail!.Id);
        Assert.NotNull(host.FindBySlot("arc-metrics-detail-drawer"));
        Assert.Equal(buildsBaseline, dash.BuildCount);

        // Click "Add filter" inside Detail Drawer -> adds source:google chip alongside page:/pricing
        var detailFilterBtn = host.FindBySlot("arc-metrics-detail-filter");
        Assert.NotNull(detailFilterBtn);
        host.Click(detailFilterBtn!);
        Assert.Equal(2, dash.Filters.Count);
        Assert.Equal(2, host.FindAllBySlot("arc-metrics-filter-chip").Count);
        Assert.Equal(buildsBaseline, dash.BuildCount);

        // Clear all filters via toolbar Clear all button
        var clearAllBtn = host.FindBySlot("arc-metrics-clear-filters");
        Assert.NotNull(clearAllBtn);
        host.Click(clearAllBtn!);
        Assert.Empty(dash.Filters);
        Assert.Equal(buildsBaseline, dash.BuildCount);

        // Close detail drawer
        var closeDrawerBtn = host.FindBySlot("arc-metrics-detail-close");
        Assert.NotNull(closeDrawerBtn);
        host.Click(closeDrawerBtn!);
        Assert.Null(dash.SelectedDetail);
        Assert.Null(host.FindBySlot("arc-metrics-detail-drawer"));
        Assert.Equal(buildsBaseline, dash.BuildCount);

        // 4. Open Saved View "DACH visitors" from sidebar -> applies DE + CH filters
        var dachBtn = host.FindAll(e => string.Equals(e.GetAttribute("data-view"), "view-dach", StringComparison.Ordinal)).FirstOrDefault();
        Assert.NotNull(dachBtn);
        host.Click(dachBtn!);
        Assert.Equal("view-dach", dash.ActiveNavId);
        Assert.Equal(2, dash.Filters.Count);
        Assert.Contains(dash.Filters, f => f.Dim == "country" && f.Id == "DE");
        Assert.Contains(dash.Filters, f => f.Dim == "country" && f.Id == "CH");
        Assert.Equal(buildsBaseline, dash.BuildCount);

        // Save current view via sidebar "+" button
        int savedBefore = dash.SavedViews.Count;
        var saveViewBtn = host.FindBySlot("arc-metrics-save-view");
        Assert.NotNull(saveViewBtn);
        host.Click(saveViewBtn!);
        Assert.Equal(savedBefore + 1, dash.SavedViews.Count);
        Assert.Equal(buildsBaseline, dash.BuildCount);

        // 5. Switch site via sidebar site switcher -> docs.halden.io
        var siteTrigger = host.FindBySlot("arc-metrics-site-trigger");
        Assert.NotNull(siteTrigger);
        host.Click(siteTrigger!);
        Assert.NotNull(host.FindBySlot("arc-metrics-site-menu"));

        var docsOpt = host.FindAll(e => string.Equals(e.GetAttribute("data-site"), "docs", StringComparison.Ordinal)).FirstOrDefault();
        Assert.NotNull(docsOpt);
        host.Click(docsOpt!);
        Assert.Equal("docs", dash.ActiveSiteId);
        Assert.Contains(dash.GetBreakdownRows("page"), r => r.Id == "/quickstart");
        Assert.Equal(buildsBaseline, dash.BuildCount);

        // 6. Export CSV button
        var exportBtn = host.FindBySlot("arc-metrics-export-button");
        Assert.NotNull(exportBtn);
        host.Click(exportBtn!);
        Assert.Contains("date,visitors,pageviews,signups,bounce,duration", dash.LastExportedCsv);
        Assert.Equal(buildsBaseline, dash.BuildCount);

        // Reduced motion never starts an animation loop
        Assert.False(dash.IsAnimationLoopActive);
        Assert.Equal(0, dash.FrameTickCount);
    }

    [Fact]
    public void ResponsiveNarrow_DarkTheme_And_OptionalSnapshots_RenderCleanly()
    {
        // Narrow light layout (420x840)
        using (var host = new BlocksAndMobileHost(width: 420f, height: 840f))
        {
            MetricsDashboard? dash = null;
            host.Mount(new MetricsDashboard
            {
                MotionLevel = ArcMotionLevel.Reduced,
                OnReady = d => dash = d,
            });
            Assert.NotNull(dash);
            Assert.NotNull(host.FindBySlot("arc-screen-metrics-dashboard"));
            using var narrowBmp = host.RenderBitmap(Color.White);
            Assert.True(BlocksAndMobileHost.CountNonColorPixels(narrowBmp, Color.White) > 5000);
        }

        // Wide dark layout (1280x820)
        using (var host = new BlocksAndMobileHost(width: 1280f, height: 820f))
        {
            ArcThemeManager.Apply(ArcThemeState.Default with { Appearance = ArcAppearance.Dark });
            host.Mount(new MetricsDashboard { MotionLevel = ArcMotionLevel.Reduced });
            using var darkBmp = host.RenderBitmap(Color.Black);
            Assert.True(BlocksAndMobileHost.CountNonColorPixels(darkBmp, Color.Black) > 10000);
        }

        string? snapDir = Environment.GetEnvironmentVariable("AWA_SCREEN_SNAPSHOT_DIR");
        if (!string.IsNullOrWhiteSpace(snapDir))
        {
            Directory.CreateDirectory(snapDir);

            // 1. Wide Light (1280x820): Overview with Compare enabled & hover crosshair readout on Launch week
            using (var host = new BlocksAndMobileHost(width: 1280f, height: 820f))
            {
                MetricsDashboard? md = null;
                host.Mount(new Div
                {
                    Class = "p-4 bg-background",
                    Children = [new MetricsDashboard { MotionLevel = ArcMotionLevel.Reduced, OnReady = d => md = d }],
                });
                md!.SetCompare(true);
                host.Frame();
                var surfEl = host.FindAll(static e => e is DrawingSurfaceElement).Single();
                if (md.TryGetPlotRect(out var plotRect))
                {
                    var sr = GetBounds(surfEl);
                    MovePointer(host, new Point(sr.X + plotRect.X + plotRect.Width * 0.73f, sr.Y + plotRect.Y + plotRect.Height * 0.45f));
                }
                using var bmp = host.RenderBitmap(ArcThemeManager.Tokens.Background);
                File.WriteAllBytes(
                    Path.Combine(snapDir, "metrics_wide_light.png"),
                    AwAUI.Imaging.PngCodec.Encode(bmp));
            }

            // 2. Wide Dark (1280x820): Overview in dark theme with Compare enabled & Detail Drawer open on /pricing
            using (var host = new BlocksAndMobileHost(width: 1280f, height: 820f))
            {
                ArcThemeManager.Apply(ArcThemeState.Default with { Appearance = ArcAppearance.Dark });
                MetricsDashboard? md = null;
                host.Mount(new Div
                {
                    Class = "p-4 bg-background",
                    Children = [new MetricsDashboard { MotionLevel = ArcMotionLevel.Reduced, OnReady = d => md = d }],
                });
                md!.SetCompare(true);
                md.OpenRowDetail("page", "/pricing");
                host.Frame();
                using var bmp = host.RenderBitmap(ArcThemeManager.Tokens.Background);
                File.WriteAllBytes(
                    Path.Combine(snapDir, "metrics_wide_dark.png"),
                    AwAUI.Imaging.PngCodec.Encode(bmp));
            }

            // 3. Narrow Light (420x840): Compact responsive layout
            using (var host = new BlocksAndMobileHost(width: 420f, height: 840f))
            {
                host.Mount(new Div
                {
                    Class = "p-2 bg-background",
                    Children = [new MetricsDashboard { MotionLevel = ArcMotionLevel.Reduced }],
                });
                using var bmp = host.RenderBitmap(ArcThemeManager.Tokens.Background);
                File.WriteAllBytes(
                    Path.Combine(snapDir, "metrics_narrow_light.png"),
                    AwAUI.Imaging.PngCodec.Encode(bmp));
            }
        }
    }

    private static Rect GetBounds(Element el)
    {
        var r = el.BoundingRect;
        return r.IsFinite && r.Width > 0f ? r : el.GetBoundingClientRect();
    }

    private static Point CenterOf(Rect surfaceRect, Rect localRect)
        => new(surfaceRect.X + localRect.X + localRect.Width * 0.5f, surfaceRect.Y + localRect.Y + localRect.Height * 0.5f);

    private static void AdvanceFrames(BlocksAndMobileHost host, int count)
    {
        for (int i = 0; i < count; i++)
        {
            host.Clock.Advance(TimeSpan.FromMilliseconds(16));
            host.Frame();
        }
    }

    private static void MovePointer(BlocksAndMobileHost host, Point pt)
    {
        var t = host.Clock.Now + TimeSpan.FromMilliseconds(16);
        host.Root.Input.DispatchPointer(new RawPointerEvent(RawPointerEventType.Move, PointerType.Mouse, 1, pt, PointerButtons.None, PointerButtons.None, KeyModifiers.None, t));
        host.Frame();
    }

    private static void DragPoints(BlocksAndMobileHost host, Point from, Point to)
    {
        var t = host.Clock.Now + TimeSpan.FromMilliseconds(16);
        host.Root.Input.DispatchPointer(new RawPointerEvent(RawPointerEventType.Move, PointerType.Mouse, 1, from, PointerButtons.None, PointerButtons.None, KeyModifiers.None, t));
        t += TimeSpan.FromMilliseconds(16);
        host.Root.Input.DispatchPointer(new RawPointerEvent(RawPointerEventType.Down, PointerType.Mouse, 1, from, PointerButtons.Left, PointerButtons.Left, KeyModifiers.None, t));
        for (int step = 1; step <= 4; step++)
        {
            float frac = step / 4f;
            var mid = new Point(from.X + (to.X - from.X) * frac, from.Y + (to.Y - from.Y) * frac);
            t += TimeSpan.FromMilliseconds(16);
            host.Root.Input.DispatchPointer(new RawPointerEvent(RawPointerEventType.Move, PointerType.Mouse, 1, mid, PointerButtons.None, PointerButtons.Left, KeyModifiers.None, t));
        }
        t += TimeSpan.FromMilliseconds(16);
        host.Root.Input.DispatchPointer(new RawPointerEvent(RawPointerEventType.Up, PointerType.Mouse, 1, to, PointerButtons.Left, PointerButtons.None, KeyModifiers.None, t));
        host.Frame();
    }
}
