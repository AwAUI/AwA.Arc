using System;
using System.Collections.Generic;
using AwA.Arc.Motion;

namespace AwA.Arc;

/// <summary>How an <see cref="InViewTitle"/> reveals itself (1:1 port of official <c>TKCode.Arc.InViewTitleVariant</c>).</summary>
public enum InViewTitleVariant
{
    /// <summary>Each word rises 0.9em out of its own clip.</summary>
    Word,

    /// <summary>Each line (see <see cref="InViewTitle.Lines"/>) rises out of its clip, 80ms apart.</summary>
    Line,

    /// <summary>Words sharpen from an 8px blur while lifting 0.2em (default; suits most headings).</summary>
    Blur,

    /// <summary>Tight letter spacing opens up while each word clears a soft blur.</summary>
    Tracking,

    /// <summary>A soft-edged mask uncovers the title from left to right.</summary>
    Wipe,
}

/// <summary>
/// Pure-math timing, cubic-bezier easing, CJK-aware tokenization, line balancing, and reveal/conceal state machine
/// for <see cref="InViewTitle"/>, ported 1:1 from official <c>TKCode.Arc/TextEffects/InViewTitle</c> and
/// <c>TKCode.Arc/TextEffects/_Shared</c>. Allocates zero objects during animation frames.
/// </summary>
internal sealed class InViewTitleEngine
{
    /// <summary>The visibility trigger threshold: 45% of the title visible (Arc <c>amount: .45</c>).</summary>
    internal const double Threshold = 0.45;

    internal static readonly TimeSpan FrameInterval = TimeSpan.FromMilliseconds(16);
    internal const double MaxFrameDt = 0.05;

    internal enum EasingKind : byte
    {
        Linear,
        Enter,
        Standard,
        Exit,
    }

    private double _elapsed;
    private double _totalDuration;
    private double _hideProgress;
    private double _hideElapsed;
    private bool _hiding;
    private bool _isRevealed;
    private bool _instant = true;
    private int _unitCount;
    private int _revealedCount;

    private InViewTitleVariant _variant = InViewTitleVariant.Blur;
    private int _staggerMs = 60;

    internal bool IsRevealed => _isRevealed;
    internal bool IsInstant => _instant;
    internal bool IsHiding => _hiding;
    internal double Elapsed => _elapsed;
    internal double TotalDuration => _totalDuration;
    internal double HideProgress => _hideProgress;
    internal int UnitCount => _unitCount;
    internal int RevealedCount => _revealedCount;

    internal bool IsAnimating =>
        !_instant &&
        ((_isRevealed && !_hiding && _elapsed < _totalDuration) ||
         (_hiding && _hideProgress < 1.0));

    internal double NormalizedProgress
    {
        get
        {
            if (!_isRevealed) return 0.0;
            if (_instant || _totalDuration <= 1e-6) return 1.0;
            return Math.Clamp(_elapsed / _totalDuration, 0.0, 1.0) * (1.0 - _hideProgress);
        }
    }

    // ---- Official TKCode.Arc Timing Formulas --------------------------------------------------

    /// <summary>Settle duration of the movement track per variant (Arc <c>reveal(..., settle)</c>).</summary>
    internal static double SettleFor(InViewTitleVariant variant) => variant switch
    {
        InViewTitleVariant.Line => 0.86,
        InViewTitleVariant.Tracking or InViewTitleVariant.Wipe => 0.9,
        _ => 0.8,
    };

    /// <summary>
    /// Stagger of word units: 60ms (<c>StaggerWord * 1.5</c>), shortened so the whole stagger stays within 0.4s.
    /// When <paramref name="staggerMsOverride"/> differs from default 60ms, respects the caller's custom cadence
    /// while still honoring the 0.4s total stagger cap.
    /// </summary>
    internal static double WordStep(int words, int staggerMsOverride = 60)
    {
        double baseStep = staggerMsOverride == 60
            ? ArcMotionPresets.StaggerWord.TotalSeconds * 1.5
            : Math.Max(16, staggerMsOverride) / 1000.0;
        return Math.Min(baseStep, 0.4 / Math.Max(words, 1));
    }

    /// <summary>Delay of unit <paramref name="index"/> for a variant.</summary>
    internal static double DelayFor(InViewTitleVariant variant, int index, int units, int staggerMsOverride = 60) => variant switch
    {
        InViewTitleVariant.Line => index * ArcMotionPresets.StaggerLine.TotalSeconds,
        InViewTitleVariant.Tracking => index * ArcMotionPresets.StaggerChar.TotalSeconds * 2.0,
        InViewTitleVariant.Wipe => 0.0,
        _ => index * WordStep(units, staggerMsOverride),
    };

