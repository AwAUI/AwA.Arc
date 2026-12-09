using System;
using System.Collections.Generic;
using AwA.Arc.Motion;

namespace AwA.Arc.Special;

/// <summary>Exact cubic-bezier easing curves matching official <c>TKCode.Arc.Motion.ArcEasings</c>.</summary>
internal enum ReasoningTreeEase : byte
{
    Linear = 0,
    Standard = 1,
    InOut = 2,
}

internal static class ReasoningTreeEasings
{
    public static double Evaluate(ReasoningTreeEase ease, double x) => ease switch
    {
        ReasoningTreeEase.Standard => SolveCubicBezier(0.22, 1.0, 0.36, 1.0, x),
        ReasoningTreeEase.InOut => SolveCubicBezier(0.65, 0.0, 0.35, 1.0, x),
        _ => Math.Clamp(x, 0.0, 1.0),
    };

    private static double SolveCubicBezier(double x1, double y1, double x2, double y2, double x)
    {
        if (x <= 0.0) return 0.0;
        if (x >= 1.0) return 1.0;

        double ax = 3.0 * x1 - 3.0 * x2 + 1.0;
        double bx = 3.0 * x2 - 6.0 * x1;
        double cx = 3.0 * x1;

        double t = x;
        for (int i = 0; i < 8; i++)
        {
            double sx = ((ax * t + bx) * t + cx) * t - x;
            if (Math.Abs(sx) < 1e-6) break;
            double dx = (3.0 * ax * t + 2.0 * bx) * t + cx;
            if (Math.Abs(dx) < 1e-6) break;
            t -= sx / dx;
        }

        if (t < 0.0 || t > 1.0)
        {
            double lo = 0.0;
            double hi = 1.0;
            t = Math.Clamp(t, 0.0, 1.0);
            for (int i = 0; i < 16; i++)
            {
                double sx = ((ax * t + bx) * t + cx) * t;
                if (Math.Abs(sx - x) < 1e-6) break;
                if (sx < x) lo = t;
                else hi = t;
                t = 0.5 * (lo + hi);
            }
        }

        double ay = 3.0 * y1 - 3.0 * y2 + 1.0;
        double by = 3.0 * y2 - 6.0 * y1;
        double cy = 3.0 * y1;
        return ((ay * t + by) * t + cy) * t;
    }
}

/// <summary>
/// Wall-clock scalar channel ported 1:1 from <c>TKCode.Arc.ExplainerValue</c>, supporting instant jumps,
/// delayed eased tweens, and critically damped <see cref="SpringSolver"/> springs (for narrow row glide).
/// </summary>
internal struct ReasoningTreeChannel
{
    private double _from;
    private double _to;
    private double _start;
    private double _duration;
    private double _velocity;
    private double _settle;
    private SpringSpec _spring;
    private ReasoningTreeEase _ease;
    private byte _mode; // 0 = jump/settled, 1 = tween, 2 = spring

    public readonly double Target => _to;

    public void Jump(double value)
    {
        _from = value;
        _to = value;
        _start = 0.0;
        _duration = 0.0;
        _velocity = 0.0;
        _settle = 0.0;
        _mode = 0;
    }

    public void Tween(double to, double now, double duration, ReasoningTreeEase ease = ReasoningTreeEase.Standard, double delay = 0.0)
    {
        double current = Value(now);
        if (duration <= 0.0 && delay <= 0.0)
        {
            Jump(to);
            return;
        }
        _from = current;
        _to = to;
        _start = now + Math.Max(0.0, delay);
        _duration = Math.Max(1e-6, duration);
        _ease = ease;
        _velocity = 0.0;
        _mode = 1;
    }

    public void Spring(double to, double now, SpringSpec spec)
    {
        var (current, vel) = SampleSpringState(now);
        _from = current;
        _to = to;
        _start = now;
        _velocity = vel;
        _spring = spec;
        _settle = spec.EstimateSettle().TotalSeconds;
        _mode = 2;
    }

