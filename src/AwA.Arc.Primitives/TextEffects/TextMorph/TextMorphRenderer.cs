using System;
using System.Collections.Generic;
using System.Numerics;
using AwAUI;
using AwAUI.Css;
using AwAUI.Css.Values;
using AwAUI.Graphics;
using AwAUI.Graphics.Text;
using AwAUI.Text;

namespace AwA.Arc;

/// <summary>
/// Retained glyph/word <see cref="TextLayout"/> cache and kinetic painter for <see cref="TextMorph"/>.
/// Shapes each unique character/word token once per font signature, maps spaces to <c>\u00A0</c> for accurate
/// advance width, computes single-line or wrapped target coordinates, and renders entering/leaving blur,
/// scale, vertical rise/lift, and spring-gliding X/Y coordinates with zero per-frame shaping or filter allocation.
/// </summary>
internal sealed class TextMorphRenderer
{
    private static readonly string[] s_defaultFonts =
        ["Geist", "Inter", "SF Pro Display", "Segoe UI", "system-ui", "sans-serif"];
    private static readonly FontFeature[] s_tabularFeatures = [new FontFeature("tnum", 1)];

    private readonly Dictionary<string, TextLayout> _tokenLayouts = new(64, StringComparer.Ordinal);
    private (float X, float Y, float W, float H)[] _rectScratch = Array.Empty<(float, float, float, float)>();

    private TextEngine? _lastTextEngine;
    private object? _lastFontGroup;
    private float _lastFontSize = float.NaN;
    private int _lastFontWeight = -1;
    private float _lastLetterSpacing = float.NaN;
    private bool _lastTabular;
    private float _lastLeading = float.NaN;
    private float _lastMaxWidth = float.NaN;
    private bool _lastWrap;

    private ParagraphStyle? _paraStyle;
    private float _fontSize = 16f;
    private float _lineHeight = 20f;
    private float _baseline = 16f;
    private bool _fontReady;

    internal float LineHeight => _lineHeight;
    internal float Baseline => _baseline;

    internal Size Measure(
        TextEngine textEngine,
        ComputedStyle? style,
        ArcDesignTokens tokens,
        TextMorphEngine engine,
        bool wrap,
        double leading,
        float availableWidth)
    {
        bool fontChanged = EnsureFont(textEngine, style, tokens, leading);
        float maxW = wrap && float.IsFinite(availableWidth) && availableWidth > 1f
            ? MathF.Round(availableWidth, 1)
            : float.PositiveInfinity;

        bool wrapChanged = _lastWrap != wrap || !_lastMaxWidth.Equals(maxW);
        _lastWrap = wrap;
        _lastMaxWidth = maxW;

        if (fontChanged || wrapChanged || engine.NeedsRelayout)
        {
            ComputeAndApplyLayout(textEngine, engine, wrap, maxW, forceJump: fontChanged && !engine.NeedsRelayout);
        }

        float w = MathF.Max(1f, MathF.Ceiling((float)engine.CurrentWidth));
        float h = MathF.Max(1f, MathF.Ceiling((float)Math.Max(engine.CurrentHeight, _lineHeight)));
        return new Size(w, h);
    }

