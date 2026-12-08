using System;
using System.Collections.Generic;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Graphics.Text;
using AwAUI.Text;

namespace AwA.Arc;

/// <summary>
/// Zero-allocation per-frame vector renderer for <see cref="RangeHistogramSlider"/>'s histogram bars,
/// clipped lit span, rising hairline guides, and lifted circular thumbs with 3-layer shadows and focus rings.
/// Mirrors TKCode.Arc's <c>RangeHistogramRail.cs</c> and <c>SliderThumb.cs</c> 1:1.
/// </summary>
internal sealed class RangeHistogramRailRenderer
{
    public const float DefaultChartHeight = 76f;
    public const float GuideOverhang = 2f;
    public const float BarTopRadius = 3f;
    public const float BarBottomRadius = 1f;

    private static readonly Stroke s_focusRingStroke = new(2.0f);

    // Exact 3-layer ControlThumbShadow values from ArcDesignTokens
    private static readonly BoxShadow s_thumbShadowLight1 = new(0f, 0f, 0f, 0.5f, Color.FromRgba(0, 0, 0, 18));
    private static readonly BoxShadow s_thumbShadowLight2 = new(0f, 1f, 2f, 0f, Color.FromRgba(0, 0, 0, 36));
    private static readonly BoxShadow s_thumbShadowLight3 = new(0f, 2f, 6f, 0f, Color.FromRgba(0, 0, 0, 15));

    private static readonly BoxShadow s_thumbShadowDark1 = new(0f, 0f, 0f, 0.5f, Color.FromRgba(0, 0, 0, 77));
    private static readonly BoxShadow s_thumbShadowDark2 = new(0f, 1f, 2f, 0f, Color.FromRgba(0, 0, 0, 89));
    private static readonly BoxShadow s_thumbShadowDark3 = new(0f, 2f, 6f, 0f, Color.FromRgba(0, 0, 0, 51));

    // Cached single VectorPath for all histogram bars (rebuilt only when counts or layout geometry change)
    private VectorPath? _barsPath;
    private int _cachedCountsVersion = -1;
    private float _cachedTrackLeft = float.NaN;
    private float _cachedTrackWidth = float.NaN;
    private float _cachedChartTop = float.NaN;
    private float _cachedChartHeight = float.NaN;
    private float _cachedBarGap = float.NaN;
    private bool _cachedSquareCorners;

    internal VectorPath? BarsPath => _barsPath;

    public void InvalidateBars()
    {
        _barsPath = null;
        _cachedCountsVersion = -1;
    }

    public readonly struct PaintState
    {
        public required ArcDesignTokens Tokens { get; init; }
        public required IReadOnlyList<int> Counts { get; init; }
        public required int Tallest { get; init; }
        public required int CountsVersion { get; init; }
        public required float RowHeight { get; init; }
        public required float ThumbDiameter { get; init; }
        public required float TrackThickness { get; init; }
        public required float BarGap { get; init; }
        public required double Shown0 { get; init; }
        public required double Shown1 { get; init; }
        public required double Lift0 { get; init; }
        public required double Lift1 { get; init; }
        public required double GuideOpacity0 { get; init; }
        public required double GuideScale0 { get; init; }
        public required double GuideOpacity1 { get; init; }
        public required double GuideScale1 { get; init; }
        public required int LastActive { get; init; }
        public required bool ShowRing0 { get; init; }
        public required bool ShowRing1 { get; init; }
    }

