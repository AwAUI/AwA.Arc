using System;
using System.Globalization;
using System.Numerics;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Graphics.Text;
using AwAUI.Text;

namespace AwA.Arc;

/// <summary>
/// Zero-allocation per-frame vector &amp; typography renderer for <see cref="ProgressRing"/> on AwAUI's
/// <see cref="DrawingSurface"/>, reproducing <c>TKCode.Arc</c>'s <c>ProgressRingTrack</c> and
/// <c>ProgressRingReadout</c> 1:1.
/// </summary>
internal sealed class ProgressRingRenderer
{
    private static readonly string[] s_fontFamilies = ["Geist", "Inter", "sans-serif"];
    private static readonly FontFeature[] s_tabularFeatures = [new FontFeature("tnum", 1)];
    private static readonly VectorPath s_checkPath = BuildCheckPath();
    private static readonly Stroke s_checkStroke = new(2.0f, StrokeCap.Round, StrokeJoin.Round);

    private readonly PathBuilder _arcBuilder = new();
    private readonly TextLayout?[] _percentLayouts = new TextLayout?[101];

    // Cached circle path (rebuilt only when bounds size or stroke thickness changes)
    private VectorPath? _circlePath;
    private Size _circleSize;
    private float _circleThickness = float.NaN;

    // Cached text layout parameters
    private TextEngine? _lastTextEngine;
    private float _lastFontSize = float.NaN;
    private Color _lastForeground;

    // Cached custom formatted readout layout
    private string? _customText;
    private TextLayout? _customLayout;

    private static VectorPath BuildCheckPath()
    {
        // Exact Lucide Check icon: M20 6 9 17l-5-5 in 24x24 viewBox
        var pb = new PathBuilder();
        pb.MoveTo(20f, 6f);
        pb.LineTo(9f, 17f);
        pb.LineTo(4f, 12f);
        return pb.ToPath();
    }

    public readonly struct PaintState
    {
        public required float StrokeWidth { get; init; }
        public required float ValueFontSize { get; init; }
        public required float CheckSize { get; init; }
        public required Color TrackColor { get; init; }
        public required Color IndicatorColor { get; init; }
        public required Color CompleteColor { get; init; }
        public required Color ForegroundColor { get; init; }
        public required bool IsIndeterminate { get; init; }
        public required double ShownPercent { get; init; }
        public required double Doneness { get; init; }
        public required double IndeterminateAngleDeg { get; init; }
        public required double IndeterminateSweep { get; init; }
        public required double PulseOpacity { get; init; }
        public required bool ShowsReadout { get; init; }
        public required string? CustomReadoutText { get; init; }
        public required double CheckOpacity { get; init; }
        public required double CheckScale { get; init; }
        public required bool CheckBlurEnabled { get; init; }
    }

