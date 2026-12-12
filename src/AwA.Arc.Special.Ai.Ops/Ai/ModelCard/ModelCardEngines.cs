using System;
using System.Collections.Generic;
using System.Globalization;
using AwA.Arc.Motion;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Graphics.Text;
using AwAUI.Svg;
using AwAUI.Text;

namespace AwA.Arc.Special.Ai;

/// <summary>
/// Retained crossfading text engine for <see cref="ModelCard"/> (1:1 port of <c>TKCode.Arc.ModelCardText</c>):
/// fades outgoing text out over 100 ms and incoming text in over 160 ms on the standard curve with zero layout shift
/// and zero DOM rebuilds. Reserves <see cref="Lines"/> lines of height; Reduced/Off motion replaces immediately.
/// </summary>
internal sealed class ModelCardTextEngine
{
    private string _current = string.Empty;
    private string? _previous;
    private double _elapsed;
    private bool _swapping;
    private bool _initialized;

    // Layout cache
    private TextEngine? _cachedEngine;
    private string? _cachedCurText;
    private float _cachedCurWidth = -1f;
    private int _cachedCurLines = -1;
    private TextLayout? _curLayout;

    private string? _cachedPrevText;
    private float _cachedPrevWidth = -1f;
    private int _cachedPrevLines = -1;
    private TextLayout? _prevLayout;

    public float FontSize { get; set; } = ModelCardTokens.LabelFontSize;
    public float LineHeight { get; set; } = ModelCardTokens.LabelLineHeight;
    public FontWeight FontWeight { get; set; } = FontWeight.Normal;
    public bool UseMonoFont { get; set; }
    public int Lines { get; set; } = 1;
    public bool AlignRight { get; set; }

    public string Text => _current;
    public bool IsAnimating => _swapping;

    public bool Show(string text, ArcMotionLevel level, bool isMounted, bool animate)
    {
        text ??= string.Empty;
        if (_initialized && string.Equals(_current, text, StringComparison.Ordinal))
        {
            return false;
        }
        bool shouldCrossfade = _initialized && animate && isMounted && level == ArcMotionLevel.Full;
        if (shouldCrossfade)
        {
            _previous = _current;
            _current = text;
            _elapsed = 0.0;
            _swapping = true;
        }
        else
        {
            _previous = null;
            _current = text;
            _elapsed = 0.0;
            _swapping = false;
        }
        _initialized = true;
        return true;
    }

    public void Snap()
    {
        _previous = null;
        _swapping = false;
        _elapsed = 0.0;
    }

    public bool Step(double dt, ArcMotionLevel level)
    {
        if (!_swapping)
        {
            return false;
        }
        if (level != ArcMotionLevel.Full)
        {
            Snap();
            return true;
        }
        _elapsed += Math.Max(0.0, dt);
        if (_elapsed >= ModelCardTokens.TextFadeInSec)
        {
            Snap();
        }
        return true;
    }

    public Size Measure(TextEngine engine, float availableWidth)
    {
        int lines = Math.Max(1, Lines);
        float height = lines * LineHeight;
        if (string.IsNullOrEmpty(_current))
        {
            return new Size(0f, height);
        }
        float maxW = float.IsFinite(availableWidth) && availableWidth > 0f ? availableWidth : 4096f;
        var layout = EnsureLayout(engine, _current, maxW, lines, isPrev: false);
        float w = float.IsFinite(availableWidth) && availableWidth > 0f
            ? MathF.Min(MathF.Ceiling(layout.Width), availableWidth)
            : MathF.Ceiling(layout.Width);
        return new Size(w, height);
    }

    public void Paint(DrawingContext dc, TextEngine engine, Size bounds, Color color, float opacityMultiplier = 1f)
    {
        if (bounds.Width <= 0.5f || bounds.Height <= 0.5f || opacityMultiplier <= 0.002f)
        {
            return;
        }
        int lines = Math.Max(1, Lines);
        if (_swapping && !string.IsNullOrEmpty(_previous))
        {
            double outProgress = Math.Clamp(_elapsed / ModelCardTokens.TextFadeOutSec, 0.0, 1.0);
            float outAlpha = (float)(1.0 - ToolCallTokens.StandardEase(outProgress)) * opacityMultiplier;
            if (outAlpha > 0.004f)
            {
                var prevLayout = EnsureLayout(engine, _previous, bounds.Width, lines, isPrev: true);
                PaintLayout(dc, prevLayout, bounds, ArcSpecialAiParts.WithAlpha(color, color.A * outAlpha));
            }
        }
        if (!string.IsNullOrEmpty(_current))
        {
            float inAlpha = _swapping
                ? (float)ToolCallTokens.StandardEase(Math.Clamp(_elapsed / ModelCardTokens.TextFadeInSec, 0.0, 1.0)) * opacityMultiplier
                : opacityMultiplier;
            if (inAlpha > 0.004f)
            {
                var curLayout = EnsureLayout(engine, _current, bounds.Width, lines, isPrev: false);
                PaintLayout(dc, curLayout, bounds, ArcSpecialAiParts.WithAlpha(color, color.A * inAlpha));
            }
        }
    }

    private void PaintLayout(DrawingContext dc, TextLayout layout, Size bounds, Color color)
    {
        float x = AlignRight ? MathF.Max(0f, bounds.Width - layout.Width) : 0f;
        float y = Lines <= 1 ? MathF.Max(0f, (bounds.Height - layout.Height) * 0.5f) : 0f;
        layout.Paint(dc, new Point(x, y), new Paint(color));
    }

    private TextLayout EnsureLayout(TextEngine engine, string text, float maxWidth, int lines, bool isPrev)
    {
        float quantizedW = MathF.Ceiling(MathF.Max(1f, maxWidth));
        if (!ReferenceEquals(_cachedEngine, engine))
        {
            _cachedEngine = engine;
            _curLayout = null;
            _prevLayout = null;
        }
        if (!isPrev)
        {
            if (_curLayout is not null
                && string.Equals(_cachedCurText, text, StringComparison.Ordinal)
                && MathF.Abs(_cachedCurWidth - quantizedW) < 0.5f
                && _cachedCurLines == lines)
            {
                return _curLayout;
            }
            _cachedCurText = text;
            _cachedCurWidth = quantizedW;
            _cachedCurLines = lines;
            _curLayout = BuildLayout(engine, text, quantizedW, lines);
            return _curLayout;
        }
        if (_prevLayout is not null
            && string.Equals(_cachedPrevText, text, StringComparison.Ordinal)
            && MathF.Abs(_cachedPrevWidth - quantizedW) < 0.5f
            && _cachedPrevLines == lines)
        {
            return _prevLayout;
        }
        _cachedPrevText = text;
        _cachedPrevWidth = quantizedW;
        _cachedPrevLines = lines;
        _prevLayout = BuildLayout(engine, text, quantizedW, lines);
        return _prevLayout;
    }

    private TextLayout BuildLayout(TextEngine engine, string text, float maxWidth, int lines)
    {
        var style = new TextStyle
        {
            FontFamilies = UseMonoFont ? ToolCallTokens.MonoFonts : ToolCallTokens.UiFonts,
            FontSize = FontSize,
            FontWeight = FontWeight,
            Color = Color.Black,
            LineHeight = new LineHeight(new PixelLineHeight(LineHeight)),
        };
        var para = new ParagraphStyle
        {
            TextStyle = style,
            MaxLines = lines,
            WhiteSpace = lines > 1 ? WhiteSpace.Normal : WhiteSpace.NoWrap,
            Ellipsis = "…",
            TextAlign = AlignRight ? TextAlign.End : TextAlign.Start,
        };
        return engine.CreateLayout(text, para, maxWidth);
    }
}

/// <summary>
/// Retained rolling tabular-digit number engine for <see cref="ModelCard"/> (1:1 port of <c>TKCode.Arc.ModelCardNumber</c>):
/// renders tabular digits (<c>tnum</c>) that smoothly roll toward each new value over 220 ms in Full motion, or displays
/// a placeholder ("Not listed", "None") when null. Values appearing from a placeholder or in Reduced/Off motion snap at once.
/// Zero per-frame DOM rebuilds.
/// </summary>
internal sealed class ModelCardNumberEngine
{
    private static readonly FontFeature[] s_tabular = [new FontFeature("tnum", 1)];
    private static readonly CultureInfo s_en = global::AwA.Arc.ArcCulture.Get("en-US");

