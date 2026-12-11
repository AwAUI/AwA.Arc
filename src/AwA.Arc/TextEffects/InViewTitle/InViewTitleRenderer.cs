using System;
using System.Collections.Generic;
using AwAUI;
using AwAUI.Css;
using AwAUI.Graphics;
using AwAUI.Graphics.Text;
using AwAUI.Text;

namespace AwA.Arc;

/// <summary>
/// Retained <see cref="DrawingSurface"/> layout cache and 5-variant painter for <see cref="InViewTitle"/>.
/// Ports official <c>TKCode.Arc/TextEffects/_Shared/TextEffectsWordLayout.cs</c>,
/// <c>TKCode.Arc/TextEffects/InViewTitle/InViewTitle.cs</c>, and <c>TKCode.Arc.Core/Primitives/ArcBlur.cs</c>
/// 1:1 with zero per-frame text shaping or filter allocation.
/// </summary>
internal sealed class InViewTitleRenderer
{
    private static readonly string[] s_displayFonts =
        ["Geist", "Inter", "SF Pro Display", "Segoe UI", "system-ui", "sans-serif"];

    // Quantized blur filter cache (1:1 TKCode.Arc ArcBlur: 0.25px step, capped at 10px, zero per-frame alloc)
    private const double BlurStep = 0.25;
    private const double BlurMaxRadius = 10.0;
    private static readonly Filter?[] s_blurFilters = new Filter?[(int)(BlurMaxRadius / BlurStep) + 1];

    private static readonly GradientStop[] s_wipeStops =
    [
        new GradientStop(0f, Color.Black),
        new GradientStop(1f, Color.Transparent),
    ];

    internal sealed class WordItem
    {
        public required string Text { get; init; }
        public required TextLayout Layout { get; init; }
        public float Width { get; init; }
        public int Index { get; init; }
        public bool IsGlued { get; init; }
        public int Line { get; set; }
        public float X { get; set; }
        public float Y { get; set; }
        public TextLayout[]? Letters { get; set; }
        public float[]? LetterX { get; set; }
    }

    internal sealed class LineItem
    {
        public required string Text { get; init; }
        public required TextLayout Layout { get; init; }
        public float Y { get; init; }
        public float Width { get; init; }
    }

    private readonly List<WordItem> _words = new();
    private readonly List<LineItem> _lines = new();
    private float _lineHeight = 36f;
    private float _fontSize = 32f;
    private float _baseline = 26f;
    private Size _measuredSize = new(1f, 36f);
    private int _lineCount;

    // Cache key fields (avoid per-frame shaping/layout)
    private TextEngine? _lastTextEngine;
    private object? _lastFontGroup;
    private InViewTitleVariant _lastVariant;
    private string _lastTextKey = "";
    private float _lastFontSize = float.NaN;
    private int _lastFontWeight = -1;
    private float _lastLetterSpacing = float.NaN;
    private float _lastLeading = float.NaN;
    private float _lastMaxWidth = float.NaN;
    private bool _lastBalance;
    private bool _hasLayout;

    internal float Baseline => _baseline;
    internal float LineHeight => _lineHeight;
    internal int LineCount => _lineCount;
    internal int WordCount => _words.Count;
    internal Size MeasuredSize => _measuredSize;

    internal static Filter? GetBlurFilter(double radius)
    {
        if (!(radius > 0.0)) return null;
        int index = (int)Math.Round(Math.Min(radius, BlurMaxRadius) / BlurStep);
        if (index <= 0) return null;
        return s_blurFilters[index] ??= CreateBlurFilter(index * BlurStep);
    }

    private static Filter CreateBlurFilter(double radius)
    {
        // CSS/Skia Gaussian sigma ≈ radius * 0.5 matches Avalonia BlurEffect visual spread
        float sigma = (float)(radius * 0.5);
        return new Filter(FilterOperation.Blur(sigma));
    }

    internal void Invalidate() => _hasLayout = false;

