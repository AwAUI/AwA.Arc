using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using AwAUI.Svg;

namespace AwA.Arc.Special;

/// <summary>What a packet carries, which sets its color.</summary>
internal enum DnsResolutionPacketKind
{
    Query,
    Referral,
    Answer,
}

/// <summary>The cache box's last check.</summary>
internal enum DnsResolutionCacheFlash
{
    None,
    Miss,
    Hit,
}

/// <summary>Where the story stands, as its status line shows it.</summary>
internal enum DnsResolutionPhase
{
    Ready,
    Playing,
    Paused,
    Done,
}

/// <summary>A packet in flight on the story clock.</summary>
internal sealed record DnsResolutionPacket(
    DnsResolutionNode From,
    DnsResolutionNode To,
    DnsResolutionPacketKind Kind,
    double Start,
    double Duration);

/// <summary>One line of the message log.</summary>
internal sealed record DnsResolutionLogLine(
    DnsResolutionNode From,
    DnsResolutionNode To,
    DnsResolutionPacketKind Kind,
    string Text,
    double At);

/// <summary>Exact cubic-bezier easing curves matching <c>TKCode.Arc.Motion.ArcEasings</c>.</summary>
internal static class DnsResolutionEasings
{
    /// <summary><c>ArcEasings.Standard</c>: cubic-bezier(0.22, 1, 0.36, 1).</summary>
    public static double Standard(double t) => CubicBezier(t, 0.22, 1.0, 0.36, 1.0);

    /// <summary><c>ArcEasings.InOut</c>: cubic-bezier(0.65, 0, 0.35, 1).</summary>
    public static double InOut(double t) => CubicBezier(t, 0.65, 0.0, 0.35, 1.0);

    private static double CubicBezier(double x, double x1, double y1, double x2, double y2)
    {
        if (x <= 0.0) return 0.0;
        if (x >= 1.0) return 1.0;

        // Newton-Raphson with bisection fallback to solve B_x(u) = x.
        double lo = 0.0;
        double hi = 1.0;
        double u = x;
        for (int i = 0; i < 8; i++)
        {
            double bx = SampleBezier(u, x1, x2) - x;
            if (Math.Abs(bx) < 1e-6) break;
            if (bx < 0.0) lo = u;
            else hi = u;
            double d = SampleBezierDerivative(u, x1, x2);
            if (Math.Abs(d) > 1e-6)
            {
                double next = u - bx / d;
                u = next > lo && next < hi ? next : 0.5 * (lo + hi);
            }
            else
            {
                u = 0.5 * (lo + hi);
            }
        }
        return SampleBezier(u, y1, y2);
    }

    private static double SampleBezier(double u, double p1, double p2)
    {
        double a = 3.0 * p1 - 3.0 * p2 + 1.0;
        double b = 3.0 * p2 - 6.0 * p1;
        double c = 3.0 * p1;
        return ((a * u + b) * u + c) * u;
    }

    private static double SampleBezierDerivative(double u, double p1, double p2)
    {
        double a = 3.0 * p1 - 3.0 * p2 + 1.0;
        double b = 3.0 * p2 - 6.0 * p1;
        double c = 3.0 * p1;
        return (3.0 * a * u + 2.0 * b) * u + c;
    }
}

/// <summary>
/// A scalar animated on the explainer's story clock (seconds of simulated time), matching
/// <c>TKCode.Arc.ExplainerValue</c> with zero per-frame allocations.
/// </summary>
internal struct DnsResolutionValue
{
    private double _from;
    private double _to;
    private double _start;
    private double _duration;
    private Func<double, double>? _easing;

    public DnsResolutionValue(double value)
    {
        _from = _to = value;
        _duration = 0.0;
    }

    public double Target => _to;

    public double Value(double now)
    {
        double t = now - _start;
        if (_duration <= 0.0 || t >= _duration) return _to;
        if (t <= 0.0) return _from;
        double p = t / _duration;
        return _from + (_to - _from) * (_easing is not null ? _easing(p) : p);
    }

    public void Jump(double value)
    {
        _from = _to = value;
        _duration = 0.0;
    }

    public void Tween(double to, double now, double duration, Func<double, double>? easing = null, double delay = 0.0)
    {
        _from = Value(now);
        _to = to;
        _start = now + delay;
        _duration = duration;
        _easing = easing ?? DnsResolutionEasings.Standard;
    }
}