    public void Render(DrawingContext dc, Rect bounds, in PaintState state)
    {
        if (bounds.Width <= 4f || bounds.Height <= 4f)
        {
            return;
        }

        float thumbD = MathF.Max(8f, state.ThumbDiameter);
        float trackLeft = bounds.Left + thumbD * 0.5f;
        float trackWidth = MathF.Max(1f, bounds.Width - thumbD);
        float rowHeight = MathF.Max(thumbD, state.RowHeight);
        float chartHeight = MathF.Max(0f, bounds.Height - rowHeight);
        float chartTop = bounds.Top;
        float trackCenterY = chartTop + chartHeight + (bounds.Height - chartHeight) * 0.5f;
        float thickness = MathF.Max(1f, state.TrackThickness);
        bool squareCorners = state.Tokens.RadiusPill == 0.0;

        Color barColor = Oklch.WithAlpha(state.Tokens.Foreground, 0.11);
        Color guideColor = Oklch.WithAlpha(state.Tokens.Foreground, 0.40);
        Color trackColor = state.Tokens.ControlTrack;
        Color fillColor = state.Tokens.ControlFill;
        Color thumbFill = state.Tokens.ControlThumb;
        Color ringColor = state.Tokens.FocusRing;

        var barsPath = EnsureBarsPath(
            state.Counts,
            state.Tallest,
            state.CountsVersion,
            trackLeft,
            trackWidth,
            chartTop,
            chartHeight,
            state.BarGap,
            squareCorners);

        var trackRect = new RoundRect(
            new Rect(trackLeft, trackCenterY - thickness * 0.5f, trackWidth, thickness),
            squareCorners ? 0f : thickness * 0.5f);

        // 1. Resting bars & resting track
        if (barsPath is not null)
        {
            dc.FillPath(barsPath, barColor);
        }
        dc.FillRoundRect(trackRect, trackColor);

        // 2. Single clip reveals lit bars and lit track so both cut at the exact sub-pixel thumb center on the same frame
        double from = Math.Clamp(state.Shown0, 0.0, RangeHistogramMath.TrackSpan);
        double to = Math.Max(from, Math.Clamp(state.Shown1, 0.0, RangeHistogramMath.TrackSpan));
        float x0 = trackLeft + (float)(from / RangeHistogramMath.TrackSpan) * trackWidth;
        float x1 = trackLeft + (float)(to / RangeHistogramMath.TrackSpan) * trackWidth;

        if (x1 > x0)
        {
            dc.Save();
            dc.ClipRect(new Rect(x0, bounds.Top - GuideOverhang - 2f, x1 - x0, bounds.Height + GuideOverhang + 4f), antiAlias: true);
            if (barsPath is not null)
            {
                dc.FillPath(barsPath, fillColor);
            }
            dc.FillRoundRect(trackRect, fillColor);
            dc.Restore();
        }

        // 3. Rising hairline guides behind the thumbs
        DrawGuide(dc, trackLeft, trackWidth, chartTop, trackCenterY, state.Shown0, state.GuideOpacity0, state.GuideScale0, guideColor);
        DrawGuide(dc, trackLeft, trackWidth, chartTop, trackCenterY, state.Shown1, state.GuideOpacity1, state.GuideScale1, guideColor);

        // 4. Thumbs (inactive first, last-active on top)
        int first = state.LastActive == 0 ? 1 : 0;
        int second = 1 - first;
        DrawThumbAt(dc, first, trackLeft, trackWidth, trackCenterY, thumbD, state, thumbFill, ringColor, squareCorners);
        DrawThumbAt(dc, second, trackLeft, trackWidth, trackCenterY, thumbD, state, thumbFill, ringColor, squareCorners);
    }

    private VectorPath? EnsureBarsPath(
        IReadOnlyList<int> counts,
        int tallest,
        int countsVersion,
        float trackLeft,
        float trackWidth,
        float chartTop,
        float chartHeight,
        float barGap,
        bool squareCorners)
    {
        if (counts.Count == 0 || chartHeight <= 0.5f)
        {
            return null;
        }

        if (_barsPath is not null
            && _cachedCountsVersion == countsVersion
            && _cachedTrackLeft == trackLeft
            && _cachedTrackWidth == trackWidth
            && _cachedChartTop == chartTop
            && _cachedChartHeight == chartHeight
            && _cachedBarGap == barGap
            && _cachedSquareCorners == squareCorners)
        {
            return _barsPath;
        }

        float gap = MathF.Max(0f, barGap);
        float barWidth = (trackWidth - gap * (counts.Count - 1)) / counts.Count;
        float topR = squareCorners ? 0f : BarTopRadius;
        float botR = squareCorners ? 0f : BarBottomRadius;
        float chartBottom = chartTop + chartHeight;
        double maxCount = Math.Max(1, tallest);

        var pb = new PathBuilder();
        if (barWidth > 0f)
        {
            for (int i = 0; i < counts.Count; i++)
            {
                int c = counts[i];
                if (c <= 0)
                {
                    continue;
                }
                float barHeight = (float)(Math.Max(RangeHistogramMath.MinBarShare, c / maxCount) * chartHeight);
                float x = trackLeft + i * (barWidth + gap);
                float y = chartBottom - barHeight;
                var rr = new RoundRect(new Rect(x, y, barWidth, barHeight), topR, topR, botR, botR);
                pb.AddRoundRect(rr);
            }
        }

        _barsPath = pb.ToPath();
        _cachedCountsVersion = countsVersion;
        _cachedTrackLeft = trackLeft;
        _cachedTrackWidth = trackWidth;
        _cachedChartTop = chartTop;
        _cachedChartHeight = chartHeight;
        _cachedBarGap = barGap;
        _cachedSquareCorners = squareCorners;
        return _barsPath;
    }

