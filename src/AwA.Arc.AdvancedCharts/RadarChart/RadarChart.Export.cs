using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using AwAUI;

namespace AwA.Arc.AdvancedCharts;

public sealed partial class RadarChart
{
    private List<RadarAxis> ResolveExportAxes()
    {
        var list = new List<RadarAxis>();
        if (AxisDefinitions is { Count: > 0 } defs)
        {
            for (int i = 0; i < defs.Count; i++) list.Add(defs[i]);
        }
        else if (Axes is { Count: > 0 })
        {
            for (int i = 0; i < Axes.Count; i++) list.Add(new RadarAxis(Axes[i], Axes[i]));
        }
        return list;
    }

    public string ExportSvg(int width = 0, int height = 0)
    {
        var tokens = ArcThemeManager.PeekTokens();
        var axes = ResolveExportAxes();
        var series = Series ?? Array.Empty<RadarSeries>();
        float pad = 28f;
        float headerH = !string.IsNullOrEmpty(Title) ? 24f : 0f;
        float legH = EffectiveShowLegend && series.Count > 0 ? 28f : 0f;
        float defaultSide = MathF.Max(280f, Size + 80f);
        var (w, h) = AdvChartExport.ResolveSize(width, height, defaultSide, defaultSide + headerH + legH);

        var svg = new AdvSvgWriter(w, h, EffectiveTitle, tokens.Surface, tokens.Border);
        if (!string.IsNullOrEmpty(Title)) svg.Text(20f, 30f, Title, 13f, tokens.Foreground, weight: 600);

        if (axes.Count < 3 || series.Count == 0)
        {
            svg.Text(w * 0.5f, h * 0.5f, EmptyLabel, 13f, tokens.TextMuted, "middle");
            return svg.ToString();
        }

        float cx = w * 0.5f;
        float cy = headerH + (h - headerH - legH) * 0.5f;
        float radius = MathF.Max(32f, MathF.Min(w - pad * 2f - 48f, h - headerH - legH - pad * 2f - 20f) * 0.5f);
        int rings = Math.Max(1, Rings);

        for (int r = 1; r <= rings; r++)
        {
            float rr = radius * r / rings;
            if (GridShape == RadarGridShape.Circle)
            {
                svg.Circle(cx, cy, rr, null, tokens.BorderSubtle, 1f);
            }
            else
            {
                var pd = new StringBuilder();
                for (int a = 0; a < axes.Count; a++)
                {
                    double ang = -Math.PI * 0.5 + a * Math.PI * 2.0 / axes.Count;
                    float px = cx + (float)Math.Cos(ang) * rr;
                    float py = cy + (float)Math.Sin(ang) * rr;
                    pd.Append(a == 0 ? string.Create(CultureInfo.InvariantCulture, $"M {px:0.##} {py:0.##}") : string.Create(CultureInfo.InvariantCulture, $" L {px:0.##} {py:0.##}"));
                }
                pd.Append(" Z");
                svg.Path(pd.ToString(), null, tokens.BorderSubtle, 1f);
            }
        }

        for (int a = 0; a < axes.Count; a++)
        {
            double ang = -Math.PI * 0.5 + a * Math.PI * 2.0 / axes.Count;
            float cos = (float)Math.Cos(ang), sin = (float)Math.Sin(ang);
            svg.Line(cx, cy, cx + cos * radius, cy + sin * radius, tokens.BorderSubtle, 1f);
            string anchor = MathF.Abs(cos) < 0.25f ? "middle" : (cos > 0f ? "start" : "end");
            svg.Text(cx + cos * (radius + 14f), cy + sin * (radius + 14f) + 3.5f, axes[a].Label, 10f, tokens.TextSecondary, anchor);
        }

        double maxDefault = EffectiveMaximum;
        for (int s = 0; s < series.Count; s++)
        {
            var sr = series[s];
            Color col = sr.Color ?? AdvChartParts.SeriesColor(tokens, s);
            var pd = new StringBuilder();
            for (int a = 0; a < axes.Count; a++)
            {
                double maxA = axes[a].Maximum is > 0 ? axes[a].Maximum!.Value : maxDefault;
                double raw = sr.ValueOf(axes[a].Key, a);
                double frac = double.IsFinite(raw) ? Math.Clamp(raw / maxA, 0.0, 1.0) : 0.0;
                double ang = -Math.PI * 0.5 + a * Math.PI * 2.0 / axes.Count;
                float px = cx + (float)(Math.Cos(ang) * radius * frac);
                float py = cy + (float)(Math.Sin(ang) * radius * frac);
                pd.Append(a == 0 ? string.Create(CultureInfo.InvariantCulture, $"M {px:0.##} {py:0.##}") : string.Create(CultureInfo.InvariantCulture, $" L {px:0.##} {py:0.##}"));
            }
            pd.Append(" Z");
            svg.Path(pd.ToString(), AdvChartParts.WithAlpha(col, (float)Math.Clamp(FillOpacity, 0.0, 1.0)), col, 2f);
        }

        if (EffectiveShowLegend)
        {
            float lx = 20f, ly = h - 14f;
            for (int s = 0; s < series.Count; s++)
            {
                Color col = series[s].Color ?? AdvChartParts.SeriesColor(tokens, s);
                svg.Line(lx, ly - 3f, lx + 14f, ly - 3f, col, 2f);
                svg.Text(lx + 18f, ly, series[s].Label, 10f, tokens.TextSecondary);
                lx += 30f + series[s].Label.Length * 5.8f;
            }
        }
        return svg.ToString();
    }