    internal Size Measure(
        TextEngine textEngine,
        ComputedStyle? style,
        ArcDesignTokens tokens,
        InViewTitleVariant variant,
        string text,
        IReadOnlyList<string>? explicitLines,
        int level,
        double trackingEm,
        double leading,
        bool balance,
        float availableWidth)
    {
        EnsureLayout(textEngine, style, tokens, variant, text, explicitLines, level, trackingEm, leading, balance, availableWidth);
        return _measuredSize;
    }

    internal void Paint(
        DrawingContext dc,
        Rect contentBox,
        TextEngine textEngine,
        ComputedStyle? style,
        ArcDesignTokens tokens,
        InViewTitleEngine engine,
        InViewTitleVariant variant,
        string text,
        IReadOnlyList<string>? explicitLines,
        int level,
        double trackingEm,
        double leading,
        double blurRadius,
        double softBlurRadius,
        bool balance)
    {
        if (contentBox.Width <= 0.5f || contentBox.Height <= 0.5f)
        {
            return;
        }

        EnsureLayout(textEngine, style, tokens, variant, text, explicitLines, level, trackingEm, leading, balance, contentBox.Width);

        if (!engine.IsRevealed && !engine.IsHiding)
        {
            return;
        }

        Color fg = ResolveForeground(style, tokens);
        float originX = contentBox.X;
        float originY = contentBox.Y;

        // Fast path: fully revealed & settled (zero layers, zero clips, zero extra transforms)
        if (engine.IsInstant || (!engine.IsHiding && engine.IsRevealed && engine.Elapsed >= engine.TotalDuration - 1e-6))
        {
            DrawPlain(dc, originX, originY, variant, fg);
            return;
        }

        float em = _fontSize;
        double settle = InViewTitleEngine.SettleFor(variant);

        switch (variant)
        {
            case InViewTitleVariant.Word:
                PaintWordVariant(dc, originX, originY, engine, fg, em, settle);
                break;

            case InViewTitleVariant.Line:
                PaintLineVariant(dc, originX, originY, engine, fg, em, settle);
                break;

            case InViewTitleVariant.Blur:
                PaintBlurVariant(dc, originX, originY, engine, fg, em, settle, blurRadius);
                break;

            case InViewTitleVariant.Tracking:
                PaintTrackingVariant(dc, originX, originY, engine, fg, em, settle, softBlurRadius);
                break;

            case InViewTitleVariant.Wipe:
                PaintWipeVariant(dc, originX, originY, engine, fg, em, settle);
                break;
        }
    }

    private void PaintWordVariant(
        DrawingContext dc,
        float originX,
        float originY,
        InViewTitleEngine engine,
        Color fg,
        float em,
        double settle)
    {
        int units = _words.Count;
        for (int i = 0; i < units; i++)
        {
            var word = _words[i];
            double delay = engine.DelayForUnit(word.Index, units);
            double y = engine.Progress(delay, settle, InViewTitleEngine.EasingKind.Enter);
            double opacity = engine.Progress(delay, settle * 0.56, InViewTitleEngine.EasingKind.Standard);
            if (opacity <= 0.001) continue;

            var clip = new Rect(
                originX + word.X - 0.14f * em,
                originY + word.Y - 0.08f * em,
                word.Width + 0.28f * em,
                _lineHeight + 0.28f * em);

            dc.Save();
            dc.ClipRect(clip);
            Color c = opacity >= 0.999 ? fg : WithAlphaScale(fg, opacity);
            float dy = (float)(0.9 * em * (1.0 - y));
            word.Layout.Paint(dc, new Point(originX + word.X, originY + word.Y + dy), new Paint(c));
            dc.Restore();
        }
    }

