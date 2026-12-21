using System;
using System.Collections.Generic;
using System.Globalization;
using AwAUI;
using AwAUI.Graphics;

namespace AwA.Arc;

public sealed partial class ActivityHeatmap : IChartExportable
{
    public string ExportSvg(int width = 0, int height = 0)
    {
        var tokens = ArcThemeManager.PeekTokens();
        var model = ActivityHeatmapModel.Build(Days, FirstDayOfWeek, Thresholds, EffectiveCulture);
        var colors = ActivityHeatmapMath.BuildLevelColors(tokens, AccentColor, Palette);
        float pad = 20f;
        float headerH = ShowHeader ? 24f : 0f;
        float legendH = ShowLegend ? 24f : 0f;
        float monthH = ShowMonths ? 18f : 0f;
        float weekW = ShowWeekdays ? 28f : 0f;
        float gap = (float)EffectiveGap;
        float defaultCell = 12f;
        float defaultW = MathF.Max(320f, pad * 2f + weekW + model.Weeks * (defaultCell + gap));
        float defaultH = pad * 2f + headerH + monthH + 7f * (defaultCell + gap) + legendH;
        var (w, h) = ArcChartExporter.ResolveSize(width, height, defaultW, defaultH);

        float cellW = MathF.Max(3f, (w - pad * 2f - weekW - Math.Max(0, model.Weeks - 1) * gap) / Math.Max(1, model.Weeks));
        float cellH = MathF.Max(3f, (h - pad * 2f - headerH - monthH - legendH - 6f * gap) / 7f);
        float cell = MathF.Min(cellW, cellH);
        float gx = pad + weekW;
        float gy = pad + headerH + monthH;

        var svg = new ChartSvgWriter(w, h, EffectiveLabel, tokens.Surface, tokens.Border);
        if (ShowHeader)
        {
            string heading = !string.IsNullOrEmpty(Title) ? Title! : Summary;
            svg.Text(pad, pad + 13f, heading, 13f, tokens.Foreground, "start", 600);
        }
        if (ShowMonths)
        {
            for (int i = 0; i < model.Months.Count; i++)
            {
                var (_, col, lbl) = model.Months[i];
                svg.Text(gx + col * (cell + gap), pad + headerH + 11f, lbl, 9.5f, tokens.TextMuted);
            }
        }
        if (ShowWeekdays)
        {
            var fmt = EffectiveCulture.DateTimeFormat;
            int[] rows = [0, 2, 4];
            for (int i = 0; i < rows.Length; i++)
            {
                int row = rows[i];
                var dow = (DayOfWeek)(((int)FirstDayOfWeek + row) % 7);
                svg.Text(pad + weekW - 6f, gy + row * (cell + gap) + cell * 0.72f, fmt.GetAbbreviatedDayName(dow), 9f, tokens.TextMuted, "end");
            }
        }

        for (int i = 0; i < model.Length; i++)
        {
            var (col, row) = model.PositionOf(i);
            float cx = gx + col * (cell + gap);
            float cy = gy + row * (cell + gap);
            svg.Rect(cx, cy, cell, cell, colors[model.Levels[i]], MathF.Min(3f, cell * 0.22f));
        }

        if (ShowLegend)
        {
            float ly = gy + 7f * (cell + gap) + 8f;
            float sx = w - pad - 5f * 13f - 34f;
            svg.Text(sx - 6f, ly + 8.5f, "Less", 9.5f, tokens.TextMuted, "end");
            for (int l = 0; l < 5; l++)
            {
                svg.Rect(sx + l * 13f, ly, 10f, 10f, colors[l], 2f);
            }
            svg.Text(sx + 5f * 13f + 4f, ly + 8.5f, "More", 9.5f, tokens.TextMuted, "start");
        }

        return svg.ToString();
    }

    public byte[] ExportPng(int width = 0, int height = 0)
    {
        var tokens = ArcThemeManager.PeekTokens();
        var model = ActivityHeatmapModel.Build(Days, FirstDayOfWeek, Thresholds, EffectiveCulture);
        var colors = ActivityHeatmapMath.BuildLevelColors(tokens, AccentColor, Palette);
        float pad = 20f;
        float headerH = ShowHeader ? 22f : 0f;
        float legendH = ShowLegend ? 22f : 0f;
        float monthH = ShowMonths ? 16f : 0f;
        float weekW = ShowWeekdays ? 28f : 0f;
        float gap = (float)EffectiveGap;
        float defaultCell = 12f;
        float defaultW = MathF.Max(320f, pad * 2f + weekW + model.Weeks * (defaultCell + gap));
        float defaultH = pad * 2f + headerH + monthH + 7f * (defaultCell + gap) + legendH;
        var (w, h) = ArcChartExporter.ResolveSize(width, height, defaultW, defaultH);

        var canvas = new ChartPngRasterizer(w, h, tokens.Surface);
        canvas.StrokeRoundedRect(0.5f, 0.5f, w - 1f, h - 1f, 8f, 1f, tokens.Border);
        if (ShowHeader)
        {
            string heading = !string.IsNullOrEmpty(Title) ? Title! : Summary;
            canvas.DrawText(heading, pad, pad, tokens.Foreground);
        }

        float cellW = MathF.Max(3f, (w - pad * 2f - weekW - Math.Max(0, model.Weeks - 1) * gap) / Math.Max(1, model.Weeks));
        float cellH = MathF.Max(3f, (h - pad * 2f - headerH - monthH - legendH - 6f * gap) / 7f);
        float cell = MathF.Min(cellW, cellH);
        float gx = pad + weekW;
        float gy = pad + headerH + monthH;

        for (int i = 0; i < model.Length; i++)
        {
            var (col, row) = model.PositionOf(i);
            canvas.FillRoundedRect(gx + col * (cell + gap), gy + row * (cell + gap), cell, cell, MathF.Min(2.5f, cell * 0.2f), colors[model.Levels[i]]);
        }

        if (ShowLegend)
        {
            float ly = gy + 7f * (cell + gap) + 8f;
            float sx = w - pad - 5f * 13f - 34f;
            canvas.DrawText("Less", sx - 6f, ly + 1.5f, tokens.TextMuted, align: 2);
            for (int l = 0; l < 5; l++)
            {
                canvas.FillRoundedRect(sx + l * 13f, ly, 10f, 10f, 2f, colors[l]);
            }
            canvas.DrawText("More", sx + 5f * 13f + 4f, ly + 1.5f, tokens.TextMuted);
        }

        return canvas.ToPngBytes();
    }
}
