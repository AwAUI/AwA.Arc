using System;
using System.Collections.Generic;
using AwA.Arc.Motion;
using AwAUI;
using AwAUI.Css;
using AwAUI.Graphics;
using AwAUI.Graphics.Text;
using AwAUI.Text;

namespace AwA.Arc;

/// <summary>Heading level of a text effect; H1–H3 set <c>role="heading"</c> and <c>aria-level</c> 1–3 (1:1 TKCode.Arc).</summary>
public enum TextLevel
{
    H1 = 0,
    H2 = 1,
    H3 = 2,

    /// <summary>A paragraph: body type, 1.4 leading, and softer 4px blur.</summary>
    Paragraph = 3,
}

/// <summary>Granularity of staggered entrance units in <see cref="TextReveal"/>.</summary>
public enum TextRevealUnit
{
    /// <summary>Staggered word-by-word reveal (official TKCode.Arc default).</summary>
    Word = 0,

    /// <summary>Staggered character-by-character reveal with exact kerning offsets.</summary>
    Character = 1,
}

/// <summary>
/// High-performance balanced word/character layout &amp; staggered reveal engine for <see cref="TextReveal"/>,
/// ported 1:1 from official <c>TKCode.Arc/TextEffects/_Shared/TextEffectsWordLayout.cs</c>,
/// <c>TextEffectsShared.cs</c>, <c>TextReveal.cs</c>, and <c>TextRevealToken.cs</c>.
/// </summary>
internal sealed class TextRevealEngine
{
    internal static readonly TimeSpan FrameInterval = TimeSpan.FromMilliseconds(16);
    internal const double MaxFrameDt = 0.05;

    // 1:1 TKCode.Arc constants
    internal const double DefaultRiseSeconds = 0.76;
    internal const double DefaultFadeSeconds = 0.44;
    internal const double DefaultFocusSeconds = 0.58;
    internal const double RiseEm = 0.62;
    internal const double DefaultLineLengthChars = 24.0;
    internal const double DefaultHeadingLeading = 1.1;
    internal const double DefaultParagraphLeading = 1.4;
    internal const double DefaultHeadingTracking = -0.03;
    internal const double DefaultParagraphTracking = -0.01;
    internal const double DefaultHeadingBlurRadius = 8.0;
    internal const double DefaultParagraphBlurRadius = 4.0;

    internal sealed class WordItem
    {
        public required string Text { get; init; }
        public required TextLayout Layout { get; init; }
        public float Width { get; init; }
        public int WordIndex { get; init; }
        public int FirstUnitIndex { get; init; }
        public int ForcedLine { get; init; }
        public bool IsGlued { get; init; }
        public int Line { get; set; }
        public float X { get; set; }
        public float Y { get; set; }
        public TextLayout[]? Letters { get; set; }
        public float[]? LetterX { get; set; }
        public float[]? LetterWidth { get; set; }
    }

    private double[] _delays = Array.Empty<double>();
    private double _elapsed;
    private double _totalDuration;
    private double _lastUnitDelay;
    private bool _waiting;
    private bool _playing;
    private bool _fullMotion = true;
    private double _riseSeconds = DefaultRiseSeconds;
    private double _fadeSeconds = DefaultFadeSeconds;
    private double _focusSeconds = DefaultFocusSeconds;
    private bool _hasInitialized;

    internal bool IsRevealing => _playing;
    internal bool IsWaiting => _waiting;
    internal bool IsFullMotion => _fullMotion;
    internal double Elapsed => _elapsed;
    internal double TotalDuration => _totalDuration;
    internal double LastUnitDelay => _lastUnitDelay;
    internal int UnitCount => _delays.Length;
    internal double[] Delays => _delays;
    internal double RiseSeconds => _riseSeconds;
    internal double FadeSeconds => _fadeSeconds;
    internal double FocusSeconds => _focusSeconds;

    /// <summary>How many units have started appearing (<c>elapsed &gt; delay[i]</c>, or all when settled).</summary>
    internal int VisibleUnitCount
    {
        get
        {
            if (_waiting) return 0;
            if (!_playing) return _delays.Length;
            int count = 0;
            for (int i = 0; i < _delays.Length; i++)
            {
                if (_elapsed > _delays[i])
                {
                    count++;
                }
            }
            return count;
        }
    }

