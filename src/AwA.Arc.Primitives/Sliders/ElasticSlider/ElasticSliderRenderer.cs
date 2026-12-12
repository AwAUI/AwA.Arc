using System;
using System.Collections.Generic;
using System.Numerics;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Graphics.Text;
using AwAUI.Text;

namespace AwA.Arc;

/// <summary>
/// Zero-allocation per-frame vector &amp; typography renderers for <see cref="ElasticSlider"/>:
/// <see cref="ElasticSliderRailRenderer"/> (rubber-band stretching track/fill, undistorted detent ticks with pop,
/// 3-layer-shadowed swelling thumb + focus ring, and velocity-swaying floating value tag),
/// <see cref="ElasticSliderReadoutRenderer"/> (fading header readout), and
/// <see cref="ElasticSliderMarksRenderer"/> (clickable mark labels row under the track).
/// </summary>
internal sealed class ElasticSliderRailRenderer
{
    private static readonly string[] s_fonts = ["Geist", "Inter", "sans-serif"];
    private static readonly FontFeature[] s_tabularFeatures = [new FontFeature("tnum", 1)];
    private static readonly Stroke s_focusRingStroke = new(2.0f);

    // Exact ArcDesignTokens.ControlThumbShadow layers
    private static readonly BoxShadow s_thumbShadowLight1 = new(0f, 0f, 0f, 0.5f, Color.FromRgba(0, 0, 0, 18));
    private static readonly BoxShadow s_thumbShadowLight2 = new(0f, 1f, 2f, 0f, Color.FromRgba(0, 0, 0, 36));
    private static readonly BoxShadow s_thumbShadowLight3 = new(0f, 2f, 6f, 0f, Color.FromRgba(0, 0, 0, 15));

    private static readonly BoxShadow s_thumbShadowDark1 = new(0f, 0f, 0f, 0.5f, Color.FromRgba(0, 0, 0, 77));
    private static readonly BoxShadow s_thumbShadowDark2 = new(0f, 1f, 2f, 0f, Color.FromRgba(0, 0, 0, 89));
    private static readonly BoxShadow s_thumbShadowDark3 = new(0f, 2f, 6f, 0f, Color.FromRgba(0, 0, 0, 51));

    // Exact ArcDesignTokens.ShadowRaised layers for the floating value tag
    private static readonly BoxShadow s_tagShadowLight1 = new(0f, 6f, 18f, 0f, Color.FromRgba(0, 0, 0, 18));
    private static readonly BoxShadow s_tagShadowLight2 = new(0f, 1f, 3f, 0f, Color.FromRgba(0, 0, 0, 10));
    private static readonly BoxShadow s_tagShadowDark = new(0f, 8f, 22f, 0f, Color.FromRgba(0, 0, 0, 56));

    // Quantized blur filter cache in 0.25 px steps (0.25..2.00 px) — zero allocation per frame
    private static readonly Filter[] s_blurFilters = BuildBlurFilters();

    private TextEngine? _lastTextEngine;
    private string _cachedTagText = string.Empty;
    private float _cachedTagFontSize;
    private Color _cachedTagFg;
    private TextLayout? _tagLayout;

    private static Filter[] BuildBlurFilters()
    {
        var arr = new Filter[9]; // index 1..8 -> 0.25..2.00 px
        for (int i = 1; i < arr.Length; i++)
        {
            arr[i] = new Filter(FilterOperation.Blur(i * 0.25f));
        }
        return arr;
    }

    public readonly struct RailPaintState
    {
        public required ArcDesignTokens Tokens { get; init; }
        public required double ThumbDiameter { get; init; }
        public required double TrackThickness { get; init; }
        public required double ShownPosition { get; init; }
        public required double Over { get; init; }
        public required double Press { get; init; }
        public required double Lift { get; init; }
        public required double CurrentValue { get; init; }
        public required double Minimum { get; init; }
        public required double Maximum { get; init; }
        public required IReadOnlyList<SliderMark>? Marks { get; init; }
        public required Func<double, double> ValueToPosition { get; init; }
        public required Func<int, double> TickScale { get; init; }
        public required bool ShowFocusRing { get; init; }
        public required bool FullMotion { get; init; }
        public required bool IsCoarsePointer { get; init; }
        public required string ValueText { get; init; }
        public required double SwayPosition { get; init; }
        public required double SwayVelocity { get; init; }
        public required double TagOpacity { get; init; }
        public required double TagScale { get; init; }
        public required double TagLift { get; init; }
        public required double TagBlur { get; init; }
    }

