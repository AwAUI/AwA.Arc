using System;
using System.Collections.Generic;
using System.Globalization;
using AwA.Arc.Motion;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Graphics.Text;
using AwAUI.Text;

namespace AwA.Arc;

/// <summary>
/// Zero-allocation per-frame vector &amp; typography renderer for <see cref="RulerSlider"/>'s sliding tape,
/// matching TKCode.Arc's <c>RulerTape.cs</c> and <c>RulerSliderToken.cs</c> 1:1.
/// </summary>
internal sealed class RulerTapeRenderer
{
    public const float ViewportHeight = 72f;
    public const float SmallTickHeight = 12f;
    public const float HalfTickHeight = 20f;
    public const float MajorTickHeight = 28f;
    public const float TickWidth = 1f;
    public const float NeedleWidth = 2f;
    public const float NeedleHeight = 36f;
    public const float LabelTop = 36f;
    public const float LabelLineHeight = 16.8f;
    public const float LabelFontSize = 12f;

    private const int LabelCacheLimit = 64;

    private static readonly string[] s_fonts = ["Geist", "Inter", "sans-serif"];
    private static readonly FontFeature[] s_tabularFeatures = [new FontFeature("tnum", 1)];
    private static readonly GradientStop[] s_fadeStops =
    [
        new GradientStop(0.00f, Color.Transparent),
        new GradientStop(0.22f, Color.Black),
        new GradientStop(0.78f, Color.Black),
        new GradientStop(1.00f, Color.Transparent),
    ];

    private readonly Dictionary<int, TextLayout> _labelCache = new();
    private readonly List<int> _evictScratch = new();
    private TextEngine? _lastTextEngine;
    private Color _lastLabelColor;
    private float _cachedFadeLeft = float.NaN;
    private float _cachedFadeRight = float.NaN;
    private Paint? _cachedFadePaint;

    internal int CachedLabelCount => _labelCache.Count;

    internal bool HasCachedLabel(int majorIndex) => _labelCache.ContainsKey(majorIndex);

    public void InvalidateScale()
    {
        _labelCache.Clear();
    }

    public readonly struct TapePaintState
    {
        public required ArcDesignTokens Tokens { get; init; }
        public required double TapeOffset { get; init; }
        public required double TapeLength { get; init; }
        public required double Spacing { get; init; }
        public required int MajorEvery { get; init; }
        public required int TotalTicks { get; init; }
        public required int MajorCount { get; init; }
        public required Func<int, string> FormatMajor { get; init; }
    }

