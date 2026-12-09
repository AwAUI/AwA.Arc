using System;
using System.Collections.Generic;
using System.Text;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Graphics.Text;
using AwAUI.Text;

namespace AwA.Arc.Special;

/// <summary>
/// Geometry tokens and zero-per-frame-allocation <see cref="DrawingSurface"/> renderer for
/// <see cref="TypewriterTerminal"/>. Exact 1:1 port of <c>TKCode.Arc.TypewriterTerminalToken</c>
/// and <c>TKCode.Arc.TypewriterTerminalScreen</c>.
/// </summary>
internal sealed class TypewriterTerminalPainter
{
    // Exact geometry tokens from TKCode.Arc.TypewriterTerminalToken
    public const double TitleBarHeight = 40.0;
    public const double TitleBarPadLeft = 14.0;
    public const double TitleBarPadRight = 8.0;
    public const double DotSize = 11.0;
    public const double DotSpacing = 7.0;
    public const float DotOpacity = 0.85f;
    public const double ScreenPadLeft = 18.0;
    public const double ScreenPadTop = 14.0;
    public const double ScreenPadRight = 18.0;
    public const double ScreenPadBottom = 18.0;
    public const double TextSize = 13.0;
    public const double LineSpacing = 1.65;
    public const double FocusRingMargin = -4.0;

    private static readonly string[] s_monoFonts =
    [
        "SF Mono", "SFMono-Regular", "JetBrains Mono", "Geist Mono", "Menlo",
        "Cascadia Mono", "Consolas", "Courier New", "ui-monospace", "monospace",
    ];

    private sealed record ScreenLine(
        TextLayout Layout,
        double Top,
        double Height,
        double Width,
        int Length,
        bool IsCommand);

    private readonly List<ScreenLine> _lines = new();
    private TextLayout? _prompt;
    private double _promptWidth;
    private double _lineHeight = Math.Round(TextSize * LineSpacing);
    private double _cellWidth = TextSize * 0.6;
    private double _layoutWidth = double.NaN;
    private TextEngine? _cachedEngine;
    private int _cachedScriptHash;
    private int _cachedPaletteHash;
    private string? _cachedPrompt;
    private double _cachedFontSize;
    private double _cachedLineSpacing;
    private bool _dirty = true;

    public double LineHeight => _lineHeight;
    public int LayoutCount => _lines.Count;

    private double IdleTop => _lines.Count == 0 ? 0.0 : _lines[^1].Top + _lines[^1].Height;

    public void Reset()
    {
        _dirty = true;
    }

    /// <summary>The box of line <paramref name="index"/> (or the final idle prompt when past the last line), in surface coordinates.</summary>
    public Rect LineBounds(int index)
    {
        double width = double.IsFinite(_layoutWidth) ? _layoutWidth + ScreenPadLeft + ScreenPadRight : 0.0;
        if (index >= 0 && index < _lines.Count)
        {
            ScreenLine line = _lines[index];
            return new Rect(0f, (float)(ScreenPadTop + line.Top), (float)width, (float)line.Height);
        }
        return new Rect(0f, (float)(ScreenPadTop + IdleTop), (float)width, (float)_lineHeight);
    }

    public Size Measure(
        TextEngine engine,
        double availableWidth,
        IReadOnlyList<TypewriterTerminalLine> lines,
        string prompt,
        ArcDesignTokens tokens,
        int scriptHash,
        double fontSize = TextSize,
        double lineSpacing = LineSpacing)
    {
        double innerWidth = double.IsFinite(availableWidth)
            ? Math.Max(0.0, availableWidth - ScreenPadLeft - ScreenPadRight)
            : double.PositiveInfinity;

        EnsureLayouts(engine, innerWidth, lines, prompt, tokens, scriptHash, fontSize, lineSpacing);

        double natural = _promptWidth + _cellWidth;
        for (int i = 0; i < _lines.Count; i++)
        {
            ScreenLine line = _lines[i];
            natural = Math.Max(natural, line.Width + (line.IsCommand ? _promptWidth : 0.0));
        }

        double width = double.IsFinite(availableWidth)
            ? availableWidth
            : natural + ScreenPadLeft + ScreenPadRight;
        double height = ScreenPadTop + IdleTop + _lineHeight + ScreenPadBottom;
        return new Size((float)width, (float)height);
    }

