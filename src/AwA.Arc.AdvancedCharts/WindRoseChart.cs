using System;
using System.Collections.Generic;
using System.Globalization;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.AdvancedCharts;

/// <summary>What the length of a <see cref="WindRoseChart"/> petal measures.</summary>
public enum WindRoseRadialAxis
{
    Percent,
    Count,
}

/// <summary>One raw wind observation: direction (degrees clockwise from north) and speed.</summary>
public readonly record struct WindObservation(double Direction, double Speed);

/// <summary>One direction sector row with amounts per speed bin.</summary>
public sealed record WindRoseRow(double Direction, IReadOnlyList<double> Values);

/// <summary>One speed bin band in a <see cref="WindRoseChart"/>.</summary>
public sealed record WindRoseBin(double Minimum, string? Label = null, Color? Color = null);

/// <summary>Resolved sector summary reported by <see cref="WindRoseChart"/> selection and tooltips.</summary>
public sealed record WindRoseSector(int Index, string Label, double Direction, double From, double To, IReadOnlyList<double> Values, double Total, double Share);

/// <summary>Raw observations binned into sectors and speed bands by <see cref="WindRoseBinning"/>.</summary>
public sealed record WindRoseData(IReadOnlyList<WindRoseRow> Rows, double Calm, int Total, int Skipped);

/// <summary>Pure direction + speed binner matching meteorological wind-rose conventions.</summary>
public static class WindRoseBinning
{
    public static IReadOnlyList<double> DefaultBinMinimums { get; } = [0.5, 2, 4, 6, 8, 10];
    public const double DefaultCalmThreshold = 0.5;

    public static int SectorOf(double degrees, int sectorCount)
    {
        if (!double.IsFinite(degrees) || sectorCount <= 0) return -1;
        double width = 360.0 / sectorCount;
        double turn = ((degrees % 360.0) + 360.0) % 360.0;
        int index = (int)Math.Floor((turn + width * 0.5) / width);
        return index % sectorCount;
    }

    public static int BinOf(double speed, IReadOnlyList<double> binMinimums)
    {
        if (!double.IsFinite(speed) || speed < 0 || binMinimums.Count == 0) return -1;
        int bin = 0;
        for (int i = 1; i < binMinimums.Count; i++)
        {
            if (speed >= binMinimums[i]) bin = i;
        }
        return bin;
    }

    public static WindRoseData Bin(
        IEnumerable<WindObservation> observations,
        int sectorCount = 16,
        IReadOnlyList<double>? binMinimums = null,
        double calmThreshold = DefaultCalmThreshold)
    {
        ArgumentNullException.ThrowIfNull(observations);
        if (sectorCount <= 0) throw new ArgumentOutOfRangeException(nameof(sectorCount));
        var mins = binMinimums is { Count: > 0 } ? binMinimums : DefaultBinMinimums;
        var counts = new double[sectorCount, mins.Count];
        int calm = 0, total = 0, skipped = 0;

        foreach (var obs in observations)
        {
            if (!double.IsFinite(obs.Speed) || obs.Speed < 0) { skipped++; continue; }
            if (obs.Speed < calmThreshold) { calm++; total++; continue; }
            int s = SectorOf(obs.Direction, sectorCount);
            if (s < 0) { skipped++; continue; }
            int b = BinOf(obs.Speed, mins);
            if (b < 0) { skipped++; continue; }
            counts[s, b]++;
            total++;
        }

        var rows = new WindRoseRow[sectorCount];
        for (int i = 0; i < sectorCount; i++)
        {
            var vals = new double[mins.Count];
            for (int b = 0; b < mins.Count; b++) vals[b] = counts[i, b];
            rows[i] = new WindRoseRow(i * 360.0 / sectorCount, vals);
        }
        return new WindRoseData(rows, calm, total, skipped);
    }
}