    private void PaintLineVariant(
        DrawingContext dc,
        float originX,
        float originY,
        InViewTitleEngine engine,
        Color fg,
        float em,
        double settle)
    {
        int count = _lines.Count;
        for (int i = 0; i < count; i++)
        {
            var line = _lines[i];
            double delay = engine.DelayForUnit(i, count);
            double y = engine.Progress(delay, settle, InViewTitleEngine.EasingKind.Enter);
            double opacity = engine.Progress(delay, settle * 0.56, InViewTitleEngine.EasingKind.Standard);
            if (opacity <= 0.001) continue;

            var clip = new Rect(
                originX - 0.12f * em,
                originY + line.Y - 0.06f * em,
                line.Width + 0.24f * em,
                _lineHeight + 0.24f * em);

            dc.Save();
            dc.ClipRect(clip);
            Color c = opacity >= 0.999 ? fg : WithAlphaScale(fg, opacity);
            float dy = (float)(1.12 * _lineHeight * (1.0 - y));
            line.Layout.Paint(dc, new Point(originX, originY + line.Y + dy), new Paint(c));
            dc.Restore();
        }
    }

    private void PaintBlurVariant(
        DrawingContext dc,
        float originX,
        float originY,
        InViewTitleEngine engine,
        Color fg,
        float em,
        double settle,
        double blurRadius)
    {
        int units = _words.Count;
        for (int i = 0; i < units; i++)
        {
            var word = _words[i];
            double delay = engine.DelayForUnit(word.Index, units);
            double y = engine.Progress(delay, settle, InViewTitleEngine.EasingKind.Enter);
            double focus = engine.Progress(delay, settle * 0.78, InViewTitleEngine.EasingKind.Enter);
            double opacity = engine.Progress(delay, settle * 0.56, InViewTitleEngine.EasingKind.Standard);
            DrawWordWithBlur(dc, originX, originY, word, fg, opacity, 0.2 * em * (1.0 - y), blurRadius * (1.0 - focus));
        }
    }

    private void PaintTrackingVariant(
        DrawingContext dc,
        float originX,
        float originY,
        InViewTitleEngine engine,
        Color fg,
        float em,
        double settle,
        double softBlurRadius)
    {
        int units = _words.Count;
        for (int i = 0; i < units; i++)
        {
            var word = _words[i];
            double delay = engine.DelayForUnit(word.Index, units);
            double x = engine.Progress(delay, 1.0, InViewTitleEngine.EasingKind.Enter);
            double focus = engine.Progress(delay, settle * 0.78, InViewTitleEngine.EasingKind.Enter);
            double opacity = engine.Progress(delay, settle * 0.56, InViewTitleEngine.EasingKind.Standard);
            if (opacity <= 0.001) continue;

            double blur = softBlurRadius * (1.0 - focus);
            if ((x >= 0.999 && focus >= 0.999 && opacity >= 0.999) || word.Letters is null || word.LetterX is null)
            {
                DrawWordWithBlur(dc, originX, originY, word, fg, opacity, 0.0, blur);
                continue;
            }

            double center = (word.Letters.Length - 1) * 0.5;
            var filter = GetBlurFilter(blur);
            if (filter is not null)
            {
                var bounds = new Rect(
                    originX + word.X - 0.5f * em,
                    originY + word.Y - 0.25f * em,
                    word.Width + em,
                    _lineHeight + 0.5f * em);
                dc.PushLayer(new LayerOptions((float)Math.Clamp(opacity, 0.0, 1.0), BlendMode.SrcOver, bounds, filter));
                var paint = new Paint(fg);
                for (int j = 0; j < word.Letters.Length; j++)
                {
                    float dx = (float)((center - j) * 0.06 * em * (1.0 - x));
                    word.Letters[j].Paint(dc, new Point(originX + word.X + word.LetterX[j] + dx, originY + word.Y), paint);
                }
                dc.PopLayer();
            }
            else
            {
                Color c = opacity >= 0.999 ? fg : WithAlphaScale(fg, opacity);
                var paint = new Paint(c);
                for (int j = 0; j < word.Letters.Length; j++)
                {
                    float dx = (float)((center - j) * 0.06 * em * (1.0 - x));
                    word.Letters[j].Paint(dc, new Point(originX + word.X + word.LetterX[j] + dx, originY + word.Y), paint);
                }
            }
        }
    }

