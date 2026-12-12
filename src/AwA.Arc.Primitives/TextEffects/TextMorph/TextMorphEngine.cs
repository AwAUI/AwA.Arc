using System;
using System.Collections.Generic;
using AwA.Arc.Motion;

namespace AwA.Arc;

/// <summary>How <see cref="TextMorph"/> pairs tokens between the old and new text (1:1 TKCode.Arc + word mode).</summary>
public enum TextMorphMatching
{
    /// <summary>By character and occurrence: the second "i" pairs with the second "i" (official Arc TextMorph default).</summary>
    Occurrence,

    /// <summary>Shared leading and trailing runs (&gt;= 2 characters) keep their identity; the middle is replaced (official Arc CopyButton / ActionButton).</summary>
    PrefixSuffix,

    /// <summary>Word-level occurrence matching: shared words smoothly glide to their new X/Y positions across single or wrapped lines.</summary>
    Word,
}

/// <summary>
/// Pure-math kinetic morph engine for <see cref="TextMorph"/>, ported 1:1 from official
/// <c>TKCode.Arc/TextEffects/TextMorph/TextMorph.cs</c> and <c>TextMorphToken.cs</c>.
/// Tracks per-token identity keys, analytical damped harmonic oscillator <see cref="SpringSolver"/> X/Y/Width/Height
/// springs (preserving velocity on mid-flight retargets), staggered cubic-bezier enter/exit tracks, and clean settle
/// detection with zero per-frame allocations.
/// </summary>
internal sealed class TextMorphEngine
{
    internal static readonly TimeSpan FrameInterval = TimeSpan.FromMilliseconds(16);
    internal const double MaxFrameDt = 0.05;

    // Official TKCode.Arc TextMorph timing & TextMorphToken defaults
    internal const double DefaultEnterRiseEm = 0.14;
    internal const double DefaultExitLiftEm = 0.10;
    internal const double DefaultBlurRadius = 4.0;
    internal const double EnterDurationSeconds = 0.28;
    internal const double EnterDelayBaseSeconds = 0.05;
    internal const double EnterDelayStepSeconds = 0.032; // 0.016 * 2
    internal const int EnterDelayMaxIndex = 8;
    internal const double EnterScaleFrom = 0.80;
    internal const double ExitScaleDelta = 0.14;

    private const double PositionRestDelta = 0.08;
    private const double PositionRestSpeed = 0.6;
    private const double SizeRestDelta = 0.08;
    private const double SizeRestSpeed = 0.6;
    private const double MaxSpringRunSeconds = 1.6;

    internal struct SpringTrack
    {
        public double Current;
        public double Target;
        public double Velocity;
        public double X0;
        public double V0;
        public double Elapsed;
        public SpringSpec Spec;
        public bool IsRunning;

        public void Jump(double value)
        {
            Current = value;
            Target = value;
            Velocity = 0.0;
            X0 = 0.0;
            V0 = 0.0;
            Elapsed = 0.0;
            IsRunning = false;
        }

        public void Start(double target, in SpringSpec spec, double restDelta)
        {
            if (Math.Abs(Current - target) < restDelta && Math.Abs(Velocity) < 0.05)
            {
                Jump(target);
                return;
            }
            Target = target;
            X0 = Current - target;
            V0 = Velocity;
            Elapsed = 0.0;
            Spec = spec;
            IsRunning = true;
        }

        public bool Step(double dt, double restDelta, double restSpeed)
        {
            if (!IsRunning) return false;
            Elapsed += dt;
            var (dx, v) = SpringSolver.Evaluate(Spec, X0, V0, Elapsed);
            Current = Target + dx;
            Velocity = v;

            if ((Math.Abs(dx) <= restDelta && Math.Abs(v) <= restSpeed) || Elapsed >= MaxSpringRunSeconds)
            {
                Jump(Target);
                return false;
            }
            return true;
        }
    }

    internal struct TweenTrack
    {
        public double Value;
        public double Elapsed;
        public double Delay;
        public double Duration;
        public InViewTitleEngine.EasingKind Easing;
        public bool IsRunning;

        public void Jump(double value)
        {
            Value = value;
            Elapsed = Duration;
            IsRunning = false;
        }

        public void Start(double duration, InViewTitleEngine.EasingKind easing, double delay = 0.0)
        {
            Value = 0.0;
            Elapsed = 0.0;
            Delay = delay;
            Duration = Math.Max(duration, 1e-6);
            Easing = easing;
            IsRunning = true;
        }