/// <summary>
/// Scripted story beats on the story clock, matching <c>TKCode.Arc.ExplainerScript</c> 1:1.
/// </summary>
internal sealed class DnsResolutionScript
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
        Length = 0.0;
    }

    public void At(double seconds, Action act, bool isStop = false)
    {
        int index = _beats.FindLastIndex(b => b.At <= seconds) + 1;
        _beats.Insert(index, new Beat(seconds, act, isStop));
        Length = Math.Max(Length, seconds);
    }

    public void Rewind() => _next = 0;

    public bool RunTo(double time, Action<double>? setNow = null)
    {
        bool stopped = false;
        while (_next < _beats.Count && _beats[_next].At <= time)
        {
            Beat beat = _beats[_next++];
            setNow?.Invoke(beat.At);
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

/// <summary>What the DNS story has shown so far; the stage draws it at the current story time.</summary>
internal sealed class DnsResolutionScene
{
    /// <summary>When each part last lit up (NaN never).</summary>
    public readonly double[] LitAt = new double[5];

    public DnsResolutionPacket? Packet { get; set; }

    public List<DnsResolutionLogLine> Log { get; } = new();

    public bool HasCacheEntry { get; set; }

    public double CachedAt { get; set; }

    public DnsResolutionCacheFlash CacheFlash { get; set; }

    public double CacheFlashAt { get; set; }

    public bool HasClientAddress { get; set; }

    public double ClientAddressAt { get; set; }

    public int RoundTrips { get; set; }

    public int Lookups { get; set; } = 1;

    public DnsResolutionValue ElapsedMs;

    public double ElapsedTarget { get; set; }

    public bool Finished { get; set; }

    /// <summary>The part that lit last (the one the story is at), or -1.</summary>
    public int Current { get; private set; } = -1;

    public bool HasStarted => Log.Count > 0 || Finished;

    public DnsResolutionScene()
    {
        Reset();
    }

    public void Light(DnsResolutionNode node, double at)
    {
        LitAt[(int)node] = at;
        Current = (int)node;
    }

    public void AddLine(DnsResolutionNode from, DnsResolutionNode to, DnsResolutionPacketKind kind, string text, double at)
        => Log.Add(new DnsResolutionLogLine(from, to, kind, text, at));

    public void Reset()
    {
        Array.Fill(LitAt, double.NaN);
        Packet = null;
        Log.Clear();
        HasCacheEntry = false;
        CachedAt = 0.0;
        CacheFlash = DnsResolutionCacheFlash.None;
        CacheFlashAt = 0.0;
        HasClientAddress = false;
        ClientAddressAt = 0.0;
        RoundTrips = 0;
        Lookups = 1;
        ElapsedMs = new DnsResolutionValue(0.0);
        ElapsedTarget = 0.0;
        Finished = false;
        Current = -1;
    }
}

/// <summary>
/// Lucide 24×24 stroked glyphs for <see cref="DnsResolution"/>, matching <c>TKCode.Arc.ExplainerIcons</c>
/// and <c>DnsResolutionStage.NodeIcon</c> with stroke-width 2.
/// </summary>
internal static class DnsResolutionIcons
{
    private const string StepForwardPath =
        "M10.029 4.285A2 2 0 0 0 7 6v12a2 2 0 0 0 3.029 1.715l9.997-5.998a2 2 0 0 0 .003-3.432z M3 4v16";

    private const string CircleDashedPath =
        "M10.1 2.182a10 10 0 0 1 3.8 0 M13.9 21.818a10 10 0 0 1-3.8 0 M17.609 3.721a10 10 0 0 1 2.69 2.7 " +
        "M2.182 13.9a10 10 0 0 1 0-3.8 M20.279 17.609a10 10 0 0 1-2.7 2.69 M21.818 10.1a10 10 0 0 1 0 3.8 " +
        "M3.721 6.391a10 10 0 0 1 2.7-2.69 M6.391 20.279a10 10 0 0 1-2.69-2.7";

    private static readonly ConcurrentDictionary<SvgDocument, SvgDocument> s_stroked2 = new();

    public static SvgDocument StepForward { get; } = BuildStroked(StepForwardPath, "1.75");

    public static SvgDocument CircleDashed { get; } = BuildStroked(CircleDashedPath, "1.75");

    public static SvgDocument NodeIcon(DnsResolutionNode node)
    {
        SvgDocument raw = node switch
        {
            DnsResolutionNode.Client => ArcIcons.Laptop,
            DnsResolutionNode.Resolver => ArcIcons.Search,
            DnsResolutionNode.Root => ArcIcons.Globe,
            DnsResolutionNode.Tld => ArcIcons.Layers,
            _ => ArcIcons.ShieldCheck,
        };
        return s_stroked2.GetOrAdd(raw, static doc =>
        {
            string? d = ArcIcons.GetPathData(doc);
            return string.IsNullOrEmpty(d) ? doc : BuildStroked(d, "2");
        });
    }

    private static SvgDocument BuildStroked(string pathData, string strokeWidth) => SvgDocument.Parse(
        "<svg xmlns=\"http://www.w3.org/2000/svg\" width=\"24\" height=\"24\" viewBox=\"0 0 24 24\" " +
        "fill=\"none\" stroke=\"currentColor\" stroke-width=\"" + strokeWidth + "\" stroke-linecap=\"round\" stroke-linejoin=\"round\">" +
        "<path d=\"" + pathData + "\"/></svg>");
}
