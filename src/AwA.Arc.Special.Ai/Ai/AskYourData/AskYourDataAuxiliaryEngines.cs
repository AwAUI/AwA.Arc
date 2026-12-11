using System;
using System.Collections.Generic;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Graphics.Text;
using AwAUI.Text;

namespace AwA.Arc.Special.Ai;

/// <summary>
/// Retained zero-DOM-rebuild crossfading single-line text label (1:1 port of <c>ArcContentSwap Mode="Label"</c>)
/// used for the SQL metadata line, stage title, and stage subtitle.
/// </summary>
internal sealed class AskYourDataLabelSwapEngine
{
    private static readonly string[] s_uiFonts = ["Inter", "SF Pro Text", "Segoe UI", "system-ui", "sans-serif"];

    private readonly float _fontSize;
    private readonly FontWeight _fontWeight;
    private readonly bool _isMuted;

    private string _current = string.Empty;
    private string? _leaving;
    private double _fade = 1.0;
    private bool _fading;

    public AskYourDataLabelSwapEngine(float fontSize, FontWeight fontWeight, bool isMuted)
    {
        _fontSize = fontSize;
        _fontWeight = fontWeight;
        _isMuted = isMuted;
    }

    public string Text => _current;
    public bool IsAnimating(ArcMotionLevel level) => level == ArcMotionLevel.Full && _fading;

    public void SetText(string? text, ArcMotionLevel level, bool animate)
    {
        string next = text ?? string.Empty;
        if (string.Equals(_current, next, StringComparison.Ordinal)) return;

        if (animate && level == ArcMotionLevel.Full && _current.Length > 0)
        {
            _leaving = _current;
            _current = next;
            _fade = 0.0;
            _fading = true;
        }
        else
        {
            _leaving = null;
            _current = next;
            _fade = 1.0;
            _fading = false;
        }
    }

    public bool Step(double dt, ArcMotionLevel level)
    {
        if (!_fading) return false;
        if (level != ArcMotionLevel.Full)
        {
            _leaving = null;
            _fade = 1.0;
            _fading = false;
            return true;
        }
        _fade = Math.Min(1.0, _fade + dt / AskYourDataToken.ViewFadeInSeconds);
        if (_fade >= 1.0)
        {
            _leaving = null;
            _fade = 1.0;
            _fading = false;
        }
        return true;
    }

    public Size Measure(TextEngine engine, ArcDesignTokens tokens, float availableWidth)
    {
        float lineH = MathF.Ceiling(_fontSize * 1.42f);
        if (float.IsFinite(availableWidth) && availableWidth > 1f)
        {
            return new Size(availableWidth, lineH);
        }
        if (_current.Length == 0) return new Size(0f, lineH);
        var layout = engine.CreateLayout(_current, BuildPara(tokens, 1f), float.PositiveInfinity);
        return new Size(MathF.Ceiling(layout.Width + 2f), lineH);
    }

    public void Paint(DrawingContext dc, Rect contentBox, TextEngine engine, ArcDesignTokens tokens)
    {
        if (contentBox.Width <= 1f || contentBox.Height <= 1f) return;

        dc.Save();
        dc.Translate(contentBox.X, contentBox.Y);
        dc.ClipRect(new Rect(0f, 0f, contentBox.Width, contentBox.Height));

        if (_fading && !string.IsNullOrEmpty(_leaving))
        {
            float outAlpha = (float)(1.0 - AskYourDataToken.EaseStandard(_fade));
            if (outAlpha > 0.01f)
            {
                var outLayout = engine.CreateLayout(_leaving, BuildPara(tokens, outAlpha), contentBox.Width);
                outLayout.Paint(dc, new Point(0f, (contentBox.Height - outLayout.Height) * 0.5f));
            }
        }

        if (_current.Length > 0)
        {
            float inAlpha = _fading ? (float)AskYourDataToken.EaseStandard(_fade) : 1f;
            if (inAlpha > 0.01f)
            {
                var inLayout = engine.CreateLayout(_current, BuildPara(tokens, inAlpha), contentBox.Width);
                inLayout.Paint(dc, new Point(0f, (contentBox.Height - inLayout.Height) * 0.5f));
            }
        }

        dc.Restore();
    }