    public void Paint(
        DrawingContext dc,
        Rect contentBox,
        TextEngine engine,
        ArcDesignTokens tokens,
        IReadOnlyList<TypewriterTerminalLine> lines,
        string prompt,
        int scriptHash,
        TypewriterTerminalPlayer player,
        bool isCaretShown,
        TypewriterTerminalCaretStyle caretStyle,
        Color? caretColorOverride,
        double fontSize = TextSize,
        double lineSpacing = LineSpacing)
    {
        double innerWidth = Math.Max(0.0, contentBox.Width - ScreenPadLeft - ScreenPadRight);
        EnsureLayouts(engine, innerWidth, lines, prompt, tokens, scriptHash, fontSize, lineSpacing);

        if (_prompt is null || contentBox.Width <= 0.5f || contentBox.Height <= 0.5f)
        {
            return;
        }

        float padLeft = (float)ScreenPadLeft;
        float padTop = (float)ScreenPadTop;
        float promptW = (float)_promptWidth;

        int shown = Math.Min(player.Line, _lines.Count);
        for (int i = 0; i < shown; i++)
        {
            ScreenLine line = _lines[i];
            float y = padTop + (float)line.Top;
            if (line.IsCommand)
            {
                _prompt.Paint(dc, new Point(padLeft, y));
                line.Layout.Paint(dc, new Point(padLeft + promptW, y));
            }
            else
            {
                line.Layout.Paint(dc, new Point(padLeft, y));
            }
        }

        Point caret;
        if (!player.IsFinished && player.Line < _lines.Count)
        {
            ScreenLine active = _lines[player.Line];
            if (!active.IsCommand)
            {
                // Waiting for an output line: no prompt or caret shown (exact 1:1 with TKCode.Arc).
                return;
            }
            float y = padTop + (float)active.Top;
            _prompt.Paint(dc, new Point(padLeft, y));
            caret = DrawTyped(dc, active, player.Chars, innerWidth);
        }
        else
        {
            float idleY = padTop + (float)IdleTop;
            _prompt.Paint(dc, new Point(padLeft, idleY));
            caret = new Point(padLeft + promptW, idleY);
        }

        if (isCaretShown)
        {
            Color caretColor = caretColorOverride ?? tokens.TextSecondary;
            float inset = (float)(_lineHeight * 0.18);
            float blockW = MathF.Max(2f, (float)(_cellWidth * 0.9));
            float blockH = MathF.Max(2f, (float)_lineHeight - inset * 2f);

            Rect caretRect = caretStyle switch
            {
                TypewriterTerminalCaretStyle.Bar => new Rect(caret.X, caret.Y + inset, 2f, blockH),
                TypewriterTerminalCaretStyle.Underline => new Rect(caret.X, caret.Y + (float)_lineHeight - inset - 2f, blockW, 2f),
                _ => new Rect(caret.X, caret.Y + inset, blockW, blockH),
            };
            dc.FillRect(caretRect, caretColor);
        }
    }

