using System;
using System.Collections.Generic;
using AwA.Arc.Motion;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Graphics.Text;
using AwAUI.Text;

namespace AwA.Arc.Special.Ai;

/// <summary>
/// Zero-allocation status label renderer for <see cref="AiSpark"/> (<see cref="AiSparkVariant.Pill"/>,
/// <see cref="AiSparkVariant.Button"/>, and <see cref="AiSparkVariant.Inline"/>):
/// caches shaped <see cref="TextLayout"/>s, crossfades old text out (100 ms) while lifting new text in (160 ms, 2 px
/// rise), springs label width smoothly (<see cref="ArcMotionPresets.Smooth"/>), and sweeps a soft 4.4 em bell-shaped
/// shimmer band over a dimmed base while busy (1.8 s sweep, 0.6 s rest, 0.3 s first delay, 360 ms settle), matching
/// official <c>TKCode.Arc</c> (<c>ArcContentSwap</c> + <c>SpringSizeDecorator</c> + <c>ToolCallText</c>) 1:1.
/// </summary>
internal sealed class AiSparkLabelEngine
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
    private static readonly double s_widthSettle = ArcMotionPresets.Smooth.EstimateSettle(0.05, 0.2).TotalSeconds;

    private readonly Dictionary<LayoutKey, TextLayout> _layouts = new(32);
    private TextEngine? _engine;

    private string _currentText = string.Empty;
    private string? _exitingText;
    private bool _initialized;

    private double _clock;
    private double _swapStart = double.NegativeInfinity;
    private ArcMotionLevel _level = ArcMotionLevel.Off;

    // Width spring (smooth 0.4s critically damped spring)
    private double _widthCurrent;
    private double _widthTarget;
    private double _widthOffset;
    private double _widthVelocity;
    private double _widthBlendStart = double.NegativeInfinity;
    private bool _widthSpringing;
    private bool _hasMeasuredWidth;

    // Busy shimmer state
    private bool _shimmering;
    private double _shimmerTime;
    private double _shimmerSettleStart = double.NegativeInfinity;
    private double _shimmerMix; // 0 = solid, 1 = dim base + sweeping band

    // Cached paints (rebuilt only when colors or font size change -> 0 B/frame)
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

    private readonly record struct LayoutKey(string Text, int SizeDeci);

    public string CurrentText => _currentText;
    public bool IsShimmering => _shimmering;
    public bool IsCrossfading => _exitingText is not null || (_clock - _swapStart < SwapDuration);
    public bool IsWidthSpringing => _widthSpringing;

    private double SwapDuration => _level switch
    {
        ArcMotionLevel.Full => EnterDuration,
        ArcMotionLevel.Reduced => ReducedExitDuration,
        _ => 0.0,
    };

    /// <summary>Updates text, busy shimmer state, and motion level. Preserves the same label if text is unchanged.</summary>
    public bool Configure(string text, bool busy, ArcMotionLevel level, bool mounted)
    {
        ArcMotionLevel effective = mounted ? level : ArcMotionLevel.Off;
        bool levelChanged = effective != _level;
        _level = effective;

        bool textChanged = !_initialized || !string.Equals(_currentText, text, StringComparison.Ordinal);
        bool layoutDirty = false;

        if (!_initialized)
        {
            _initialized = true;
            _currentText = text;
            _exitingText = null;
            _swapStart = double.NegativeInfinity;
            _shimmering = busy;
            _shimmerMix = busy && effective != ArcMotionLevel.Off ? 1.0 : 0.0;
            _shimmerTime = 0.0;
            layoutDirty = true;
        }
        else if (textChanged)
        {
            if (effective != ArcMotionLevel.Off)
            {
                _exitingText = _currentText;
                _swapStart = _clock;
            }
            else
            {
                _exitingText = null;
                _swapStart = double.NegativeInfinity;
            }
            _currentText = text;
            _shimmering = busy;
            _shimmerTime = 0.0;
            _shimmerSettleStart = double.NegativeInfinity;
            _shimmerMix = busy && effective != ArcMotionLevel.Off ? 1.0 : 0.0;
            layoutDirty = true;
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
                if (!wasShimmering)
                {
                    _shimmerTime = 0.0;
                }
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
        }

        if (effective == ArcMotionLevel.Off)
        {
            _exitingText = null;
            _swapStart = double.NegativeInfinity;
            _widthSpringing = false;
            _widthOffset = 0.0;
            _widthVelocity = 0.0;
            _widthCurrent = _widthTarget;
            _shimmerMix = 0.0;
        }

        return layoutDirty;
    }

    public bool NeedsFrames()
    {
        if (_level == ArcMotionLevel.Off)
        {
            return false;
        }
        if (_exitingText is not null || (_clock - _swapStart < SwapDuration))
        {
            return true;
        }
        if (_widthSpringing)
        {
            return true;
        }
        if (_level == ArcMotionLevel.Full && _shimmering)
        {
            return true;
        }
        if (_level == ArcMotionLevel.Full && !double.IsNegativeInfinity(_shimmerSettleStart) && (_clock - _shimmerSettleStart < ShimmerSettleSeconds))
        {
            return true;
        }
        return false;
    }

    /// <summary>Advances crossfade, width spring, and shimmer sweep. Returns true if layout width changed enough to invalidate layout.</summary>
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
                _shimmerMix = 1.0 - AiSparkPose.EaseOut(p);
            }
        }

        if (!_widthSpringing)
        {
            return false;
        }

        double tau = _clock - _widthBlendStart;
        double prev = _widthCurrent;
        if (tau >= s_widthSettle || _level != ArcMotionLevel.Full)
        {
            _widthCurrent = _widthTarget;
            _widthOffset = 0.0;
            _widthVelocity = 0.0;
            _widthSpringing = false;
        }
        else
        {
            var (x, _) = SpringSolver.Evaluate(ArcMotionPresets.Smooth, _widthOffset, _widthVelocity, tau);
            _widthCurrent = Math.Max(0.0, _widthTarget + x);
        }
        return Math.Abs(_widthCurrent - prev) >= 0.15;
    }

    /// <summary>Measures the current animated label width (px), starting a smooth width spring when target text changes.</summary>
    public float MeasureWidth(TextEngine engine, float fontSize)
    {
        if (string.IsNullOrEmpty(_currentText))
        {
            _widthTarget = 0.0;
            _widthCurrent = 0.0;
            _widthSpringing = false;
            return 0f;
        }

        TextLayout layout = GetLayout(engine, _currentText, fontSize);
        double target = Math.Ceiling(layout.Width);

        if (!_hasMeasuredWidth || _level != ArcMotionLevel.Full)
        {
            _hasMeasuredWidth = true;
            _widthTarget = target;
            _widthCurrent = target;
            _widthSpringing = false;
            _widthOffset = 0.0;
            _widthVelocity = 0.0;
            return (float)target;
        }

        if (Math.Abs(target - _widthTarget) >= 0.5)
        {
            double currentX = _widthCurrent;
            double currentV = 0.0;
            if (_widthSpringing)
            {
                var (x, v) = SpringSolver.Evaluate(ArcMotionPresets.Smooth, _widthOffset, _widthVelocity, _clock - _widthBlendStart);
                currentX = _widthTarget + x;
                currentV = v;
            }
            _widthTarget = target;
            _widthOffset = currentX - target;
            _widthVelocity = currentV;
            _widthBlendStart = _clock;
            _widthSpringing = Math.Abs(_widthOffset) >= 0.5;
            _widthCurrent = Math.Max(0.0, currentX);
        }

        return (float)_widthCurrent;
    }

    /// <summary>Paints the crossfading, busy-shimmering label inside <paramref name="clipRect"/> with 0 B/frame steady-state allocations.</summary>
    public void Paint(
        DrawingContext dc,
        TextEngine engine,
        Rect clipRect,
        float fontSize,
        Color textColor,
        Color mutedColor,
        Color highlightColor)
    {
        if (string.IsNullOrEmpty(_currentText) && string.IsNullOrEmpty(_exitingText))
        {
            return;
        }

        EnsurePaints(textColor, mutedColor, highlightColor, fontSize);

        dc.Save();
        // Expand vertical clip slightly so the 2 px lift-in never clips ascenders/descenders.
        dc.ClipRect(new Rect(clipRect.X - 1f, clipRect.Y - 4f, MathF.Max(0f, clipRect.Width + 2f), clipRect.Height + 8f));

        // 1. Exiting label (fade out over 100 ms in Full, 130 ms in Reduced)
        if (!string.IsNullOrEmpty(_exitingText))
        {
            double exitDur = _level == ArcMotionLevel.Full ? ExitDuration : ReducedExitDuration;
            double p = Math.Clamp((_clock - _swapStart) / exitDur, 0.0, 1.0);
            float alpha = (float)(1.0 - AiSparkPose.EaseOut(p));
            if (alpha > 0.01f)
            {
                TextLayout exitLayout = GetLayout(engine, _exitingText, fontSize);
                float ey = clipRect.Y + (clipRect.Height - exitLayout.Height) * 0.5f;
                PaintWithAlpha(dc, exitLayout, clipRect.X, ey, _solidPaint, alpha);
            }
        }

        // 2. Entering / steady label
        if (!string.IsNullOrEmpty(_currentText))
        {
            TextLayout layout = GetLayout(engine, _currentText, fontSize);
            float baseY = clipRect.Y + (clipRect.Height - layout.Height) * 0.5f;

            float enterAlpha = 1f;
            float riseY = 0f;
            if (_level == ArcMotionLevel.Full && !double.IsNegativeInfinity(_swapStart))
            {
                double p = (_clock - _swapStart) / EnterDuration;
                if (p < 1.0)
                {
                    double eased = AiSparkPose.EaseOut(p);
                    enterAlpha = (float)eased;
                    riseY = EnterRisePx * (float)(1.0 - eased);
                }
            }

            if (enterAlpha > 0.01f)
            {
                float y = baseY + riseY;
                if (_shimmerMix <= 0.001 || _level == ArcMotionLevel.Off)
                {
                    PaintWithAlpha(dc, layout, clipRect.X, y, _solidPaint, enterAlpha);
                }
                else
                {
                    // Base text: dimmed while busy (or settling back to solid over 360 ms).
                    if (_shimmerMix >= 0.999)
                    {
                        PaintWithAlpha(dc, layout, clipRect.X, y, _dimPaint, enterAlpha);
                    }
                    else
                    {
                        // Blend smoothly from dim to solid via two cached paints (0 allocations).
                        PaintWithAlpha(dc, layout, clipRect.X, y, _solidPaint, enterAlpha * (float)(1.0 - _shimmerMix));
                        PaintWithAlpha(dc, layout, clipRect.X, y, _dimPaint, enterAlpha * (float)_shimmerMix);
                    }

                    // Sweeping 4.4 em bell-shaped highlight band in Full motion (0 B/frame via CTM translation!).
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
                                float bandCenterX = clipRect.X - bandHalf + progress * span;

                                bool pushed = enterAlpha < 0.995f;
                                if (pushed)
                                {
                                    dc.PushLayer(new LayerOptions(enterAlpha));
                                }
                                dc.Save();
                                dc.Translate(bandCenterX, 0f);
                                layout.Paint(dc, new Point(clipRect.X - bandCenterX, y), _bandPaint);
                                dc.Restore();
                                if (pushed)
                                {
                                    dc.PopLayer();
                                }
                            }
                        }
                    }
                }
            }
        }

        dc.Restore();
    }

    private void EnsurePaints(Color textColor, Color mutedColor, Color highlightColor, float fontSize)
    {
        Color dimColor = Oklch.MixOklab(mutedColor, textColor, 0.12);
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

    private TextLayout GetLayout(TextEngine engine, string text, float fontSize)
    {
        if (!ReferenceEquals(_engine, engine))
        {
            _layouts.Clear();
            _engine = engine;
        }
        if (_layouts.Count > 32)
        {
            _layouts.Clear();
        }
        var key = new LayoutKey(text, (int)MathF.Round(fontSize * 10f));
        if (_layouts.TryGetValue(key, out var cached))
        {
            return cached;
        }

        var style = new TextStyle
        {
            FontFamilies = s_uiFonts,
            FontSize = fontSize,
            FontWeight = FontWeight.Medium,
            LetterSpacing = -0.01f * fontSize,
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
        _layouts[key] = layout;
        return layout;
    }
}
