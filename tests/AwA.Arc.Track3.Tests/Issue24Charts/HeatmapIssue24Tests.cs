using AwAUI;
using AwAUI.Platform;
using AwAUI.UI;

namespace AwA.Arc.Track3.Tests.Issue24Charts;

[Collection("Track3Theme")]
public sealed class HeatmapIssue24Tests
{
    private static void SendKey(Track3Host host, Element el, PhysicalKey key, string keyName, KeyModifiers mods = KeyModifiers.None)
    {
        el.Focus();
        host.Frame();
        host.Root.Input.DispatchKey(new RawKeyEvent(RawKeyEventType.Down, key, mods, false, 0, TimeSpan.Zero, keyName));
        host.Root.Input.DispatchKey(new RawKeyEvent(RawKeyEventType.Up, key, mods, false, 0, TimeSpan.FromMilliseconds(10), keyName));
        host.Frame();
    }

    [Fact]
    public void HeatmapModel_HandlesDenseSparseMissingAndDivergingDomains()
    {
        string[] x = ["Q1", "Q2", "Q3"];
        string[] y = ["Alpha", "Beta"];
        double?[][] dense =
        [
            [-10.0, null, 20.0],
            [double.NaN, 0.0, double.PositiveInfinity],
        ];
        HeatmapCell[] sparse =
        [
            new(0, 1, 5.0, "5*"),
            new(99, 99, 500.0), // ignored out-of-bounds
        ];

        var model = HeatmapModel.Build(x, y, dense, sparse, HeatmapColorScale.Diverging);

        Assert.Equal(2, model.Rows);
        Assert.Equal(3, model.Columns);
        Assert.True(model.HasValues);
        Assert.Equal(-10.0, model.Min);
        Assert.Equal(20.0, model.Max);
        Assert.Equal(0.0, model.Center);

        Assert.Equal(-10.0, model.GetValue(0, 0));
        Assert.Equal(5.0, model.GetValue(0, 1));
        Assert.Equal("5*", model.GetCustomLabel(0, 1));
        Assert.False(model.HasValue(1, 0)); // NaN treated as missing
        Assert.False(model.HasValue(1, 2)); // +Infinity treated as missing

        Assert.Equal(0.0, model.GetNormalized(0, 0)!.Value, 6);
        Assert.Equal(0.5, model.GetNormalized(1, 1)!.Value, 6);
        Assert.Equal(1.0, model.GetNormalized(0, 2)!.Value, 6);
    }

    [Fact]
    public void HeatmapMath_ContrastInk_EnsuresReadableWcagContrast()
    {
        Color lightBg = Color.FromRgb(245, 247, 250);
        Color darkBg = Color.FromRgb(18, 24, 38);

        Color inkOnLight = HeatmapMath.ContrastInk(lightBg);
        Color inkOnDark = HeatmapMath.ContrastInk(darkBg);

        Assert.True(HeatmapMath.ContrastRatio(lightBg, inkOnLight) >= 4.5);
        Assert.True(HeatmapMath.ContrastRatio(darkBg, inkOnDark) >= 4.5);
        Assert.True(HeatmapMath.RelativeLuminance(inkOnLight) < HeatmapMath.RelativeLuminance(inkOnDark));
    }

