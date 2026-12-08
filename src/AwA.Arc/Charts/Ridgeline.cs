using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.UI;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc;

/// <summary>One distribution series of a <see cref="Ridgeline"/> plot.</summary>
public sealed record RidgelineSeries(string Id, string Label, IReadOnlyList<double> Values, Color? Color = null);

/// <summary>Distribution statistics and Gaussian KDE sampler for <see cref="Ridgeline"/>.</summary>
public sealed class RidgelineStats
{
    public double[] Sorted { get; init; } = Array.Empty<double>();
    public int Count { get; init; }
    public double Min { get; init; }
    public double Max { get; init; }
    public double Q1 { get; init; }
    public double Median { get; init; }
    public double Q3 { get; init; }

    public static RidgelineStats Of(IReadOnlyList<double>? values)
    {
        if (values is null || values.Count == 0)
        {
            return new RidgelineStats();
        }
        var sorted = values.Where(double.IsFinite).OrderBy(v => v).ToArray();
        return new RidgelineStats
        {
            Sorted = sorted,
            Count = sorted.Length,
            Min = sorted.Length > 0 ? sorted[0] : 0,
            Max = sorted.Length > 0 ? sorted[^1] : 0,
            Q1 = Quantile(sorted, 0.25),
            Median = Quantile(sorted, 0.5),
            Q3 = Quantile(sorted, 0.75),
        };
    }

    public static double Quantile(double[] sorted, double q)
    {
        if (sorted.Length == 0) return 0;
        double at = (sorted.Length - 1) * Math.Clamp(q, 0.0, 1.0);
        int low = (int)Math.Floor(at);
        int high = (int)Math.Ceiling(at);
        return sorted[low] + (sorted[high] - sorted[low]) * (at - low);
    }

    /// <summary>Silverman's rule of thumb: 0.9 * min(sd, IQR/1.34) * n^(-0.2).</summary>
    public double SilvermanBandwidth()
    {
        if (Count < 2) return 1.0;
        double mean = 0;
        for (int i = 0; i < Count; i++) mean += Sorted[i];
        mean /= Count;
        double sumSq = 0;
        for (int i = 0; i < Count; i++)
        {
            double d = Sorted[i] - mean;
            sumSq += d * d;
        }
        double sd = Math.Sqrt(sumSq / (Count - 1));
        double iqr = (Q3 - Q1) / 1.34;
        double spread = Math.Min(sd, iqr > 0 ? iqr : sd);
        return Math.Max(1e-6, 0.9 * (spread > 0 ? spread : 1.0) * Math.Pow(Count, -0.2));
    }

    public double FractionAtOrBelow(double value)
    {
        if (Count == 0) return 0;
        int c = 0;
        for (int i = 0; i < Sorted.Length; i++)
        {
            if (Sorted[i] <= value) c++;
            else break;
        }
        return (double)c / Count;
    }

    public void SampleDensity(double lo, double hi, double bandwidth, double[] xs, double[] ys)
    {
        int samples = xs.Length;
        double bw = Math.Max(1e-6, bandwidth);
        double norm = 1.0 / (Math.Max(1, Count) * bw * Math.Sqrt(2.0 * Math.PI));
        var sorted = Sorted;
        for (int i = 0; i < samples; i++)
        {
            double x = samples <= 1 ? lo : lo + (hi - lo) * i / (samples - 1);
            double sum = 0.0;
            int from = LowerBound(sorted, x - 5.0 * bw);
            for (int k = from; k < sorted.Length; k++)
            {
                double u = (x - sorted[k]) / bw;
                if (u <= -5.0) break;
                if (u < 5.0)
                {
                    sum += Math.Exp(-0.5 * u * u);
                }
            }
            xs[i] = x;
            ys[i] = Count > 0 ? sum * norm : 0.0;
        }
    }

    private static int LowerBound(double[] sorted, double x)
    {
        int lo = 0, hi = sorted.Length;
        while (lo < hi)
        {
            int mid = (lo + hi) >> 1;
            if (sorted[mid] < x) lo = mid + 1;
            else hi = mid;
        }
        return lo;
    }
}

/// <summary>
/// Overlapping Gaussian kernel-density ridgeline (joyplot) chart with Silverman bandwidth estimation,
/// quartile / median guides, hover ridge lifting, and interactive click isolation.
/// </summary>
public sealed partial class Ridgeline : Component
{
    private const int Samples = 96;
    private const float LabelColW = 92f;
    private const float PadRight = 14f;
    private const float PadTop = 26f;
    private const float PadBottom = 20f;