    internal void Paint(
        DrawingContext dc,
        Rect contentBox,
        TextEngine textEngine,
        ComputedStyle? style,
        ArcDesignTokens tokens,
        TextMorphEngine engine,
        bool wrap,
        double leading,
        double blurRadius,
        double enterRiseEm,
        double exitLiftEm)
    {
        if (contentBox.Width <= 0.5f || contentBox.Height <= 0.5f)
        {
            return;
        }

        bool fontChanged = EnsureFont(textEngine, style, tokens, leading);
        if (fontChanged || engine.NeedsRelayout)
        {
            float maxW = wrap && float.IsFinite(contentBox.Width) && contentBox.Width > 1f
                ? contentBox.Width
                : float.PositiveInfinity;
            ComputeAndApplyLayout(textEngine, engine, wrap, maxW, forceJump: fontChanged && !engine.NeedsRelayout);
        }

        Color fg = ResolveForeground(style, tokens);
        float em = _fontSize;
        float originX = contentBox.X;
        float originY = contentBox.Y;
        var glyphs = engine.Glyphs;

        for (int i = 0; i < glyphs.Count; i++)
        {
            var glyph = glyphs[i];
            if (glyph.Text == "\n")
            {
                continue;
            }

            double opacity = 1.0;
            double scale = 1.0;
            double dy = 0.0;
            double blur = 0.0;

            if (glyph.Leaving)
            {
                double q = glyph.Exit.Value;
                opacity = 1.0 - q;
                scale = 1.0 - TextMorphEngine.ExitScaleDelta * q;
                dy = -exitLiftEm * em * q;
                blur = blurRadius * q;
            }
            else if (glyph.HasEnter)
            {
                double p = glyph.Enter.Value;
                opacity = p;
                scale = TextMorphEngine.EnterScaleFrom + (1.0 - TextMorphEngine.EnterScaleFrom) * p;
                dy = enterRiseEm * em * (1.0 - p);
                blur = blurRadius * (1.0 - p);
            }

            if (opacity <= 0.001)
            {
                continue;
            }

            var layout = GetTokenLayout(textEngine, glyph.Text);
            float x = originX + (float)glyph.X.Current;
            float y = originY + (float)glyph.Y.Current;

            bool needsScaleOrShift = Math.Abs(scale - 1.0) > 0.001 || Math.Abs(dy) > 0.01;
            var filter = InViewTitleRenderer.GetBlurFilter(blur);

            // Zero-layer, zero-transform fast path for settled/gliding glyphs without blur/scale
            if (!needsScaleOrShift && filter is null)
            {
                Color c = opacity >= 0.999 ? fg : WithAlphaScale(fg, opacity);
                layout.Paint(dc, new Point(x, y), new Paint(c));
                continue;
            }

            float pivotX = x + glyph.Width * 0.5f;
            float pivotY = y + _lineHeight * 0.6f;

            dc.Save();
            if (needsScaleOrShift)
            {
                var matrix = Matrix3x2.CreateScale((float)scale, (float)scale, new Vector2(pivotX, pivotY))
                           * Matrix3x2.CreateTranslation(0f, (float)dy);
                dc.Transform(in matrix);
            }

            if (filter is not null)
            {
                var bounds = new Rect(x - 2f, y - 2f, glyph.Width + 4f, _lineHeight + 4f);
                dc.PushLayer(new LayerOptions((float)Math.Clamp(opacity, 0.0, 1.0), BlendMode.SrcOver, bounds, filter));
                layout.Paint(dc, new Point(x, y), new Paint(fg));
                dc.PopLayer();
            }
            else
            {
                Color c = opacity >= 0.999 ? fg : WithAlphaScale(fg, opacity);
                layout.Paint(dc, new Point(x, y), new Paint(c));
            }

            dc.Restore();
        }
    }

    private void ComputeAndApplyLayout(
        TextEngine textEngine,
        TextMorphEngine engine,
        bool wrap,
        float maxWidth,
        bool forceJump)
    {
        var glyphs = engine.Glyphs;
        int activeCount = 0;
        for (int i = 0; i < glyphs.Count; i++)
        {
            if (!glyphs[i].Leaving) activeCount++;
        }

        if (_rectScratch.Length < activeCount)
        {
            _rectScratch = new (float, float, float, float)[Math.Max(activeCount, 16)];
        }

        float x = 0f;
        float y = 0f;
        float widest = 0f;
        int outIdx = 0;
        bool hasFiniteWrap = wrap && float.IsFinite(maxWidth) && maxWidth > 1f;

        for (int i = 0; i < glyphs.Count; i++)
        {
            var glyph = glyphs[i];
            if (glyph.Leaving) continue;

            if (glyph.Text == "\n")
            {
                _rectScratch[outIdx++] = (x, y, 0f, _lineHeight);
                if (x > widest) widest = x;
                x = 0f;
                y += _lineHeight;
                continue;
            }

            var layout = GetTokenLayout(textEngine, glyph.Text);
            float w = layout.Width;

            bool isWhitespace = IsAllWhitespace(glyph.Text);
            if (hasFiniteWrap && !isWhitespace && x > 0.5f && x + w > maxWidth + 0.5f)
            {
                if (x > widest) widest = x;
                x = 0f;
                y += _lineHeight;
            }

            _rectScratch[outIdx++] = (x, y, w, _lineHeight);
            x += w;
        }

        if (x > widest) widest = x;
        float totalH = y + _lineHeight;

        engine.ApplyMeasuredLayout(_rectScratch.AsSpan(0, outIdx), widest, totalH, forceJump);
    }

