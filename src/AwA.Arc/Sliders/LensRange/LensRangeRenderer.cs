using System;
using System.Collections.Generic;
using System.Numerics;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Graphics.Text;
using AwAUI.Text;

namespace AwA.Arc;

/// <summary>
/// Zero-allocation per-frame vector &amp; typography renderer for <see cref="LensRange"/> on AwAUI's
/// <see cref="DrawingSurface"/>, reproducing TKCode.Arc's <c>LensRange.Render.cs</c> and <c>LensRangeParts.cs</c> 1:1.
/// </summary>
internal sealed class LensRangeRenderer
{
    public const double TrackInset = 10.0;
    public const double BubbleTopY = 2.0;
    public const double BubbleHeight = 26.0;
    public const double BubbleLaneHeight = 36.0;
    public const double BubbleHorizontalPadding = 9.0;
    public const double BubbleMinWidth = 48.0;
    public const float BubbleFontSize = 12.0f;
    public const double ScaleHeight = 44.0;
    public const double ScaleBottomY = BubbleLaneHeight + ScaleHeight - 4.0; // 76.0
    public const double PresetStopCenterY = ScaleBottomY + 7.0; // 83.0
    public const double MinorTickHeight = 11.0;
    public const double MajorTickHeight = 16.0;
    public const double MagnifiedTickHeight = 36.0;
    public const double TickWidth = 1.5;
    public const double TargetTickSpacingPx = 7.0;
    public const double ThumbWidth = 7.0;
    public const double ThumbRestHeight = 28.0;
    public const double ThumbDragHeight = 38.0;
    public const double PresetStopDiameter = 5.0;

    private const float TailHalfWidth = 4.5f;
    private const float TailHeight = 5.0f;
    private const double MaxTailLean = 14.0;
    private const int LutSteps = 16;

    private static readonly string[] s_bubbleFonts = ["Geist", "Inter", "sans-serif"];
    private static readonly FontFeature[] s_tabularFeatures = [new FontFeature("tnum", 1)];
    private static readonly VectorPath s_tailPath = BuildTailPath();
    private static readonly Stroke s_hairlineStroke = new(1.0f);
    private static readonly Stroke s_focusRingStroke = new(2.0f);

    // Light & dark shadows matching ArcDesignTokens.ShadowRaised and ControlThumbShadow
    private static readonly BoxShadow s_bubbleShadowLight1 = new(0f, 6f, 18f, 0f, Color.FromRgba(0, 0, 0, 18));
    private static readonly BoxShadow s_bubbleShadowLight2 = new(0f, 1f, 3f, 0f, Color.FromRgba(0, 0, 0, 10));
    private static readonly BoxShadow s_bubbleShadowDark = new(0f, 8f, 22f, 0f, Color.FromRgba(0, 0, 0, 56));

    private static readonly BoxShadow s_thumbShadowLight1 = new(0f, 0f, 0f, 0.5f, Color.FromRgba(0, 0, 0, 18));
    private static readonly BoxShadow s_thumbShadowLight2 = new(0f, 1f, 2f, 0f, Color.FromRgba(0, 0, 0, 36));
    private static readonly BoxShadow s_thumbShadowLight3 = new(0f, 2f, 6f, 0f, Color.FromRgba(0, 0, 0, 15));

    private static readonly BoxShadow s_thumbShadowDark1 = new(0f, 0f, 0f, 0.5f, Color.FromRgba(0, 0, 0, 77));
    private static readonly BoxShadow s_thumbShadowDark2 = new(0f, 1f, 2f, 0f, Color.FromRgba(0, 0, 0, 89));
    private static readonly BoxShadow s_thumbShadowDark3 = new(0f, 2f, 6f, 0f, Color.FromRgba(0, 0, 0, 51));