    private static void DrawGuide(
        DrawingContext dc,
        float trackLeft,
        float trackWidth,
        float chartTop,
        float trackCenterY,
        double shown,
        double opacity,
        double scale,
        Color baseGuideColor)
    {
        if (opacity <= 0.001)
        {
            return;
        }

        float x = trackLeft + (float)(shown / RangeHistogramMath.TrackSpan) * trackWidth;
        float fullHeight = (trackCenterY - chartTop) + GuideOverhang;
        float height = fullHeight * (float)Math.Clamp(scale, 0.0, 1.0);
        if (height <= 0.5f)
        {
            return;
        }

        Color color = new(baseGuideColor.R, baseGuideColor.G, baseGuideColor.B, baseGuideColor.A * (float)Math.Clamp(opacity, 0.0, 1.0));
        dc.FillRect(new Rect(x - 0.5f, trackCenterY - height, 1.0f, height), color);
    }

    private static void DrawThumbAt(
        DrawingContext dc,
        int index,
        float trackLeft,
        float trackWidth,
        float trackCenterY,
        float baseDiameter,
        in PaintState state,
        Color thumbFill,
        Color ringColor,
        bool squareCorners)
    {
        double shown = index == 0 ? state.Shown0 : state.Shown1;
        double lift = index == 0 ? state.Lift0 : state.Lift1;
        bool showRing = index == 0 ? state.ShowRing0 : state.ShowRing1;

        float cx = trackLeft + (float)(shown / RangeHistogramMath.TrackSpan) * trackWidth;
        float d = baseDiameter * (float)Math.Max(0.5, lift);
        float half = d * 0.5f;
        var rect = new Rect(cx - half, trackCenterY - half, d, d);
        var shape = new RoundRect(rect, squareCorners ? 0f : half);

        if (state.Tokens.IsDark)
        {
            dc.DrawBoxShadow(shape, s_thumbShadowDark1);
            dc.DrawBoxShadow(shape, s_thumbShadowDark2);
            dc.DrawBoxShadow(shape, s_thumbShadowDark3);
        }
        else
        {
            dc.DrawBoxShadow(shape, s_thumbShadowLight1);
            dc.DrawBoxShadow(shape, s_thumbShadowLight2);
            dc.DrawBoxShadow(shape, s_thumbShadowLight3);
        }

        dc.FillRoundRect(shape, thumbFill);

        if (showRing)
        {
            // 2px ring 2px outside the thumb (center radius = half + 3)
            float ringRadius = half + 3.0f;
            var ringRect = new Rect(cx - ringRadius, trackCenterY - ringRadius, ringRadius * 2f, ringRadius * 2f);
            dc.StrokeRoundRect(new RoundRect(ringRect, squareCorners ? 0f : ringRadius), ringColor, s_focusRingStroke);
        }
    }
}

/// <summary>
/// Zero-rebuild header renderer for <see cref="RangeHistogramSlider"/>: draws the left-aligned label
/// (truncating with ellipsis before the readout) and right-aligned tabular-nums range readout
/// (<c>low – high</c>, plus optional match count). Matches TKCode.Arc's <c>PART_Header</c> 1:1.
/// </summary>
internal sealed class RangeHistogramHeaderRenderer
{
    public const float HeaderHeight = 20f;
    public const float ReadoutMarginLeft = 16f;
    public const float ReadoutGap = 4.2f;
    private const string EnDash = "\u2013";

    private static readonly string[] s_fonts = ["Geist", "Inter", "sans-serif"];
    private static readonly FontFeature[] s_tabularFeatures = [new FontFeature("tnum", 1)];

    private TextEngine? _lastEngine;
    private float _lastFontSize;
    private Color _lastFg;
    private Color _lastSecondary;
    private Color _lastMuted;

    private string? _cachedLabel;
    private float _cachedLabelMaxW = float.NaN;
    private TextLayout? _labelLayout;

    private string? _cachedLow;
    private TextLayout? _lowLayout;

    private string? _cachedHigh;
    private TextLayout? _highLayout;

    private TextLayout? _dashLayout;

    private string? _cachedCount;
    private TextLayout? _countLayout;

    public readonly struct HeaderPaintState
    {
        public required ArcDesignTokens Tokens { get; init; }
        public required string? Label { get; init; }
        public required string LowText { get; init; }
        public required string HighText { get; init; }
        public required string? MatchCountText { get; init; }
    }