    private ParagraphStyle BuildPara(ArcDesignTokens tokens, float alpha)
    {
        var baseColor = _isMuted ? tokens.TextMuted : tokens.Foreground;
        var color = alpha >= 0.995f ? baseColor : ArcSpecialAiParts.WithAlpha(baseColor, baseColor.A * alpha);
        return new ParagraphStyle
        {
            TextStyle = new TextStyle
            {
                FontFamilies = s_uiFonts,
                FontSize = _fontSize,
                FontWeight = _fontWeight,
                Color = color,
            },
            MaxLines = 1,
            WhiteSpace = WhiteSpace.NoWrap,
            Ellipsis = "…",
        };
    }
}

/// <summary>
/// Retained zero-DOM-rebuild wrapping legend renderer for <see cref="AskYourData"/>:
/// 8×8 rounded swatch + series label + optional tabular Sum or Last value.
/// </summary>
internal sealed class AskYourDataLegendEngine
{
    private static readonly string[] s_uiFonts = ["Inter", "SF Pro Text", "Segoe UI", "system-ui", "sans-serif"];
    private static readonly FontFeature[] s_tabular = [new FontFeature("tnum", 1)];

    private AskYourDataResult? _result;

    public void SetResult(AskYourDataResult? result)
    {
        _result = result is { HasData: true } r ? r : null;
    }

    public Size Measure(TextEngine engine, ArcDesignTokens tokens, float availableWidth)
    {
        if (_result is not { HasData: true } result) return new Size(0f, 0f);
        float maxW = float.IsFinite(availableWidth) && availableWidth > 40f ? availableWidth : 560f;
        var format = result.FormatValue ?? AskYourDataFormat.Value;

        var labelPara = LabelPara(tokens);
        var valPara = ValuePara(tokens);

        float x = 0f;
        int rows = 1;
        for (int s = 0; s < result.Series.Count; s++)
        {
            var sr = result.Series[s];
            float entryW = 8f + 6f + engine.CreateLayout(sr.Label, labelPara, float.PositiveInfinity).Width;
            if (AskYourDataFormat.LegendNumber(result, sr) is { } num)
            {
                entryW += 6f + engine.CreateLayout(format(num), valPara, float.PositiveInfinity).Width;
            }
            if (x > 0f && x + entryW > maxW)
            {
                rows++;
                x = entryW + AskYourDataToken.LegendGap;
            }
            else
            {
                x += entryW + AskYourDataToken.LegendGap;
            }
        }
        return new Size(maxW, rows * 20f + Math.Max(0, rows - 1) * 6f);
    }

    public void Paint(DrawingContext dc, Rect contentBox, TextEngine engine, ArcDesignTokens tokens)
    {
        if (_result is not { HasData: true } result || contentBox.Width <= 1f || contentBox.Height <= 1f) return;

        var format = result.FormatValue ?? AskYourDataFormat.Value;
        var labelPara = LabelPara(tokens);
        var valPara = ValuePara(tokens);

        dc.Save();
        dc.Translate(contentBox.X, contentBox.Y);

        float x = 0f;
        float y = 0f;
        float maxW = contentBox.Width;

        for (int s = 0; s < result.Series.Count; s++)
        {
            var sr = result.Series[s];
            var lblLayout = engine.CreateLayout(sr.Label, labelPara, float.PositiveInfinity);
            TextLayout? valLayout = AskYourDataFormat.LegendNumber(result, sr) is { } num
                ? engine.CreateLayout(format(num), valPara, float.PositiveInfinity)
                : null;

            float entryW = 8f + 6f + lblLayout.Width + (valLayout is not null ? 6f + valLayout.Width : 0f);
            if (x > 0f && x + entryW > maxW)
            {
                x = 0f;
                y += 26f;
            }

            var col = ArcSpecialAiParts.SeriesColor(tokens, s, sr.Color);
            dc.FillRoundRect(new RoundRect(new Rect(x, y + 6f, 8f, 8f), 2f), col);
            float cx = x + 14f;
            lblLayout.Paint(dc, new Point(cx, y + (20f - lblLayout.Height) * 0.5f));
            cx += lblLayout.Width;

            if (valLayout is not null)
            {
                cx += 6f;
                valLayout.Paint(dc, new Point(cx, y + (20f - valLayout.Height) * 0.5f));
            }

            x += entryW + AskYourDataToken.LegendGap;
        }

        dc.Restore();
    }