    // Cached 16-step tick color lookup tables (rebuilt only on theme/accent change)
    private readonly Color[] _minorNeutralLut = new Color[LutSteps];
    private readonly Color[] _majorNeutralLut = new Color[LutSteps];
    private readonly Color[] _accentLut = new Color[LutSteps];
    private Color _cachedForeground;
    private Color _cachedBackground;
    private Color _cachedAccent;
    private bool _cachedDark;
    private bool _lutValid;

    private Color _accentHaloColor;
    private Color _presetInRangeColor;
    private Color _presetDotColor;
    private Color _bubbleBorderColor;
    private Color _thumbBorderColor;

    // Cached bubble TextLayouts (rebuilt only when formatted text or TextEngine changes)
    private TextEngine? _lastTextEngine;
    private string _minText = string.Empty;
    private string _maxText = string.Empty;
    private string _fusedText = string.Empty;
    private TextLayout? _minLayout;
    private TextLayout? _maxLayout;
    private TextLayout? _fusedLayout;

    public double MeasuredMinWidth { get; private set; } = BubbleMinWidth;
    public double MeasuredMaxWidth { get; private set; } = BubbleMinWidth;
    public double MeasuredFusedWidth { get; private set; } = 84.0;

    private static VectorPath BuildTailPath()
    {
        var pb = new PathBuilder();
        pb.MoveTo(-TailHalfWidth, -1.0f);
        pb.LineTo(TailHalfWidth, -1.0f);
        pb.LineTo(0.0f, TailHeight);
        pb.Close();
        return pb.ToPath();
    }

    public static int ResolveTickCount(double trackWidth, int? explicitTickCount)
    {
        if (explicitTickCount is { } count && count > 0)
        {
            return Math.Clamp(count, 11, 161);
        }
        return trackWidth <= 2.0 ? 0 : Math.Max(15, (int)Math.Round(trackWidth / TargetTickSpacingPx) + 1);
    }

    public bool EnsureBubbleLayouts(TextEngine textEngine, string minText, string maxText, string fusedText, Color fg)
    {
        bool engineChanged = !ReferenceEquals(_lastTextEngine, textEngine);
        bool changed = engineChanged;
        if (engineChanged)
        {
            _lastTextEngine = textEngine;
            _minLayout = null;
            _maxLayout = null;
            _fusedLayout = null;
        }

        if (_minLayout is null || !string.Equals(_minText, minText, StringComparison.Ordinal))
        {
            _minText = minText;
            _minLayout = CreateBubbleLayout(textEngine, minText, fg);
            changed = true;
        }
        if (_maxLayout is null || !string.Equals(_maxText, maxText, StringComparison.Ordinal))
        {
            _maxText = maxText;
            _maxLayout = CreateBubbleLayout(textEngine, maxText, fg);
            changed = true;
        }
        if (_fusedLayout is null || !string.Equals(_fusedText, fusedText, StringComparison.Ordinal))
        {
            _fusedText = fusedText;
            _fusedLayout = CreateBubbleLayout(textEngine, fusedText, fg);
            changed = true;
        }

        if (changed)
        {
            double pad = BubbleHorizontalPadding * 2.0;
            MeasuredMinWidth = Math.Max(BubbleMinWidth, (_minLayout?.Width ?? 0.0) + pad);
            MeasuredMaxWidth = Math.Max(BubbleMinWidth, (_maxLayout?.Width ?? 0.0) + pad);
            MeasuredFusedWidth = Math.Max(BubbleHeight + 16.0, (_fusedLayout?.Width ?? 0.0) + pad);
        }

        return changed;
    }

    private static TextLayout CreateBubbleLayout(TextEngine engine, string text, Color fg)
    {
        var style = new TextStyle
        {
            FontFamilies = s_bubbleFonts,
            FontSize = BubbleFontSize,
            FontWeight = FontWeight.Medium,
            Color = fg,
            Features = s_tabularFeatures,
        };
        return engine.CreateLayout(text, new ParagraphStyle { TextStyle = style, MaxLines = 1 }, float.PositiveInfinity);
    }