/// <summary>Pure radial-stacking and nice-ring-step model for <see cref="WindRoseChart"/>.</summary>
public sealed class WindRoseModel
{
    public static readonly string[] CompassNames =
    [
        "N", "NbE", "NNE", "NEbN", "NE", "NEbE", "ENE", "EbN",
        "E", "EbS", "ESE", "SEbE", "SE", "SEbS", "SSE", "SbE",
        "S", "SbW", "SSW", "SWbS", "SW", "SWbW", "WSW", "WbS",
        "W", "WbN", "WNW", "NWbW", "NW", "NWbN", "NNW", "NbW",
    ];

    private static readonly double[] s_mantissas = [1, 2, 2.5, 5];
    private const int MaxAutoRings = 5;

    public int SectorCount { get; }
    public int BinCount { get; }
    public double[] Raw { get; }
    public double[] Display { get; }
    public double[] Top { get; }
    public double[] SectorTotals { get; }
    public double[] SectorStacks { get; }
    public double[] BinTotals { get; }
    public double Calm { get; }
    public double CalmDisplay { get; }
    public double Total { get; }
    public double MaxStack { get; }
    public double Maximum { get; }
    public double Step { get; }
    public bool IsPercent { get; }
    public bool IsEmpty => Total <= 0;

    private WindRoseModel(
        int sectors, int bins, double[] raw, double[] display, double[] top,
        double[] sectorTotals, double[] sectorStacks, double[] binTotals,
        double calm, double calmDisplay, double total, double maxStack, double maximum, double step, bool isPercent)
    {
        SectorCount = sectors;
        BinCount = bins;
        Raw = raw;
        Display = display;
        Top = top;
        SectorTotals = sectorTotals;
        SectorStacks = sectorStacks;
        BinTotals = binTotals;
        Calm = calm;
        CalmDisplay = calmDisplay;
        Total = total;
        MaxStack = maxStack;
        Maximum = maximum;
        Step = step;
        IsPercent = isPercent;
    }

    public static WindRoseModel Build(
        IReadOnlyList<WindRoseRow>? rows,
        int sectorCount,
        int binCount,
        double calm,
        bool percent,
        IReadOnlySet<int>? hiddenBins = null,
        double fixedMaximum = double.NaN,
        double fixedStep = double.NaN)
    {
        int sectors = Math.Max(4, sectorCount);
        int bins = Math.Max(1, binCount);
        var raw = new double[sectors * bins];
        var binTotals = new double[bins];

        if (rows is not null)
        {
            for (int i = 0; i < rows.Count; i++)
            {
                var row = rows[i];
                int s = WindRoseBinning.SectorOf(row.Direction, sectors);
                if (s < 0 || row.Values is null) continue;
                for (int b = 0; b < bins && b < row.Values.Count; b++)
                {
                    if (hiddenBins is not null && hiddenBins.Contains(b)) continue;
                    double v = double.IsFinite(row.Values[b]) && row.Values[b] > 0 ? row.Values[b] : 0;
                    raw[s * bins + b] += v;
                    binTotals[b] += v;
                }
            }
        }

        double sum = 0;
        for (int i = 0; i < raw.Length; i++) sum += raw[i];
        double cleanCalm = double.IsFinite(calm) && calm > 0 ? calm : 0;
        double total = sum + cleanCalm;
        double scale = percent ? (total > 0 ? 100.0 / total : 0.0) : 1.0;

        var display = new double[sectors * bins];
        var top = new double[sectors * bins];
        var sectorTotals = new double[sectors];
        var sectorStacks = new double[sectors];
        double maxStack = 0;

        for (int s = 0; s < sectors; s++)
        {
            double stack = 0;
            double sTot = 0;
            for (int b = 0; b < bins; b++)
            {
                int idx = s * bins + b;
                double d = raw[idx] * scale;
                display[idx] = d;
                sTot += raw[idx];
                stack += d;
                top[idx] = stack;
            }
            sectorTotals[s] = sTot;
            sectorStacks[s] = stack;
            if (stack > maxStack) maxStack = stack;
        }

        var (maxVal, stepVal) = ComputeAxis(maxStack, fixedMaximum, fixedStep, !percent);
        return new WindRoseModel(
            sectors, bins, raw, display, top, sectorTotals, sectorStacks, binTotals,
            cleanCalm, cleanCalm * scale, total, maxStack, maxVal, stepVal, percent);
    }

