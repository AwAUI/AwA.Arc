using System;
using System.Collections.Generic;
using AwAUI;
using AwAUI.Graphics;

namespace AwA.Arc;

public sealed partial class Treemap : IChartExportable
{
    private (Dictionary<string, TreemapFlatNode> Flat, string RootId, Dictionary<string, int> BranchOf) BuildExportHierarchy()
    {
        var inputRoot = Root ?? RootNode ?? new TreemapNode("__root", Label ?? "All", Children: Items ?? Array.Empty<TreemapNode>());
        var flat = TreemapLayout.Flatten(inputRoot);
        var branchOf = new Dictionary<string, int>(StringComparer.Ordinal);
        var rootFlat = flat[inputRoot.Id];
        for (int i = 0; i < rootFlat.ChildIds.Count; i++)
        {
            int idx = i;
            void Walk(string at)
            {
                branchOf[at] = idx;
                foreach (string cid in flat[at].ChildIds) Walk(cid);
            }
            Walk(rootFlat.ChildIds[i]);
        }
        return (flat, inputRoot.Id, branchOf);
    }

    public string ExportSvg(int width = 0, int height = 0)
    {
        var tokens = ArcThemeManager.PeekTokens();
        float pad = 18f;
        float headerH = !string.IsNullOrEmpty(Title) ? 24f : 0f;
        var (flat, rootId, branchOf) = BuildExportHierarchy();
        float defaultW = Width > 0f ? Width : 640f;
        float defaultH = pad * 2f + headerH + MathF.Max(160f, Height);
        var (w, h) = ArcChartExporter.ResolveSize(width, height, defaultW, defaultH);

        var svg = new ChartSvgWriter(w, h, !string.IsNullOrEmpty(Label) ? Label : (Title ?? "Treemap"), tokens.Surface, tokens.Border);
        if (!string.IsNullOrEmpty(Title))
        {
            svg.Text(pad, pad + 13f, Title, 13f, tokens.Foreground, "start", 600);
        }

        var rootFlat = flat[rootId];
        if (rootFlat.Value <= 0.0)
        {
            svg.Text(w * 0.5f, h * 0.5f, EmptyLabel, 13f, tokens.TextMuted, "middle");
            return svg.ToString();
        }

        var view = new Rect(pad, pad + headerH, MathF.Max(40f, w - pad * 2f), MathF.Max(40f, h - pad * 2f - headerH));
        var rects = TreemapLayout.Arrange(flat, rootId, view);
        Color[] palette = [tokens.Series1, tokens.Series2, tokens.Series3, tokens.Series4, tokens.Accent, tokens.Success];

        foreach (var (id, rect) in rects)
        {
            if (rect.Width < 1f || rect.Height < 1f) continue;
            var node = flat[id];
            int bi = branchOf.TryGetValue(id, out int b) ? b : 0;
            Color baseCol = node.Source.Color ?? palette[((bi % palette.Length) + palette.Length) % palette.Length];
            bool isBranch = node.ChildIds.Count > 0;
            Color fill = isBranch ? Oklch.MixOklab(tokens.Surface, baseCol, 0.22) : baseCol;
            svg.Rect(rect.X, rect.Y, rect.Width, rect.Height, fill, 4f, tokens.Surface, 1f);
            if (rect.Width >= 42f && rect.Height >= 22f)
            {
                Color ink = isBranch ? tokens.Foreground : HeatmapMath.ContrastInk(fill);
                svg.Text(rect.X + 6f, rect.Y + 14f, node.Label, 10.5f, ink, "start", isBranch ? 600 : 500);
            }
        }
        return svg.ToString();
    }

    public byte[] ExportPng(int width = 0, int height = 0)
    {
        var tokens = ArcThemeManager.PeekTokens();
        float pad = 18f;
        float headerH = !string.IsNullOrEmpty(Title) ? 22f : 0f;
        var (flat, rootId, branchOf) = BuildExportHierarchy();
        float defaultW = Width > 0f ? Width : 640f;
        float defaultH = pad * 2f + headerH + MathF.Max(160f, Height);
        var (w, h) = ArcChartExporter.ResolveSize(width, height, defaultW, defaultH);

        var canvas = new ChartPngRasterizer(w, h, tokens.Surface);
        canvas.StrokeRoundedRect(0.5f, 0.5f, w - 1f, h - 1f, 8f, 1f, tokens.Border);
        if (!string.IsNullOrEmpty(Title)) canvas.DrawText(Title, pad, pad, tokens.Foreground);

        if (flat[rootId].Value <= 0.0)
        {
            canvas.DrawText(EmptyLabel, w * 0.5f, h * 0.5f - 3f, tokens.TextMuted, align: 1);
            return canvas.ToPngBytes();
        }

        var view = new Rect(pad, pad + headerH, MathF.Max(40f, w - pad * 2f), MathF.Max(40f, h - pad * 2f - headerH));
        var rects = TreemapLayout.Arrange(flat, rootId, view);
        Color[] palette = [tokens.Series1, tokens.Series2, tokens.Series3, tokens.Series4, tokens.Accent, tokens.Success];

        foreach (var (id, rect) in rects)
        {
            if (rect.Width < 1f || rect.Height < 1f) continue;
            var node = flat[id];
            int bi = branchOf.TryGetValue(id, out int b) ? b : 0;
            Color baseCol = node.Source.Color ?? palette[((bi % palette.Length) + palette.Length) % palette.Length];
            bool isBranch = node.ChildIds.Count > 0;
            Color fill = isBranch ? Oklch.MixOklab(tokens.Surface, baseCol, 0.22) : baseCol;
            canvas.FillRoundedRect(rect.X, rect.Y, rect.Width, rect.Height, 4f, fill);
            if (rect.Width >= 42f && rect.Height >= 20f)
            {
                Color ink = isBranch ? tokens.Foreground : HeatmapMath.ContrastInk(fill);
                canvas.DrawText(node.Label, rect.X + 5f, rect.Y + 6f, ink);
            }
        }
        return canvas.ToPngBytes();
    }
}
