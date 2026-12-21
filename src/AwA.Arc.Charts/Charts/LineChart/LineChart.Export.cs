using System;
using System.Globalization;
using System.Text;
using AwAUI;

namespace AwA.Arc;

public sealed partial class LineChart : IChartExportable
{
    public string ExportSvg(int width = 0, int height = 0)
    {
        var tokens = ArcThemeManager.PeekTokens();
        var series = Series ?? Array.Empty<LineSeries>();
        float pad = 20f;
        float headerH = !string.IsNullOrEmpty(Title) ? 24f : 0f;
        float legH = ShowLegend && series.Count > 0 ? 22f : 0f;
        float defaultW = Width > 0f ? Width : 600f;
        float defaultH = pad * 2f + headerH + legH + MathF.Max(140f, Height);
        var (w, h) = ArcChartExporter.ResolveSize(width, height, defaultW, defaultH);

        var svg = new ChartSvgWriter(w, h, !string.IsNullOrEmpty(Label) ? Label : (Title ?? "Line chart"), tokens.Surface, tokens.Border);
        if (!string.IsNullOrEmpty(Title)) svg.Text(pad, pad + 13f, Title, 13f, tokens.Foreground, "start", 600);
        if (ShowLegend && series.Count > 0)
        {
            float lx = pad;
            float ly = pad + headerH + 8f;
            for (int s = 0; s < series.Count; s++)
            {
                Color col = ResolveSeriesColor(series[s], s, tokens);
                svg.Line(lx, ly - 3f, lx + 12f, ly - 3f, col, 2.2f, series[s].IsDashed ? "4 3" : null, roundCap: true);
                svg.Text(lx + 16f, ly + 1f, series[s].Name, 10f, tokens.TextSecondary);
                lx += 28f + series[s].Name.Length * 5.8f;
            }
        }

        int maxPts = 0;
        double minVal = YMinimum ?? double.PositiveInfinity;
        double maxVal = YMaximum ?? double.NegativeInfinity;
        for (int s = 0; s < series.Count; s++)
        {
            var vals = series[s].Values;
            if (vals is null) continue;
            if (vals.Count > maxPts) maxPts = vals.Count;
            for (int i = 0; i < vals.Count; i++)
            {
                double v = vals[i];
                if (!double.IsFinite(v)) continue;
                if (!YMinimum.HasValue && v < minVal) minVal = v;
                if (!YMaximum.HasValue && v > maxVal) maxVal = v;
            }
        }
        if (maxPts == 0 || !double.IsFinite(maxVal))
        {
            svg.Text(w * 0.5f, h * 0.5f, EmptyLabel, 13f, tokens.TextMuted, "middle");
            return svg.ToString();
        }
        if (!YMinimum.HasValue) minVal = Math.Min(0.0, double.IsFinite(minVal) ? minVal : 0.0);
        if (maxVal <= minVal) maxVal = minVal + 1.0;

        float yGutter = ShowYAxis ? 44f : 0f;
        float xAxisH = ShowXAxis ? 22f : 0f;
        float plotL = pad;
        float plotT = pad + headerH + legH + 8f;
        float plotW = MathF.Max(40f, w - pad * 2f - yGutter);
        float plotH = MathF.Max(40f, h - plotT - pad - xAxisH);

        if (ShowGrid)
        {
            for (int g = 0; g <= 4; g++)
            {
                float frac = g / 4f;
                float gy = plotT + plotH - frac * plotH;
                double gv = minVal + (maxVal - minVal) * frac;
                svg.Line(plotL, gy, plotL + plotW, gy, tokens.BorderSubtle, 1f);
                if (ShowYAxis)
                {
                    svg.Text(plotL + plotW + 8f, gy + 3.5f, TickFormatter is not null ? TickFormatter(gv) : gv.ToString("0.#", CultureInfo.InvariantCulture), 9.5f, tokens.TextMuted, "start", tabular: true);
                }
            }
        }

        for (int s = 0; s < series.Count; s++)
        {
            var vals = series[s].Values;
            if (vals is null || vals.Count == 0) continue;
            Color col = ResolveSeriesColor(series[s], s, tokens);
            var lineD = new StringBuilder();
            var areaD = new StringBuilder();
            float firstX = plotL, lastX = plotL;
            for (int i = 0; i < vals.Count; i++)
            {
                float fx = vals.Count > 1 ? plotL + (float)i / (vals.Count - 1) * plotW : plotL + plotW * 0.5f;
                float fy = plotT + plotH - (float)Math.Clamp((vals[i] - minVal) / (maxVal - minVal), 0.0, 1.0) * plotH;
                if (i == 0)
                {
                    firstX = fx;
                    lineD.Append(string.Create(CultureInfo.InvariantCulture, $"M {fx:0.##} {fy:0.##}"));
                    areaD.Append(string.Create(CultureInfo.InvariantCulture, $"M {fx:0.##} {plotT + plotH:0.##} L {fx:0.##} {fy:0.##}"));
                }
                else
                {
                    lineD.Append(string.Create(CultureInfo.InvariantCulture, $" L {fx:0.##} {fy:0.##}"));
                    areaD.Append(string.Create(CultureInfo.InvariantCulture, $" L {fx:0.##} {fy:0.##}"));
                }
                lastX = fx;
            }
            bool wantArea = series[s].HasArea ?? (ShowArea && !series[s].IsDashed);
            if (wantArea && vals.Count > 1)
            {
                areaD.Append(string.Create(CultureInfo.InvariantCulture, $" L {lastX:0.##} {plotT + plotH:0.##} Z"));
                string gradId = $"lc-area-{s}";
                svg.AddLinearGradient(gradId, 0f, 0f, 0f, 100f, [(0f, Oklch.WithAlpha(col, 0.22)), (1f, Oklch.WithAlpha(col, 0.0))]);
                svg.PathUrlFill(areaD.ToString(), gradId);
            }
            svg.Path(lineD.ToString(), null, col, series[s].IsDashed ? 1.75f : 2.1f, series[s].IsDashed ? "4 5" : null, roundCap: true);
            if (ShowDots)
            {
                for (int i = 0; i < vals.Count; i++)
                {
                    float fx = vals.Count > 1 ? plotL + (float)i / (vals.Count - 1) * plotW : plotL + plotW * 0.5f;
                    float fy = plotT + plotH - (float)Math.Clamp((vals[i] - minVal) / (maxVal - minVal), 0.0, 1.0) * plotH;
                    svg.Circle(fx, fy, 3f, col, tokens.Surface, 1.2f);
                }
            }
        }

        if (ShowXAxis && Labels is { Count: > 0 } lbls)
        {
            int step = Math.Max(1, lbls.Count / 6);
            for (int i = 0; i < lbls.Count; i += step)
            {
                float fx = lbls.Count > 1 ? plotL + (float)i / (lbls.Count - 1) * plotW : plotL + plotW * 0.5f;
                svg.Text(fx, plotT + plotH + 15f, lbls[i], 9.5f, tokens.TextMuted, i == 0 ? "start" : "middle");
            }
        }
        return svg.ToString();
    }