    public static (double Maximum, double Step) ComputeAxis(double maxStack, double fixedMaximum, double fixedStep, bool integers)
    {
        bool hasStep = double.IsFinite(fixedStep) && fixedStep > 0;
        if (double.IsFinite(fixedMaximum) && fixedMaximum > 0)
        {
            double step = hasStep ? fixedStep : AutoStep(fixedMaximum, integers);
            if (fixedMaximum / step > 50) step = AutoStep(fixedMaximum, integers);
            return (fixedMaximum, step);
        }
        double span = maxStack > 0 && double.IsFinite(maxStack) ? maxStack : 1.0;
        double auto = hasStep ? fixedStep : AutoStep(span, integers);
        if (span / auto > 50) auto = AutoStep(span, integers);
        double maxVal = Math.Ceiling(span / auto - 1e-9) * auto;
        return (Math.Max(auto, maxVal), auto);
    }

    public static double AutoStep(double span, bool integers)
    {
        if (!(span > 0) || !double.IsFinite(span)) return 1.0;
        int exp = (int)Math.Floor(Math.Log10(span / MaxAutoRings)) - 1;
        for (int e = exp; e < exp + 4; e++)
        {
            double pow = Math.Pow(10.0, e);
            for (int m = 0; m < s_mantissas.Length; m++)
            {
                double step = s_mantissas[m] * pow;
                if (integers && (step < 1 || Math.Abs(step - Math.Round(step)) > 1e-9)) continue;
                if (Math.Ceiling(span / step - 1e-9) <= MaxAutoRings) return step;
            }
        }
        return Math.Pow(10.0, exp + 4);
    }

    public static string DirectionLabel(int sectorIndex, int sectorCount)
    {
        if (sectorCount is 4 or 8 or 16 or 32)
        {
            int idx = ((sectorIndex % sectorCount) + sectorCount) % sectorCount;
            return CompassNames[idx * (32 / sectorCount)];
        }
        double deg = sectorIndex * 360.0 / sectorCount;
        return deg.ToString("0.#", CultureInfo.InvariantCulture) + "°";
    }

    public WindRoseSector GetSector(int index)
    {
        double width = 360.0 / SectorCount;
        double dir = index * width;
        var vals = new double[BinCount];
        for (int b = 0; b < BinCount; b++) vals[b] = Raw[index * BinCount + b];
        double from = ((dir - width * 0.5) % 360.0 + 360.0) % 360.0;
        double to = ((dir + width * 0.5) % 360.0 + 360.0) % 360.0;
        double share = Total > 0 ? SectorTotals[index] / Total : 0;
        return new WindRoseSector(index, DirectionLabel(index, SectorCount), dir, from, to, vals, SectorTotals[index], share);
    }
}

/// <summary>
/// Arc Pro Wind Rose polar frequency chart: stacked directional petals across 4/8/16/32 compass sectors,
/// automatic nice radial rings (Percent or Count), calm center readout, interactive speed-bin legend toggles,
/// sector hover spotlighting, and click selection.
/// </summary>
public sealed partial class WindRoseChart : Component
{
    private readonly State<int> _hoveredSector = new(-1);
    private readonly State<int> _selectedSector = new(-1);
    private readonly State<HashSet<int>> _hiddenBins = new(() => new HashSet<int>());
    private readonly Ref<Element> _surfaceRef = new();

