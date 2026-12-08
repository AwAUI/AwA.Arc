using System;

namespace AwA.Arc.Terminal;

/// <summary>Pixel cell geometry derived from font size and line height multiplier.</summary>
public readonly record struct CellMetrics(
    float CellWidth,
    float CellHeight,
    float Baseline,
    float UnderlineY,
    float StrikethroughY,
    float StrokeThickness)
{
    public static CellMetrics FromFont(float fontSize, double lineHeight = 1.2)
    {
        float fs = Math.Clamp(fontSize, 8f, 48f);
        float lh = (float)Math.Clamp(lineHeight, 0.9, 2.5);
        float cellWidth = MathF.Max(6f, MathF.Round(fs * 0.6f));
        float cellHeight = MathF.Max(10f, MathF.Round(fs * lh));
        float baseline = MathF.Round(cellHeight * 0.78f);
        float underlineY = MathF.Min(cellHeight - 1.5f, baseline + MathF.Max(1.5f, fs * 0.12f));
        float strikeY = MathF.Round(cellHeight * 0.52f);
        float stroke = MathF.Max(1f, MathF.Round(fs / 13f));
        return new CellMetrics(cellWidth, cellHeight, baseline, underlineY, strikeY, stroke);
    }
}
