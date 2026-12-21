using System;
using System.Collections.Generic;
using System.Globalization;
using AwAUI;

namespace AwA.Arc;

public sealed partial class BarChart : IChartExportable
{
    private (List<(string Name, Color Color, double[] Values)> SeriesList, string[] Labels, double MaxVal) ResolveExportData(ArcDesignTokens tokens)
    {
        var list = new List<(string Name, Color Color, double[] Values)>();
        string[] labels;
        if (Series is { Count: > 0 } multi)
        {
            int catCount = Labels?.Count ?? 0;
            for (int s = 0; s < multi.Count; s++)
            {
                if (multi[s].Values is { Count: > 0 } v && v.Count > catCount) catCount = v.Count;
            }
            labels = new string[catCount];
            for (int c = 0; c < catCount; c++)
            {
                labels[c] = Labels is not null && c < Labels.Count ? Labels[c] : (c + 1).ToString(CultureInfo.InvariantCulture);
            }
            for (int s = 0; s < multi.Count; s++)
            {
                var src = multi[s];
                var vals = new double[catCount];
                for (int c = 0; c < catCount; c++)
                {
                    double raw = src.Values is not null && c < src.Values.Count ? src.Values[c] : 0.0;
                    vals[c] = double.IsFinite(raw) && raw > 0.0 ? raw : 0.0;
                }
                list.Add((src.Name, src.Color ?? BarChartMath.SeriesColor(s, tokens), vals));
            }
        }
        else
        {
            var data = Data ?? Array.Empty<ChartDatum>();
            labels = new string[data.Count];
            var vals = new double[data.Count];
            for (int c = 0; c < data.Count; c++)
            {
                labels[c] = Labels is not null && c < Labels.Count ? Labels[c] : data[c].Label;
                vals[c] = double.IsFinite(data[c].Value) && data[c].Value > 0.0 ? data[c].Value : 0.0;
            }
            if (data.Count > 0)
            {
                list.Add((!string.IsNullOrEmpty(Label) ? Label! : ValueLabel, tokens.Accent, vals));
            }
        }

        double maxVal = 0.0;
        int nCats = labels.Length;
        if (list.Count > 1 && Mode == BarChartMode.Stacked)
        {
            for (int c = 0; c < nCats; c++)
            {
                double sum = 0.0;
                for (int s = 0; s < list.Count; s++) sum += list[s].Values[c];
                if (sum > maxVal) maxVal = sum;
            }
        }
        else
        {
            for (int s = 0; s < list.Count; s++)
                for (int c = 0; c < nCats; c++)
                    if (list[s].Values[c] > maxVal) maxVal = list[s].Values[c];
        }
        double axisMax = YMaximum is > 0.0 ? YMaximum.Value : BarChartMath.ComputeNiceTicks(Math.Max(1.0, maxVal)).Max;
        return (list, labels, Math.Max(1.0, axisMax));
    }

