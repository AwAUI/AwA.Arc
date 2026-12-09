using System;

namespace AwA.Arc.Special;

/// <summary>Where one token is in its trip through the MoE layer.</summary>
internal enum MixtureOfExpertsPhase
{
    Entering,
    ToRouter,
    Scored,
    ToExperts,
    Lit,
    ToMerge,
    ToOutput,
    Done,
    Summary
}

/// <summary>A point in the story: token index, local time within its period, and current phase.</summary>
internal readonly record struct MixtureOfExpertsMoment(int Token, double Local, MixtureOfExpertsPhase Phase)
{
    public bool IsSummary => Phase == MixtureOfExpertsPhase.Summary;
}

/// <summary>
/// Story clock ported 1:1 from <c>TKCode.Arc</c>: 2.2 s per token in full motion (entering, packet to router,
/// scored, packets to experts, experts lit &amp; counted, outputs curving to merge, merged packet to output,
/// done) and 1.8 s per token in reduced motion (scored, lit, done — zero packet travel).
/// </summary>
internal static class MixtureOfExpertsTimeline
{
    public const double Period = 2.2;
    public const double ChipIn = 0.25;
    public const double RouterStart = 0.16;
    public const double RouterEnd = 0.48;
    public const double Scored = 0.48;
    public const double GateStart = 0.76;
    public const double GateEnd = 1.14;
    public const double Lit = 1.14;
    public const double MergeStart = 1.38;
    public const double MergeEnd = 1.66;
    public const double OutputStart = 1.66;
    public const double OutputEnd = 1.84;
    public const double Done = 1.84;

    public const double SummaryHold = 3.6;

    public const double ReducedPeriod = 1.8;
    public const double ReducedLit = 0.6;
    public const double ReducedDone = 1.1;

    public const double DropGap = 5.0;

    public static double PeriodOf(bool reduced) => reduced ? ReducedPeriod : Period;

    public static double Length(int tokens, bool reduced) => Math.Max(0, tokens) * PeriodOf(reduced);

    public static MixtureOfExpertsMoment At(double time, int tokens, bool reduced)
    {
        if (tokens <= 0)
        {
            return new MixtureOfExpertsMoment(-1, 0, MixtureOfExpertsPhase.Summary);
        }
        double period = PeriodOf(reduced);
        time = Math.Max(0, time);
        if (time >= tokens * period - 1e-9)
        {
            return new MixtureOfExpertsMoment(tokens - 1, time - (tokens - 1) * period, MixtureOfExpertsPhase.Summary);
        }
        int index = Math.Min(tokens - 1, (int)Math.Floor(time / period + 1e-9));
        double local = Math.Max(0, time - index * period);
        return new MixtureOfExpertsMoment(index, local, PhaseAt(local, reduced));
    }

    public static MixtureOfExpertsPhase PhaseAt(double local, bool reduced)
    {
        if (reduced)
        {
            return local < ReducedLit ? MixtureOfExpertsPhase.Scored
                : local < ReducedDone ? MixtureOfExpertsPhase.Lit
                : MixtureOfExpertsPhase.Done;
        }
        return local < RouterStart ? MixtureOfExpertsPhase.Entering
            : local < RouterEnd ? MixtureOfExpertsPhase.ToRouter
            : local < GateStart ? MixtureOfExpertsPhase.Scored
            : local < GateEnd ? MixtureOfExpertsPhase.ToExperts
            : local < MergeStart ? MixtureOfExpertsPhase.Lit
            : local < MergeEnd ? MixtureOfExpertsPhase.ToMerge
            : local < OutputEnd ? MixtureOfExpertsPhase.ToOutput
            : MixtureOfExpertsPhase.Done;
    }

    public static double SendTime(bool reduced) => reduced ? ReducedLit : GateStart;

    public static bool IsScored(MixtureOfExpertsMoment m) => m.Phase >= MixtureOfExpertsPhase.Scored;

    public static bool IsLit(MixtureOfExpertsMoment m)
        => m.Phase is >= MixtureOfExpertsPhase.Lit and < MixtureOfExpertsPhase.Summary;

