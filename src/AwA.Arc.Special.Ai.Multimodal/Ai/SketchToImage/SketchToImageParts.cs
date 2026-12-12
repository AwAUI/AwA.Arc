using System;
using System.Collections.Generic;
using System.Numerics;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Graphics.Text;
using AwAUI.Text;

namespace AwA.Arc.Special.Ai;

/// <summary>
/// Retained renderer for the thin 2 px progress line under the canvas (1:1 port of official
/// <c>TKCode.Arc.SketchToImageProgress</c>). Zero heap allocations per frame.
/// </summary>
internal sealed class SketchToImageProgressRenderer
{
    private double _fraction;

    public double Fraction
    {
        get => _fraction;
        set => _fraction = Math.Clamp(value, 0.0, 1.0);
    }

    public bool IsHovered { get; set; }

    public bool IsScrubbing { get; set; }

    public void Paint(DrawingContext dc, Rect box, ArcDesignTokens tokens, SketchToImageTone tone, bool interactiveScrub)
    {
        float w = box.Width;
        float h = box.Height;
        if (w <= 0f || h <= 0f)
        {
            return;
        }

        float barH = SketchToImageToken.ProgressHeight;
        if (interactiveScrub && (IsHovered || IsScrubbing))
        {
            barH = 3.5f;
        }
        float y = box.Y + (h - barH) * 0.5f;
        float radius = barH * 0.5f;

        dc.FillRoundRect(new RoundRect(new Rect(box.X, y, w, barH), radius), tokens.BorderSubtle);

        Color fill = SketchToImageToken.ResolveInkColor(tokens, tone);
        if (_fraction > 0.0)
        {
            float fillW = MathF.Max(barH, (float)(w * _fraction));
            dc.FillRoundRect(new RoundRect(new Rect(box.X, y, MathF.Min(w, fillW), barH), radius), fill);
        }

        if (interactiveScrub && (IsHovered || IsScrubbing))
        {
            float thumbX = box.X + (float)(w * _fraction);
            thumbX = Math.Clamp(thumbX, box.X + 4f, box.Right - 4f);
            float cy = box.Y + h * 0.5f;
            dc.FillCircle(new Point(thumbX, cy), IsScrubbing ? 4.5f : 3.5f, fill);
        }
    }
}

/// <summary>
/// Retained zero-allocation renderer for the stage glyph + crossfading, shimmering stage label (1:1 port of official
/// <c>TKCode.Arc.SketchToImageStageLabel</c> + <c>ArcContentSwap</c> + <c>ToolCallText</c>):
/// draws the 16 px Lucide stage icon (Hourglass / Pencil / Brush / Sparkles / Check) in the tone color, crossfades
/// outgoing label out (100 ms) while lifting incoming label in (160 ms, 2 px rise), and sweeps a 4.4 em bell shimmer
/// across busy stages (<c>Sketching</c>, <c>Blocking</c>, <c>Refining</c>) without rebuilding the DOM.
/// </summary>
internal sealed class SketchToImageStageRenderer
{
    private const double ExitDuration = 0.10;
    private const double EnterDuration = 0.16;
    private const double ReducedExitDuration = 0.13;
    private const float EnterRisePx = 2f;

    // ToolCallText shimmer constants
    private const double BandEm = 2.2;
    private const double SweepSeconds = 1.8;
    private const double RestSeconds = 0.6;
    private const double FirstDelay = 0.3;
    private const double ShimmerSettleSeconds = 0.36;

    private static readonly string[] s_uiFonts = ["Geist", "Inter", "SF Pro Text", "SF Pro Display", "Segoe UI", "system-ui", "sans-serif"];
    private static readonly Stroke s_glyphStroke = new(1.75f, StrokeCap.Round, StrokeJoin.Round);

    /// <summary>Lucide "brush" path data (exact match to <c>TKCode.Arc.SketchToImage.BrushGlyph</c>).</summary>
    internal const string BrushGlyphData =
        "m9.06 11.9 8.07-8.06a2.85 2.85 0 1 1 4.03 4.03l-8.06 8.08 M7.07 14.94c-1.66 0-3 1.35-3 3.02 0 1.33-2.5 1.52-2 2.02 1.08 1.1 2.49 2.02 4 2.02 2.2 0 4-1.8 4-4.04a3.01 3.01 0 0 0-3-3.02z";

