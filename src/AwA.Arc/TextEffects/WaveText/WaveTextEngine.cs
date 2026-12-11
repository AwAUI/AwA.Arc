using System;
using System.Collections.Generic;
using System.Globalization;
using System.Numerics;
using AwAUI;
using AwAUI.Css;
using AwAUI.Graphics;
using AwAUI.Graphics.Text;
using AwAUI.Text;

namespace AwA.Arc;

/// <summary>Heading / typography level of <see cref="WaveText"/>; H1–H3 set <c>aria-level</c> 1–3.</summary>
public enum WaveTextLevel
{
    H1 = 0,
    H2 = 1,
    H3 = 2,

    /// <summary>Body paragraph typography with relaxed leading (1.4).</summary>
    Paragraph = 3,
}

/// <summary>Physics style of the travelling letter wave in <see cref="WaveText"/> (1:1 with TKCode.Arc).</summary>
public enum WaveTextVariant
{
    /// <summary>Smooth springy vertical wave with a subtle tilt in the direction of travel (default).</summary>
    Wave = 0,

    /// <summary>Gravity-driven hop that stretches in flight and lands with a damped squash on the baseline.</summary>
    Bounce = 1,

    /// <summary>Playful deterministic upward scatter with rotation that springs each letter back home.</summary>
    Scatter = 2,
}

/// <summary>What starts the wave motion of a <see cref="WaveText"/> (1:1 with TKCode.Arc).</summary>
public enum WaveTextTrigger
{
    /// <summary>Sweeps once when entering the viewport and ripples on pointer hover or drag (default).</summary>
    Both = 0,

    /// <summary>Ripples on pointer hover and drag only.</summary>
    Hover = 1,

    /// <summary>Sweeps once when entering the viewport.</summary>
    InView = 2,

    /// <summary>Runs only when <see cref="WaveText.Play()"/> or <see cref="WaveText.Play(int)"/> is called programmatically.</summary>
    Manual = 3,
}

/// <summary>Per-letter spring/gravity body state expressed in em (X, Y), degrees (Rotation), and scalar squash.</summary>
public struct WaveLetterBody
{
    public double X;
    public double Vx;
    public double Y;
    public double Vy;
    public double Rotation;
    public double VRotation;
    public double Squash;
    public double VSquash;
    public bool Active;
}

/// <summary>
/// 1:1 port of official <c>TKCode.Arc/TextEffects/WaveText/WaveText.Physics.cs</c>:
/// spring-damper Wave, gravity-and-squash Bounce, deterministic Scatter, staggered outward ripples,
/// in-place kick queue draining, and sub-stepped symplectic integration with zero per-frame heap allocations.
/// </summary>
internal sealed class WaveTextEngine
{
    internal static readonly TimeSpan FrameInterval = TimeSpan.FromMilliseconds(16);

    internal const double WaveStiffness = 230.0;
    internal const double WaveDamping = 13.0;
    internal const double ScatterStiffness = 150.0;
    internal const double ScatterDamping = 10.5;
    internal const double BounceGravity = 70.0;
    internal const double BounceRestitution = 0.34;
    internal const double BounceMinImpact = 1.4;
    internal const double BounceSquashStiffness = 640.0;
    internal const double BounceSquashDamping = 20.0;
    internal const double MaxFrameDt = 0.05;
    internal const double MaxSubStep = 0.011;

    private readonly record struct ScheduledKick(double At, int Index, double Strength, int Direction);

    private WaveLetterBody[] _bodies = Array.Empty<WaveLetterBody>();
    private readonly List<ScheduledKick> _queue = new(32);
    private double _time;
    private int _kicks;
    private double _ambientPhase;

    internal int LetterCount => _bodies.Length;
    internal double AmbientPhase => _ambientPhase;
    internal bool HasPendingKicks => _queue.Count > 0;

    internal bool IsPhysicsBusy
    {
        get
        {
            if (_queue.Count > 0)
            {
                return true;
            }
            for (int i = 0; i < _bodies.Length; i++)
            {
                if (_bodies[i].Active)
                {
                    return true;
                }
            }
            return false;
        }
    }

    internal WaveLetterBody[] Bodies => _bodies;

    internal WaveLetterBody LetterState(int index) => _bodies[index];

    internal void ResizeAndReset(int letterCount)
    {
        _bodies = letterCount > 0 ? new WaveLetterBody[letterCount] : Array.Empty<WaveLetterBody>();
        _queue.Clear();
        _time = 0.0;
        _ambientPhase = 0.0;
    }

