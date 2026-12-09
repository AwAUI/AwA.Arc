using System;
using System.Collections.Generic;
using AwA.Arc.Motion;
using AwAUI;

namespace AwA.Arc.Special;

/// <summary>How the card arranges its ring and its context stack at a given content width.</summary>
internal enum AgentLoopArrangement
{
    /// <summary>Context stack in a 264px column beside the ring (from a 640px container).</summary>
    Wide,

    /// <summary>Context stack under the ring, blocks in two columns (460 to 640px).</summary>
    StackedTwoColumns,

    /// <summary>Context stack under the ring, one block per row (below 460px).</summary>
    StackedOneColumn,
}

/// <summary>
/// Pure pixel-exact layout solver for <see cref="AgentLoop"/> ported 1:1 from <c>TKCode.Arc.AgentLoopGeometry</c>.
/// </summary>
internal sealed class AgentLoopGeometry
{
    public const double MaxRadius = 94;
    public const double MinRadius = 36;
    public const double LowRadius = 67;
    public const double WideBreakpoint = 640;
    public const double TwoColumnBreakpoint = 460;
    public const double SpeedLabelBreakpoint = 400;
    public const double CompactBreakpoint = 360;
    public const double LowStationsBreakpoint = 270;
    public const double ContextColumnWidth = 264;
    public const double ColumnGap = 24;
    public const double ContextInset = 24;
    public const double ContextHeadingHeight = 19.8;
    public const double ContextHeadingGap = 12;
    public const double RowHeight = 56;
    public const double BlockGap = 8;
    public const double LaneGap = 12;
    public const double LaneTopGap = 14;
    public const double StackGap = 20;
    public const double StackInset = 20;

    private AgentLoopGeometry()
    {
    }

    public double Width { get; private init; }
    public bool IsCompact { get; private init; }
    public double Radius { get; private init; }
    public double LowerAngle { get; private init; }
    public double Top { get; private init; }
    public double LabelGap { get; private init; }
    public Point Center { get; private init; }

    public double RingHeight => Top + 2 * Radius + 6;
    public double LaneTop => RingHeight + LaneTopGap;
    public double ColumnHeight => LaneTop + RowHeight;

    public double AngleOf(AgentLoopStation station) => station switch
    {
        AgentLoopStation.Act => LowerAngle,
        AgentLoopStation.Verify => 360 - LowerAngle,
        _ => 0,
    };

    public Point NodeOf(AgentLoopStation station) => OnCircle(Center, Radius, AngleOf(station));

    public (double First, double Second, double Third) ChevronAngles => (LowerAngle / 2.0, 180.0, 360.0 - LowerAngle / 2.0);

    public (Point From, Point To) PinOf(AgentLoopStation station)
    {
        Point node = NodeOf(station);
        return (new Point(node.X, node.Y + 9f), new Point(node.X, (float)LaneTop));
    }

    public double LabelRoom(AgentLoopStation station)
    {
        Point node = NodeOf(station);
        return station == AgentLoopStation.Verify
            ? Math.Max(0, node.X - LabelGap)
            : Math.Max(0, Width - node.X - LabelGap);
    }

    public (Rect Checks, Rect Calls) Lanes
    {
        get
        {
            if (IsCompact)
            {
                var lane = new Rect(0f, (float)LaneTop, (float)Width, (float)RowHeight);
                return (lane, lane);
            }
            double half = Math.Max(0, (Width - LaneGap) / 2.0);
            return (
                new Rect(0f, (float)LaneTop, (float)half, (float)RowHeight),
                new Rect((float)(half + LaneGap), (float)LaneTop, (float)half, (float)RowHeight));
        }
    }

    /// <summary>The point on a circle at a clock angle (0° = 12 o'clock, clockwise).</summary>
    public static Point OnCircle(Point center, double radius, double degrees)
    {
        double radians = degrees * Math.PI / 180.0;
        return new Point(
            (float)(center.X + radius * Math.Sin(radians)),
            (float)(center.Y - radius * Math.Cos(radians)));
    }

    public static AgentLoopGeometry Solve(double width, double actLabelWidth, double verifyLabelWidth)
    {
        width = Math.Max(0, width);
        bool compact = IsCompactColumn(width);
        double top = compact ? 30 : 34;
        double gap = compact ? 13 : 14;
        double label = Math.Max(Math.Max(actLabelWidth, verifyLabelWidth), 0);
        double radius = RadiusFor(width, label, 120, compact);
        double angle = 120.0;
        if (width < LowStationsBreakpoint || radius < LowRadius)
        {
            angle = 140.0;
            radius = RadiusFor(width, label, angle, compact);
        }
        radius = Math.Clamp(radius, MinRadius, MaxRadius);
        return new AgentLoopGeometry
        {
            Width = width,
            IsCompact = compact,
            Radius = radius,
            LowerAngle = angle,
            Top = top,
            LabelGap = gap,
            Center = new Point((float)(width / 2.0), (float)(top + radius)),
        };
    }

    public static double RadiusFor(double width, double label, double degrees, bool compact)
    {
        double sin = Math.Sin(degrees * Math.PI / 180.0);
        if (compact)
        {
            return Math.Min(MaxRadius, Math.Floor((width / 2.0 - 13.0 - label) / sin));
        }
        return Math.Min(MaxRadius, Math.Round((width / 2.0 - 14.0 - label - 12.0) / sin, MidpointRounding.AwayFromZero));
    }