    private void EnsureColorCaches(ArcDesignTokens tokens, Color accent)
    {
        if (_lutValid
            && _cachedDark == tokens.IsDark
            && _cachedForeground == tokens.Foreground
            && _cachedBackground == tokens.Background
            && _cachedAccent == accent)
        {
            return;
        }

        _lutValid = true;
        _cachedDark = tokens.IsDark;
        _cachedForeground = tokens.Foreground;
        _cachedBackground = tokens.Background;
        _cachedAccent = accent;

        // Exact LensRangeToken neutral ramps
        BuildNeutralLut(_minorNeutralLut, tokens.Foreground, baseAlpha: 0.22, peakAlpha: 0.68);
        BuildNeutralLut(_majorNeutralLut, tokens.Foreground, baseAlpha: 0.36, peakAlpha: 0.78);

        double accentAlpha = accent.A;
        for (int i = 0; i < LutSteps; i++)
        {
            double t = (double)i / (LutSteps - 1);
            _accentLut[i] = Oklch.WithAlpha(accent, accentAlpha * (0.72 + 0.28 * t));
        }

        _accentHaloColor = Oklch.WithAlpha(accent, accentAlpha * 0.24);
        _presetInRangeColor = Oklch.WithAlpha(accent, accentAlpha * 0.58);
        _presetDotColor = Oklch.WithAlpha(tokens.Foreground, 0.30);
        _bubbleBorderColor = Oklch.MixOklab(tokens.Foreground, tokens.Background, 0.14);
        _thumbBorderColor = Oklch.WithAlpha(tokens.Foreground, tokens.IsDark ? 0.18 : 0.14);
    }

    private static void BuildNeutralLut(Color[] lut, Color rgb, double baseAlpha, double peakAlpha)
    {
        for (int i = 0; i < LutSteps; i++)
        {
            double t = (double)i / (LutSteps - 1);
            lut[i] = Oklch.WithAlpha(rgb, baseAlpha + (peakAlpha - baseAlpha) * t);
        }
    }

    public readonly struct PaintState
    {
        public required ArcDesignTokens Tokens { get; init; }
        public required Color Accent { get; init; }
        public required int? ExplicitTickCount { get; init; }
        public required double Thumb0Pos { get; init; }
        public required double Thumb1Pos { get; init; }
        public required double Bubble0Pos { get; init; }
        public required double Bubble1Pos { get; init; }
        public required double Bubble0Width { get; init; }
        public required double Bubble1Width { get; init; }
        public required double FusedBubbleWidth { get; init; }
        public required double LensStrength0 { get; init; }
        public required double LensStrength1 { get; init; }
        public required double Fusion { get; init; }
        public required int LastActiveThumb { get; init; }
        public required bool Thumb0ShowRing { get; init; }
        public required bool Thumb1ShowRing { get; init; }
        public required double Value0 { get; init; }
        public required double Value1 { get; init; }
        public required Func<double, double> ValueToPosition { get; init; }
        public required IReadOnlyList<LensRangePreset> MagneticPresets { get; init; }
        public required Func<int, double> PresetGlow { get; init; }
        public required Func<int, double> PresetPulseScale { get; init; }
    }

    public void Render(DrawingContext dc, Rect bounds, in PaintState state)
    {
        if (bounds.Width <= 4f || bounds.Height <= 4f)
        {
            return;
        }

        double ox = bounds.Left;
        double oy = bounds.Top;
        double width = bounds.Width;
        double trackLeft = ox + TrackInset;
        double trackWidth = Math.Max(1.0, width - 2.0 * TrackInset);
        double pillRadius = state.Tokens.RadiusPill;

        EnsureColorCaches(state.Tokens, state.Accent);

        double thumb0X = trackLeft + (state.Thumb0Pos / LensRangeMath.TrackSpan) * trackWidth;
        double thumb1X = trackLeft + (state.Thumb1Pos / LensRangeMath.TrackSpan) * trackWidth;

        DrawTicks(dc, trackLeft, trackWidth, oy, thumb0X, thumb1X, state.LensStrength0, state.LensStrength1, pillRadius, state.ExplicitTickCount);

        if (state.MagneticPresets.Count > 0)
        {
            DrawPresetStops(dc, trackLeft, trackWidth, oy, state);
        }

        DrawThumbs(dc, oy, thumb0X, thumb1X, pillRadius, state);
        DrawBubbles(dc, ox, oy, width, trackLeft, trackWidth, thumb0X, thumb1X, pillRadius, state);
    }

