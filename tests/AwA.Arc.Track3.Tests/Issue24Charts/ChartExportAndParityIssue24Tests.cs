using System.Buffers.Binary;
using System.IO.Compression;
using System.Xml.Linq;
using AwA.Arc.AdvancedCharts;
using AwAUI;
using AwAUI.Platform;
using AwAUI.UI;

namespace AwA.Arc.Track3.Tests.Issue24Charts;

[Collection("Track3Theme")]
public sealed class ChartExportAndParityIssue24Tests
{
    private static readonly byte[] s_pngSig = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A];

    private static uint ComputeCrc32(ReadOnlySpan<byte> type, ReadOnlySpan<byte> data)
    {
        uint crc = 0xFFFFFFFFu;
        static uint Step(uint c, byte b)
        {
            c ^= b;
            for (int k = 0; k < 8; k++) c = (c & 1) != 0 ? 0xEDB88320u ^ (c >> 1) : c >> 1;
            return c;
        }
        foreach (byte b in type) crc = Step(crc, b);
        foreach (byte b in data) crc = Step(crc, b);
        return crc ^ 0xFFFFFFFFu;
    }

    private static void AssertValidPng(byte[] png, int expectedW, int expectedH)
    {
        Assert.NotNull(png);
        Assert.True(png.Length >= 57, $"PNG too short: {png.Length}");
        Assert.Equal(s_pngSig, png[..8]);

        int offset = 8;
        bool sawIhdr = false, sawIdat = false, sawIend = false;
        using var idat = new MemoryStream();
        int ihdrW = 0, ihdrH = 0;

        while (offset < png.Length)
        {
            uint len = BinaryPrimitives.ReadUInt32BigEndian(png.AsSpan(offset, 4));
            ReadOnlySpan<byte> type = png.AsSpan(offset + 4, 4);
            ReadOnlySpan<byte> data = png.AsSpan(offset + 8, (int)len);
            uint storedCrc = BinaryPrimitives.ReadUInt32BigEndian(png.AsSpan(offset + 8 + (int)len, 4));
            uint computedCrc = ComputeCrc32(type, data);
            Assert.Equal(computedCrc, storedCrc);

            if (type.SequenceEqual("IHDR"u8))
            {
                sawIhdr = true;
                ihdrW = (int)BinaryPrimitives.ReadUInt32BigEndian(data[0..4]);
                ihdrH = (int)BinaryPrimitives.ReadUInt32BigEndian(data[4..8]);
                Assert.Equal(8, data[8]); // 8-bit
                Assert.Equal(6, data[9]); // RGBA32
            }
            else if (type.SequenceEqual("IDAT"u8))
            {
                sawIdat = true;
                idat.Write(data);
            }
            else if (type.SequenceEqual("IEND"u8))
            {
                sawIend = true;
                Assert.Equal(0u, len);
            }

            offset += 12 + (int)len;
        }

        Assert.True(sawIhdr);
        Assert.True(sawIdat);
        Assert.True(sawIend);
        Assert.Equal(png.Length, offset);
        Assert.Equal(expectedW, ihdrW);
        Assert.Equal(expectedH, ihdrH);

        // Decompress zlib IDAT and verify non-uniform rendered pixels
        idat.Position = 0;
        using var z = new ZLibStream(idat, CompressionMode.Decompress);
        using var rawMs = new MemoryStream();
        z.CopyTo(rawMs);
        byte[] raw = rawMs.ToArray();
        Assert.Equal(expectedH * (1 + expectedW * 4), raw.Length);

        var distinct = new HashSet<uint>();
        for (int y = 0; y < expectedH; y += 2)
        {
            int rowStart = y * (1 + expectedW * 4) + 1;
            for (int x = 0; x < expectedW; x += 2)
            {
                int i = rowStart + x * 4;
                distinct.Add(BinaryPrimitives.ReadUInt32LittleEndian(raw.AsSpan(i, 4)));
                if (distinct.Count >= 4) return;
            }
        }
        Assert.True(distinct.Count >= 2, "Exported PNG appears blank (fewer than 2 distinct colors).");
    }

    private static void AssertValidSvg(string svg, int expectedW, int expectedH, string? expectedTitle = null)
    {
        Assert.False(string.IsNullOrWhiteSpace(svg));
        var doc = XDocument.Parse(svg);
        var root = doc.Root;
        Assert.NotNull(root);
        Assert.Equal("svg", root!.Name.LocalName);
        Assert.Equal("http://www.w3.org/2000/svg", root.Name.NamespaceName);
        Assert.Equal(expectedW.ToString(), root.Attribute("width")?.Value);
        Assert.Equal(expectedH.ToString(), root.Attribute("height")?.Value);
        Assert.Equal($"0 0 {expectedW} {expectedH}", root.Attribute("viewBox")?.Value);
        if (expectedTitle is not null)
        {
            Assert.Contains(expectedTitle, root.Element(XName.Get("title", "http://www.w3.org/2000/svg"))?.Value ?? string.Empty);
        }
    }

    [Fact]
    public void AllCharts_ExportValidSvgAndPng_WithXmlEscaping()
    {
        var start = new DateOnly(2025, 1, 6);
        var days = Enumerable.Range(0, 28).Select(i => new ActivityDay(start.AddDays(i), (i % 5) * 3)).ToList();

        var heatmap = new Heatmap
        {
            Title = "Latency <P95> & \"Max\"",
            XLabels = ["A", "B", "C"],
            YLabels = ["R1", "R2"],
            Values = [[10, 40, null], [20, 80, 95]],
            ShowCellValues = true,
        };
        var activity = new ActivityHeatmap { Title = "Commits", Days = days };
        var gauge = new Gauge
        {
            Label = "CPU",
            Value = 72,
            Thresholds = [new GaugeThreshold(50, GaugeTone.Warning, "Warn"), new GaugeThreshold(80, GaugeTone.Danger, "Crit")],
            ShowLegend = true,
        };
        var treemap = new Treemap
        {
            Title = "Storage",
            Items = [new TreemapNode("a", "Docs", 40), new TreemapNode("b", "Media", 60)],
        };
        var bar = new BarChart
        {
            Title = "Revenue",
            Labels = ["Q1", "Q2", "Q3"],
            Series = [new BarSeries("s1", "2025", [12, 24, 31]), new BarSeries("s2", "2026", [18, 29, 44])],
        };
        var line = new LineChart
        {
            Title = "Traffic",
            Labels = ["Mon", "Tue", "Wed"],
            Series = [new LineSeries("Visits", [100, 140, 180]), new LineSeries("Signups", [20, 35, 50]) { IsDashed = true }],
        };
        var donut = new DonutChart
        {
            Label = "Share",
            Data = [new ChartDatum("Web", 55), new ChartDatum("iOS", 30), new ChartDatum("Android", 15)],
        };

        IChartExportable[] coreCharts = [heatmap, activity, gauge, treemap, bar, line, donut];
        foreach (var chart in coreCharts)
        {
            string svg = ArcChartExporter.ExportSvg(chart, 360, 220);
            AssertValidSvg(svg, 360, 220);
            byte[] png = ArcChartExporter.ExportPng(chart, 240, 160);
            AssertValidPng(png, 240, 160);
        }

        // Verify XML escaping on Heatmap title
        AssertValidSvg(heatmap.ExportSvg(360, 220), 360, 220, "Latency <P95> & \"Max\"");

        var funnel = new FunnelChart
        {
            Title = "Signup",
            Segments = [new FunnelSegment("web", "Web"), new FunnelSegment("app", "App")],
            Stages = [new FunnelStage("s1", "Visit", 100, 50), new FunnelStage("s2", "Trial", 40, 30), new FunnelStage("s3", "Paid", 12, 15)],
            ShowLegend = true,
        };
        var sankey = new SankeyFlow
        {
            Title = "Flow",
            Nodes = [new SankeyNode("a", "Source", 0), new SankeyNode("b", "Target", 1)],
            Links = [new SankeyLink("a", "b", 120)],
            ShowLegend = true,
        };
        var radar = new RadarChart
        {
            Title = "Skills",
            Axes = ["Speed", "Quality", "Scale", "DX"],
            Series = [new RadarSeries("a", "Team A", [70, 85, 60, 90])],
        };
        var sunburst = new SunburstChart
        {
            Title = "Budget",
            Items = [new SunburstNode("eng", "Eng", [new SunburstNode("fe", "FE", 30), new SunburstNode("be", "BE", 50)]), new SunburstNode("ops", "Ops", 20)],
        };

        AssertValidSvg(funnel.ExportSvg(360, 220), 360, 220, "Signup");
        AssertValidPng(funnel.ExportPng(240, 160), 240, 160);

        AssertValidSvg(sankey.ExportSvg(360, 220), 360, 220, "Flow");
        AssertValidPng(sankey.ExportPng(240, 160), 240, 160);

        AssertValidSvg(radar.ExportSvg(320, 280), 320, 280, "Skills");
        AssertValidPng(radar.ExportPng(220, 200), 220, 200);

        AssertValidSvg(sunburst.ExportSvg(340, 240), 340, 240, "Budget");
        AssertValidPng(sunburst.ExportPng(220, 180), 220, 180);
    }

    [Fact]
    public void AllCharts_ExposeConsistentTooltipAndLegendDefaultsAndWiring()
    {
        // Defaults check (zero visual regressions)
        Assert.True(new Heatmap().ShowTooltip);
        Assert.True(new Heatmap().ShowLegend);
        Assert.True(new ActivityHeatmap().ShowTooltip);
        Assert.True(new ActivityHeatmap().ShowLegend);
        Assert.True(new Gauge().ShowTooltip);
        Assert.False(new Gauge().ShowLegend);
        Assert.True(new Treemap().ShowTooltip);
        Assert.True(new Treemap().ShowLegend);
        Assert.True(new BarChart().ShowTooltip);
        Assert.Null(new BarChart().ShowLegend);
        Assert.True(new LineChart().ShowTooltip);
        Assert.True(new LineChart().ShowLegend);
        Assert.True(new DonutChart().ShowTooltip);
        Assert.True(new DonutChart().ShowLegend);
        Assert.True(new FunnelChart().ShowTooltip);
        Assert.False(new FunnelChart().ShowLegend);
        Assert.True(new SankeyFlow().ShowTooltip);
        Assert.False(new SankeyFlow().ShowLegend);
        Assert.True(new RadarChart().ShowTooltip);
        Assert.True(new RadarChart().ShowLegend);
        Assert.True(new SunburstChart().ShowTooltip);
        Assert.True(new SunburstChart().ShowLegend);

        using var host = new Track3Host(width: 820f, height: 600f);

        // Gauge legend hidden by default, shown when enabled
        var gauge = new Gauge
        {
            Label = "Disk",
            Value = 65,
            Thresholds = [new GaugeThreshold(50, GaugeTone.Warning, "Warm"), new GaugeThreshold(85, GaugeTone.Danger, "Hot")],
        };
        host.Mount(gauge);
        Assert.Null(host.FindBySlot("arc-gauge-legend"));

        var gaugeWithLegend = new Gauge
        {
            Label = "Disk",
            Value = 65,
            Thresholds = [new GaugeThreshold(50, GaugeTone.Warning, "Warm"), new GaugeThreshold(85, GaugeTone.Danger, "Hot")],
            ShowLegend = true,
            ShowTooltip = false,
        };
        host.Mount(gaugeWithLegend);
        Assert.NotNull(host.FindBySlot("arc-gauge-legend"));

        // Funnel legend shown when enabled and ShowTooltip = false suppresses tooltip
        var funnel = new FunnelChart
        {
            Stages = [new FunnelStage("a", "Visit", 100, 50), new FunnelStage("b", "Paid", 25, 10)],
            Segments = [new FunnelSegment("w", "Web"), new FunnelSegment("m", "Mobile")],
            ShowLegend = true,
            ShowTooltip = false,
        };
        host.Mount(funnel);
        Assert.NotNull(host.FindBySlot("arc-funnel-legend"));
        funnel.SetActiveIndex(0);
        Assert.False(funnel.IsTooltipOpen);

        // Sankey legend shown when enabled and ShowTooltip = false suppresses tooltip
        var sankey = new SankeyFlow
        {
            Nodes = [new SankeyNode("a", "In", 0), new SankeyNode("b", "Out", 1)],
            Links = [new SankeyLink("a", "b", 10)],
            ShowLegend = true,
            ShowTooltip = false,
        };
        host.Mount(sankey);
        Assert.NotNull(host.FindBySlot("arc-sankey-legend"));
        Assert.False(sankey.IsTooltipOpen);

        // Radar tooltip suppressed when ShowTooltip = false
        var radar = new RadarChart
        {
            Axes = ["A", "B", "C"],
            Series = [new RadarSeries("s1", "One", [10, 20, 30])],
            ShowTooltip = false,
        };
        host.Mount(radar);
        radar.SetActiveAxis("A");
        Assert.False(radar.IsTooltipOpen);

        // Sunburst tooltip suppressed when ShowTooltip = false
        var sunburst = new SunburstChart
        {
            Items = [new SunburstNode("a", "Alpha", 40), new SunburstNode("b", "Beta", 60)],
            ShowTooltip = false,
        };
        host.Mount(sunburst);
        Assert.False(sunburst.IsTooltipOpen);
    }

    [Fact]
    public void AdvancedChartsDataGrid_ExportStatusReportsTsvCopied_AndHasNoObsoleteAttribute()
    {
        Assert.Null(Attribute.GetCustomAttribute(typeof(AwA.Arc.AdvancedCharts.DataGrid), typeof(ObsoleteAttribute)));

        using var host = new Track3Host(width: 900f, height: 600f);
        var grid = new AwA.Arc.AdvancedCharts.DataGrid
        {
            Columns =
            [
                new DataGridColumn("name", "Name"),
                new DataGridColumn("score", "Score", Numeric: true),
            ],
            Rows =
            [
                new DataGridRow("1", new Dictionary<string, string> { ["name"] = "Alice", ["score"] = "98" }),
                new DataGridRow("2", new Dictionary<string, string> { ["name"] = "Bob", ["score"] = "87" }),
            ],
        };
        host.Mount(grid);

        var exportBtn = host.FindAll(e => e.Tag == "button" && e.TextContent.Contains("Export", StringComparison.Ordinal)).First();
        host.Click(exportBtn);

        string allText = string.Join(" ", host.FindAll(e => !string.IsNullOrWhiteSpace(e.TextContent)).Select(e => e.TextContent));
        Assert.Contains("TSV copied", allText);
        Assert.DoesNotContain("CSV copied", allText);
    }
}