    private void PaintWipeVariant(
        DrawingContext dc,
        float originX,
        float originY,
        InViewTitleEngine engine,
        Color fg,
        float em,
        double settle)
    {
        if (_lines.Count == 0) return;

        var block = _lines[0];
        double wipe = engine.Progress(0.0, settle, InViewTitleEngine.EasingKind.Standard);
        double travel = engine.Progress(0.0, settle, InViewTitleEngine.EasingKind.Enter);
        if (wipe <= 0.001) return;

        if (wipe >= 0.999 && travel >= 0.999)
        {
            block.Layout.Paint(dc, new Point(originX, originY), new Paint(fg));
            return;
        }

        // Exact 1:1 TKCode.Arc wipe geometry: 90° gradient sized to 2.3× padded title slid from 100% to 0%
        float boxX = originX - 0.12f * em;
        float boxWidth = block.Width + 0.24f * em;
        float top = originY - 0.1f * em;
        float height = MathF.Max(block.Layout.Height, _lineHeight) + 0.32f * em;
        float position = (float)(1.0 - wipe);
        float edgeStart = boxX + boxWidth * (1.012f - 1.3f * position);
        float edgeEnd = boxX + boxWidth * (1.288f - 1.3f * position);
        var drawOrigin = new Point(originX - (float)(0.12 * em * (1.0 - travel)), originY);
        var textPaint = new Paint(fg);

        float solidWidth = MathF.Max(0f, edgeStart - boxX);
        if (solidWidth > 0.01f)
        {
            var solid = new Rect(boxX, top, solidWidth, height);
            dc.Save();
            dc.ClipRect(solid);
            block.Layout.Paint(dc, drawOrigin, textPaint);
            dc.Restore();
        }

        float bandWidth = MathF.Max(0f, edgeEnd - edgeStart);
        if (bandWidth > 0.01f && edgeEnd > boxX)
        {
            var band = new Rect(edgeStart, top, bandWidth, height);
            dc.Save();
            dc.ClipRect(band);
            dc.PushLayer(new LayerOptions(1f, BlendMode.SrcOver, band));
            block.Layout.Paint(dc, drawOrigin, textPaint);
            dc.PushLayer(new LayerOptions(1f, BlendMode.DstIn, band));
            var maskBrush = new LinearGradientBrush(
                new Point(edgeStart, top),
                new Point(edgeEnd, top),
                s_wipeStops);
            dc.FillRect(band, new Paint(maskBrush));
            dc.PopLayer();
            dc.PopLayer();
            dc.Restore();
        }
    }

    private void DrawWordWithBlur(
        DrawingContext dc,
        float originX,
        float originY,
        WordItem word,
        Color fg,
        double opacity,
        double dy,
        double blur)
    {
        if (opacity <= 0.001) return;

        var drawOrigin = new Point(originX + word.X, originY + word.Y + (float)dy);
        var filter = GetBlurFilter(blur);
        if (filter is null)
        {
            Color c = opacity >= 0.999 ? fg : WithAlphaScale(fg, opacity);
            word.Layout.Paint(dc, drawOrigin, new Paint(c));
            return;
        }

        var bounds = new Rect(
            originX + word.X - 2f,
            originY + word.Y + (float)dy - 2f,
            word.Width + 4f,
            _lineHeight + 4f);
        dc.PushLayer(new LayerOptions((float)Math.Clamp(opacity, 0.0, 1.0), BlendMode.SrcOver, bounds, filter));
        word.Layout.Paint(dc, drawOrigin, new Paint(fg));
        dc.PopLayer();
    }

    private void DrawPlain(DrawingContext dc, float originX, float originY, InViewTitleVariant variant, Color fg)
    {
        var paint = new Paint(fg);
        if (variant is InViewTitleVariant.Line or InViewTitleVariant.Wipe)
        {
            for (int i = 0; i < _lines.Count; i++)
            {
                var line = _lines[i];
                line.Layout.Paint(dc, new Point(originX, originY + line.Y), paint);
            }
            return;
        }

        for (int i = 0; i < _words.Count; i++)
        {
            var word = _words[i];
            word.Layout.Paint(dc, new Point(originX + word.X, originY + word.Y), paint);
        }
    }