    private void DrawTicks(
        DrawingContext dc,
        double trackLeft,
        double trackWidth,
        double oy,
        double thumb0X,
        double thumb1X,
        double s0,
        double s1,
        double pillRadius,
        int? explicitTickCount)
    {
        int count = ResolveTickCount(trackWidth, explicitTickCount);
        if (count <= 0)
        {
            return;
        }

        double scaleBottom = oy + ScaleBottomY;
        double t0 = thumb0X - trackLeft;
        double t1 = thumb1X - trackLeft;
        double lo = Math.Min(t0, t1);
        double hi = Math.Max(t0, t1);
        double ampScale = Math.Min(1.0, trackWidth / 80.0);
        double dx0 = LensRangeMath.FisheyeDisplacement(-t0, s0, ampScale) + LensRangeMath.FisheyeDisplacement(-t1, s1, ampScale);
        double dxW = LensRangeMath.FisheyeDisplacement(trackWidth - t0, s0, ampScale) + LensRangeMath.FisheyeDisplacement(trackWidth - t1, s1, ampScale);
        double invCountMinusOne = count > 1 ? 1.0 / (count - 1) : 0.0;

        for (int i = 0; i < count; i++)
        {
            double frac = i * invCountMinusOne;
            double restX = frac * trackWidth;
            double rawDx = LensRangeMath.FisheyeDisplacement(restX - t0, s0, ampScale)
                         + LensRangeMath.FisheyeDisplacement(restX - t1, s1, ampScale);
            double tickX = trackLeft + restX + (rawDx - (dx0 + (dxW - dx0) * frac));

            double w0 = LensRangeMath.FisheyeSwell(restX - t0, s0);
            double w1 = LensRangeMath.FisheyeSwell(restX - t1, s1);
            double swell = w0 + w1 - w0 * w1;

            bool isMajor = i % 5 == 0 || i == count - 1;
            double baseH = isMajor ? MajorTickHeight : MinorTickHeight;
            double h = baseH + swell * (MagnifiedTickHeight - baseH);
            double w = TickWidth + swell * 0.65;
            double r = Math.Min(pillRadius, w * 0.5);
            bool inRange = restX >= lo - 0.5 && restX <= hi + 0.5;
            int lutIdx = Math.Clamp((int)Math.Round(swell * (LutSteps - 1)), 0, LutSteps - 1);
            Color color = inRange
                ? _accentLut[lutIdx]
                : (isMajor ? _majorNeutralLut[lutIdx] : _minorNeutralLut[lutIdx]);

            var rect = new Rect((float)(tickX - w * 0.5), (float)(scaleBottom - h), (float)w, (float)h);
            if (r > 0.05)
            {
                dc.FillRoundRect(new RoundRect(rect, (float)r), color);
            }
            else
            {
                dc.FillRect(rect, color);
            }
        }
    }

