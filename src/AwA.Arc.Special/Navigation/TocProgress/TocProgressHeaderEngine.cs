using System;
using System.Collections.Generic;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Graphics.Text;
using AwAUI.Text;

namespace AwA.Arc.Special;

/// <summary>
/// Zero-DOM-rebuild <see cref="DrawingSurface"/> painter for <see cref="TocProgress"/>'s animated
/// chrome: the header right-slot rolling time-left / Finished check badge / mono percentage,
/// the compact button's 20px progress ring, and the compact button's smooth section label swap.
/// </summary>
internal sealed class TocProgressHeaderEngine
{
    private static readonly string[] s_bodyFonts = ["Geist", "Inter", "SF Pro Text", "Segoe UI", "system-ui", "sans-serif"];
    private static readonly string[] s_monoFonts = ["Geist Mono", "SF Mono", "Menlo", "Consolas", "ui-monospace", "monospace"];
    private static readonly FontFeature[] s_tabularFeatures = [new FontFeature("tnum", 1)];
    private static readonly Stroke s_ringStroke = new(TocProgressTokens.CompactRingThickness, StrokeCap.Round, StrokeJoin.Round);
    private static readonly Stroke s_checkStroke = new(2.0f, StrokeCap.Round, StrokeJoin.Round);

    private readonly Dictionary<(string Text, bool Mono, FontWeight Weight, float Size, float MaxWidth), TextLayout> _layoutCache = new();
    private TextEngine? _cachedEngine;

    // Time-left / Finished / Percent P3 roll state
    private string _headerText = "";
    private string? _prevHeaderText;
    private bool _headerFinished;
    private bool _prevHeaderFinished;
    private bool _headerMono;
    private int _rollDirection = 1;
    private double _rollElapsed = TocProgressTokens.RollDurationSec;
    private bool _rollActive;

    // Compact label swap state (ArcContentSwap Mode="Label")
    private string _compactLabel = "";
    private string? _prevCompactLabel;
    private double _labelElapsed = TocProgressTokens.LabelSwapEnterSec;
    private bool _labelActive;

    public string HeaderText => _headerText;
    public bool IsFinished => _headerFinished;
    public string CompactLabel => _compactLabel;
    public bool IsAnimating => _rollActive || _labelActive;

    /// <summary>Updates the header right-slot readout (time left, Finished, or percentage).</summary>
    public bool SetHeader(string text, bool isFinished, bool isMono, int direction, ArcMotionLevel motion)
    {
        if (string.Equals(text, _headerText, StringComparison.Ordinal)
            && isFinished == _headerFinished
            && isMono == _headerMono)
        {
            return false;
        }

        bool hadPrevious = _headerText.Length > 0;
        _prevHeaderText = hadPrevious ? _headerText : null;
        _prevHeaderFinished = _headerFinished;
        _headerText = text;
        _headerFinished = isFinished;
        _headerMono = isMono;
        _rollDirection = direction < 0 ? -1 : 1;

        if (hadPrevious && motion != ArcMotionLevel.Off)
        {
            _rollElapsed = 0.0;
            _rollActive = true;
            return true;
        }

        _rollElapsed = TocProgressTokens.RollDurationSec;
        _rollActive = false;
        _prevHeaderText = null;
        return false;
    }

    /// <summary>Updates the compact button's active section label with Arc's Label swap animation.</summary>
    public bool SetCompactLabel(string text, ArcMotionLevel motion)
    {
        if (string.Equals(text, _compactLabel, StringComparison.Ordinal))
        {
            return false;
        }

        bool hadPrevious = _compactLabel.Length > 0;
        _prevCompactLabel = hadPrevious ? _compactLabel : null;
        _compactLabel = text;

        if (hadPrevious && motion != ArcMotionLevel.Off)
        {
            _labelElapsed = 0.0;
            _labelActive = true;
            return true;
        }

        _labelElapsed = TocProgressTokens.LabelSwapEnterSec;
        _labelActive = false;
        _prevCompactLabel = null;
        return false;
    }

    /// <summary>Advances roll &amp; label swap timelines. Returns true while still animating.</summary>
    public bool Step(double dtSec)
    {
        bool moving = false;
        if (_rollActive)
        {
            _rollElapsed += dtSec;
            if (_rollElapsed >= TocProgressTokens.RollDurationSec)
            {
                _rollElapsed = TocProgressTokens.RollDurationSec;
                _rollActive = false;
                _prevHeaderText = null;
            }
            else
            {
                moving = true;
            }
        }
        if (_labelActive)
        {
            _labelElapsed += dtSec;
            if (_labelElapsed >= TocProgressTokens.LabelSwapEnterSec)
            {
                _labelElapsed = TocProgressTokens.LabelSwapEnterSec;
                _labelActive = false;
                _prevCompactLabel = null;
            }
            else
            {
                moving = true;
            }
        }
        return moving;
    }