    /// <summary>Eased progress of a track that starts after <paramref name="delay"/> and lasts <paramref name="duration"/>.</summary>
    internal static double Track(double elapsed, double delay, double duration, EasingKind easing)
    {
        double p = (elapsed - delay) / Math.Max(duration, 1e-6);
        if (p <= 0.0) return 0.0;
        if (p >= 1.0) return 1.0;
        return EvaluateEasing(easing, p);
    }

    /// <summary>Eased track progress for unit timing, scaled down while hiding.</summary>
    internal double Progress(double delay, double duration, EasingKind easing)
    {
        double p = Track(_elapsed, delay, duration, easing);
        return p * (1.0 - _hideProgress);
    }

    internal double DelayForUnit(int index, int units) => DelayFor(_variant, index, units, _staggerMs);

    // ---- Official TKCode.Arc Cubic-Bezier Easings --------------------------------------------

    internal static double EvaluateEasing(EasingKind kind, double t) => kind switch
    {
        EasingKind.Enter => EvaluateCubicBezier(0.16, 1.0, 0.30, 1.0, t),
        EasingKind.Standard => EvaluateCubicBezier(0.22, 1.0, 0.36, 1.0, t),
        EasingKind.Exit => EvaluateCubicBezier(0.70, 0.0, 0.84, 0.0, t),
        _ => t,
    };

    /// <summary>Exact Newton-Raphson + bisection cubic-bezier evaluator for <c>cubic-bezier(x1, y1, x2, y2)</c>.</summary>
    internal static double EvaluateCubicBezier(double x1, double y1, double x2, double y2, double x)
    {
        if (x <= 0.0) return 0.0;
        if (x >= 1.0) return 1.0;

        // Solve Bx(u) = x for u in [0, 1]
        double cx = 3.0 * x1;
        double bx = 3.0 * (x2 - x1) - cx;
        double ax = 1.0 - cx - bx;

        double u = x;
        for (int i = 0; i < 6; i++)
        {
            double bxu = ((ax * u + bx) * u + cx) * u - x;
            if (Math.Abs(bxu) < 1e-7) break;
            double dx = (3.0 * ax * u + 2.0 * bx) * u + cx;
            if (Math.Abs(dx) < 1e-7) break;
            u -= bxu / dx;
            if (u < 0.0 || u > 1.0)
            {
                u = Math.Clamp(u, 0.0, 1.0);
                break;
            }
        }

        // Fallback bisection guarantee
        double lo = 0.0, hi = 1.0;
        double err = ((ax * u + bx) * u + cx) * u - x;
        if (Math.Abs(err) > 1e-6)
        {
            u = x;
            for (int i = 0; i < 16; i++)
            {
                double val = ((ax * u + bx) * u + cx) * u;
                if (Math.Abs(val - x) < 1e-7) break;
                if (val < x) lo = u; else hi = u;
                u = 0.5 * (lo + hi);
            }
        }

        double cy = 3.0 * y1;
        double by = 3.0 * (y2 - y1) - cy;
        double ay = 1.0 - cy - by;
        return ((ay * u + by) * u + cy) * u;
    }

    // ---- Official TKCode.Arc CJK-Aware Tokenization & Line Balancing -------------------------

    internal readonly record struct Token(string Text, bool IsGlued);

    internal static List<Token[]> Tokenize(string text)
    {
        var lines = new List<Token[]>();
        if (string.IsNullOrEmpty(text))
        {
            return lines;
        }

        string normalized = text.Contains('\r', StringComparison.Ordinal)
            ? text.Replace("\r\n", "\n", StringComparison.Ordinal)
            : text;

        foreach (string line in normalized.Split('\n'))
        {
            var tokens = new List<Token>();
            foreach (string part in line.Split(' ', StringSplitOptions.RemoveEmptyEntries))
            {
                int start = 0;
                bool isFirst = true;
                for (int i = 1; i <= part.Length; i++)
                {
                    if (i < part.Length && !BreaksBefore(part, i))
                    {
                        continue;
                    }
                    tokens.Add(new Token(part.Substring(start, i - start), !isFirst));
                    isFirst = false;
                    start = i;
                }
            }
            lines.Add(tokens.ToArray());
        }
        return lines;
    }