    public void Render(DrawingContext dc, TextEngine textEngine, Rect bounds, in TapePaintState state)
    {
        if (bounds.Width <= 2f || bounds.Height <= 2f)
        {
            return;
        }

        Color tickColor = Oklch.WithAlpha(state.Tokens.Foreground, 0.20);
        Color majorTickColor = Oklch.WithAlpha(state.Tokens.Foreground, 0.48);
        Color needleColor = state.Tokens.Accent;
        Color labelColor = state.Tokens.TextMuted;

        if (!ReferenceEquals(_lastTextEngine, textEngine) || _lastLabelColor != labelColor)
        {
            _lastTextEngine = textEngine;
            _lastLabelColor = labelColor;
            _labelCache.Clear();
        }

        double spacing = state.Spacing;
        int majorEvery = state.MajorEvery;
        double period = spacing * majorEvery;
        double center = bounds.Left + bounds.Width * 0.5;
        // Tape starts at the needle, offset half a tick so a 1px tick centers cleanly beneath it.
        double origin = center - TickWidth * 0.5 - state.TapeOffset;

        dc.Save();
        dc.ClipRect(bounds);

        // Isolated layer for ticks + major labels so edge vignette fades both cleanly into any surface.
        dc.PushLayer(new LayerOptions(1f, BlendMode.SrcOver, bounds));

        // 1. Draw visible ticks clipped strictly to the tape's [0, TapeLength + TickWidth] span
        double tapeLeft = Math.Max(bounds.Left, origin);
        double tapeRight = Math.Min(bounds.Right, origin + state.TapeLength + TickWidth);
        if (tapeRight > tapeLeft)
        {
            dc.Save();
            dc.ClipRect(new Rect((float)tapeLeft, bounds.Top, (float)(tapeRight - tapeLeft), bounds.Height));

            int firstTick = Math.Max(0, (int)Math.Floor((tapeLeft - origin) / spacing) - 1);
            int lastTick = Math.Min(state.TotalTicks, (int)Math.Ceiling((tapeRight - origin) / spacing) + 1);
            bool hasHalf = (majorEvery % 2) == 0;
            int halfIndex = majorEvery / 2;

            for (int i = firstTick; i <= lastTick; i++)
            {
                double x = origin + i * spacing;
                if (x + TickWidth < tapeLeft || x > tapeRight)
                {
                    continue;
                }
                int rem = i % majorEvery;
                bool isMajor = rem == 0;
                bool isHalf = !isMajor && hasHalf && rem == halfIndex;

                float tickH = isMajor ? MajorTickHeight : isHalf ? HalfTickHeight : SmallTickHeight;
                Color col = isMajor ? majorTickColor : tickColor;
                dc.FillRect(new Rect((float)x, bounds.Top, TickWidth, tickH), col);
            }

            dc.Restore();
        }

        // 2. Draw visible major tick labels (with bounded cache)
        int firstMajor = Math.Max(0, (int)Math.Ceiling((bounds.Left - period * 0.5 - origin) / period));
        int lastMajor = Math.Min(state.MajorCount - 1, (int)Math.Floor((bounds.Right + period * 0.5 - origin) / period));
        TrimLabels(firstMajor, lastMajor);

        for (int major = firstMajor; major <= lastMajor; major++)
        {
            var layout = GetOrCreateLabel(textEngine, major, state.FormatMajor, labelColor);
            double lx = origin + TickWidth * 0.5 + major * period - layout.Width * 0.5;
            double ly = bounds.Top + LabelTop + (LabelLineHeight - layout.Height) * 0.5;
            layout.Paint(dc, new Point((float)lx, (float)ly), new Paint(labelColor));
        }

        // 3. Apply exact Arc 0% -> 22% / 78% -> 100% horizontal opacity fade mask
        var fadePaint = EnsureFadePaint(bounds.Left, bounds.Right);
        dc.FillRect(bounds, fadePaint);

        dc.PopLayer();

        // 4. Fixed center accent needle drawn on top at full opacity (top corners square, bottom corners rounded)
        float needleX = (float)(center - NeedleWidth * 0.5);
        float needleRadius = MathF.Min((float)state.Tokens.RadiusPill, NeedleWidth * 0.5f);
        var needleRect = new Rect(needleX, bounds.Top, NeedleWidth, NeedleHeight);
        dc.FillRoundRect(new RoundRect(needleRect, 0f, 0f, needleRadius, needleRadius), needleColor);

        dc.Restore();
    }

    private TextLayout GetOrCreateLabel(TextEngine textEngine, int major, Func<int, string> formatMajor, Color labelColor)
    {
        if (_labelCache.TryGetValue(major, out var cached))
        {
            return cached;
        }
        string text = formatMajor(major);
        var style = new TextStyle
        {
            FontFamilies = s_fonts,
            FontSize = LabelFontSize,
            FontWeight = FontWeight.Normal,
            Color = labelColor,
            Features = s_tabularFeatures,
        };
        var layout = textEngine.CreateLayout(text, new ParagraphStyle { TextStyle = style, MaxLines = 1 }, float.PositiveInfinity);
        _labelCache[major] = layout;
        return layout;
    }

    private void TrimLabels(int first, int last)
    {
        if (_labelCache.Count <= LabelCacheLimit)
        {
            return;
        }
        _evictScratch.Clear();
        foreach (int key in _labelCache.Keys)
        {
            if (key < first || key > last)
            {
                _evictScratch.Add(key);
            }
        }
        for (int i = 0; i < _evictScratch.Count; i++)
        {
            _labelCache.Remove(_evictScratch[i]);
        }
        _evictScratch.Clear();
    }

    private Paint EnsureFadePaint(float left, float right)
    {
        if (_cachedFadePaint is { } cached && MathF.Abs(_cachedFadeLeft - left) < 0.01f && MathF.Abs(_cachedFadeRight - right) < 0.01f)
        {
            return cached;
        }
        _cachedFadeLeft = left;
        _cachedFadeRight = right;
        var brush = new LinearGradientBrush(new Point(left, 0f), new Point(right, 0f), s_fadeStops);
        var created = new Paint(brush, BlendMode.DstIn);
        _cachedFadePaint = created;
        return created;
    }
}

