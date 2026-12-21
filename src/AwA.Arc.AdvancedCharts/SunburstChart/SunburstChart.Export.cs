using System;
using System.Globalization;
using AwAUI;

namespace AwA.Arc.AdvancedCharts;

public sealed partial class SunburstChart
{
    private SunburstTree BuildExportTree(ArcDesignTokens tokens)
    {
        var rootNode = Root ?? new SunburstNode("__root", EffectiveRootLabel, Items ?? Array.Empty<SunburstNode>());
        var tree = SunburstTree.Build(rootNode);
        SunburstLayout.ApplyTints(tree, tokens);
        return tree;
    }

    public string ExportSvg(int width = 0, int height = 0)
    {
        var tokens = ArcThemeManager.PeekTokens();
        var tree = BuildExportTree(tokens);
        float pad = 20f;
        float headerH = !string.IsNullOrEmpty(Title) ? 24f : 0f;
        bool showLeg = EffectiveLegendVisible && tree.Root.Children.Count > 0;
        float legW = showLeg ? 150f : 0f;
        float defaultSide = EffectiveSize;
        var (w, h) = AdvChartExport.ResolveSize(width, height, defaultSide + pad * 2f + legW, defaultSide + pad * 2f + headerH);

        var svg = new AdvSvgWriter(w, h, EffectiveAccessibleName, tokens.Surface, tokens.Border);
        if (!string.IsNullOrEmpty(Title)) svg.Text(pad, pad + 13f, Title, 13f, tokens.Foreground, weight: 600);

        if (tree.Root.Value <= 0.0)
        {
            svg.Text(w * 0.5f, h * 0.5f, EmptyLabel, 13f, tokens.TextMuted, "middle");
            return svg.ToString();
        }

        float availW = w - pad * 2f - (showLeg ? legW + 12f : 0f);
        float availH = h - pad * 2f - headerH;
        float outerR = MathF.Max(32f, MathF.Min(availW, availH) * 0.48f);
        float cx = showLeg ? pad + availW * 0.5f : w * 0.5f;
        float cy = pad + headerH + availH * 0.5f;
        double holeR = outerR * EffectiveHoleRatio;
        int depth = EffectiveDepth;
        double ringW = (outerR - holeR) / depth;

        void DrawChildren(SunburstEntry parent, double a0, double a1, int ring)
        {
            if (ring >= depth || parent.Value <= 0.0) return;
            double cur = a0;
            float rIn = (float)(holeR + ring * ringW + 1.0);
            float rOut = (float)(holeR + (ring + 1) * ringW - 1.0);
            for (int i = 0; i < parent.Children.Count; i++)
            {
                var ch = parent.Children[i];
                if (ch.Value <= 0.0) continue;
                double span = (a1 - a0) * (ch.Value / parent.Value);
                if (span > 0.008)
                {
                    svg.Path(AdvSvgWriter.AnnularSectorPathD(cx, cy, rIn, rOut, cur, cur + Math.Max(0.004, span - 0.008)), ch.Fill);
                    DrawChildren(ch, cur, cur + span, ring + 1);
                }
                cur += span;
            }
        }

        DrawChildren(tree.Root, -Math.PI * 0.5, Math.PI * 1.5, 0);
        string totalStr = FormatValue is not null ? FormatValue(tree.Root.Value) : (ValueFormatter is not null ? ValueFormatter(tree.Root.Value) : tree.Root.Value.ToString("#,0.#", CultureInfo.InvariantCulture));
        svg.Text(cx, cy + 4f, totalStr, 13f, tokens.Foreground, "middle", 600);

        if (showLeg)
        {
            float lx = cx + outerR + 22f;
            float ly = MathF.Max(pad + headerH + 14f, cy - tree.Root.Children.Count * 11f);
            for (int i = 0; i < tree.Root.Children.Count; i++)
            {
                var ch = tree.Root.Children[i];
                svg.Circle(lx + 4f, ly - 3.5f, 4f, ch.Fill);
                svg.Text(lx + 14f, ly, ch.Label, 10.5f, tokens.TextSecondary);
                ly += 20f;
                if (ly > h - pad) break;
            }
        }
        return svg.ToString();
    }

    public byte[] ExportPng(int width = 0, int height = 0)
    {
        var tokens = ArcThemeManager.PeekTokens();
        var tree = BuildExportTree(tokens);
        float pad = 20f;
        float headerH = !string.IsNullOrEmpty(Title) ? 22f : 0f;
        bool showLeg = EffectiveLegendVisible && tree.Root.Children.Count > 0;
        float legW = showLeg ? 150f : 0f;
        float defaultSide = EffectiveSize;
        var (w, h) = AdvChartExport.ResolveSize(width, height, defaultSide + pad * 2f + legW, defaultSide + pad * 2f + headerH);

        var canvas = new AdvPngCanvas(w, h, tokens.Surface);
        canvas.StrokeRoundedRect(0.5f, 0.5f, w - 1f, h - 1f, 8f, 1f, tokens.Border);
        if (!string.IsNullOrEmpty(Title)) canvas.DrawText(Title, pad, pad, tokens.Foreground);

        if (tree.Root.Value <= 0.0)
        {
            canvas.DrawText(EmptyLabel, w * 0.5f, h * 0.5f - 3f, tokens.TextMuted, align: 1);
            return canvas.ToPngBytes();
        }

        float availW = w - pad * 2f - (showLeg ? legW + 12f : 0f);
        float availH = h - pad * 2f - headerH;
        float outerR = MathF.Max(32f, MathF.Min(availW, availH) * 0.48f);
        float cx = showLeg ? pad + availW * 0.5f : w * 0.5f;
        float cy = pad + headerH + availH * 0.5f;
        double holeR = outerR * EffectiveHoleRatio;
        int depth = EffectiveDepth;
        double ringW = (outerR - holeR) / depth;

        void DrawChildren(SunburstEntry parent, double a0, double a1, int ring)
        {
            if (ring >= depth || parent.Value <= 0.0) return;
            double cur = a0;
            float rIn = (float)(holeR + ring * ringW + 1.0);
            float rOut = (float)(holeR + (ring + 1) * ringW - 1.0);
            for (int i = 0; i < parent.Children.Count; i++)
            {
                var ch = parent.Children[i];
                if (ch.Value <= 0.0) continue;
                double span = (a1 - a0) * (ch.Value / parent.Value);
                if (span > 0.008)
                {
                    canvas.FillAnnularSector(cx, cy, rIn, rOut, cur, cur + Math.Max(0.004, span - 0.008), ch.Fill);
                    DrawChildren(ch, cur, cur + span, ring + 1);
                }
                cur += span;
            }
        }
        DrawChildren(tree.Root, -Math.PI * 0.5, Math.PI * 1.5, 0);
        return canvas.ToPngBytes();
    }
}