    private ModelCardNumberValue? _target;
    private string _placeholder = string.Empty;
    private double _fromValue;
    private double _displayValue;
    private double _elapsed;
    private bool _rolling;

    private TextEngine? _cachedEngine;
    private string? _cachedText;
    private FontWeight _cachedWeight;
    private float _cachedSize;
    private TextLayout? _cachedLayout;

    public float FontSize { get; set; } = ModelCardTokens.ValueFontSize;
    public float LineHeight { get; set; } = ModelCardTokens.ValueLineHeight;
    public FontWeight FontWeight { get; set; } = FontWeight.SemiBold;
    public bool AlignRight { get; set; }

    public ModelCardNumberValue? Value => _target;
    public bool IsAnimating => _rolling;

    /// <summary>The target text (or placeholder when null).</summary>
    public string Text => _target?.Text ?? _placeholder;

    /// <summary>The currently painted text (rolling intermediate value when animating).</summary>
    public string DisplayText
    {
        get
        {
            if (_target is not { } t)
            {
                return _placeholder;
            }
            double v = _rolling ? Math.Round(_displayValue, t.Decimals, MidpointRounding.AwayFromZero) : t.Value;
            return t.Prefix + v.ToString("N" + t.Decimals, s_en) + t.Suffix;
        }
    }

    public bool Show(ModelCardNumberValue? next, string placeholder, ArcMotionLevel level, bool isMounted, bool animate)
    {
        placeholder ??= string.Empty;
        if (next is not { } target)
        {
            bool changed = _target is not null || !string.Equals(_placeholder, placeholder, StringComparison.Ordinal);
            _placeholder = placeholder;
            _target = null;
            _rolling = false;
            return changed;
        }

        _placeholder = placeholder;
        bool wasShown = _target is not null;
        if (_target is { } prev && prev == target)
        {
            return false;
        }

        double currentShown = _rolling ? _displayValue : (_target?.Value ?? target.Value);
        bool sameAffix = _target is { } p
            && string.Equals(p.Prefix, target.Prefix, StringComparison.Ordinal)
            && string.Equals(p.Suffix, target.Suffix, StringComparison.Ordinal);

        _target = target;
        bool shouldRoll = animate && wasShown && sameAffix && isMounted && level == ArcMotionLevel.Full;
        if (shouldRoll && Math.Abs(currentShown - target.Value) > 1e-9)
        {
            _fromValue = currentShown;
            _displayValue = currentShown;
            _elapsed = 0.0;
            _rolling = true;
        }
        else
        {
            _fromValue = target.Value;
            _displayValue = target.Value;
            _elapsed = 0.0;
            _rolling = false;
        }
        return true;
    }

    public void Snap()
    {
        if (_target is { } t)
        {
            _displayValue = t.Value;
            _fromValue = t.Value;
        }
        _rolling = false;
        _elapsed = 0.0;
    }

    public bool Step(double dt, ArcMotionLevel level)
    {
        if (!_rolling || _target is not { } t)
        {
            return false;
        }
        if (level != ArcMotionLevel.Full)
        {
            Snap();
            return true;
        }
        _elapsed += Math.Max(0.0, dt);
        double progress = Math.Clamp(_elapsed / ModelCardTokens.NumberRollSec, 0.0, 1.0);
        double eased = ToolCallTokens.StandardEase(progress);
        _displayValue = _fromValue + (t.Value - _fromValue) * eased;
        if (progress >= 1.0)
        {
            Snap();
        }
        return true;
    }

    public Size Measure(TextEngine engine)
    {
        string text = DisplayText;
        if (string.IsNullOrEmpty(text))
        {
            return new Size(0f, LineHeight);
        }
        var layout = EnsureLayout(engine, text);
        return new Size(MathF.Ceiling(layout.Width), LineHeight);
    }

    public void Paint(DrawingContext dc, TextEngine engine, Size bounds, Color valueColor, Color placeholderColor, float opacityMultiplier = 1f)
    {
        if (bounds.Width <= 0.5f || bounds.Height <= 0.5f || opacityMultiplier <= 0.002f)
        {
            return;
        }
        string text = DisplayText;
        if (string.IsNullOrEmpty(text))
        {
            return;
        }
        var layout = EnsureLayout(engine, text);
        Color baseColor = _target is not null ? valueColor : placeholderColor;
        Color color = ArcSpecialAiParts.WithAlpha(baseColor, baseColor.A * opacityMultiplier);
        float x = AlignRight ? MathF.Max(0f, bounds.Width - layout.Width) : 0f;
        float y = MathF.Max(0f, (bounds.Height - layout.Height) * 0.5f);
        layout.Paint(dc, new Point(x, y), new Paint(color));
    }

    private TextLayout EnsureLayout(TextEngine engine, string text)
    {
        if (_cachedLayout is not null
            && ReferenceEquals(_cachedEngine, engine)
            && string.Equals(_cachedText, text, StringComparison.Ordinal)
            && _cachedWeight == FontWeight
            && MathF.Abs(_cachedSize - FontSize) < 0.01f)
        {
            return _cachedLayout;
        }
        _cachedEngine = engine;
        _cachedText = text;
        _cachedWeight = FontWeight;
        _cachedSize = FontSize;
        var style = new TextStyle
        {
            FontFamilies = ToolCallTokens.UiFonts,
            FontSize = FontSize,
            FontWeight = FontWeight,
            Color = Color.Black,
            LineHeight = new LineHeight(new PixelLineHeight(LineHeight)),
            Features = s_tabular,
        };
        var para = new ParagraphStyle
        {
            TextStyle = style,
            MaxLines = 1,
            WhiteSpace = WhiteSpace.NoWrap,
            Ellipsis = "…",
        };
        _cachedLayout = engine.CreateLayout(text, para, float.PositiveInfinity);
        return _cachedLayout;
    }
}

/// <summary>
/// Retained critically-damped spring bar engine for <see cref="ModelCard"/> (1:1 port of <c>TKCode.Arc.ModelCardBar</c>):
/// rounded track + left-edge fill sliding on a 0.24 s zero-bounce spring, with optional armed state and staggered reveal.
/// </summary>
internal sealed class ModelCardBarEngine
{
    private ToolCallSpringScalar _spring;
    private double _target;
    private double _delayRemaining;
    private bool _delayPending;
    private bool _isArmed = true;

    public float BarHeight { get; set; } = ModelCardTokens.BarHeight;

    public bool IsArmed => _isArmed;
    public double Target => _target;
    public double Shown => _isArmed ? 0.0 : _spring.Value;
    public bool IsAnimating => _delayPending || _spring.IsAnimating;

    public ModelCardBarEngine(bool armed = false)
    {
        _isArmed = armed;
        _spring.Jump(0.0);
    }

    public bool SetFraction(double fraction, ArcMotionLevel level, bool isMounted, bool animate)
    {
        double clamped = double.IsFinite(fraction) ? Math.Clamp(fraction, 0.0, 1.0) : 0.0;
        bool changed = Math.Abs(_target - clamped) > 1e-6;
        _target = clamped;
        if (_isArmed)
        {
            return changed;
        }
        bool shouldAnim = animate && isMounted && level == ArcMotionLevel.Full;
        _delayPending = false;
        _delayRemaining = 0.0;
        _spring.AnimateTo(_target, ModelCardTokens.BarSlideSpring, shouldAnim);
        return changed || _spring.IsAnimating;
    }

    public bool Reveal(double delaySec, ArcMotionLevel level, bool isMounted, bool animate)
    {
        if (!_isArmed)
        {
            return false;
        }
        _isArmed = false;
        bool shouldAnim = animate && isMounted && level == ArcMotionLevel.Full;
        if (!shouldAnim)
        {
            _delayPending = false;
            _delayRemaining = 0.0;
            _spring.Jump(_target);
            return true;
        }
        if (delaySec > 0.001)
        {
            _delayPending = true;
            _delayRemaining = delaySec;
            _spring.Jump(0.0);
            return true;
        }
        _delayPending = false;
        _spring.AnimateTo(_target, ModelCardTokens.BarSlideSpring, animate: true);
        return true;
    }