        public bool Step(double dt)
        {
            if (!IsRunning) return false;
            Elapsed += dt;
            double p = (Elapsed - Delay) / Duration;
            if (p <= 0.0)
            {
                Value = 0.0;
                return true;
            }
            if (p >= 1.0)
            {
                Value = 1.0;
                IsRunning = false;
                return false;
            }
            Value = InViewTitleEngine.EvaluateEasing(Easing, p);
            return true;
        }
    }

    internal sealed class MorphGlyph
    {
        public required string Key { get; init; }
        public required string Text { get; init; }
        public float Width { get; set; }
        public float Height { get; set; }
        public SpringTrack X;
        public SpringTrack Y;
        public bool Placed { get; set; }
        public TweenTrack Enter;
        public bool HasEnter { get; set; }
        public TweenTrack Exit;
        public bool Leaving { get; set; }
    }

    private readonly List<MorphGlyph> _glyphs = new();
    private readonly Dictionary<string, MorphGlyph> _reusableMap = new(32, StringComparer.Ordinal);
    private readonly Dictionary<string, int> _seenCounts = new(32, StringComparer.Ordinal);

    private SpringTrack _widthTrack;
    private SpringTrack _heightTrack;
    private bool _hasContainerSize;
    private bool _needsRelayout;
    private bool _pendingAnimate;
    private bool _diffActive;

    private string _text = "";
    private TextMorphMatching _matching = TextMorphMatching.Occurrence;
    private ArcSpring _spring = ArcSpring.Morph;
    private int _sequence;

    internal IReadOnlyList<MorphGlyph> Glyphs => _glyphs;
    internal string Text => _text;
    internal bool NeedsRelayout => _needsRelayout;
    internal bool IsDiffActive => _diffActive;

    internal double CurrentWidth => _hasContainerSize ? _widthTrack.Current : 0.0;
    internal double TargetWidth => _hasContainerSize ? _widthTrack.Target : 0.0;
    internal double CurrentHeight => _hasContainerSize ? _heightTrack.Current : 0.0;
    internal double TargetHeight => _hasContainerSize ? _heightTrack.Target : 0.0;

    internal int ActiveGlyphCount
    {
        get
        {
            int count = 0;
            for (int i = 0; i < _glyphs.Count; i++)
            {
                if (!_glyphs[i].Leaving) count++;
            }
            return count;
        }
    }

    internal int LeavingGlyphCount
    {
        get
        {
            int count = 0;
            for (int i = 0; i < _glyphs.Count; i++)
            {
                if (_glyphs[i].Leaving) count++;
            }
            return count;
        }
    }

    internal bool IsMoving
    {
        get
        {
            if (_widthTrack.IsRunning || _heightTrack.IsRunning) return true;
            for (int i = 0; i < _glyphs.Count; i++)
            {
                var g = _glyphs[i];
                if (g.X.IsRunning || g.Y.IsRunning || g.Enter.IsRunning || g.Exit.IsRunning)
                {
                    return true;
                }
            }
            return false;
        }
    }

    internal void Configure(TextMorphMatching matching, ArcSpring spring)
    {
        _matching = matching;
        _spring = spring;
    }

    /// <summary>
    /// Synchronizes target text, pairing shared glyphs/words by identity key and spawning enter/exit tracks.
    /// Returns true if the glyph list changed.
    /// </summary>
    internal bool SyncText(string nextText, bool animate, out bool hasDiffChange)
    {
        nextText ??= "";
        hasDiffChange = false;

        if (string.Equals(_text, nextText, StringComparison.Ordinal) && _glyphs.Count > 0)
        {
            return false;
        }

        string previous = _text;
        _text = nextText;

        var keys = ComputeKeys(nextText, previous, _glyphs, _matching);

        _reusableMap.Clear();
        for (int i = 0; i < _glyphs.Count; i++)
        {
            var g = _glyphs[i];
            if (!g.Leaving)
            {
                _reusableMap[g.Key] = g;
            }
        }

        var ordered = new List<MorphGlyph>(keys.Count + _reusableMap.Count);
        int entering = 0;
        int insertedCount = 0;

        for (int i = 0; i < keys.Count; i++)
        {
            var (key, tokenText) = keys[i];
            if (_reusableMap.Remove(key, out var existing))
            {
                ordered.Add(existing);
                continue;
            }

            insertedCount++;
            var glyph = new MorphGlyph
            {
                Key = key,
                Text = tokenText,
                HasEnter = animate,
            };
            if (animate)
            {
                double delay = EnterDelayBaseSeconds + Math.Min(entering, EnterDelayMaxIndex) * EnterDelayStepSeconds;
                entering++;
                glyph.Enter.Start(EnterDurationSeconds, InViewTitleEngine.EasingKind.Enter, delay);
            }
            else
            {
                glyph.Enter.Jump(1.0);
            }
            ordered.Add(glyph);
        }

        // Preserve any already-leaving glyphs that are still fading out, plus newly removed glyphs
        if (animate)
        {
            double exitDuration = ArcMotionPresets.Exit.TotalSeconds;
            for (int i = 0; i < _glyphs.Count; i++)
            {
                var g = _glyphs[i];
                if (g.Leaving && g.Exit.IsRunning)
                {
                    ordered.Add(g);
                }
            }
            foreach (var gone in _reusableMap.Values)
            {
                gone.Leaving = true;
                gone.X.Jump(gone.X.Current);
                gone.Y.Jump(gone.Y.Current);
                gone.Exit.Start(exitDuration, InViewTitleEngine.EasingKind.Standard);
                ordered.Add(gone);
            }
        }

        bool removedAny = _reusableMap.Count > 0;
        _reusableMap.Clear();

        _glyphs.Clear();
        _glyphs.AddRange(ordered);

        hasDiffChange = animate && (insertedCount > 0 || removedAny);
        _diffActive = hasDiffChange;
        _needsRelayout = true;
        _pendingAnimate = animate;
        return true;
    }