    private static readonly VectorPath s_hourglassPath = SketchToImageSvgPath.ParseVectorPath(
        "M5 22h14 M5 2h14 M17 22v-4.172a2 2 0 0 0-.586-1.414L12 12l-4.414 4.414A2 2 0 0 0 7 17.828V22 M7 2v4.172a2 2 0 0 0 .586 1.414L12 12l4.414-4.414A2 2 0 0 0 17 6.172V2");

    private static readonly VectorPath s_pencilPath = SketchToImageSvgPath.ParseVectorPath(
        "M21.174 6.812a1 1 0 0 0-3.986-3.987L3.842 16.174a2 2 0 0 0-.5.83l-1.321 4.352a.5.5 0 0 0 .623.622l4.353-1.32a2 2 0 0 0 .83-.497z M15 5l4 4");

    private static readonly VectorPath s_brushPath = SketchToImageSvgPath.ParseVectorPath(BrushGlyphData);

    private static readonly VectorPath s_sparklesPath = SketchToImageSvgPath.ParseVectorPath(
        "M11.017 2.814a1 1 0 0 1 1.966 0l1.051 5.558a2 2 0 0 0 1.594 1.594l5.558 1.051a1 1 0 0 1 0 1.966l-5.558 1.051a2 2 0 0 0-1.594 1.594l-1.051 5.558a1 1 0 0 1-1.966 0l-1.051-5.558a2 2 0 0 0-1.594-1.594l-5.558-1.051a1 1 0 0 1 0-1.966l5.558-1.051a2 2 0 0 0 1.594-1.594z M20 2v4 M22 4h-4 M2 20a2 2 0 1 0 4 0a2 2 0 1 0 -4 0z");

    private static readonly VectorPath s_checkPath = SketchToImageSvgPath.ParseVectorPath("M20 6 9 17l-5-5");

    private readonly Dictionary<string, TextLayout> _layouts = new(16, StringComparer.Ordinal);
    private TextEngine? _engine;

    private SketchToImageStatus _currentStage;
    private SketchToImageStatus _exitingStage;
    private string _currentText = string.Empty;
    private string? _exitingText;
    private bool _initialized;

    private double _clock;
    private double _swapStart = double.NegativeInfinity;
    private ArcMotionLevel _level = ArcMotionLevel.Off;

    private bool _shimmering;
    private double _shimmerTime;
    private double _shimmerSettleStart = double.NegativeInfinity;
    private double _shimmerMix;

    // Cached paints (0 B/frame steady state)
    private Color _cachedSolidColor;
    private Color _cachedDimColor;
    private Color _cachedBandColor;
    private float _cachedBandHalf;
    private bool _hasSolidPaint;
    private bool _hasDimPaint;
    private bool _hasBandPaint;
    private Paint _solidPaint;
    private Paint _dimPaint;
    private Paint _bandPaint;

    public SketchToImageStatus Stage => _currentStage;
    public string Text => _currentText;
    public bool IsShimmering => _shimmering;
    public bool IsCrossfading => _exitingText is not null || (_clock - _swapStart < SwapDuration);

    private double SwapDuration => _level switch
    {
        ArcMotionLevel.Full => EnterDuration,
        ArcMotionLevel.Reduced => ReducedExitDuration,
        _ => 0.0,
    };

    public static VectorPath GlyphPathOf(SketchToImageStatus stage) => stage switch
    {
        SketchToImageStatus.Sketching => s_pencilPath,
        SketchToImageStatus.Blocking => s_brushPath,
        SketchToImageStatus.Refining => s_sparklesPath,
        SketchToImageStatus.Done => s_checkPath,
        _ => s_hourglassPath,
    };

    public static string GlyphKeyOf(SketchToImageStatus stage) => stage switch
    {
        SketchToImageStatus.Sketching => "pencil",
        SketchToImageStatus.Blocking => "brush",
        SketchToImageStatus.Refining => "sparkles",
        SketchToImageStatus.Done => "check",
        _ => "hourglass",
    };