    private readonly State<string?> _hoveredId = new((string?)null);
    private readonly State<string?> _activeId = new((string?)null);
    private readonly Ref<Element> _surfaceRef = new();

    public string? Title { get; set; }
    public string? Description { get; set; }
    public IReadOnlyList<RidgelineSeries> Series { get; set; } = Array.Empty<RidgelineSeries>();
    public double Overlap { get; set; } = 1.65;
    public double? Bandwidth { get; set; }
    public bool ShowMedian { get; set; } = true;
    public float Width { get; set; } = 500f;
    public float Height { get; set; } = 260f;
    public Func<double, string>? FormatValue { get; set; }
    public Action<string?, RidgelineSeries?>? OnActiveChanged { get; set; }
    public string? Class { get; set; }
    public AttributeDictionary? Rest { get; set; }

    protected override Node Build()
    {
        var tokens = ArcThemeManager.Tokens;
        var list = Series ?? Array.Empty<RidgelineSeries>();
        float width = MathF.Max(220f, Width);
        float height = MathF.Max(140f, Height);
        double overlap = Math.Clamp(Overlap, 0.8, 3.2);
        string? activeId = _activeId.Value;
        string? hoveredId = _hoveredId.Value;
        string? focusId = hoveredId ?? activeId;

        var stats = new RidgelineStats[list.Count];
        double globalLo = double.PositiveInfinity;
        double globalHi = double.NegativeInfinity;
        double bwSum = 0;
        int bwCount = 0;
        for (int i = 0; i < list.Count; i++)
        {
            var s = RidgelineStats.Of(list[i].Values);
            stats[i] = s;
            if (s.Count > 0)
            {
                if (s.Min < globalLo) globalLo = s.Min;
                if (s.Max > globalHi) globalHi = s.Max;
                bwSum += s.SilvermanBandwidth();
                bwCount++;
            }
        }

        double bw = Bandwidth is > 0 && double.IsFinite(Bandwidth.Value)
            ? Bandwidth.Value
            : (bwCount > 0 ? bwSum / bwCount : 1.0);

        if (!double.IsFinite(globalLo) || !double.IsFinite(globalHi))
        {
            globalLo = 0;
            globalHi = 100;
        }
        else
        {
            double pad = Math.Max(bw * 2.5, (globalHi - globalLo) * 0.06);
            globalLo -= pad;
            globalHi += pad;
            if (Math.Abs(globalHi - globalLo) < 1e-6) globalHi = globalLo + 1.0;
        }

        var densities = new double[list.Count][];
        double[] xs = new double[Samples];
        double maxDensity = 1e-9;
        for (int i = 0; i < list.Count; i++)
        {
            var ys = new double[Samples];
            stats[i].SampleDensity(globalLo, globalHi, bw, xs, ys);
            densities[i] = ys;
            for (int k = 0; k < Samples; k++)
            {
                if (ys[k] > maxDensity) maxDensity = ys[k];
            }
        }

        Color[] palette = [tokens.Series1, tokens.Series2, tokens.Series3, tokens.Series4];
        bool showMedian = ShowMedian;

        var surface = new PaintSurface((dc, bounds) => DrawRidges(
            dc, bounds, list, stats, densities, maxDensity, globalLo, globalHi,
            palette, tokens, overlap, showMedian, focusId))
        {
            Ref = _surfaceRef,
            Width = width,
            Height = height,
            Style = string.Format(CultureInfo.InvariantCulture, "width: {0:0.##}px; height: {1:0.##}px;", width, height),
            Class = "block cursor-pointer",
            OnPointerMove = e => UpdateHover(e, list, height),
            OnPointerLeave = _ => _hoveredId.Value = null,
            OnPointerDown = e => ToggleActive(e, list, height),
        };

        // Row labels overlay on the left
        var labelOverlay = new Div
        {
            Class = "pointer-events-none absolute left-0 top-0 bottom-0",
            Style = string.Format(CultureInfo.InvariantCulture, "width: {0:0.##}px;", LabelColW - 8f),
        };
        float plotH = MathF.Max(1f, height - PadTop - PadBottom);
        float rowStep = list.Count > 0 ? plotH / list.Count : plotH;
        for (int i = 0; i < list.Count; i++)
        {
            float baseY = PadTop + (i + 1) * rowStep;
            bool isFocused = string.Equals(list[i].Id, focusId, StringComparison.Ordinal);
            labelOverlay.Children.Add(new UIText(list[i].Label)
            {
                Class = ArcParts.Cn(
                    "absolute right-0 text-right text-xs truncate transition-colors",
                    isFocused ? "text-foreground font-semibold" : "text-muted"),
                Style = string.Format(CultureInfo.InvariantCulture, "top: {0:0.##}px; width: {1:0.##}px;", baseY - 14f, LabelColW - 10f),
            });
        }

        // Hover tooltip
        Node? tipContent = null;
        double tipX = width * 0.5;
        double tipY = 8.0;
        if (focusId is not null)
        {
            int idx = -1;
            for (int i = 0; i < list.Count; i++)
            {
                if (string.Equals(list[i].Id, focusId, StringComparison.Ordinal)) { idx = i; break; }
            }
            if (idx >= 0)
            {
                var s = stats[idx];
                string Fmt(double v) => FormatValue is not null ? FormatValue(v) : v.ToString("0.##", CultureInfo.CurrentCulture);
                tipX = LabelColW + (width - LabelColW - PadRight) * 0.5;
                tipY = Math.Max(4.0, PadTop + idx * rowStep - 24.0);
                var c = list[idx].Color ?? palette[idx % palette.Length];
                tipContent = new Div
                {
                    Class = "flex flex-col gap-0.5 text-xs whitespace-nowrap",
                    Children =
                    [
                        new Div
                        {
                            Class = "flex items-center gap-1.5",
                            Children =
                            [
                                new Div { Class = "size-2 rounded-pill shrink-0", Style = "background-color: " + Oklch.ToCssHex(c) + ";" },
                                new UIText(list[idx].Label) { Class = "font-semibold text-foreground" },
                                new UIText($"n={s.Count}") { Class = "text-muted tabular-nums" },
                            ],
                        },
                        new UIText($"Median {Fmt(s.Median)} · IQR {Fmt(s.Q1)}–{Fmt(s.Q3)}")
                        {
                            Class = "text-[11px] text-secondary tabular-nums",
                        },
                    ],
                };
            }
        }

        var children = new NodeList(3);
        if (!string.IsNullOrEmpty(Title) || !string.IsNullOrEmpty(Description))
        {
            var header = new Div { Class = "flex flex-col gap-0.5 mb-2" };
            if (!string.IsNullOrEmpty(Title)) header.Children.Add(new UIText(Title) { Class = "text-sm font-semibold text-foreground" });
            if (!string.IsNullOrEmpty(Description)) header.Children.Add(new UIText(Description) { Class = "text-xs text-muted" });
            children.Add(header);
        }

        children.Add(new Div
        {
            Class = "relative",
            Style = string.Format(CultureInfo.InvariantCulture, "width: {0:0.##}px; height: {1:0.##}px;", width, height),
            Children =
            [
                surface,
                labelOverlay,
                new ArcChartTooltip
                {
                    Open = tipContent is not null,
                    TargetX = tipX,
                    TargetY = tipY,
                    CenterX = true,
                    CenterY = false,
                    Content = tipContent,
                },
            ],
        });

        // X-axis tick summary
        string FmtTick(double v) => FormatValue is not null ? FormatValue(v) : v.ToString("0.#", CultureInfo.CurrentCulture);
        var ticks = new Div
        {
            Class = "flex items-center justify-between mt-1 text-[11px] text-muted tabular-nums",
            Style = string.Format(CultureInfo.InvariantCulture, "width: {0:0.##}px; padding-left: {1:0.##}px; padding-right: {2:0.##}px;", width, LabelColW, PadRight),
            Children =
            [
                new UIText(FmtTick(globalLo)),
                new UIText(FmtTick((globalLo + globalHi) * 0.5)),
                new UIText(FmtTick(globalHi)),
            ],
        };
        children.Add(ticks);

        return ArcParts.Style(
            new Div { Children = children },
            "arc-ridgeline",
            "inline-flex flex-col rounded-panel border border-border bg-surface p-4 shadow-resting",
            Class,
            Rest);
    }