    internal void ResetMotion()
    {
        _queue.Clear();
        _time = 0.0;
        Array.Clear(_bodies);
    }

    /// <summary>Deterministic per-letter pseudo-random hash in [0, 1) matching Arc WaveText's scatter impulse.</summary>
    internal static double Hash(double n)
    {
        double x = Math.Sin(n * 127.1 + 311.7) * 43758.5453;
        return x - Math.Floor(x);
    }

    /// <summary>OKLab color-lift factor in [0, 1] based on displacement from home (in em).</summary>
    internal static double ComputeLift(double xEm, double yEm, double amplitudeEm)
    {
        double distance = Math.Sqrt(xEm * xEm + yEm * yEm);
        double lift = Math.Min(1.0, distance / Math.Max(0.05, amplitudeEm * 0.7));
        return lift < 0.01 ? 0.0 : lift;
    }

    /// <summary>Flight stretch and landing squash scale for <see cref="WaveTextVariant.Bounce"/>.</summary>
    internal static (double ScaleX, double ScaleY) ComputeBounceScale(double vy, double squash)
    {
        double stretch = Math.Min(0.18, Math.Abs(vy) * 0.012);
        double sx = Math.Max(0.2, 1.0 + squash * 0.55 - stretch * 0.5);
        double sy = Math.Max(0.2, 1.0 - squash + stretch);
        return (sx, sy);
    }

    /// <summary>Schedules staggered kicks outward from <paramref name="from"/> within <paramref name="reach"/>.</summary>
    internal bool Ripple(int from, int reach, double falloff, double initialDelaySeconds, double staggerSeconds)
    {
        if (_bodies.Length == 0)
        {
            return false;
        }

        double safeStagger = Math.Max(0.0, staggerSeconds);
        double baseTime = _time + Math.Max(0.0, initialDelaySeconds);
        bool added = false;

        for (int i = 0; i < _bodies.Length; i++)
        {
            int distance = Math.Abs(i - from);
            if (distance > reach)
            {
                continue;
            }
            double strength = Math.Max(0.25, 1.0 - distance * falloff);
            int direction = i == from ? 0 : Math.Sign(i - from);
            _queue.Add(new ScheduledKick(baseTime + distance * safeStagger, i, strength, direction));
            added = true;
        }

        return added;
    }

    /// <summary>Advances due kicks and all active letter physics bodies by <paramref name="dt"/> seconds.</summary>
    internal bool Step(double dt, WaveTextVariant variant, double amplitudeEm, bool advanceAmbient)
    {
        if (dt <= 0.0 || !double.IsFinite(dt))
        {
            dt = 1.0 / 60.0;
        }
        else if (dt > MaxFrameDt)
        {
            dt = MaxFrameDt;
        }

        _time += dt;

        if (advanceAmbient)
        {
            _ambientPhase = (_ambientPhase + dt * 5.2) % (Math.PI * 2.0);
        }

        double amp = amplitudeEm > 0.0 && double.IsFinite(amplitudeEm) ? amplitudeEm : 0.0;

        // Deliver due kicks in-place without allocating temporary arrays.
        if (_queue.Count > 0)
        {
            int write = 0;
            for (int q = 0; q < _queue.Count; q++)
            {
                var kick = _queue[q];
                if (kick.At <= _time)
                {
                    ApplyKick(in kick, variant, amp);
                }
                else
                {
                    _queue[write++] = kick;
                }
            }
            if (write < _queue.Count)
            {
                _queue.RemoveRange(write, _queue.Count - write);
            }
        }

        bool busy = _queue.Count > 0;
        int steps = Math.Max(3, (int)Math.Ceiling(dt / MaxSubStep));
        double h = dt / steps;

        for (int i = 0; i < _bodies.Length; i++)
        {
            ref var body = ref _bodies[i];
            if (!body.Active)
            {
                continue;
            }
            IntegrateBody(ref body, variant, steps, h);
            if (IsBodyStill(in body))
            {
                body = default;
            }
            else
            {
                busy = true;
            }
        }

        if (!busy)
        {
            _time = 0.0;
        }

        return busy || advanceAmbient;
    }