    /// <summary>
    /// Applies measured target positions for every active glyph and target container dimensions,
    /// starting velocity-preserving springs for moved tokens and container width/height.
    /// </summary>
    internal void ApplyMeasuredLayout(
        ReadOnlySpan<(float X, float Y, float W, float H)> activeRects,
        float totalWidth,
        float totalHeight,
        bool forceJump = false)
    {
        bool animate = _pendingAnimate && !forceJump;
        var spec = ArcMotionPresets.Get(_spring);

        int activeIdx = 0;
        for (int i = 0; i < _glyphs.Count; i++)
        {
            var glyph = _glyphs[i];
            if (glyph.Leaving) continue;
            if (activeIdx >= activeRects.Length) break;

            var (tx, ty, tw, th) = activeRects[activeIdx++];
            glyph.Width = tw;
            glyph.Height = th;

            if (!glyph.Placed || !animate)
            {
                glyph.X.Jump(tx);
                glyph.Y.Jump(ty);
                glyph.Placed = true;
            }
            else
            {
                if (Math.Abs(glyph.X.Target - tx) > 0.01 || Math.Abs(glyph.X.Current - tx) > 0.01)
                {
                    glyph.X.Start(tx, spec, PositionRestDelta);
                }
                if (Math.Abs(glyph.Y.Target - ty) > 0.01 || Math.Abs(glyph.Y.Current - ty) > 0.01)
                {
                    glyph.Y.Start(ty, spec, PositionRestDelta);
                }
            }
        }

        if (!_hasContainerSize || !animate)
        {
            _widthTrack.Jump(totalWidth);
            _heightTrack.Jump(totalHeight);
            _hasContainerSize = true;
        }
        else
        {
            if (Math.Abs(_widthTrack.Target - totalWidth) > 0.5 || Math.Abs(_widthTrack.Current - totalWidth) > 0.5)
            {
                _widthTrack.Start(totalWidth, spec, SizeRestDelta);
            }
            if (Math.Abs(_heightTrack.Target - totalHeight) > 0.5 || Math.Abs(_heightTrack.Current - totalHeight) > 0.5)
            {
                _heightTrack.Start(totalHeight, spec, SizeRestDelta);
            }
        }

        _needsRelayout = false;
        _pendingAnimate = false;
    }

    internal bool SettleAll(out bool sizeChanged, out bool diffSettled)
    {
        sizeChanged = false;
        diffSettled = _diffActive;
        _diffActive = false;

        if (_widthTrack.IsRunning)
        {
            _widthTrack.Jump(_widthTrack.Target);
            sizeChanged = true;
        }
        if (_heightTrack.IsRunning)
        {
            _heightTrack.Jump(_heightTrack.Target);
            sizeChanged = true;
        }

        for (int i = _glyphs.Count - 1; i >= 0; i--)
        {
            var g = _glyphs[i];
            if (g.Leaving)
            {
                _glyphs.RemoveAt(i);
                continue;
            }
            if (g.X.IsRunning) g.X.Jump(g.X.Target);
            if (g.Y.IsRunning) g.Y.Jump(g.Y.Target);
            if (g.Enter.IsRunning) g.Enter.Jump(1.0);
            g.HasEnter = false;
        }

        return sizeChanged || diffSettled;
    }