    private int HitRow(PointerEvent e, int count, float height)
    {
        if (count <= 0 || _surfaceRef.Current is not { } el) return -1;
        var rect = el.BoundingRect;
        if (!rect.IsFinite || rect.Height <= 0f) rect = el.GetBoundingClientRect();
        float ly = e.Position.Y - rect.Top - PadTop;
        float plotH = MathF.Max(1f, height - PadTop - PadBottom);
        if (ly < 0 || ly > plotH) return -1;
        return Math.Clamp((int)(ly / (plotH / count)), 0, count - 1);
    }

    private void UpdateHover(PointerEvent e, IReadOnlyList<RidgelineSeries> list, float height)
    {
        int row = HitRow(e, list.Count, height);
        _hoveredId.Value = row >= 0 ? list[row].Id : null;
    }

    private void ToggleActive(PointerEvent e, IReadOnlyList<RidgelineSeries> list, float height)
    {
        int row = HitRow(e, list.Count, height);
        if (row < 0)
        {
            _activeId.Value = null;
            OnActiveChanged?.Invoke(null, null);
            return;
        }
        var target = list[row];
        bool same = string.Equals(_activeId.Peek(), target.Id, StringComparison.Ordinal);
        _activeId.Value = same ? null : target.Id;
        OnActiveChanged?.Invoke(same ? null : target.Id, same ? null : target);
    }