    public static bool AreGatesLit(MixtureOfExpertsMoment m, bool reduced)
        => reduced ? m.Phase == MixtureOfExpertsPhase.Lit : m.Phase is MixtureOfExpertsPhase.ToExperts or MixtureOfExpertsPhase.Lit;

    public static bool AreCurvesLit(MixtureOfExpertsMoment m)
        => m.Phase is MixtureOfExpertsPhase.ToMerge or MixtureOfExpertsPhase.ToOutput;

    public static int CountedTokens(MixtureOfExpertsMoment m)
    {
        if (m.Token < 0)
        {
            return 0;
        }
        return m.IsSummary || IsLit(m) ? m.Token + 1 : m.Token;
    }

    public static int DoneTokens(MixtureOfExpertsMoment m)
    {
        if (m.Token < 0)
        {
            return 0;
        }
        return m.Phase >= MixtureOfExpertsPhase.Done ? m.Token + 1 : m.Token;
    }

    public static double EaseInOutCubic(double u)
    {
        u = Math.Clamp(u, 0, 1);
        return u < 0.5 ? 4 * u * u * u : 1 - Math.Pow(-2 * u + 2, 3) / 2;
    }

    public static double Leg(double local, double start, double end)
    {
        if (local < start || local >= end)
        {
            return -1;
        }
        return EaseInOutCubic((local - start) / (end - start));
    }

    public static bool IsPacketTravelling(int token, double local)
        => token >= 0 && ((local >= RouterStart && local < RouterEnd)
            || (local >= GateStart && local < GateEnd)
            || (local >= MergeStart && local < OutputEnd));
}

internal enum MixtureOfExpertsInspectKind
{
    None,
    Token,
    Expert
}

internal enum MixtureOfExpertsFooterKind
{
    Empty,
    Scoring,
    Route,
    Expert,
    Summary
}

internal static class MixtureOfExpertsLooks
{
    public const int LineIdle = 0;
    public const int LineFirst = 1;
    public const int LineSecond = 2;
    public const int LineDropped = 3;

    public const int RowIdle = 0;
    public const int RowLive = 1;
    public const int RowFirst = 2;
    public const int RowSecond = 3;

    public const int TileNormal = 0;
    public const int TileFirst = 1;
    public const int TileSecond = 2;
    public const int TileDropped = 3;
    public const int TileInspected = 4;

    public const int TokenNext = 0;
    public const int TokenCurrent = 1;
    public const int TokenDone = 2;
    public const int TokenInspected = 3;
    public const int TokenFirst = 4;
    public const int TokenSecond = 5;

    public const int LoadNormal = 0;
    public const int LoadFirst = 1;
    public const int LoadSecond = 2;
    public const int LoadInspected = 3;
}

/// <summary>
/// Computed visual target state for one moment (or inspection override) of a <see cref="MixtureOfExperts"/> plan.
/// </summary>
internal sealed class MixtureOfExpertsScene
{
    public MixtureOfExpertsScene(int experts, int tokens)
    {
        RowLooks = new int[experts];
        Gates = new int[experts];
        Curves = new int[experts];
        Tiles = new int[experts];
        LoadLooks = new int[experts];
        TokenLooks = new int[tokens];
        TokenDim = new bool[tokens];
    }

    public int InputToken { get; set; } = -1;
    public bool InputFresh { get; set; }
    public int OutputToken { get; set; } = -1;
    public bool RouterLive { get; set; }
    public int RouterToken { get; set; } = -1;
    public int[] RowLooks { get; }
    public int[] Gates { get; }
    public int[] Curves { get; }
    public bool FlowInActive { get; set; }
    public int[] Tiles { get; }
    public int Counted { get; set; }
    public int[] LoadLooks { get; }
    public int[] TokenLooks { get; }
    public bool[] TokenDim { get; }
    public bool PacketsVisible { get; set; }
    public MixtureOfExpertsFooterKind Footer { get; set; }
    public int FooterSubject { get; set; } = -1;