    /// <summary>True once every unit has begun revealing (used to release the sr-only hidden marker).</summary>
    internal bool AllUnitsStarted => !_waiting && (!_playing || _delays.Length == 0 || _elapsed > _lastUnitDelay);

    // ---- 1:1 TKCode.Arc Tokenization, Balancing & Stagger Math --------------------------------

    /// <summary>
    /// Splits on <c>\n</c> (forced lines) and spaces (words), dropping empty words; CJK runs split per character
    /// while keeping opening punctuation with the following character and closing punctuation with the preceding one.
    /// </summary>
    internal static List<string[]> Split(string text)
    {
        var tokenized = Tokenize(text);
        var result = new List<string[]>(tokenized.Count);
        for (int i = 0; i < tokenized.Count; i++)
        {
            var src = tokenized[i];
            var dst = new string[src.Length];
            for (int j = 0; j < src.Length; j++)
            {
                dst[j] = src[j].Text;
            }
            result.Add(dst);
        }
        return result;
    }

    /// <summary>
    /// Tokenizes forced lines into <c>(Text, IsGlued)</c> tuples (exact 1:1 port of
    /// <c>TKCode.Arc.TextEffectsWordLayout.Tokenize</c>).
    /// </summary>
    internal static List<(string Text, bool IsGlued)[]> Tokenize(string text)
    {
        var lines = new List<(string, bool)[]>();
        if (string.IsNullOrEmpty(text))
        {
            return lines;
        }

        string normalized = text.Replace("\r\n", "\n", StringComparison.Ordinal);
        string[] rawLines = normalized.Split('\n');
        for (int li = 0; li < rawLines.Length; li++)
        {
            string line = rawLines[li];
            var tokens = new List<(string, bool)>();
            string[] parts = line.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            for (int pi = 0; pi < parts.Length; pi++)
            {
                string part = parts[pi];
                int start = 0;
                bool isFirst = true;
                for (int i = 1; i <= part.Length; i++)
                {
                    if (i < part.Length && !BreaksBefore(part, i))
                    {
                        continue;
                    }
                    tokens.Add((part.Substring(start, i - start), !isFirst));
                    isFirst = false;
                    start = i;
                }
            }
            lines.Add(tokens.ToArray());
        }
        return lines;
    }

    private static bool BreaksBefore(string part, int index)
    {
        char previous = part[index - 1];
        char next = part[index];
        if (char.IsSurrogate(next) || IsOpeningPunctuation(previous) || IsClosingPunctuation(next))
        {
            return false;
        }
        return IsCjk(previous) || IsCjk(next);
    }

    private static bool IsCjk(char c) =>
        c is >= '\u3000' and <= '\u30FF'
            or >= '\u3400' and <= '\u4DBF'
            or >= '\u4E00' and <= '\u9FFF'
            or >= '\uAC00' and <= '\uD7AF'
            or >= '\uF900' and <= '\uFAFF'
            or >= '\uFF00' and <= '\uFFEF';

    private static bool IsOpeningPunctuation(char c) => "（《〈「『【〔［｛“‘".IndexOf(c) >= 0;

    private static bool IsClosingPunctuation(char c) => "，。、！？；：）》〉」』】〕］｝”’…·".IndexOf(c) >= 0;

    /// <summary>Lines at <paramref name="width"/> with greedy wrapping (1:1 TKCode.Arc).</summary>
    internal static int CountLines(IReadOnlyList<double> widths, double space, double width, IReadOnlyList<bool>? glued = null)
    {
        int lines = 1;
        double x = 0.0;
        bool first = true;
        for (int i = 0; i < widths.Count; i++)
        {
            double w = widths[i];
            double gap = glued is not null && glued[i] ? 0.0 : space;
            if (!first && x + gap + w > width + 0.5)
            {
                lines++;
                x = 0.0;
                first = true;
            }
            x += (first ? 0.0 : gap) + w;
            first = false;
        }
        return lines;
    }