    public static bool IsCompactColumn(double ringWidth) => ringWidth < CompactBreakpoint;

    public static AgentLoopArrangement ArrangementFor(double width) => width >= WideBreakpoint
        ? AgentLoopArrangement.Wide
        : width >= TwoColumnBreakpoint ? AgentLoopArrangement.StackedTwoColumns : AgentLoopArrangement.StackedOneColumn;

    public static double RingColumnWidth(double width) => ArrangementFor(width) == AgentLoopArrangement.Wide
        ? Math.Max(0, width - ContextColumnWidth - ColumnGap)
        : Math.Max(0, width);

    public static bool ShowsSpeedLabel(double width) => width >= SpeedLabelBreakpoint;

    public static double CardPadding(double cardWidth) => Math.Clamp(0.04 * (cardWidth + 48.0), 16.0, 24.0);

    public static int ContextRows(int slots, AgentLoopArrangement arrangement)
    {
        slots = Math.Max(1, slots);
        return arrangement == AgentLoopArrangement.StackedTwoColumns ? (slots + 1) / 2 : slots;
    }

    public static double BlocksHeight(int rows) => rows * RowHeight + Math.Max(0, rows - 1) * BlockGap;

    public static double ContextHeight(int rows) => ContextHeadingHeight + ContextHeadingGap + BlocksHeight(rows);

    public static double StageHeight(double contentWidth, int slotCount, double actLabelWidth, double verifyLabelWidth)
    {
        var arrangement = ArrangementFor(contentWidth);
        double ringWidth = RingColumnWidth(contentWidth);
        var geometry = Solve(ringWidth, actLabelWidth, verifyLabelWidth);
        int rows = ContextRows(slotCount, arrangement);
        double contextHeight = ContextHeight(rows);
        return arrangement == AgentLoopArrangement.Wide
            ? Math.Max(geometry.ColumnHeight, contextHeight)
            : geometry.ColumnHeight + StackGap + 1.0 + StackInset + contextHeight;
    }
}

/// <summary>The shape of one loop as far as timing is concerned: how many calls it makes and whether its check passes.</summary>
internal readonly record struct AgentLoopShape(int Calls, bool Passed);

/// <summary>The beat times of one loop, in seconds of story time at speed 1.</summary>
internal sealed class AgentLoopLoopTimes
{
    public double GatherAt { get; init; }
    public double BlockAt { get; init; }
    public double LeaveGather { get; init; }
    public double ActAt { get; init; }
    public required double[] CallIn { get; init; }
    public required double[] Result { get; init; }
    public double LeaveAct { get; init; }
    public double VerifyAt { get; init; }
    public double CheckIn { get; init; }
    public double LeaveVerify { get; init; }

    public double GatherStop => GatherAt + AgentLoopTimeline.GatherStopDelay;
    public double VerifyStop => VerifyAt + AgentLoopTimeline.VerifyStopDelay;
    public double ResultStop(int call) => Result[call] + AgentLoopTimeline.ResultStopDelay;
}

/// <summary>One trip of the head between two stations.</summary>
internal readonly record struct AgentLoopTravel(double Start, double Duration, AgentLoopStation From, AgentLoopStation To)
{
    public double End => Start + Duration;
}

/// <summary>Where the head is at a story time: resting at a station, or between two with a linear progress.</summary>
internal readonly record struct AgentLoopHead(AgentLoopStation From, AgentLoopStation To, double Progress, bool IsTravelling);

/// <summary>
/// Pure deterministic timeline for <see cref="AgentLoop"/> ported 1:1 from <c>TKCode.Arc.AgentLoopTimeline</c>.
/// </summary>
internal sealed class AgentLoopTimeline
{
    public const double Lead = 0.22;
    public const double GatherDwell = 0.85;
    public const double BlockDelay = 0.115;
    public const double CallDelay = 0.1;
    public const double CallSpacing = 1.15;
    public const double CallDuration = 0.75;
    public const double AfterLastResult = 0.5;
    public const double VerifyDwell = 0.95;
    public const double CheckDelay = 0.1;
    public const double GatherToAct = 0.7;
    public const double ActToVerify = 0.5;
    public const double VerifyToGather = 0.7;
    public const double GatherStopDelay = 0.5;
    public const double ResultStopDelay = 0.25;
    public const double VerifyStopDelay = 0.5;
    public const int MaxCalls = 3;

    private readonly List<AgentLoopLoopTimes> _loops = new();
    private readonly List<AgentLoopTravel> _travels = new();
    private readonly List<double> _stops = new();

    private AgentLoopTimeline()
    {
    }

    public IReadOnlyList<AgentLoopLoopTimes> Loops => _loops;
    public IReadOnlyList<AgentLoopTravel> Travels => _travels;
    public IReadOnlyList<double> Stops => _stops;
    public double End { get; private set; }
    public bool IsStopped { get; private set; }
    public int Count => _loops.Count;

    public static double ActDwell(int calls) => 1.35 + CallSpacing * (Math.Clamp(calls, 1, MaxCalls) - 1);

