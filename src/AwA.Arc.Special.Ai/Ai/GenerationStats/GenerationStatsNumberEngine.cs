using System;
using System.Collections.Generic;
using System.Globalization;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Graphics.Text;
using AwAUI.Text;

namespace AwA.Arc.Special.Ai;

/// <summary>
/// Retained counting value engine for <see cref="GenerationStats"/> (1:1 port of official
/// <c>TKCode.Arc.GenerationStatsNumber</c>): renders tabular digits (each digit in a cell as wide as <c>"0"</c>) that
/// glide linearly toward each new value over 100 ms so token chunks read as one smooth count, and shows a dash
/// placeholder when there is no value. Drops, format/unit changes, live clocks, and Reduced/Off motion cut straight to
/// the target. The reserved width grows monotonically during a run so sibling content never jitters, and frees on drop
/// or <see cref="Release"/>. Zero per-frame DOM rebuilds and zero per-frame allocations on paint.
/// </summary>
internal sealed class GenerationStatsNumberEngine
{
    private static readonly FontFeature[] s_tabularFeatures = [new FontFeature("tnum", 1)];

    private GenerationNumber? _target;
    private string _placeholder = "–";
    private double _displayValue;
    private double _glideStart;
    private double _glideElapsed;
    private bool _gliding;
    private float _reservedWidth;

    // Text layout cache keyed by TextEngine + font metrics
    private TextEngine? _cachedEngine;
    private float _cachedFontSize;
    private FontWeight _cachedWeight;
    private readonly TextLayout?[] _digitLayouts = new TextLayout?[10];
    private float _digitCellWidth;
    private float _lineHeight;
    private readonly Dictionary<string, TextLayout> _miscLayouts = new(16, StringComparer.Ordinal);

    /// <summary>The target number being approached, or null when displaying the placeholder.</summary>
    public GenerationNumber? Target => _target;

    /// <summary>True while linearly gliding from an earlier value to <see cref="Target"/>.</summary>
    public bool IsGliding => _gliding;

    /// <summary>The text drawn right now (the placeholder, or the current glided/rounded tabular value).</summary>
    public string DisplayText
    {
        get
        {
            if (_target is not { } t)
            {
                return _placeholder;
            }
            double rounded = Math.Round(_displayValue, t.Decimals, MidpointRounding.AwayFromZero);
            return $"{t.Prefix}{rounded.ToString("N" + t.Decimals, CultureInfo.InvariantCulture)}{t.Suffix}";
        }
    }

    /// <summary>Reserved horizontal width in pixels (grows monotonically during a run to prevent horizontal jitter).</summary>
    public float ReservedWidth => _reservedWidth;

    /// <summary>
    /// Updates the displayed number or placeholder. <paramref name="live"/> jumps immediately (live TTFT clock);
    /// <paramref name="instant"/> jumps once (initial mount, variant switch). Returns true if visual output changed.
    /// </summary>
    public bool Show(
        GenerationNumber? number,
        string placeholder,
        ArcMotionLevel motionLevel,
        bool isMounted,
        bool live = false,
        bool instant = false)
    {
        placeholder ??= "–";
        if (number is not { } next)
        {
            bool changed = _target is not null || !string.Equals(_placeholder, placeholder, StringComparison.Ordinal);
            _placeholder = placeholder;
            if (_target is not null)
            {
                _target = null;
                _gliding = false;
                _reservedWidth = 0f;
            }
            return changed;
        }

        _placeholder = placeholder;
        GenerationNumber? previous = _target;
        _target = next;
        if (previous is { } before && before == next)
        {
            return false;
        }

        double shown = _gliding ? _displayValue : (previous?.Value ?? next.Value);
        bool sameFormat = previous is { } p
            && p.Decimals == next.Decimals
            && string.Equals(p.Prefix, next.Prefix, StringComparison.Ordinal)
            && string.Equals(p.Suffix, next.Suffix, StringComparison.Ordinal);

        bool drop = previous is not null && sameFormat && next.Value < shown;
        if (drop)
        {
            _reservedWidth = 0f;
        }

        bool shouldGlide = !live
            && !instant
            && sameFormat
            && !drop
            && isMounted
            && motionLevel == ArcMotionLevel.Full;

        if (shouldGlide)
        {
            _glideStart = shown;
            _glideElapsed = 0.0;
            _displayValue = shown;
            _gliding = true;
        }
        else
        {
            _gliding = false;
            _displayValue = next.Value;
        }

        return true;
    }

    /// <summary>Frees the monotonically reserved width (start of a new request/run).</summary>
    public void Release()
    {
        _reservedWidth = 0f;
    }

    /// <summary>Snaps any active glide immediately to <see cref="Target"/> (motion change / unmount).</summary>
    public void Snap()
    {
        if (_target is { } t)
        {
            _displayValue = t.Value;
        }
        _gliding = false;
    }

    /// <summary>Advances the 100 ms linear glide by <paramref name="dt"/> seconds. Returns true if still animating or changed.</summary>
    public bool Step(double dt, ArcMotionLevel motionLevel)
    {
        if (!_gliding || _target is not { } target)
        {
            return false;
        }

        if (motionLevel != ArcMotionLevel.Full)
        {
            _displayValue = target.Value;
            _gliding = false;
            return true;
        }

        _glideElapsed += dt;
        double progress = Math.Clamp(_glideElapsed / GenerationStatsTokens.NumberGlideSeconds, 0.0, 1.0);
        _displayValue = _glideStart + (target.Value - _glideStart) * progress;
        if (progress >= 1.0)
        {
            _displayValue = target.Value;
            _gliding = false;
        }
        return true;
    }