    /// <summary>Narrowest width that preserves the greedy line count so lines fill evenly (1:1 TKCode.Arc).</summary>
    internal static double BalanceWidths(IReadOnlyList<double> widths, double space, double maxWidth, IReadOnlyList<bool>? glued = null)
    {
        int target = CountLines(widths, space, maxWidth, glued);
        if (target <= 1)
        {
            return maxWidth;
        }
        double lo = 0.0;
        for (int i = 0; i < widths.Count; i++)
        {
            if (widths[i] > lo) lo = widths[i];
        }
        double hi = maxWidth;
        for (int i = 0; i < 14 && hi - lo > 0.5; i++)
        {
            double mid = (lo + hi) * 0.5;
            if (CountLines(widths, space, mid, glued) <= target)
            {
                hi = mid;
            }
            else
            {
                lo = mid;
            }
        }
        return hi;
    }

    /// <summary>Per-unit stagger step, shortened so total stagger stays under <paramref name="maxTotalStaggerSeconds"/> (default 0.48s).</summary>
    internal static double StepFor(int unitCount, double baseStepSeconds = 0.04, double maxTotalStaggerSeconds = 0.48)
    {
        double clampedBase = Math.Max(0.004, baseStepSeconds);
        if (maxTotalStaggerSeconds <= 0.0 || double.IsInfinity(maxTotalStaggerSeconds))
        {
            return clampedBase;
        }
        return Math.Min(clampedBase, maxTotalStaggerSeconds / Math.Max(unitCount, 1));
    }

    /// <summary>
    /// Computes per-unit reveal delays: <c>delay + position × step + forcedLine × step</c> (1:1 TKCode.Arc).
    /// </summary>
    internal static double[] ComputeDelays(
        string text,
        double delaySeconds = 0.0,
        double? baseStepSeconds = null,
        TextRevealUnit unit = TextRevealUnit.Word,
        bool capTotalStagger = true)
    {
        var lines = Split(text);
        int count = 0;
        if (unit == TextRevealUnit.Word)
        {
            for (int l = 0; l < lines.Count; l++) count += lines[l].Length;
        }
        else
        {
            for (int l = 0; l < lines.Count; l++)
            {
                var line = lines[l];
                for (int w = 0; w < line.Length; w++) count += line[w].Length;
            }
        }

        if (count == 0)
        {
            return Array.Empty<double>();
        }

        double defaultBase = unit == TextRevealUnit.Character
            ? ArcMotionPresets.StaggerChar.TotalSeconds
            : ArcMotionPresets.StaggerWord.TotalSeconds;
        double baseStep = baseStepSeconds ?? defaultBase;
        double cap = capTotalStagger ? ArcMotionPresets.Considered.TotalSeconds : double.PositiveInfinity;
        double step = StepFor(count, baseStep, cap);

        var delays = new double[count];
        int position = 0;
        for (int lineIdx = 0; lineIdx < lines.Count; lineIdx++)
        {
            var line = lines[lineIdx];
            for (int w = 0; w < line.Length; w++)
            {
                if (unit == TextRevealUnit.Word)
                {
                    delays[position] = delaySeconds + position * step + lineIdx * step;
                    position++;
                }
                else
                {
                    int len = line[w].Length;
                    for (int c = 0; c < len; c++)
                    {
                        delays[position] = delaySeconds + position * step + lineIdx * step;
                        position++;
                    }
                }
            }
        }
        return delays;
    }

    // ---- Playback Lifecycle -------------------------------------------------------------------

    internal void SyncAndPlay(
        string text,
        bool isTriggered,
        ArcMotionLevel motion,
        double delaySeconds,
        double? baseStepSeconds,
        TextRevealUnit unit,
        bool capTotalStagger,
        double riseSeconds,
        double fadeSeconds,
        double focusSeconds)
    {
        _hasInitialized = true;
        _riseSeconds = Math.Max(0.05, riseSeconds);
        _fadeSeconds = Math.Max(0.05, fadeSeconds);
        _focusSeconds = Math.Max(0.05, focusSeconds);

        _delays = ComputeDelays(text, Math.Max(0.0, delaySeconds), baseStepSeconds, unit, capTotalStagger);
        _lastUnitDelay = _delays.Length > 0 ? _delays[^1] : 0.0;

        if (motion == ArcMotionLevel.Off)
        {
            _waiting = false;
            _playing = false;
            _fullMotion = false;
            _totalDuration = 0.0;
            _elapsed = 0.0;
            return;
        }

        if (!isTriggered)
        {
            _waiting = true;
            _playing = false;
            _fullMotion = motion == ArcMotionLevel.Full;
            _elapsed = 0.0;
            _totalDuration = 0.0;
            return;
        }

        if (_delays.Length == 0)
        {
            _waiting = false;
            _playing = false;
            _elapsed = 0.0;
            _totalDuration = 0.0;
            return;
        }

        _waiting = false;
        _fullMotion = motion == ArcMotionLevel.Full;
        double tailDuration = _fullMotion
            ? Math.Max(_riseSeconds, Math.Max(_fadeSeconds, _focusSeconds))
            : ArcMotionPresets.Fast.TotalSeconds;
        _totalDuration = _lastUnitDelay + tailDuration;
        _elapsed = 0.0;
        _playing = true;
    }

