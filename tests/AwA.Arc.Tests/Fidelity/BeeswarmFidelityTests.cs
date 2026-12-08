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
/// 1:1 fidelity verification suite for <see cref="Beeswarm"/> covering TKCode.Arc's deterministic
/// circle-packing layout, responsive radius shrinking, linear &amp; log nice ticks, grouped multi-row bands
/// with GroupOrder &amp; median markers, area size encoding, hover halo + floating multi-metric tooltip,
/// drag range brushing (create/resize/pan/clear), keyboard navigation &amp; Shift+Arrow brushing,
/// legend hover isolation &amp; toggle filtering, interruptible spring transitions, Gallery registration,
/// and 2x Retina real-font visual PNG snapshots (default, interactive, dark theme).
/// </summary>
[Collection("ArcTheme")]
public sealed class BeeswarmFidelityTests
{
    private const string ShotDir = "/Users/token/.gemini/antigravity-cli/brain/6839cff4-3554-4b62-9bb5-3c4e5700bf78/scratch/shots";

    static BeeswarmFidelityTests()
    {
        new ArcGalleryApp().Initialize();
    }

    [Fact]
    public void BeeswarmLayout_ZeroOverlapExactPacking_LinearLogGroupedAndSizeEncoded()
    {
        // 1. Dense identical-value cluster: responsive radius shrinking prevents band clipping AND guarantees zero overlap
        var denseItems = new List<BeeswarmItem>();
        for (int i = 0; i < 36; i++)
        {
            denseItems.Add(new BeeswarmItem($"d-{i:00}", $"Dot {i}", i % 3 == 0 ? "a" : "b", 100.0));
        }

        var denseOpts = new BeeswarmLayoutOptions(
            Width: 520,
            PlotTop: 32,
            PlotHeight: 140,
            MaxDotRadius: 5,
            MinDotRadius: 1.4,
            DotGap: 1.5,
            RowGap: 12,
            RowLabelWidth: 0,
            CompactRowHeaders: false,
            MetricKey: null,
            Scale: BeeswarmScale.Linear,
            GroupBy: null,
            GroupOrder: null);

        var densePlacement = BeeswarmLayout.Arrange(denseItems, null, null, in denseOpts);
        Assert.Equal(36, densePlacement.Dots.Length);
        Assert.True(densePlacement.BaseRadius < 5f, "Dense cluster should shrink base radius responsively to fit band.");
        AssertZeroOverlap(densePlacement);

        // 2. Official 60 customer accounts on Log MRR grouped by region with GroupOrder
        var groupedOpts = new BeeswarmLayoutOptions(
            Width: 680,
            PlotTop: 32,
            PlotHeight: 300,
            MaxDotRadius: 5,
            MinDotRadius: 1.4,
            DotGap: 1.5,
            RowGap: 12,
            RowLabelWidth: 108,
            CompactRowHeaders: false,
            MetricKey: "mrr",
            Scale: BeeswarmScale.Log,
            GroupBy: "region",
            GroupOrder: BeeswarmDemo.AccountGroupOrder);

        var grouped = BeeswarmLayout.Arrange(BeeswarmDemo.Accounts, BeeswarmDemo.AccountCategories, null, in groupedOpts);
        Assert.Equal(60, grouped.Dots.Length);
        Assert.True(grouped.IsGrouped);
        Assert.Equal(3, grouped.Rows.Length);
        Assert.Equal("North America", grouped.Rows[0].Label);
        Assert.Equal("Europe", grouped.Rows[1].Label);
        Assert.Equal("APAC", grouped.Rows[2].Label);
        Assert.True(grouped.Ticks.Length >= 3, $"Expected >= 3 log ticks, got {grouped.Ticks.Length}");
        AssertZeroOverlap(grouped);

        // Verify exact ascending value order and monotonic log X mapping
        for (int i = 1; i < grouped.Dots.Length; i++)
        {
            Assert.True(grouped.Dots[i].Value >= grouped.Dots[i - 1].Value);
            Assert.True(grouped.Dots[i].X >= grouped.Dots[i - 1].X - 1e-4f);
        }

        // 3. Variable area size encoding: larger Size -> larger radius, still zero overlap
        var sizedItems = new[]
        {
            new BeeswarmItem("s1", "Small", "a", 50, size: 10),
            new BeeswarmItem("s2", "Medium", "a", 50, size: 50),
            new BeeswarmItem("s3", "Large", "a", 50, size: 100),
            new BeeswarmItem("s4", "Neighbor", "b", 51, size: 80),
        };
        var sized = BeeswarmLayout.Arrange(sizedItems, null, null, 500f, 220f, scale: BeeswarmScale.Linear);
        Assert.True(sized.HasSizeEncoding);
        var rSmall = sized.Dots.Single(d => d.Item.Id == "s1").Radius;
        var rLarge = sized.Dots.Single(d => d.Item.Id == "s3").Radius;
        Assert.True(rLarge > rSmall * 1.5f, $"Expected area-encoded radius scaling, got small={rSmall:F2}, large={rLarge:F2}");
        AssertZeroOverlap(sized);

        // 4. Responsive CompactRowHeaders below 420px
        var narrowOpts = groupedOpts with { Width = 360, RowLabelWidth = 0, CompactRowHeaders = true };
        var narrow = BeeswarmLayout.Arrange(BeeswarmDemo.Accounts, BeeswarmDemo.AccountCategories, null, in narrowOpts);
        Assert.True(narrow.CompactRowHeaders);
        Assert.Equal(0f, narrow.RowLabelWidth);
        AssertZeroOverlap(narrow);
    }