    private void ApplyKick(in ScheduledKick kick, WaveTextVariant variant, double amplitude)
    {
        if ((uint)kick.Index >= (uint)_bodies.Length)
        {
            return;
        }

        ref var body = ref _bodies[kick.Index];
        double k = kick.Strength;
        body.Active = true;

        if (variant == WaveTextVariant.Wave)
        {
            // Set velocity rather than add, so lingering over a letter never pumps it higher and higher.
            body.Vy = Math.Min(body.Vy, -amplitude * 19.0 * k);
            double targetVr = kick.Direction * 90.0 * k;
            if (Math.Abs(body.VRotation) <= Math.Abs(targetVr))
            {
                body.VRotation = targetVr;
            }
        }
        else if (variant == WaveTextVariant.Bounce)
        {
            if (body.Y > -0.04 && body.Vy > -1.0)
            {
                body.Vy = -Math.Sqrt(2.0 * BounceGravity * amplitude * 1.5) * Math.Max(0.45, k);
                body.VSquash -= 4.0 * k;
            }
        }
        else
        {
            int kickNumber = _kicks++;
            double angle = (Hash(kick.Index + (kickNumber % 7) * 13) - 0.5) * Math.PI * 0.9 - Math.PI / 2.0;
            double force = amplitude * 15.0 * k;
            body.Vx = Math.Cos(angle) * force;
            body.Vy = Math.Min(body.Vy, Math.Sin(angle) * force);
            body.VRotation = (Hash(kick.Index * 3.1 + _kicks) - 0.5) * 520.0 * k;
        }
    }

    private static void IntegrateBody(ref WaveLetterBody body, WaveTextVariant variant, int steps, double h)
    {
        if (variant == WaveTextVariant.Bounce)
        {
            for (int n = 0; n < steps; n++)
            {
                if (body.Y < 0.0 || body.Vy < 0.0)
                {
                    body.Vy += BounceGravity * h;
                    body.Y += body.Vy * h;
                    if (body.Y >= 0.0)
                    {
                        double impact = body.Vy;
                        body.Y = 0.0;
                        body.Vy = impact > BounceMinImpact ? -impact * BounceRestitution : 0.0;
                        body.VSquash += impact * 0.55;
                    }
                }
                body.VSquash += (-BounceSquashStiffness * body.Squash - BounceSquashDamping * body.VSquash) * h;
                body.Squash += body.VSquash * h;
                body.X = 0.0;
                body.Vx = 0.0;
                body.Rotation = 0.0;
                body.VRotation = 0.0;
            }
            return;
        }

        double stiffness = variant == WaveTextVariant.Wave ? WaveStiffness : ScatterStiffness;
        double damping = variant == WaveTextVariant.Wave ? WaveDamping : ScatterDamping;
        for (int n = 0; n < steps; n++)
        {
            body.Vy += (-stiffness * body.Y - damping * body.Vy) * h;
            body.Y += body.Vy * h;
            body.Vx += (-stiffness * body.X - damping * body.Vx) * h;
            body.X += body.Vx * h;
            body.VRotation += (-stiffness * body.Rotation - damping * body.VRotation) * h;
            body.Rotation += body.VRotation * h;
            body.Squash = 0.0;
            body.VSquash = 0.0;
        }
    }

    private static bool IsBodyStill(in WaveLetterBody body) =>
        Math.Abs(body.Y) < 0.0008 && Math.Abs(body.Vy) < 0.01 &&
        Math.Abs(body.X) < 0.0008 && Math.Abs(body.Vx) < 0.01 &&
        Math.Abs(body.Rotation) < 0.02 && Math.Abs(body.VRotation) < 0.5 &&
        Math.Abs(body.Squash) < 0.0008 && Math.Abs(body.VSquash) < 0.01;
}

/// <summary>
/// 1:1 port of official <c>TKCode.Arc/TextEffects/WaveText/WaveText.Layout.cs</c> and per-glyph OKLab
/// drawing on AwAUI's retained <see cref="DrawingSurface"/> with cached single-grapheme
/// <see cref="TextLayout"/> instances and zero per-frame heap allocations.
/// </summary>
internal sealed class WaveTextRenderer
{
    private const int LiftColorSteps = 64;
    private static readonly string[] s_defaultDisplayFonts = ["Geist", "Inter", "sans-serif"];

    internal readonly record struct GlyphEntry(
        string Grapheme,
        TextLayout Layout,
        float X,
        float Y,
        float Width,
        float BaselineOffset,
        float HitLeft,
        float HitRight);

    private readonly record struct LineToken(
        string Text,
        bool IsWhitespace,
        bool IsGlued,
        string[] Graphemes);

    private readonly record struct ShapedUnit(
        float Width,
        TextLayout[] Layouts,
        float[] LocalX,
        float[] BaselineOffsets,
        float[] GlyphWidths);