    public static AgentLoopTimeline Build(IReadOnlyList<AgentLoopShape> shapes)
    {
        var timeline = new AgentLoopTimeline();
        if (shapes.Count == 0)
        {
            return timeline;
        }
        double t = Lead;
        for (int s = 0; s < shapes.Count; s++)
        {
            var shape = shapes[s];
            int calls = Math.Clamp(shape.Calls, 0, MaxCalls);
            double gatherAt = t;
            double leaveGather = gatherAt + GatherDwell;
            double actAt = leaveGather + GatherToAct;
            var callIn = new double[calls];
            var result = new double[calls];
            for (int k = 0; k < calls; k++)
            {
                callIn[k] = actAt + CallDelay + CallSpacing * k;
                result[k] = callIn[k] + CallDuration;
            }
            double leaveAct = actAt + ActDwell(calls);
            double verifyAt = leaveAct + ActToVerify;
            double leaveVerify = verifyAt + VerifyDwell;
            var times = new AgentLoopLoopTimes
            {
                GatherAt = gatherAt,
                BlockAt = gatherAt + BlockDelay,
                LeaveGather = leaveGather,
                ActAt = actAt,
                CallIn = callIn,
                Result = result,
                LeaveAct = leaveAct,
                VerifyAt = verifyAt,
                CheckIn = verifyAt + CheckDelay,
                LeaveVerify = leaveVerify,
            };
            timeline._loops.Add(times);
            timeline._travels.Add(new AgentLoopTravel(leaveGather, GatherToAct, AgentLoopStation.Gather, AgentLoopStation.Act));
            timeline._travels.Add(new AgentLoopTravel(leaveAct, ActToVerify, AgentLoopStation.Act, AgentLoopStation.Verify));
            timeline._travels.Add(new AgentLoopTravel(leaveVerify, VerifyToGather, AgentLoopStation.Verify, AgentLoopStation.Gather));
            timeline._stops.Add(times.GatherStop);
            for (int k = 0; k < calls; k++)
            {
                timeline._stops.Add(times.ResultStop(k));
            }
            timeline._stops.Add(times.VerifyStop);
            t = leaveVerify + VerifyToGather;
        }
        timeline.End = t;
        timeline._stops.Add(t);
        timeline.IsStopped = !shapes[^1].Passed;
        return timeline;
    }

    public AgentLoopHead HeadAt(double time)
    {
        var at = AgentLoopStation.Gather;
        for (int i = 0; i < _travels.Count; i++)
        {
            var travel = _travels[i];
            if (time < travel.Start)
            {
                return new AgentLoopHead(at, at, 0, false);
            }
            if (time < travel.End)
            {
                return new AgentLoopHead(travel.From, travel.To, (time - travel.Start) / travel.Duration, true);
            }
            at = travel.To;
        }
        return new AgentLoopHead(at, at, 0, false);
    }

    public static double EaseInOutCubic(double p)
    {
        p = Math.Clamp(p, 0, 1);
        return p < 0.5 ? 4 * p * p * p : 1 - Math.Pow(-2 * p + 2, 3) / 2;
    }

    public static double TrailGap(double sweepDegrees, double progress)
    {
        if (progress <= 0 || progress >= 1 || sweepDegrees <= 0)
        {
            return 0;
        }
        return Math.Min(72.0, 0.7 * sweepDegrees) * Math.Sin(Math.PI * progress);
    }
}

/// <summary>Easing curves matching <c>TKCode.Arc.Motion.ArcEasings</c>.</summary>
internal enum AgentLoopEase
{
    Linear,
    Standard,  // cubic-bezier(0.2, 0, 0, 1)
    InOut,     // cubic-bezier(0.4, 0, 0.2, 1)
    EaseOut,   // cubic-bezier(0, 0, 0.58, 1)
}

internal static class AgentLoopEasingMath
{
    public static double Evaluate(AgentLoopEase ease, double p)
    {
        p = Math.Clamp(p, 0, 1);
        if (p <= 0 || p >= 1) return p;
        return ease switch
        {
            AgentLoopEase.Standard => CubicBezier(0.2, 0.0, 0.0, 1.0, p),
            AgentLoopEase.InOut => CubicBezier(0.4, 0.0, 0.2, 1.0, p),
            AgentLoopEase.EaseOut => CubicBezier(0.0, 0.0, 0.58, 1.0, p),
            _ => p,
        };
    }

    private static double CubicBezier(double x1, double y1, double x2, double y2, double x)
    {
        double t = x;
        for (int i = 0; i < 6; i++)
        {
            double bx = Sample(x1, x2, t) - x;
            double dx = SampleDerivative(x1, x2, t);
            if (Math.Abs(bx) < 1e-6 || Math.Abs(dx) < 1e-6) break;
            t = Math.Clamp(t - bx / dx, 0, 1);
        }
        return Sample(y1, y2, t);
    }

    private static double Sample(double a, double b, double t)
    {
        double u = 1.0 - t;
        return 3.0 * u * u * t * a + 3.0 * u * t * t * b + t * t * t;
    }

    private static double SampleDerivative(double a, double b, double t)
    {
        double u = 1.0 - t;
        return 3.0 * u * u * a + 6.0 * u * t * (b - a) + 3.0 * t * t * (1.0 - b);
    }
}