    public void Render(DrawingContext dc, TextEngine textEngine, Rect bounds, in RailPaintState state)
    {
        if (bounds.Width <= 2f || bounds.Height <= 2f)
        {
            return;
        }

        var tokens = state.Tokens;
        double thumbDiameter = state.ThumbDiameter;
        double thickness = state.TrackThickness;
        double pillRadius = tokens.RadiusPill;
        double left = bounds.Left + thumbDiameter * 0.5;
        double width = Math.Max(1.0, bounds.Width - thumbDiameter);
        double cy = bounds.Top + bounds.Height * 0.5;
        double over = state.Over;

        // 1. Track & fill under exact TKCode.Arc ElasticSliderRail volume-conserving stretch + press transform
        double scaleX = ElasticSliderPhysics.ComputeScaleX(over, width);
        double scaleY = ElasticSliderPhysics.ComputeScaleY(state.Press, over);
        double originX = over < 0.0 ? left + width : left;

        var stretchMatrix =
            Matrix3x2.CreateTranslation(-(float)originX, -(float)cy)
            * Matrix3x2.CreateScale((float)scaleX, (float)scaleY)
            * Matrix3x2.CreateTranslation((float)originX, (float)cy);

        dc.Save();
        dc.Transform(stretchMatrix);

        float trackTop = (float)(cy - thickness * 0.5);
        float trackR = (float)Math.Min(pillRadius, thickness * 0.5);
        var trackRect = new Rect((float)left, trackTop, (float)width, (float)thickness);
        dc.FillRoundRect(new RoundRect(trackRect, trackR), tokens.ControlTrack);

        double fillWidth = Math.Clamp(state.ShownPosition, 0.0, ElasticSliderPhysics.TrackSpan)
            / ElasticSliderPhysics.TrackSpan * width;
        if (fillWidth > 0.01)
        {
            float fillR = (float)Math.Min(pillRadius, Math.Min(thickness * 0.5, fillWidth * 0.5));
            var fillRect = new Rect((float)left, trackTop, (float)fillWidth, (float)thickness);
            dc.FillRoundRect(new RoundRect(fillRect, fillR), tokens.ControlFill);
        }

        dc.Restore();

        // 2. Detent ticks drawn OUTSIDE the stretch transform (ticks never distort)
        if (state.Marks is { Count: > 0 } marks)
        {
            double baseRadius = ElasticSliderPhysics.TickDiameter * 0.5;
            Color tickColor = Oklch.WithAlpha(tokens.Foreground, 0.32);
            Color tickOnColor = Oklch.WithAlpha(tokens.ControlGlyph, 0.60);
            double min = state.Minimum;
            double max = state.Maximum;

            for (int i = 0; i < marks.Count; i++)
            {
                double val = marks[i].Value;
                if (val <= min || val >= max)
                {
                    continue;
                }
                double tickScale = state.TickScale(i);
                double tickX = left + state.ValueToPosition(val) / ElasticSliderPhysics.TrackSpan * width;
                bool insideFill = fillWidth > 0.01 && tickX <= left + fillWidth + 0.5;
                Color brush = insideFill ? tickOnColor : tickColor;
                dc.FillCircle(new Point((float)tickX, (float)cy), (float)(baseRadius * tickScale), brush);
            }
        }

        // 3. Thumb disc: rides the stretch and swells to 1.28x under drag, with 3-layer ControlThumbShadow
        double thumbCenterX = left + state.ShownPosition / ElasticSliderPhysics.TrackSpan * width + over;
        double d = thumbDiameter * state.Lift;
        float thumbR = (float)Math.Min(pillRadius, d * 0.5);
        var thumbRect = new Rect((float)(thumbCenterX - d * 0.5), (float)(cy - d * 0.5), (float)d, (float)d);
        var thumbRR = new RoundRect(thumbRect, thumbR);

        if (tokens.IsDark)
        {
            dc.DrawBoxShadow(thumbRR, s_thumbShadowDark1);
            dc.DrawBoxShadow(thumbRR, s_thumbShadowDark2);
            dc.DrawBoxShadow(thumbRR, s_thumbShadowDark3);
        }
        else
        {
            dc.DrawBoxShadow(thumbRR, s_thumbShadowLight1);
            dc.DrawBoxShadow(thumbRR, s_thumbShadowLight2);
            dc.DrawBoxShadow(thumbRR, s_thumbShadowLight3);
        }
        dc.FillRoundRect(thumbRR, tokens.ControlThumb);

        if (state.ShowFocusRing)
        {
            // 2 px ring sitting 2 px outside the thumb (centerline at d/2 + 3)
            var ringRect = thumbRect.Inflate(3.0f);
            float ringR = (float)Math.Min(pillRadius, d * 0.5 + 3.0);
            dc.StrokeRoundRect(new RoundRect(ringRect, ringR), tokens.FocusRing, s_focusRingStroke);
        }

        // 4. Floating velocity-swaying value tag above the thumb
        double tagOpacity = Math.Clamp(state.TagOpacity, 0.0, 1.0);
        if (tagOpacity > 0.005)
        {
            DrawValueTag(dc, textEngine, bounds, left, width, cy, thumbDiameter, over, tagOpacity, in state);
        }
    }