    private readonly List<GlyphEntry> _glyphs = new(64);
    private List<List<LineToken>> _parsedLines = new();
    private string? _parsedText;
    private int _letterCount;
    private float _lineHeight;
    private int _lineCount;
    private float _baseline;
    private Size _measuredSize;
    private float _lastFontSize = 24f;
    private bool _layoutDirty = true;

    // Layout cache key
    private TextEngine? _lastTextEngine;
    private object? _lastFontGroup;
    private float _cachedFontSize = float.NaN;
    private int _cachedFontWeight;
    private float _cachedLetterSpacing = float.NaN;
    private float _cachedLeading = float.NaN;
    private double _cachedMaxWidth = double.NaN;
    private string? _cachedLayoutText;
    private float _chWidth;
    private float _chFontSize = float.NaN;
    private int _chFontWeight;
    private object? _chFontGroup;

    // Zero-allocation 64-step OKLab color lift LUT
    private readonly Color[] _liftColors = new Color[LiftColorSteps + 1];
    private readonly bool[] _liftColorPopulated = new bool[LiftColorSteps + 1];
    private Color _cachedFromColor;
    private Color _cachedToColor;
    private bool _liftLutValid;

    internal int LetterCount => _letterCount;
    internal int LineCount => _lineCount;
    internal float Baseline => _baseline;
    internal float LineHeight => _lineHeight;
    internal float LastFontSize => _lastFontSize;

    /// <summary>Splits <paramref name="text"/> into Unicode grapheme clusters (combining marks and emoji stay intact).</summary>
    internal static List<string> SegmentGraphemes(string text)
    {
        var result = new List<string>(text.Length);
        if (string.IsNullOrEmpty(text))
        {
            return result;
        }
        var enumerator = StringInfo.GetTextElementEnumerator(text);
        while (enumerator.MoveNext())
        {
            result.Add(enumerator.GetTextElement());
        }
        return result;
    }

    /// <summary>Parses <paramref name="text"/> into wrapped line tokens and returns the total animated grapheme count.</summary>
    internal int SyncParsedText(string text)
    {
        if (string.Equals(_parsedText, text, StringComparison.Ordinal))
        {
            return _letterCount;
        }

        var (lines, count) = TokenizeText(text);
        _parsedText = text;
        _parsedLines = lines;
        _letterCount = count;
        _layoutDirty = true;
        _cachedLayoutText = null;
        return count;
    }

    internal void InvalidateLayoutCache()
    {
        _layoutDirty = true;
        _cachedLayoutText = null;
    }

    internal Rect LetterBounds(int index)
    {
        var g = _glyphs[index];
        return new Rect(g.HitLeft, g.Y, g.HitRight - g.HitLeft, _lineHeight);
    }

    internal string LetterText(int index) => _glyphs[index].Grapheme;

    internal int HitTestLetter(Point point)
    {
        if (_layoutDirty || _glyphs.Count == 0)
        {
            return -1;
        }
        float lh = _lineHeight;
        for (int i = 0; i < _glyphs.Count; i++)
        {
            var g = _glyphs[i];
            if (point.Y >= g.Y && point.Y < g.Y + lh &&
                point.X >= g.HitLeft && point.X < g.HitRight)
            {
                return i;
            }
        }
        return -1;
    }

    internal Size Measure(
        TextEngine textEngine,
        ComputedStyle? style,
        ArcDesignTokens tokens,
        string text,
        double maxWidthInChars,
        double trackingEm,
        double leading,
        float availableWidth)
    {
        EnsureLayout(textEngine, style, tokens, text, maxWidthInChars, trackingEm, leading, availableWidth);
        return _measuredSize;
    }

