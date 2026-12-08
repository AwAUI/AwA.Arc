using System;
using System.Collections.Generic;
using System.Globalization;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.UI;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc;

/// <summary>Event producer node inside <see cref="DataFlow"/>.</summary>
public sealed record DataFlowSource(string Name, string Detail);

/// <summary>
/// Animated streaming data pipeline illustration showing events flowing from multiple sources
/// into an event stream, through batch validation &amp; filtering, and into a warehouse and live dashboards.
/// </summary>
public sealed partial class DataFlow : Illustration
{
    public static readonly IReadOnlyList<DataFlowSource> DefaultSources =
    [
        new("Web app", "clickstream"),
        new("Mobile app", "telemetry"),
        new("Webhooks", "partner API"),
    ];

    /// <summary>Event ingestion rate per second (1–60; default 18).</summary>
    public double EventsPerSecond { get; set; } = 18.0;

    /// <summary>Fraction of events filtered out during transform (0–0.5; default 0.14).</summary>
    public double FilterRatio { get; set; } = 0.14;

    /// <summary>Upstream event sources (1–4).</summary>
    public IReadOnlyList<DataFlowSource>? Sources { get; set; }

    protected override string SlotName => "arc-illustration-data-flow";

    protected override string EffectiveTitle => Title ?? "Event data pipeline";

    protected override string? EffectiveBadge => Badge ?? string.Format(
        CultureInfo.InvariantCulture,
        "{0:0} events/s",
        Math.Clamp(EventsPerSecond, 1.0, 60.0));

    protected override string? EffectiveCaption(float phase)
    {
        if (!string.IsNullOrEmpty(Caption)) return Caption;
        double rate = Math.Clamp(EventsPerSecond, 1.0, 60.0);
        double filterPct = Math.Clamp(FilterRatio, 0.0, 0.5) * 100.0;
        return phase switch
        {
            < 0.33f => string.Format(CultureInfo.InvariantCulture, "Sources emit {0:0} events/s into the ordered event stream.", rate),
            < 0.66f => string.Format(CultureInfo.InvariantCulture, "Transform validates batches and filters {0:0}% noisy records.", filterPct),
            _ => "Enriched records commit to the warehouse and fan out to live dashboards.",
        };
    }

    protected override Node? BuildStageOverlay(float phase)
    {
        var sources = Sources is { Count: > 0 } ? Sources : DefaultSources;
        int stored = (int)Math.Round(Math.Clamp(EventsPerSecond, 1.0, 60.0) * (1.0 - Math.Clamp(FilterRatio, 0.0, 0.5)) * (12 + phase * 40));

        var labels = new Div
        {
            Class = "pointer-events-none absolute inset-x-0 bottom-2 flex items-center justify-around px-4 text-[10px] font-medium text-secondary",
            Children =
            [
                new UIText(sources.Count.ToString(CultureInfo.InvariantCulture) + " Sources"),
                new UIText("Event Stream"),
                new UIText("Transform"),
                new UIText("Warehouse (" + stored.ToString(CultureInfo.InvariantCulture) + ")"),
            ],
        };
        return labels;
    }

    protected override void PaintScene(DrawingContext dc, Rect bounds, float phase, IllustrationPalette p)
    {
        PaintBackgroundGrid(dc, bounds, p);

        var sources = Sources is { Count: > 0 } ? Sources : DefaultSources;
        int srcCount = Math.Clamp(sources.Count, 1, 4);

        float col1 = bounds.X + bounds.Width * 0.13f;
        float col2 = bounds.X + bounds.Width * 0.37f;
        float col3 = bounds.X + bounds.Width * 0.62f;
        float col4 = bounds.X + bounds.Width * 0.86f;
        float midY = bounds.Y + bounds.Height * 0.45f;

        float srcSpan = MathF.Min(116f, bounds.Height * 0.62f);
        for (int i = 0; i < srcCount; i++)
        {
            float sy = srcCount == 1
                ? midY
                : midY - srcSpan * 0.5f + srcSpan * ((float)i / (srcCount - 1));

            var start = new Point(col1 + 26f, sy);
            var end = new Point(col2 - 30f, midY);
            PaintConnector(dc, start, end, p.BorderStrong);

            // Animated event packet from source -> stream
            float t = (phase * 2.2f + i * 0.27f) % 1f;
            dc.FillCircle(new Point(Lerp(start.X, end.X, t), Lerp(start.Y, end.Y, t)), 3.5f, p.Series1);

            PaintNodeBox(dc, new Rect(col1 - 26f, sy - 14f, 52f, 28f), p.Surface, p.BorderStrong, highlighted: t < 0.2f, p.Accent);
            dc.FillCircle(new Point(col1 - 14f, sy), 3f, p.Series1);
        }

        // Stream -> Transform
        var sToT0 = new Point(col2 + 30f, midY);
        var sToT1 = new Point(col3 - 30f, midY);
        PaintConnector(dc, sToT0, sToT1, p.BorderStrong, 2f);
        for (int k = 0; k < 3; k++)
        {
            float t = (phase * 1.8f + k * 0.33f) % 1f;
            dc.FillCircle(new Point(Lerp(sToT0.X, sToT1.X, t), midY), 3.5f, p.Accent);
        }

        // Transform -> Warehouse (top) and Live Dashboards (bottom)
        float whY = midY - 34f;
        float dashY = midY + 34f;
        PaintConnector(dc, new Point(col3 + 30f, midY), new Point(col4 - 28f, whY), p.BorderStrong);
        PaintConnector(dc, new Point(col3 + 30f, midY), new Point(col4 - 28f, dashY), p.BorderStrong);

        float tOut = (phase * 2.0f + 0.15f) % 1f;
        dc.FillCircle(new Point(Lerp(col3 + 30f, col4 - 28f, tOut), Lerp(midY, whY, tOut)), 4f, p.Success);
        float tDash = (phase * 2.0f + 0.55f) % 1f;
        dc.FillCircle(new Point(Lerp(col3 + 30f, col4 - 28f, tDash), Lerp(midY, dashY, tDash)), 3.5f, p.Series2);

        // Filtered drop indicator
        if (FilterRatio > 0.01)
        {
            float dropT = (phase * 1.5f) % 1f;
            float dropY = midY + 20f + dropT * 32f;
            dc.FillCircle(new Point(col3, dropY), 2.5f, new Color(p.Warning.R, p.Warning.G, p.Warning.B, 1f - dropT));
        }

        // Stream, Transform, Warehouse, Dashboards boxes
        PaintNodeBox(dc, new Rect(col2 - 30f, midY - 22f, 60f, 44f), p.Surface, p.BorderStrong, highlighted: phase < 0.35f, p.Accent);
        PaintNodeBox(dc, new Rect(col3 - 30f, midY - 22f, 60f, 44f), p.Surface, p.BorderStrong, highlighted: phase is >= 0.35f and < 0.7f, p.Series2);
        PaintNodeBox(dc, new Rect(col4 - 28f, whY - 16f, 56f, 32f), p.Surface, p.BorderStrong, highlighted: phase >= 0.7f, p.Success);
        PaintNodeBox(dc, new Rect(col4 - 28f, dashY - 16f, 56f, 32f), p.Surface, p.BorderStrong, highlighted: phase >= 0.7f, p.Series2);
    }
}