    /// <summary>Measures the current text and updates the monotonic reserved width.</summary>
    public Size Measure(TextEngine engine, float fontSize, FontWeight weight, float minHeight = 0f)
    {
        EnsureMetrics(engine, fontSize, weight);
        float w = MeasureTextWidth(engine, DisplayText);
        if (w > _reservedWidth)
        {
            _reservedWidth = w;
        }
        return new Size(MathF.Ceiling(_reservedWidth), MathF.Max(minHeight, MathF.Ceiling(_lineHeight)));
    }

    /// <summary>
    /// Paints the tabular number (or placeholder) vertically centered inside <paramref name="bounds"/> at
    /// <paramref name="bounds"/>.X. Returns the drawn width.
    /// </summary>
    public float Paint(
        DrawingContext dc,
        TextEngine engine,
        Rect bounds,
        float fontSize,
        FontWeight weight,
        Color color)
    {
        EnsureMetrics(engine, fontSize, weight);
        string text = DisplayText;
        float drawnWidth = MeasureTextWidth(engine, text);
        if (drawnWidth > _reservedWidth)
        {
            _reservedWidth = drawnWidth;
        }

        float centerY = bounds.Y + bounds.Height * 0.5f;
        var paint = new Paint(color);

        if (_target is null)
        {
            var layout = GetMiscLayout(engine, text);
            float y = centerY - layout.Height * 0.5f;
            layout.Paint(dc, new Point(bounds.X, y), paint);
            return layout.Width;
        }

        // Draw prefix, tabular digits (each centered in fixed _digitCellWidth cell), punctuation, and suffix
        float x = bounds.X;
        int len = text.Length;
        int i = 0;
        while (i < len)
        {
            char ch = text[i];
            if (ch is >= '0' and <= '9')
            {
                var dLayout = _digitLayouts[ch - '0']!;
                float dx = x + (_digitCellWidth - dLayout.Width) * 0.5f;
                float dy = centerY - dLayout.Height * 0.5f;
                dLayout.Paint(dc, new Point(dx, dy), paint);
                x += _digitCellWidth;
                i++;
            }
            else
            {
                // Batch contiguous non-digit run (prefix, ",", ".", suffix) for crisp kerning & zero per-char allocs
                int start = i;
                while (i < len && text[i] is < '0' or > '9')
                {
                    i++;
                }
                string run = start == 0 && i == len ? text : text.Substring(start, i - start);
                var rLayout = GetMiscLayout(engine, run);
                float ry = centerY - rLayout.Height * 0.5f;
                rLayout.Paint(dc, new Point(x, ry), paint);
                x += rLayout.Width;
            }
        }
        return x - bounds.X;
    }

    private float MeasureTextWidth(TextEngine engine, string text)
    {
        if (_target is null)
        {
            return GetMiscLayout(engine, text).Width;
        }

        float w = 0f;
        int len = text.Length;
        int i = 0;
        while (i < len)
        {
            if (text[i] is >= '0' and <= '9')
            {
                w += _digitCellWidth;
                i++;
            }
            else
            {
                int start = i;
                while (i < len && text[i] is < '0' or > '9')
                {
                    i++;
                }
                string run = start == 0 && i == len ? text : text.Substring(start, i - start);
                w += GetMiscLayout(engine, run).Width;
            }
        }
        return w;
    }

    private void EnsureMetrics(TextEngine engine, float fontSize, FontWeight weight)
    {
        if (ReferenceEquals(_cachedEngine, engine)
            && MathF.Abs(_cachedFontSize - fontSize) < 0.01f
            && _cachedWeight == weight)
        {
            return;
        }

        _cachedEngine = engine;
        _cachedFontSize = fontSize;
        _cachedWeight = weight;
        _miscLayouts.Clear();

        var style = new TextStyle
        {
            FontFamilies = GenerationStatsTokens.UiFonts,
            FontSize = fontSize,
            FontWeight = weight,
            Color = Color.Black,
            Features = s_tabularFeatures,
        };
        var para = new ParagraphStyle { TextStyle = style, MaxLines = 1 };

        float maxH = 0f;
        for (int d = 0; d < 10; d++)
        {
            string s = d switch
            {
                0 => "0",
                1 => "1",
                2 => "2",
                3 => "3",
                4 => "4",
                5 => "5",
                6 => "6",
                7 => "7",
                8 => "8",
                _ => "9",
            };
            var layout = engine.CreateLayout(s, para, float.PositiveInfinity);
            _digitLayouts[d] = layout;
            if (layout.Height > maxH) maxH = layout.Height;
        }

        // Exact 1:1 with RollingDigits: every digit occupies a cell as wide as "0"
        _digitCellWidth = MathF.Max(1f, _digitLayouts[0]!.Width);
        _lineHeight = MathF.Max(fontSize, maxH);
    }

    private TextLayout GetMiscLayout(TextEngine engine, string text)
    {
        if (_miscLayouts.TryGetValue(text, out var cached))
        {
            return cached;
        }
        var style = new TextStyle
        {
            FontFamilies = GenerationStatsTokens.UiFonts,
            FontSize = _cachedFontSize,
            FontWeight = _cachedWeight,
            Color = Color.Black,
            Features = s_tabularFeatures,
        };
        var para = new ParagraphStyle { TextStyle = style, MaxLines = 1 };
        var layout = engine.CreateLayout(text, para, float.PositiveInfinity);
        if (_miscLayouts.Count > 48)
        {
            _miscLayouts.Clear();
        }
        _miscLayouts[text] = layout;
        return layout;
    }
}