    public void Snap()
    {
        _isArmed = false;
        _delayPending = false;
        _delayRemaining = 0.0;
        _spring.Jump(_target);
    }

    public bool Step(double dt, ArcMotionLevel level)
    {
        if (level != ArcMotionLevel.Full)
        {
            if (IsAnimating)
            {
                Snap();
                return true;
            }
            return false;
        }
        if (_delayPending)
        {
            _delayRemaining -= Math.Max(0.0, dt);
            if (_delayRemaining <= 0.0)
            {
                _delayPending = false;
                _delayRemaining = 0.0;
                _spring.AnimateTo(_target, ModelCardTokens.BarSlideSpring, animate: true);
            }
            return true;
        }
        return _spring.Step(dt);
    }

    public void Paint(DrawingContext dc, Rect bounds, Color trackColor, Color fillColor, float opacityMultiplier = 1f)
    {
        if (bounds.Width <= 0.5f || bounds.Height <= 0.5f || opacityMultiplier <= 0.002f)
        {
            return;
        }
        float h = MathF.Min(BarHeight, bounds.Height);
        float y = bounds.Y + (bounds.Height - h) * 0.5f;
        float radius = h * 0.5f;
        dc.FillRoundRect(
            new RoundRect(new Rect(bounds.X, y, bounds.Width, h), radius),
            ArcSpecialAiParts.WithAlpha(trackColor, trackColor.A * opacityMultiplier));
        float fillW = bounds.Width * (float)Math.Clamp(Shown, 0.0, 1.0);
        if (fillW > 0.25f)
        {
            dc.FillRoundRect(
                new RoundRect(new Rect(bounds.X, y, fillW, h), radius),
                ArcSpecialAiParts.WithAlpha(fillColor, fillColor.A * opacityMultiplier));
        }
    }
}

/// <summary>
/// Retained 36×36 header mark square engine (1:1 port of <c>TKCode.Arc.ModelCardMark</c>):
/// draws the model's 20 px stroked Lucide glyph or 15 px semibold monogram on a 14% tint of <see cref="ModelCardModel.MarkColor"/>
/// (or <c>AccentSubtle</c>), crossfading when the model changes.
/// </summary>
internal sealed class ModelCardMarkEngine
{
    private ModelCardModel? _current;
    private ModelCardModel? _previous;
    private double _elapsed;
    private bool _swapping;

    public bool IsAnimating => _swapping;

    public bool Configure(ModelCardModel model, ArcMotionLevel level, bool isMounted, bool animate)
    {
        if (_current is not null
            && string.Equals(_current.Id, model.Id, StringComparison.Ordinal)
            && string.Equals(_current.Name, model.Name, StringComparison.Ordinal)
            && _current.MarkColor == model.MarkColor
            && ReferenceEquals(_current.Mark, model.Mark))
        {
            return false;
        }
        bool shouldSwap = _current is not null && animate && isMounted && level == ArcMotionLevel.Full;
        if (shouldSwap)
        {
            _previous = _current;
            _current = model;
            _elapsed = 0.0;
            _swapping = true;
        }
        else
        {
            _previous = null;
            _current = model;
            _elapsed = 0.0;
            _swapping = false;
        }
        return true;
    }

    public void Snap()
    {
        _previous = null;
        _swapping = false;
        _elapsed = 0.0;
    }

    public bool Step(double dt, ArcMotionLevel level)
    {
        if (!_swapping)
        {
            return false;
        }
        if (level != ArcMotionLevel.Full)
        {
            Snap();
            return true;
        }
        _elapsed += Math.Max(0.0, dt);
        if (_elapsed >= ModelCardTokens.TextFadeInSec)
        {
            Snap();
        }
        return true;
    }

    public void Paint(DrawingContext dc, TextEngine engine, Size bounds, ArcDesignTokens tokens, ToolCallIconCache icons)
    {
        if (bounds.Width <= 0.5f || bounds.Height <= 0.5f)
        {
            return;
        }
        if (_swapping && _previous is not null)
        {
            double outP = Math.Clamp(_elapsed / ModelCardTokens.TextFadeOutSec, 0.0, 1.0);
            float outA = (float)(1.0 - ToolCallTokens.StandardEase(outP));
            if (outA > 0.004f)
            {
                PaintMark(dc, engine, bounds, _previous, tokens, icons, outA);
            }
        }
        if (_current is not null)
        {
            float inA = _swapping
                ? (float)ToolCallTokens.StandardEase(Math.Clamp(_elapsed / ModelCardTokens.TextFadeInSec, 0.0, 1.0))
                : 1f;
            if (inA > 0.004f)
            {
                PaintMark(dc, engine, bounds, _current, tokens, icons, inA);
            }
        }
    }

    private static void PaintMark(
        DrawingContext dc,
        TextEngine engine,
        Size bounds,
        ModelCardModel model,
        ArcDesignTokens tokens,
        ToolCallIconCache icons,
        float alpha)
    {
        Color bg = model.MarkColor is { } tint
            ? ArcSpecialAiParts.WithAlpha(tint, ModelCardTokens.MarkTintAlpha * alpha)
            : ArcSpecialAiParts.WithAlpha(tokens.AccentSubtle, tokens.AccentSubtle.A * alpha);
        Color fg = model.MarkColor is { } c
            ? ArcSpecialAiParts.WithAlpha(c, c.A * alpha)
            : ArcSpecialAiParts.WithAlpha(tokens.Accent, tokens.Accent.A * alpha);

        dc.FillRoundRect(new RoundRect(new Rect(0f, 0f, bounds.Width, bounds.Height), ModelCardTokens.MarkCornerRadius), bg);
        if (model.Mark is { } glyph)
        {
            float sz = ModelCardTokens.MarkGlyphSize;
            float x = (bounds.Width - sz) * 0.5f;
            float y = (bounds.Height - sz) * 0.5f;
            icons.Draw(dc, glyph, new Rect(x, y, sz, sz), fg);
        }
        else
        {
            string trimmed = (model.Name ?? string.Empty).Trim();
            string letter = trimmed.Length > 0 ? char.ToUpperInvariant(trimmed[0]).ToString() : "?";
            var para = new ParagraphStyle
            {
                TextStyle = new TextStyle
                {
                    FontFamilies = ToolCallTokens.UiFonts,
                    FontSize = ModelCardTokens.MonogramFontSize,
                    FontWeight = FontWeight.SemiBold,
                    Color = Color.Black,
                    LineHeight = new LineHeight(new PixelLineHeight(ModelCardTokens.MarkSize)),
                },
                MaxLines = 1,
                WhiteSpace = WhiteSpace.NoWrap,
            };
            var layout = engine.CreateLayout(letter, para, float.PositiveInfinity);
            float x = (bounds.Width - layout.Width) * 0.5f;
            float y = (bounds.Height - layout.Height) * 0.5f;
            layout.Paint(dc, new Point(x, y), new Paint(fg));
        }
    }
}

/// <summary>
/// Retained wrapping row of all 7 modality chips (<c>Text</c>, <c>Image</c>, <c>PDF</c>, <c>Audio</c>, <c>Video</c>,
/// <c>Tools</c>, <c>Reasoning</c>) painted on a single <see cref="DrawingSurface"/> with zero DOM churn:
/// supported chips have solid outline + <c>SurfaceMuted</c> fill; unsupported chips have dashed <c>[3, 3]</c> outline.
/// </summary>
internal sealed class ModelCardChipsEngine
{
    private static readonly (ModelCardModalities Flag, SvgDocument Glyph)[] s_modalities =
    [
        (ModelCardModalities.Text, ArcIcons.Type),
        (ModelCardModalities.Image, ArcIcons.Image),
        (ModelCardModalities.Pdf, ArcIcons.FileText),
        (ModelCardModalities.Audio, ArcIcons.Volume2),
        (ModelCardModalities.Video, ArcIcons.FilePlay),
        (ModelCardModalities.Tools, ArcIcons.Wrench),
        (ModelCardModalities.Reasoning, ArcIcons.Brain),
    ];

    private static readonly float[] s_dashPattern = [ModelCardTokens.ChipDash, ModelCardTokens.ChipDash];