    // ---- Retained TextLayout Shaping & Word/Line/Block Building -------------------------------

    private void EnsureLayout(
        TextEngine engine,
        ComputedStyle? style,
        ArcDesignTokens tokens,
        InViewTitleVariant variant,
        string text,
        IReadOnlyList<string>? explicitLines,
        int level,
        double trackingEm,
        double leading,
        bool balance,
        float availableWidth)
    {
        float fontSize = ResolveFontSize(style, tokens, level);
        int fontWeight = ResolveFontWeight(style, level);
        float letterSpacing = ResolveLetterSpacing(style, fontSize, trackingEm);
        float effectiveLeading = leading > 0.2 ? (float)leading : 1.1f;
        float roundedMaxW = float.IsFinite(availableWidth) && availableWidth > 1f
            ? MathF.Round(availableWidth, 1)
            : float.PositiveInfinity;

        string textKey = variant == InViewTitleVariant.Line && explicitLines is { Count: > 0 }
            ? string.Join("\u0001", explicitLines)
            : text;

        object? fontGroup = style?.FontGroup;

        if (_hasLayout &&
            ReferenceEquals(_lastTextEngine, engine) &&
            ReferenceEquals(_lastFontGroup, fontGroup) &&
            _lastVariant == variant &&
            string.Equals(_lastTextKey, textKey, StringComparison.Ordinal) &&
            MathF.Abs(_lastFontSize - fontSize) <= 0.05f &&
            _lastFontWeight == fontWeight &&
            MathF.Abs(_lastLetterSpacing - letterSpacing) <= 0.01f &&
            MathF.Abs(_lastLeading - effectiveLeading) <= 0.005f &&
            _lastMaxWidth.Equals(roundedMaxW) &&
            _lastBalance == balance)
        {
            return;
        }

        _lastTextEngine = engine;
        _lastFontGroup = fontGroup;
        _lastVariant = variant;
        _lastTextKey = textKey;
        _lastFontSize = fontSize;
        _lastFontWeight = fontWeight;
        _lastLetterSpacing = letterSpacing;
        _lastLeading = effectiveLeading;
        _lastMaxWidth = roundedMaxW;
        _lastBalance = balance;
        _hasLayout = true;

        _fontSize = fontSize;
        _lineHeight = MathF.Max(fontSize, fontSize * effectiveLeading);

        var families = ExtractFontFamilies(style);
        var textStyle = new TextStyle
        {
            FontFamilies = families,
            FontSize = fontSize,
            FontWeight = new FontWeight(fontWeight),
            Color = Color.Black,
            LetterSpacing = letterSpacing,
            LineHeight = AwAUI.Text.LineHeight.Pixels(_lineHeight),
        };
        var singleLinePara = new ParagraphStyle { TextStyle = textStyle, MaxLines = 1 };
        var wrapPara = new ParagraphStyle { TextStyle = textStyle };

        _words.Clear();
        _lines.Clear();

        switch (variant)
        {
            case InViewTitleVariant.Line:
                BuildLines(engine, singleLinePara, text, explicitLines);
                break;

            case InViewTitleVariant.Wipe:
                BuildBlock(engine, wrapPara, text, roundedMaxW);
                break;

            default:
                BuildWords(engine, singleLinePara, text, roundedMaxW, balance, includeLetters: variant == InViewTitleVariant.Tracking);
                break;
        }
    }

