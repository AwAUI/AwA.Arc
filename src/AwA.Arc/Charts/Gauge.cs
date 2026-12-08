using System;
using System.Globalization;
using AwA.Arc.Motion;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.UI;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc;

/// <summary>
/// 220-degree radial gauge with a theme-reactive track, rounded progress arc, and centered numeric readout.
/// </summary>
public sealed partial class Gauge : Component
{
    private readonly MotionValue _motion = new(0);
    private bool _initialized;

    public double Value { get; set; }
    public double Min { get; set; }
    public double Max { get; set; } = 100.0;
    public string? Label { get; set; }
    public string? Unit { get; set; }
    public float Size { get; set; } = 180f;
    public float StrokeWidth { get; set; } = 14f;
    public Color? FillColor { get; set; }
    public string? Class { get; set; }
    public AttributeDictionary? Rest { get; set; }

    protected override void OnUnmount()
    {
        _motion.Dispose();
    }

    protected override Node Build()
    {
        var tokens = ArcThemeManager.Tokens;
        var motionLevel = ArcThemeManager.MotionLevel;
        float size = MathF.Max(80f, Size);
        float strokeWidth = Math.Clamp(StrokeWidth, 4f, size * 0.25f);
        double min = Min;
        double max = Max > min ? Max : min + 1.0;
        double clamped = Math.Clamp(Value, min, max);

        UseEffect(() =>
        {
            if (!_initialized)
            {
                _initialized = true;
                _motion.Jump(clamped);
                return null;
            }

            if (motionLevel != ArcMotionLevel.Full)
            {
                _motion.Jump(clamped);
            }
            else
            {
                _motion.AnimateTo(Root?.Clock, clamped, ArcSpring.Smooth);
            }

            return null;
        }, clamped, motionLevel);

        double animated = _motion.Value;
        double displayValue = Math.Clamp(_initialized ? animated : clamped, min, max);
        double progress = (displayValue - min) / (max - min);

        Color trackColor = tokens.ControlTrack;
        Color fillColor = FillColor ?? tokens.Series1;

        string boxStyle = string.Format(CultureInfo.InvariantCulture, "width: {0:0.##}px; height: {0:0.##}px;", size);

        var surface = new PaintSurface((dc, bounds) => DrawGauge(dc, bounds, (float)progress, strokeWidth, trackColor, fillColor))
        {
            Width = size,
            Height = size,
            Style = boxStyle,
            Class = "block",
        };

        var valueChildren = new NodeList(2);
        valueChildren.Add(new Span(displayValue.ToString("0.#", CultureInfo.CurrentCulture))
        {
            Class = "text-2xl font-semibold tabular-nums text-foreground",
        });
        if (!string.IsNullOrEmpty(Unit))
        {
            valueChildren.Add(new Span(Unit)
            {
                Class = "text-sm font-medium text-muted ml-0.5",
            });
        }

        var readoutChildren = new NodeList(2);
        readoutChildren.Add(new UIText { Class = "inline-flex items-baseline", Children = valueChildren });
        if (!string.IsNullOrEmpty(Label))
        {
            readoutChildren.Add(new UIText(Label)
            {
                Class = "text-xs text-secondary mt-1 truncate max-w-[120px]",
            });
        }

        var content = new Div
        {
            Class = "relative inline-flex items-center justify-center",
            Style = boxStyle,
            Children =
            [
                surface,
                new Div
                {
                    Class = "absolute inset-0 flex flex-col items-center justify-center pt-3 text-center pointer-events-none",
                    Children = readoutChildren,
                },
            ],
        };

        return ArcParts.Style(
            content,
            "arc-gauge",
            "inline-flex items-center justify-center",
            Class,
            Rest);
    }

    private static void DrawGauge(
        DrawingContext dc,
        Rect bounds,
        float progress,
        float strokeWidth,
        Color trackColor,
        Color fillColor)
    {
        if (bounds.Width <= 0 || bounds.Height <= 0)
        {
            return;
        }

        float minSide = MathF.Min(bounds.Width, bounds.Height);
        float radius = MathF.Max(8f, (minSide - strokeWidth) * 0.5f - 4f);
        var center = new Point(bounds.Center.X, bounds.Center.Y + minSide * 0.04f);

        // 220-degree arc centered symmetrically over the top (-200 deg to +20 deg)
        const float degToRad = MathF.PI / 180f;
        const float startAngle = -200f * degToRad;
        const float totalSweep = 220f * degToRad;

        var trackPath = new PathBuilder();
        trackPath.AddArc(center, radius, radius, startAngle, totalSweep);
        dc.StrokePath(trackPath.ToPath(), trackColor, new Stroke(strokeWidth, StrokeCap.Round, StrokeJoin.Round));

        if (progress > 0.001f)
        {
            float fillSweep = totalSweep * Math.Clamp(progress, 0f, 1f);
            var fillPath = new PathBuilder();
            fillPath.AddArc(center, radius, radius, startAngle, fillSweep);
            dc.StrokePath(fillPath.ToPath(), fillColor, new Stroke(strokeWidth, StrokeCap.Round, StrokeJoin.Round));
        }
    }
}
