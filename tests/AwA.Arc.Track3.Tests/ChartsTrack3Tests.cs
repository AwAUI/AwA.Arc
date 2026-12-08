using System.Globalization;
using AwAUI;
using AwAUI.UI;

namespace AwA.Arc.Track3.Tests;

[Collection("Track3Theme")]
public sealed class ChartsTrack3Tests
{
    [Fact]
    public void ActivityHeatmapModel_BuildsWeeksLevelsAndPositionsAccurately()
    {
        var start = new DateOnly(2025, 1, 6); // Monday
        var days = new List<ActivityDay>
        {
            new(start, 0),
            new(start.AddDays(1), 2),
            new(start.AddDays(2), 5),
            new(start.AddDays(3), 8),
            new(start.AddDays(4), 12),
            new(start.AddDays(13), 4),
        };

        var model = ActivityHeatmapModel.Build(days, DayOfWeek.Monday, culture: CultureInfo.InvariantCulture);

        Assert.Equal(14, model.Length);
        Assert.Equal(2, model.Weeks);
        Assert.Equal(0, model.Lead);
        Assert.Equal(31, model.Total);
        Assert.Equal(0, model.Levels[0]);
        Assert.Equal(4, model.Levels[4]);
        Assert.Equal(4, model.IndexAt(0, 4));
        Assert.Equal((1, 6), model.PositionOf(13));
    }

    [Fact]
    public void ActivityHeatmap_HeadlessRenderAndDaySelection()
    {
        using var host = new Track3Host();
        ActivityHeatmapSelection? selected = null;
        var start = new DateOnly(2025, 1, 6);
        var days = Enumerable.Range(0, 70).Select(i => new ActivityDay(start.AddDays(i), (i % 7) * 2)).ToList();

        host.Mount(new ActivityHeatmap
        {
            Title = "Commits",
            Days = days,
            OnDateSelected = s => selected = s,
        });

        Assert.NotNull(host.FindBySlot("arc-activity-heatmap"));
        using var bmp = host.RenderBitmap();
        Assert.True(Track3Host.CountNonColorPixels(bmp, Color.White) > 500);

        // Toggle level filter button in legend
        var levelBtn = host.FindAll(e => e.GetAttribute("aria-label") == "Level 2").First();
        host.Click(levelBtn);
        Assert.Equal("true", levelBtn.GetAttribute("aria-pressed"));

        // Click first cell on PaintSurface
        var canvas = host.FindAll(e => e.Tag == "paint").First();
        var rect = canvas.BoundingRect;
        host.ClickPoint(new Point(rect.Left + 6f, rect.Top + 6f));
        Assert.NotNull(selected);
        Assert.Equal(start, selected!.Date);
    }

    [Fact]
    public void BrushWindowMath_ClampsAndResolvesTimeRange()
    {
        var (s, e) = BrushWindowMath.ClampWindow(0.8, 0.2, 0.05);
        Assert.Equal(0.2, s, 6);
        Assert.Equal(0.8, e, 6);

        var (s2, e2) = BrushWindowMath.ClampWindow(0.5, 0.51, 0.1);
        Assert.True(e2 - s2 >= 0.099);

        var d0 = new DateTimeOffset(2025, 1, 1, 0, 0, 0, TimeSpan.Zero);
        var d1 = d0.AddDays(100);
        var range = BrushWindowMath.ResolveRange(d0, d1, 0.25, 0.75);
        Assert.Equal(d0.AddDays(25), range.Start);
        Assert.Equal(d0.AddDays(75), range.End);
        Assert.Equal(TimeSpan.FromDays(50), range.Span);
    }

    [Fact]
    public void BrushChart_HeadlessRenderAndResetButton()
    {
        using var host = new Track3Host();
        ChartTimeRange? changed = null;
        var d0 = new DateTimeOffset(2025, 1, 1, 0, 0, 0, TimeSpan.Zero);
        var pts = Enumerable.Range(0, 30).Select(i => new BrushPoint(d0.AddDays(i), 20 + Math.Sin(i * 0.4) * 15)).ToList();

        host.Mount(new BrushChart
        {
            Title = "Latency",
            Series = [new BrushSeries("p95", pts)],
            Annotations = [new ChartAnnotation(d0.AddDays(15), "Deploy")],
            InitialStartFraction = 0.2,
            InitialEndFraction = 0.8,
            OnRangeChanged = r => changed = r,
        });

        Assert.NotNull(host.FindBySlot("arc-brush-chart"));
        using var bmp = host.RenderBitmap();
        Assert.True(Track3Host.CountNonColorPixels(bmp, Color.White) > 500);

        var resetBtn = host.FindAll(e => e.Tag == "button" && e.TextContent == "Reset").First();
        host.Click(resetBtn);
        Assert.NotNull(changed);
        Assert.Equal(d0, changed!.Value.Start);
    }