/// <summary>Zero-allocation animated scalar ported 1:1 from <c>TKCode.Arc.ExplainerValue</c>.</summary>
internal struct AgentLoopValue
{
    private double _from;
    private double _to;
    private double _velocity;
    private double _start;
    private double _duration;
    private SpringSpec _spring;
    private AgentLoopEase _ease;
    private bool _isSpring;

    public AgentLoopValue(double value)
    {
        _from = _to = value;
        _duration = 0;
    }

    public double Target => _to;

    public double Value(double now)
    {
        double t = now - _start;
        if (_isSpring)
        {
            if (t <= 0) return _from;
            var (x, _) = SpringSolver.Evaluate(_spring, _from - _to, _velocity, t);
            return _to + x;
        }
        if (_duration <= 0 || t >= _duration) return _to;
        if (t <= 0) return _from;
        return _from + (_to - _from) * AgentLoopEasingMath.Evaluate(_ease, t / _duration);
    }

    private double Velocity(double now)
    {
        if (!_isSpring) return 0;
        double t = Math.Max(0, now - _start);
        return SpringSolver.Evaluate(_spring, _from - _to, _velocity, t).Velocity;
    }

    public bool IsMoving(double now)
    {
        if (_isSpring)
        {
            double t = now - _start;
            if (t < 0) return true;
            var (x, v) = SpringSolver.Evaluate(_spring, _from - _to, _velocity, t);
            return Math.Abs(x) > 0.0005 || Math.Abs(v) > 0.005;
        }
        return now - _start < _duration;
    }

    public void Jump(double value)
    {
        _from = _to = value;
        _velocity = 0;
        _duration = 0;
        _isSpring = false;
    }

    public void Tween(double to, double now, double duration, AgentLoopEase ease = AgentLoopEase.Standard, double delay = 0)
    {
        _from = Value(now);
        _to = to;
        _start = now + delay;
        _duration = duration;
        _ease = ease;
        _velocity = 0;
        _isSpring = false;
    }

    public void Spring(double to, double now, in SpringSpec spring, double delay = 0)
    {
        double v = Velocity(now);
        _from = Value(now);
        _to = to;
        _start = now + delay;
        _spring = spring;
        _velocity = v;
        _isSpring = true;
    }

    public void To(double target, double now, double duration, bool animate, AgentLoopEase ease = AgentLoopEase.Standard)
    {
        if (!animate)
        {
            Jump(target);
            return;
        }
        if (Math.Abs(_to - target) < 1e-9) return;
        Tween(target, now, duration, ease);
    }
}

/// <summary>Ordered beat script ported 1:1 from <c>TKCode.Arc.ExplainerScript</c>.</summary>
internal sealed class AgentLoopScript
{
    private readonly List<Beat> _beats = new();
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
        Length = 0;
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
        while (_next < _beats.Count && _beats[_next].At <= time)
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
            if (_beats[i].IsStop) return _beats[i].At;
        }
        return null;
    }
}

internal enum AgentLoopNodeState
{
    Idle,
    Active,
    Visited,
}

internal enum AgentLoopEnding
{
    None,
    Done,
    Stopped,
}

internal enum AgentLoopChipLook
{
    Rest,
    Active,
    Dim,
}

internal sealed class AgentLoopChipState
{
    private AgentLoopChipState(AgentLoopStation station, AgentLoopCall? call, AgentLoopCheck? check, int serial)
    {
        Station = station;
        Call = call;
        Check = check;
        Serial = serial;
    }

    public AgentLoopStation Station { get; }
    public AgentLoopCall? Call { get; }
    public AgentLoopCheck? Check { get; }
    public int Serial { get; }
    public bool IsResolved { get; set; }

    public static AgentLoopChipState ForCall(AgentLoopCall call, int serial) => new(AgentLoopStation.Act, call, null, serial);

    public static AgentLoopChipState ForCheck(AgentLoopCheck check, int serial) =>
        new(AgentLoopStation.Verify, null, check, serial) { IsResolved = true };
}

internal sealed class AgentLoopScene
{
    private readonly AgentLoopNodeState[] _stations = new AgentLoopNodeState[3];
    private int _serial;

    public int Loop { get; set; } = -1;
    public int Blocks { get; set; }
    public int FreshBlock { get; set; } = -1;
    public long Tokens { get; set; }
    public AgentLoopChipState? CallChip { get; set; }
    public AgentLoopChipState? CheckChip { get; set; }
    public AgentLoopChipState? LatestChip { get; set; }
    public bool HeadVisible { get; set; }
    public AgentLoopEnding Ending { get; set; }

    public bool HasStarted => Loop >= 0;

    public AgentLoopNodeState this[AgentLoopStation station]
    {
        get => _stations[(int)station];
        set => _stations[(int)station] = value;
    }

    public AgentLoopStation? ActiveStation
    {
        get
        {
            for (int i = 0; i < _stations.Length; i++)
            {
                if (_stations[i] == AgentLoopNodeState.Active)
                {
                    return (AgentLoopStation)i;
                }
            }
            return null;
        }
    }

    public int NextSerial() => ++_serial;