    private void DrawValueTag(
        DrawingContext dc,
        TextEngine textEngine,
        Rect bounds,
        double trackLeft,
        double trackWidth,
        double cy,
        double thumbDiameter,
        double over,
        double opacity,
        in RailPaintState state)
    {
        var tokens = state.Tokens;
        float fontSize = (float)tokens.TypeSM;
        var layout = EnsureTagLayout(textEngine, state.ValueText, fontSize, tokens.Background);

        double bubbleW = Math.Max(ElasticSliderPhysics.TagMinHeight, layout.Width + ElasticSliderPhysics.TagPadX * 2.0);
        double bubbleH = Math.Max(ElasticSliderPhysics.TagMinHeight, layout.Height + 6.0);

        double tagAt = state.FullMotion ? state.SwayPosition : state.ShownPosition;
        double angleDeg = state.FullMotion
            ? ElasticSliderPhysics.ComputeSwayAngle(state.SwayVelocity, trackWidth)
            : 0.0;

        double centerX = trackLeft + tagAt / ElasticSliderPhysics.TrackSpan * trackWidth;
        double bubbleLeft = Math.Clamp(
            centerX - bubbleW * 0.5,
            bounds.Left,
            Math.Max(bounds.Left, bounds.Right - bubbleW)) + over;
        double gap = ElasticSliderPhysics.TagGap
            + (state.IsCoarsePointer ? ElasticSliderPhysics.CoarsePointerExtraTagGap : 0.0);
        double bubbleTop = cy - thumbDiameter * 0.5 - gap - bubbleH;

        double ox = bubbleW * 0.5;
        double oy = bubbleH * ElasticSliderPhysics.TagPivotY;
        float scale = (float)Math.Max(0.05, state.TagScale);
        float angleRad = (float)(angleDeg * Math.PI / 180.0);

        var tagMatrix =
            Matrix3x2.CreateTranslation(-(float)ox, -(float)oy)
            * Matrix3x2.CreateScale(scale, scale)
            * Matrix3x2.CreateRotation(angleRad)
            * Matrix3x2.CreateTranslation((float)(ox + bubbleLeft), (float)(oy + bubbleTop + state.TagLift));

        Filter? blurFilter = ResolveBlurFilter(state.TagBlur);
        bool needLayer = opacity < 0.999 || blurFilter is not null;

        if (needLayer)
        {
            var layerBounds = new Rect(
                (float)(bubbleLeft - 28.0),
                (float)(bubbleTop + state.TagLift - 28.0),
                (float)(bubbleW + 56.0),
                (float)(bubbleH + 56.0));
            dc.PushLayer(new LayerOptions((float)opacity, BlendMode.SrcOver, layerBounds, blurFilter));
        }

        dc.Save();
        dc.Transform(tagMatrix);

        var pillRect = new Rect(0f, 0f, (float)bubbleW, (float)bubbleH);
        float pillR = (float)Math.Min(tokens.RadiusPill, bubbleH * 0.5);
        var pillRR = new RoundRect(pillRect, pillR);

        if (tokens.IsDark)
        {
            dc.DrawBoxShadow(pillRR, s_tagShadowDark);
        }
        else
        {
            dc.DrawBoxShadow(pillRR, s_tagShadowLight1);
            dc.DrawBoxShadow(pillRR, s_tagShadowLight2);
        }
        dc.FillRoundRect(pillRR, tokens.Foreground);

        float textX = (float)((bubbleW - layout.Width) * 0.5);
        float textY = (float)((bubbleH - layout.Height) * 0.5);
        layout.Paint(dc, new Point(textX, textY), new Paint(tokens.Background));

        dc.Restore();

        if (needLayer)
        {
            dc.PopLayer();
        }
    }