    internal void SettleImmediately()
    {
        _waiting = false;
        _playing = false;
        _elapsed = _totalDuration;
    }

    internal bool Step(double dt)
    {
        if (!_playing)
        {
            return false;
        }

        _elapsed += dt;
        if (_elapsed >= _totalDuration)
        {
            _elapsed = _totalDuration;
            _playing = false;
            return false;
        }
        return true;
    }

    internal bool HasInitialized => _hasInitialized;

    /// <summary>Evaluates a unit's visual tracks (rise, opacity, blur-focus) at the current elapsed time.</summary>
    internal void EvaluateUnit(int unitIndex, out double rise, out double opacity, out double focus)
    {
        if (_waiting)
        {
            rise = 0.0;
            opacity = 0.0;
            focus = 0.0;
            return;
        }

        if (!_playing || unitIndex < 0 || unitIndex >= _delays.Length)
        {
            rise = 1.0;
            opacity = 1.0;
            focus = 1.0;
            return;
        }

        double delay = _delays[unitIndex];
        if (!_fullMotion)
        {
            rise = 1.0;
            focus = 1.0;
            opacity = TextEffectMotionMath.Track(_elapsed, delay, ArcMotionPresets.Fast.TotalSeconds, TextEffectMotionMath.EaseStandard);
            return;
        }

        rise = TextEffectMotionMath.Track(_elapsed, delay, _riseSeconds, TextEffectMotionMath.EaseEnter);
        opacity = TextEffectMotionMath.Track(_elapsed, delay, _fadeSeconds, TextEffectMotionMath.EaseStandard);
        focus = TextEffectMotionMath.Track(_elapsed, delay, _focusSeconds, TextEffectMotionMath.EaseEnter);
    }
}

/// <summary>
/// Retained <see cref="DrawingSurface"/> renderer for <see cref="TextReveal"/>.
/// Shapes words (and optional individual kerning-accurate letters) once per layout key, balances line widths
/// with exact TKCode.Arc binary search, and renders staggered rise + feathered clip mask + Gaussian blur-to-crisp
/// focus with zero per-frame DOM rebuilds or layout allocations.
/// </summary>
internal sealed class TextRevealRenderer
{
    private static readonly string[] s_displayFonts = ["Inter", "SF Pro Display", "Segoe UI", "system-ui", "sans-serif"];
    private static readonly string[] s_bodyFonts = ["Inter", "SF Pro Text", "Segoe UI", "system-ui", "sans-serif"];

    private readonly List<TextRevealEngine.WordItem> _words = new(32);
    private readonly List<double> _widthScratch = new(32);
    private readonly List<bool> _gluedScratch = new(32);
    private readonly GradientStop[] _maskStops = new GradientStop[3];

    private TextEngine? _lastTextEngine;
    private object? _lastFontGroup;
    private string? _lastText;
    private float _lastFontSize = -1f;
    private int _lastFontWeight = -1;
    private float _lastLetterSpacing = float.NaN;
    private float _lastLineHeight = -1f;
    private float _lastWrapWidth = float.NaN;
    private double _lastMaxWidthInChars = double.NaN;
    private bool _lastBalance = true;
    private TextRevealUnit _lastUnit = TextRevealUnit.Word;
    private TextLevel _lastLevel = TextLevel.H2;