    private ModelCardModalities _modalities;
    private ModelCardLabels _labels = ModelCardLabels.Default;
    private readonly TextLayout?[] _layouts = new TextLayout?[7];
    private readonly float[] _chipWidths = new float[7];
    private TextEngine? _cachedEngine;
    private ModelCardLabels? _cachedLabels;

    public ModelCardModalities Modalities => _modalities;

    public bool Configure(ModelCardModalities modalities, ModelCardLabels labels)
    {
        labels ??= ModelCardLabels.Default;
        bool changed = _modalities != modalities || !ReferenceEquals(_labels, labels);
        _modalities = modalities;
        _labels = labels;
        return changed;
    }

    public Size Measure(TextEngine engine, float availableWidth)
    {
        EnsureLayouts(engine);
        float maxW = float.IsFinite(availableWidth) && availableWidth > 20f ? availableWidth : ModelCardTokens.CardMaxWidth;
        float x = 0f;
        float y = 0f;
        float usedW = 0f;
        for (int i = 0; i < s_modalities.Length; i++)
        {
            float w = _chipWidths[i];
            if (x > 0f && x + w > maxW)
            {
                x = 0f;
                y += ModelCardTokens.ChipHeight + ModelCardTokens.ChipGap;
            }
            usedW = MathF.Max(usedW, x + w);
            x += w + ModelCardTokens.ChipGap;
        }
        return new Size(MathF.Min(maxW, MathF.Ceiling(usedW)), y + ModelCardTokens.ChipHeight);
    }

    public void Paint(DrawingContext dc, TextEngine engine, Size bounds, ArcDesignTokens tokens, ToolCallIconCache icons)
    {
        if (bounds.Width <= 1f || bounds.Height <= 1f)
        {
            return;
        }
        EnsureLayouts(engine);
        float x = 0f;
        float y = 0f;
        float h = ModelCardTokens.ChipHeight;
        float r = h * 0.5f;

        for (int i = 0; i < s_modalities.Length; i++)
        {
            float w = _chipWidths[i];
            if (x > 0f && x + w > bounds.Width + 0.5f)
            {
                x = 0f;
                y += h + ModelCardTokens.ChipGap;
            }
            bool supported = (_modalities & s_modalities[i].Flag) != 0;
            var rect = new Rect(x + 0.5f, y + 0.5f, MathF.Max(1f, w - 1f), h - 1f);
            var rr = new RoundRect(rect, r);
            if (supported)
            {
                dc.FillRoundRect(rr, tokens.SurfaceMuted);
                dc.StrokeRoundRect(rr, tokens.Border, new Stroke(1f));
            }
            else
            {
                dc.StrokeRoundRect(rr, tokens.BorderStrong, new Stroke(1f, dashes: s_dashPattern));
            }

            Color glyphColor = supported ? tokens.Foreground : tokens.TextMuted;
            Color textColor = supported ? tokens.TextSecondary : tokens.TextMuted;
            float gx = x + ModelCardTokens.ChipPadX;
            float gy = y + (h - ModelCardTokens.ChipGlyphSize) * 0.5f;
            icons.Draw(dc, s_modalities[i].Glyph, new Rect(gx, gy, ModelCardTokens.ChipGlyphSize, ModelCardTokens.ChipGlyphSize), glyphColor);

            if (_layouts[i] is { } layout)
            {
                float tx = gx + ModelCardTokens.ChipGlyphSize + ModelCardTokens.ChipGlyphGap;
                float ty = y + (h - layout.Height) * 0.5f;
                layout.Paint(dc, new Point(tx, ty), new Paint(textColor));
            }
            x += w + ModelCardTokens.ChipGap;
        }
    }

    private void EnsureLayouts(TextEngine engine)
    {
        if (ReferenceEquals(_cachedEngine, engine) && ReferenceEquals(_cachedLabels, _labels) && _layouts[0] is not null)
        {
            return;
        }
        _cachedEngine = engine;
        _cachedLabels = _labels;
        var para = new ParagraphStyle
        {
            TextStyle = new TextStyle
            {
                FontFamilies = ToolCallTokens.UiFonts,
                FontSize = ModelCardTokens.ChipFontSize,
                FontWeight = FontWeight.Medium,
                Color = Color.Black,
                LineHeight = new LineHeight(new PixelLineHeight(ModelCardTokens.ChipHeight)),
            },
            MaxLines = 1,
            WhiteSpace = WhiteSpace.NoWrap,
        };
        for (int i = 0; i < s_modalities.Length; i++)
        {
            string label = LabelOf(s_modalities[i].Flag, _labels);
            var layout = engine.CreateLayout(label, para, float.PositiveInfinity);
            _layouts[i] = layout;
            _chipWidths[i] = MathF.Ceiling(
                ModelCardTokens.ChipPadX * 2f
                + ModelCardTokens.ChipGlyphSize
                + ModelCardTokens.ChipGlyphGap
                + layout.Width);
        }
    }

    internal static string LabelOf(ModelCardModalities flag, ModelCardLabels labels) => flag switch
    {
        ModelCardModalities.Text => labels.Text,
        ModelCardModalities.Image => labels.Image,
        ModelCardModalities.Pdf => labels.Pdf,
        ModelCardModalities.Audio => labels.Audio,
        ModelCardModalities.Video => labels.Video,
        ModelCardModalities.Tools => labels.Tools,
        _ => labels.Reasoning,
    };
}

/// <summary>
/// Retained 9-stop geometric monthly volume slider engine (<c>1M</c>..<c>1B</c>) for <see cref="ModelCard"/>.
/// Renders label, current formatted volume badge, track, stop ticks, accent fill, and spring-smoothed thumb
/// on a single <see cref="DrawingSurface"/> with zero DOM rebuilds.
/// </summary>
internal sealed class ModelCardSliderEngine
{
    private static readonly FontFeature[] s_tabular = [new FontFeature("tnum", 1)];

    private int _stopIndex = ModelCardFormat.SnapIndex(100_000_000);
    private string _label = ModelCardLabels.Default.MonthlyVolume;
    private ToolCallSpringScalar _thumbFrac;
    private float _lastWidth = 300f;

    public int StopIndex => _stopIndex;
    public long Tokens => ModelCardFormat.VolumeStops[_stopIndex];
    public bool IsAnimating => _thumbFrac.IsAnimating;

    public ModelCardSliderEngine()
    {
        _thumbFrac.Jump(StopFraction(_stopIndex));
    }

    public bool Configure(long monthlyTokens, string label, ArcMotionLevel level, bool isMounted, bool animate)
    {
        int nextIdx = ModelCardFormat.SnapIndex(monthlyTokens);
        bool changed = _stopIndex != nextIdx || !string.Equals(_label, label, StringComparison.Ordinal);
        _stopIndex = nextIdx;
        _label = label ?? string.Empty;
        double targetFrac = StopFraction(nextIdx);
        bool shouldAnim = animate && isMounted && level == ArcMotionLevel.Full;
        _thumbFrac.AnimateTo(targetFrac, ModelCardTokens.ThumbSpring, shouldAnim);
        return changed || _thumbFrac.IsAnimating;
    }

    public int HitTestStop(float localX, float width)
    {
        float w = width > 1f ? width : _lastWidth;
        float pad = ModelCardTokens.SliderThumbRadius;
        float trackW = MathF.Max(1f, w - pad * 2f);
        float t = Math.Clamp((localX - pad) / trackW, 0f, 1f);
        int maxIdx = ModelCardFormat.VolumeStops.Length - 1;
        return Math.Clamp((int)MathF.Round(t * maxIdx), 0, maxIdx);
    }

    public void Snap() => _thumbFrac.Jump(StopFraction(_stopIndex));

    public bool Step(double dt, ArcMotionLevel level)
    {
        if (level != ArcMotionLevel.Full)
        {
            if (_thumbFrac.IsAnimating)
            {
                Snap();
                return true;
            }
            return false;
        }
        return _thumbFrac.Step(dt);
    }

    public Size Measure(float availableWidth)
    {
        float w = float.IsFinite(availableWidth) && availableWidth > 1f ? availableWidth : 160f;
        return new Size(w, ModelCardTokens.SliderHeight);
    }