    internal static int CountUnits(InViewTitleVariant variant, string text, IReadOnlyList<string>? explicitLines)
    {
        if (variant == InViewTitleVariant.Line)
        {
            if (explicitLines is { Count: > 0 }) return explicitLines.Count;
            if (string.IsNullOrEmpty(text)) return 0;
            int lines = 1;
            for (int i = 0; i < text.Length; i++)
            {
                if (text[i] == '\n') lines++;
            }
            return lines;
        }
        if (variant == InViewTitleVariant.Wipe)
        {
            return string.IsNullOrEmpty(text) ? 0 : 1;
        }

        var tokenized = Tokenize(text);
        int total = 0;
        for (int i = 0; i < tokenized.Count; i++)
        {
            total += tokenized[i].Length;
        }
        return total;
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

    internal static bool IsCjk(char c) =>
        c is >= '\u3000' and <= '\u30FF'
          or >= '\u3400' and <= '\u4DBF'
          or >= '\u4E00' and <= '\u9FFF'
          or >= '\uAC00' and <= '\uD7AF'
          or >= '\uF900' and <= '\uFAFF'
          or >= '\uFF00' and <= '\uFFEF';

    private static bool IsOpeningPunctuation(char c) => "（《〈「『【〔［｛“‘".Contains(c);
    private static bool IsClosingPunctuation(char c) => "，。、！？；：）》〉」』】〕］｝”’…·".Contains(c);

    /// <summary>Lines at <paramref name="width"/> with greedy wrapping (1:1 TKCode.Arc <c>CountLines</c>).</summary>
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

    /// <summary>The narrowest width that keeps the greedy line count (CSS <c>text-wrap: balance</c>).</summary>
    internal static double BalanceWidths(IReadOnlyList<double> widths, double space, double maxWidth, IReadOnlyList<bool>? glued = null)
    {
        if (widths.Count == 0) return maxWidth;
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
            double mid = 0.5 * (lo + hi);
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

    // ---- State Transitions --------------------------------------------------------------------

    internal void Configure(InViewTitleVariant variant, int staggerMs, string text, IReadOnlyList<string>? lines)
    {
        _variant = variant;
        _staggerMs = Math.Max(16, staggerMs);
        _unitCount = CountUnits(variant, text, lines);
        double settle = SettleFor(variant);
        _totalDuration = _unitCount > 0
            ? DelayFor(variant, Math.Max(_unitCount - 1, 0), _unitCount, _staggerMs) + settle
            : 0.0;
    }

    internal void ShowInstantly()
    {
        _instant = true;
        _hiding = false;
        _hideProgress = 0.0;
        _hideElapsed = 0.0;
        _elapsed = _totalDuration;
        _isRevealed = true;
        _revealedCount = _unitCount;
    }

    internal void ArmHidden()
    {
        _instant = false;
        _hiding = false;
        _hideProgress = 0.0;
        _hideElapsed = 0.0;
        _elapsed = 0.0;
        _isRevealed = false;
        _revealedCount = 0;
    }

    internal void Reveal(ArcMotionLevel motion)
    {
        if (motion != ArcMotionLevel.Full || _unitCount == 0)
        {
            ShowInstantly();
            return;
        }
        _instant = false;
        _hiding = false;
        _hideProgress = 0.0;
        _hideElapsed = 0.0;
        _elapsed = 0.0;
        _isRevealed = true;
        _revealedCount = ComputeRevealedCount();
    }

    internal void Conceal(ArcMotionLevel motion, bool animated)
    {
        if (!_isRevealed)
        {
            ArmHidden();
            return;
        }
        if (!animated || motion != ArcMotionLevel.Full)
        {
            ArmHidden();
            return;
        }
        _instant = false;
        _hiding = true;
        _hideElapsed = 0.0;
        _hideProgress = 0.0;
    }

    internal bool Step(double dt, out bool revealedCountChanged, out bool revealedStateChanged)
    {
        revealedCountChanged = false;
        revealedStateChanged = false;

        if (_instant)
        {
            return false;
        }

        if (_hiding)
        {
            double exitDuration = ArcMotionPresets.Exit.TotalSeconds;
            _hideElapsed += dt;
            double raw = Math.Clamp(_hideElapsed / Math.Max(exitDuration, 1e-6), 0.0, 1.0);
            _hideProgress = EvaluateEasing(EasingKind.Standard, raw);
            if (raw >= 1.0)
            {
                _hideProgress = 1.0;
                _hiding = false;
                bool wasRevealed = _isRevealed;
                int prevCount = _revealedCount;
                _isRevealed = false;
                _revealedCount = 0;
                revealedStateChanged = wasRevealed;
                revealedCountChanged = prevCount != 0;
                return false;
            }
            return true;
        }

        if (!_isRevealed)
        {
            return false;
        }

        _elapsed = Math.Min(_totalDuration, _elapsed + dt);
        int nextCount = ComputeRevealedCount();
        if (nextCount != _revealedCount)
        {
            _revealedCount = nextCount;
            revealedCountChanged = true;
        }

        if (_elapsed >= _totalDuration - 1e-6)
        {
            _elapsed = _totalDuration;
            if (_revealedCount != _unitCount)
            {
                _revealedCount = _unitCount;
                revealedCountChanged = true;
            }
            return false;
        }

        return true;
    }

    private int ComputeRevealedCount()
    {
        if (!_isRevealed || _unitCount == 0) return 0;
        if (_instant || _elapsed >= _totalDuration) return _unitCount;

        int count = 0;
        for (int i = 0; i < _unitCount; i++)
        {
            double delay = DelayFor(_variant, i, _unitCount, _staggerMs);
            if (_elapsed + 1e-6 >= delay)
            {
                count++;
            }
        }
        return count;
    }
}