    private float _chWidth;
    private float _chFontSize = -1f;
    private int _chFontWeight = -1;
    private object? _chFontGroup;

    private Size _measuredSize;
    private int _lineCount;
    private float _baseline = 16f;
    private float _spaceWidth = 4f;
    private ParagraphStyle? _cachedParaStyle;

    internal IReadOnlyList<TextRevealEngine.WordItem> Words => _words;
    internal int LineCount => _lineCount;
    internal float LineHeight => _lastLineHeight > 0f ? _lastLineHeight : 24f;
    internal float Baseline => _baseline;
    internal float ChWidth => _chWidth;
    internal Size MeasuredSize => _measuredSize;

    internal Size Measure(
        TextEngine textEngine,
        ComputedStyle? style,
        ArcDesignTokens tokens,
        string text,
        TextLevel level,
        double maxWidthInChars,
        double? trackingEm,
        double? leadingMultiple,
        bool balanceLines,
        TextRevealUnit revealBy,
        float availableWidth)
    {
        EnsureWordLayout(
            textEngine,
            style,
            tokens,
            text,
            level,
            maxWidthInChars,
            trackingEm,
            leadingMultiple,
            balanceLines,
            revealBy,
            availableWidth);

        return _measuredSize;
    }

    internal void Paint(
        DrawingContext dc,
        Rect contentBox,
        TextEngine textEngine,
        ComputedStyle? style,
        ArcDesignTokens tokens,
        TextRevealEngine engine,
        string text,
        TextLevel level,
        double maxWidthInChars,
        double? trackingEm,
        double? leadingMultiple,
        double? blurRadiusOverride,
        bool balanceLines,
        TextRevealUnit revealBy)
    {
        EnsureWordLayout(
            textEngine,
            style,
            tokens,
            text,
            level,
            maxWidthInChars,
            trackingEm,
            leadingMultiple,
            balanceLines,
            revealBy,
            contentBox.Width > 0.5f ? contentBox.Width : float.PositiveInfinity);

        if (_words.Count == 0 || engine.IsWaiting)
        {
            return;
        }

        Color fg = TextEffectMotionMath.ResolveForeground(style, tokens);
        var solidPaint = new Paint(fg);

        float originX = contentBox.X;
        float originY = contentBox.Y;

        // Fast path: settled or Off motion -> draw every word directly with zero layers, clips, or filters
        if (!engine.IsRevealing)
        {
            for (int i = 0; i < _words.Count; i++)
            {
                var w = _words[i];
                w.Layout.Paint(dc, new Point(originX + w.X, originY + w.Y), solidPaint);
            }
            return;
        }

        float em = _lastFontSize > 0f ? _lastFontSize : 16f;
        float lineHeight = _lastLineHeight > 0f ? _lastLineHeight : em * 1.1f;
        float clipHeight = lineHeight + 0.34f * em;
        float solidStop = Math.Clamp((clipHeight - 0.18f * em) / clipHeight, 0f, 1f);
        double resolvedBlur = blurRadiusOverride ?? (level == TextLevel.Paragraph
            ? TextRevealEngine.DefaultParagraphBlurRadius
            : TextRevealEngine.DefaultHeadingBlurRadius);

        _maskStops[0] = new GradientStop(0f, Color.Black);
        _maskStops[1] = new GradientStop(solidStop, Color.Black);
        _maskStops[2] = new GradientStop(1f, Color.Transparent);

        bool perChar = revealBy == TextRevealUnit.Character;

        for (int i = 0; i < _words.Count; i++)
        {
            var word = _words[i];
            if (!perChar || word.Letters is null || word.LetterX is null || word.LetterWidth is null)
            {
                PaintAnimatedUnit(
                    dc,
                    word.Layout,
                    originX + word.X,
                    originY + word.Y,
                    word.Width,
                    word.FirstUnitIndex,
                    em,
                    clipHeight,
                    resolvedBlur,
                    fg,
                    solidPaint,
                    engine);
            }
            else
            {
                var letters = word.Letters;
                var letterX = word.LetterX;
                var letterW = word.LetterWidth;
                for (int c = 0; c < letters.Length; c++)
                {
                    PaintAnimatedUnit(
                        dc,
                        letters[c],
                        originX + word.X + letterX[c],
                        originY + word.Y,
                        letterW[c],
                        word.FirstUnitIndex + c,
                        em,
                        clipHeight,
                        resolvedBlur,
                        fg,
                        solidPaint,
                        engine);
                }
            }
        }
    }