    public bool Configure(SketchToImageStatus stage, string text, bool busy, ArcMotionLevel level, bool mounted)
    {
        ArcMotionLevel effective = mounted ? level : ArcMotionLevel.Off;
        bool levelChanged = effective != _level;
        _level = effective;

        bool changed = !_initialized || _currentStage != stage || !string.Equals(_currentText, text, StringComparison.Ordinal);
        if (!_initialized)
        {
            _initialized = true;
            _currentStage = stage;
            _currentText = text;
            _exitingText = null;
            _swapStart = double.NegativeInfinity;
            _shimmering = busy;
            _shimmerMix = busy && effective != ArcMotionLevel.Off ? 1.0 : 0.0;
            _shimmerTime = 0.0;
        }
        else if (changed)
        {
            if (effective != ArcMotionLevel.Off)
            {
                _exitingStage = _currentStage;
                _exitingText = _currentText;
                _swapStart = _clock;
            }
            else
            {
                _exitingText = null;
                _swapStart = double.NegativeInfinity;
            }
            _currentStage = stage;
            _currentText = text;
            _shimmering = busy;
            _shimmerTime = 0.0;
            _shimmerSettleStart = double.NegativeInfinity;
            _shimmerMix = busy && effective != ArcMotionLevel.Off ? 1.0 : 0.0;
        }
        else if (busy != _shimmering || levelChanged)
        {
            bool wasShimmering = _shimmering;
            _shimmering = busy;
            if (effective == ArcMotionLevel.Off)
            {
                _shimmerMix = 0.0;
                _shimmerSettleStart = double.NegativeInfinity;
            }
            else if (busy)
            {
                if (!wasShimmering) _shimmerTime = 0.0;
                _shimmerMix = 1.0;
                _shimmerSettleStart = double.NegativeInfinity;
            }
            else if (wasShimmering && effective == ArcMotionLevel.Full)
            {
                _shimmerSettleStart = _clock;
            }
            else
            {
                _shimmerMix = 0.0;
                _shimmerSettleStart = double.NegativeInfinity;
            }
            changed = true;
        }

        if (effective == ArcMotionLevel.Off)
        {
            _exitingText = null;
            _swapStart = double.NegativeInfinity;
            _shimmerMix = 0.0;
        }

        return changed;
    }

    public bool NeedsFrames()
    {
        if (_level == ArcMotionLevel.Off) return false;
        if (_exitingText is not null || (_clock - _swapStart < SwapDuration)) return true;
        if (_level == ArcMotionLevel.Full && _shimmering) return true;
        if (_level == ArcMotionLevel.Full && !double.IsNegativeInfinity(_shimmerSettleStart)
            && (_clock - _shimmerSettleStart < ShimmerSettleSeconds))
        {
            return true;
        }
        return false;
    }

    public bool Advance(double seconds)
    {
        double dt = Math.Clamp(seconds, 0.0, 0.1);
        _clock += dt;

        double exitLimit = _level == ArcMotionLevel.Full ? ExitDuration : ReducedExitDuration;
        if (_exitingText is not null && (_clock - _swapStart >= exitLimit))
        {
            _exitingText = null;
        }

        if (_shimmering && _level == ArcMotionLevel.Full)
        {
            _shimmerTime += dt;
            _shimmerMix = 1.0;
        }
        else if (!double.IsNegativeInfinity(_shimmerSettleStart) && _level == ArcMotionLevel.Full)
        {
            double p = (_clock - _shimmerSettleStart) / ShimmerSettleSeconds;
            if (p >= 1.0)
            {
                _shimmerMix = 0.0;
                _shimmerSettleStart = double.NegativeInfinity;
            }
            else
            {
                _shimmerMix = 1.0 - EaseOut(p);
            }
        }

        return NeedsFrames();
    }

    public void Paint(DrawingContext dc, TextEngine engine, Rect box, ArcDesignTokens tokens, SketchToImageTone tone)
    {
        if (box.Width <= 0f || box.Height <= 0f) return;

        const float fontSize = 13f;
        Color ink = SketchToImageToken.ResolveInkColor(tokens, tone);
        Color highlight = SketchToImageToken.ResolveShimmerHighlight(tokens);
        EnsurePaints(tokens.Foreground, tokens.TextMuted, highlight, fontSize);

        dc.Save();
        dc.ClipRect(new Rect(box.X - 1f, box.Y - 4f, box.Width + 2f, box.Height + 8f));

        // 1. Exiting stage (fade out)
        if (!string.IsNullOrEmpty(_exitingText))
        {
            double exitDur = _level == ArcMotionLevel.Full ? ExitDuration : ReducedExitDuration;
            double p = Math.Clamp((_clock - _swapStart) / exitDur, 0.0, 1.0);
            float alpha = (float)(1.0 - EaseOut(p));
            if (alpha > 0.01f)
            {
                PaintStageRow(dc, engine, box, _exitingStage, _exitingText, ink, alpha, riseY: -EnterRisePx * (float)p, allowShimmer: false);
            }
        }

        // 2. Entering / steady stage
        if (!string.IsNullOrEmpty(_currentText))
        {
            float enterAlpha = 1f;
            float riseY = 0f;
            if (_level == ArcMotionLevel.Full && !double.IsNegativeInfinity(_swapStart))
            {
                double p = (_clock - _swapStart) / EnterDuration;
                if (p < 1.0)
                {
                    double eased = EaseOut(p);
                    enterAlpha = (float)eased;
                    riseY = EnterRisePx * (float)(1.0 - eased);
                }
            }
            if (enterAlpha > 0.01f)
            {
                PaintStageRow(dc, engine, box, _currentStage, _currentText, ink, enterAlpha, riseY, allowShimmer: true);
            }
        }

        dc.Restore();
    }