    private bool EnsureFont(TextEngine engine, ComputedStyle? style, ArcDesignTokens tokens, double leading)
    {
        float fontSize = style is not null && float.IsFinite(style.FontSize) && style.FontSize > 0.5f
            ? style.FontSize
            : (float)tokens.TypeBase;

        int fontWeight = style is not null && float.IsFinite(style.FontWeight) && style.FontWeight > 0f
            ? (int)Math.Round(Math.Clamp(style.FontWeight, 1f, 1000f))
            : 500;

        float letterSpacing = style is not null && float.IsFinite(style.LetterSpacing)
            ? style.LetterSpacing
            : 0f;

        bool tabular = style is not null &&
            (style.FontVariantNumeric & CssFontVariantNumeric.TabularNums) != 0;

        float effectiveLeading = leading > 0.2 ? (float)leading : 0f;
        object? fontGroup = style?.FontGroup;

        if (_fontReady &&
            ReferenceEquals(_lastTextEngine, engine) &&
            ReferenceEquals(_lastFontGroup, fontGroup) &&
            MathF.Abs(_lastFontSize - fontSize) <= 0.05f &&
            _lastFontWeight == fontWeight &&
            MathF.Abs(_lastLetterSpacing - letterSpacing) <= 0.01f &&
            _lastTabular == tabular &&
            MathF.Abs(_lastLeading - effectiveLeading) <= 0.005f)
        {
            return false;
        }

        _lastTextEngine = engine;
        _lastFontGroup = fontGroup;
        _lastFontSize = fontSize;
        _lastFontWeight = fontWeight;
        _lastLetterSpacing = letterSpacing;
        _lastTabular = tabular;
        _lastLeading = effectiveLeading;
        _fontSize = fontSize;
        _fontReady = true;

        var families = ExtractFontFamilies(style);
        var textStyle = new TextStyle
        {
            FontFamilies = families,
            FontSize = fontSize,
            FontWeight = new FontWeight(fontWeight),
            Color = Color.Black,
            LetterSpacing = letterSpacing,
            LineHeight = effectiveLeading > 0f
                ? AwAUI.Text.LineHeight.Pixels(fontSize * effectiveLeading)
                : AwAUI.Text.LineHeight.Normal,
            Features = tabular ? s_tabularFeatures : Array.Empty<FontFeature>(),
        };
        _paraStyle = new ParagraphStyle { TextStyle = textStyle, MaxLines = 1 };

        _tokenLayouts.Clear();

        var sample = engine.CreateLayout("Hg", _paraStyle, float.PositiveInfinity);
        _lineHeight = effectiveLeading > 0f
            ? MathF.Max(fontSize, fontSize * effectiveLeading)
            : MathF.Max(fontSize, sample.Height);
        _baseline = float.IsFinite(sample.FirstBaseline) && sample.FirstBaseline > 0f
            ? sample.FirstBaseline
            : _lineHeight * 0.8f;

        return true;
    }

    private TextLayout GetTokenLayout(TextEngine engine, string token)
    {
        if (_tokenLayouts.TryGetValue(token, out var layout))
        {
            return layout;
        }

        if (_tokenLayouts.Count >= 512)
        {
            _tokenLayouts.Clear();
        }

        // Replace ASCII spaces with NBSP so standalone/trailing spaces preserve exact advance width (1:1 TKCode.Arc ShapedText)
        string shaped = token.Contains(' ', StringComparison.Ordinal)
            ? token.Replace(' ', '\u00A0')
            : token;
        if (shaped.Length == 0)
        {
            shaped = "\u00A0";
        }

        layout = engine.CreateLayout(shaped, _paraStyle!, float.PositiveInfinity);
        _tokenLayouts[token] = layout;
        return layout;
    }

    private static bool IsAllWhitespace(string s)
    {
        for (int i = 0; i < s.Length; i++)
        {
            if (!char.IsWhiteSpace(s[i])) return false;
        }
        return true;
    }

    private static IReadOnlyList<string> ExtractFontFamilies(ComputedStyle? style)
    {
        if (style is null) return s_defaultFonts;
        var families = style.FontFamily.Families;
        if (families.Count == 0) return s_defaultFonts;
        var names = new string[families.Count];
        for (int i = 0; i < families.Count; i++)
        {
            names[i] = families[i].Name;
        }
        return names;
    }

    private static Color ResolveForeground(ComputedStyle? style, ArcDesignTokens tokens)
    {
        if (style is not null)
        {
            var resolved = style.ResolveColor(style.WebkitTextFillColor);
            if (resolved.A > 0)
            {
                return resolved;
            }
        }
        return tokens.Foreground;
    }

    private static Color WithAlphaScale(Color color, double factor)
    {
        float alpha = (float)Math.Clamp(color.A * Math.Clamp(factor, 0.0, 1.0), 0.0, 1.0);
        return color.WithAlpha(alpha);
    }
}