    private TextLayout EnsureTagLayout(TextEngine engine, string text, float fontSize, Color fg)
    {
        if (_tagLayout is not null
            && ReferenceEquals(_lastTextEngine, engine)
            && string.Equals(_cachedTagText, text, StringComparison.Ordinal)
            && MathF.Abs(_cachedTagFontSize - fontSize) < 0.01f
            && _cachedTagFg == fg)
        {
            return _tagLayout;
        }
        _lastTextEngine = engine;
        _cachedTagText = text;
        _cachedTagFontSize = fontSize;
        _cachedTagFg = fg;
        var style = new TextStyle
        {
            FontFamilies = s_fonts,
            FontSize = fontSize,
            FontWeight = FontWeight.Medium,
            Color = fg,
            Features = s_tabularFeatures,
        };
        _tagLayout = engine.CreateLayout(text, new ParagraphStyle { TextStyle = style, MaxLines = 1 }, float.PositiveInfinity);
        return _tagLayout;
    }

    private static Filter? ResolveBlurFilter(double radius)
    {
        if (radius <= 0.05) return null;
        int bucket = Math.Clamp((int)Math.Round(radius * 4.0), 1, s_blurFilters.Length - 1);
        return s_blurFilters[bucket];
    }
}

/// <summary>
/// Right-aligned header value readout rendered on <see cref="DrawingSurface"/> so text updates and opacity fades
/// while dragging perform zero DOM rebuilds and zero relayouts.
/// </summary>
internal sealed class ElasticSliderReadoutRenderer
{
    private static readonly string[] s_fonts = ["Geist", "Inter", "sans-serif"];
    private static readonly FontFeature[] s_tabularFeatures = [new FontFeature("tnum", 1)];

    private TextEngine? _lastTextEngine;
    private string _cachedText = string.Empty;
    private float _cachedFontSize;
    private TextLayout? _layout;

    public float MeasureWidth(TextEngine engine, string sampleText, float fontSize)
    {
        var style = new TextStyle
        {
            FontFamilies = s_fonts,
            FontSize = fontSize,
            FontWeight = FontWeight.Normal,
            Color = Color.Black,
            Features = s_tabularFeatures,
        };
        var layout = engine.CreateLayout(sampleText, new ParagraphStyle { TextStyle = style, MaxLines = 1 }, float.PositiveInfinity);
        return MathF.Ceiling(layout.Width);
    }

    public void Render(DrawingContext dc, TextEngine engine, Rect bounds, ArcDesignTokens tokens, string text, double opacity)
    {
        if (opacity <= 0.005 || string.IsNullOrEmpty(text))
        {
            return;
        }
        float fontSize = (float)tokens.TypeSM;
        if (_layout is null
            || !ReferenceEquals(_lastTextEngine, engine)
            || !string.Equals(_cachedText, text, StringComparison.Ordinal)
            || MathF.Abs(_cachedFontSize - fontSize) >= 0.01f)
        {
            _lastTextEngine = engine;
            _cachedText = text;
            _cachedFontSize = fontSize;
            var style = new TextStyle
            {
                FontFamilies = s_fonts,
                FontSize = fontSize,
                FontWeight = FontWeight.Normal,
                Color = tokens.TextSecondary,
                Features = s_tabularFeatures,
            };
            _layout = engine.CreateLayout(text, new ParagraphStyle { TextStyle = style, MaxLines = 1 }, float.PositiveInfinity);
        }

        Color color = opacity >= 0.999
            ? tokens.TextSecondary
            : Oklch.WithAlpha(tokens.TextSecondary, tokens.TextSecondary.A * opacity);

        float x = bounds.Right - _layout.Width;
        float y = bounds.Top + (bounds.Height - _layout.Height) * 0.5f;
        _layout.Paint(dc, new Point(x, y), new Paint(color));
    }
}