    private static void DrawRidges(
        DrawingContext dc,
        Rect bounds,
        IReadOnlyList<RidgelineSeries> list,
        RidgelineStats[] stats,
        double[][] densities,
        double maxDensity,
        double lo,
        double hi,
        Color[] palette,
        ArcDesignTokens tokens,
        double overlap,
        bool showMedian,
        string? focusId)
    {
        if (bounds.Width <= 0 || bounds.Height <= 0 || list.Count == 0) return;

        float left = bounds.Left + LabelColW;
        float right = bounds.Right - PadRight;
        float top = bounds.Top + PadTop;
        float bottom = bounds.Bottom - PadBottom;
        float plotW = MathF.Max(1f, right - left);
        float plotH = MathF.Max(1f, bottom - top);
        float rowStep = plotH / list.Count;
        float ridgeH = rowStep * (float)overlap;

        for (int i = 0; i < list.Count; i++)
        {
            float baseY = top + (i + 1) * rowStep;
            Color color = list[i].Color ?? palette[i % palette.Length];
            bool isFocused = focusId is not null && string.Equals(list[i].Id, focusId, StringComparison.Ordinal);
            bool dimmed = focusId is not null && !isFocused;

            var ys = densities[i];
            var fillPath = new PathBuilder();
            var strokePath = new PathBuilder();
            for (int k = 0; k < Samples; k++)
            {
                float x = left + plotW * ((float)k / (Samples - 1));
                float h = (float)(ys[k] / maxDensity) * ridgeH;
                float y = baseY - h;
                if (k == 0)
                {
                    fillPath.MoveTo(x, baseY);
                    fillPath.LineTo(x, y);
                    strokePath.MoveTo(x, y);
                }
                else
                {
                    fillPath.LineTo(x, y);
                    strokePath.LineTo(x, y);
                }
            }
            fillPath.LineTo(right, baseY);
            fillPath.Close();

            // Opaque surface mask underneath so higher ridges cleanly occlude lower ones
            var maskFill = ArcColor.LerpOklab(tokens.Surface, color, dimmed ? 0.14 : (isFocused ? 0.36 : 0.24));
            dc.FillPath(fillPath.ToPath(), maskFill);
            dc.DrawLine(new Point(left, baseY), new Point(right, baseY), tokens.BorderSubtle, new Stroke(1f));
            dc.StrokePath(
                strokePath.ToPath(),
                dimmed ? ArcColor.WithOpacity(color, 0.4) : color,
                new Stroke(isFocused ? 2.4f : 1.75f, StrokeCap.Round, StrokeJoin.Round));

            if (showMedian && stats[i].Count > 0)
            {
                float mt = (float)Math.Clamp((stats[i].Median - lo) / (hi - lo), 0.0, 1.0);
                int sampleIdx = Math.Clamp((int)MathF.Round(mt * (Samples - 1)), 0, Samples - 1);
                float mx = left + mt * plotW;
                float my = baseY - (float)(ys[sampleIdx] / maxDensity) * ridgeH;
                dc.DrawLine(new Point(mx, my), new Point(mx, baseY), dimmed ? ArcColor.WithOpacity(color, 0.3) : color, new Stroke(1.25f));
            }
        }
    }
}