    private static ParagraphStyle LabelPara(ArcDesignTokens tokens) => new()
    {
        TextStyle = new TextStyle
        {
            FontFamilies = s_uiFonts,
            FontSize = 12f,
            FontWeight = FontWeight.Normal,
            Color = tokens.TextSecondary,
        },
        MaxLines = 1,
        WhiteSpace = WhiteSpace.NoWrap,
    };

    private static ParagraphStyle ValuePara(ArcDesignTokens tokens) => new()
    {
        TextStyle = new TextStyle
        {
            FontFamilies = s_uiFonts,
            FontSize = 12f,
            FontWeight = FontWeight.Medium,
            Color = tokens.Foreground,
            Features = s_tabular,
        },
        MaxLines = 1,
        WhiteSpace = WhiteSpace.NoWrap,
    };
}

/// <summary>
/// Retained zero-DOM-rebuild tabular view renderer for <see cref="AskYourData"/>
/// (1:1 port of official <c>TKCode.Arc.AskYourDataTable</c>):
/// header row, category column, one right-aligned tabular column per series, optional Total column when stacked,
/// and 1 px Border / BorderSubtle hairlines over 30 px rows.
/// </summary>
internal sealed class AskYourDataTableEngine
{
    private static readonly string[] s_uiFonts = ["Inter", "SF Pro Text", "Segoe UI", "system-ui", "sans-serif"];
    private static readonly FontFeature[] s_tabular = [new FontFeature("tnum", 1)];
    private const float RowHeight = 30f;

    private AskYourDataResult? _result;
    private AskYourDataLabels _labels = AskYourDataLabels.Default;
    private float _scrollY;

    public int PaintCount { get; private set; }

    public void Configure(AskYourDataResult? result, AskYourDataLabels labels)
    {
        _result = result is { HasData: true } r ? r : null;
        _labels = labels ?? AskYourDataLabels.Default;
        _scrollY = 0f;
    }

    public bool ScrollBy(float deltaY, float viewportHeight)
    {
        if (_result is not { HasData: true } result) return false;
        float contentH = (result.Categories.Count + 1) * RowHeight;
        float maxScroll = MathF.Max(0f, contentH - viewportHeight);
        float next = Math.Clamp(_scrollY + deltaY, 0f, maxScroll);
        bool changed = MathF.Abs(next - _scrollY) > 0.25f;
        _scrollY = next;
        return changed;
    }