    public void Render(DrawingContext dc, TextEngine textEngine, Rect bounds, in PaintState state)
    {
        float thickness = MathF.Max(0.5f, state.StrokeWidth);
        float side = MathF.Min(bounds.Width, bounds.Height);
        if (side <= thickness)
        {
            return;
        }

        EnsureCirclePath(bounds, thickness);
        var center = bounds.Center;
        float radius = (side - thickness) * 0.5f;
        var trackStroke = new Stroke(thickness, StrokeCap.Butt, StrokeJoin.Round);
        var roundStroke = new Stroke(thickness, StrokeCap.Round, StrokeJoin.Round);

        // 1. Circular background track
        if (_circlePath is not null && state.TrackColor.A > 0f)
        {
            dc.StrokePath(_circlePath, state.TrackColor, trackStroke);
        }

        // 2. Indeterminate comet / breathing arc
        if (state.IsIndeterminate)
        {
            double sweepFrac = Math.Clamp(state.IndeterminateSweep, 0.0, 0.9999);
            if (sweepFrac > 0.0001)
            {
                float startRad = (float)((-90.0 + state.IndeterminateAngleDeg) * (Math.PI / 180.0));
                float sweepRad = (float)(sweepFrac * Math.PI * 2.0);
                _arcBuilder.Clear();
                _arcBuilder.AddArc(center, radius, radius, startRad, sweepRad);

                double opacity = Math.Clamp(state.PulseOpacity, 0.0, 1.0);
                Color color = opacity >= 0.999
                    ? state.IndicatorColor
                    : Oklch.WithAlpha(state.IndicatorColor, state.IndicatorColor.A * opacity);
                dc.StrokePath(_arcBuilder.ToPathShared(), color, roundStroke);
            }
            return;
        }

        // 3. Determinate progress arc (clockwise from 12 o'clock) + 200ms-delayed completion crossfade
        double fraction = Math.Clamp(state.ShownPercent / 100.0, 0.0, 1.0);
        if (fraction > 0.0001)
        {
            VectorPath arcPath;
            if (fraction >= 0.9999 && _circlePath is not null)
            {
                arcPath = _circlePath;
            }
            else
            {
                float startRad = -MathF.PI * 0.5f;
                float sweepRad = (float)(fraction * Math.PI * 2.0);
                _arcBuilder.Clear();
                _arcBuilder.AddArc(center, radius, radius, startRad, sweepRad);
                arcPath = _arcBuilder.ToPathShared();
            }

            double done = Math.Clamp(state.Doneness, 0.0, 1.0);
            if (done < 0.9999)
            {
                dc.StrokePath(arcPath, state.IndicatorColor, roundStroke);
            }
            if (done > 0.0001)
            {
                Color completeColor = done >= 0.9999
                    ? state.CompleteColor
                    : Oklch.WithAlpha(state.CompleteColor, state.CompleteColor.A * done);
                dc.StrokePath(arcPath, completeColor, roundStroke);
            }
        }

        // 4. Built-in center readout: cached tabular percentage 0%..100% + completion checkmark
        if (!state.ShowsReadout)
        {
            return;
        }

        double checkFade = Math.Clamp(state.CheckOpacity, 0.0, 1.0);
        double textOpacity = 1.0 - checkFade;

        if (textOpacity > 0.001)
        {
            TextLayout? layout = GetReadoutLayout(
                textEngine,
                state.ValueFontSize,
                state.ForegroundColor,
                state.ShownPercent,
                state.CustomReadoutText);
            if (layout is not null)
            {
                float tx = bounds.X + (bounds.Width - layout.Width) * 0.5f;
                float ty = bounds.Y + (bounds.Height - layout.Height) * 0.5f;
                Color effectiveFg = textOpacity >= 0.999
                    ? state.ForegroundColor
                    : Oklch.WithAlpha(state.ForegroundColor, state.ForegroundColor.A * textOpacity);
                layout.Paint(dc, new Point(tx, ty), new Paint(effectiveFg));
            }
        }

        if (checkFade <= 0.001)
        {
            return;
        }

        float checkSize = MathF.Max(8f, state.CheckSize);
        float scale = (float)Math.Max(0.05, state.CheckScale);
        float glyphScale = (checkSize / 24f) * scale;
        float blurSigma = state.CheckBlurEnabled ? (float)(2.0 * (1.0 - checkFade)) : 0f;

        // Matrix: translate(-12, -12) * scale(glyphScale) * translate(center.X, center.Y)
        var matrix = Matrix3x2.CreateTranslation(-12f, -12f)
                   * Matrix3x2.CreateScale(glyphScale, glyphScale)
                   * Matrix3x2.CreateTranslation(center.X, center.Y);

        if (blurSigma > 0.05f)
        {
            float pad = checkSize * 0.75f + blurSigma * 3f;
            var layerBounds = new Rect(center.X - pad, center.Y - pad, pad * 2f, pad * 2f);
            dc.PushLayer(new LayerOptions(
                (float)checkFade,
                BlendMode.SrcOver,
                layerBounds,
                new Filter(FilterOperation.Blur(blurSigma))));
            dc.Save();
            dc.Transform(matrix);
            dc.StrokePath(s_checkPath, state.CompleteColor, s_checkStroke);
            dc.Restore();
            dc.PopLayer();
        }
        else
        {
            Color checkColor = checkFade >= 0.999
                ? state.CompleteColor
                : Oklch.WithAlpha(state.CompleteColor, state.CompleteColor.A * checkFade);
            dc.Save();
            dc.Transform(matrix);
            dc.StrokePath(s_checkPath, checkColor, s_checkStroke);
            dc.Restore();
        }
    }

    private void EnsureCirclePath(Rect bounds, float thickness)
    {
        if (_circlePath is not null && _circleSize == bounds.Size && _circleThickness.Equals(thickness))
        {
            return;
        }
        float side = MathF.Min(bounds.Width, bounds.Height);
        float radius = (side - thickness) * 0.5f;
        var pb = new PathBuilder();
        pb.AddCircle(bounds.Center, radius);
        _circlePath = pb.ToPath();
        _circleSize = bounds.Size;
        _circleThickness = thickness;
    }

    private TextLayout? GetReadoutLayout(
        TextEngine textEngine,
        float fontSize,
        Color foreground,
        double shownPercent,
        string? customText)
    {
        if (!ReferenceEquals(_lastTextEngine, textEngine)
            || !_lastFontSize.Equals(fontSize)
            || _lastForeground != foreground)
        {
            Array.Clear(_percentLayouts);
            _customLayout = null;
            _customText = null;
            _lastTextEngine = textEngine;
            _lastFontSize = fontSize;
            _lastForeground = foreground;
        }

        if (customText is not null)
        {
            if (_customLayout is null || !string.Equals(_customText, customText, StringComparison.Ordinal))
            {
                _customText = customText;
                _customLayout = CreateTextLayout(textEngine, customText, fontSize, foreground);
            }
            return _customLayout;
        }

        int displayed = (int)Math.Round(Math.Clamp(shownPercent, 0.0, 100.0), MidpointRounding.AwayFromZero);
        return _percentLayouts[displayed] ??= CreateTextLayout(
            textEngine,
            displayed.ToString(CultureInfo.InvariantCulture) + "%",
            fontSize,
            foreground);
    }

    private static TextLayout CreateTextLayout(TextEngine engine, string text, float fontSize, Color fg)
    {
        var style = new TextStyle
        {
            FontFamilies = s_fontFamilies,
            FontSize = fontSize,
            FontWeight = FontWeight.Medium,
            Color = fg,
            Features = s_tabularFeatures,
        };
        return engine.CreateLayout(text, new ParagraphStyle { TextStyle = style, MaxLines = 1 }, float.PositiveInfinity);
    }
}