    public void Reset()
    {
        Array.Clear(_stations);
        Loop = -1;
        Blocks = 0;
        FreshBlock = -1;
        Tokens = 0;
        CallChip = null;
        CheckChip = null;
        LatestChip = null;
        HeadVisible = false;
        Ending = AgentLoopEnding.None;
    }
}

/// <summary>Animated visual instance of a chip in a lane (entering, active, resolving, or exiting).</summary>
internal sealed class AgentLoopChipVisual
{
    public static readonly SpringSpec DropSpring = SpringSpec.FromVisual(0.24, 0);

    public AgentLoopChipState State { get; }
    public AgentLoopValue Enter;
    public AgentLoopValue Exit;
    public AgentLoopValue ResolveBlend;
    public AgentLoopValue LookOpacity;
    public AgentLoopValue ActiveBorder;
    public AgentLoopValue ErrorBorder;
    public bool IsExiting;

    public AgentLoopChipVisual(AgentLoopChipState state, double wall, bool animate, double enterDelay = 0.1)
    {
        State = state;
        Enter = new AgentLoopValue(animate ? 0 : 1);
        Exit = new AgentLoopValue(1);
        ResolveBlend = new AgentLoopValue(state.IsResolved ? 1 : 0);
        LookOpacity = new AgentLoopValue(1);
        ActiveBorder = new AgentLoopValue(0);
        ErrorBorder = new AgentLoopValue(0);
        if (animate)
        {
            Enter.Spring(1, wall, DropSpring, enterDelay);
        }
    }

    public void BeginExit(double wall, bool animate, double duration = 0.08)
    {
        IsExiting = true;
        if (animate) Exit.Tween(0, wall, duration, AgentLoopEase.EaseOut);
        else Exit.Jump(0);
    }

    public void MarkResolved(double wall, bool animate)
    {
        if (animate) ResolveBlend.Tween(1, wall, 0.20, AgentLoopEase.Standard);
        else ResolveBlend.Jump(1);
    }

    public void SetLook(AgentLoopChipLook look, double wall, bool animate)
    {
        bool isError = State.Call is { Status: AgentLoopCallStatus.Error } && State.IsResolved;
        double opTarget = look == AgentLoopChipLook.Dim ? 0.62 : 1.0;
        double activeTarget = look == AgentLoopChipLook.Active && !isError ? 1.0 : 0.0;
        double errorTarget = look == AgentLoopChipLook.Active && isError ? 1.0 : 0.0;
        LookOpacity.To(opTarget, wall, 0.24, animate);
        ActiveBorder.To(activeTarget, wall, 0.24, animate);
        ErrorBorder.To(errorTarget, wall, 0.24, animate);
    }

    public bool IsGone(double wall) => IsExiting && !Exit.IsMoving(wall);

    public bool IsMoving(double wall)
        => Enter.IsMoving(wall) || Exit.IsMoving(wall) || ResolveBlend.IsMoving(wall)
           || LookOpacity.IsMoving(wall) || ActiveBorder.IsMoving(wall) || ErrorBorder.IsMoving(wall);
}

/// <summary>Animated visual instance of a context block in the context stack.</summary>
internal sealed class AgentLoopBlockVisual
{
    public int Slot { get; }
    public AgentLoopContext Context { get; }
    public AgentLoopValue Enter;
    public AgentLoopValue Exit;
    public AgentLoopValue Fresh;
    public bool IsExiting;

    public AgentLoopBlockVisual(int slot, AgentLoopContext context, double wall, bool animate)
    {
        Slot = slot;
        Context = context;
        Enter = new AgentLoopValue(animate ? 0 : 1);
        Exit = new AgentLoopValue(1);
        Fresh = new AgentLoopValue(1);
        if (animate)
        {
            Enter.Spring(1, wall, AgentLoopChipVisual.DropSpring, 0);
        }
    }

    public void SetFresh(bool fresh, double wall, bool animate)
    {
        // Fresh starts lit immediately, eases back over 480ms (Considered) when Gather is left.
        if (fresh)
        {
            Fresh.To(1, wall, 0.16, animate);
        }
        else
        {
            Fresh.To(0, wall, 0.48, animate);
        }
    }

    public void BeginExit(double wall, bool animate, double duration = 0.12)
    {
        IsExiting = true;
        if (animate) Exit.Tween(0, wall, duration, AgentLoopEase.EaseOut);
        else Exit.Jump(0);
    }

    public bool IsGone(double wall) => IsExiting && !Exit.IsMoving(wall);

    public bool IsMoving(double wall) => Enter.IsMoving(wall) || Exit.IsMoving(wall) || Fresh.IsMoving(wall);
}

/// <summary>Visual lane holding placeholder fade + entering/exiting chips.</summary>
internal sealed class AgentLoopLaneVisual
{
    public AgentLoopValue Placeholder = new(1);
    public List<AgentLoopChipVisual> Chips { get; } = new(3);
    public AgentLoopChipVisual? Current { get; private set; }

    public void Show(AgentLoopChipState chip, double wall, bool animate)
    {
        if (Current?.State == chip) return;
        RemoveCurrent(wall, animate, 0.08);
        Placeholder.To(0, wall, 0.08, animate, AgentLoopEase.EaseOut);
        var visual = new AgentLoopChipVisual(chip, wall, animate, enterDelay: 0.1);
        Chips.Add(visual);
        Current = visual;
    }