    private void PaintAnimatedUnit(
        DrawingContext dc,
        TextLayout layout,
        float x,
        float y,
        float width,
        int unitIndex,
        float em,
        float clipHeight,
        double maxBlurRadius,
        Color fg,
        in Paint solidPaint,
        TextRevealEngine engine)
    {
        engine.EvaluateUnit(unitIndex, out double rise, out double opacity, out double focus);

        if (opacity <= 0.001)
        {
            return;
        }

        // Settled unit fast path: zero layers, zero clips, zero filters
        if (rise >= 0.999 && opacity >= 0.999 && focus >= 0.999)
        {
            layout.Paint(dc, new Point(x, y), solidPaint);
            return;
        }

        // Reduced motion fast path: pure opacity fade, no vertical offset, no blur, no mask layer
        if (!engine.IsFullMotion)
        {
            Color faded = TextEffectMotionMath.WithAlphaScale(fg, opacity);
            layout.Paint(dc, new Point(x, y), new Paint(faded));
            return;
        }

        // Full motion: rise out of feathered vertical clip mask while sharpening from Gaussian blur
        float dy = (float)(TextRevealEngine.RiseEm * em * (1.0 - rise));
        float padX = 0.16f * em;
        float padTop = 0.10f * em;
        var clip = new Rect(x - padX, y - padTop, width + 2f * padX, clipHeight);
        double blurRadius = maxBlurRadius * (1.0 - focus);
        Filter? blur = TextEffectMotionMath.GetBlurFilter(blurRadius);

        dc.Save();
        dc.ClipRect(clip);

        // Outer isolated layer applies opacity + feathered bottom clip mask (DstIn)
        dc.PushLayer(new LayerOptions((float)opacity, BlendMode.SrcOver, clip));

        if (blur is not null)
        {
            dc.PushLayer(new LayerOptions(1f, BlendMode.SrcOver, clip, blur));
            layout.Paint(dc, new Point(x, y + dy), solidPaint);
            dc.PopLayer();
        }
        else
        {
            layout.Paint(dc, new Point(x, y + dy), solidPaint);
        }

        // Feathered bottom gradient mask (exact TKCode.Arc solid -> transparent at bottom 0.18em)
        var maskBrush = new LinearGradientBrush(
            new Point(clip.Left, clip.Top),
            new Point(clip.Left, clip.Bottom),
            _maskStops.AsSpan(),
            SpreadMode.Pad);
        dc.FillRect(clip, new Paint(maskBrush, BlendMode.DstIn));

        dc.PopLayer();
        dc.Restore();
    }