    [Fact]
    public void Beeswarm_HoverHaloTooltip_DragBrushing_ResizeMoveAndClear_WorksEndToEnd()
    {
        using var host = new ArcTestHost(width: 720f, height: 420f);
        BeeswarmItemEventArgs? lastActive = null;
        BeeswarmItemEventArgs? lastInvoked = null;
        BeeswarmRange? lastBrush = null;
        int lastBrushCount = 0;

        var chart = new Beeswarm
        {
            Label = "Customer accounts distribution",
            PlotHeight = 280,
            Categories = BeeswarmDemo.AccountCategories,
            Metrics = BeeswarmDemo.AccountMetrics,
            MetricKey = "mrr",
            Items = BeeswarmDemo.Accounts,
            OnActiveItemChanged = e => lastActive = e,
            OnItemInvokedDetail = e => lastInvoked = e,
            OnBrushChanged = (range, items) =>
            {
                lastBrush = range;
                lastBrushCount = items.Count;
            },
        };
        host.Mount(chart);

        var surface = host.FindBySlot("arc-beeswarm-surface");
        Assert.NotNull(surface);
        var box = surface.GetBoundingClientRect();
        var placement = chart.CurrentPlacement;
        Assert.NotNull(placement);
        Assert.Equal(60, placement.Dots.Length);

        // 1. Hover a dot near the middle -> activates dot & triggers OnActiveItemChanged without rebuilding DOM
        var midDot = placement.Dots[30];
        var dotPt = new Point(box.X + midDot.X, box.Y + midDot.Y);
        host.MoveTo(dotPt);
        for (int i = 0; i < 10; i++) host.AdvanceClock(16);
        Assert.Equal(30, chart.ActiveIndex);
        Assert.NotNull(lastActive?.Item);
        Assert.Equal(midDot.Item.Id, lastActive.Item.Id);

        // 2. Click the dot -> invokes OnItemInvokedDetail
        host.PointerDown(dotPt);
        host.PointerUp(dotPt);
        Assert.NotNull(lastInvoked?.Item);
        Assert.Equal(midDot.Item.Id, lastInvoked.Item.Id);

        // 3. Drag horizontally across the plot to create a brush range
        float startX = box.X + placement.PlotLeft + (placement.PlotRight - placement.PlotLeft) * 0.25f;
        float endX = box.X + placement.PlotLeft + (placement.PlotRight - placement.PlotLeft) * 0.70f;
        float midY = box.Y + (placement.PlotTop + placement.PlotBottom) * 0.5f;

        host.PointerDown(new Point(startX, midY));
        host.PointerMove(new Point(endX, midY));
        host.PointerUp(new Point(endX, midY));

        Assert.NotNull(lastBrush);
        Assert.True(lastBrushCount > 0 && lastBrushCount < 60, $"Expected partial cohort brushed, got {lastBrushCount}");
        Assert.Equal(lastBrushCount, chart.BrushedItems.Count);
        Assert.Contains("selected", chart.Summary, StringComparison.Ordinal);

        // 4. Resize the end handle to expand the brush rightward
        float newEndX = box.X + placement.PlotLeft + (placement.PlotRight - placement.PlotLeft) * 0.88f;
        int beforeExpandCount = lastBrushCount;
        host.PointerDown(new Point(endX, midY));
        host.PointerMove(new Point(newEndX, midY));
        host.PointerUp(new Point(newEndX, midY));
        Assert.True(lastBrushCount >= beforeExpandCount, "Resizing end handle rightward should expand or preserve selection.");

        // 5. Clear brush programmatically & verify summary returns to rest state
        chart.ClearBrush();
        Assert.Null(chart.ActiveBrush);
        Assert.Empty(chart.BrushedItems);
        Assert.Contains("Median", chart.Summary, StringComparison.Ordinal);
    }

