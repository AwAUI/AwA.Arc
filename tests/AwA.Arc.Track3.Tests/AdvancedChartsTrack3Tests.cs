using AwA.Arc.AdvancedCharts;
using AwAUI;

namespace AwA.Arc.Track3.Tests;

[Collection("Track3Theme")]
public sealed class AdvancedChartsTrack3Tests
{
    [Fact]
    public void BeeswarmLayout_PacksDotsWithoutOverlapInLinearAndLogScales()
    {
        var items = new List<BeeswarmItem>();
        for (int i = 0; i < 20; i++)
        {
            items.Add(new BeeswarmItem($"id-{i}", $"Item {i}", i % 2 == 0 ? "a" : "b", 50.0 + (i % 4) * 2.0));
        }

        var linear = BeeswarmLayout.Arrange(items, null, null, 500f, 240f, scale: BeeswarmScale.Linear, baseRadius: 5f, dotGap: 1.5f);
        Assert.Equal(20, linear.Dots.Length);
        for (int i = 0; i < linear.Dots.Length; i++)
        {
            for (int j = i + 1; j < linear.Dots.Length; j++)
            {
                float dx = linear.Dots[i].X - linear.Dots[j].X;
                float dy = linear.Dots[i].Y - linear.Dots[j].Y;
                float dist = MathF.Sqrt(dx * dx + dy * dy);
                Assert.True(dist >= linear.Dots[i].Radius + linear.Dots[j].Radius - 0.2f);
            }
        }

        var logItems = new[]
        {
            new BeeswarmItem("l1", "Low", "a", 10),
            new BeeswarmItem("l2", "Mid", "a", 100),
            new BeeswarmItem("l3", "High", "a", 1000),
        };
        var log = BeeswarmLayout.Arrange(logItems, null, null, 500f, 200f, scale: BeeswarmScale.Log);
        float d12 = log.Dots[1].X - log.Dots[0].X;
        float d23 = log.Dots[2].X - log.Dots[1].X;
        Assert.Equal(d12, d23, 1); // equal log10 steps => equal pixel steps
    }

    [Fact]
    public void Beeswarm_HeadlessRenderAndLegendToggle()
    {
        using var host = new Track3Host();
        host.Mount(new Beeswarm
        {
            Title = "Latency",
            Categories = [new BeeswarmCategory("fast", "Fast"), new BeeswarmCategory("slow", "Slow")],
            Items =
            [
                new BeeswarmItem("1", "svc-a", "fast", 12, "Edge"),
                new BeeswarmItem("2", "svc-b", "fast", 14, "Edge"),
                new BeeswarmItem("3", "svc-c", "slow", 48, "Core"),
                new BeeswarmItem("4", "svc-d", "slow", 52, "Core"),
            ],
        });

        Assert.NotNull(host.FindBySlot("arc-beeswarm"));
        using var bmp = host.RenderBitmap();
        Assert.True(Track3Host.CountNonColorPixels(bmp, Color.White) > 500);

        var pill = host.FindAll(e => e.Tag == "button" && e.TextContent == "Slow").First();
        host.Click(pill);
        Assert.Equal("false", pill.GetAttribute("aria-pressed"));
    }

    [Fact]
    public void ChordLayoutModel_BuildsBilateralRibbonsAndNonOverlappingArcs()
    {
        var groups = new[]
        {
            new ChordGroup("a", "Alpha"),
            new ChordGroup("b", "Beta"),
            new ChordGroup("c", "Gamma"),
        };
        double[][] matrix =
        [
            [0, 30, 10],
            [15, 0, 25],
            [20, 5, 0],
        ];

        var model = ChordLayoutModel.Build(groups, matrix);
        Assert.False(model.IsEmpty);
        Assert.Equal(3, model.Groups.Count);
        Assert.Equal(3, model.Ribbons.Count);
        Assert.Equal(105.0, model.Total, 6);
        Assert.Equal(40.0, model.Groups[0].Sent, 6);
        Assert.Equal(35.0, model.Groups[0].Received, 6);

        for (int i = 1; i < model.Groups.Count; i++)
        {
            Assert.True(model.Groups[i].StartAngle >= model.Groups[i - 1].EndAngle);
        }
    }

    [Fact]
    public void ChordDiagram_HeadlessRenderAndLegendIsolation()
    {
        using var host = new Track3Host();
        string? isolated = null;

        host.Mount(new ChordDiagram
        {
            Title = "Flows",
            Groups = [new ChordGroup("a", "Auth"), new ChordGroup("b", "Billing"), new ChordGroup("c", "Search")],
            Matrix =
            [
                [0, 20, 10],
                [12, 0, 18],
                [8, 14, 0],
            ],
            OnActiveGroupChanged = (id, _) => isolated = id,
        });

        Assert.NotNull(host.FindBySlot("arc-chord-diagram"));
        using var bmp = host.RenderBitmap();
        Assert.True(Track3Host.CountNonColorPixels(bmp, Color.White) > 500);

        var btn = host.FindAll(e => e.Tag == "button" && e.TextContent.Contains("Billing", StringComparison.Ordinal)).First();
        host.Click(btn);
        Assert.Equal("b", isolated);
    }

    [Fact]
    public void WindRoseBinningAndModel_BinsDirectionsCalmAndNiceRings()
    {
        Assert.Equal(0, WindRoseBinning.SectorOf(0, 16));
        Assert.Equal(0, WindRoseBinning.SectorOf(355, 16));
        Assert.Equal(4, WindRoseBinning.SectorOf(90, 16));
        Assert.Equal(8, WindRoseBinning.SectorOf(180, 16));

        var obs = new[]
        {
            new WindObservation(0, 0.2),      // calm
            new WindObservation(0, 3.0),      // N, bin 1
            new WindObservation(90, 6.5),     // E, bin 3
            new WindObservation(90, 12.0),    // E, bin 5
            new WindObservation(double.NaN, 5.0), // skipped
            new WindObservation(180, -1.0),   // skipped
        };

        var binned = WindRoseBinning.Bin(obs, sectorCount: 16);
        Assert.Equal(1, binned.Calm);
        Assert.Equal(4, binned.Total);
        Assert.Equal(2, binned.Skipped);

        var model = WindRoseModel.Build(binned.Rows, 16, 6, binned.Calm, percent: true);
        Assert.Equal(4, model.Total);
        Assert.Equal(25.0, model.CalmDisplay, 6);
        Assert.Equal(50.0, model.SectorStacks[4], 6); // East has 2 of 4 observations
        Assert.True(model.Maximum >= model.MaxStack);
        Assert.Equal("E", WindRoseModel.DirectionLabel(4, 16));
    }

    [Fact]
    public void WindRoseChart_HeadlessRenderAndBinLegendToggle()
    {
        using var host = new Track3Host();
        var obs = Enumerable.Range(0, 48).Select(i => new WindObservation((i * 22.5) % 360.0, 1.0 + (i % 10))).ToList();
        var binned = WindRoseBinning.Bin(obs, sectorCount: 16);

        host.Mount(new WindRoseChart
        {
            Title = "Wind Rose",
            Rows = binned.Rows,
            Calm = 4,
            SectorCount = 16,
        });

        Assert.NotNull(host.FindBySlot("arc-wind-rose-chart"));
        using var bmp = host.RenderBitmap();
        Assert.True(Track3Host.CountNonColorPixels(bmp, Color.White) > 500);

        var firstBinBtn = host.FindAll(e => e.Tag == "button" && e.GetAttribute("aria-pressed") == "true").First();
        host.Click(firstBinBtn);
        Assert.Equal("false", firstBinBtn.GetAttribute("aria-pressed"));
    }
}