    public string ExportSvg(int width = 0, int height = 0)
    {
        var tokens = ArcThemeManager.PeekTokens();
        var (series, labels, axisMax) = ResolveExportData(tokens);
        float pad = 20f;
        float headerH = !string.IsNullOrEmpty(Title) ? 24f : 0f;
        bool showLeg = ShowLegend ?? (series.Count > 1);
        float legH = showLeg && series.Count > 0 ? 22f : 0f;
        float defaultW = Width > 0f ? Width : 600f;
        float defaultH = pad * 2f + headerH + legH + MathF.Max(140f, Height);
        var (w, h) = ArcChartExporter.ResolveSize(width, height, defaultW, defaultH);

        var svg = new ChartSvgWriter(w, h, !string.IsNullOrEmpty(Label) ? Label : (Title ?? "Bar chart"), tokens.Surface, tokens.Border);
        if (!string.IsNullOrEmpty(Title)) svg.Text(pad, pad + 13f, Title, 13f, tokens.Foreground, "start", 600);
        if (showLeg && series.Count > 0)
        {
            float lx = pad;
            float ly = pad + headerH + 8f;
            for (int s = 0; s < series.Count; s++)
            {
                svg.Rect(lx, ly - 7f, 9f, 9f, series[s].Color, 2f);
                svg.Text(lx + 13f, ly + 1f, series[s].Name, 10f, tokens.TextSecondary);
                lx += 24f + series[s].Name.Length * 5.8f;
            }
        }

        if (labels.Length == 0 || series.Count == 0)
        {
            svg.Text(w * 0.5f, h * 0.5f, EmptyLabel, 13f, tokens.TextMuted, "middle");
            return svg.ToString();
        }

        float yAxisW = ShowYAxis ? 42f : 0f;
        float xAxisH = ShowLabels ? 22f : 0f;
        float plotL = pad + yAxisW;
        float plotT = pad + headerH + legH + 8f;
        float plotW = MathF.Max(40f, w - plotL - pad);
        float plotH = MathF.Max(40f, h - plotT - pad - xAxisH);

        var ticks = BarChartMath.ComputeNiceTicks(axisMax);
        if (ShowGrid)
        {
            for (int i = 0; i < ticks.Ticks.Length; i++)
            {
                float frac = (float)(ticks.Ticks[i] / axisMax);
                float gy = plotT + plotH - frac * plotH;
                svg.Line(plotL, gy, plotL + plotW, gy, tokens.BorderSubtle, 1f, DashedGrid ? "3 3" : null);
                if (ShowYAxis)
                {
                    svg.Text(plotL - 8f, gy + 3.5f, BarChartMath.FormatValue(ticks.Ticks[i], TickFormatter ?? FormatValue), 9.5f, tokens.TextMuted, "end", tabular: true);
                }
            }
        }

        float slotW = plotW / labels.Length;
        for (int c = 0; c < labels.Length; c++)
        {
            float sx = plotL + c * slotW;
            if (series.Count > 1 && Mode == BarChartMode.Stacked)
            {
                float barW = MathF.Min(MaxBarWidth, slotW * 0.58f);
                float bx = sx + (slotW - barW) * 0.5f;
                float curY = plotT + plotH;
                for (int s = 0; s < series.Count; s++)
                {
                    float bh = (float)(series[s].Values[c] / axisMax) * plotH;
                    if (bh <= 0.2f) continue;
                    curY -= bh;
                    svg.Rect(bx, curY, barW, MathF.Max(0.5f, bh - 1f), series[s].Color, s == series.Count - 1 ? MathF.Min(CornerRadius, barW * 0.3f) : 0f);
                }
            }
            else
            {
                float groupW = slotW * (series.Count > 1 ? 0.74f : 0.58f);
                float gap = series.Count > 1 ? 3f : 0f;
                float barW = MathF.Min(MaxBarWidth, MathF.Max(2f, (groupW - gap * Math.Max(0, series.Count - 1)) / series.Count));
                float totalGroup = series.Count * barW + Math.Max(0, series.Count - 1) * gap;
                float gx = sx + (slotW - totalGroup) * 0.5f;
                for (int s = 0; s < series.Count; s++)
                {
                    float bh = (float)(series[s].Values[c] / axisMax) * plotH;
                    Color fill = series.Count == 1 && Data is not null && c < Data.Count && Data[c].Color is { } dc
                        ? dc
                        : (series.Count == 1 && ColorByCategory ? BarChartMath.SeriesColor(c % 4, tokens) : series[s].Color);
                    svg.Rect(gx + s * (barW + gap), plotT + plotH - bh, barW, bh, fill, MathF.Min(CornerRadius, barW * 0.3f));
                }
            }
            if (ShowLabels)
            {
                svg.Text(sx + slotW * 0.5f, plotT + plotH + 15f, labels[c], 9.5f, tokens.TextMuted, "middle");
            }
        }
        return svg.ToString();
    }