    internal bool Step(double dt, out bool sizeChanged, out bool diffSettled)
    {
        sizeChanged = false;
        diffSettled = false;

        double prevW = _widthTrack.Current;
        double prevH = _heightTrack.Current;

        bool wRunning = _widthTrack.Step(dt, SizeRestDelta, SizeRestSpeed);
        bool hRunning = _heightTrack.Step(dt, SizeRestDelta, SizeRestSpeed);

        if (Math.Abs(_widthTrack.Current - prevW) > 0.05 || Math.Abs(_heightTrack.Current - prevH) > 0.05)
        {
            sizeChanged = true;
        }

        bool anyRunning = wRunning || hRunning;
        bool anyEnterOrExitRunning = false;

        for (int i = _glyphs.Count - 1; i >= 0; i--)
        {
            var g = _glyphs[i];
            if (g.Leaving)
            {
                bool exitRunning = g.Exit.Step(dt);
                if (!exitRunning)
                {
                    _glyphs.RemoveAt(i);
                }
                else
                {
                    anyRunning = true;
                    anyEnterOrExitRunning = true;
                }
                continue;
            }

            if (g.X.Step(dt, PositionRestDelta, PositionRestSpeed)) anyRunning = true;
            if (g.Y.Step(dt, PositionRestDelta, PositionRestSpeed)) anyRunning = true;
            if (g.Enter.Step(dt))
            {
                anyRunning = true;
                anyEnterOrExitRunning = true;
            }
            else if (g.HasEnter && g.Enter.Value >= 1.0)
            {
                g.HasEnter = false;
            }
        }

        if (_diffActive && !anyEnterOrExitRunning)
        {
            _diffActive = false;
            diffSettled = true;
        }

        return anyRunning;
    }

    // ---- Keying Strategies (1:1 TKCode.Arc Occurrence, PrefixSuffix, + Word) ------------------

    private List<(string Key, string Text)> ComputeKeys(
        string text,
        string previous,
        List<MorphGlyph> previousGlyphs,
        TextMorphMatching matching)
    {
        if (matching == TextMorphMatching.Word)
        {
            return ComputeWordOccurrenceKeys(text);
        }

        int len = text.Length;
        var result = new List<(string, string)>(len);

        if (matching == TextMorphMatching.Occurrence || previousGlyphs.Count == 0 || previous.Length == 0)
        {
            _seenCounts.Clear();
            for (int i = 0; i < len; i++)
            {
                string ch = text.Substring(i, 1);
                int count = _seenCounts.GetValueOrDefault(ch);
                _seenCounts[ch] = count + 1;
                result.Add(($"{ch}-{count}", ch));
            }
            return result;
        }

        // PrefixSuffix matching (1:1 TKCode.Arc TextMorph.cs lines 135-171):
        // Shared leading and trailing runs of at least 2 characters keep their exact glyph identity.
        int minLen = Math.Min(previous.Length, len);
        int start = 0;
        while (start < minLen && previous[start] == text[start])
        {
            start++;
        }

        int end = 0;
        while (end < previous.Length - start && end < len - start &&
               previous[previous.Length - 1 - end] == text[len - 1 - end])
        {
            end++;
        }

        if (start < 2) start = 0;
        if (end < 2) end = 0;

        var live = new List<MorphGlyph>(previousGlyphs.Count);
        for (int i = 0; i < previousGlyphs.Count; i++)
        {
            if (!previousGlyphs[i].Leaving) live.Add(previousGlyphs[i]);
        }

        _sequence++;
        for (int i = 0; i < len; i++)
        {
            string ch = text.Substring(i, 1);
            if (i < start && i < live.Count)
            {
                result.Add((live[i].Key, ch));
            }
            else if (i >= len - end && live.Count - (len - i) >= 0)
            {
                result.Add((live[live.Count - (len - i)].Key, ch));
            }
            else
            {
                result.Add(($"{_sequence}:{i}", ch));
            }
        }
        return result;
    }

    private List<(string Key, string Text)> ComputeWordOccurrenceKeys(string text)
    {
        var result = new List<(string, string)>();
        if (string.IsNullOrEmpty(text)) return result;

        _seenCounts.Clear();
        int i = 0;
        int n = text.Length;
        while (i < n)
        {
            int start = i;
            if (text[i] == '\n')
            {
                i++;
            }
            else if (char.IsWhiteSpace(text[i]))
            {
                while (i < n && char.IsWhiteSpace(text[i]) && text[i] != '\n') i++;
            }
            else if (InViewTitleEngine.IsCjk(text[i]))
            {
                i++;
            }
            else
            {
                while (i < n && !char.IsWhiteSpace(text[i]) && !InViewTitleEngine.IsCjk(text[i])) i++;
            }

            string tok = text.Substring(start, i - start);
            int count = _seenCounts.GetValueOrDefault(tok);
            _seenCounts[tok] = count + 1;
            result.Add(($"w:{tok}-{count}", tok));
        }

        return result;
    }
}
