using System;
using System.Globalization;
using AwAUI;

namespace AwA.Arc;

public sealed partial class Gauge : IChartExportable
{
    private (Color Ring, double Frac, string ValueText) ResolveExportGauge(ArcDesignTokens tokens)
    {
        double lo = double.IsFinite(_min) ? _min : 0.0;
        double hi = double.IsFinite(_max) && _max > lo ? _max : lo + 100.0;
        double v = Math.Clamp(double.IsFinite(Value) ? Value : lo, lo, hi);
        double frac = (v - lo) / (hi - lo);

        GaugeTone activeTone = Tone;
        Color? explicitCol = FillColor;
        if (!explicitCol.HasValue && _thresholds.Count > 0)
        {
            double bestFrom = double.NegativeInfinity;
            for (int i = 0; i < _thresholds.Count; i++)
            {
                var t = _thresholds[i];
                if (t is not null && v >= t.From && t.From >= bestFrom)
                {
                    bestFrom = t.From;
                    activeTone = t.Tone;
                    explicitCol = t.Color;
                }
            }
        }

        Color ring = explicitCol ?? activeTone switch
        {
            GaugeTone.Success => tokens.Success,
            GaugeTone.Warning => tokens.Warning,
            GaugeTone.Danger => tokens.Danger,
            _ => tokens.Accent,
        };

        bool asPct = ShowAsPercent ?? (string.IsNullOrEmpty(Unit) || string.Equals(Unit, "%", StringComparison.Ordinal));
        string text = ValueFormatter is not null
            ? ValueFormatter(v)
            : (asPct ? $"{(int)Math.Round(frac * 100.0)}%" : $"{v.ToString("0.#", CultureInfo.InvariantCulture)}{Unit}");
        return (ring, frac, text);
    }

    public string ExportSvg(int width = 0, int height = 0)
    {
        var tokens = ArcThemeManager.PeekTokens();
        var (ring, frac, valueText) = ResolveExportGauge(tokens);
        bool showLeg = ShowLegend && _thresholds.Count > 0;
        float defaultW = MathF.Max(200f, _size + 40f);
        float defaultH = MathF.Max(200f, _size + (string.IsNullOrEmpty(Label) ? 40f : 68f) + (showLeg ? 28f : 0f));
        var (w, h) = ArcChartExporter.ResolveSize(width, height, defaultW, defaultH);

        float legendH = showLeg ? 26f : 0f;
        float captionH = !string.IsNullOrEmpty(Label) ? 28f : 0f;
        float cx = w * 0.5f;
        float cy = (h - legendH - captionH) * 0.52f;
        float stroke = MathF.Max(8f, MathF.Min(w, h - legendH - captionH) * 0.085f);
        float radius = MathF.Max(24f, MathF.Min(w, h - legendH - captionH) * 0.5f - stroke - 12f);

        double sweepDeg = Math.Clamp(SweepAngle, 60.0, 359.5);
        double sweepRad = sweepDeg * Math.PI / 180.0;
        double startDeg = StartAngle ?? (-90.0 - sweepDeg * 0.5);
        double startRad = startDeg * Math.PI / 180.0;

        var svg = new ChartSvgWriter(w, h, !string.IsNullOrEmpty(Label) ? Label : "Gauge", tokens.Surface, tokens.Border);
        Color track = TrackColor ?? Oklch.WithAlpha(ring, GaugeMath.TrackOpacity);
        svg.Path(ChartSvgWriter.ArcPathD(cx, cy, radius, startRad, sweepRad), null, track, stroke, roundCap: true);
        if (frac > 0.001)
        {
            svg.Path(ChartSvgWriter.ArcPathD(cx, cy, radius, startRad, sweepRad * frac), null, ring, stroke, roundCap: true);
        }

        svg.Text(cx, cy + radius * 0.14f, valueText, MathF.Max(18f, radius * 0.42f), tokens.Foreground, "middle", 600, tabular: true);
        if (!string.IsNullOrEmpty(Label))
        {
            svg.Text(cx, h - legendH - 14f, Label, 12f, tokens.TextSecondary, "middle", 500);
        }
        if (showLeg)
        {
            float lx = 18f;
            float ly = h - 14f;
            for (int i = 0; i < _thresholds.Count; i++)
            {
                var t = _thresholds[i];
                if (t is null) continue;
                Color bc = t.Color ?? t.Tone switch
                {
                    GaugeTone.Success => tokens.Success,
                    GaugeTone.Warning => tokens.Warning,
                    GaugeTone.Danger => tokens.Danger,
                    _ => tokens.Accent,
                };
                string lbl = !string.IsNullOrEmpty(t.Label) ? t.Label! : $">={t.From:0.#}";
                svg.Circle(lx + 4f, ly - 3.5f, 4f, bc);
                svg.Text(lx + 12f, ly, lbl, 10f, tokens.TextMuted);
                lx += 24f + lbl.Length * 5.8f;
                if (lx > w - 32f) break;
            }
        }
        return svg.ToString();
    }

    public byte[] ExportPng(int width = 0, int height = 0)
    {
        var tokens = ArcThemeManager.PeekTokens();
        var (ring, frac, valueText) = ResolveExportGauge(tokens);
        bool showLeg = ShowLegend && _thresholds.Count > 0;
        float defaultW = MathF.Max(200f, _size + 40f);
        float defaultH = MathF.Max(200f, _size + (string.IsNullOrEmpty(Label) ? 40f : 68f) + (showLeg ? 28f : 0f));
        var (w, h) = ArcChartExporter.ResolveSize(width, height, defaultW, defaultH);

        float legendH = showLeg ? 24f : 0f;
        float captionH = !string.IsNullOrEmpty(Label) ? 24f : 0f;
        float cx = w * 0.5f;
        float cy = (h - legendH - captionH) * 0.52f;
        float stroke = MathF.Max(8f, MathF.Min(w, h - legendH - captionH) * 0.085f);
        float radius = MathF.Max(24f, MathF.Min(w, h - legendH - captionH) * 0.5f - stroke - 12f);

        double sweepDeg = Math.Clamp(SweepAngle, 60.0, 359.5);
        double sweepRad = sweepDeg * Math.PI / 180.0;
        double startDeg = StartAngle ?? (-90.0 - sweepDeg * 0.5);
        double startRad = startDeg * Math.PI / 180.0;

        var canvas = new ChartPngRasterizer(w, h, tokens.Surface);
        canvas.StrokeRoundedRect(0.5f, 0.5f, w - 1f, h - 1f, 8f, 1f, tokens.Border);
        Color track = TrackColor ?? Oklch.WithAlpha(ring, GaugeMath.TrackOpacity);
        canvas.StrokeArc(cx, cy, radius, startRad, sweepRad, stroke, track, roundCap: true);
        if (frac > 0.001)
        {
            canvas.StrokeArc(cx, cy, radius, startRad, sweepRad * frac, stroke, ring, roundCap: true);
        }
        canvas.DrawText(valueText, cx, cy - 5f, tokens.Foreground, scale: radius >= 50f ? 2 : 1, align: 1);
        if (!string.IsNullOrEmpty(Label))
        {
            canvas.DrawText(Label, cx, h - legendH - 16f, tokens.TextSecondary, scale: 1, align: 1);
        }
        return canvas.ToPngBytes();
    }
}