    public void Clear(double wall, bool animate)
    {
        RemoveCurrent(wall, animate, 0.08);
        Placeholder.To(1, wall, 0.16, animate, AgentLoopEase.EaseOut);
    }

    public void Prune(double wall)
    {
        for (int i = Chips.Count - 1; i >= 0; i--)
        {
            if (Chips[i].IsGone(wall))
            {
                Chips.RemoveAt(i);
            }
        }
    }

    public bool IsMoving(double wall)
    {
        if (Placeholder.IsMoving(wall)) return true;
        for (int i = 0; i < Chips.Count; i++)
        {
            if (Chips[i].IsMoving(wall)) return true;
        }
        return false;
    }

    private void RemoveCurrent(double wall, bool animate, double seconds)
    {
        if (Current is null) return;
        Current.BeginExit(wall, animate, seconds);
        Current = null;
        if (!animate) Prune(wall);
    }
}

/// <summary>Live pin animation tracks under a lower station (Take action or Verify).</summary>
internal struct AgentLoopPinVisual
{
    public bool Has;
    public AgentLoopValue Draw;
    public AgentLoopValue Presence;
    public AgentLoopValue Lit;
}

/// <summary>
/// Full wall-clock visual state for the <see cref="AgentLoop"/> stage, mirroring <c>AgentLoopRing</c>,
/// <c>AgentLoopStage</c>, and <c>AgentLoopParts</c> with zero per-frame allocations.
/// </summary>
internal sealed class AgentLoopStageVisualState
{
    public readonly AgentLoopValue[] NodeActive = new AgentLoopValue[3];
    public readonly AgentLoopValue[] NodeVisited = new AgentLoopValue[3];
    public readonly AgentLoopValue[] HoverAmount = new AgentLoopValue[3];
    public readonly AgentLoopPinVisual[] Pins = new AgentLoopPinVisual[2];

    public AgentLoopValue HeadOpacity;
    public AgentLoopValue DoneProgress;
    public AgentLoopValue DoneAlpha;
    public AgentLoopValue Tokens;
    public AgentLoopValue ContextPlaceholder = new(1);

    // Center line rolling counter & ending crossfade
    public int PrevLoopNumber;
    public int CurrentLoopNumber;
    public AgentLoopValue LoopRoll = new(1);
    public AgentLoopValue CenterSwap = new(1);
    public string PrevCenterKind = "ready";
    public string CurrentCenterKind = "ready";

    // Header status crossfade
    public AgentLoopPhase PrevStatusPhase = AgentLoopPhase.Ready;
    public AgentLoopPhase CurrentStatusPhase = AgentLoopPhase.Ready;
    public AgentLoopValue StatusSwap = new(1);

    public AgentLoopStation? CompactPinStation;
    public AgentLoopStation? HoveredStation;
    public AgentLoopValue HoverTooltipOpacity;

    public AgentLoopLaneVisual CheckLane { get; } = new();
    public AgentLoopLaneVisual CallLane { get; } = new();
    public AgentLoopLaneVisual CompactLane { get; } = new();
    public List<AgentLoopBlockVisual> Blocks { get; } = new(4);

    public AgentLoopStageVisualState()
    {
        for (int i = 0; i < Pins.Length; i++)
        {
            Pins[i].Lit = new AgentLoopValue(0.32);
        }
    }

    public static int PinIndex(AgentLoopStation station) => station == AgentLoopStation.Verify ? 1 : 0;

    public void SetNodes(AgentLoopScene scene, double wall, bool animate)
    {
        for (int i = 0; i < 3; i++)
        {
            var st = scene[(AgentLoopStation)i];
            NodeActive[i].To(st == AgentLoopNodeState.Active ? 1 : 0, wall, 0.24, animate);
            NodeVisited[i].To(st == AgentLoopNodeState.Visited ? 1 : 0, wall, 0.24, animate);
        }
        var active = scene.ActiveStation;
        for (int i = 0; i < Pins.Length; i++)
        {
            double lit = active == (i == 0 ? AgentLoopStation.Act : AgentLoopStation.Verify) ? 1.0 : 0.32;
            Pins[i].Lit.To(lit, wall, 0.24, animate);
        }
        ApplyChipAndBlockLooks(scene, wall, animate);
    }

    public void ApplyChipAndBlockLooks(AgentLoopScene scene, double wall, bool animate)
    {
        var active = scene.ActiveStation;
        ApplyLaneLook(CheckLane, scene, active, wall, animate);
        ApplyLaneLook(CallLane, scene, active, wall, animate);
        ApplyLaneLook(CompactLane, scene, active, wall, animate);
        for (int i = 0; i < Blocks.Count; i++)
        {
            var block = Blocks[i];
            if (!block.IsExiting)
            {
                block.SetFresh(block.Slot == scene.FreshBlock, wall, animate);
            }
        }
    }