    public void Render(DrawingContext dc, TextEngine textEngine, Rect bounds, in HeaderPaintState state)
    {
        if (bounds.Width <= 4f || bounds.Height <= 4f)
        {
            return;
        }

        float fontSize = (float)state.Tokens.TypeSM;
        Color fg = state.Tokens.Foreground;
        Color secondary = state.Tokens.TextSecondary;
        Color muted = state.Tokens.TextMuted;

        if (!ReferenceEquals(_lastEngine, textEngine)
            || _lastFontSize != fontSize
            || _lastFg != fg
            || _lastSecondary != secondary
            || _lastMuted != muted)
        {
            _lastEngine = textEngine;
            _lastFontSize = fontSize;
            _lastFg = fg;
            _lastSecondary = secondary;
            _lastMuted = muted;
            _labelLayout = null;
            _lowLayout = null;
            _highLayout = null;
            _dashLayout = null;
            _countLayout = null;
            _cachedLabel = null;
            _cachedLow = null;
            _cachedHigh = null;
            _cachedCount = null;
        }

        _dashLayout ??= CreateReadoutLayout(textEngine, EnDash, fontSize, muted);

        if (_lowLayout is null || !string.Equals(_cachedLow, state.LowText, StringComparison.Ordinal))
        {
            _cachedLow = state.LowText;
            _lowLayout = CreateReadoutLayout(textEngine, state.LowText, fontSize, secondary);
        }

        if (_highLayout is null || !string.Equals(_cachedHigh, state.HighText, StringComparison.Ordinal))
        {
            _cachedHigh = state.HighText;
            _highLayout = CreateReadoutLayout(textEngine, state.HighText, fontSize, secondary);
        }

        if (string.IsNullOrEmpty(state.MatchCountText))
        {
            _cachedCount = null;
            _countLayout = null;
        }
        else if (_countLayout is null || !string.Equals(_cachedCount, state.MatchCountText, StringComparison.Ordinal))
        {
            _cachedCount = state.MatchCountText;
            _countLayout = CreateReadoutLayout(textEngine, state.MatchCountText, MathF.Max(11f, fontSize - 2f), muted);
        }

        float lowW = _lowLayout.Width;
        float dashW = _dashLayout.Width;
        float highW = _highLayout.Width;
        float readoutW = lowW + ReadoutGap + dashW + ReadoutGap + highW;
        if (_countLayout is not null)
        {
            readoutW += 8f + _countLayout.Width;
        }

        float readoutLeft = MathF.Max(bounds.Left, bounds.Right - readoutW);
        float cy = bounds.Top + bounds.Height * 0.5f;

        // Draw right-aligned readout: low – high [optional count]
        float cursorX = readoutLeft;
        DrawCentered(dc, _lowLayout, secondary, cursorX, cy);
        cursorX += lowW + ReadoutGap;
        DrawCentered(dc, _dashLayout, muted, cursorX, cy);
        cursorX += dashW + ReadoutGap;
        DrawCentered(dc, _highLayout, secondary, cursorX, cy);

        if (_countLayout is not null)
        {
            cursorX += highW + 8f;
            DrawCentered(dc, _countLayout, muted, cursorX, cy);
        }

        // Draw left-aligned label, truncated with ellipsis before the readout
        if (!string.IsNullOrEmpty(state.Label))
        {
            float labelMaxW = MathF.Max(0f, readoutLeft - ReadoutMarginLeft - bounds.Left);
            if (labelMaxW > 8f)
            {
                if (_labelLayout is null
                    || !string.Equals(_cachedLabel, state.Label, StringComparison.Ordinal)
                    || MathF.Abs(_cachedLabelMaxW - labelMaxW) > 0.5f)
                {
                    _cachedLabel = state.Label;
                    _cachedLabelMaxW = labelMaxW;
                    var style = new TextStyle
                    {
                        FontFamilies = s_fonts,
                        FontSize = fontSize,
                        FontWeight = FontWeight.Medium,
                        Color = fg,
                    };
                    var para = new ParagraphStyle
                    {
                        TextStyle = style,
                        MaxLines = 1,
                        WhiteSpace = WhiteSpace.NoWrap,
                        Ellipsis = "\u2026",
                    };
                    _labelLayout = textEngine.CreateLayout(state.Label, para, labelMaxW);
                }

                DrawCentered(dc, _labelLayout, fg, bounds.Left, cy);
            }
        }
    }

    private static TextLayout CreateReadoutLayout(TextEngine engine, string text, float fontSize, Color color)
    {
        var style = new TextStyle
        {
            FontFamilies = s_fonts,
            FontSize = fontSize,
            FontWeight = FontWeight.Normal,
            Color = color,
            Features = s_tabularFeatures,
        };
        var para = new ParagraphStyle
        {
            TextStyle = style,
            MaxLines = 1,
            WhiteSpace = WhiteSpace.NoWrap,
        };
        return engine.CreateLayout(text, para, float.PositiveInfinity);
    }

    private static void DrawCentered(DrawingContext dc, TextLayout layout, Color color, float x, float centerY)
    {
        float y = centerY - layout.Height * 0.5f;
        layout.Paint(dc, new Point(x, y), new Paint(color));
    }
}