    public void Paint(DrawingContext dc, TextEngine engine, Size bounds, ArcDesignTokens tokens)
    {
        if (bounds.Width <= 4f || bounds.Height <= 4f)
        {
            return;
        }
        _lastWidth = bounds.Width;

        // Top row: label on left, formatted volume value on right
        var labelPara = new ParagraphStyle
        {
            TextStyle = new TextStyle
            {
                FontFamilies = ToolCallTokens.UiFonts,
                FontSize = ModelCardTokens.LabelFontSize,
                FontWeight = FontWeight.Normal,
                Color = Color.Black,
                LineHeight = new LineHeight(new PixelLineHeight(ModelCardTokens.LabelLineHeight)),
            },
            MaxLines = 1,
            WhiteSpace = WhiteSpace.NoWrap,
        };
        var labelLayout = engine.CreateLayout(_label, labelPara, bounds.Width);
        labelLayout.Paint(dc, new Point(0f, 0f), new Paint(tokens.TextMuted));

        string volText = ModelCardFormat.TokensText(Tokens);
        var valPara = new ParagraphStyle
        {
            TextStyle = new TextStyle
            {
                FontFamilies = ToolCallTokens.UiFonts,
                FontSize = ModelCardTokens.LabelFontSize,
                FontWeight = FontWeight.SemiBold,
                Color = Color.Black,
                LineHeight = new LineHeight(new PixelLineHeight(ModelCardTokens.LabelLineHeight)),
                Features = s_tabular,
            },
            MaxLines = 1,
            WhiteSpace = WhiteSpace.NoWrap,
        };
        var valLayout = engine.CreateLayout(volText, valPara, bounds.Width);
        valLayout.Paint(dc, new Point(MathF.Max(0f, bounds.Width - valLayout.Width), 0f), new Paint(tokens.Foreground));

        // Track & ticks
        float pad = ModelCardTokens.SliderThumbRadius;
        float trackW = MathF.Max(1f, bounds.Width - pad * 2f);
        float trackH = ModelCardTokens.SliderTrackHeight;
        float trackY = bounds.Height - ModelCardTokens.SliderThumbRadius - trackH * 0.5f - 2f;
        float radius = trackH * 0.5f;

        dc.FillRoundRect(new RoundRect(new Rect(pad, trackY, trackW, trackH), radius), tokens.SurfaceMuted);

        float frac = (float)Math.Clamp(_thumbFrac.Value, 0.0, 1.0);
        float fillW = trackW * frac;
        if (fillW > 0.5f)
        {
            dc.FillRoundRect(new RoundRect(new Rect(pad, trackY, fillW, trackH), radius), tokens.Accent);
        }

        // 9 geometric stop ticks
        int maxIdx = ModelCardFormat.VolumeStops.Length - 1;
        for (int i = 0; i <= maxIdx; i++)
        {
            float tx = pad + trackW * (i / (float)maxIdx);
            Color tickColor = i <= _stopIndex ? tokens.Accent : tokens.BorderStrong;
            dc.FillCircle(new Point(tx, trackY + trackH * 0.5f), 1.5f, tickColor);
        }

        // Thumb
        float thumbX = pad + fillW;
        float thumbY = trackY + trackH * 0.5f;
        float r = ModelCardTokens.SliderThumbRadius;
        dc.FillCircle(new Point(thumbX, thumbY), r, tokens.Surface);
        float strokeR = r - 1f;
        dc.StrokeRoundRect(new RoundRect(new Rect(thumbX - strokeR, thumbY - strokeR, strokeR * 2f, strokeR * 2f), strokeR), tokens.Accent, new Stroke(2f));
    }

    private static double StopFraction(int index)
        => index / (double)(ModelCardFormat.VolumeStops.Length - 1);
}

/// <summary>
/// Retained engine for one benchmark row of <see cref="ModelCard"/> (1:1 port of <c>TKCode.Arc.ModelCardBenchmarkRow</c>):
/// color dot, crossfading model name, critically-damped spring bar, rolling tabular score, and 160 ms hover/dim transitions.
/// </summary>
internal sealed class ModelCardBenchmarkRowEngine
{
    public ModelCardTextEngine Name { get; } = new()
    {
        FontSize = ModelCardTokens.HeadingFontSize,
        LineHeight = ModelCardTokens.HeadingLineHeight,
        Lines = 1,
    };

    public ModelCardBarEngine Bar { get; } = new(armed: true)
    {
        BarHeight = ModelCardTokens.BarHeight,
    };

    public ModelCardNumberEngine Score { get; } = new()
    {
        FontSize = ModelCardTokens.HeadingFontSize,
        LineHeight = ModelCardTokens.HeadingLineHeight,
        FontWeight = FontWeight.Medium,
        AlignRight = true,
    };

    private double _highlight;
    private double _highlightTarget;
    private double _opacity = 1.0;
    private double _opacityTarget = 1.0;

    public bool IsOwn { get; set; }
    public bool IsEmpty { get; set; }
    public bool IsStacked { get; set; }
    public string Readout { get; set; } = string.Empty;
    public bool IsHighlighted => _highlightTarget > 0.5;
    public bool IsDimmed => _opacityTarget < 0.99;

    public bool IsAnimating =>
        Name.IsAnimating
        || Bar.IsAnimating
        || Score.IsAnimating
        || Math.Abs(_highlight - _highlightTarget) > 0.002
        || Math.Abs(_opacity - _opacityTarget) > 0.002;

    public bool SetEmphasis(bool highlighted, bool dimmed, ArcMotionLevel level)
    {
        double nextH = highlighted ? 1.0 : 0.0;
        double nextO = dimmed ? ModelCardTokens.DimmedOpacity : 1.0;
        bool changed = Math.Abs(_highlightTarget - nextH) > 0.001 || Math.Abs(_opacityTarget - nextO) > 0.001;
        _highlightTarget = nextH;
        _opacityTarget = nextO;
        if (level != ArcMotionLevel.Full)
        {
            _highlight = nextH;
            _opacity = nextO;
        }
        return changed;
    }

    public void Snap()
    {
        Name.Snap();
        Bar.Snap();
        Score.Snap();
        _highlight = _highlightTarget;
        _opacity = _opacityTarget;
    }

    public bool Step(double dt, ArcMotionLevel level)
    {
        bool changed = Name.Step(dt, level);
        changed |= Bar.Step(dt, level);
        changed |= Score.Step(dt, level);

        if (level != ArcMotionLevel.Full)
        {
            if (Math.Abs(_highlight - _highlightTarget) > 0.002 || Math.Abs(_opacity - _opacityTarget) > 0.002)
            {
                _highlight = _highlightTarget;
                _opacity = _opacityTarget;
                changed = true;
            }
            return changed;
        }

        double step = Math.Max(0.0, dt) / ModelCardTokens.HoverFadeSec;
        if (Math.Abs(_highlight - _highlightTarget) > 0.002)
        {
            _highlight = _highlightTarget > _highlight
                ? Math.Min(_highlightTarget, _highlight + step)
                : Math.Max(_highlightTarget, _highlight - step);
            changed = true;
        }
        if (Math.Abs(_opacity - _opacityTarget) > 0.002)
        {
            _opacity = _opacityTarget > _opacity
                ? Math.Min(_opacityTarget, _opacity + step)
                : Math.Max(_opacityTarget, _opacity - step);
            changed = true;
        }
        return changed;
    }

    public float Height => IsStacked ? ModelCardTokens.StackedBenchmarkRowHeight : ModelCardTokens.BenchmarkRowHeight;