    public void Paint(DrawingContext dc, Rect contentBox, TextEngine engine, ArcDesignTokens tokens)
    {
        PaintCount++;
        float w = contentBox.Width;
        float h = contentBox.Height;
        if (_result is not { HasData: true } result || w <= 1f || h <= 1f) return;

        var format = result.FormatValue ?? AskYourDataFormat.Value;
        bool hasTotal = result.Stacked && result.Series.Count > 1;
        int numCols = result.Series.Count + (hasTotal ? 1 : 0);
        float numColW = MathF.Max(64f, MathF.Min(110f, (w - 80f) / Math.Max(1, numCols)));
        float catColW = MathF.Max(72f, w - numColW * numCols);

        var headerPara = MakePara(tokens.TextMuted, FontWeight.Medium, tabular: false);
        var headerNumPara = MakePara(tokens.TextMuted, FontWeight.Medium, tabular: true);
        var catPara = MakePara(tokens.TextSecondary, FontWeight.Normal, tabular: false);
        var valPara = MakePara(tokens.Foreground, FontWeight.Normal, tabular: true);
        var totalPara = MakePara(tokens.Foreground, FontWeight.Medium, tabular: true);

        dc.Save();
        dc.Translate(contentBox.X, contentBox.Y);
        dc.ClipRect(new Rect(0f, 0f, w, h));

        var borderStroke = new Stroke(1f);

        // Header row (sticky at top)
        string catHeader = result.CategoryLabel ?? _labels.Category;
        DrawCellLeft(dc, engine, catHeader, headerPara, 2f, 0f, catColW - 4f, RowHeight);
        for (int s = 0; s < result.Series.Count; s++)
        {
            float colX = catColW + s * numColW;
            DrawCellRight(dc, engine, result.Series[s].Label, headerNumPara, colX, 0f, numColW - 4f, RowHeight);
        }
        if (hasTotal)
        {
            float colX = catColW + result.Series.Count * numColW;
            DrawCellRight(dc, engine, _labels.Total, headerNumPara, colX, 0f, numColW - 4f, RowHeight);
        }
        dc.DrawLine(new Point(0f, RowHeight - 0.5f), new Point(w, RowHeight - 0.5f), tokens.Border, borderStroke);

        // Data rows (clipped below header)
        dc.Save();
        dc.ClipRect(new Rect(0f, RowHeight, w, MathF.Max(0f, h - RowHeight)));
        for (int i = 0; i < result.Categories.Count; i++)
        {
            float y = RowHeight + i * RowHeight - _scrollY;
            if (y + RowHeight < RowHeight || y > h) continue;

            DrawCellLeft(dc, engine, result.Categories[i], catPara, 2f, y, catColW - 4f, RowHeight);
            for (int s = 0; s < result.Series.Count; s++)
            {
                float colX = catColW + s * numColW;
                string v = format(AskYourDataFormat.ValueAt(result.Series[s], i));
                DrawCellRight(dc, engine, v, valPara, colX, y, numColW - 4f, RowHeight);
            }
            if (hasTotal)
            {
                float colX = catColW + result.Series.Count * numColW;
                string tot = format(AskYourDataFormat.TotalAt(result, i));
                DrawCellRight(dc, engine, tot, totalPara, colX, y, numColW - 4f, RowHeight);
            }
            dc.DrawLine(new Point(0f, y + RowHeight - 0.5f), new Point(w, y + RowHeight - 0.5f), tokens.BorderSubtle, borderStroke);
        }
        dc.Restore();

        dc.Restore();
    }

    private static void DrawCellLeft(DrawingContext dc, TextEngine engine, string text, ParagraphStyle para, float x, float y, float maxW, float rowH)
    {
        var layout = engine.CreateLayout(text, para, MathF.Max(16f, maxW));
        layout.Paint(dc, new Point(x, y + (rowH - layout.Height) * 0.5f));
    }

    private static void DrawCellRight(DrawingContext dc, TextEngine engine, string text, ParagraphStyle para, float x, float y, float colW, float rowH)
    {
        var layout = engine.CreateLayout(text, para, MathF.Max(16f, colW));
        float rx = x + MathF.Max(0f, colW - layout.Width);
        layout.Paint(dc, new Point(rx, y + (rowH - layout.Height) * 0.5f));
    }

    private static ParagraphStyle MakePara(Color color, FontWeight weight, bool tabular) => new()
    {
        TextStyle = new TextStyle
        {
            FontFamilies = s_uiFonts,
            FontSize = 12f,
            FontWeight = weight,
            Color = color,
            Features = tabular ? s_tabular : null,
        },
        MaxLines = 1,
        WhiteSpace = WhiteSpace.NoWrap,
        Ellipsis = "…",
    };
}