    public static MixtureOfExpertsScene Compute(
        MixtureOfExpertsPlan plan,
        MixtureOfExpertsMoment moment,
        bool reduced,
        MixtureOfExpertsInspectKind inspect = MixtureOfExpertsInspectKind.None,
        int inspected = -1)
    {
        int experts = plan.ExpertCount;
        int tokens = plan.Routes.Length;
        var scene = new MixtureOfExpertsScene(experts, tokens);
        if (tokens == 0)
        {
            scene.Footer = MixtureOfExpertsFooterKind.Empty;
            return scene;
        }
        if (inspect == MixtureOfExpertsInspectKind.Token && inspected >= 0 && inspected < tokens)
        {
            ComputeInspectedToken(scene, plan, moment, inspected);
            return scene;
        }
        ComputeMoment(scene, plan, moment, reduced);
        if (inspect == MixtureOfExpertsInspectKind.Expert && inspected >= 0 && inspected < experts)
        {
            ApplyInspectedExpert(scene, plan, inspected);
        }
        return scene;
    }

    private static void ComputeMoment(MixtureOfExpertsScene scene, MixtureOfExpertsPlan plan, MixtureOfExpertsMoment m, bool reduced)
    {
        int tokens = plan.Routes.Length;
        int i = m.Token;
        scene.Counted = MixtureOfExpertsTimeline.CountedTokens(m);
        scene.OutputToken = MixtureOfExpertsTimeline.DoneTokens(m) - 1;
        if (m.IsSummary)
        {
            scene.RouterToken = tokens - 1;
            for (int t = 0; t < tokens; t++)
            {
                scene.TokenLooks[t] = MixtureOfExpertsLooks.TokenDone;
            }
            scene.Footer = MixtureOfExpertsFooterKind.Summary;
            return;
        }
        var route = plan.Routes[i];
        scene.InputToken = i;
        scene.InputFresh = !reduced && m.Phase < MixtureOfExpertsPhase.Scored;
        scene.FlowInActive = !reduced && m.Phase < MixtureOfExpertsPhase.Scored;
        scene.RouterLive = MixtureOfExpertsTimeline.IsScored(m);
        scene.RouterToken = scene.RouterLive ? i : i - 1;
        if (scene.RouterLive)
        {
            SetRows(scene, route);
        }
        if (MixtureOfExpertsTimeline.AreGatesLit(m, reduced))
        {
            SetGates(scene, route);
        }
        if (!reduced && MixtureOfExpertsTimeline.AreCurvesLit(m))
        {
            SetCurves(scene, route);
        }
        if (MixtureOfExpertsTimeline.IsLit(m))
        {
            SetTiles(scene, route);
            SetLoads(scene, route);
        }
        for (int t = 0; t < tokens; t++)
        {
            scene.TokenLooks[t] = t < i ? MixtureOfExpertsLooks.TokenDone
                : t > i ? MixtureOfExpertsLooks.TokenNext
                : m.Phase >= MixtureOfExpertsPhase.Done ? MixtureOfExpertsLooks.TokenDone
                : MixtureOfExpertsLooks.TokenCurrent;
        }
        scene.PacketsVisible = !reduced;
        scene.Footer = scene.RouterLive ? MixtureOfExpertsFooterKind.Route : MixtureOfExpertsFooterKind.Scoring;
        scene.FooterSubject = i;
    }

    private static void ComputeInspectedToken(MixtureOfExpertsScene scene, MixtureOfExpertsPlan plan, MixtureOfExpertsMoment m, int j)
    {
        int tokens = plan.Routes.Length;
        var route = plan.Routes[j];
        scene.InputToken = j;
        scene.InputFresh = true;
        scene.OutputToken = j;
        scene.RouterLive = true;
        scene.RouterToken = j;
        scene.Counted = j + 1;
        SetRows(scene, route);
        SetGates(scene, route);
        SetCurves(scene, route);
        SetTiles(scene, route);
        SetLoads(scene, route);
        for (int t = 0; t < tokens; t++)
        {
            scene.TokenLooks[t] = m.IsSummary || t < m.Token ? MixtureOfExpertsLooks.TokenDone
                : t > m.Token ? MixtureOfExpertsLooks.TokenNext
                : m.Phase >= MixtureOfExpertsPhase.Done ? MixtureOfExpertsLooks.TokenDone
                : MixtureOfExpertsLooks.TokenCurrent;
        }
        if (scene.TokenLooks[j] != MixtureOfExpertsLooks.TokenCurrent || j == m.Token)
        {
            scene.TokenLooks[j] = MixtureOfExpertsLooks.TokenInspected;
        }
        scene.Footer = MixtureOfExpertsFooterKind.Route;
        scene.FooterSubject = j;
    }