    internal void Paint(
        DrawingContext dc,
        Rect contentBox,
        TextEngine textEngine,
        ComputedStyle? style,
        ArcDesignTokens tokens,
        string text,
        double maxWidthInChars,
        double trackingEm,
        double leading,
        WaveTextEngine engine,
        WaveTextVariant variant,
        double amplitudeEm,
        double frequency,
        bool isPlaying,
        bool ambientActive,
        Color? waveColorOverride)
    {
        if (contentBox.Width <= 0.5f || contentBox.Height <= 0.5f)
        {
            return;
        }

        if (_layoutDirty)
        {
            EnsureLayout(textEngine, style, tokens, text, maxWidthInChars, trackingEm, leading, contentBox.Width);
        }

        if (_glyphs.Count == 0)
        {
            return;
        }

        Color baseColor = ResolveForeground(style, tokens);
        Color waveColor = waveColorOverride ?? tokens.Accent;
        var basePaint = new Paint(baseColor);

        float ox = contentBox.X;
        float oy = contentBox.Y;

        int count = Math.Min(_glyphs.Count, engine.LetterCount);

        // Resting fast path: zero transforms, zero color blends, zero allocations
        if (!isPlaying && !ambientActive)
        {
            for (int i = 0; i < count; i++)
            {
                var g = _glyphs[i];
                g.Layout.Paint(dc, new Point(ox + g.X, oy + g.Y + g.BaselineOffset), basePaint);
            }
            return;
        }

        var bodies = engine.Bodies;
        float em = _lastFontSize > 0.5f ? _lastFontSize : 16f;
        float lineHeight = _lineHeight;
        double safeAmp = amplitudeEm > 0.0 && double.IsFinite(amplitudeEm) ? amplitudeEm : 0.0;
        double ambientPhase = engine.AmbientPhase;
        double safeFreq = Math.Clamp(frequency, 0.1, 2.0);

        for (int i = 0; i < count; i++)
        {
            var g = _glyphs[i];
            var origin = new Point(ox + g.X, oy + g.Y + g.BaselineOffset);
            ref readonly var body = ref bodies[i];

            double xEm = body.Active ? body.X : 0.0;
            double yEm = body.Active ? body.Y : 0.0;
            double rotDeg = body.Active ? body.Rotation : 0.0;
            double sx = 1.0;
            double sy = 1.0;

            if (body.Active && variant == WaveTextVariant.Bounce)
            {
                (sx, sy) = WaveTextEngine.ComputeBounceScale(body.Vy, body.Squash);
            }

            if (ambientActive && safeAmp > 0.0)
            {
                // Gentle traveling ambient sine wave combined smoothly with interactive physics impulses
                yEm += Math.Sin(ambientPhase + i * safeFreq) * (safeAmp * 0.45);
            }

            bool hasTransform = Math.Abs(xEm) > 1e-4 || Math.Abs(yEm) > 1e-4 ||
                                Math.Abs(rotDeg) > 1e-3 || Math.Abs(sx - 1.0) > 1e-4 || Math.Abs(sy - 1.0) > 1e-4;

            if (!hasTransform)
            {
                g.Layout.Paint(dc, origin, basePaint);
                continue;
            }

            float dx = (float)(xEm * em);
            float dy = (float)(yEm * em);

            // Pivot at 50% horizontal, 88% vertical (baseline foot) so bounce squashes cleanly onto the floor.
            float pivotX = ox + g.X + g.Width * 0.5f;
            float pivotY = oy + g.Y + lineHeight * 0.88f;

            var matrix = Matrix3x2.CreateTranslation(-pivotX, -pivotY);
            if (Math.Abs(sx - 1.0) > 1e-4 || Math.Abs(sy - 1.0) > 1e-4)
            {
                matrix *= Matrix3x2.CreateScale((float)sx, (float)sy);
            }
            if (Math.Abs(rotDeg) > 1e-3)
            {
                matrix *= Matrix3x2.CreateRotation((float)(rotDeg * (Math.PI / 180.0)));
            }
            matrix *= Matrix3x2.CreateTranslation(pivotX + dx, pivotY + dy);

            double lift = WaveTextEngine.ComputeLift(xEm, yEm, safeAmp);
            Paint glyphPaint = lift <= 0.0 || baseColor == waveColor
                ? basePaint
                : new Paint(GetLiftColor(baseColor, waveColor, lift));

            dc.Save();
            dc.Transform(in matrix);
            g.Layout.Paint(dc, origin, glyphPaint);
            dc.Restore();
        }
    }

    private Color GetLiftColor(Color from, Color to, double lift)
    {
        if (!_liftLutValid || _cachedFromColor != from || _cachedToColor != to)
        {
            Array.Clear(_liftColorPopulated);
            _cachedFromColor = from;
            _cachedToColor = to;
            _liftLutValid = true;
        }

        int bucket = Math.Clamp((int)Math.Round(lift * LiftColorSteps), 1, LiftColorSteps);
        if (!_liftColorPopulated[bucket])
        {
            double t = (double)bucket / LiftColorSteps;
            _liftColors[bucket] = ArcColor.LerpOklab(from, to, t);
            _liftColorPopulated[bucket] = true;
        }
        return _liftColors[bucket];
    }