    [Fact]
    public void Beeswarm_KeyboardNavigation_ShiftBrush_AndLegendIsolationToggle()
    {
        using var host = new ArcTestHost(width: 720f, height: 420f);
        BeeswarmItemEventArgs? invoked = null;
        IReadOnlyList<string>? hiddenSnapshot = null;

        var chart = new Beeswarm
        {
            Label = "Regional accounts",
            PlotHeight = 280,
            Categories = BeeswarmDemo.AccountCategories,
            Metrics = BeeswarmDemo.AccountMetrics,
            MetricKey = "mrr",
            GroupBy = "region",
            GroupOrder = BeeswarmDemo.AccountGroupOrder,
            Items = BeeswarmDemo.Accounts,
            OnItemInvokedDetail = e => invoked = e,
            OnHiddenCategoriesChanged = h => hiddenSnapshot = h,
        };
        host.Mount(chart);

        var plot = host.FindBySlot("arc-beeswarm-plot");
        Assert.NotNull(plot);

        // Focus + ArrowRight moves in ascending value order (OnPlotFocus starts at 0, ArrowRight advances to 1)
        host.KeyDown(plot, PhysicalKey.ArrowRight, "ArrowRight");
        Assert.Equal(1, chart.ActiveIndex);
        host.KeyDown(plot, PhysicalKey.ArrowRight, "ArrowRight");
        Assert.Equal(2, chart.ActiveIndex);

        // Shift+ArrowRight creates & extends brush from index 2 -> 4
        host.KeyDown(plot, PhysicalKey.ArrowRight, "ArrowRight", KeyModifiers.Shift);
        host.KeyDown(plot, PhysicalKey.ArrowRight, "ArrowRight", KeyModifiers.Shift);
        Assert.Equal(4, chart.ActiveIndex);
        Assert.NotNull(chart.ActiveBrush);
        Assert.True(chart.BrushedItems.Count >= 3);

        // Enter invokes the focused dot
        host.KeyDown(plot, PhysicalKey.Enter, "Enter");
        Assert.NotNull(invoked?.Item);

        // Escape clears both active selection and brush
        host.KeyDown(plot, PhysicalKey.Escape, "Escape");
        Assert.Equal(-1, chart.ActiveIndex);
        Assert.Null(chart.ActiveBrush);

        // Legend hover isolates category; click toggles hidden & triggers spring reflow
        var legendItems = host.FindAllBySlot("arc-beeswarm-legend-item");
        Assert.Equal(4, legendItems.Count);
        Assert.Equal("Enterprise", legendItems[0].TextContent);

        chart.IsolateCategory("enterprise", true);
        Assert.Equal("enterprise", chart.IsolatedCategory);
        chart.IsolateCategory("enterprise", false);
        Assert.Null(chart.IsolatedCategory);

        host.Click(legendItems[0]);
        Assert.NotNull(hiddenSnapshot);
        Assert.Contains("enterprise", hiddenSnapshot);
        Assert.Equal("false", legendItems[0].GetAttribute("aria-pressed"));
        Assert.True(chart.IsSpringAnimating, "Toggling category should animate ghost shrink & dot reflow on springs.");

        // Advance clock until springs settle
        for (int i = 0; i < 80; i++) host.AdvanceClock(16);
        Assert.False(chart.IsSpringAnimating);
        Assert.Equal(48, chart.CurrentPlacement!.Dots.Length);
    }