    private void DrawPresetStops(DrawingContext dc, double trackLeft, double trackWidth, double oy, in PaintState state)
    {
        var presets = state.MagneticPresets;
        double cy = oy + PresetStopCenterY;
        double baseRadius = PresetStopDiameter * 0.5;
        double lo = state.Value0;
        double hi = state.Value1;

        for (int i = 0; i < presets.Count; i++)
        {
            double val = presets[i].Value;
            double cx = trackLeft + (state.ValueToPosition(val) / LensRangeMath.TrackSpan) * trackWidth;
            double glow = state.PresetGlow(i);
            double pulse = state.PresetPulseScale(i);
            bool inRange = val >= lo - 1e-9 && val <= hi + 1e-9;

            if (glow > 0.01)
            {
                double haloR = (baseRadius + 4.5) * (0.65 + 0.35 * glow) * pulse;
                Color haloColor = Oklch.WithAlpha(_accentHaloColor, _accentHaloColor.A * glow);
                dc.FillCircle(new Point((float)cx, (float)cy), (float)haloR, haloColor);
            }

            double dotR = (baseRadius + 1.25 * glow) * pulse;
            Color dotColor = glow > 0.35 ? state.Accent : (inRange ? _presetInRangeColor : _presetDotColor);
            dc.FillCircle(new Point((float)cx, (float)cy), (float)dotR, dotColor);
        }
    }

    private void DrawThumbs(DrawingContext dc, double oy, double thumb0X, double thumb1X, double pillRadius, in PaintState state)
    {
        // Paint inactive thumb first, then last-active thumb on top (matches TKCode.Arc ZIndex 1 vs 2)
        int first = state.LastActiveThumb == 0 ? 1 : 0;
        int second = state.LastActiveThumb == 0 ? 0 : 1;

        DrawSingleThumb(
            dc,
            oy,
            first == 0 ? thumb0X : thumb1X,
            first == 0 ? state.LensStrength0 : state.LensStrength1,
            first == 0 ? state.Thumb0ShowRing : state.Thumb1ShowRing,
            pillRadius,
            state.Tokens);

        DrawSingleThumb(
            dc,
            oy,
            second == 0 ? thumb0X : thumb1X,
            second == 0 ? state.LensStrength0 : state.LensStrength1,
            second == 0 ? state.Thumb0ShowRing : state.Thumb1ShowRing,
            pillRadius,
            state.Tokens);
    }

    private void DrawSingleThumb(
        DrawingContext dc,
        double oy,
        double centerX,
        double lensStrength,
        bool showRing,
        double pillRadius,
        ArcDesignTokens tokens)
    {
        double range = Math.Max(0.001, LensRangeMath.LensStrengthDrag - LensRangeMath.LensStrengthRest);
        double t = Math.Clamp((lensStrength - LensRangeMath.LensStrengthRest) / range, 0.0, 1.0);
        double w = ThumbWidth + 1.5 * t;
        double h = ThumbRestHeight + (ThumbDragHeight - ThumbRestHeight) * t;
        double left = centerX - w * 0.5;
        double top = oy + ScaleBottomY + 1.0 - h;
        float r = (float)Math.Min(pillRadius, w * 0.5);

        var rect = new Rect((float)left, (float)top, (float)w, (float)h);
        var rr = new RoundRect(rect, r);

        if (tokens.IsDark)
        {
            dc.DrawBoxShadow(rr, s_thumbShadowDark1);
            dc.DrawBoxShadow(rr, s_thumbShadowDark2);
            dc.DrawBoxShadow(rr, s_thumbShadowDark3);
        }
        else
        {
            dc.DrawBoxShadow(rr, s_thumbShadowLight1);
            dc.DrawBoxShadow(rr, s_thumbShadowLight2);
            dc.DrawBoxShadow(rr, s_thumbShadowLight3);
        }

        dc.FillRoundRect(rr, tokens.ControlThumb);
        dc.StrokeRoundRect(rr, _thumbBorderColor, s_hairlineStroke);

        if (showRing)
        {
            var ringRect = rect.Inflate(3.0f);
            float ringR = r > 0.05f ? r + 3.0f : 0.0f;
            dc.StrokeRoundRect(new RoundRect(ringRect, ringR), tokens.FocusRing, s_focusRingStroke);
        }
    }