    /// <summary>Draws the first <paramref name="chars"/> characters of a command and returns where the caret goes.</summary>
    private Point DrawTyped(DrawingContext dc, ScreenLine line, int chars, double innerWidth)
    {
        var origin = new Point((float)(ScreenPadLeft + _promptWidth), (float)(ScreenPadTop + line.Top));
        if (chars <= 0)
        {
            return origin;
        }

        TextLayout layout = line.Layout;
        int clamped = Math.Min(chars, line.Length);
        if (clamped >= line.Length)
        {
            layout.Paint(dc, origin);
            Rect endHit = layout.GetCaretRect(new TextPosition(line.Length, TextAffinity.Upstream));
            return new Point(origin.X + endHit.X, origin.Y + endHit.Y);
        }

        Rect hit = layout.GetCaretRect(new TextPosition(clamped, TextAffinity.Upstream));
        float rowWidth = MathF.Max(0f, (float)(innerWidth - _promptWidth) + 4f);

        // Rows above the caret's row are whole; the caret's row is cut at the caret.
        if (hit.Y > 0.5f)
        {
            dc.Save();
            dc.ClipRect(new Rect(origin.X, origin.Y, rowWidth, hit.Y));
            layout.Paint(dc, origin);
            dc.Restore();
        }

        float caretRowHeight = MathF.Max(hit.Height, (float)_lineHeight);
        if (hit.X > 0.01f)
        {
            dc.Save();
            dc.ClipRect(new Rect(origin.X, origin.Y + hit.Y, hit.X, caretRowHeight));
            layout.Paint(dc, origin);
            dc.Restore();
        }

        return new Point(origin.X + hit.X, origin.Y + hit.Y);
    }

    private void EnsureLayouts(
        TextEngine engine,
        double innerWidth,
        IReadOnlyList<TypewriterTerminalLine> lines,
        string prompt,
        ArcDesignTokens tokens,
        int scriptHash,
        double fontSize,
        double lineSpacing)
    {
        int paletteHash = ComputePaletteHash(tokens);
        bool widthSame = (double.IsPositiveInfinity(innerWidth) && double.IsPositiveInfinity(_layoutWidth))
            || (double.IsFinite(innerWidth) && double.IsFinite(_layoutWidth) && Math.Abs(innerWidth - _layoutWidth) < 0.25);

        if (!_dirty
            && ReferenceEquals(_cachedEngine, engine)
            && widthSame
            && _cachedScriptHash == scriptHash
            && _cachedPaletteHash == paletteHash
            && string.Equals(_cachedPrompt, prompt, StringComparison.Ordinal)
            && Math.Abs(_cachedFontSize - fontSize) < 0.001
            && Math.Abs(_cachedLineSpacing - lineSpacing) < 0.001)
        {
            return;
        }

        _dirty = false;
        _cachedEngine = engine;
        _layoutWidth = innerWidth;
        _cachedScriptHash = scriptHash;
        _cachedPaletteHash = paletteHash;
        _cachedPrompt = prompt;
        _cachedFontSize = fontSize;
        _cachedLineSpacing = lineSpacing;

        _lines.Clear();
        _lineHeight = Math.Round(fontSize * lineSpacing);
        float fSize = (float)fontSize;
        LineHeight lh = AwAUI.Text.LineHeight.Pixels((float)_lineHeight);

        var cellStyle = new TextStyle
        {
            FontFamilies = s_monoFonts,
            FontSize = fSize,
            Color = tokens.Foreground,
            LineHeight = lh,
        };
        TextLayout cellLayout = engine.CreateLayout(
            "M",
            new ParagraphStyle { TextStyle = cellStyle, WhiteSpace = WhiteSpace.Pre, LineHeight = lh, MaxLines = 1 },
            float.PositiveInfinity);
        _cellWidth = cellLayout.Width > 0.5f ? cellLayout.Width : fontSize * 0.6;

        string promptBase = prompt ?? "$";
        string promptText = promptBase + " ";
        var promptStyle = new TextStyle
        {
            FontFamilies = s_monoFonts,
            FontSize = fSize,
            Color = tokens.Accent,
            LineHeight = lh,
        };
        _prompt = engine.CreateLayout(
            promptText,
            new ParagraphStyle { TextStyle = promptStyle, WhiteSpace = WhiteSpace.BreakSpaces, LineHeight = lh, MaxLines = 1 },
            float.PositiveInfinity);
        float promptCaretEnd = _prompt.GetCaretRect(new TextPosition(promptText.Length)).X;
        _promptWidth = Math.Max(_prompt.Width, promptCaretEnd);
        if (_promptWidth < _cellWidth * (promptBase.Length + 0.5))
        {
            _promptWidth = _prompt.Width + _cellWidth * 0.6;
        }

        double top = 0.0;
        for (int i = 0; i < lines.Count; i++)
        {
            TypewriterTerminalLine source = lines[i];
            bool isCommand = source.Kind == TypewriterTerminalLineKind.Command;
            Color defaultColor = isCommand ? tokens.Foreground : ColorOf(tokens, source.Tone);
            double max = double.IsFinite(innerWidth)
                ? Math.Max(_cellWidth, innerWidth - (isCommand ? _promptWidth : 0.0))
                : double.PositiveInfinity;

            (TextLayout layout, int plainLength) = BuildLineLayout(engine, source, defaultColor, tokens, fSize, lh, (float)max);
            double height = Math.Max(_lineHeight, layout.Height);
            _lines.Add(new ScreenLine(layout, top, height, layout.Width, plainLength, isCommand));
            top += height;
        }
    }