    [Fact]
    public void Beeswarm_GalleryDemoRegistration_MatchesOfficialPreview()
    {
        var entry = GalleryCatalog.AllComponents.Single(e => e.Slug == "beeswarm");
        var spec = ComponentDemoRegistry.Get(entry);
        Assert.True(spec.Examples.Count >= 3);
        Assert.Equal("Customer accounts distribution", spec.Examples[0].Title);
        Assert.NotNull(spec.Examples[0].Playground);
        Assert.True(spec.ApiProps.Count >= 15);
    }

    [Fact]
    public void VisualSnapshots_RenderDefault_Interactive_AndDarkTheme()
    {
        Directory.CreateDirectory(ShotDir);

        // 1. Default light theme: Official AccountsPreviewDemo (MRR log) + GroupedTargetDemo
        ArcThemeManager.Apply(ArcThemeState.Default);
        RenderWithRealFonts(
            width: 820f,
            height: 1030f,
            clear: ArcThemeManager.Tokens.Background,
            node: new Div
            {
                Class = "flex w-full flex-col items-center gap-6 bg-background p-6",
                Children =
                [
                    new BeeswarmDemo.AccountsPreviewDemo(),
                    new BeeswarmDemo.GroupedTargetDemo(),
                ],
            },
            outPath: Path.Combine(ShotDir, "Beeswarm_default.png"));

        // 2. Interactive state: Brushed range with dimmed out-of-brush dots + handles + badge + Clear pill,
        //    and second grouped chart with hovered dot halo + rich floating multi-metric tooltip
        ArcThemeManager.Apply(ArcThemeState.Default);
        RenderInteractiveSnapshot(Path.Combine(ShotDir, "Beeswarm_interactive.png"));

        // 3. Dark theme state: Official AccountsPreviewDemo + SizeEncodedLatencyDemo in Dark appearance
        ArcThemeManager.Apply(ArcThemeState.Default with { Appearance = ArcAppearance.Dark });
        try
        {
            RenderWithRealFonts(
                width: 820f,
                height: 950f,
                clear: ArcThemeManager.Tokens.Background,
                node: new Div
                {
                    Class = "flex w-full flex-col items-center gap-6 bg-background p-6",
                    Children =
                    [
                        new BeeswarmDemo.AccountsPreviewDemo(),
                        new BeeswarmDemo.SizeEncodedLatencyDemo(),
                    ],
                },
                outPath: Path.Combine(ShotDir, "Beeswarm_dark.png"));
        }
        finally
        {
            ArcThemeManager.Apply(ArcThemeState.Default);
        }

        Assert.True(new FileInfo(Path.Combine(ShotDir, "Beeswarm_default.png")).Length > 5_000);
        Assert.True(new FileInfo(Path.Combine(ShotDir, "Beeswarm_interactive.png")).Length > 5_000);
        Assert.True(new FileInfo(Path.Combine(ShotDir, "Beeswarm_dark.png")).Length > 5_000);
    }