    public readonly double Value(double now)
    {
        if (_mode == 0)
        {
            return _to;
        }
        if (_mode == 1)
        {
            if (now <= _start) return _from;
            double p = (now - _start) / _duration;
            if (p >= 1.0) return _to;
            return _from + (_to - _from) * ReasoningTreeEasings.Evaluate(_ease, p);
        }
        double elapsed = now - _start;
        if (elapsed <= 0.0) return _from;
        if (elapsed >= _settle) return _to;
        var (dx, _) = SpringSolver.Evaluate(_spring, _from - _to, _velocity, elapsed);
        return _to + dx;
    }

    public readonly bool IsMoving(double now)
    {
        if (_mode == 0) return false;
        if (_mode == 1) return now < _start + _duration;
        double elapsed = now - _start;
        if (elapsed < 0.0) return true;
        if (elapsed >= _settle) return false;
        var (dx, v) = SpringSolver.Evaluate(_spring, _from - _to, _velocity, elapsed);
        return Math.Abs(dx) > 0.02 || Math.Abs(v) > 0.05;
    }

    private readonly (double Val, double Vel) SampleSpringState(double now)
    {
        if (_mode == 2)
        {
            double elapsed = now - _start;
            if (elapsed <= 0.0) return (_from, _velocity);
            if (elapsed >= _settle) return (_to, 0.0);
            var (dx, v) = SpringSolver.Evaluate(_spring, _from - _to, _velocity, elapsed);
            return (_to + dx, v);
        }
        return (Value(now), 0.0);
    }
}

/// <summary>What has happened to a node so far in the current search (also the fate its tag reports).</summary>
internal enum ReasoningThoughtFate
{
    Hidden = 0,
    Candidate = 1,
    Scored = 2,
    Kept = 3,
    Pruned = 4,
    OnPath = 5,
    Answer = 6,
    Question = 7,
}

/// <summary>The beat the story is at.</summary>
internal enum ReasoningTreeBeat
{
    Ready = 0,
    Propose = 1,
    Score = 2,
    Keep = 3,
    Answer = 4,
}

/// <summary>Status icon kind in the header status bar.</summary>
internal enum ReasoningTreeStatusIcon : byte
{
    None = 0,
    Pause = 1,
    CircleCheck = 2,
}

/// <summary>Status tone in the header status bar.</summary>
internal enum ReasoningTreeStatusTone : byte
{
    Neutral = 0,
    Muted = 1,
    Success = 2,
}

/// <summary>Snapshot of the right-aligned header status line with quiet swap animation.</summary>
internal readonly record struct ReasoningTreeStatusSnapshot(
    string Text,
    ReasoningTreeStatusIcon Icon,
    ReasoningTreeStatusTone Tone,
    float IconSize,
    bool IsBusy);

/// <summary>
/// Wall-clock animated state of one node in <see cref="ReasoningTree"/>, ported 1:1 from
/// <c>TKCode.Arc.ReasoningTreeNodeState</c>.
/// </summary>
internal sealed class ReasoningTreeNodeState
{
    public ReasoningThoughtFate Fate;
    public ReasoningTreeChannel Opacity;
    public ReasoningTreeChannel Edge;
    public ReasoningTreeChannel Fill;
    public ReasoningTreeChannel Count;
    public ReasoningTreeChannel Digits;
    public ReasoningTreeChannel Kept;
    public ReasoningTreeChannel Pruned;
    public ReasoningTreeChannel AnswerBar;
    public ReasoningTreeChannel Path;
    public ReasoningTreeChannel AnswerMix;
    public ReasoningTreeChannel Check;
    public ReasoningTreeChannel CheckScale;
    public ReasoningTreeChannel Hover;
    public double PressAt = double.NaN;
    public double CollapseAt = double.NaN;

    public bool IsShown => Fate != ReasoningThoughtFate.Hidden;
}

/// <summary>
/// The full animated scene of a <see cref="ReasoningTree"/> search, ported 1:1 from
/// <c>TKCode.Arc.ReasoningTreeScene</c> with every exact beat duration, delay, and curve.
/// </summary>
internal sealed class ReasoningTreeScene
{
    public const int ColumnCount = 4;

    // Story beat cadence at speed 1 (exact official TKCode.Arc constants)
    public const double ReadBeat = 0.56;
    public const double ProposeBeat = 0.62;
    public const double ScoreBeat = 0.88;
    public const double KeepBeat = 0.76;