    private void BuildLines(TextEngine engine, ParagraphStyle paraStyle, string text, IReadOnlyList<string>? explicitLines)
    {
        IReadOnlyList<string> sourceLines;
        if (explicitLines is { Count: > 0 })
        {
            sourceLines = explicitLines;
        }
        else if (string.IsNullOrEmpty(text))
        {
            _lineCount = 0;
            _baseline = _lineHeight * 0.8f;
            _measuredSize = new Size(1f, MathF.Ceiling(_lineHeight));
            return;
        }
        else if (text.Contains('\n', StringComparison.Ordinal))
        {
            sourceLines = text.Replace("\r\n", "\n", StringComparison.Ordinal).Split('\n');
        }
        else
        {
            sourceLines = [text];
        }

        float y = 0f;
        float widest = 0f;
        float baseline = 0f;
        for (int i = 0; i < sourceLines.Count; i++)
        {
            string lineText = sourceLines[i] ?? string.Empty;
            var layout = engine.CreateLayout(lineText.Length == 0 ? "\u00A0" : lineText, paraStyle, float.PositiveInfinity);
            if (i == 0 && float.IsFinite(layout.FirstBaseline) && layout.FirstBaseline > 0f)
            {
                baseline = layout.FirstBaseline;
            }
            float w = layout.Width;
            _lines.Add(new LineItem { Text = lineText, Layout = layout, Y = y, Width = w });
            if (w > widest) widest = w;
            y += _lineHeight;
        }

        _lineCount = _lines.Count;
        _baseline = baseline > 0f ? baseline : _lineHeight * 0.8f;
        _measuredSize = new Size(MathF.Max(1f, MathF.Ceiling(widest)), MathF.Max(1f, MathF.Ceiling(y)));
    }

    private void BuildBlock(TextEngine engine, ParagraphStyle paraStyle, string text, float maxWidth)
    {
        if (string.IsNullOrEmpty(text))
        {
            _lineCount = 0;
            _baseline = _lineHeight * 0.8f;
            _measuredSize = new Size(1f, MathF.Ceiling(_lineHeight));
            return;
        }

        var layout = engine.CreateLayout(text, paraStyle, maxWidth);
        _lines.Add(new LineItem { Text = text, Layout = layout, Y = 0f, Width = layout.Width });
        _lineCount = Math.Max(1, (int)MathF.Round(layout.Height / MathF.Max(1f, _lineHeight)));
        _baseline = float.IsFinite(layout.FirstBaseline) && layout.FirstBaseline > 0f
            ? layout.FirstBaseline
            : _lineHeight * 0.8f;
        _measuredSize = new Size(MathF.Max(1f, MathF.Ceiling(layout.Width)), MathF.Max(1f, MathF.Ceiling(layout.Height)));
    }