    private void DrawBubbles(
        DrawingContext dc,
        double ox,
        double oy,
        double width,
        double trackLeft,
        double trackWidth,
        double thumb0X,
        double thumb1X,
        double pillRadius,
        in PaintState state)
    {
        Color bg = state.Tokens.Foreground;
        Color fg = state.Tokens.Background;
        bool isDark = state.Tokens.IsDark;

        double bubbleH = BubbleHeight;
        double bubbleY = oy + BubbleTopY;
        double bubbleBottom = bubbleY + bubbleH;
        double radius = Math.Min(pillRadius, bubbleH * 0.5);

        double w0 = Math.Max(BubbleMinWidth, state.Bubble0Width);
        double w1 = Math.Max(BubbleMinWidth, state.Bubble1Width);
        double wf = Math.Max(bubbleH + 16.0, state.FusedBubbleWidth);

        double rawC0 = trackLeft + (state.Bubble0Pos / LensRangeMath.TrackSpan) * trackWidth;
        double rawC1 = trackLeft + (state.Bubble1Pos / LensRangeMath.TrackSpan) * trackWidth;
        double c0 = Math.Clamp(rawC0, ox + w0 * 0.5, Math.Max(ox + w0 * 0.5, ox + width - w0 * 0.5));
        double c1 = Math.Clamp(rawC1, ox + w1 * 0.5, Math.Max(ox + w1 * 0.5, ox + width - w1 * 0.5));
        if (c0 > c1)
        {
            double midC = (c0 + c1) * 0.5;
            c0 = midC;
            c1 = midC;
        }

        double fusion = Math.Clamp(state.Fusion, 0.0, 1.0);
        double fusedCenter = Math.Clamp((c0 + c1) * 0.5, ox + wf * 0.5, Math.Max(ox + wf * 0.5, ox + width - wf * 0.5));

        double l0 = (c0 - w0 * 0.5) + ((fusedCenter - wf * 0.5) - (c0 - w0 * 0.5)) * fusion;
        double r0 = (c0 + w0 * 0.5) + (fusedCenter - (c0 + w0 * 0.5)) * fusion;
        double l1 = (c1 - w1 * 0.5) + (fusedCenter - (c1 - w1 * 0.5)) * fusion;
        double r1 = (c1 + w1 * 0.5) + ((fusedCenter + wf * 0.5) - (c1 + w1 * 0.5)) * fusion;

        if (fusion <= 0.005)
        {
            DrawPill(dc, bg, isDark, new Rect((float)l0, (float)bubbleY, (float)Math.Max(bubbleH, r0 - l0), (float)bubbleH), radius);
            DrawPill(dc, bg, isDark, new Rect((float)l1, (float)bubbleY, (float)Math.Max(bubbleH, r1 - l1), (float)bubbleH), radius);
            DrawTail(dc, bg, l0, r0, bubbleBottom, radius, thumb0X);
            DrawTail(dc, bg, l1, r1, bubbleBottom, radius, thumb1X);
            DrawCenteredText(dc, _minLayout, fg, 1.0, l0, r0, bubbleY, bubbleH);
            DrawCenteredText(dc, _maxLayout, fg, 1.0, l1, r1, bubbleY, bubbleH);
            return;
        }

        bool mergedPill = r0 >= l1 - 1.0;
        if (mergedPill)
        {
            var unionRect = new Rect((float)l0, (float)bubbleY, (float)Math.Max(bubbleH, r1 - l0), (float)bubbleH);
            DrawPill(dc, bg, isDark, unionRect, radius);
        }
        else
        {
            DrawPill(dc, bg, isDark, new Rect((float)l0, (float)bubbleY, (float)Math.Max(bubbleH, r0 - l0), (float)bubbleH), radius);
            DrawPill(dc, bg, isDark, new Rect((float)l1, (float)bubbleY, (float)Math.Max(bubbleH, r1 - l1), (float)bubbleH), radius);
            // Smooth center bridge grows outward from the midpoint between the two pills as they slide together.
            double bridgeProgress = LensRangeMath.SmoothStep(0.0, 0.65, fusion);
            double mid = (r0 + l1) * 0.5;
            double bridgeHalfW = ((l1 - r0) * 0.5 + Math.Min(radius, 8.0)) * bridgeProgress;
            double bridgeH = bubbleH * (0.48 + 0.52 * bridgeProgress);
            var bridgeRect = new Rect((float)(mid - bridgeHalfW), (float)(bubbleY + (bubbleH - bridgeH) * 0.5), (float)(bridgeHalfW * 2.0), (float)bridgeH);
            dc.FillRoundRect(new RoundRect(bridgeRect, 2.0f), bg);
        }

        if (Math.Abs(thumb1X - thumb0X) < 10.0)
        {
            DrawTail(dc, bg, l0, r1, bubbleBottom, radius, (thumb0X + thumb1X) * 0.5);
        }
        else if (mergedPill)
        {
            DrawTail(dc, bg, l0, r1, bubbleBottom, radius, thumb0X);
            DrawTail(dc, bg, l0, r1, bubbleBottom, radius, thumb1X);
        }
        else
        {
            DrawTail(dc, bg, l0, r0, bubbleBottom, radius, thumb0X);
            DrawTail(dc, bg, l1, r1, bubbleBottom, radius, thumb1X);
        }

        double singleOpacity = Math.Clamp(1.0 - fusion * 2.1, 0.0, 1.0);
        double fusedOpacity = Math.Clamp((fusion - 0.35) / 0.65, 0.0, 1.0);
        if (singleOpacity > 0.01)
        {
            DrawCenteredText(dc, _minLayout, fg, singleOpacity, l0, r0, bubbleY, bubbleH);
            DrawCenteredText(dc, _maxLayout, fg, singleOpacity, l1, r1, bubbleY, bubbleH);
        }
        if (fusedOpacity > 0.01)
        {
            DrawCenteredText(dc, _fusedLayout, fg, fusedOpacity, l0, r1, bubbleY, bubbleH);
        }
    }