    public byte[] ExportPng(int width = 0, int height = 0)
    {
        var tokens = ArcThemeManager.PeekTokens();
        var (series, labels, axisMax) = ResolveExportData(tokens);
        float pad = 20f;
        float headerH = !string.IsNullOrEmpty(Title) ? 22f : 0f;
        bool showLeg = ShowLegend ?? (series.Count > 1);
        float legH = showLeg && series.Count > 0 ? 20f : 0f;
        float defaultW = Width > 0f ? Width : 600f;
        float defaultH = pad * 2f + headerH + legH + MathF.Max(140f, Height);
        var (w, h) = ArcChartExporter.ResolveSize(width, height, defaultW, defaultH);

        var canvas = new ChartPngRasterizer(w, h, tokens.Surface);
        canvas.StrokeRoundedRect(0.5f, 0.5f, w - 1f, h - 1f, 8f, 1f, tokens.Border);
        if (!string.IsNullOrEmpty(Title)) canvas.DrawText(Title, pad, pad, tokens.Foreground);

        if (labels.Length == 0 || series.Count == 0)
        {
            canvas.DrawText(EmptyLabel, w * 0.5f, h * 0.5f - 3f, tokens.TextMuted, align: 1);
            return canvas.ToPngBytes();
        }

        float yAxisW = ShowYAxis ? 42f : 0f;
        float xAxisH = ShowLabels ? 18f : 0f;
        float plotL = pad + yAxisW;
        float plotT = pad + headerH + legH + 8f;
        float plotW = MathF.Max(40f, w - plotL - pad);
        float plotH = MathF.Max(40f, h - plotT - pad - xAxisH);

        var ticks = BarChartMath.ComputeNiceTicks(axisMax);
        if (ShowGrid)
        {
            for (int i = 0; i < ticks.Ticks.Length; i++)
            {
                float frac = (float)(ticks.Ticks[i] / axisMax);
                float gy = plotT + plotH - frac * plotH;
                canvas.DrawLine(plotL, gy, plotL + plotW, gy, 1f, tokens.BorderSubtle, DashedGrid);
                if (ShowYAxis) canvas.DrawText(BarChartMath.FormatValue(ticks.Ticks[i], TickFormatter ?? FormatValue), plotL - 6f, gy - 3.5f, tokens.TextMuted, align: 2);
            }
        }

        float slotW = plotW / labels.Length;
        for (int c = 0; c < labels.Length; c++)
        {
            float sx = plotL + c * slotW;
            if (series.Count > 1 && Mode == BarChartMode.Stacked)
            {
                float barW = MathF.Min(MaxBarWidth, slotW * 0.58f);
                float bx = sx + (slotW - barW) * 0.5f;
                float curY = plotT + plotH;
                for (int s = 0; s < series.Count; s++)
                {
                    float bh = (float)(series[s].Values[c] / axisMax) * plotH;
                    curY -= bh;
                    canvas.FillRoundedRect(bx, curY, barW, MathF.Max(0.5f, bh - 1f), 2f, series[s].Color);
                }
            }
            else
            {
                float groupW = slotW * (series.Count > 1 ? 0.74f : 0.58f);
                float gap = series.Count > 1 ? 3f : 0f;
                float barW = MathF.Min(MaxBarWidth, MathF.Max(2f, (groupW - gap * Math.Max(0, series.Count - 1)) / series.Count));
                float totalGroup = series.Count * barW + Math.Max(0, series.Count - 1) * gap;
                float gx = sx + (slotW - totalGroup) * 0.5f;
                for (int s = 0; s < series.Count; s++)
                {
                    float bh = (float)(series[s].Values[c] / axisMax) * plotH;
                    canvas.FillRoundedRect(gx + s * (barW + gap), plotT + plotH - bh, barW, bh, MathF.Min(CornerRadius, barW * 0.3f), series[s].Color);
                }
            }
            if (ShowLabels) canvas.DrawText(labels[c], sx + slotW * 0.5f, plotT + plotH + 6f, tokens.TextMuted, align: 1);
        }

        return canvas.ToPngBytes();
    }
}