    private static void ApplyLaneLook(AgentLoopLaneVisual lane, AgentLoopScene scene, AgentLoopStation? active, double wall, bool animate)
    {
        if (lane.Current is not { } chip) return;
        var look = scene.Ending != AgentLoopEnding.None || !scene.HasStarted
            ? AgentLoopChipLook.Rest
            : active == chip.State.Station ? AgentLoopChipLook.Active : AgentLoopChipLook.Dim;
        chip.SetLook(look, wall, animate);
    }

    public void SetHead(bool visible, double wall, bool animate)
        => HeadOpacity.To(visible ? 1 : 0, wall, 0.24, animate);

    public void DrawPin(AgentLoopStation station, double wall, bool animate)
    {
        ref var pin = ref Pins[PinIndex(station)];
        pin.Has = true;
        pin.Presence.Jump(1);
        if (animate)
        {
            pin.Draw.Jump(0);
            pin.Draw.Tween(1, wall, 0.18, AgentLoopEase.Standard);
        }
        else
        {
            pin.Draw.Jump(1);
        }
    }

    public void SetPinShown(AgentLoopStation station, bool shown)
    {
        ref var pin = ref Pins[PinIndex(station)];
        pin.Has = shown;
        pin.Draw.Jump(shown ? 1 : 0);
        pin.Presence.Jump(shown ? 1 : 0);
    }

    public void ClearPins(double wall, bool animate)
    {
        for (int i = 0; i < Pins.Length; i++)
        {
            Pins[i].Presence.To(0, wall, 0.10, animate);
            if (!animate) Pins[i].Has = false;
        }
    }

    public void SetDone(bool done, double wall, bool animate)
    {
        if (done)
        {
            if (animate)
            {
                DoneProgress.Jump(0);
                DoneProgress.Tween(1, wall, 0.76, AgentLoopEase.InOut);
                DoneAlpha.Tween(1, wall, 0.16, AgentLoopEase.Standard);
            }
            else
            {
                DoneProgress.Jump(1);
                DoneAlpha.Jump(1);
            }
        }
        else
        {
            DoneAlpha.To(0, wall, 0.16, animate);
        }
    }

    public void SetTokens(long total, double wall, bool animate)
    {
        if (animate) Tokens.Tween(total, wall, 0.50, AgentLoopEase.Standard);
        else Tokens.Jump(total);
    }

    public void OnLoop(int oneBasedLoop, double wall, bool animate)
    {
        if (CurrentCenterKind == "counter" && CurrentLoopNumber != oneBasedLoop)
        {
            PrevLoopNumber = CurrentLoopNumber;
            CurrentLoopNumber = oneBasedLoop;
            if (animate)
            {
                LoopRoll.Jump(0);
                LoopRoll.Tween(1, wall, 0.24, AgentLoopEase.Standard);
            }
            else
            {
                LoopRoll.Jump(1);
            }
            return;
        }
        PrevCenterKind = CurrentCenterKind;
        CurrentCenterKind = "counter";
        PrevLoopNumber = oneBasedLoop;
        CurrentLoopNumber = oneBasedLoop;
        LoopRoll.Jump(1);
        if (animate && PrevCenterKind != CurrentCenterKind)
        {
            CenterSwap.Jump(0);
            CenterSwap.Tween(1, wall, 0.20, AgentLoopEase.Standard);
        }
        else
        {
            CenterSwap.Jump(1);
        }
    }

    public void OnCenterEnding(AgentLoopEnding ending, double wall, bool animate)
    {
        string next = ending switch
        {
            AgentLoopEnding.Done => "done",
            AgentLoopEnding.Stopped => "stopped",
            _ => "ready",
        };
        if (next == CurrentCenterKind) return;
        PrevCenterKind = CurrentCenterKind;
        CurrentCenterKind = next;
        if (animate)
        {
            CenterSwap.Jump(0);
            CenterSwap.Tween(1, wall, 0.22, AgentLoopEase.Standard);
        }
        else
        {
            CenterSwap.Jump(1);
        }
    }

    public void SetStatusPhase(AgentLoopPhase phase, double wall, bool animate)
    {
        if (phase == CurrentStatusPhase) return;
        PrevStatusPhase = CurrentStatusPhase;
        CurrentStatusPhase = phase;
        if (animate)
        {
            StatusSwap.Jump(0);
            StatusSwap.Tween(1, wall, 0.18, AgentLoopEase.Standard);
        }
        else
        {
            StatusSwap.Jump(1);
        }
    }

    public void AddBlock(int slot, AgentLoopContext context, AgentLoopScene scene, double wall, bool animate)
    {
        ContextPlaceholder.To(0, wall, 0.10, animate, AgentLoopEase.EaseOut);
        var block = new AgentLoopBlockVisual(slot, context, wall, animate);
        Blocks.Add(block);
        SetTokens(scene.Tokens, wall, animate);
        ApplyChipAndBlockLooks(scene, wall, animate);
    }

    public void OnChip(AgentLoopChipState chip, AgentLoopScene scene, double wall, bool animate)
    {
        var lane = chip.Station == AgentLoopStation.Verify ? CheckLane : CallLane;
        lane.Show(chip, wall, animate);
        CompactLane.Show(chip, wall, animate);
        CompactPinStation = chip.Station;
        DrawPin(chip.Station, wall, animate);
        ApplyChipAndBlockLooks(scene, wall, animate);
    }