    private void PaintStageRow(
        DrawingContext dc,
        TextEngine engine,
        Rect box,
        SketchToImageStatus stage,
        string text,
        Color ink,
        float alpha,
        float riseY,
        bool allowShimmer)
    {
        float glyphSize = SketchToImageToken.StageGlyphSize;
        float glyphY = box.Y + (box.Height - glyphSize) * 0.5f + riseY;

        // Icon in tone color
        Color glyphColor = Oklch.WithAlpha(ink, alpha * ink.A);
        dc.Save();
        dc.Translate(box.X, glyphY);
        float glyphScale = glyphSize / 24f;
        dc.Transform(Matrix3x2.CreateScale(glyphScale, glyphScale));
        dc.StrokePath(GlyphPathOf(stage), glyphColor, s_glyphStroke);
        dc.Restore();

        // Label text
        float textX = box.X + glyphSize + SketchToImageToken.StageGap;
        TextLayout layout = GetLayout(engine, text);
        float textY = box.Y + (box.Height - layout.Height) * 0.5f + riseY;

        if (!allowShimmer || _shimmerMix <= 0.001 || _level == ArcMotionLevel.Off)
        {
            PaintWithAlpha(dc, layout, textX, textY, _solidPaint, alpha);
            return;
        }

        if (_shimmerMix >= 0.999)
        {
            PaintWithAlpha(dc, layout, textX, textY, _dimPaint, alpha);
        }
        else
        {
            PaintWithAlpha(dc, layout, textX, textY, _solidPaint, alpha * (float)(1.0 - _shimmerMix));
            PaintWithAlpha(dc, layout, textX, textY, _dimPaint, alpha * (float)_shimmerMix);
        }

        if (_level == ArcMotionLevel.Full && _shimmering && _hasBandPaint)
        {
            double cycle = SweepSeconds + RestSeconds;
            double activeTime = _shimmerTime - FirstDelay;
            if (activeTime >= 0.0)
            {
                double inCycle = activeTime % cycle;
                if (inCycle < SweepSeconds)
                {
                    float progress = (float)(inCycle / SweepSeconds);
                    float bandHalf = _cachedBandHalf;
                    float span = layout.Width + bandHalf * 2f;
                    float bandCenterX = textX - bandHalf + progress * span;

                    bool pushed = alpha < 0.995f;
                    if (pushed) dc.PushLayer(new LayerOptions(alpha));
                    dc.Save();
                    dc.Translate(bandCenterX, 0f);
                    layout.Paint(dc, new Point(textX - bandCenterX, textY), _bandPaint);
                    dc.Restore();
                    if (pushed) dc.PopLayer();
                }
            }
        }
    }

    private void EnsurePaints(Color textColor, Color mutedColor, Color highlightColor, float fontSize)
    {
        Color dimColor = Oklch.MixOklab(mutedColor, textColor, 0.14);
        float bandHalf = (float)(fontSize * BandEm);

        if (!_hasSolidPaint || !_cachedSolidColor.Equals(textColor))
        {
            _hasSolidPaint = true;
            _cachedSolidColor = textColor;
            _solidPaint = new Paint(textColor);
        }
        if (!_hasDimPaint || !_cachedDimColor.Equals(dimColor))
        {
            _hasDimPaint = true;
            _cachedDimColor = dimColor;
            _dimPaint = new Paint(dimColor);
        }
        if (!_hasBandPaint || !_cachedBandColor.Equals(highlightColor) || MathF.Abs(_cachedBandHalf - bandHalf) > 0.1f)
        {
            _hasBandPaint = true;
            _cachedBandColor = highlightColor;
            _cachedBandHalf = bandHalf;
            Span<GradientStop> stops =
            [
                new GradientStop(0f, Oklch.WithAlpha(highlightColor, 0.0)),
                new GradientStop(0.24f, Oklch.WithAlpha(highlightColor, 0.42 * highlightColor.A)),
                new GradientStop(0.5f, highlightColor),
                new GradientStop(0.76f, Oklch.WithAlpha(highlightColor, 0.42 * highlightColor.A)),
                new GradientStop(1f, Oklch.WithAlpha(highlightColor, 0.0)),
            ];
            _bandPaint = new Paint(new LinearGradientBrush(new Point(-bandHalf, 0f), new Point(bandHalf, 0f), stops));
        }
    }