    private static void RenderInteractiveSnapshot(string outPath)
    {
        var fonts = new FontCollection();
        fonts.UseArcFonts();
        fonts.SetGenericFamily("sans-serif", "Geist");
        var textEngine = new DefaultTextEngine(fonts);

        var pipeline = new RenderPipeline(textEngine) { IncludeAppStyleSheets = true };
        pipeline.SetViewport(new Size(820f, 880f), 2f);
        var clock = new ManualUIClock();
        using var backend = new SoftwareRenderBackend();
        var root = new UIRoot { Pipeline = pipeline, Clock = clock };
        ArcTheme.Attach(root);

        var brushedChart = new Beeswarm
        {
            Label = "Customer accounts (active range brush)",
            PlotHeight = 260,
            Categories = BeeswarmDemo.AccountCategories,
            Metrics = BeeswarmDemo.AccountMetrics,
            MetricKey = "mrr",
            Items = BeeswarmDemo.Accounts,
        };

        var hoveredChart = new Beeswarm
        {
            Label = "Regional accounts (hovered dot + floating multi-metric tooltip)",
            PlotHeight = 290,
            Categories = BeeswarmDemo.AccountCategories,
            Metrics = BeeswarmDemo.AccountMetrics,
            MetricKey = "mrr",
            GroupBy = "region",
            GroupOrder = BeeswarmDemo.AccountGroupOrder,
            Items = BeeswarmDemo.Accounts,
        };

        root.Mount(new Div
        {
            Class = "flex w-full flex-col items-center gap-6 bg-background p-6",
            Children =
            [
                new Div
                {
                    Class = "flex w-full max-w-[760px] flex-col gap-2 rounded-panel border border-border bg-surface p-5",
                    Children = [brushedChart],
                },
                new Div
                {
                    Class = "flex w-full max-w-[760px] flex-col gap-2 rounded-panel border border-border bg-surface p-5",
                    Children = [hoveredChart],
                },
            ],
        });
        RunFrames(root);

        var surfaces = FindAll(root.RootElement, e => e.GetAttribute("data-slot") == "arc-beeswarm-surface");
        Assert.Equal(2, surfaces.Count);

        // 1. Brush a mid-high MRR band ($3,200 – $15,000) on the first chart via pointer drag
        var box0 = surfaces[0].GetBoundingClientRect();
        var pl0 = brushedChart.CurrentPlacement!;
        float dragStartX = box0.X + pl0.ValueToX(3_200);
        float dragEndX = box0.X + pl0.ValueToX(15_000);
        float dragY = box0.Y + (pl0.PlotTop + pl0.PlotBottom) * 0.5f;

        TimeSpan t = TimeSpan.FromMilliseconds(16);
        root.Input.DispatchPointer(new RawPointerEvent(RawPointerEventType.Down, PointerType.Mouse, 1, new Point(dragStartX, dragY), PointerButtons.Left, PointerButtons.Left, KeyModifiers.None, t));
        root.Input.DispatchPointer(new RawPointerEvent(RawPointerEventType.Move, PointerType.Mouse, 1, new Point(dragEndX, dragY), PointerButtons.None, PointerButtons.Left, KeyModifiers.None, t += TimeSpan.FromMilliseconds(16)));
        root.Input.DispatchPointer(new RawPointerEvent(RawPointerEventType.Up, PointerType.Mouse, 1, new Point(dragEndX, dragY), PointerButtons.Left, PointerButtons.None, KeyModifiers.None, t += TimeSpan.FromMilliseconds(16)));
        RunFrames(root);

        // 2. Hover an Enterprise/Growth dot in Europe row on the second chart to display halo + floating tooltip
        var box1 = surfaces[1].GetBoundingClientRect();
        var pl1 = hoveredChart.CurrentPlacement!;
        var targetDot = pl1.Dots.First(d => d.RowIndex == 1 && d.Value >= 6_000 && d.Value <= 24_000);
        var hoverPt = new Point(box1.X + targetDot.X, box1.Y + targetDot.Y);
        root.Input.DispatchPointer(new RawPointerEvent(RawPointerEventType.Move, PointerType.Mouse, 1, hoverPt, PointerButtons.None, PointerButtons.None, KeyModifiers.None, t += TimeSpan.FromMilliseconds(16)));

        for (int i = 0; i < 20; i++)
        {
            clock.Advance(TimeSpan.FromMilliseconds(16));
            RunFrames(root);
        }

        Assert.NotNull(brushedChart.ActiveBrush);
        Assert.True(hoveredChart.ActiveIndex >= 0, "Expected hovered dot active for tooltip snapshot.");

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

        var px = PixelSize.FromSize(pipeline.Viewport, pipeline.Scale);
        using var target = (BitmapRenderTarget)backend.CreateOffscreenTarget(px, pipeline.Scale);
        target.Render(pipeline.Frame, new RenderOptions(clear));
        File.WriteAllBytes(outPath, PngCodec.Encode(target.Bitmap));
        root.Unmount();
    }

    private static void AssertZeroOverlap(BeeswarmPlacement placement)
    {
        for (int r = 0; r < placement.Rows.Length; r++)
        {
            var indices = placement.Rows[r].DotIndices;
            for (int a = 0; a < indices.Length; a++)
            {
                var da = placement.Dots[indices[a]];
                for (int b = a + 1; b < indices.Length; b++)
                {
                    var db = placement.Dots[indices[b]];
                    float dx = da.X - db.X;
                    float dy = da.Y - db.Y;
                    float dist = MathF.Sqrt(dx * dx + dy * dy);
                    float minRequired = da.Radius + db.Radius + placement.EffectiveGap - 0.05f;
                    Assert.True(
                        dist >= minRequired,
                        $"Overlap detected in row {r} between {da.StableKey} and {db.StableKey}: dist={dist:F3} < min={minRequired:F3}");
                }
            }
        }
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