    // Channel durations and delays in seconds (exact official TKCode.Arc constants)
    public const double HideFade = 0.12;
    public const double HideBar = 0.16;
    public const double Collapse = 0.2;
    public const double Change = 0.24;
    public const double EdgeDraw = 0.24;
    public const double NodeFade = 0.18;
    public const double Stagger = 0.02;
    public const double WideNodeDelay = 0.1;
    public const double NarrowEdgeDelay = 0.14;
    public const double NarrowNodeDelay = 0.2;
    public const double ScoreFill = 0.64;
    public const double DigitsFade = 0.16;
    public const double CountFade = 0.16;
    public const double PrunedOpacity = 0.4;
    public const double PathDelay = 0.16;
    public const double PathDraw = 0.76;
    public const double SheenLength = 0.07;
    public const double SheenFade = 0.22;
    public const double SettleAt = 0.92;
    public const double PressDelay = 0.88;
    public const double PressDuration = 0.38;
    public const double PressDepth = 0.965;
    public const double PressTurn = 0.45;
    public const double HoverChange = 0.16;

    private double _now;
    private bool _animate;

    public ReasoningTreeNodeState[] Nodes { get; private set; } = [];
    public ReasoningTreeChannel[] ColumnActive { get; } = new ReasoningTreeChannel[ColumnCount];
    public ReasoningTreeChannel[] CountOpacity { get; } = new ReasoningTreeChannel[ColumnCount];
    public string?[] CountText { get; } = new string?[ColumnCount];
    public ReasoningTreeChannel PathDrawn;
    public ReasoningTreeChannel SheenOpacity;
    public bool HasPath { get; private set; }
    public ReasoningTreeBeat Beat { get; private set; }
    public int BeatDepth { get; private set; }
    public double BusyUntil { get; private set; }

    public bool IsBusy(double now) => now < BusyUntil;

    public void Reset(int nodeCount, double now, bool animate)
    {
        Begin(now, animate);
        if (Nodes.Length != nodeCount)
        {
            var nodes = new ReasoningTreeNodeState[nodeCount];
            for (int i = 0; i < nodeCount; i++)
            {
                nodes[i] = new ReasoningTreeNodeState();
            }
            Nodes = nodes;
            _animate = false;
        }
        for (int i = 0; i < Nodes.Length; i++)
        {
            var node = Nodes[i];
            if (i == 0)
            {
                node.Fate = ReasoningThoughtFate.Question;
                node.Opacity.Jump(1.0);
                Go(ref node.Path, 0.0, Change);
                Go(ref node.AnswerMix, 0.0, Change);
                node.PressAt = double.NaN;
                continue;
            }
            bool wasShown = node.IsShown;
            node.Fate = ReasoningThoughtFate.Hidden;
            Go(ref node.Opacity, 0.0, HideFade);
            Go(ref node.Digits, 0.0, HideFade);
            Go(ref node.Fill, 0.0, HideBar);
            Go(ref node.Count, 0.0, HideBar);
            Go(ref node.Edge, 0.0, EdgeDraw, ReasoningTreeEase.InOut);
            Go(ref node.Path, 0.0, Change);
            Go(ref node.AnswerMix, 0.0, Change);
            Go(ref node.Check, 0.0, HideFade);
            Go(ref node.CheckScale, 0.7, Change);
            Go(ref node.Kept, 0.0, HideFade);
            Go(ref node.Pruned, 0.0, HideFade);
            Go(ref node.AnswerBar, 0.0, HideFade);
            node.PressAt = double.NaN;
            node.CollapseAt = wasShown && _animate ? now + Collapse : now;
        }
        for (int c = 0; c < ColumnCount; c++)
        {
            Go(ref ColumnActive[c], c == 0 ? 1.0 : 0.0, Change);
            Go(ref CountOpacity[c], 0.0, HideFade);
        }
        PathDrawn.Jump(0.0);
        SheenOpacity.Jump(0.0);
        HasPath = false;
        Beat = ReasoningTreeBeat.Ready;
        BeatDepth = 0;
    }