/// <summary>
/// 1:1 port of TKCode.Arc's <c>SliderNumberText</c> + <c>RollingDigits</c> (P14 odometer) rendered directly onto
/// AwAUI's <see cref="DrawingSurface"/> with zero per-frame DOM rebuilds:
/// digits roll over 240 ms (<see cref="RulerSliderPhysics.EaseStandard"/>), <c>GlyphPitch = 1.1em</c>, solid clipping
/// (<c>Falloff = None</c>), and entering/leaving columns morph their width on <see cref="RulerSliderPhysics.MorphSpring"/>.
/// </summary>
internal sealed class RulerReadoutRenderer
{
    public const float ReadoutHeight = 32f;
    public const float ValueFontSize = 24f;
    public const float UnitFontSize = 14f;
    public const float UnitGap = 8.4f;
    public const float UnitLiftFromBottom = 3f;
    public const double GlyphPitchEm = 1.1;

    private static readonly string[] s_fonts = ["Geist", "Inter", "sans-serif"];
    private static readonly FontFeature[] s_tabularFeatures = [new FontFeature("tnum", 1)];
    private static readonly CultureInfo s_culture = global::AwA.Arc.ArcCulture.Get("en-US");

    private readonly record struct ColumnKey(char Kind, int Index, char Text);

    private sealed class DigitColumn
    {
        public required ColumnKey Key { get; init; }
        public bool IsDigit { get; init; }
        public string Text { get; set; } = string.Empty;
        public int Digit { get; set; }

        // Timed ease wheel motion (240 ms Standard cubic-bezier)
        public double Pos;
        public double FromPos;
        public double TargetPos;
        public double RollElapsed;
        public bool Rolling;

        // Morph spring presence (0..1 width expand/collapse)
        public double Presence = 1.0;
        public double PresenceVel;
        public double PresenceTarget = 1.0;
        public double PresenceStartX0;
        public double PresenceStartV0;
        public double PresenceElapsed;
        public bool PresenceMoving;

        public bool Leaving;
        public bool Claimed;

        public void JumpPos(double value)
        {
            Pos = value;
            FromPos = value;
            TargetPos = value;
            RollElapsed = 0.0;
            Rolling = false;
        }

        public void StartRoll(double target)
        {
            FromPos = Pos;
            TargetPos = target;
            RollElapsed = 0.0;
            Rolling = Math.Abs(target - Pos) > 1e-4;
            if (!Rolling)
            {
                Pos = target;
            }
        }

        public void JumpPresence(double value)
        {
            Presence = value;
            PresenceTarget = value;
            PresenceVel = 0.0;
            PresenceElapsed = 0.0;
            PresenceMoving = false;
        }

        public void StartPresence(double target)
        {
            PresenceTarget = target;
            PresenceStartX0 = Presence - target;
            PresenceStartV0 = PresenceVel;
            PresenceElapsed = 0.0;
            if (Math.Abs(PresenceStartX0) <= 0.002 && Math.Abs(PresenceStartV0) <= 0.01)
            {
                JumpPresence(target);
                return;
            }
            PresenceMoving = true;
        }
    }

    private List<DigitColumn> _columns = new();
    private List<DigitColumn> _nextColumns = new();
    private bool _hasValue;
    private bool _useRolling;
    private string _rawText = string.Empty;
    private string _prefix = string.Empty;
    private string _suffix = string.Empty;
    private double _previousNumber = double.NaN;
    private int _direction = 1;

    // Cached TextLayouts
    private TextEngine? _lastTextEngine;
    private Color _lastFg;
    private Color _lastUnitColor;
    private readonly TextLayout?[] _digitLayouts = new TextLayout?[10];
    private readonly Dictionary<string, TextLayout> _symbolLayouts = new(StringComparer.Ordinal);
    private string? _cachedPrefixText;
    private TextLayout? _cachedPrefixLayout;
    private string? _cachedSuffixText;
    private TextLayout? _cachedSuffixLayout;
    private string? _cachedFallbackText;
    private TextLayout? _cachedFallbackLayout;
    private string? _cachedUnitText;
    private TextLayout? _cachedUnitLayout;
    private double _cellWidth = 14.0;
    private double _lineHeight = 28.0;