    private static void ApplyInspectedExpert(MixtureOfExpertsScene scene, MixtureOfExpertsPlan plan, int e)
    {
        Array.Clear(scene.Gates);
        Array.Clear(scene.Curves);
        Array.Clear(scene.Tiles);
        Array.Clear(scene.LoadLooks);
        scene.Tiles[e] = MixtureOfExpertsLooks.TileInspected;
        scene.LoadLooks[e] = MixtureOfExpertsLooks.LoadInspected;
        scene.PacketsVisible = false;
        for (int t = 0; t < scene.TokenLooks.Length; t++)
        {
            var route = plan.Routes[t];
            int rank = route.RankOf(e);
            if (t < scene.Counted && rank >= 0 && !route.IsDropped(e))
            {
                scene.TokenLooks[t] = rank == 0 ? MixtureOfExpertsLooks.TokenFirst : MixtureOfExpertsLooks.TokenSecond;
                scene.TokenDim[t] = false;
            }
            else
            {
                scene.TokenDim[t] = true;
            }
        }
        scene.Footer = MixtureOfExpertsFooterKind.Expert;
        scene.FooterSubject = e;
    }

    private static void SetRows(MixtureOfExpertsScene scene, MixtureOfExpertsTokenRoute route)
    {
        for (int e = 0; e < scene.RowLooks.Length; e++)
        {
            int rank = route.RankOf(e);
            scene.RowLooks[e] = rank switch
            {
                0 => MixtureOfExpertsLooks.RowFirst,
                1 => MixtureOfExpertsLooks.RowSecond,
                _ => MixtureOfExpertsLooks.RowLive,
            };
        }
    }

    private static void SetGates(MixtureOfExpertsScene scene, MixtureOfExpertsTokenRoute route)
    {
        for (int r = 0; r < route.Experts.Count; r++)
        {
            int e = route.Experts[r];
            scene.Gates[e] = route.IsDropped(e) ? MixtureOfExpertsLooks.LineDropped
                : r == 0 ? MixtureOfExpertsLooks.LineFirst
                : MixtureOfExpertsLooks.LineSecond;
        }
    }

    private static void SetCurves(MixtureOfExpertsScene scene, MixtureOfExpertsTokenRoute route)
    {
        for (int r = 0; r < route.Experts.Count; r++)
        {
            int e = route.Experts[r];
            if (!route.IsDropped(e))
            {
                scene.Curves[e] = r == 0 ? MixtureOfExpertsLooks.LineFirst : MixtureOfExpertsLooks.LineSecond;
            }
        }
    }

    private static void SetTiles(MixtureOfExpertsScene scene, MixtureOfExpertsTokenRoute route)
    {
        for (int r = 0; r < route.Experts.Count; r++)
        {
            int e = route.Experts[r];
            scene.Tiles[e] = route.IsDropped(e) ? MixtureOfExpertsLooks.TileDropped
                : r == 0 ? MixtureOfExpertsLooks.TileFirst
                : MixtureOfExpertsLooks.TileSecond;
        }
    }

    private static void SetLoads(MixtureOfExpertsScene scene, MixtureOfExpertsTokenRoute route)
    {
        for (int r = 0; r < route.Experts.Count; r++)
        {
            int e = route.Experts[r];
            if (!route.IsDropped(e))
            {
                scene.LoadLooks[e] = r == 0 ? MixtureOfExpertsLooks.LoadFirst : MixtureOfExpertsLooks.LoadSecond;
            }
        }
    }
}