    public void Paint(DrawingContext dc, TextEngine engine, Size bounds, ArcDesignTokens tokens)
    {
        if (IsEmpty || bounds.Width <= 1f || bounds.Height <= 1f)
        {
            return;
        }
        float op = (float)_opacity;

        // Highlight tint (SurfaceMuted, 8px radius)
        if (_highlight > 0.002)
        {
            Color tint = ArcSpecialAiParts.WithAlpha(tokens.SurfaceMuted, tokens.SurfaceMuted.A * (float)_highlight);
            dc.FillRoundRect(new RoundRect(new Rect(0f, 0f, bounds.Width, bounds.Height), 8f), tint);
        }

        Color dotAndBar = IsOwn ? tokens.Accent : tokens.TextMuted;
        float padX = ModelCardTokens.RowPadX;
        float innerW = MathF.Max(1f, bounds.Width - padX * 2f);

        if (IsStacked)
        {
            float topH = ModelCardTokens.HeadingLineHeight;
            float topY = 6f;
            dc.FillCircle(
                new Point(padX + ModelCardTokens.DotSize * 0.5f, topY + topH * 0.5f),
                ModelCardTokens.DotSize * 0.5f,
                ArcSpecialAiParts.WithAlpha(dotAndBar, dotAndBar.A * op));

            float nameX = padX + ModelCardTokens.DotSize + 8f;
            float scoreW = ModelCardTokens.BenchmarkScoreWidth;
            float nameW = MathF.Max(20f, innerW - ModelCardTokens.DotSize - 8f - scoreW - 8f);

            dc.Save();
            dc.Translate(nameX, topY);
            Name.Paint(dc, engine, new Size(nameW, topH), tokens.Foreground, op);
            dc.Restore();

            dc.Save();
            dc.Translate(bounds.Width - padX - scoreW, topY);
            Score.Paint(dc, engine, new Size(scoreW, topH), tokens.Foreground, tokens.TextMuted, op);
            dc.Restore();

            float barY = topY + topH + 6f;
            Bar.Paint(dc, new Rect(padX, barY, innerW, ModelCardTokens.BarHeight), tokens.SurfaceMuted, dotAndBar, op);
        }
        else
        {
            float cy = bounds.Height * 0.5f;
            dc.FillCircle(
                new Point(padX + ModelCardTokens.DotSize * 0.5f, cy),
                ModelCardTokens.DotSize * 0.5f,
                ArcSpecialAiParts.WithAlpha(dotAndBar, dotAndBar.A * op));

            float nameX = padX + ModelCardTokens.DotSize + 8f;
            float nameW = MathF.Min(ModelCardTokens.BenchmarkNameWidth, innerW * 0.36f);
            float scoreW = ModelCardTokens.BenchmarkScoreWidth;
            float barX = nameX + nameW + 12f;
            float barW = MathF.Max(20f, bounds.Width - padX - scoreW - 12f - barX);

            dc.Save();
            dc.Translate(nameX, (bounds.Height - ModelCardTokens.HeadingLineHeight) * 0.5f);
            Name.Paint(dc, engine, new Size(nameW, ModelCardTokens.HeadingLineHeight), tokens.Foreground, op);
            dc.Restore();

            Bar.Paint(dc, new Rect(barX, 0f, barW, bounds.Height), tokens.SurfaceMuted, dotAndBar, op);

            dc.Save();
            dc.Translate(bounds.Width - padX - scoreW, (bounds.Height - ModelCardTokens.HeadingLineHeight) * 0.5f);
            Score.Paint(dc, engine, new Size(scoreW, ModelCardTokens.HeadingLineHeight), tokens.Foreground, tokens.TextMuted, op);
            dc.Restore();
        }
    }
}

/// <summary>
/// Retained side-by-side compare table engine for <see cref="ModelCard"/> (1:1 port of <c>ModelCard.Compare.cs</c>
/// and <c>ModelCardCompareRow</c>/<c>ModelCardCompareCell</c>):
/// renders header, metric rows, rolling tabular numbers / crossfading cutoffs, 36×4 px mini spring bars on benchmark
/// rows, green checkmarks + formatted margins on winning values, tally line, and optional footnote — all on one
/// retained <see cref="DrawingSurface"/> with zero per-frame DOM rebuilds.
/// </summary>
internal sealed class ModelCardCompareTableEngine
{
    internal sealed class CompareCellState
    {
        public ModelCardNumberEngine Number { get; } = new()
        {
            FontSize = ModelCardTokens.HeadingFontSize,
            LineHeight = ModelCardTokens.HeadingLineHeight,
            FontWeight = FontWeight.Normal,
        };

        public ModelCardTextEngine Text { get; } = new()
        {
            FontSize = ModelCardTokens.HeadingFontSize,
            LineHeight = ModelCardTokens.HeadingLineHeight,
            Lines = 1,
        };

        public ModelCardBarEngine Bar { get; } = new(armed: false)
        {
            BarHeight = ModelCardTokens.MiniBarHeight,
        };

        public bool UseText { get; set; }
        public bool IsBetter { get; set; }
        public string Margin { get; set; } = string.Empty;
    }

    internal sealed class CompareRowState
    {
        public string Key { get; set; } = string.Empty;
        public string Label { get; set; } = string.Empty;
        public ModelCardCompareKind Kind { get; set; }
        public bool HasBars { get; set; }
        public CompareCellState Primary { get; } = new();
        public CompareCellState Rival { get; } = new();
    }

    private readonly List<CompareRowState> _rows = new(12);
    private readonly ModelCardTextEngine _headModel = new()
    {
        FontSize = ModelCardTokens.LabelFontSize,
        LineHeight = ModelCardTokens.LabelLineHeight,
        FontWeight = FontWeight.Medium,
        Lines = 1,
    };
    private readonly ModelCardTextEngine _headRival = new()
    {
        FontSize = ModelCardTokens.LabelFontSize,
        LineHeight = ModelCardTokens.LabelLineHeight,
        FontWeight = FontWeight.Medium,
        Lines = 1,
    };
    private readonly ModelCardTextEngine _tally = new()
    {
        FontSize = ModelCardTokens.HeadingFontSize,
        LineHeight = ModelCardTokens.HeadingLineHeight,
        FontWeight = FontWeight.Medium,
        Lines = 1,
    };
    private string _footnote = string.Empty;
    private string _rowsKey = string.Empty;

    public IReadOnlyList<CompareRowState> Rows => _rows;
    public string TallyText => _tally.Text;
    public string FootnoteText => _footnote;

    public bool IsAnimating
    {
        get
        {
            if (_headModel.IsAnimating || _headRival.IsAnimating || _tally.IsAnimating)
            {
                return true;
            }
            for (int i = 0; i < _rows.Count; i++)
            {
                var r = _rows[i];
                if (r.Primary.Number.IsAnimating || r.Primary.Text.IsAnimating || r.Primary.Bar.IsAnimating
                    || r.Rival.Number.IsAnimating || r.Rival.Text.IsAnimating || r.Rival.Bar.IsAnimating)
                {
                    return true;
                }
            }
            return false;
        }
    }