    /// <summary>Paints the right-aligned header meta slot (rolling minutes left, Finished check badge, or mono %).</summary>
    public void PaintHeaderMeta(DrawingContext dc, TextEngine engine, Rect rect, ArcDesignTokens tokens, ArcMotionLevel motion)
    {
        if (_headerText.Length == 0)
        {
            return;
        }

        EnsureEngine(engine);

        float fontSize = (float)tokens.TypeXS;
        double progress = _rollActive ? Math.Clamp(_rollElapsed / TocProgressTokens.RollDurationSec, 0.0, 1.0) : 1.0;
        double eased = TocProgressTokens.EaseStandard(progress);
        float travel = motion == ArcMotionLevel.Full ? TocProgressTokens.RollTravelPx : 0f;

        dc.Save();
        dc.ClipRect(new Rect(rect.Left - 2f, rect.Top - 2f, rect.Width + 4f, rect.Height + 4f));

        if (_rollActive && _prevHeaderText is { Length: > 0 } prevText)
        {
            float outAlpha = (float)Math.Clamp(1.0 - eased, 0.0, 1.0);
            if (outAlpha > 0.01f)
            {
                float dyOut = -(float)(_rollDirection * travel * eased);
                PaintHeaderContent(dc, engine, rect, prevText, _prevHeaderFinished, _headerMono, fontSize, dyOut, outAlpha, tokens);
            }
        }

        float inAlpha = _rollActive ? (float)Math.Clamp(eased, 0.0, 1.0) : 1.0f;
        float dyIn = _rollActive ? (float)(_rollDirection * travel * (1.0 - eased)) : 0f;
        PaintHeaderContent(dc, engine, rect, _headerText, _headerFinished, _headerMono, fontSize, dyIn, inAlpha, tokens);

        dc.Restore();
    }

    private void PaintHeaderContent(
        DrawingContext dc,
        TextEngine engine,
        Rect rect,
        string text,
        bool finished,
        bool mono,
        float fontSize,
        float offsetY,
        float alpha,
        ArcDesignTokens tokens)
    {
        var layout = GetLayout(engine, text, mono && !finished, FontWeight.Normal, fontSize, MathF.Max(20f, rect.Width));
        float checkSpace = finished ? (TocProgressTokens.CheckSize + TocProgressTokens.TimeGap) : 0f;
        float totalW = checkSpace + layout.Width;
        float startX = rect.Right - totalW;
        float textY = rect.Top + (rect.Height - layout.Height) * 0.5f + offsetY;

        if (finished)
        {
            float cy = rect.Top + rect.Height * 0.5f + offsetY;
            PaintCheckGlyph(dc, startX, cy - TocProgressTokens.CheckSize * 0.5f, TocProgressTokens.CheckSize,
                ArcSpecialParts.WithAlpha(tokens.Success, tokens.Success.A * alpha));
            Color textColor = ArcSpecialParts.WithAlpha(tokens.TextSecondary, tokens.TextSecondary.A * alpha);
            layout.Paint(dc, new Point(startX + checkSpace, textY), new Paint(textColor));
        }
        else
        {
            Color textColor = ArcSpecialParts.WithAlpha(tokens.TextMuted, tokens.TextMuted.A * alpha);
            layout.Paint(dc, new Point(startX, textY), new Paint(textColor));
        }
    }

    /// <summary>Paints a crisp Lucide Check glyph (M20 6 9 17l-5-5 in 24x24 viewBox).</summary>
    private static void PaintCheckGlyph(DrawingContext dc, float x, float y, float size, Color color)
    {
        float s = size / 24f;
        var pb = new PathBuilder();
        pb.MoveTo(x + 20f * s, y + 6f * s);
        pb.LineTo(x + 9f * s, y + 17f * s);
        pb.LineTo(x + 4f * s, y + 12f * s);
        dc.StrokePath(pb.ToPath(), color, s_checkStroke);
    }