/// <summary>Exact Arc cubic-bezier easings (<c>Standard</c> and <c>Enter</c>).</summary>
internal enum MixtureOfExpertsEaseKind : byte
{
    Standard,
    Enter,
}

internal static class MixtureOfExpertsEasing
{
    public static double Evaluate(MixtureOfExpertsEaseKind kind, double x)
    {
        if (x <= 0.0) return 0.0;
        if (x >= 1.0) return 1.0;
        return kind == MixtureOfExpertsEaseKind.Enter
            ? SolveCubicBezier(0.16, 1.0, 0.30, 1.0, x)
            : SolveCubicBezier(0.22, 1.0, 0.36, 1.0, x);
    }

    private static double SolveCubicBezier(double x1, double y1, double x2, double y2, double x)
    {
        double t = x;
        for (int i = 0; i < 6; i++)
        {
            double bx = Sample(x1, x2, t) - x;
            double dx = SampleDerivative(x1, x2, t);
            if (Math.Abs(dx) < 1e-6) break;
            t = Math.Clamp(t - bx / dx, 0.0, 1.0);
        }
        return Sample(y1, y2, t);
    }

    private static double Sample(double p1, double p2, double t)
        => ((3.0 * (p1 - p2) + 1.0) * t + (3.0 * (p2 - 2.0 * p1))) * t * t + 3.0 * p1 * t;

    private static double SampleDerivative(double p1, double p2, double t)
        => (3.0 * (3.0 * (p1 - p2) + 1.0) * t + 2.0 * (3.0 * (p2 - 2.0 * p1))) * t + 3.0 * p1;
}

/// <summary>Wall-time scalar tween (allocation-free struct).</summary>
internal struct MixtureOfExpertsTween
{
    private double _from;
    private double _to;
    private double _start;
    private double _duration;
    private MixtureOfExpertsEaseKind _ease;

    public MixtureOfExpertsTween(double value)
    {
        _from = _to = value;
        _start = 0;
        _duration = 0;
        _ease = MixtureOfExpertsEaseKind.Standard;
    }

    public double Target => _to;

    public double Until => _duration > 0 ? _start + _duration : 0;

    public bool Set(double value, double now, double duration, MixtureOfExpertsEaseKind ease = MixtureOfExpertsEaseKind.Standard)
    {
        if (Math.Abs(value - _to) < 1e-9)
        {
            return false;
        }
        if (duration <= 0)
        {
            Jump(value);
            return true;
        }
        _from = Value(now);
        _to = value;
        _start = now;
        _duration = duration;
        _ease = ease;
        return true;
    }

    public void Jump(double value)
    {
        _from = _to = value;
        _start = 0;
        _duration = 0;
    }

    public double Value(double now)
    {
        if (_duration <= 0) return _to;
        double t = now - _start;
        if (t <= 0) return _from;
        if (t >= _duration) return _to;
        return _from + (_to - _from) * MixtureOfExpertsEasing.Evaluate(_ease, t / _duration);
    }
}

/// <summary>Wall-time crossfade between two integer visual looks.</summary>
internal struct MixtureOfExpertsFade
{
    private MixtureOfExpertsTween _mix;

    public MixtureOfExpertsFade(int look)
    {
        From = To = look;
        _mix = new MixtureOfExpertsTween(1.0);
    }

    public int From { get; private set; }
    public int To { get; private set; }
    public double Until { get; private set; }

    public bool Set(int look, double now, double duration)
    {
        if (look == To)
        {
            return false;
        }
        if (duration <= 0)
        {
            Jump(look);
            return true;
        }
        From = _mix.Value(now) >= 0.5 ? To : From;
        To = look;
        _mix.Jump(0.0);
        _mix.Set(1.0, now, duration);
        Until = now + duration;
        return true;
    }

    public void Jump(int look)
    {
        From = To = look;
        _mix.Jump(1.0);
        Until = 0;
    }

    public double Mix(double now) => From == To ? 1.0 : Math.Clamp(_mix.Value(now), 0.0, 1.0);
}