    private void DrawPill(DrawingContext dc, Color background, bool isDark, Rect rect, double radius)
    {
        float r = (float)Math.Min(radius, Math.Min(rect.Width, rect.Height) * 0.5);
        var rr = new RoundRect(rect, r);
        if (isDark)
        {
            dc.DrawBoxShadow(rr, s_bubbleShadowDark);
        }
        else
        {
            dc.DrawBoxShadow(rr, s_bubbleShadowLight1);
            dc.DrawBoxShadow(rr, s_bubbleShadowLight2);
        }
        dc.FillRoundRect(rr, background);
        dc.StrokeRoundRect(rr, _bubbleBorderColor, s_hairlineStroke);
    }

    private static void DrawTail(
        DrawingContext dc,
        Color background,
        double pillLeft,
        double pillRight,
        double bubbleBottom,
        double pillRadius,
        double tipTargetX)
    {
        double pillW = pillRight - pillLeft;
        double capPad = Math.Max(TailHalfWidth + 1.5, Math.Min(pillRadius, pillW * 0.5));
        double baseX = pillW <= capPad * 2.0
            ? (pillLeft + pillRight) * 0.5
            : Math.Clamp(tipTargetX, pillLeft + capPad, pillRight - capPad);
        double lean = Math.Clamp(tipTargetX - baseX, -MaxTailLean, MaxTailLean);
        float skew = (float)(lean / TailHeight);

        dc.Save();
        dc.Transform(new Matrix3x2(1f, 0f, skew, 1f, (float)baseX, (float)bubbleBottom));
        dc.FillPath(s_tailPath, background);
        dc.Restore();
    }

    private static void DrawCenteredText(
        DrawingContext dc,
        TextLayout? layout,
        Color fg,
        double opacity,
        double left,
        double right,
        double top,
        double height)
    {
        if (layout is null)
        {
            return;
        }
        float x = (float)(left + (right - left - layout.Width) * 0.5);
        float y = (float)(top + (height - layout.Height) * 0.5);
        Color effective = opacity >= 0.999 ? fg : Oklch.WithAlpha(fg, fg.A * opacity);
        layout.Paint(dc, new Point(x, y), new Paint(effective));
    }
}