    public string? Title { get; set; }
    public string? Description { get; set; }
    public IReadOnlyList<WindRoseRow> Rows { get; set; } = Array.Empty<WindRoseRow>();
    public IReadOnlyList<WindRoseBin>? Bins { get; set; }
    public int SectorCount { get; set; } = 16;
    public double Calm { get; set; }
    public string Unit { get; set; } = "m/s";
    public WindRoseRadialAxis RadialAxis { get; set; } = WindRoseRadialAxis.Percent;
    public float Size { get; set; } = 320f;
    public bool ShowLegend { get; set; } = true;
    public Action<WindRoseSector?>? OnSectorSelected { get; set; }
    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override Node Build()
    {
        var tokens = ArcThemeManager.Tokens;
        float size = Math.Clamp(Size, 200f, 640f);
        int sectors = Math.Clamp(SectorCount, 4, 36);
        var bins = ResolveBins(Bins, Rows, Unit);
        var hiddenBins = _hiddenBins.Value;
        bool isPercent = RadialAxis == WindRoseRadialAxis.Percent;

        var model = WindRoseModel.Build(Rows, sectors, bins.Length, Calm, isPercent, hiddenBins);

        int hovered = _hoveredSector.Value;
        if (hovered >= sectors) hovered = -1;
        int selected = _selectedSector.Value;
        if (selected >= sectors) selected = -1;
        int focus = hovered >= 0 ? hovered : selected;

        Color[] binColors = BuildBinColors(tokens, bins);
        float maxR = size * 0.37f;
        float calmR = model.Calm > 0 ? MathF.Max(14f, maxR * 0.14f) : 6f;

        var surface = new PaintSurface((dc, bounds) => DrawWindRose(
            dc, bounds, model, binColors, tokens, maxR, calmR, focus))
        {
            Ref = _surfaceRef,
            Width = size,
            Height = size,
            Style = string.Format(CultureInfo.InvariantCulture, "width: {0:0.##}px; height: {1:0.##}px;", size, size),
            Class = "block cursor-pointer",
            OnPointerMove = e => UpdateHover(e, sectors, size, maxR),
            OnPointerLeave = _ => _hoveredSector.Value = -1,
            OnPointerDown = e => SelectAt(e, model, sectors, size, maxR),
        };

        // Cardinal compass labels overlay
        var compassLayer = new Div { Class = "pointer-events-none absolute inset-0 select-none" };
        float cx = size * 0.5f;
        float cy = size * 0.5f;
        float labelR = maxR + 15f;
        int compassStep = sectors >= 16 ? sectors / 8 : Math.Max(1, sectors / 4);
        for (int s = 0; s < sectors; s += compassStep)
        {
            double rad = (s * 360.0 / sectors - 90.0) * Math.PI / 180.0;
            float lx = cx + labelR * (float)Math.Cos(rad);
            float ly = cy + labelR * (float)Math.Sin(rad);
            bool isCardinal = s == 0 || (sectors % 4 == 0 && s % (sectors / 4) == 0);
            compassLayer.Children.Add(new UIText(WindRoseModel.DirectionLabel(s, sectors))
            {
                Class = AdvChartParts.Cn(
                    "absolute text-center leading-none",
                    isCardinal ? "text-[11px] font-semibold text-foreground" : "text-[10px] text-muted"),
                Style = string.Format(CultureInfo.InvariantCulture, "left: {0:0.##}px; top: {1:0.##}px; width: 28px;", lx - 14f, ly - 6f),
            });
        }

        // Hover / selection tooltip
        Node? tipContent = null;
        if (focus >= 0 && !model.IsEmpty)
        {
            var sec = model.GetSector(focus);
            string totalText = isPercent
                ? $"{sec.Share * 100:0.#}%"
                : sec.Total.ToString("0.#", CultureInfo.CurrentCulture);
            var lines = new NodeList
            {
                new Div
                {
                    Class = "flex items-center justify-between gap-4 text-xs mb-0.5",
                    Children =
                    [
                        new UIText($"{sec.Label} ({sec.Direction:0.#}°)") { Class = "font-semibold text-foreground" },
                        new UIText(totalText) { Class = "font-semibold tabular-nums text-accent" },
                    ],
                },
            };
            for (int b = bins.Length - 1; b >= 0; b--)
            {
                double val = model.Display[focus * bins.Length + b];
                if (val <= 0) continue;
                string vStr = isPercent ? $"{val:0.#}%" : val.ToString("0.#", CultureInfo.CurrentCulture);
                lines.Add(new Div
                {
                    Class = "flex items-center justify-between gap-3 text-[11px]",
                    Children =
                    [
                        new Div
                        {
                            Class = "flex items-center gap-1.5",
                            Children =
                            [
                                new Div { Class = "size-2 rounded-[2px] shrink-0", Style = "background-color: " + AdvChartParts.CssColor(binColors[b]) + ";" },
                                new UIText(bins[b].Label ?? "") { Class = "text-muted" },
                            ],
                        },
                        new UIText(vStr) { Class = "font-medium tabular-nums text-foreground" },
                    ],
                });
            }
            tipContent = new Div { Class = "flex flex-col gap-0.5 min-w-[132px]", Children = lines };
        }

        var children = new NodeList(2);
        if (!string.IsNullOrEmpty(Title) || !string.IsNullOrEmpty(Description))
        {
            var header = new Div { Class = "flex items-baseline justify-between gap-4 mb-2" };
            var tb = new Div { Class = "flex flex-col gap-0.5" };
            if (!string.IsNullOrEmpty(Title)) tb.Children.Add(new UIText(Title) { Class = "text-sm font-semibold text-foreground" });
            if (!string.IsNullOrEmpty(Description)) tb.Children.Add(new UIText(Description) { Class = "text-xs text-muted" });
            header.Children.Add(tb);
            if (model.Calm > 0)
            {
                string calmStr = isPercent ? $"Calm {model.CalmDisplay:0.#}%" : $"Calm {model.Calm:0.#}";
                header.Children.Add(new UIText(calmStr) { Class = "text-xs text-muted tabular-nums" });
            }
            children.Add(header);
        }

        var bodyRow = new Div { Class = "flex flex-wrap items-center gap-5" };
        bodyRow.Children.Add(new Div
        {
            Class = "relative",
            Style = string.Format(CultureInfo.InvariantCulture, "width: {0:0.##}px; height: {1:0.##}px;", size, size),
            Children =
            [
                surface,
                compassLayer,
                new ArcChartTooltip
                {
                    Open = tipContent is not null,
                    TargetX = size * 0.5,
                    TargetY = 6.0,
                    CenterX = true,
                    CenterY = false,
                    Content = tipContent,
                },
            ],
        });

        if (ShowLegend && bins.Length > 0)
        {
            var legend = new Div { Class = "flex flex-col gap-1.5 min-w-[140px]" };
            legend.Children.Add(new UIText($"Wind speed ({Unit})") { Class = "text-[11px] font-semibold uppercase tracking-wide text-muted mb-0.5" });
            for (int b = 0; b < bins.Length; b++)
            {
                int captured = b;
                bool isHidden = hiddenBins.Contains(b);
                var pill = new UIButton
                {
                    Class = AdvChartParts.Cn(
                        "flex items-center justify-between gap-3 rounded-control border px-2.5 py-1 text-xs transition-colors cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
                        isHidden
                            ? "border-border-subtle bg-transparent text-muted opacity-50"
                            : "border-border bg-surface-muted/60 text-foreground hover:bg-surface-muted"),
                    OnClick = _ => ToggleBin(captured),
                    Children =
                    [
                        new Div
                        {
                            Class = "flex items-center gap-2",
                            Children =
                            [
                                new Div { Class = "size-2.5 rounded-[2px] shrink-0", Style = "background-color: " + AdvChartParts.CssColor(binColors[b]) + ";" },
                                new UIText(bins[b].Label ?? "") { Class = "font-medium tabular-nums" },
                            ],
                        },
                        new UIText(isPercent && model.Total > 0 ? $"{model.BinTotals[b] / model.Total * 100:0.#}%" : model.BinTotals[b].ToString("0.#", CultureInfo.CurrentCulture))
                        {
                            Class = "text-secondary tabular-nums",
                        },
                    ],
                };
                pill.Attributes["type"] = "button";
                pill.Attributes["aria-pressed"] = isHidden ? "false" : "true";
                legend.Children.Add(pill);
            }
            bodyRow.Children.Add(legend);
        }

        children.Add(bodyRow);

        return AdvChartParts.Style(
            new Div { Children = children },
            "arc-wind-rose-chart",
            "inline-flex flex-col rounded-panel border border-border bg-surface p-4 shadow-resting",
            Class,
            Rest);
    }

