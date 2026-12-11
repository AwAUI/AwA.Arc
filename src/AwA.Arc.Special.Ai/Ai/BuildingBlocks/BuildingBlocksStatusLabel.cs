using System;
using System.Collections.Generic;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Graphics.Text;
using AwAUI.Text;

namespace AwA.Arc.Special.Ai;

/// <summary>
/// Zero-allocation crossfading phase label renderer for <see cref="BuildingBlocks"/>, mirroring official
/// <c>ArcContentSwap Mode="Label"</c>: caches shaped <see cref="TextLayout"/> instances, fades the outgoing label out
/// (100 ms in Full, 130 ms in Reduced) while lifting the incoming label in (160 ms, 2 px rise in Full), and clips
/// cleanly inside its slot so long labels never stretch the component width.
/// </summary>
internal sealed class BuildingBlocksStatusLabel
{
    private const double ExitDuration = 0.10;
    private const double EnterDuration = 0.16;
    private const double ReducedDuration = 0.13;
    private const float EnterRisePx = 2f;

    private static readonly string[] s_uiFonts = ["Geist", "Inter", "SF Pro Text", "SF Pro Display", "Segoe UI", "system-ui", "sans-serif"];

    private readonly Dictionary<LayoutKey, TextLayout> _layouts = new(16);
    private TextEngine? _engine;
    private string _current = string.Empty;
    private string? _exiting;
    private bool _initialized;
    private double _clock;
    private double _swapStart = double.NegativeInfinity;
    private ArcMotionLevel _level = ArcMotionLevel.Off;

    private Color _cachedColor;
    private bool _hasPaint;
    private Paint _solidPaint;

    private readonly record struct LayoutKey(string Text, int SizeDeci);

    public string CurrentText => _current;

    public bool NeedsFrames
    {
        get
        {
            if (_level == ArcMotionLevel.Off)
            {
                return false;
            }
            double dur = _level == ArcMotionLevel.Full ? EnterDuration : ReducedDuration;
            return _exiting is not null || (_clock - _swapStart < dur);
        }
    }

    public bool Configure(string text, ArcMotionLevel level, bool animate)
    {
        _level = level;
        bool changed = !_initialized || !string.Equals(_current, text, StringComparison.Ordinal);

        if (!_initialized)
        {
            _initialized = true;
            _current = text;
            _exiting = null;
            _swapStart = double.NegativeInfinity;
            return true;
        }

        if (changed)
        {
            if (animate && level != ArcMotionLevel.Off)
            {
                _exiting = _current;
                _swapStart = _clock;
            }
            else
            {
                _exiting = null;
                _swapStart = double.NegativeInfinity;
            }
            _current = text;
            return true;
        }

        if (level == ArcMotionLevel.Off && (_exiting is not null || !double.IsNegativeInfinity(_swapStart)))
        {
            _exiting = null;
            _swapStart = double.NegativeInfinity;
            return true;
        }

        return false;
    }

    public bool Advance(double seconds)
    {
        if (seconds <= 0 || !NeedsFrames)
        {
            return false;
        }
        _clock += seconds;
        double exitLimit = _level == ArcMotionLevel.Full ? ExitDuration : ReducedDuration;
        if (_exiting is not null && (_clock - _swapStart >= exitLimit))
        {
            _exiting = null;
        }
        return true;
    }

    public void Paint(DrawingContext dc, TextEngine engine, Rect rect, float fontSize, Color color)
    {
        if (rect.Width <= 0.5f || rect.Height <= 0.5f)
        {
            return;
        }
        if (string.IsNullOrEmpty(_current) && string.IsNullOrEmpty(_exiting))
        {
            return;
        }

        if (!_hasPaint || !_cachedColor.Equals(color))
        {
            _hasPaint = true;
            _cachedColor = color;
            _solidPaint = new Paint(color);
        }

        dc.Save();
        dc.ClipRect(new Rect(rect.X, rect.Y - 3f, rect.Width, rect.Height + 6f));

        if (!string.IsNullOrEmpty(_exiting))
        {
            double exitDur = _level == ArcMotionLevel.Full ? ExitDuration : ReducedDuration;
            double p = Math.Clamp((_clock - _swapStart) / exitDur, 0.0, 1.0);
            float alpha = (float)(1.0 - EaseOut(p));
            if (alpha > 0.01f)
            {
                TextLayout exitLayout = GetLayout(engine, _exiting, fontSize);
                float ey = rect.Y + (rect.Height - exitLayout.Height) * 0.5f;
                PaintText(dc, exitLayout, rect.X, ey, _solidPaint, alpha);
            }
        }

        if (!string.IsNullOrEmpty(_current))
        {
            TextLayout layout = GetLayout(engine, _current, fontSize);
            float baseY = rect.Y + (rect.Height - layout.Height) * 0.5f;
            float alpha = 1f;
            float riseY = 0f;

            if (_level != ArcMotionLevel.Off && !double.IsNegativeInfinity(_swapStart))
            {
                double dur = _level == ArcMotionLevel.Full ? EnterDuration : ReducedDuration;
                double p = (_clock - _swapStart) / dur;
                if (p < 1.0)
                {
                    double eased = EaseOut(Math.Clamp(p, 0.0, 1.0));
                    alpha = (float)eased;
                    if (_level == ArcMotionLevel.Full)
                    {
                        riseY = EnterRisePx * (float)(1.0 - eased);
                    }
                }
            }

            if (alpha > 0.01f)
            {
                PaintText(dc, layout, rect.X, baseY + riseY, _solidPaint, alpha);
            }
        }

        dc.Restore();
    }

    private static void PaintText(DrawingContext dc, TextLayout layout, float x, float y, Paint paint, float alpha)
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
            FontWeight = FontWeight.Normal,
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

    private static double EaseOut(double p)
    {
        double inv = 1.0 - p;
        return 1.0 - inv * inv * inv;
    }
}