    [Fact]
    public void RidgelineStats_ComputesQuantilesSilvermanAndGaussianKde()
    {
        double[] samples = [10, 12, 14, 15, 16, 18, 20, 22, 24, 26, 28, 30];
        var stats = RidgelineStats.Of(samples);

        Assert.Equal(12, stats.Count);
        Assert.Equal(10, stats.Min);
        Assert.Equal(30, stats.Max);
        Assert.Equal(19, stats.Median, 3);
        Assert.True(stats.SilvermanBandwidth() > 0);
        Assert.Equal(0.5, stats.FractionAtOrBelow(19), 3);

        var xs = new double[32];
        var ys = new double[32];
        stats.SampleDensity(0, 40, stats.SilvermanBandwidth(), xs, ys);
        Assert.True(ys.Max() > 0.01);
        Assert.All(ys, y => Assert.True(y >= 0));
    }

    [Fact]
    public void Ridgeline_HeadlessRenderAndClickIsolation()
    {
        using var host = new Track3Host();
        string? activeId = null;

        host.Mount(new Ridgeline
        {
            Title = "Latencies",
            Series =
            [
                new RidgelineSeries("a", "Region A", [10, 12, 14, 15, 16, 17, 19, 21, 22, 25]),
                new RidgelineSeries("b", "Region B", [25, 28, 30, 32, 34, 36, 38, 40, 42, 46]),
            ],
            OnActiveChanged = (id, _) => activeId = id,
        });

        Assert.NotNull(host.FindBySlot("arc-ridgeline"));
        using var bmp = host.RenderBitmap();
        Assert.True(Track3Host.CountNonColorPixels(bmp, Color.White) > 500);

        var canvas = host.FindAll(e => e.Tag == "paint").First();
        var rect = canvas.BoundingRect;
        host.ClickPoint(new Point(rect.Left + rect.Width * 0.6f, rect.Top + 60f));
        Assert.Equal("a", activeId);
    }

    [Fact]
    public void SlopeLabelLayout_RelaxesCollidingLabelsWithinBounds()
    {
        float[] targets = [50f, 52f, 53f, 54f];
        float[] relaxed = SlopeLabelLayout.Relax(targets, 20f, 200f, minGap: 16f);

        for (int i = 1; i < relaxed.Length; i++)
        {
            Assert.True(relaxed[i] - relaxed[i - 1] >= 15.9f);
        }
        Assert.All(relaxed, y => Assert.InRange(y, 20f, 200f));
    }

    [Fact]
    public void SlopeChart_HeadlessRenderAndActiveSelection()
    {
        using var host = new Track3Host();
        string? activeKey = null;

        host.Mount(new SlopeChart
        {
            Title = "Adoption",
            StartLabel = "2024",
            EndLabel = "2025",
            Items =
            [
                new SlopeItem("alpha", "Alpha", 20, 75),
                new SlopeItem("beta", "Beta", 65, 40),
            ],
            OnActiveChanged = (k, _) => activeKey = k,
        });

        Assert.NotNull(host.FindBySlot("arc-slope-chart"));
        using var bmp = host.RenderBitmap();
        Assert.True(Track3Host.CountNonColorPixels(bmp, Color.White) > 500);

        var canvas = host.FindAll(e => e.Tag == "paint").First();
        var rect = canvas.BoundingRect;
        host.ClickPoint(new Point(rect.Left + rect.Width * 0.5f, rect.Top + rect.Height * 0.5f));
        Assert.NotNull(activeKey);
    }

    [Theory]
    [InlineData(StreamOffset.Wiggle)]
    [InlineData(StreamOffset.Silhouette)]
    [InlineData(StreamOffset.Zero)]
    public void StreamgraphStack_ComputesValidNonOverlappingLayers(StreamOffset offset)
    {
        double[][] layers =
        [
            [10, 20, 15, 25, 18],
            [15, 12, 22, 16, 24],
            [8, 14, 10, 18, 12],
        ];

        var stack = StreamgraphStack.Compute(layers, offset);
        Assert.Equal(3, stack.LayerCount);
        Assert.Equal(5, stack.PointCount);
        for (int x = 0; x < 5; x++)
        {
            for (int l = 0; l < 3; l++)
            {
                Assert.True(stack.Upper[l][x] >= stack.Lower[l][x]);
                if (l > 0) Assert.Equal(stack.Upper[l - 1][x], stack.Lower[l][x], 6);
            }
            if (offset == StreamOffset.Zero)
            {
                Assert.Equal(0, stack.Lower[0][x], 6);
            }
            if (offset == StreamOffset.Silhouette)
            {
                Assert.Equal(-stack.Upper[2][x], stack.Lower[0][x], 6);
            }
        }
    }