    [Fact]
    public void Heatmap_HeadlessRender_ThemeReactive_LegendPin_AndKeyboardNavigation()
    {
        using var host = new Track3Host(width: 720f, height: 480f);
        HeatmapCellInfo? selected = null;
        HeatmapCellInfo? hovered = null;

        var heatmap = new Heatmap
        {
            Title = "Latency Matrix",
            Description = "P95 ms by region and service",
            XLabels = ["API", "Auth", "Billing", "Search"],
            YLabels = ["US-East", "EU-West", "AP-South"],
            Values =
            [
                [12, 18, 45, 80],
                [15, null, 52, 95],
                [22, 34, 60, 120],
            ],
            ColorScale = HeatmapColorScale.Sequential,
            ShowCellValues = true,
            FormatTooltip = info => info.Value is { } v
                ? $"{info.RowLabel}/{info.ColumnLabel}={v:0}ms"
                : $"{info.RowLabel}/{info.ColumnLabel}=N/A",
            OnCellSelected = info => selected = info,
            OnCellHovered = info => hovered = info,
        };

        host.Mount(heatmap);

        var root = host.FindBySlot("arc-heatmap");
        var surface = host.FindBySlot("arc-heatmap-surface");
        var legend = host.FindBySlot("arc-heatmap-legend");
        Assert.NotNull(root);
        Assert.NotNull(surface);
        Assert.NotNull(legend);

        Assert.Equal("grid", surface!.GetAttribute("role"));
        Assert.Equal("3", surface.GetAttribute("aria-rowcount"));
        Assert.Equal("4", surface.GetAttribute("aria-colcount"));

        using var bmpLight = host.RenderBitmap();
        Assert.True(Track3Host.CountNonColorPixels(bmpLight, Color.White) > 500);
        Color[] lightStops = HeatmapMath.BuildStops(ArcThemeManager.PeekTokens(), HeatmapColorScale.Sequential);
        string lightSvg = heatmap.ExportSvg(360, 220);

        // Switch theme to dark mode and confirm stops and rendered export react to OKLCH tokens
        ArcThemeManager.Apply(ArcThemeState.Default with { Appearance = ArcAppearance.Dark });
        host.Frame();
        Color[] darkStops = HeatmapMath.BuildStops(ArcThemeManager.PeekTokens(), HeatmapColorScale.Sequential);
        string darkSvg = heatmap.ExportSvg(360, 220);
        Assert.NotEqual(lightStops[0], darkStops[0]);
        Assert.NotEqual(lightSvg, darkSvg);

        // Pin legend range band
        var band2 = host.FindAll(e => e.GetAttribute("data-slot") == "arc-heatmap-legend-band" && e.GetAttribute("data-band") == "2").First();
        host.Click(band2);
        Assert.Equal(2, heatmap.PinnedBand);
        Assert.Equal("true", band2.GetAttribute("aria-pressed"));

        // Keyboard grid navigation + Enter selection + Escape clear
        surface = host.FindBySlot("arc-heatmap-surface")!;
        SendKey(host, surface, PhysicalKey.ArrowRight, "ArrowRight");
        Assert.Equal((0, 1), heatmap.FocusedCell);
        Assert.NotNull(hovered);
        Assert.Equal("US-East/Auth=18ms", heatmap.TooltipPrimary);

        SendKey(host, surface, PhysicalKey.ArrowDown, "ArrowDown");
        Assert.Equal((1, 1), heatmap.FocusedCell);
        Assert.Equal("EU-West/Auth=N/A", heatmap.TooltipPrimary);

        SendKey(host, surface, PhysicalKey.Enter, "Enter");
        Assert.NotNull(selected);
        Assert.Equal(1, selected!.Row);
        Assert.Equal(1, selected.Column);
        Assert.Null(selected.Value);

        SendKey(host, surface, PhysicalKey.End, "End");
        Assert.Equal((1, 3), heatmap.FocusedCell);

        SendKey(host, surface, PhysicalKey.Escape, "Escape");
        Assert.Null(heatmap.PinnedBand);
        Assert.False(heatmap.IsTooltipOpen);
    }

    [Fact]
    public void Heatmap_ColorScales_And_EmptyState_WorkCleanly()
    {
        using var host = new Track3Host(width: 600f, height: 320f);
        var tokens = ArcThemeManager.PeekTokens();

        var seq = HeatmapMath.BuildStops(tokens, HeatmapColorScale.Sequential);
        var div = HeatmapMath.BuildStops(tokens, HeatmapColorScale.Diverging);
        var pal = HeatmapMath.BuildStops(tokens, HeatmapColorScale.ThemePalette);
        Assert.True(seq.Length >= 2);
        Assert.Equal(3, div.Length);
        Assert.Equal(4, pal.Length);

        var empty = new Heatmap { Title = "Empty" };
        host.Mount(empty);
        using var bmp = host.RenderBitmap();
        Assert.NotNull(host.FindBySlot("arc-heatmap"));

        string svg = empty.ExportSvg(320, 200);
        Assert.Contains("No data", svg);
        byte[] png = empty.ExportPng(320, 200);
        Assert.True(png.Length > 64);
    }
}
