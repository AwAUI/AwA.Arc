using System;
using System.Collections.Generic;
using System.Globalization;
using AwA.Arc.Motion;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.UI;

namespace AwA.Arc;

/// <summary>
/// Compact inline sparkline chart rendered on a <see cref="PaintSurface"/> with optional translucent area fill and end-dot glow.
/// </summary>
public sealed partial class Sparkline : Component
{
    private readonly MotionValue _drawProgress = new(1.0);
    private bool _mounted;

    public IReadOnlyList<double> Values { get; set; } = Array.Empty<double>();
    public float Width { get; set; } = 140f;
    public float Height { get; set; } = 36f;
    public Color? StrokeColor { get; set; }
    public bool ShowArea { get; set; } = true;
    public bool ShowEndDot { get; set; } = true;
    public bool AnimateOnMount { get; set; }
    public string? Class { get; set; }
    public AttributeDictionary? Rest { get; set; }

    protected override void OnUnmount()
    {
        _drawProgress.Dispose();
    }

    protected override Node Build()
    {
        var tokens = ArcThemeManager.Tokens;
        var motionLevel = ArcThemeManager.MotionLevel;
        var values = Values;
        float width = MathF.Max(16f, Width);
        float height = MathF.Max(12f, Height);
        var strokeColor = StrokeColor ?? tokens.Series1;
        var surfaceColor = tokens.Surface;
        bool showArea = ShowArea;
        bool showEndDot = ShowEndDot;
        bool animateOnMount = AnimateOnMount;

        UseEffect(() =>
        {
            if (_mounted)
            {
                return null;
            }
            _mounted = true;

            var clock = Root?.Clock;
            if (!animateOnMount || motionLevel != ArcMotionLevel.Full || clock is null)
            {
                _drawProgress.Jump(1.0);
                return null;
            }

            _drawProgress.Jump(0.0);
            _drawProgress.AnimateTo(clock, 1.0, ArcSpring.Smooth);
            return null;
        }, animateOnMount, motionLevel);

        double animatedProgress = _drawProgress.Value;
        float drawProgress = animateOnMount ? (float)Math.Clamp(animatedProgress, 0.0, 1.0) : 1f;

        string sizeStyle = string.Format(
            CultureInfo.InvariantCulture,
            "width: {0:0.##}px; height: {1:0.##}px;",
            width,
            height);

        var surface = new PaintSurface((dc, bounds) => DrawSparkline(dc, bounds, values, strokeColor, surfaceColor, showArea, showEndDot, drawProgress))
        {
            Width = width,
            Height = height,
            Style = sizeStyle,
            Class = "block",
        };

        return ArcParts.Style(
            new Div { Children = [surface] },
            "arc-sparkline",
            "inline-flex items-center",
            Class,
            Rest);
    }

    private static void DrawSparkline(
        DrawingContext dc,
        Rect bounds,
        IReadOnlyList<double>? values,
        Color strokeColor,
        Color surfaceColor,
        bool showArea,
        bool showEndDot,
        float drawProgress)
    {
        if (values is null || values.Count == 0 || bounds.Width <= 0 || bounds.Height <= 0)
        {
            return;
        }

        double min = double.PositiveInfinity;
        double max = double.NegativeInfinity;
        int validCount = 0;

        for (int i = 0; i < values.Count; i++)
        {
            double v = values[i];
            if (double.IsNaN(v) || double.IsInfinity(v)) continue;
            validCount++;
            if (v < min) min = v;
            if (v > max) max = v;
        }

        if (validCount == 0)
        {
            return;
        }

        if (Math.Abs(max - min) < 1e-9)
        {
            min -= 1.0;
            max += 1.0;
        }

        float padX = showEndDot ? 6f : 3f;
        float padY = 5f;
        float plotW = MathF.Max(1f, bounds.Width - padX * 2f);
        float plotH = MathF.Max(1f, bounds.Height - padY * 2f);
        float left = bounds.Left + padX;
        float top = bounds.Top + padY;
        float bottom = top + plotH;

        var pts = new List<Point>(validCount);
        int denom = Math.Max(1, values.Count - 1);
        for (int i = 0; i < values.Count; i++)
        {
            double v = values[i];
            if (double.IsNaN(v) || double.IsInfinity(v)) continue;
            float nx = values.Count == 1 ? 0.5f : (float)i / denom;
            float ny = (float)((v - min) / (max - min));
            pts.Add(new Point(left + nx * plotW, bottom - ny * plotH));
        }

        if (pts.Count == 0)
        {
            return;
        }

        if (showArea && pts.Count >= 2 && drawProgress > 0.001f)
        {
            var area = new PathBuilder();
            area.MoveTo(pts[0]);
            for (int i = 1; i < pts.Count; i++)
            {
                area.LineTo(pts[i]);
            }
            area.LineTo(pts[^1].X, bottom);
            area.LineTo(pts[0].X, bottom);
            area.Close();
            dc.FillPath(area.ToPath(), ArcColor.WithOpacity(strokeColor, 0.16 * drawProgress));
        }

        if (pts.Count >= 2 && drawProgress > 0.001f)
        {
            var line = new PathBuilder();
            line.MoveTo(pts[0]);
            float totalLength = 0f;
            for (int i = 1; i < pts.Count; i++)
            {
                line.LineTo(pts[i]);
                float dx = pts[i].X - pts[i - 1].X;
                float dy = pts[i].Y - pts[i - 1].Y;
                totalLength += MathF.Sqrt(dx * dx + dy * dy);
            }

            Stroke stroke = drawProgress < 0.999f && totalLength > 0.01f
                ? new Stroke(2f, StrokeCap.Round, StrokeJoin.Round, dashes: [totalLength * drawProgress, totalLength + 4f], dashOffset: 0f)
                : new Stroke(2f, StrokeCap.Round, StrokeJoin.Round);
            dc.StrokePath(line.ToPath(), strokeColor, stroke);
        }

        if (showEndDot && drawProgress > 0.85f)
        {
            float dotAlpha = drawProgress >= 0.999f ? 1f : Math.Clamp((drawProgress - 0.85f) / 0.15f, 0f, 1f);
            var last = pts[^1];
            dc.FillCircle(last, 5.5f, ArcColor.WithOpacity(strokeColor, 0.24 * dotAlpha));
            dc.FillCircle(last, 3.2f, dotAlpha >= 0.999f ? strokeColor : ArcColor.WithOpacity(strokeColor, dotAlpha));
            dc.FillCircle(last, 1.3f, dotAlpha >= 0.999f ? surfaceColor : ArcColor.WithOpacity(surfaceColor, dotAlpha));
        }
    }
}
