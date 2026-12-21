using System;
using System.Globalization;
using AwAUI;

namespace AwA.Arc;

public sealed partial class DonutChart : IChartExportable
{
    public string ExportSvg(int width = 0, int height = 0)
    {
        var tokens = ArcThemeManager.PeekTokens();
        var data = Data ?? Array.Empty<ChartDatum>();
        float pad = 20f;
        float legW = ShowLegend && data.Count > 0 ? 150f : 0f;
        float defaultW = pad * 2f + MathF.Max(140f, Size) + (legW > 0 ? legW + 24f : 0f);
        float defaultH = pad * 2f + MathF.Max(140f, Size);
        var (w, h) = ArcChartExporter.ResolveSize(width, height, defaultW, defaultH);

        var svg = new ChartSvgWriter(w, h, !string.IsNullOrEmpty(Label) ? Label : (CenterLabel ?? TotalLabel), tokens.Surface, tokens.Border);
        double total = 0.0;
        for (int i = 0; i < data.Count; i++)
        {
            if (double.IsFinite(data[i].Value) && data[i].Value > 0.0) total += data[i].Value;
        }
        if (total <= 0.0)
        {
            svg.Text(w * 0.5f, h * 0.5f, EmptyLabel, 13f, tokens.TextMuted, "middle");
            return svg.ToString();
        }

        float ringBox = MathF.Min(w - pad * 2f - (legW > 0 ? legW + 16f : 0f), h - pad * 2f);
        float rOuter = MathF.Max(28f, ringBox * 0.48f);
        float rInner = MathF.Max(14f, rOuter - MathF.Min(Thickness, rOuter * 0.45f));
        float cx = legW > 0 ? pad + ringBox * 0.5f : w * 0.5f;
        float cy = h * 0.5f;

        Color[] palette = [tokens.Series1, tokens.Series2, tokens.Series3, tokens.Series4, tokens.Accent, tokens.Success];
        double angle = -Math.PI * 0.5;
        for (int i = 0; i < data.Count; i++)
        {
            double val = double.IsFinite(data[i].Value) && data[i].Value > 0.0 ? data[i].Value : 0.0;
            if (val <= 0.0) continue;
            double sweep = (val / total) * Math.PI * 2.0;
            Color col = data[i].Color ?? palette[i % palette.Length];
            svg.Path(ChartSvgWriter.AnnularSectorPathD(cx, cy, rInner, rOuter, angle, angle + sweep - 0.015), col);
            angle += sweep;
        }

        string centerLbl = CenterLabel ?? TotalLabel;
        string centerVal = CenterValue ?? (ValueFormatter is not null ? ValueFormatter(total) : total.ToString("#,0.#", CultureInfo.InvariantCulture));
        svg.Text(cx, cy - 4f, centerLbl, 11f, tokens.TextMuted, "middle");
        svg.Text(cx, cy + 16f, centerVal, 18f, tokens.Foreground, "middle", 600, tabular: true);

        if (ShowLegend && data.Count > 0)
        {
            float lx = cx + rOuter + 28f;
            float ly = MathF.Max(pad + 14f, cy - data.Count * 11f);
            for (int i = 0; i < data.Count; i++)
            {
                Color col = data[i].Color ?? palette[i % palette.Length];
                svg.Circle(lx + 4f, ly - 3.5f, 4f, col);
                svg.Text(lx + 14f, ly, data[i].Label, 11f, tokens.TextSecondary);
                ly += 22f;
                if (ly > h - pad) break;
            }
        }
        return svg.ToString();
    }

    public byte[] ExportPng(int width = 0, int height = 0)
    {
        var tokens = ArcThemeManager.PeekTokens();
        var data = Data ?? Array.Empty<ChartDatum>();
        float pad = 20f;
        float legW = ShowLegend && data.Count > 0 ? 150f : 0f;
        float defaultW = pad * 2f + MathF.Max(140f, Size) + (legW > 0 ? legW + 24f : 0f);
        float defaultH = pad * 2f + MathF.Max(140f, Size);
        var (w, h) = ArcChartExporter.ResolveSize(width, height, defaultW, defaultH);

        var canvas = new ChartPngRasterizer(w, h, tokens.Surface);
        canvas.StrokeRoundedRect(0.5f, 0.5f, w - 1f, h - 1f, 8f, 1f, tokens.Border);
        double total = 0.0;
        for (int i = 0; i < data.Count; i++)
        {
            if (double.IsFinite(data[i].Value) && data[i].Value > 0.0) total += data[i].Value;
        }
        if (total <= 0.0)
        {
            canvas.DrawText(EmptyLabel, w * 0.5f, h * 0.5f - 3f, tokens.TextMuted, align: 1);
            return canvas.ToPngBytes();
        }

        float ringBox = MathF.Min(w - pad * 2f - (legW > 0 ? legW + 16f : 0f), h - pad * 2f);
        float rOuter = MathF.Max(28f, ringBox * 0.48f);
        float rInner = MathF.Max(14f, rOuter - MathF.Min(Thickness, rOuter * 0.45f));
        float cx = legW > 0 ? pad + ringBox * 0.5f : w * 0.5f;
        float cy = h * 0.5f;

        Color[] palette = [tokens.Series1, tokens.Series2, tokens.Series3, tokens.Series4, tokens.Accent, tokens.Success];
        double angle = -Math.PI * 0.5;
        for (int i = 0; i < data.Count; i++)
        {
            double val = double.IsFinite(data[i].Value) && data[i].Value > 0.0 ? data[i].Value : 0.0;
            if (val <= 0.0) continue;
            double sweep = (val / total) * Math.PI * 2.0;
            Color col = data[i].Color ?? palette[i % palette.Length];
            canvas.FillAnnularSector(cx, cy, rInner, rOuter, angle, angle + sweep - 0.015, col);
            angle += sweep;
        }

        string centerVal = CenterValue ?? total.ToString("#,0.#", CultureInfo.InvariantCulture);
        canvas.DrawText(centerVal, cx, cy - 3.5f, tokens.Foreground, align: 1);

        if (ShowLegend && data.Count > 0)
        {
            float lx = cx + rOuter + 28f;
            float ly = MathF.Max(pad + 12f, cy - data.Count * 10f);
            for (int i = 0; i < data.Count; i++)
            {
                Color col = data[i].Color ?? palette[i % palette.Length];
                canvas.FillCircle(lx + 4f, ly + 3.5f, 4f, col);
                canvas.DrawText(data[i].Label, lx + 14f, ly, tokens.TextSecondary);
                ly += 20f;
                if (ly > h - pad) break;
            }
        }
        return canvas.ToPngBytes();
    }
}