    private void ToggleBin(int binIndex)
    {
        var next = new HashSet<int>(_hiddenBins.Peek());
        if (!next.Add(binIndex)) next.Remove(binIndex);
        _hiddenBins.Value = next;
    }

    private int HitSector(PointerEvent e, int sectors, float size, float maxR)
    {
        if (_surfaceRef.Current is not { } el) return -1;
        var rect = el.BoundingRect;
        if (!rect.IsFinite || rect.Width <= 0f) rect = el.GetBoundingClientRect();
        float dx = (e.Position.X - rect.Left) - size * 0.5f;
        float dy = (e.Position.Y - rect.Top) - size * 0.5f;
        float dist = MathF.Sqrt(dx * dx + dy * dy);
        if (dist > maxR + 12f || dist < 4f) return -1;
        double deg = (Math.Atan2(dy, dx) * 180.0 / Math.PI + 90.0 + 360.0) % 360.0;
        return WindRoseBinning.SectorOf(deg, sectors);
    }

    private void UpdateHover(PointerEvent e, int sectors, float size, float maxR)
    {
        _hoveredSector.Value = HitSector(e, sectors, size, maxR);
    }

    private void SelectAt(PointerEvent e, WindRoseModel model, int sectors, float size, float maxR)
    {
        int s = HitSector(e, sectors, size, maxR);
        if (s < 0)
        {
            _selectedSector.Value = -1;
            OnSectorSelected?.Invoke(null);
            return;
        }
        bool same = _selectedSector.Peek() == s;
        _selectedSector.Value = same ? -1 : s;
        OnSectorSelected?.Invoke(same ? null : model.GetSector(s));
    }