    /// <summary>Paints the 20x20 compact progress ring with 2.5px round-cap stroke.</summary>
    public static void PaintCompactRing(DrawingContext dc, Rect rect, double progress, ArcDesignTokens tokens)
    {
        float cx = rect.Left + rect.Width * 0.5f;
        float cy = rect.Top + rect.Height * 0.5f;
        float radius = MathF.Max(1f, MathF.Min(rect.Width, rect.Height) * 0.5f - TocProgressTokens.CompactRingThickness * 0.5f);

        ArcSpecialParts.StrokeCircle(dc, cx, cy, radius, tokens.BorderSubtle, s_ringStroke);

        double clamped = Math.Clamp(progress, 0.0, 1.0);
        if (clamped > 0.005)
        {
            var arc = ArcSpecialParts.BuildArcPath(cx, cy, radius, -Math.PI * 0.5, Math.PI * 2.0 * clamped, 40);
            dc.StrokePath(arc, tokens.Accent, s_ringStroke);
        }
    }

    /// <summary>Paints the compact button's active section label with Arc's Label swap (100ms exit, 160ms enter + 2px rise).</summary>
    public void PaintCompactLabel(DrawingContext dc, TextEngine engine, Rect rect, ArcDesignTokens tokens, ArcMotionLevel motion)
    {
        if (_compactLabel.Length == 0)
        {
            return;
        }

        EnsureEngine(engine);

        float maxW = MathF.Max(20f, rect.Width);
        dc.Save();
        dc.ClipRect(new Rect(rect.Left - 1f, rect.Top - 2f, rect.Width + 2f, rect.Height + 4f));

        if (_labelActive && _prevCompactLabel is { Length: > 0 } prev)
        {
            double exitP = Math.Clamp(_labelElapsed / TocProgressTokens.LabelSwapExitSec, 0.0, 1.0);
            float outAlpha = (float)(1.0 - exitP);
            if (outAlpha > 0.01f)
            {
                var prevLayout = GetLayout(engine, prev, false, FontWeight.Medium, TocProgressTokens.RowFontSize, maxW);
                float py = rect.Top + (rect.Height - prevLayout.Height) * 0.5f;
                prevLayout.Paint(dc, new Point(rect.Left, py), new Paint(ArcSpecialParts.WithAlpha(tokens.Foreground, tokens.Foreground.A * outAlpha)));
            }
        }

        double enterP = _labelActive ? Math.Clamp(_labelElapsed / TocProgressTokens.LabelSwapEnterSec, 0.0, 1.0) : 1.0;
        double enterEased = TocProgressTokens.EaseStandard(enterP);
        float inAlpha = _labelActive ? (float)enterEased : 1.0f;
        float dy = _labelActive && motion == ArcMotionLevel.Full
            ? (float)(TocProgressTokens.LabelSwapEnterOffsetPx * (1.0 - enterEased))
            : 0f;

        var curLayout = GetLayout(engine, _compactLabel, false, FontWeight.Medium, TocProgressTokens.RowFontSize, maxW);
        float cy = rect.Top + (rect.Height - curLayout.Height) * 0.5f + dy;
        curLayout.Paint(dc, new Point(rect.Left, cy), new Paint(ArcSpecialParts.WithAlpha(tokens.Foreground, tokens.Foreground.A * inAlpha)));

        dc.Restore();
    }

    private void EnsureEngine(TextEngine engine)
    {
        if (ReferenceEquals(_cachedEngine, engine))
        {
            return;
        }
        _cachedEngine = engine;
        _layoutCache.Clear();
    }

    private TextLayout GetLayout(TextEngine engine, string text, bool mono, FontWeight weight, float fontSize, float maxWidth)
    {
        float bucketWidth = float.IsInfinity(maxWidth) ? float.PositiveInfinity : MathF.Ceiling(maxWidth);
        var key = (text, mono, weight, fontSize, bucketWidth);
        if (_layoutCache.TryGetValue(key, out var cached))
        {
            return cached;
        }
        if (_layoutCache.Count > 192)
        {
            _layoutCache.Clear();
        }

        var style = new TextStyle
        {
            FontFamilies = mono ? s_monoFonts : s_bodyFonts,
            FontSize = fontSize,
            FontWeight = weight,
            LetterSpacing = mono ? 0f : TocProgressTokens.RowLetterSpacing,
            Color = Color.Black,
            Features = s_tabularFeatures,
        };
        var para = new ParagraphStyle
        {
            TextStyle = style,
            MaxLines = 1,
            Ellipsis = "\u2026",
            WhiteSpace = WhiteSpace.NoWrap,
        };
        var layout = engine.CreateLayout(text, para, bucketWidth);
        _layoutCache[key] = layout;
        return layout;
    }
}