    public byte[] ExportPng(int width = 0, int height = 0)
    {
        var tokens = ArcThemeManager.PeekTokens();
        var axes = ResolveExportAxes();
        var series = Series ?? Array.Empty<RadarSeries>();
        float pad = 28f;
        float headerH = !string.IsNullOrEmpty(Title) ? 22f : 0f;
        float legH = EffectiveShowLegend && series.Count > 0 ? 22f : 0f;
        float defaultSide = MathF.Max(280f, Size + 80f);
        var (w, h) = AdvChartExport.ResolveSize(width, height, defaultSide, defaultSide + headerH + legH);

        var canvas = new AdvPngCanvas(w, h, tokens.Surface);
        canvas.StrokeRoundedRect(0.5f, 0.5f, w - 1f, h - 1f, 8f, 1f, tokens.Border);
        if (!string.IsNullOrEmpty(Title)) canvas.DrawText(Title, 20f, 18f, tokens.Foreground);

        if (axes.Count < 3 || series.Count == 0)
        {
            canvas.DrawText(EmptyLabel, w * 0.5f, h * 0.5f - 3f, tokens.TextMuted, align: 1);
            return canvas.ToPngBytes();
        }

        float cx = w * 0.5f;
        float cy = headerH + (h - headerH - legH) * 0.5f;
        float radius = MathF.Max(32f, MathF.Min(w - pad * 2f - 48f, h - headerH - legH - pad * 2f - 20f) * 0.5f);
        int rings = Math.Max(1, Rings);
        for (int r = 1; r <= rings; r++) canvas.StrokeCircle(cx, cy, radius * r / rings, 1f, tokens.BorderSubtle);
        for (int a = 0; a < axes.Count; a++)
        {
            double ang = -Math.PI * 0.5 + a * Math.PI * 2.0 / axes.Count;
            canvas.DrawLine(cx, cy, cx + (float)Math.Cos(ang) * radius, cy + (float)Math.Sin(ang) * radius, 1f, tokens.BorderSubtle);
        }

        double maxDefault = EffectiveMaximum;
        var xs = new float[axes.Count];
        var ys = new float[axes.Count];
        for (int s = 0; s < series.Count; s++)
        {
            var sr = series[s];
            Color col = sr.Color ?? AdvChartParts.SeriesColor(tokens, s);
            for (int a = 0; a < axes.Count; a++)
            {
                double maxA = axes[a].Maximum is > 0 ? axes[a].Maximum!.Value : maxDefault;
                double raw = sr.ValueOf(axes[a].Key, a);
                double frac = double.IsFinite(raw) ? Math.Clamp(raw / maxA, 0.0, 1.0) : 0.0;
                double ang = -Math.PI * 0.5 + a * Math.PI * 2.0 / axes.Count;
                xs[a] = cx + (float)(Math.Cos(ang) * radius * frac);
                ys[a] = cy + (float)(Math.Sin(ang) * radius * frac);
            }
            canvas.FillPolygon(xs, ys, AdvChartParts.WithAlpha(col, (float)Math.Clamp(FillOpacity, 0.0, 1.0)));
            for (int a = 0; a < axes.Count; a++)
            {
                int next = (a + 1) % axes.Count;
                canvas.DrawLine(xs[a], ys[a], xs[next], ys[next], 2f, col);
            }
        }
        return canvas.ToPngBytes();
    }
}