    private static WindRoseBin[] ResolveBins(IReadOnlyList<WindRoseBin>? explicitBins, IReadOnlyList<WindRoseRow>? rows, string unit)
    {
        if (explicitBins is { Count: > 0 })
        {
            var resolved = new WindRoseBin[explicitBins.Count];
            for (int i = 0; i < explicitBins.Count; i++)
            {
                var b = explicitBins[i];
                string label = !string.IsNullOrEmpty(b.Label)
                    ? b.Label
                    : (i + 1 < explicitBins.Count
                        ? $"{b.Minimum:0.#}–{explicitBins[i + 1].Minimum:0.#} {unit}"
                        : $"≥{b.Minimum:0.#} {unit}");
                resolved[i] = b with { Label = label };
            }
            return resolved;
        }

        int inferred = 0;
        if (rows is not null)
        {
            for (int i = 0; i < rows.Count; i++)
            {
                if (rows[i].Values is { Count: > 0 } vals && vals.Count > inferred) inferred = vals.Count;
            }
        }
        var mins = WindRoseBinning.DefaultBinMinimums;
        int count = inferred > 0 ? inferred : mins.Count;
        var result = new WindRoseBin[count];
        for (int i = 0; i < count; i++)
        {
            double lo = i < mins.Count ? mins[i] : mins[^1] + (i - mins.Count + 1) * 2;
            string label = i + 1 < count
                ? $"{lo:0.#}–{(i + 1 < mins.Count ? mins[i + 1] : lo + 2):0.#} {unit}"
                : $"≥{lo:0.#} {unit}";
            result[i] = new WindRoseBin(lo, label);
        }
        return result;
    }

    private static Color[] BuildBinColors(ArcDesignTokens tokens, WindRoseBin[] bins)
    {
        var colors = new Color[bins.Length];
        for (int i = 0; i < bins.Length; i++)
        {
            if (bins[i].Color is { } explicitColor)
            {
                colors[i] = explicitColor;
                continue;
            }
            double t = bins.Length <= 1 ? 0.8 : (double)i / (bins.Length - 1);
            // Perceptual ramp from calm cool Series1 -> Series2 -> Series3 -> strong Series4
            colors[i] = t < 0.34
                ? ArcColor.LerpOklab(ArcColor.LerpOklab(tokens.SurfaceMuted, tokens.Series1, 0.45), tokens.Series1, t / 0.34)
                : t < 0.67
                    ? ArcColor.LerpOklab(tokens.Series1, tokens.Series2, (t - 0.34) / 0.33)
                    : ArcColor.LerpOklab(tokens.Series3, tokens.Series4, (t - 0.67) / 0.33);
        }
        return colors;
    }