    public void Propose(ReasoningTreeModel model, ReasoningTreeDepth depth, double now, bool animate, bool wide)
    {
        Begin(now, animate);
        foreach (int index in depth.Candidates)
        {
            var node = Nodes[index];
            int i = model.Nodes[index].SiblingIndex;
            node.Fate = ReasoningThoughtFate.Candidate;
            node.CollapseAt = double.NaN;
            node.Edge.Jump(0.0);
            node.Opacity.Jump(0.0);
            node.Fill.Jump(0.0);
            node.Count.Jump(0.0);
            node.Digits.Jump(0.0);
            node.Kept.Jump(0.0);
            node.Pruned.Jump(0.0);
            node.AnswerBar.Jump(0.0);
            node.Path.Jump(0.0);
            node.AnswerMix.Jump(0.0);
            node.Check.Jump(0.0);
            node.CheckScale.Jump(0.7);
            Go(ref node.Edge, 1.0, EdgeDraw, ReasoningTreeEase.Standard, (wide ? 0.0 : NarrowEdgeDelay) + Stagger * i);
            Go(ref node.Opacity, 1.0, NodeFade, ReasoningTreeEase.Standard, (wide ? WideNodeDelay : NarrowNodeDelay) + Stagger * i);
        }
        for (int c = 0; c < ColumnCount; c++)
        {
            Go(ref ColumnActive[c], c == depth.Depth ? 1.0 : 0.0, Change);
        }
        Beat = ReasoningTreeBeat.Propose;
        BeatDepth = depth.Depth;
    }

    public void Score(ReasoningTreeModel model, ReasoningTreeDepth depth, double now, bool animate)
    {
        Begin(now, animate);
        foreach (int index in depth.Candidates)
        {
            var node = Nodes[index];
            var data = model.Nodes[index];
            double delay = Stagger * data.SiblingIndex;
            node.Fate = ReasoningThoughtFate.Scored;
            Go(ref node.Fill, data.Score, ScoreFill, ReasoningTreeEase.Standard, delay);
            Go(ref node.Count, data.Score, ScoreFill, ReasoningTreeEase.Standard, delay);
            Go(ref node.Digits, 1.0, DigitsFade, ReasoningTreeEase.Standard, delay);
        }
        Beat = ReasoningTreeBeat.Score;
        BeatDepth = depth.Depth;
    }

    public void Keep(ReasoningTreeDepth depth, string count, double now, bool animate)
    {
        Begin(now, animate);
        foreach (int index in depth.Kept)
        {
            var node = Nodes[index];
            node.Fate = ReasoningThoughtFate.Kept;
            Go(ref node.Kept, 1.0, Change);
        }
        foreach (int index in depth.Pruned)
        {
            PruneCore(Nodes[index]);
        }
        CountText[depth.Depth] = count;
        Go(ref CountOpacity[depth.Depth], 1.0, CountFade);
        Beat = ReasoningTreeBeat.Keep;
        BeatDepth = depth.Depth;
    }

    public void Answer(ReasoningTreeResult result, string count, double now, bool animate)
    {
        Begin(now, animate);
        var last = result.Depths[^1];
        foreach (int index in last.Pruned)
        {
            PruneCore(Nodes[index]);
        }
        int steps = Math.Max(1, result.Path.Length);
        Go(ref Nodes[0].Path, 1.0, Change, ReasoningTreeEase.Standard, PathDelay);
        for (int p = 0; p < result.Path.Length; p++)
        {
            var node = Nodes[result.Path[p]];
            bool isAnswer = p == result.Path.Length - 1;
            node.Fate = isAnswer ? ReasoningThoughtFate.Answer : ReasoningThoughtFate.OnPath;
            if (isAnswer)
            {
                Go(ref node.AnswerBar, 1.0, Change);
                Go(ref node.AnswerMix, 1.0, Change, ReasoningTreeEase.Standard, SettleAt);
                Go(ref node.Check, 1.0, DigitsFade, ReasoningTreeEase.Standard, SettleAt);
                Go(ref node.CheckScale, 1.0, Change, ReasoningTreeEase.Standard, SettleAt);
                node.PressAt = _animate ? now + PressDelay : double.NaN;
                if (_animate)
                {
                    Busy(PressDelay + PressDuration);
                }
            }
            else
            {
                Go(ref node.Path, 1.0, Change, ReasoningTreeEase.Standard, PathDelay + (p + 1) * PathDraw / steps);
            }
        }
        for (int c = 0; c < ColumnCount; c++)
        {
            Go(ref ColumnActive[c], 0.0, Change);
        }
        CountText[last.Depth] = count;
        Go(ref CountOpacity[last.Depth], 1.0, CountFade);
        HasPath = result.Path.Length > 0;
        PathDrawn.Jump(0.0);
        SheenOpacity.Jump(_animate ? 1.0 : 0.0);
        Go(ref PathDrawn, 1.0, PathDraw, ReasoningTreeEase.InOut, PathDelay);
        Go(ref SheenOpacity, 0.0, SheenFade, ReasoningTreeEase.Standard, SettleAt);
        Beat = ReasoningTreeBeat.Answer;
        BeatDepth = last.Depth;
    }