    private void EnsureWordLayout(
        TextEngine engine,
        ComputedStyle? style,
        ArcDesignTokens tokens,
        string text,
        TextLevel level,
        double maxWidthInChars,
        double? trackingEm,
        double? leadingMultiple,
        bool balanceLines,
        TextRevealUnit revealBy,
        float availableWidth)
    {
        float fontSize = ResolveFontSize(style, tokens, level);
        int fontWeightVal = ResolveFontWeight(style, level);
        double resolvedTracking = trackingEm ?? (level == TextLevel.Paragraph
            ? TextRevealEngine.DefaultParagraphTracking
            : TextRevealEngine.DefaultHeadingTracking);
        float letterSpacing = trackingEm.HasValue
            ? (float)(resolvedTracking * fontSize)
            : (style is not null && float.IsFinite(style.LetterSpacing) && MathF.Abs(style.LetterSpacing) > 1e-4f
                ? style.LetterSpacing
                : (float)(resolvedTracking * fontSize));

        double resolvedLeading = leadingMultiple ?? (level == TextLevel.Paragraph
            ? TextRevealEngine.DefaultParagraphLeading
            : TextRevealEngine.DefaultHeadingLeading);
        float lineHeight = MathF.Max(fontSize, (float)(resolvedLeading * fontSize));

        object? fontGroup = style?.FontGroup;

        // Measure "0" glyph width once per (fontGroup, fontSize, fontWeight)
        if (_chWidth <= 0f
            || !ReferenceEquals(_lastTextEngine, engine)
            || !ReferenceEquals(_chFontGroup, fontGroup)
            || MathF.Abs(_chFontSize - fontSize) > 0.05f
            || _chFontWeight != fontWeightVal)
        {
            var families = TextEffectMotionMath.ExtractFontFamilies(style, level == TextLevel.Paragraph ? s_bodyFonts : s_displayFonts);
            var chStyle = new ParagraphStyle
            {
                TextStyle = new TextStyle
                {
                    FontFamilies = families,
                    FontSize = fontSize,
                    FontWeight = new FontWeight(fontWeightVal),
                    Color = Color.Black,
                    LetterSpacing = 0f,
                },
                MaxLines = 1,
            };
            var zeroLayout = engine.CreateLayout("0", chStyle, float.PositiveInfinity);
            _chWidth = MathF.Max(fontSize * 0.5f, zeroLayout.Width);
            _chFontSize = fontSize;
            _chFontWeight = fontWeightVal;
            _chFontGroup = fontGroup;
        }

        double limit = float.IsFinite(availableWidth) && availableWidth > 0f
            ? availableWidth
            : double.PositiveInfinity;

        if (maxWidthInChars > 0.0)
        {
            limit = Math.Min(limit, maxWidthInChars * _chWidth);
        }

        float quantizedLimit = double.IsInfinity(limit) ? float.PositiveInfinity : MathF.Round((float)limit, 1);

        if (ReferenceEquals(_lastTextEngine, engine)
            && ReferenceEquals(_lastFontGroup, fontGroup)
            && string.Equals(_lastText, text, StringComparison.Ordinal)
            && MathF.Abs(_lastFontSize - fontSize) <= 0.05f
            && _lastFontWeight == fontWeightVal
            && MathF.Abs(_lastLetterSpacing - letterSpacing) <= 0.01f
            && MathF.Abs(_lastLineHeight - lineHeight) <= 0.05f
            && (float.IsPositiveInfinity(_lastWrapWidth) && float.IsPositiveInfinity(quantizedLimit)
                || MathF.Abs(_lastWrapWidth - quantizedLimit) <= 0.25f)
            && Math.Abs(_lastMaxWidthInChars - maxWidthInChars) <= 1e-4
            && _lastBalance == balanceLines
            && _lastUnit == revealBy
            && _lastLevel == level
            && _cachedParaStyle is not null)
        {
            return;
        }

        _lastTextEngine = engine;
        _lastFontGroup = fontGroup;
        _lastText = text;
        _lastFontSize = fontSize;
        _lastFontWeight = fontWeightVal;
        _lastLetterSpacing = letterSpacing;
        _lastLineHeight = lineHeight;
        _lastWrapWidth = quantizedLimit;
        _lastMaxWidthInChars = maxWidthInChars;
        _lastBalance = balanceLines;
        _lastUnit = revealBy;
        _lastLevel = level;

        var fontFamilies = TextEffectMotionMath.ExtractFontFamilies(style, level == TextLevel.Paragraph ? s_bodyFonts : s_displayFonts);
        _cachedParaStyle = new ParagraphStyle
        {
            TextStyle = new TextStyle
            {
                FontFamilies = fontFamilies,
                FontSize = fontSize,
                FontWeight = new FontWeight(fontWeightVal),
                Color = Color.Black,
                LetterSpacing = letterSpacing,
            },
            MaxLines = 1,
        };

        // Measure space width reliably ("a b" - "ab" avoids trailing-space trimming differences)
        var ab = engine.CreateLayout("ab", _cachedParaStyle, float.PositiveInfinity);
        var aSpaceB = engine.CreateLayout("a b", _cachedParaStyle, float.PositiveInfinity);
        _spaceWidth = MathF.Max(fontSize * 0.22f, aSpaceB.Width - ab.Width);
        _baseline = float.IsFinite(ab.FirstBaseline) && ab.FirstBaseline > 0f
            ? ab.FirstBaseline
            : lineHeight * 0.8f;

        _words.Clear();
        bool shapeLetters = revealBy == TextRevealUnit.Character;

        var forcedLines = TextRevealEngine.Tokenize(text);
        if (forcedLines.Count == 0)
        {
            _lineCount = 0;
            _measuredSize = new Size(1f, MathF.Ceiling(lineHeight));
            return;
        }

        int wordIndex = 0;
        int unitIndex = 0;
        float y = 0f;
        int line = 0;
        float widest = 0f;

        for (int f = 0; f < forcedLines.Count; f++)
        {
            var tokensInLine = forcedLines[f];
            if (tokensInLine.Length == 0)
            {
                y += lineHeight;
                line++;
                continue;
            }

            var lineWords = new List<TextRevealEngine.WordItem>(tokensInLine.Length);
            _widthScratch.Clear();
            _gluedScratch.Clear();

            for (int ti = 0; ti < tokensInLine.Length; ti++)
            {
                var (part, isGlued) = tokensInLine[ti];
                var layout = engine.CreateLayout(part, _cachedParaStyle, float.PositiveInfinity);
                var item = new TextRevealEngine.WordItem
                {
                    Text = part,
                    Layout = layout,
                    Width = layout.Width,
                    WordIndex = wordIndex++,
                    FirstUnitIndex = unitIndex,
                    ForcedLine = f,
                    IsGlued = isGlued,
                };
                if (shapeLetters)
                {
                    ShapeLetters(engine, item);
                    unitIndex += part.Length;
                }
                else
                {
                    unitIndex++;
                }

                lineWords.Add(item);
                _widthScratch.Add(item.Width);
                _gluedScratch.Add(isGlued);
            }

            double wrapWidth = limit;
            if (balanceLines && !double.IsInfinity(limit))
            {
                wrapWidth = TextRevealEngine.BalanceWidths(_widthScratch, _spaceWidth, limit, _gluedScratch);
            }

            float x = 0f;
            bool first = true;
            for (int wi = 0; wi < lineWords.Count; wi++)
            {
                var word = lineWords[wi];
                float gap = word.IsGlued ? 0f : _spaceWidth;
                if (!first && x + gap + word.Width > wrapWidth + 0.5)
                {
                    if (x > widest) widest = x;
                    x = 0f;
                    y += lineHeight;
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
            y += lineHeight;
            line++;
        }

        _lineCount = line;
        _measuredSize = new Size(MathF.Max(1f, MathF.Ceiling(widest)), MathF.Max(MathF.Ceiling(lineHeight), MathF.Ceiling(y)));
    }

    private void ShapeLetters(TextEngine engine, TextRevealEngine.WordItem word)
    {
        int count = word.Text.Length;
        var letters = new TextLayout[count];
        var letterX = new float[count];
        var letterW = new float[count];

        for (int i = 0; i < count; i++)
        {
            var glyphLayout = engine.CreateLayout(word.Text.Substring(i, 1), _cachedParaStyle!, float.PositiveInfinity);
            letters[i] = glyphLayout;
            letterW[i] = glyphLayout.Width;
            if (i == 0)
            {
                letterX[i] = 0f;
            }
            else
            {
                var prefix = engine.CreateLayout(word.Text.Substring(0, i), _cachedParaStyle!, float.PositiveInfinity);
                letterX[i] = prefix.Width;
            }
        }

        word.Letters = letters;
        word.LetterX = letterX;
        word.LetterWidth = letterW;
    }

    private static float ResolveFontSize(ComputedStyle? style, ArcDesignTokens tokens, TextLevel level)
    {
        if (style is not null && float.IsFinite(style.FontSize) && style.FontSize > 0.5f)
        {
            return style.FontSize;
        }
        bool compact = tokens.Density == ArcDensity.Compact;
        return level switch
        {
            TextLevel.H1 => compact ? 42f : 52f,
            TextLevel.H2 => compact ? 30f : 36f,
            TextLevel.H3 => compact ? 24f : 28f,
            _ => (float)tokens.TypeLG,
        };
    }

    private static int ResolveFontWeight(ComputedStyle? style, TextLevel level)
    {
        if (style is not null && float.IsFinite(style.FontWeight) && style.FontWeight > 0f)
        {
            return (int)Math.Round(Math.Clamp(style.FontWeight, 1f, 1000f));
        }
        return level == TextLevel.Paragraph ? 400 : 500;
    }
}