    private static void PaintWithAlpha(DrawingContext dc, TextLayout layout, float x, float y, Paint paint, float alpha)
    {
        if (alpha >= 0.995f)
        {
            layout.Paint(dc, new Point(x, y), paint);
            return;
        }
        dc.PushLayer(new LayerOptions(Math.Clamp(alpha, 0f, 1f)));
        layout.Paint(dc, new Point(x, y), paint);
        dc.PopLayer();
    }

    private TextLayout GetLayout(TextEngine engine, string text)
    {
        if (!ReferenceEquals(_engine, engine))
        {
            _layouts.Clear();
            _engine = engine;
        }
        if (_layouts.Count > 24)
        {
            _layouts.Clear();
        }
        if (_layouts.TryGetValue(text, out var cached))
        {
            return cached;
        }

        var style = new TextStyle
        {
            FontFamilies = s_uiFonts,
            FontSize = 13f,
            FontWeight = FontWeight.Medium,
            LetterSpacing = -0.13f,
            Color = Color.Black,
        };
        var para = new ParagraphStyle
        {
            TextStyle = style,
            TextAlign = TextAlign.Start,
            MaxLines = 1,
            WhiteSpace = WhiteSpace.NoWrap,
        };
        var layout = engine.CreateLayout(text, para, float.PositiveInfinity);
        _layouts[text] = layout;
        return layout;
    }

    private static double EaseOut(double u)
    {
        u = Math.Clamp(u, 0.0, 1.0);
        double inv = 1.0 - u;
        return 1.0 - inv * inv * inv;
    }
}

/// <summary>
/// Retained zero-rebuild renderer for the right-aligned fixed-40 px tabular percent counter beside the Replay button.
/// Caches shaped <see cref="TextLayout"/>s per formatted string so steady ticking allocates nothing.
/// </summary>
internal sealed class SketchToImagePercentRenderer
{
    private static readonly string[] s_uiFonts = ["Geist", "Inter", "SF Pro Text", "SF Pro Display", "Segoe UI", "system-ui", "sans-serif"];

    private readonly Dictionary<string, TextLayout> _layouts = new(128, StringComparer.Ordinal);
    private TextEngine? _engine;
    private Color _cachedColor;
    private bool _hasPaint;
    private Paint _paint;

    public string Text { get; set; } = "0%";

    public void Paint(DrawingContext dc, TextEngine engine, Rect box, ArcDesignTokens tokens)
    {
        if (box.Width <= 0f || box.Height <= 0f || string.IsNullOrEmpty(Text))
        {
            return;
        }

        Color color = tokens.TextSecondary;
        if (!_hasPaint || !_cachedColor.Equals(color))
        {
            _hasPaint = true;
            _cachedColor = color;
            _paint = new Paint(color);
        }

        TextLayout layout = GetLayout(engine, Text);
        float x = box.Right - layout.Width;
        float y = box.Y + (box.Height - layout.Height) * 0.5f;
        layout.Paint(dc, new Point(x, y), _paint);
    }

    private TextLayout GetLayout(TextEngine engine, string text)
    {
        if (!ReferenceEquals(_engine, engine))
        {
            _layouts.Clear();
            _engine = engine;
        }
        if (_layouts.Count > 128)
        {
            _layouts.Clear();
        }
        if (_layouts.TryGetValue(text, out var cached))
        {
            return cached;
        }

        var style = new TextStyle
        {
            FontFamilies = s_uiFonts,
            FontSize = 12f,
            FontWeight = FontWeight.Medium,
            Color = Color.Black,
        };
        var para = new ParagraphStyle
        {
            TextStyle = style,
            TextAlign = TextAlign.End,
            MaxLines = 1,
            WhiteSpace = WhiteSpace.NoWrap,
        };
        var layout = engine.CreateLayout(text, para, float.PositiveInfinity);
        _layouts[text] = layout;
        return layout;
    }
}