/// <summary>
/// Clickable mark label row directly under the track, matching TKCode.Arc's <c>SliderMarkLabels.cs</c> 1:1
/// (centered on ticks, end labels clamped within half a thumb of track ends, rest/on/hover color states).
/// </summary>
internal sealed class ElasticSliderMarksRenderer
{
    private static readonly string[] s_fonts = ["Geist", "Inter", "sans-serif"];
    private static readonly FontFeature[] s_tabularFeatures = [new FontFeature("tnum", 1)];

    internal sealed class LabelEntry
    {
        public double Value;
        public string Text = string.Empty;
        public TextLayout? Layout;
        public Rect LastRect;
    }

    private readonly List<LabelEntry> _entries = new();
    private TextEngine? _lastTextEngine;
    private float _lastFontSize;

    public IReadOnlyList<LabelEntry> Entries => _entries;

    public void SyncMarks(IReadOnlyList<SliderMark>? marks, double min, double max)
    {
        _entries.Clear();
        if (marks is null || marks.Count == 0) return;
        for (int i = 0; i < marks.Count; i++)
        {
            var m = marks[i];
            if (string.IsNullOrEmpty(m.Label) || m.Value < min || m.Value > max)
            {
                continue;
            }
            _entries.Add(new LabelEntry { Value = m.Value, Text = m.Label });
        }
    }

    public void Render(
        DrawingContext dc,
        TextEngine engine,
        Rect bounds,
        ArcDesignTokens tokens,
        double min,
        double max,
        double thumbDiameter,
        double currentValue,
        int hoverIndex)
    {
        if (_entries.Count == 0 || bounds.Width <= 2f)
        {
            return;
        }

        float fontSize = (float)tokens.TypeXS;
        bool engineChanged = !ReferenceEquals(_lastTextEngine, engine) || MathF.Abs(_lastFontSize - fontSize) >= 0.01f;
        if (engineChanged)
        {
            _lastTextEngine = engine;
            _lastFontSize = fontSize;
        }

        double inset = thumbDiameter * 0.5;
        double track = Math.Max(0.0, bounds.Width - 2.0 * inset);
        double span = max - min;

        for (int i = 0; i < _entries.Count; i++)
        {
            var entry = _entries[i];
            if (entry.Layout is null || engineChanged)
            {
                var style = new TextStyle
                {
                    FontFamilies = s_fonts,
                    FontSize = fontSize,
                    FontWeight = FontWeight.Normal,
                    Color = tokens.TextMuted,
                    Features = s_tabularFeatures,
                };
                entry.Layout = engine.CreateLayout(entry.Text, new ParagraphStyle { TextStyle = style, MaxLines = 1 }, float.PositiveInfinity);
            }

            double x = bounds.Left + inset + (span <= 0.0 ? 0.0 : (entry.Value - min) / span) * track;
            double w = entry.Layout.Width;
            double left = x - w * 0.5;
            if (entry.Value <= min)
            {
                left = x + Math.Max(-w * 0.5, -inset);
            }
            else if (entry.Value >= max)
            {
                left = x + Math.Min(-w * 0.5, -w + inset);
            }

            double h = Math.Max(entry.Layout.Height, bounds.Height);
            entry.LastRect = new Rect((float)left, bounds.Top, (float)w, (float)h);

            bool isOn = Math.Abs(entry.Value - currentValue) < 1e-9;
            Color color = (i == hoverIndex || isOn) ? tokens.Foreground : tokens.TextMuted;
            entry.Layout.Paint(dc, new Point((float)left, bounds.Top), new Paint(color));
        }
    }

    public int HitTest(Point localPoint)
    {
        for (int i = 0; i < _entries.Count; i++)
        {
            if (_entries[i].LastRect.Contains(localPoint))
            {
                return i;
            }
        }
        return -1;
    }
}