    [Fact]
    public void Streamgraph_HeadlessRenderAndLegendToggle()
    {
        using var host = new Track3Host();

        host.Mount(new Streamgraph
        {
            Title = "Traffic",
            Labels = ["Mon", "Tue", "Wed", "Thu", "Fri"],
            Series =
            [
                new StreamSeries("web", "Web", [20, 30, 25, 40, 35]),
                new StreamSeries("api", "API", [15, 22, 28, 18, 30]),
            ],
        });

        Assert.NotNull(host.FindBySlot("arc-streamgraph"));
        using var bmp = host.RenderBitmap();
        Assert.True(Track3Host.CountNonColorPixels(bmp, Color.White) > 500);

        var pill = host.FindAll(e => e.Tag == "button" && e.TextContent == "Web").First();
        Assert.Equal("true", pill.GetAttribute("aria-pressed"));
        host.Click(pill);
        Assert.Equal("false", pill.GetAttribute("aria-pressed"));
    }

    [Fact]
    public void TreemapLayout_SquarifiesConservingTotalArea()
    {
        var root = new TreemapNode("root", "Root", Children:
        [
            new TreemapNode("a", "A", 60),
            new TreemapNode("b", "B", 30),
            new TreemapNode("c", "C", 10),
        ]);
        var flat = TreemapLayout.Flatten(root);
        Assert.Equal(100, flat["root"].Value, 6);

        var output = new Dictionary<string, Rect>();
        TreemapLayout.Squarify([("a", 60), ("b", 30), ("c", 10)], new Rect(0, 0, 400, 200), output);
        double areaSum = output.Values.Sum(r => (double)r.Width * r.Height);
        Assert.Equal(80_000.0, areaSum, 1);
        Assert.True(output["a"].Width * output["a"].Height > output["b"].Width * output["b"].Height);
        Assert.True(output["b"].Width * output["b"].Height > output["c"].Width * output["c"].Height);
    }

    [Fact]
    public void Treemap_HeadlessRenderAndDrillDown()
    {
        using var host = new Track3Host();
        string? focused = null;
        var root = new TreemapNode("root", "All", Children:
        [
            new TreemapNode("core", "Core", Children:
            [
                new TreemapNode("ui", "UI", 120),
                new TreemapNode("gfx", "Graphics", 80),
            ]),
            new TreemapNode("extra", "Extra", 50),
        ]);

        host.Mount(new Treemap
        {
            Title = "Size",
            RootNode = root,
            OnFocusedNodeChanged = (id, _) => focused = id,
        });

        Assert.NotNull(host.FindBySlot("arc-treemap"));
        using var bmp = host.RenderBitmap();
        Assert.True(Track3Host.CountNonColorPixels(bmp, Color.White) > 500);

        // Click into the Core branch on the left side of the canvas
        var canvas = host.FindAll(e => e.Tag == "paint").First();
        var rect = canvas.BoundingRect;
        host.ClickPoint(new Point(rect.Left + 40f, rect.Top + 40f));
        Assert.Equal("core", focused);

        // Breadcrumb back to root
        var rootCrumb = host.FindAll(e => e.Tag == "button" && e.TextContent == "All").First();
        host.Click(rootCrumb);
        Assert.Equal("root", focused);
    }

    [Fact]
    public void WaffleAllocator_PreservesExactTotalViaLargestRemainder()
    {
        var counts = WaffleAllocator.Allocate([33.3, 33.3, 33.4], 100);
        Assert.Equal(100, counts.Sum());
        Assert.Equal([33, 33, 34], counts);

        var zeros = WaffleAllocator.Allocate([0, -5], 100);
        Assert.Equal([0, 0], zeros);
    }

    [Fact]
    public void WaffleChart_HeadlessRenderAndLegendPin()
    {
        using var host = new Track3Host();
        string? pinned = null;

        host.Mount(new WaffleChart
        {
            Title = "Share",
            Categories =
            [
                new WaffleCategory("a", "Desktop", 60),
                new WaffleCategory("b", "Mobile", 40),
            ],
            OnActiveChanged = (k, _) => pinned = k,
        });

        Assert.NotNull(host.FindBySlot("arc-waffle-chart"));
        using var bmp = host.RenderBitmap();
        Assert.True(Track3Host.CountNonColorPixels(bmp, Color.White) > 500);

        var btn = host.FindAll(e => e.Tag == "button" && e.TextContent.Contains("Desktop", StringComparison.Ordinal)).First();
        host.Click(btn);
        Assert.Equal("a", pinned);
    }
}