    public bool Refresh(
        ModelCardModel model,
        ModelCardModel? rival,
        IReadOnlyList<ModelCardBenchmark> benchmarks,
        bool poolHasCached,
        long monthlyTokens,
        double inputShare,
        string currency,
        bool isSample,
        string? note,
        ModelCardLabels labels,
        ArcMotionLevel level,
        bool isMounted,
        bool animate)
    {
        if (rival is null)
        {
            bool had = _rows.Count > 0;
            _rows.Clear();
            _rowsKey = string.Empty;
            _footnote = string.Empty;
            return had;
        }

        bool changed = _headModel.Show(model.Name, level, isMounted, animate);
        changed |= _headRival.Show(rival.Name, level, isMounted, animate);

        // Build row spec key
        int expectedCount = 6 + (poolHasCached ? 1 : 0) + benchmarks.Count;
        string key = poolHasCached ? "C|" : "N|";
        for (int i = 0; i < benchmarks.Count; i++)
        {
            key += benchmarks[i].Id + "|";
        }
        bool rebuiltRows = !string.Equals(key, _rowsKey, StringComparison.Ordinal) || _rows.Count != expectedCount;
        if (rebuiltRows)
        {
            _rowsKey = key;
            _rows.Clear();
            AddSpecRow("context", ModelCardCompareKind.Count, hasBars: false, useText: false);
            AddSpecRow("output", ModelCardCompareKind.Count, hasBars: false, useText: false);
            AddSpecRow("cutoff", ModelCardCompareKind.Month, hasBars: false, useText: true);
            AddSpecRow("input", ModelCardCompareKind.Price, hasBars: false, useText: false);
            AddSpecRow("outputPrice", ModelCardCompareKind.Price, hasBars: false, useText: false);
            if (poolHasCached)
            {
                AddSpecRow("cached", ModelCardCompareKind.Price, hasBars: false, useText: false);
            }
            AddSpecRow("cost", ModelCardCompareKind.Price, hasBars: false, useText: false);
            for (int i = 0; i < benchmarks.Count; i++)
            {
                AddSpecRow("b:" + benchmarks[i].Id, ModelCardCompareKind.Score, hasBars: true, useText: false);
            }
            animate = false;
            changed = true;
        }

        int primaryWins = 0;
        int rivalWins = 0;
        int benchOffset = 6 + (poolHasCached ? 1 : 0);

        for (int i = 0; i < _rows.Count; i++)
        {
            var row = _rows[i];
            ModelCardBenchmark? bench = i >= benchOffset ? benchmarks[i - benchOffset] : null;
            string label = row.Key switch
            {
                "context" => labels.ContextWindow,
                "output" => labels.MaxOutput,
                "cutoff" => labels.KnowledgeCutoff,
                "input" => labels.InputPrice,
                "outputPrice" => labels.OutputPrice,
                "cached" => labels.CachedPrice,
                "cost" => labels.CostAt(ModelCardFormat.TokensText(monthlyTokens)),
                _ => bench?.Name ?? string.Empty,
            };
            if (!string.Equals(row.Label, label, StringComparison.Ordinal))
            {
                row.Label = label;
                changed = true;
            }

            double? raw0 = RawOf(row.Key, bench, model, monthlyTokens, inputShare);
            double? raw1 = RawOf(row.Key, bench, rival, monthlyTokens, inputShare);
            var verdict = ModelCardFormat.Compare(raw0, raw1, row.Kind);
            if (verdict.Winner == 1) primaryWins++;
            else if (verdict.Winner == 2) rivalWins++;

            changed |= UpdateCell(row.Primary, row.Key, bench, model, raw0, verdict.Winner == 1, verdict.Winner == 1 ? verdict.Margin : string.Empty, currency, labels, level, isMounted, animate);
            changed |= UpdateCell(row.Rival, row.Key, bench, rival, raw1, verdict.Winner == 2, verdict.Winner == 2 ? verdict.Margin : string.Empty, currency, labels, level, isMounted, animate);
        }

        int totalRows = _rows.Count;
        string tallyText = primaryWins > rivalWins
            ? labels.Tally(model.Name, primaryWins, totalRows)
            : rivalWins > primaryWins
                ? labels.Tally(rival.Name, rivalWins, totalRows)
                : labels.Tied(primaryWins, totalRows);
        changed |= _tally.Show(tallyText, level, isMounted, animate);

        string nextFoot = note ?? (isSample ? labels.SampleFootnote : string.Empty);
        if (!string.Equals(_footnote, nextFoot, StringComparison.Ordinal))
        {
            _footnote = nextFoot;
            changed = true;
        }
        return changed;
    }

    public void Snap()
    {
        _headModel.Snap();
        _headRival.Snap();
        _tally.Snap();
        for (int i = 0; i < _rows.Count; i++)
        {
            var r = _rows[i];
            r.Primary.Number.Snap();
            r.Primary.Text.Snap();
            r.Primary.Bar.Snap();
            r.Rival.Number.Snap();
            r.Rival.Text.Snap();
            r.Rival.Bar.Snap();
        }
    }

    public bool Step(double dt, ArcMotionLevel level)
    {
        bool changed = _headModel.Step(dt, level);
        changed |= _headRival.Step(dt, level);
        changed |= _tally.Step(dt, level);
        for (int i = 0; i < _rows.Count; i++)
        {
            var r = _rows[i];
            changed |= r.Primary.Number.Step(dt, level);
            changed |= r.Primary.Text.Step(dt, level);
            changed |= r.Primary.Bar.Step(dt, level);
            changed |= r.Rival.Number.Step(dt, level);
            changed |= r.Rival.Text.Step(dt, level);
            changed |= r.Rival.Bar.Step(dt, level);
        }
        return changed;
    }

    public Size Measure(float availableWidth)
    {
        float w = float.IsFinite(availableWidth) && availableWidth > 1f ? availableWidth : ModelCardTokens.CardMaxWidth - 40f;
        bool wide = w >= ModelCardTokens.CompareWideWidth - 40f;
        float rowH = wide ? ModelCardTokens.CompareRowHeight : ModelCardTokens.StackedCompareRowHeight;
        float h = ModelCardTokens.CompareHeaderHeight
            + 6f
            + _rows.Count * rowH
            + 12f
            + ModelCardTokens.HeadingLineHeight
            + 2f
            + ModelCardTokens.LabelLineHeight;
        return new Size(w, h);
    }

    public void Paint(DrawingContext dc, TextEngine engine, Size bounds, ArcDesignTokens tokens, ToolCallIconCache icons)
    {
        if (_rows.Count == 0 || bounds.Width <= 4f || bounds.Height <= 4f)
        {
            return;
        }
        bool wide = bounds.Width >= ModelCardTokens.CompareWideWidth - 40f;
        float labelColW = wide ? ModelCardTokens.CompareLabelWidth : 0f;
        float colW = (bounds.Width - labelColW) * 0.5f;
        float col0X = labelColW;
        float col1X = labelColW + colW;

        // Column headers
        dc.Save();
        dc.Translate(col0X, 4f);
        _headModel.Paint(dc, engine, new Size(colW - 6f, ModelCardTokens.LabelLineHeight), tokens.TextSecondary);
        dc.Restore();

        dc.Save();
        dc.Translate(col1X, 4f);
        _headRival.Paint(dc, engine, new Size(colW - 6f, ModelCardTokens.LabelLineHeight), tokens.TextSecondary);
        dc.Restore();

        float y = ModelCardTokens.CompareHeaderHeight + 6f;
        float rowH = wide ? ModelCardTokens.CompareRowHeight : ModelCardTokens.StackedCompareRowHeight;

        var labelPara = new ParagraphStyle
        {
            TextStyle = new TextStyle
            {
                FontFamilies = ToolCallTokens.UiFonts,
                FontSize = ModelCardTokens.LabelFontSize,
                FontWeight = FontWeight.Normal,
                Color = Color.Black,
                LineHeight = new LineHeight(new PixelLineHeight(ModelCardTokens.LabelLineHeight)),
            },
            MaxLines = 1,
            WhiteSpace = WhiteSpace.NoWrap,
            Ellipsis = "…",
        };

        for (int i = 0; i < _rows.Count; i++)
        {
            var row = _rows[i];
            dc.FillRect(new Rect(0f, y, bounds.Width, 1f), tokens.BorderSubtle);

            float maxLabelW = wide ? MathF.Max(20f, labelColW - 8f) : bounds.Width;
            var labelLayout = engine.CreateLayout(row.Label, labelPara, maxLabelW);

            if (wide)
            {
                float ly = y + (rowH - labelLayout.Height) * 0.5f;
                labelLayout.Paint(dc, new Point(0f, ly), new Paint(tokens.TextSecondary));
                PaintCell(dc, engine, row.Primary, row.HasBars, wide, new Rect(col0X, y, colW - 6f, rowH), tokens, icons, labelPara);
                PaintCell(dc, engine, row.Rival, row.HasBars, wide, new Rect(col1X, y, colW - 6f, rowH), tokens, icons, labelPara);
            }
            else
            {
                labelLayout.Paint(dc, new Point(0f, y + 6f), new Paint(tokens.TextSecondary));
                float valY = y + 24f;
                float valH = rowH - 24f;
                PaintCell(dc, engine, row.Primary, row.HasBars, wide, new Rect(0f, valY, colW - 6f, valH), tokens, icons, labelPara);
                PaintCell(dc, engine, row.Rival, row.HasBars, wide, new Rect(colW, valY, colW - 6f, valH), tokens, icons, labelPara);
            }
            y += rowH;
        }

        // Tally & footnote
        y += 12f;
        dc.Save();
        dc.Translate(0f, y);
        _tally.Paint(dc, engine, new Size(bounds.Width, ModelCardTokens.HeadingLineHeight), tokens.Foreground);
        dc.Restore();

        if (!string.IsNullOrEmpty(_footnote))
        {
            y += ModelCardTokens.HeadingLineHeight + 2f;
            var footLayout = engine.CreateLayout(_footnote, labelPara, bounds.Width);
            footLayout.Paint(dc, new Point(0f, y), new Paint(tokens.TextMuted));
        }
    }