    private void BuildWords(
        TextEngine engine,
        ParagraphStyle paraStyle,
        string text,
        float maxWidth,
        bool balance,
        bool includeLetters)
    {
        if (string.IsNullOrEmpty(text))
        {
            _lineCount = 0;
            _baseline = _lineHeight * 0.8f;
            _measuredSize = new Size(1f, MathF.Ceiling(_lineHeight));
            return;
        }

        // Measure non-breaking space for reliable inter-word gap width
        var spaceLayout = engine.CreateLayout("\u00A0", paraStyle, float.PositiveInfinity);
        float space = MathF.Max(2f, spaceLayout.Width);
        float baseline = float.IsFinite(spaceLayout.FirstBaseline) && spaceLayout.FirstBaseline > 0f
            ? spaceLayout.FirstBaseline
            : _lineHeight * 0.8f;

        var forced = InViewTitleEngine.Tokenize(text);
        int index = 0;
        var perLine = new List<List<WordItem>>(forced.Count);

        for (int f = 0; f < forced.Count; f++)
        {
            var tokens = forced[f];
            var list = new List<WordItem>(tokens.Length);
            for (int t = 0; t < tokens.Length; t++)
            {
                var (part, isGlued) = tokens[t];
                var layout = engine.CreateLayout(part, paraStyle, float.PositiveInfinity);
                if (index == 0 && float.IsFinite(layout.FirstBaseline) && layout.FirstBaseline > 0f)
                {
                    baseline = layout.FirstBaseline;
                }
                var word = new WordItem
                {
                    Text = part,
                    IsGlued = isGlued,
                    Layout = layout,
                    Width = layout.Width,
                    Index = index++,
                };
                if (includeLetters)
                {
                    ShapeLetters(engine, paraStyle, word);
                }
                list.Add(word);
            }
            perLine.Add(list);
        }

        float y = 0f;
        int line = 0;
        float widest = 0f;

        for (int p = 0; p < perLine.Count; p++)
        {
            var list = perLine[p];
            if (list.Count == 0)
            {
                y += _lineHeight;
                line++;
                continue;
            }

            double wrapWidth = maxWidth;
            if (balance && float.IsFinite(maxWidth))
            {
                var widths = new double[list.Count];
                var glued = new bool[list.Count];
                for (int i = 0; i < list.Count; i++)
                {
                    widths[i] = list[i].Width;
                    glued[i] = list[i].IsGlued;
                }
                wrapWidth = InViewTitleEngine.BalanceWidths(widths, space, maxWidth, glued);
            }

            float x = 0f;
            bool first = true;
            for (int i = 0; i < list.Count; i++)
            {
                var word = list[i];
                float gap = word.IsGlued ? 0f : space;
                if (!first && x + gap + word.Width > wrapWidth + 0.5)
                {
                    if (x > widest) widest = x;
                    x = 0f;
                    y += _lineHeight;
                    line++;
                    first = true;
                }
                if (!first)
                {
                    x += gap;
                }
                word.X = x;
                word.Y = y;
                word.Line = line;
                x += word.Width;
                first = false;
                _words.Add(word);
            }

            if (x > widest) widest = x;
            y += _lineHeight;
            line++;
        }

        _lineCount = line;
        _baseline = baseline;
        _measuredSize = new Size(MathF.Max(1f, MathF.Ceiling(widest)), MathF.Max(1f, MathF.Ceiling(y)));
    }

    private static void ShapeLetters(TextEngine engine, ParagraphStyle paraStyle, WordItem word)
    {
        int count = word.Text.Length;
        var letters = new TextLayout[count];
        var letterX = new float[count];
        for (int i = 0; i < count; i++)
        {
            letters[i] = engine.CreateLayout(word.Text[i].ToString(), paraStyle, float.PositiveInfinity);
            if (i == 0)
            {
                letterX[i] = 0f;
            }
            else
            {
                var prefix = engine.CreateLayout(word.Text.Substring(0, i), paraStyle, float.PositiveInfinity);
                letterX[i] = prefix.Width;
            }
        }
        word.Letters = letters;
        word.LetterX = letterX;
    }

    private static float ResolveFontSize(ComputedStyle? style, ArcDesignTokens tokens, int level)
    {
        if (style is not null && float.IsFinite(style.FontSize) && style.FontSize > 0.5f)
        {
            return style.FontSize;
        }
        return Math.Clamp(level, 1, 4) switch
        {
            1 => 36f,
            3 => 22f,
            4 => (float)tokens.TypeBase,
            _ => 28f,
        };
    }

    private static int ResolveFontWeight(ComputedStyle? style, int level)
    {
        if (style is not null && float.IsFinite(style.FontWeight) && style.FontWeight > 0f)
        {
            return (int)Math.Round(Math.Clamp(style.FontWeight, 1f, 1000f));
        }
        return Math.Clamp(level, 1, 4) == 1 ? 700 : 600;
    }

    private static float ResolveLetterSpacing(ComputedStyle? style, float fontSize, double trackingEm)
    {
        if (style is not null && float.IsFinite(style.LetterSpacing) && MathF.Abs(style.LetterSpacing) > 1e-4f)
        {
            return style.LetterSpacing;
        }
        return (float)(trackingEm * fontSize);
    }

    private static IReadOnlyList<string> ExtractFontFamilies(ComputedStyle? style)
    {
        if (style is null) return s_displayFonts;
        var families = style.FontFamily.Families;
        if (families.Count == 0) return s_displayFonts;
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