    public bool IsAnimating
    {
        get
        {
            for (int i = 0; i < _columns.Count; i++)
            {
                var c = _columns[i];
                if (c.Rolling || c.PresenceMoving)
                {
                    return true;
                }
            }
            return false;
        }
    }

    /// <summary>Updates the displayed readout text; returns true if any digit wheel or column started animating.</summary>
    public bool SetText(string text, bool animate)
    {
        text ??= string.Empty;
        if (_hasValue && string.Equals(text, _rawText, StringComparison.Ordinal))
        {
            return IsAnimating;
        }

        bool firstSet = !_hasValue;
        _hasValue = true;
        _rawText = text;

        if (!RulerSliderPhysics.TryParseNumberText(text, out string prefix, out double number, out int decimals, out bool grouping, out string suffix))
        {
            _useRolling = false;
            _columns.Clear();
            _prefix = string.Empty;
            _suffix = string.Empty;
            _previousNumber = double.NaN;
            return false;
        }

        _useRolling = true;
        _prefix = prefix;
        _suffix = suffix;

        if (!double.IsNaN(_previousNumber) && number != _previousNumber)
        {
            _direction = number > _previousNumber ? 1 : -1;
        }
        _previousNumber = number;

        string fmt = (grouping ? "N" : "F") + Math.Max(0, decimals).ToString(CultureInfo.InvariantCulture);
        string formatted = number.ToString(fmt, s_culture);
        var nf = s_culture.NumberFormat;

        int integerDigits = 0;
        bool seenDecimal = false;
        for (int i = 0; i < formatted.Length; i++)
        {
            char c = formatted[i];
            if (IsDecimalChar(c, nf))
            {
                seenDecimal = true;
            }
            else if (char.IsAsciiDigit(c) && !seenDecimal)
            {
                integerDigits++;
            }
        }

        bool canAnimate = animate && !firstSet;
        var columns = _columns;
        for (int i = 0; i < columns.Count; i++)
        {
            columns[i].Claimed = false;
        }

        var next = _nextColumns;
        next.Clear();

        int place = integerDigits;
        int fraction = 0;
        seenDecimal = false;

        for (int i = 0; i < formatted.Length; i++)
        {
            char c = formatted[i];
            ColumnKey key;
            bool isDigit = false;
            int digit = 0;
            if (char.IsAsciiDigit(c) && !seenDecimal)
            {
                key = new ColumnKey('i', --place, '\0');
                isDigit = true;
                digit = c - '0';
            }
            else if (char.IsAsciiDigit(c))
            {
                key = new ColumnKey('f', fraction++, '\0');
                isDigit = true;
                digit = c - '0';
            }
            else if (IsDecimalChar(c, nf))
            {
                seenDecimal = true;
                key = new ColumnKey('d', 0, '\0');
            }
            else if (IsGroupChar(c, nf))
            {
                key = new ColumnKey('g', place, '\0');
            }
            else
            {
                key = new ColumnKey('l', next.Count, c);
            }

            var existing = FindUnclaimed(columns, key);
            if (existing is not null)
            {
                existing.Claimed = true;
                if (existing.IsDigit)
                {
                    if (existing.Digit != digit)
                    {
                        int delta = _direction < 0
                            ? -((existing.Digit - digit + 10) % 10)
                            : (digit - existing.Digit + 10) % 10;
                        double newTarget = existing.TargetPos + delta;
                        existing.Digit = digit;
                        if (canAnimate)
                        {
                            existing.StartRoll(newTarget);
                        }
                        else
                        {
                            existing.JumpPos(newTarget);
                        }
                    }
                }
                else if (existing.Text.Length != 1 || existing.Text[0] != c)
                {
                    existing.Text = c.ToString();
                }
                next.Add(existing);
            }
            else
            {
                var col = new DigitColumn
                {
                    Key = key,
                    IsDigit = isDigit,
                    Text = isDigit ? string.Empty : c.ToString(),
                    Digit = digit,
                    Claimed = true,
                };
                col.JumpPos(digit);
                if (canAnimate)
                {
                    col.JumpPresence(0.0);
                    col.StartPresence(1.0);
                }
                else
                {
                    col.JumpPresence(1.0);
                }
                next.Add(col);
            }
        }

        // Columns that vanished shrink away smoothly on Morph spring before removal.
        for (int i = 0; i < columns.Count; i++)
        {
            var gone = columns[i];
            if (gone.Claimed)
            {
                continue;
            }
            if (!gone.Leaving)
            {
                gone.Leaving = true;
                if (canAnimate)
                {
                    gone.StartPresence(0.0);
                }
                else
                {
                    gone.JumpPresence(0.0);
                }
            }
            if (canAnimate && gone.Presence > 0.002)
            {
                next.Insert(Math.Min(i, next.Count), gone);
            }
        }

        _nextColumns = columns;
        _columns = next;
        return IsAnimating;
    }