    private static void PaintCell(
        DrawingContext dc,
        TextEngine engine,
        CompareCellState cell,
        bool hasBars,
        bool wide,
        Rect rect,
        ArcDesignTokens tokens,
        ToolCallIconCache icons,
        ParagraphStyle marginPara)
    {
        float x = rect.X;
        float cy = rect.Y + rect.Height * 0.5f;

        if (hasBars && wide)
        {
            cell.Bar.Paint(
                dc,
                new Rect(x, rect.Y, ModelCardTokens.MiniBarWidth, rect.Height),
                tokens.SurfaceMuted,
                cell.IsBetter ? tokens.Accent : tokens.TextMuted);
            x += ModelCardTokens.MiniBarWidth + 6f;
        }

        float valW;
        if (cell.UseText)
        {
            cell.Text.FontWeight = cell.IsBetter ? FontWeight.SemiBold : FontWeight.Normal;
            var sz = cell.Text.Measure(engine, MathF.Max(20f, rect.Right - x));
            valW = sz.Width;
            dc.Save();
            dc.Translate(x, cy - ModelCardTokens.HeadingLineHeight * 0.5f);
            cell.Text.Paint(dc, engine, new Size(valW, ModelCardTokens.HeadingLineHeight), tokens.Foreground);
            dc.Restore();
        }
        else
        {
            cell.Number.FontWeight = cell.IsBetter ? FontWeight.SemiBold : FontWeight.Normal;
            var sz = cell.Number.Measure(engine);
            valW = MathF.Min(sz.Width, MathF.Max(20f, rect.Right - x));
            dc.Save();
            dc.Translate(x, cy - ModelCardTokens.HeadingLineHeight * 0.5f);
            cell.Number.Paint(dc, engine, new Size(valW, ModelCardTokens.HeadingLineHeight), tokens.Foreground, tokens.TextMuted);
            dc.Restore();
        }
        x += valW + 5f;

        if (cell.IsBetter && x + 14f <= rect.Right + 2f)
        {
            icons.Draw(dc, ArcIcons.Check, new Rect(x, cy - 7f, 14f, 14f), tokens.Success);
            x += 18f;
            if (wide && !string.IsNullOrEmpty(cell.Margin) && x + 16f < rect.Right)
            {
                var mLayout = engine.CreateLayout(cell.Margin, marginPara, MathF.Max(10f, rect.Right - x));
                mLayout.Paint(dc, new Point(x, cy - mLayout.Height * 0.5f), new Paint(tokens.TextMuted));
            }
        }
    }

    private void AddSpecRow(string key, ModelCardCompareKind kind, bool hasBars, bool useText)
    {
        var row = new CompareRowState { Key = key, Kind = kind, HasBars = hasBars };
        row.Primary.UseText = useText;
        row.Rival.UseText = useText;
        _rows.Add(row);
    }

    private static double? RawOf(string key, ModelCardBenchmark? bench, ModelCardModel model, long monthlyTokens, double inputShare)
        => key switch
        {
            "context" => model.ContextWindow,
            "output" => model.MaxOutput,
            "cutoff" => ModelCardFormat.MonthNumber(model.KnowledgeCutoff),
            "input" => model.Pricing?.Input,
            "outputPrice" => model.Pricing?.Output,
            "cached" => model.Pricing?.CachedInput,
            "cost" => ModelCardFormat.MonthlyCost(model, monthlyTokens, inputShare),
            _ => bench is not null ? model.ScoreOf(bench.Id) : null,
        };

    private static ModelCardNumberValue? NumberOf(string key, ModelCardBenchmark? bench, double? raw, string currency)
    {
        if (raw is not { } v)
        {
            return null;
        }
        return key switch
        {
            "context" or "output" => ModelCardFormat.Tokens((long)v),
            "input" or "outputPrice" or "cached" => ModelCardFormat.Price(v, currency),
            "cost" => ModelCardFormat.Cost(v, currency),
            _ => bench is not null ? ModelCardFormat.Score(v, bench) : null,
        };
    }

    private static bool UpdateCell(
        CompareCellState cell,
        string key,
        ModelCardBenchmark? bench,
        ModelCardModel model,
        double? raw,
        bool isBetter,
        string margin,
        string currency,
        ModelCardLabels labels,
        ArcMotionLevel level,
        bool isMounted,
        bool animate)
    {
        bool changed = cell.IsBetter != isBetter || !string.Equals(cell.Margin, margin, StringComparison.Ordinal);
        cell.IsBetter = isBetter;
        cell.Margin = margin;
        if (cell.UseText)
        {
            string month = ModelCardFormat.Month(model.KnowledgeCutoff, labels.NotListed);
            changed |= cell.Text.Show(month, level, isMounted, animate);
        }
        else
        {
            changed |= cell.Number.Show(NumberOf(key, bench, raw, currency), labels.NotListed, level, isMounted, animate);
        }
        if (bench is not null)
        {
            double frac = raw is { } v && bench.Max > 0.0 ? v / bench.Max : 0.0;
            changed |= cell.Bar.SetFraction(frac, level, isMounted, animate);
        }
        return changed;
    }
}

/// <summary>
/// Retained loading skeleton engine (1:1 port of <c>ModelCard.BuildLoading</c> + <c>UpdatePulse</c>):
/// pulses smoothly between <c>0.5</c> and <c>1.0</c> over 1.6 s in Full motion; held still in Reduced/Off.
/// </summary>
internal sealed class ModelCardSkeletonEngine
{
    private double _pulseTime;
    private float _opacity = 1f;

    public float CurrentOpacity => _opacity;

    public void Reset()
    {
        _pulseTime = 0.0;
        _opacity = 1f;
    }

    public bool Step(double dt, bool isLoading, ArcMotionLevel level)
    {
        if (!isLoading || level != ArcMotionLevel.Full)
        {
            bool changed = MathF.Abs(_opacity - 1f) > 0.002f;
            Reset();
            return changed;
        }
        _pulseTime += Math.Max(0.0, dt);
        double wave = 0.5 + 0.5 * Math.Cos(_pulseTime / ModelCardTokens.PulsePeriodSec * Math.PI * 2.0);
        _opacity = (float)(ModelCardTokens.SkeletonPulseOpacity + (1.0 - ModelCardTokens.SkeletonPulseOpacity) * wave);
        return true;
    }

    public void Paint(DrawingContext dc, Size bounds, ArcDesignTokens tokens)
    {
        if (bounds.Width <= 4f || bounds.Height <= 4f)
        {
            return;
        }
        Color fill = ArcSpecialAiParts.WithAlpha(tokens.SurfaceMuted, tokens.SurfaceMuted.A * _opacity);
        float w = bounds.Width;
        float y = 0f;

        // Summary 2 lines
        dc.FillRoundRect(new RoundRect(new Rect(0f, y, w * 0.92f, 12f), 6f), fill);
        y += 20f;
        dc.FillRoundRect(new RoundRect(new Rect(0f, y, w * 0.64f, 12f), 6f), fill);
        y += 30f;

        // Chips bar
        dc.FillRoundRect(new RoundRect(new Rect(0f, y, w * 0.86f, 26f), 6f), fill);
        y += 44f;

        // 3 spec tiles
        float tileW = (w - ModelCardTokens.CellGap * 2f) / 3f;
        for (int i = 0; i < 3; i++)
        {
            dc.FillRoundRect(new RoundRect(new Rect(i * (tileW + ModelCardTokens.CellGap), y, tileW, 84f), 6f), fill);
        }
        y += 102f;

        // Price heading + 3 tiles
        dc.FillRoundRect(new RoundRect(new Rect(0f, y, w * 0.30f, 12f), 6f), fill);
        y += 22f;
        for (int i = 0; i < 3; i++)
        {
            dc.FillRoundRect(new RoundRect(new Rect(i * (tileW + ModelCardTokens.CellGap), y, tileW, 64f), 6f), fill);
        }
        y += 82f;

        // Estimator block
        dc.FillRoundRect(new RoundRect(new Rect(0f, y, w, 48f), 6f), fill);
        y += 66f;

        // 3 benchmark bars
        for (int i = 0; i < ModelCardTokens.BenchmarkRows; i++)
        {
            dc.FillRoundRect(new RoundRect(new Rect(0f, y, w * (1f - i * 0.12f), 10f), 5f), fill);
            y += 24f;
        }
    }
}