    private void EnsureLayout(
        TextEngine engine,
        ComputedStyle? style,
        ArcDesignTokens tokens,
        string text,
        double maxWidthInChars,
        double trackingEm,
        double leading,
        float availableWidth)
    {
        SyncParsedText(text);

        float fontSize = style is not null && float.IsFinite(style.FontSize) && style.FontSize > 0.5f
            ? style.FontSize
            : (float)tokens.TypeXL;

        int fontWeightVal = style is not null && float.IsFinite(style.FontWeight) && style.FontWeight > 0f
            ? (int)Math.Round(Math.Clamp(style.FontWeight, 1f, 1000f))
            : 500;

        float safeLeading = leading > 0.0 && double.IsFinite(leading) ? (float)leading : 1.1f;
        float cssSpacing = style is not null && float.IsFinite(style.LetterSpacing) ? style.LetterSpacing : 0f;
        float letterSpacing = double.IsFinite(trackingEm) && Math.Abs(trackingEm) > 1e-6
            ? (float)(trackingEm * fontSize)
            : cssSpacing;

        object? fontGroup = style?.FontGroup;
        IReadOnlyList<string> families = ExtractFontFamilies(style);

        var textStyle = new TextStyle
        {
            FontFamilies = families,
            FontSize = fontSize,
            FontWeight = new FontWeight(fontWeightVal),
            Color = Color.Black,
            LetterSpacing = letterSpacing,
        };
        var paraStyle = new ParagraphStyle { TextStyle = textStyle, MaxLines = 1 };

        double limit = float.IsFinite(availableWidth) && availableWidth > 0f
            ? availableWidth
            : double.PositiveInfinity;

        if (maxWidthInChars > 0.0 && double.IsFinite(maxWidthInChars))
        {
            if (_chWidth <= 0f || !ReferenceEquals(_chFontGroup, fontGroup) ||
                MathF.Abs(_chFontSize - fontSize) > 0.05f || _chFontWeight != fontWeightVal)
            {
                _chFontGroup = fontGroup;
                _chFontSize = fontSize;
                _chFontWeight = fontWeightVal;
                var zeroLayout = engine.CreateLayout("0", paraStyle, float.PositiveInfinity);
                _chWidth = MathF.Max(1f, zeroLayout.Width);
            }
            limit = Math.Min(limit, maxWidthInChars * _chWidth);
        }

        double roundedWidth = double.IsInfinity(limit) || double.IsNaN(limit)
            ? double.PositiveInfinity
            : Math.Round(Math.Max(0.0, limit), 1);

        if (!_layoutDirty &&
            ReferenceEquals(_lastTextEngine, engine) &&
            ReferenceEquals(_lastFontGroup, fontGroup) &&
            MathF.Abs(_cachedFontSize - fontSize) <= 0.05f &&
            _cachedFontWeight == fontWeightVal &&
            MathF.Abs(_cachedLetterSpacing - letterSpacing) <= 0.01f &&
            MathF.Abs(_cachedLeading - safeLeading) <= 0.001f &&
            _cachedMaxWidth.Equals(roundedWidth) &&
            string.Equals(_cachedLayoutText, text, StringComparison.Ordinal))
        {
            return;
        }

        _lastTextEngine = engine;
        _lastFontGroup = fontGroup;
        _cachedFontSize = fontSize;
        _cachedFontWeight = fontWeightVal;
        _cachedLetterSpacing = letterSpacing;
        _cachedLeading = safeLeading;
        _cachedMaxWidth = roundedWidth;
        _cachedLayoutText = text;
        _lastFontSize = fontSize;

        _glyphs.Clear();
        _lineHeight = fontSize * safeLeading;

        if (_parsedLines.Count == 0)
        {
            _lineCount = 0;
            _baseline = fontSize * 0.85f;
            _measuredSize = new Size(1f, MathF.Ceiling(_lineHeight));
            _layoutDirty = false;
            return;
        }

        float y = 0f;
        float widest = 0f;
        int lineCount = 0;
        float firstBaseline = 0f;
        bool hasBaseline = false;

        for (int l = 0; l < _parsedLines.Count; l++)
        {
            var tokensList = _parsedLines[l];
            if (tokensList.Count == 0)
            {
                y += _lineHeight;
                lineCount++;
                continue;
            }

            float x = 0f;
            float pendingSpace = 0f;
            bool hasContentOnLine = false;

            for (int t = 0; t < tokensList.Count; t++)
            {
                var token = tokensList[t];
                if (token.IsWhitespace)
                {
                    float wsWidth = MeasureWhitespace(engine, token.Text, paraStyle, fontSize);
                    if (!hasContentOnLine)
                    {
                        x += wsWidth;
                    }
                    else
                    {
                        pendingSpace += wsWidth;
                    }
                    continue;
                }

                var unit = ShapeUnit(engine, in token, paraStyle, fontSize, out float unitBaseline);
                if (!hasBaseline && unitBaseline > 0f)
                {
                    firstBaseline = unitBaseline;
                    hasBaseline = true;
                }

                float gap = token.IsGlued ? 0f : pendingSpace;
                if (hasContentOnLine && !double.IsInfinity(roundedWidth) && x + gap + unit.Width > roundedWidth + 0.5)
                {
                    widest = MathF.Max(widest, x);
                    x = 0f;
                    pendingSpace = 0f;
                    y += _lineHeight;
                    lineCount++;
                    hasContentOnLine = false;
                    gap = 0f;
                }

                x += gap;
                pendingSpace = 0f;
                PlaceUnitGlyphs(in token, in unit, x, y);
                x += unit.Width;
                hasContentOnLine = true;
            }

            x += pendingSpace;
            widest = MathF.Max(widest, x);
            y += _lineHeight;
            lineCount++;
        }

        _lineCount = lineCount;
        _baseline = hasBaseline ? firstBaseline : fontSize * 0.85f;
        _measuredSize = new Size(MathF.Max(1f, MathF.Ceiling(widest)), MathF.Max(1f, MathF.Ceiling(y)));
        _layoutDirty = false;
    }