    /// <summary>Advances rolling digit wheels and morphing column presence by <paramref name="dt"/> seconds.</summary>
    public bool Step(double dt)
    {
        bool anyMoving = false;
        for (int i = _columns.Count - 1; i >= 0; i--)
        {
            var c = _columns[i];
            if (c.Rolling)
            {
                c.RollElapsed += dt;
                double progress = c.RollElapsed / RulerSliderPhysics.DigitRollDuration;
                if (progress >= 1.0)
                {
                    c.Pos = c.TargetPos;
                    c.Rolling = false;
                }
                else
                {
                    double eased = RulerSliderPhysics.EaseStandard(progress);
                    c.Pos = c.FromPos + (c.TargetPos - c.FromPos) * eased;
                    anyMoving = true;
                }
            }

            if (c.PresenceMoving)
            {
                c.PresenceElapsed += dt;
                var (x, v) = SpringSolver.Evaluate(RulerSliderPhysics.MorphSpring, c.PresenceStartX0, c.PresenceStartV0, c.PresenceElapsed);
                if ((Math.Abs(x) <= 0.002 && Math.Abs(v) <= 0.01 && c.PresenceElapsed >= 0.06) || c.PresenceElapsed >= 3.0)
                {
                    c.Presence = c.PresenceTarget;
                    c.PresenceVel = 0.0;
                    c.PresenceMoving = false;
                }
                else
                {
                    c.Presence = Math.Clamp(c.PresenceTarget + x, 0.0, 1.0);
                    c.PresenceVel = v;
                    anyMoving = true;
                }
            }

            if (c.Leaving && !c.PresenceMoving && c.Presence <= 0.002)
            {
                _columns.RemoveAt(i);
            }
        }
        return anyMoving;
    }