    private static (TextLayout Layout, int PlainLength) BuildLineLayout(
        TextEngine engine,
        TypewriterTerminalLine source,
        Color defaultColor,
        ArcDesignTokens tokens,
        float fontSize,
        LineHeight lineHeight,
        float maxWidth)
    {
        var baseStyle = new TextStyle
        {
            FontFamilies = s_monoFonts,
            FontSize = fontSize,
            Color = defaultColor,
            LineHeight = lineHeight,
        };
        var paraStyle = new ParagraphStyle
        {
            TextStyle = baseStyle,
            WhiteSpace = WhiteSpace.PreWrap,
            OverflowWrap = OverflowWrap.BreakWord,
            LineHeight = lineHeight,
        };

        if (source.Spans is { Count: > 0 } spans)
        {
            var builder = new ParagraphBuilder(paraStyle, engine);
            int totalLen = 0;
            for (int i = 0; i < spans.Count; i++)
            {
                TypewriterTerminalSpan span = spans[i];
                if (string.IsNullOrEmpty(span.Text)) continue;
                Color c = ColorOf(tokens, span.Tone);
                if (span.Dim)
                {
                    c = ArcSpecialParts.WithAlpha(c, c.A * 0.65f);
                }
                var spanStyle = new TextStyle
                {
                    FontFamilies = s_monoFonts,
                    FontSize = fontSize,
                    FontWeight = span.Bold ? FontWeight.SemiBold : FontWeight.Normal,
                    Color = c,
                    LineHeight = lineHeight,
                };
                builder.PushStyle(spanStyle);
                builder.AddText(span.Text);
                builder.Pop();
                totalLen += span.Text.Length;
            }
            if (totalLen == 0)
            {
                builder.AddText(" ");
            }
            TextLayout spanLayout = builder.Build();
            spanLayout.Layout(maxWidth);
            return (spanLayout, totalLen);
        }

        string raw = source.Text ?? string.Empty;
        if (raw.IndexOf('\x1b') >= 0)
        {
            return BuildAnsiLayout(engine, raw, paraStyle, defaultColor, tokens, fontSize, lineHeight, maxWidth);
        }

        TextLayout layout = engine.CreateLayout(raw.Length == 0 ? " " : raw, paraStyle, maxWidth);
        return (layout, raw.Length);
    }

    private static (TextLayout Layout, int PlainLength) BuildAnsiLayout(
        TextEngine engine,
        string raw,
        ParagraphStyle paraStyle,
        Color defaultColor,
        ArcDesignTokens tokens,
        float fontSize,
        LineHeight lineHeight,
        float maxWidth)
    {
        var builder = new ParagraphBuilder(paraStyle, engine);
        Color currentColor = defaultColor;
        bool bold = false;
        bool dim = false;
        int totalLen = 0;
        var segment = new StringBuilder();

        void Flush()
        {
            if (segment.Length == 0) return;
            Color c = dim ? ArcSpecialParts.WithAlpha(currentColor, currentColor.A * 0.65f) : currentColor;
            var style = new TextStyle
            {
                FontFamilies = s_monoFonts,
                FontSize = fontSize,
                FontWeight = bold ? FontWeight.SemiBold : FontWeight.Normal,
                Color = c,
                LineHeight = lineHeight,
            };
            builder.PushStyle(style);
            string text = segment.ToString();
            builder.AddText(text);
            builder.Pop();
            totalLen += text.Length;
            segment.Clear();
        }

        int i = 0;
        while (i < raw.Length)
        {
            if (raw[i] == '\x1b' && i + 1 < raw.Length && raw[i + 1] == '[')
            {
                int m = raw.IndexOf('m', i + 2);
                if (m > i + 1)
                {
                    Flush();
                    ApplyAnsiCodes(raw.AsSpan(i + 2, m - (i + 2)), defaultColor, tokens, ref currentColor, ref bold, ref dim);
                    i = m + 1;
                    continue;
                }
            }
            segment.Append(raw[i]);
            i++;
        }
        Flush();

        if (totalLen == 0)
        {
            builder.AddText(" ");
        }
        TextLayout ansiLayout = builder.Build();
        ansiLayout.Layout(maxWidth);
        return (ansiLayout, totalLen);
    }