    private static float MeasureWhitespace(TextEngine engine, string whitespace, ParagraphStyle paraStyle, float fontSize)
    {
        var layout = engine.CreateLayout(whitespace, paraStyle, float.PositiveInfinity);
        if (layout.Width > 0.1f)
        {
            return layout.Width;
        }
        // Fallback when shaping trims trailing ASCII spaces
        var nbsp = engine.CreateLayout("\u00A0", paraStyle, float.PositiveInfinity);
        float single = nbsp.Width > 0.1f ? nbsp.Width : fontSize * 0.28f;
        return single * whitespace.Length;
    }

    private static ShapedUnit ShapeUnit(
        TextEngine engine,
        in LineToken token,
        ParagraphStyle paraStyle,
        float fontSize,
        out float wordBaseline)
    {
        var graphemes = token.Graphemes;
        int count = graphemes.Length;
        if (count == 1)
        {
            var single = engine.CreateLayout(graphemes[0], paraStyle, float.PositiveInfinity);
            wordBaseline = float.IsFinite(single.FirstBaseline) && single.FirstBaseline > 0f
                ? single.FirstBaseline
                : fontSize * 0.8f;
            float w = single.Width;
            return new ShapedUnit(w, [single], [0f], [0f], [w]);
        }

        var wordLayout = engine.CreateLayout(token.Text, paraStyle, float.PositiveInfinity);
        float unitWidth = wordLayout.Width;
        wordBaseline = float.IsFinite(wordLayout.FirstBaseline) && wordLayout.FirstBaseline > 0f
            ? wordLayout.FirstBaseline
            : fontSize * 0.8f;

        var layouts = new TextLayout[count];
        var localX = new float[count];
        var baselineOffsets = new float[count];
        var glyphWidths = new float[count];
        int prefixLen = 0;

        for (int i = 0; i < count; i++)
        {
            if (i == 0)
            {
                localX[0] = 0f;
            }
            else
            {
                prefixLen += graphemes[i - 1].Length;
                var prefix = engine.CreateLayout(token.Text[..prefixLen], paraStyle, float.PositiveInfinity);
                localX[i] = prefix.Width;
            }

            var glyphLayout = engine.CreateLayout(graphemes[i], paraStyle, float.PositiveInfinity);
            layouts[i] = glyphLayout;
            glyphWidths[i] = glyphLayout.Width;
            float glyphBaseline = float.IsFinite(glyphLayout.FirstBaseline) && glyphLayout.FirstBaseline > 0f
                ? glyphLayout.FirstBaseline
                : wordBaseline;
            baselineOffsets[i] = wordBaseline - glyphBaseline;
        }

        return new ShapedUnit(unitWidth, layouts, localX, baselineOffsets, glyphWidths);
    }