    public void SetHover(int index, bool on, double now, bool animate)
    {
        if (index < 0 || index >= Nodes.Length)
        {
            return;
        }
        Begin(now, animate);
        Go(ref Nodes[index].Hover, on ? 1.0 : 0.0, HoverChange);
    }

    /// <summary>The answer's press scale at <paramref name="now"/>: 1 → 0.965 (at 45%) → 1 over 380ms, each half eased in-out.</summary>
    public static double Press(ReasoningTreeNodeState node, double now)
    {
        if (double.IsNaN(node.PressAt))
        {
            return 1.0;
        }
        double t = now - node.PressAt;
        if (t <= 0.0 || t >= PressDuration)
        {
            return 1.0;
        }
        double p = t / PressDuration;
        return p < PressTurn
            ? 1.0 - (1.0 - PressDepth) * ReasoningTreeEasings.Evaluate(ReasoningTreeEase.InOut, p / PressTurn)
            : PressDepth + (1.0 - PressDepth) * ReasoningTreeEasings.Evaluate(ReasoningTreeEase.InOut, (p - PressTurn) / (1.0 - PressTurn));
    }

    private void PruneCore(ReasoningTreeNodeState node)
    {
        node.Fate = ReasoningThoughtFate.Pruned;
        Go(ref node.Opacity, PrunedOpacity, Change);
        Go(ref node.Pruned, 1.0, Change);
        Go(ref node.Edge, 0.0, EdgeDraw, ReasoningTreeEase.InOut);
    }

    private void Begin(double now, bool animate)
    {
        _now = now;
        _animate = animate;
    }

    private void Busy(double seconds) => BusyUntil = Math.Max(BusyUntil, _now + seconds);

    private void Go(ref ReasoningTreeChannel value, double to, double duration, ReasoningTreeEase ease = ReasoningTreeEase.Standard, double delay = 0.0)
    {
        if (!_animate)
        {
            value.Jump(to);
            return;
        }
        value.Tween(to, _now, duration, ease, delay);
        Busy(delay + duration);
    }
}

/// <summary>Ordered scripted beat runner matching official <c>TKCode.Arc.ExplainerScript</c>.</summary>
internal sealed class ReasoningTreeScript
{
    private readonly List<Beat> _beats = new(16);
    private int _next;

    private readonly record struct Beat(double At, Action Act, bool IsStop);

    public double Length { get; set; }
    public int Count => _beats.Count;
    public int NextIndex => _next;
    public bool IsFinished => _next >= _beats.Count;

    public void Clear()
    {
        _beats.Clear();
        _next = 0;
        Length = 0.0;
    }

    public void At(double seconds, Action act, bool isStop = false)
    {
        int index = _beats.FindLastIndex(b => b.At <= seconds) + 1;
        _beats.Insert(index, new Beat(seconds, act, isStop));
        Length = Math.Max(Length, seconds);
    }

    public void Rewind() => _next = 0;

    public bool RunTo(double time)
    {
        bool stopped = false;
        while (_next < _beats.Count && _beats[_next].At <= time + 1e-9)
        {
            var beat = _beats[_next++];
            beat.Act();
            stopped |= beat.IsStop;
        }
        return stopped;
    }

    public double? NextStopTime()
    {
        for (int i = _next; i < _beats.Count; i++)
        {
            if (_beats[i].IsStop)
            {
                return _beats[i].At;
            }
        }
        return null;
    }
}