    public void Render(DrawingContext dc, TextEngine textEngine, Rect bounds, ArcDesignTokens tokens, string? unit)
    {
        if (bounds.Width <= 2f || bounds.Height <= 2f)
        {
            return;
        }

        Color fg = tokens.Foreground;
        Color unitColor = tokens.TextSecondary;
        EnsureGlyphs(textEngine, fg, unitColor);

        TextLayout? unitLayout = string.IsNullOrEmpty(unit) ? null : GetUnitLayout(textEngine, unit, unitColor);
        double unitTotalW = unitLayout is not null ? UnitGap + unitLayout.Width : 0.0;

        if (!_useRolling)
        {
            var fallback = GetFallbackLayout(textEngine, _rawText, fg);
            double totalW = fallback.Width + unitTotalW;
            double startX = bounds.Left + (bounds.Width - totalW) * 0.5;
            double valueY = bounds.Bottom - fallback.Height;
            fallback.Paint(dc, new Point((float)startX, (float)valueY), new Paint(fg));
            if (unitLayout is not null)
            {
                double ux = startX + fallback.Width + UnitGap;
                double uy = bounds.Bottom - unitLayout.Height - UnitLiftFromBottom;
                unitLayout.Paint(dc, new Point((float)ux, (float)uy), new Paint(unitColor));
            }
            return;
        }

        // Measure exact total width for crisp centering
        TextLayout? prefixLayout = string.IsNullOrEmpty(_prefix) ? null : GetPrefixLayout(textEngine, _prefix, fg);
        TextLayout? suffixLayout = string.IsNullOrEmpty(_suffix) ? null : GetSuffixLayout(textEngine, _suffix, fg);

        double digitsWidth = 0.0;
        if (prefixLayout is not null) digitsWidth += prefixLayout.Width;
        for (int i = 0; i < _columns.Count; i++)
        {
            digitsWidth += ColumnWidth(textEngine, _columns[i], fg);
        }
        if (suffixLayout is not null) digitsWidth += suffixLayout.Width;

        double totalWidth = digitsWidth + unitTotalW;
        double x = bounds.Left + (bounds.Width - totalWidth) * 0.5;
        double lineTop = bounds.Top + (bounds.Height - _lineHeight) * 0.5;
        double lineBottom = lineTop + _lineHeight;

        if (prefixLayout is not null)
        {
            prefixLayout.Paint(dc, new Point((float)x, (float)lineTop), new Paint(fg));
            x += prefixLayout.Width;
        }

        double pitch = ValueFontSize * GlyphPitchEm;
        double reach = pitch > 0.0 ? Math.Max(1.0, _lineHeight / pitch) : 1.0;

        for (int i = 0; i < _columns.Count; i++)
        {
            var col = _columns[i];
            double colW = ColumnWidth(textEngine, col, fg);
            double presence = Math.Clamp(col.Presence, 0.0, 1.0);
            if (colW <= 0.01 || presence <= 0.001)
            {
                continue;
            }

            dc.Save();
            // Solid clipping at the line box (RollingDigitsFalloff.None)
            dc.ClipRect(new Rect((float)x, (float)lineTop, (float)colW, (float)_lineHeight));

            Color colColor = presence >= 0.999 ? fg : Oklch.WithAlpha(fg, fg.A * presence);
            if (col.IsDigit)
            {
                double cellX = x + (colW - _cellWidth) * 0.5;
                double position = col.Pos;
                for (int d = 0; d < 10; d++)
                {
                    double offset = ((((d - position) % 10.0) + 15.0) % 10.0) - 5.0;
                    if (Math.Abs(offset) >= reach)
                    {
                        continue;
                    }
                    var glyph = _digitLayouts[d]!;
                    double gx = cellX + (_cellWidth - glyph.Width) * 0.5;
                    double gy = lineTop + offset * pitch;
                    glyph.Paint(dc, new Point((float)gx, (float)gy), new Paint(colColor));
                }
            }
            else
            {
                var sym = GetSymbolLayout(textEngine, col.Text, fg);
                sym.Paint(dc, new Point((float)x, (float)lineTop), new Paint(colColor));
            }

            dc.Restore();
            x += colW;
        }

        if (suffixLayout is not null)
        {
            suffixLayout.Paint(dc, new Point((float)x, (float)lineTop), new Paint(fg));
            x += suffixLayout.Width;
        }

        if (unitLayout is not null)
        {
            double ux = x + UnitGap;
            double uy = lineBottom - unitLayout.Height - UnitLiftFromBottom;
            unitLayout.Paint(dc, new Point((float)ux, (float)uy), new Paint(unitColor));
        }
    }

    private void EnsureGlyphs(TextEngine textEngine, Color fg, Color unitColor)
    {
        if (ReferenceEquals(_lastTextEngine, textEngine) && _lastFg == fg && _lastUnitColor == unitColor && _digitLayouts[0] is not null)
        {
            return;
        }
        _lastTextEngine = textEngine;
        _lastFg = fg;
        _lastUnitColor = unitColor;
        _symbolLayouts.Clear();
        _cachedPrefixLayout = null;
        _cachedPrefixText = null;
        _cachedSuffixLayout = null;
        _cachedSuffixText = null;
        _cachedFallbackLayout = null;
        _cachedFallbackText = null;
        _cachedUnitLayout = null;
        _cachedUnitText = null;

        var style = ValueStyle(fg);
        var para = new ParagraphStyle { TextStyle = style, MaxLines = 1 };
        double maxW = 0.0;
        for (int d = 0; d < 10; d++)
        {
            var layout = textEngine.CreateLayout(d.ToString(CultureInfo.InvariantCulture), para, float.PositiveInfinity);
            _digitLayouts[d] = layout;
            if (layout.Width > maxW) maxW = layout.Width;
        }
        _cellWidth = Math.Max(8.0, maxW);
        _lineHeight = Math.Max(ValueFontSize, _digitLayouts[0]!.Height);
    }