    private void PlaceUnitGlyphs(in LineToken token, in ShapedUnit unit, float wordX, float wordY)
    {
        int count = unit.Layouts.Length;
        for (int i = 0; i < count; i++)
        {
            float gx = wordX + unit.LocalX[i];
            float gw = unit.GlyphWidths[i];
            float hitLeft = gx;
            float hitRight = i + 1 < count
                ? wordX + unit.LocalX[i + 1]
                : wordX + unit.Width;
            if (hitRight < hitLeft + 1f)
            {
                hitRight = hitLeft + MathF.Max(gw, 1f);
            }

            _glyphs.Add(new GlyphEntry(
                token.Graphemes[i],
                unit.Layouts[i],
                gx,
                wordY,
                gw,
                unit.BaselineOffsets[i],
                hitLeft,
                hitRight));
        }
    }

    private static (List<List<LineToken>> Lines, int LetterCount) TokenizeText(string text)
    {
        var lines = new List<List<LineToken>>();
        if (string.IsNullOrEmpty(text))
        {
            return (lines, 0);
        }

        string normalized = text.Replace("\r\n", "\n", StringComparison.Ordinal).Replace('\r', '\n');
        var rawLines = normalized.Split('\n');
        int totalLetters = 0;

        for (int l = 0; l < rawLines.Length; l++)
        {
            string rawLine = rawLines[l];
            var tokens = new List<LineToken>();
            int pos = 0;

            while (pos < rawLine.Length)
            {
                if (char.IsWhiteSpace(rawLine[pos]))
                {
                    int end = pos + 1;
                    while (end < rawLine.Length && char.IsWhiteSpace(rawLine[end]))
                    {
                        end++;
                    }
                    tokens.Add(new LineToken(rawLine[pos..end], IsWhitespace: true, IsGlued: false, Array.Empty<string>()));
                    pos = end;
                    continue;
                }

                int runEnd = pos + 1;
                while (runEnd < rawLine.Length && !char.IsWhiteSpace(rawLine[runEnd]))
                {
                    runEnd++;
                }

                var graphemes = SegmentGraphemes(rawLine[pos..runEnd]);
                int start = 0;
                bool firstInRun = true;
                for (int g = 1; g <= graphemes.Count; g++)
                {
                    if (g < graphemes.Count && !BreaksBefore(graphemes[g - 1], graphemes[g]))
                    {
                        continue;
                    }
                    int sliceCount = g - start;
                    var slice = new string[sliceCount];
                    for (int k = 0; k < sliceCount; k++)
                    {
                        slice[k] = graphemes[start + k];
                    }
                    string unitText = sliceCount == 1 ? slice[0] : string.Concat(slice);
                    tokens.Add(new LineToken(unitText, IsWhitespace: false, IsGlued: !firstInRun, slice));
                    totalLetters += sliceCount;
                    firstInRun = false;
                    start = g;
                }
                pos = runEnd;
            }

            lines.Add(tokens);
        }

        return (lines, totalLetters);
    }

    private static bool BreaksBefore(string previous, string next)
    {
        if (previous.Length == 1 && IsOpeningPunctuation(previous[0]))
        {
            return false;
        }
        if (next.Length == 1 && IsClosingPunctuation(next[0]))
        {
            return false;
        }
        return IsCjkGrapheme(previous) || IsCjkGrapheme(next);
    }

    private static bool IsCjkGrapheme(string grapheme)
    {
        if (grapheme.Length == 0)
        {
            return false;
        }
        char c = grapheme[0];
        return c is >= '\u3000' and <= '\u30FF'
            or >= '\u3400' and <= '\u4DBF'
            or >= '\u4E00' and <= '\u9FFF'
            or >= '\uAC00' and <= '\uD7AF'
            or >= '\uF900' and <= '\uFAFF'
            or >= '\uFF00' and <= '\uFFEF';
    }

    private static bool IsOpeningPunctuation(char c) => "（《〈「『【〔［｛“‘".Contains(c);

    private static bool IsClosingPunctuation(char c) => "，。、！？；：）》〉」』】〕］｝”’…·".Contains(c);

    private static IReadOnlyList<string> ExtractFontFamilies(ComputedStyle? style)
    {
        if (style is null)
        {
            return s_defaultDisplayFonts;
        }
        var families = style.FontFamily.Families;
        if (families.Count == 0)
        {
            return s_defaultDisplayFonts;
        }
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
            if (resolved.A > 0f)
            {
                return resolved;
            }
        }
        return tokens.Foreground;
    }
}