    private static void DrawWindRose(
        DrawingContext dc,
        Rect bounds,
        WindRoseModel model,
        Color[] binColors,
        ArcDesignTokens tokens,
        float maxR,
        float calmR,
        int focusSector)
    {
        if (bounds.Width <= 0 || bounds.Height <= 0) return;

        float cx = bounds.Left + bounds.Width * 0.5f;
        float cy = bounds.Top + bounds.Height * 0.5f;
        var center = new Point(cx, cy);
        float spanR = MathF.Max(1f, maxR - calmR);

        // Concentric radial guide rings
        var ringStroke = new Stroke(1f);
        int ringCount = Math.Clamp((int)Math.Round(model.Maximum / Math.Max(1e-9, model.Step)), 1, 8);
        for (int r = 1; r <= ringCount; r++)
        {
            float rad = calmR + spanR * ((float)r / ringCount);
            var pb = new PathBuilder();
            pb.AddCircle(center, rad);
            dc.StrokePath(pb.ToPath(), tokens.BorderSubtle, ringStroke);
        }

        // Direction spokes
        int spokeStep = Math.Max(1, model.SectorCount / 8);
        for (int s = 0; s < model.SectorCount; s += spokeStep)
        {
            double rad = (s * 360.0 / model.SectorCount - 90.0) * Math.PI / 180.0;
            var outer = new Point(cx + maxR * (float)Math.Cos(rad), cy + maxR * (float)Math.Sin(rad));
            var inner = new Point(cx + calmR * (float)Math.Cos(rad), cy + calmR * (float)Math.Sin(rad));
            dc.DrawLine(inner, outer, tokens.BorderSubtle, ringStroke);
        }

        if (model.IsEmpty) return;

        // Stacked petals per sector
        double sectorRad = Math.PI * 2.0 / model.SectorCount;
        double petalHalf = sectorRad * 0.42;

        for (int s = 0; s < model.SectorCount; s++)
        {
            double mid = s * sectorRad - Math.PI * 0.5;
            double a0 = mid - petalHalf;
            double a1 = mid + petalHalf;
            bool isFocused = focusSector == s;
            bool dimmed = focusSector >= 0 && !isFocused;

            double prevVal = 0;
            for (int b = 0; b < model.BinCount; b++)
            {
                double topVal = model.Top[s * model.BinCount + b];
                if (topVal - prevVal <= 1e-9) { prevVal = topVal; continue; }

                float r0 = calmR + spanR * (float)Math.Clamp(prevVal / model.Maximum, 0.0, 1.0);
                float r1 = calmR + spanR * (float)Math.Clamp(topVal / model.Maximum, 0.0, 1.0);
                prevVal = topVal;

                Color fill = dimmed ? AdvChartParts.WithAlpha(binColors[b], 0.25f) : binColors[b];
                var wedge = BuildPetalBand(center, r0, r1, a0, a1);
                dc.FillPath(wedge, fill);
                dc.StrokePath(wedge, tokens.Surface, new Stroke(isFocused ? 1.25f : 0.75f));
            }
        }

        // Center calm disc
        dc.FillCircle(center, calmR, tokens.Surface);
        var calmRing = new PathBuilder();
        calmRing.AddCircle(center, calmR);
        dc.StrokePath(calmRing.ToPath(), tokens.Border, ringStroke);
    }

    private static VectorPath BuildPetalBand(Point center, float r0, float r1, double a0, double a1)
    {
        const int segs = 8;
        var pb = new PathBuilder();
        for (int i = 0; i <= segs; i++)
        {
            double a = a0 + (a1 - a0) * i / segs;
            float x = center.X + r1 * (float)Math.Cos(a);
            float y = center.Y + r1 * (float)Math.Sin(a);
            if (i == 0) pb.MoveTo(x, y); else pb.LineTo(x, y);
        }
        for (int i = segs; i >= 0; i--)
        {
            double a = a0 + (a1 - a0) * i / segs;
            float x = center.X + r0 * (float)Math.Cos(a);
            float y = center.Y + r0 * (float)Math.Sin(a);
            pb.LineTo(x, y);
        }
        pb.Close();
        return pb.ToPath();
    }
}