    private static void ApplyAnsiCodes(
        ReadOnlySpan<char> codes,
        Color defaultColor,
        ArcDesignTokens tokens,
        ref Color color,
        ref bool bold,
        ref bool dim)
    {
        if (codes.IsEmpty)
        {
            color = defaultColor;
            bold = false;
            dim = false;
            return;
        }

        int start = 0;
        while (start <= codes.Length)
        {
            int sep = codes[start..].IndexOf(';');
            ReadOnlySpan<char> part = sep < 0 ? codes[start..] : codes.Slice(start, sep);
            if (int.TryParse(part, out int code))
            {
                switch (code)
                {
                    case 0:
                        color = defaultColor;
                        bold = false;
                        dim = false;
                        break;
                    case 1:
                        bold = true;
                        break;
                    case 2:
                        dim = true;
                        break;
                    case 22:
                        bold = false;
                        dim = false;
                        break;
                    case 30:
                    case 90:
                        color = tokens.TextMuted;
                        break;
                    case 31:
                    case 91:
                        color = tokens.Danger;
                        break;
                    case 32:
                    case 92:
                        color = tokens.Success;
                        break;
                    case 33:
                    case 93:
                        color = tokens.Warning;
                        break;
                    case 34:
                    case 36:
                    case 94:
                    case 96:
                        color = tokens.Accent;
                        break;
                    case 35:
                    case 95:
                        color = tokens.Series2;
                        break;
                    case 37:
                    case 39:
                    case 97:
                        color = defaultColor;
                        break;
                }
            }
            if (sep < 0) break;
            start += sep + 1;
        }
    }

    public static string StripAnsi(string? text)
    {
        if (string.IsNullOrEmpty(text)) return string.Empty;
        if (text.IndexOf('\x1b') < 0) return text;

        var sb = new StringBuilder(text.Length);
        int i = 0;
        while (i < text.Length)
        {
            if (text[i] == '\x1b' && i + 1 < text.Length && text[i + 1] == '[')
            {
                int m = text.IndexOf('m', i + 2);
                if (m > i + 1)
                {
                    i = m + 1;
                    continue;
                }
            }
            sb.Append(text[i]);
            i++;
        }
        return sb.ToString();
    }

    private static Color ColorOf(ArcDesignTokens tokens, TypewriterTerminalTone tone) => tone switch
    {
        TypewriterTerminalTone.Muted => tokens.TextMuted,
        TypewriterTerminalTone.Accent => tokens.Accent,
        TypewriterTerminalTone.Success => tokens.Success,
        TypewriterTerminalTone.Warning => tokens.Warning,
        TypewriterTerminalTone.Danger => tokens.Danger,
        _ => tokens.Foreground,
    };

    private static int ComputePaletteHash(ArcDesignTokens t)
    {
        var h = new HashCode();
        h.Add(t.IsDark);
        h.Add(t.Foreground);
        h.Add(t.TextMuted);
        h.Add(t.TextSecondary);
        h.Add(t.Accent);
        h.Add(t.Success);
        h.Add(t.Warning);
        h.Add(t.Danger);
        h.Add(t.Series2);
        return h.ToHashCode();
    }
}