    public void OnResolved(AgentLoopChipState chip, AgentLoopScene scene, double wall, bool animate)
    {
        ResolveInLane(CheckLane, chip, wall, animate);
        ResolveInLane(CallLane, chip, wall, animate);
        ResolveInLane(CompactLane, chip, wall, animate);
        ApplyChipAndBlockLooks(scene, wall, animate);
    }

    private static void ResolveInLane(AgentLoopLaneVisual lane, AgentLoopChipState chip, double wall, bool animate)
    {
        if (lane.Current is { } visual && ReferenceEquals(visual.State, chip))
        {
            visual.MarkResolved(wall, animate);
        }
    }

    public void SetHoveredStation(AgentLoopStation? station, double wall, bool animate)
    {
        if (HoveredStation == station) return;
        HoveredStation = station;
        for (int i = 0; i < 3; i++)
        {
            bool h = station == (AgentLoopStation)i;
            HoverAmount[i].To(h ? 1 : 0, wall, 0.16, animate);
        }
        HoverTooltipOpacity.To(station.HasValue ? 1 : 0, wall, 0.16, animate);
    }

    public void Reset(AgentLoopScene scene, double wall, bool animate)
    {
        CheckLane.Clear(wall, animate);
        CallLane.Clear(wall, animate);
        CompactLane.Clear(wall, animate);
        CompactPinStation = null;
        for (int i = 0; i < Blocks.Count; i++)
        {
            if (!Blocks[i].IsExiting)
            {
                Blocks[i].BeginExit(wall, animate, 0.12);
            }
        }
        if (!animate) Blocks.Clear();
        ContextPlaceholder.To(1, wall, 0.16, animate, AgentLoopEase.EaseOut);
        SetTokens(0, wall, animate);
        SetNodes(scene, wall, animate);
        SetHead(false, wall, animate);
        ClearPins(wall, animate);
        SetDone(false, wall, animate);
        OnCenterEnding(AgentLoopEnding.None, wall, animate);
    }

    public void SyncImmediate(AgentLoopScene scene, IReadOnlyList<AgentLoopIteration> run, double wall)
    {
        CheckLane.Clear(wall, false);
        CallLane.Clear(wall, false);
        CompactLane.Clear(wall, false);
        if (scene.CheckChip is { } check) CheckLane.Show(check, wall, false);
        if (scene.CallChip is { } call) CallLane.Show(call, wall, false);
        if (scene.LatestChip is { } latest)
        {
            CompactLane.Show(latest, wall, false);
            CompactPinStation = latest.Station;
        }
        else
        {
            CompactPinStation = null;
        }

        Blocks.Clear();
        for (int i = 0; i < scene.Blocks && i < run.Count; i++)
        {
            Blocks.Add(new AgentLoopBlockVisual(i, run[i].Gather, wall, false));
        }
        ContextPlaceholder.Jump(scene.Blocks > 0 ? 0 : 1);
        Tokens.Jump(scene.Tokens);
        SetNodes(scene, wall, false);
        SetHead(scene.HeadVisible, wall, false);
        SetPinShown(AgentLoopStation.Act, scene.CallChip is not null);
        SetPinShown(AgentLoopStation.Verify, scene.CheckChip is not null);
        SetDone(scene.Ending == AgentLoopEnding.Done, wall, false);
        if (scene.Ending != AgentLoopEnding.None)
        {
            OnCenterEnding(scene.Ending, wall, false);
        }
        else if (scene.Loop >= 0)
        {
            OnLoop(scene.Loop + 1, wall, false);
        }
        else
        {
            OnCenterEnding(AgentLoopEnding.None, wall, false);
        }
    }

    public void Prune(double wall)
    {
        CheckLane.Prune(wall);
        CallLane.Prune(wall);
        CompactLane.Prune(wall);
        for (int i = Blocks.Count - 1; i >= 0; i--)
        {
            if (Blocks[i].IsGone(wall))
            {
                Blocks.RemoveAt(i);
            }
        }
    }

    public bool IsAnimating(double wall)
    {
        if (HeadOpacity.IsMoving(wall) || DoneProgress.IsMoving(wall) || DoneAlpha.IsMoving(wall)
            || Tokens.IsMoving(wall) || ContextPlaceholder.IsMoving(wall)
            || LoopRoll.IsMoving(wall) || CenterSwap.IsMoving(wall) || StatusSwap.IsMoving(wall)
            || HoverTooltipOpacity.IsMoving(wall))
        {
            return true;
        }
        for (int i = 0; i < 3; i++)
        {
            if (NodeActive[i].IsMoving(wall) || NodeVisited[i].IsMoving(wall) || HoverAmount[i].IsMoving(wall))
            {
                return true;
            }
        }
        for (int i = 0; i < Pins.Length; i++)
        {
            if (Pins[i].Draw.IsMoving(wall) || Pins[i].Presence.IsMoving(wall) || Pins[i].Lit.IsMoving(wall))
            {
                return true;
            }
        }
        if (CheckLane.IsMoving(wall) || CallLane.IsMoving(wall) || CompactLane.IsMoving(wall))
        {
            return true;
        }
        for (int i = 0; i < Blocks.Count; i++)
        {
            if (Blocks[i].IsMoving(wall)) return true;
        }
        return false;
    }
}