    private double ColumnWidth(TextEngine textEngine, DigitColumn col, Color fg)
    {
        double w = col.IsDigit ? _cellWidth : GetSymbolLayout(textEngine, col.Text, fg).Width;
        return w * Math.Clamp(col.Presence, 0.0, 1.0);
    }

    private TextLayout GetSymbolLayout(TextEngine textEngine, string sym, Color fg)
    {
        if (_symbolLayouts.TryGetValue(sym, out var cached))
        {
            return cached;
        }
        if (_symbolLayouts.Count >= 32)
        {
            _symbolLayouts.Clear();
        }
        var layout = textEngine.CreateLayout(sym, new ParagraphStyle { TextStyle = ValueStyle(fg), MaxLines = 1 }, float.PositiveInfinity);
        _symbolLayouts[sym] = layout;
        return layout;
    }

    private TextLayout GetPrefixLayout(TextEngine textEngine, string prefix, Color fg)
    {
        if (_cachedPrefixLayout is not null && string.Equals(_cachedPrefixText, prefix, StringComparison.Ordinal))
        {
            return _cachedPrefixLayout;
        }
        _cachedPrefixText = prefix;
        _cachedPrefixLayout = textEngine.CreateLayout(prefix, new ParagraphStyle { TextStyle = ValueStyle(fg), MaxLines = 1 }, float.PositiveInfinity);
        return _cachedPrefixLayout;
    }

    private TextLayout GetSuffixLayout(TextEngine textEngine, string suffix, Color fg)
    {
        if (_cachedSuffixLayout is not null && string.Equals(_cachedSuffixText, suffix, StringComparison.Ordinal))
        {
            return _cachedSuffixLayout;
        }
        _cachedSuffixText = suffix;
        _cachedSuffixLayout = textEngine.CreateLayout(suffix, new ParagraphStyle { TextStyle = ValueStyle(fg), MaxLines = 1 }, float.PositiveInfinity);
        return _cachedSuffixLayout;
    }

    private TextLayout GetFallbackLayout(TextEngine textEngine, string text, Color fg)
    {
        if (_cachedFallbackLayout is not null && string.Equals(_cachedFallbackText, text, StringComparison.Ordinal))
        {
            return _cachedFallbackLayout;
        }
        _cachedFallbackText = text;
        _cachedFallbackLayout = textEngine.CreateLayout(text, new ParagraphStyle { TextStyle = ValueStyle(fg), MaxLines = 1 }, float.PositiveInfinity);
        return _cachedFallbackLayout;
    }

    private TextLayout GetUnitLayout(TextEngine textEngine, string unit, Color unitColor)
    {
        if (_cachedUnitLayout is not null && string.Equals(_cachedUnitText, unit, StringComparison.Ordinal))
        {
            return _cachedUnitLayout;
        }
        _cachedUnitText = unit;
        var style = new TextStyle
        {
            FontFamilies = s_fonts,
            FontSize = UnitFontSize,
            FontWeight = FontWeight.Normal,
            Color = unitColor,
        };
        _cachedUnitLayout = textEngine.CreateLayout(unit, new ParagraphStyle { TextStyle = style, MaxLines = 1 }, float.PositiveInfinity);
        return _cachedUnitLayout;
    }

    private static TextStyle ValueStyle(Color fg) => new()
    {
        FontFamilies = s_fonts,
        FontSize = ValueFontSize,
        FontWeight = FontWeight.Medium,
        Color = fg,
        Features = s_tabularFeatures,
    };

    private static DigitColumn? FindUnclaimed(List<DigitColumn> columns, ColumnKey key)
    {
        for (int i = 0; i < columns.Count; i++)
        {
            var c = columns[i];
            if (!c.Leaving && !c.Claimed && c.Key == key)
            {
                return c;
            }
        }
        return null;
    }

    private static bool IsDecimalChar(char c, NumberFormatInfo nf)
        => nf.NumberDecimalSeparator.Length == 1 && nf.NumberDecimalSeparator[0] == c;

    private static bool IsGroupChar(char c, NumberFormatInfo nf)
        => nf.NumberGroupSeparator.Length == 1 && nf.NumberGroupSeparator[0] == c;
}
