using System;
using System.Globalization;
using AwAUI;

namespace AwA.Arc.AdvancedCharts;

public sealed partial class FunnelChart
{
    public string ExportSvg(int width = 0, int height = 0)
    {
        var tokens = ArcThemeManager.PeekTokens();
        var model = new FunnelModel(Stages ?? Array.Empty<FunnelStage>(), Segments ?? Array.Empty<FunnelSegment>());
        string view = model.ResolveView(EffectiveView);
        bool showLeg = ShowLegend && model.Segments.Count > 0;
        float pad = 20f;
        float headerH = !string.IsNullOrEmpty(Title) ? 24f : 0f;
        float legH = showLeg ? 24f : 0f;
        float defaultW = Width > 0f ? Width : 600f;
        float defaultH = pad * 2f + headerH + legH + MathF.Max(180f, EffectiveBandHeight + 48f);
        var (w, h) = AdvChartExport.ResolveSize(width, height, defaultW, defaultH);

        var svg = new AdvSvgWriter(w, h, !string.IsNullOrEmpty(Label) ? Label : (Title ?? "Funnel chart"), tokens.Surface, tokens.Border);
        if (!string.IsNullOrEmpty(Title)) svg.Text(pad, pad + 13f, Title, 13f, tokens.Foreground, weight: 600);

        if (showLeg)
        {
            float lx = pad, ly = pad + headerH + 8f;
            for (int k = 0; k < model.Segments.Count; k++)
            {
                var seg = model.Segments[k];
                Color col = seg.Color ?? AdvChartParts.SeriesColor(tokens, k);
                svg.Rect(lx, ly - 7f, 9f, 9f, col, 2f);
                svg.Text(lx + 13f, ly + 1f, seg.Label, 10f, tokens.TextSecondary);
                lx += 24f + seg.Label.Length * 5.8f;
            }
        }

        if (model.StageCount == 0 || model.IsEmpty(view))
        {
            svg.Text(w * 0.5f, h * 0.5f, EmptyLabel, 13f, tokens.TextMuted, "middle");
            return svg.ToString();
        }

        float plotL = pad;
        float plotT = pad + headerH + legH + 28f;
        float plotW = MathF.Max(60f, w - pad * 2f);
        float plotH = MathF.Max(60f, h - plotT - pad - 20f);
        float midY = plotT + plotH * 0.5f;
        float colW = plotW / model.StageCount;
        double topCount = Math.Max(1e-9, model.CountAt(view, 0));

        for (int i = 0; i < model.StageCount; i++)
        {
            double c0 = model.CountAt(view, i);
            double c1 = i + 1 < model.StageCount ? model.CountAt(view, i + 1) : c0;
            float x0 = plotL + i * colW;
            float x1 = x0 + colW;
            float h0 = (float)Math.Clamp(c0 / topCount, 0.02, 1.0) * plotH * 0.85f;
            float h1 = (float)Math.Clamp(c1 / topCount, 0.02, 1.0) * plotH * 0.85f;
            Color col = model.Stages[i].Color ?? AdvChartParts.SeriesColor(tokens, 0);
            float t = model.StageCount > 1 ? (float)i / (model.StageCount - 1) : 0f;
            Color stepCol = Oklch.MixOklab(col, tokens.Accent, t * 0.45);
            string d = string.Create(
                CultureInfo.InvariantCulture,
                $"M {x0:0.##} {midY - h0 * 0.5f:0.##} L {x1:0.##} {midY - h1 * 0.5f:0.##} L {x1:0.##} {midY + h1 * 0.5f:0.##} L {x0:0.##} {midY + h0 * 0.5f:0.##} Z");
            svg.Path(d, stepCol, tokens.Surface, 1f);
            svg.Text(x0 + colW * 0.5f, plotT - 10f, model.Stages[i].Label, 10.5f, tokens.TextSecondary, "middle", 500);
            svg.Text(x0 + colW * 0.5f, plotT + plotH + 10f, FunnelFormatting.FormatCount(c0, ValueFormatter, Unit), 10f, tokens.Foreground, "middle", 600);
        }
        return svg.ToString();
    }

    public byte[] ExportPng(int width = 0, int height = 0)
    {
        var tokens = ArcThemeManager.PeekTokens();
        var model = new FunnelModel(Stages ?? Array.Empty<FunnelStage>(), Segments ?? Array.Empty<FunnelSegment>());
        string view = model.ResolveView(EffectiveView);
        bool showLeg = ShowLegend && model.Segments.Count > 0;
        float pad = 20f;
        float headerH = !string.IsNullOrEmpty(Title) ? 22f : 0f;
        float legH = showLeg ? 20f : 0f;
        float defaultW = Width > 0f ? Width : 600f;
        float defaultH = pad * 2f + headerH + legH + MathF.Max(180f, EffectiveBandHeight + 48f);
        var (w, h) = AdvChartExport.ResolveSize(width, height, defaultW, defaultH);

        var canvas = new AdvPngCanvas(w, h, tokens.Surface);
        canvas.StrokeRoundedRect(0.5f, 0.5f, w - 1f, h - 1f, 8f, 1f, tokens.Border);
        if (!string.IsNullOrEmpty(Title)) canvas.DrawText(Title, pad, pad, tokens.Foreground);

        if (model.StageCount == 0 || model.IsEmpty(view))
        {
            canvas.DrawText(EmptyLabel, w * 0.5f, h * 0.5f - 3f, tokens.TextMuted, align: 1);
            return canvas.ToPngBytes();
        }

        float plotL = pad;
        float plotT = pad + headerH + legH + 22f;
        float plotW = MathF.Max(60f, w - pad * 2f);
        float plotH = MathF.Max(60f, h - plotT - pad - 18f);
        float midY = plotT + plotH * 0.5f;
        float colW = plotW / model.StageCount;
        double topCount = Math.Max(1e-9, model.CountAt(view, 0));

        Span<float> xs = stackalloc float[4];
        Span<float> ys = stackalloc float[4];
        for (int i = 0; i < model.StageCount; i++)
        {
            double c0 = model.CountAt(view, i);
            double c1 = i + 1 < model.StageCount ? model.CountAt(view, i + 1) : c0;
            float x0 = plotL + i * colW;
            float x1 = x0 + colW;
            float h0 = (float)Math.Clamp(c0 / topCount, 0.02, 1.0) * plotH * 0.85f;
            float h1 = (float)Math.Clamp(c1 / topCount, 0.02, 1.0) * plotH * 0.85f;
            xs[0] = x0; ys[0] = midY - h0 * 0.5f;
            xs[1] = x1; ys[1] = midY - h1 * 0.5f;
            xs[2] = x1; ys[2] = midY + h1 * 0.5f;
            xs[3] = x0; ys[3] = midY + h0 * 0.5f;
            Color col = model.Stages[i].Color ?? AdvChartParts.SeriesColor(tokens, 0);
            float t = model.StageCount > 1 ? (float)i / (model.StageCount - 1) : 0f;
            canvas.FillPolygon(xs, ys, Oklch.MixOklab(col, tokens.Accent, t * 0.45));
            canvas.DrawText(model.Stages[i].Label, x0 + colW * 0.5f, plotT - 12f, tokens.TextSecondary, align: 1);
        }
        return canvas.ToPngBytes();
    }
}
