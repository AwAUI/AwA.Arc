using System;
using System.Globalization;
using AwAUI;

namespace AwA.Arc.AdvancedCharts;

public sealed partial class SankeyFlow
{
    public string ExportSvg(int width = 0, int height = 0)
    {
        var tokens = ArcThemeManager.PeekTokens();
        var model = SankeyFlowModel.Build(Nodes, Links);
        bool showLeg = ShowLegend && !model.IsEmpty;
        float pad = 20f;
        float headerH = !string.IsNullOrEmpty(Title) ? 24f : 0f;
        float legH = showLeg ? 24f : 0f;
        float defaultW = 640f;
        float defaultH = pad * 2f + headerH + legH + (float)EffectivePlotHeight;
        var (w, h) = AdvChartExport.ResolveSize(width, height, defaultW, defaultH);

        var svg = new AdvSvgWriter(w, h, EffectiveLabel, tokens.Surface, tokens.Border);
        if (!string.IsNullOrEmpty(Title)) svg.Text(pad, pad + 13f, Title, 13f, tokens.Foreground, weight: 600);

        if (model.IsEmpty)
        {
            svg.Text(w * 0.5f, h * 0.5f, EmptyLabel, 13f, tokens.TextMuted, "middle");
            return svg.ToString();
        }

        float plotT = pad + headerH + 8f;
        float plotH = MathF.Max(80f, h - plotT - pad - legH);
        var opts = new SankeyFlowLayoutOptions(pad, w - pad, plotT, plotT + plotH, NodeThickness, NodeGap);
        var placed = SankeyFlowLayout.Arrange(model, opts);

        for (int i = 0; i < model.Links.Count; i++)
        {
            var l = model.Links[i];
            var pose = placed.Links[i];
            Color cSrc = model.Nodes[l.Source].ExplicitColor ?? AdvChartParts.SeriesColor(tokens, model.Nodes[l.Source].Column);
            Color cDst = model.Nodes[l.Target].ExplicitColor ?? AdvChartParts.SeriesColor(tokens, model.Nodes[l.Target].Column);
            string gid = $"sk-link-{i}";
            svg.AddLinearGradient(gid, cSrc, cDst, 0.35f);
            double x0 = pose.M0, x1 = pose.M1, mx = (x0 + x1) * 0.5;
            double ht = pose.Thick * 0.5;
            double y0t = pose.C0 - ht, y0b = pose.C0 + ht;
            double y1t = pose.C1 - ht, y1b = pose.C1 + ht;
            string d = string.Create(
                CultureInfo.InvariantCulture,
                $"M {x0:0.##} {y0t:0.##} C {mx:0.##} {y0t:0.##} {mx:0.##} {y1t:0.##} {x1:0.##} {y1t:0.##} L {x1:0.##} {y1b:0.##} C {mx:0.##} {y1b:0.##} {mx:0.##} {y0b:0.##} {x0:0.##} {y0b:0.##} Z");
            svg.Path(d, null, fillGradientId: gid);
        }

        for (int i = 0; i < model.Nodes.Count; i++)
        {
            var n = model.Nodes[i];
            var pose = placed.Nodes[i];
            Color col = n.ExplicitColor ?? AdvChartParts.SeriesColor(tokens, n.Column);
            svg.Rect((float)pose.Main, (float)pose.Cross, (float)pose.Thickness, MathF.Max(2f, (float)pose.Extent), col, (float)NodeRadius);
            bool rightSide = n.Column == model.ColumnCount - 1;
            float tx = rightSide ? (float)(pose.Main - 6.0) : (float)(pose.Main + pose.Thickness + 6.0);
            svg.Text(tx, (float)pose.CrossCenter + 3.5f, n.Label, 10f, tokens.Foreground, rightSide ? "end" : "start", 500);
        }

        if (showLeg)
        {
            float lx = pad, ly = h - 10f;
            int maxItems = Math.Min(model.Nodes.Count, 6);
            for (int i = 0; i < maxItems; i++)
            {
                var n = model.Nodes[i];
                Color col = n.ExplicitColor ?? AdvChartParts.SeriesColor(tokens, n.Column);
                svg.Rect(lx, ly - 7f, 8f, 8f, col, 2f);
                svg.Text(lx + 12f, ly, n.Label, 9.5f, tokens.TextMuted);
                lx += 22f + n.Label.Length * 5.6f;
                if (lx > w - 40f) break;
            }
        }
        return svg.ToString();
    }

    public byte[] ExportPng(int width = 0, int height = 0)
    {
        var tokens = ArcThemeManager.PeekTokens();
        var model = SankeyFlowModel.Build(Nodes, Links);
        bool showLeg = ShowLegend && !model.IsEmpty;
        float pad = 20f;
        float headerH = !string.IsNullOrEmpty(Title) ? 22f : 0f;
        float legH = showLeg ? 20f : 0f;
        float defaultW = 640f;
        float defaultH = pad * 2f + headerH + legH + (float)EffectivePlotHeight;
        var (w, h) = AdvChartExport.ResolveSize(width, height, defaultW, defaultH);

        var canvas = new AdvPngCanvas(w, h, tokens.Surface);
        canvas.StrokeRoundedRect(0.5f, 0.5f, w - 1f, h - 1f, 8f, 1f, tokens.Border);
        if (!string.IsNullOrEmpty(Title)) canvas.DrawText(Title, pad, pad, tokens.Foreground);

        if (model.IsEmpty)
        {
            canvas.DrawText(EmptyLabel, w * 0.5f, h * 0.5f - 3f, tokens.TextMuted, align: 1);
            return canvas.ToPngBytes();
        }

        float plotT = pad + headerH + 8f;
        float plotH = MathF.Max(80f, h - plotT - pad - legH);
        var opts = new SankeyFlowLayoutOptions(pad, w - pad, plotT, plotT + plotH, NodeThickness, NodeGap);
        var placed = SankeyFlowLayout.Arrange(model, opts);

        Span<float> xs = stackalloc float[4];
        Span<float> ys = stackalloc float[4];
        for (int i = 0; i < model.Links.Count; i++)
        {
            var l = model.Links[i];
            var pose = placed.Links[i];
            Color col = AdvChartParts.WithAlpha(model.Nodes[l.Source].ExplicitColor ?? AdvChartParts.SeriesColor(tokens, model.Nodes[l.Source].Column), 0.35f);
            float ht = (float)(pose.Thick * 0.5);
            xs[0] = (float)pose.M0; ys[0] = (float)pose.C0 - ht;
            xs[1] = (float)pose.M1; ys[1] = (float)pose.C1 - ht;
            xs[2] = (float)pose.M1; ys[2] = (float)pose.C1 + ht;
            xs[3] = (float)pose.M0; ys[3] = (float)pose.C0 + ht;
            canvas.FillPolygon(xs, ys, col);
        }
        for (int i = 0; i < model.Nodes.Count; i++)
        {
            var n = model.Nodes[i];
            var pose = placed.Nodes[i];
            Color col = n.ExplicitColor ?? AdvChartParts.SeriesColor(tokens, n.Column);
            canvas.FillRoundedRect((float)pose.Main, (float)pose.Cross, (float)pose.Thickness, MathF.Max(2f, (float)pose.Extent), (float)NodeRadius, col);
        }
        return canvas.ToPngBytes();
    }
}