    public byte[] ExportPng(int width = 0, int height = 0)
    {
        var tokens = ArcThemeManager.PeekTokens();
        var series = Series ?? Array.Empty<LineSeries>();
        float pad = 20f;
        float headerH = !string.IsNullOrEmpty(Title) ? 22f : 0f;
        float legH = ShowLegend && series.Count > 0 ? 20f : 0f;
        float defaultW = Width > 0f ? Width : 600f;
        float defaultH = pad * 2f + headerH + legH + MathF.Max(140f, Height);
        var (w, h) = ArcChartExporter.ResolveSize(width, height, defaultW, defaultH);

        var canvas = new ChartPngRasterizer(w, h, tokens.Surface);
        canvas.StrokeRoundedRect(0.5f, 0.5f, w - 1f, h - 1f, 8f, 1f, tokens.Border);
        if (!string.IsNullOrEmpty(Title)) canvas.DrawText(Title, pad, pad, tokens.Foreground);

        int maxPts = 0;
        double minVal = YMinimum ?? double.PositiveInfinity;
        double maxVal = YMaximum ?? double.NegativeInfinity;
        for (int s = 0; s < series.Count; s++)
        {
            var vals = series[s].Values;
            if (vals is null) continue;
            if (vals.Count > maxPts) maxPts = vals.Count;
            for (int i = 0; i < vals.Count; i++)
            {
                double v = vals[i];
                if (!double.IsFinite(v)) continue;
                if (!YMinimum.HasValue && v < minVal) minVal = v;
                if (!YMaximum.HasValue && v > maxVal) maxVal = v;
            }
        }
        if (maxPts == 0 || !double.IsFinite(maxVal))
        {
            canvas.DrawText(EmptyLabel, w * 0.5f, h * 0.5f - 3f, tokens.TextMuted, align: 1);
            return canvas.ToPngBytes();
        }
        if (!YMinimum.HasValue) minVal = Math.Min(0.0, double.IsFinite(minVal) ? minVal : 0.0);
        if (maxVal <= minVal) maxVal = minVal + 1.0;

        float yGutter = ShowYAxis ? 44f : 0f;
        float xAxisH = ShowXAxis ? 18f : 0f;
        float plotL = pad;
        float plotT = pad + headerH + legH + 8f;
        float plotW = MathF.Max(40f, w - pad * 2f - yGutter);
        float plotH = MathF.Max(40f, h - plotT - pad - xAxisH);

        if (ShowGrid)
        {
            for (int g = 0; g <= 4; g++)
            {
                float frac = g / 4f;
                float gy = plotT + plotH - frac * plotH;
                canvas.DrawLine(plotL, gy, plotL + plotW, gy, 1f, tokens.BorderSubtle);
            }
        }

        for (int s = 0; s < series.Count; s++)
        {
            var vals = series[s].Values;
            if (vals is null || vals.Count < 2) continue;
            Color col = ResolveSeriesColor(series[s], s, tokens);
            for (int i = 1; i < vals.Count; i++)
            {
                float x0 = plotL + (float)(i - 1) / (vals.Count - 1) * plotW;
                float y0 = plotT + plotH - (float)Math.Clamp((vals[i - 1] - minVal) / (maxVal - minVal), 0.0, 1.0) * plotH;
                float x1 = plotL + (float)i / (vals.Count - 1) * plotW;
                float y1 = plotT + plotH - (float)Math.Clamp((vals[i] - minVal) / (maxVal - minVal), 0.0, 1.0) * plotH;
                canvas.DrawLine(x0, y0, x1, y1, 2f, col, series[s].IsDashed);
                if (ShowDots) canvas.FillCircle(x1, y1, 2.5f, col);
            }
        }
        return canvas.ToPngBytes();
    }
}
