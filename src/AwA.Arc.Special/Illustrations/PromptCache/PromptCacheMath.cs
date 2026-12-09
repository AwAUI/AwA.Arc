using System;
using System.Collections.Generic;
using System.Globalization;
using AwAUI;
using AwAUI.Graphics;

namespace AwA.Arc.Special;

/// <summary>How a <see cref="PromptCache"/> part lays out at the card's content width.</summary>
public enum PromptCacheWidthMode
{
    /// <summary>660px of content and more.</summary>
    Wide,

    /// <summary>480px..659px of content.</summary>
    Narrow,

    /// <summary>Under 480px of content.</summary>
    Compact,
}

/// <summary>
/// The arithmetic of <see cref="PromptCache"/>, ported 1:1 from official <c>TKCode.Arc.PromptCacheMath</c>:
/// request classification (write, hit, partial hit), cost &amp; TTFT computation, round summaries, number
/// formats, TTL countdown, and exponentially damped ring follow.
/// </summary>
public static class PromptCacheMath
{
    /// <summary>Remaining seconds at or under which the ring turns to the warning color.</summary>
    public const double LowSeconds = 60;

    /// <summary>The ring's display value moves toward its target with this time constant (≈ 21% of the distance per 60 Hz frame).</summary>
    public const double RingFollowSeconds = 0.068;

    /// <summary>The default first-token model: a fixed overhead, prefill of new tokens and a much faster load of cached ones.</summary>
    public static double DefaultFirstToken(int processedTokens, int cachedTokens)
        => 0.40 + processedTokens / 45_000.0 + cachedTokens / 600_000.0;

    /// <summary>The sum of <paramref name="tokens"/> from <paramref name="from"/> (inclusive) to <paramref name="to"/> (exclusive).</summary>
    public static int Sum(IReadOnlyList<int> tokens, int from = 0, int to = int.MaxValue)
    {
        int sum = 0;
        for (int i = Math.Max(0, from); i < Math.Min(to, tokens.Count); i++)
        {
            sum += Math.Max(0, tokens[i]);
        }
        return sum;
    }

    /// <summary>
    /// The kind of a request and where its match breaks: a write when the cache is cold, a partial hit at
    /// <paramref name="changeIndex"/> when a change is armed (a write when it is the first segment), a hit otherwise.
    /// </summary>
    public static (PromptCacheRequestKind Kind, int? Break) Classify(bool warm, bool armed, int changeIndex, int segmentCount)
    {
        if (!warm)
        {
            return (PromptCacheRequestKind.Write, null);
        }
        if (armed && changeIndex >= 0 && changeIndex < segmentCount)
        {
            return changeIndex == 0 ? (PromptCacheRequestKind.Write, null) : (PromptCacheRequestKind.Partial, changeIndex);
        }
        return (PromptCacheRequestKind.Hit, null);
    }

    /// <summary>Computes the outcome of one request.</summary>
    public static PromptCacheResult Compute(
        IReadOnlyList<int> segments,
        int messageTokens,
        PromptCacheRequestKind kind,
        int? breakIndex,
        PromptCachePricing pricing,
        PromptCacheFirstTokenEstimator firstToken)
    {
        int prefix = Sum(segments);
        int message = Math.Max(0, messageTokens);
        double input = pricing.InputPrice / 1e6;
        double write = pricing.CacheWritePrice / 1e6;
        double read = pricing.CacheReadPrice / 1e6;
        int cached;
        int written;
        switch (kind)
        {
            case PromptCacheRequestKind.Hit:
                cached = prefix;
                written = 0;
                break;
            case PromptCacheRequestKind.Partial when breakIndex is { } k:
                cached = Sum(segments, 0, k);
                written = prefix - cached;
                break;
            default:
                cached = 0;
                written = prefix;
                break;
        }
        int processed = written + message;
        return new PromptCacheResult
        {
            Kind = kind,
            BreakIndex = kind == PromptCacheRequestKind.Partial ? breakIndex : null,
            CachedTokens = cached,
            WrittenTokens = written,
            ProcessedTokens = processed,
            Cost = cached * read + written * write + message * input,
            UncachedCost = (prefix + message) * input,
            FirstToken = Safe(firstToken(processed, cached)),
            UncachedFirstToken = Safe(firstToken(prefix + message, 0)),
        };
    }

    private static double Safe(double value) => double.IsFinite(value) ? Math.Max(0, value) : 0;

    /// <summary>
    /// The cost summary of the requests so far: the totals with and without the cache, the rounded percentage between them
    /// and whether the cached total is higher (the first write costs more than an uncached request).
    /// </summary>
    public static (double Cost, double Uncached, int Percent, bool Higher) CostSummary(IEnumerable<PromptCacheResult> results)
    {
        double cost = 0;
        double uncached = 0;
        foreach (var r in results)
        {
            cost += r.Cost;
            uncached += r.UncachedCost;
        }
        if (uncached <= 0)
        {
            return (cost, uncached, 0, false);
        }
        double ratio = cost / uncached;
        return (cost, uncached, (int)Math.Round(Math.Abs(1 - ratio) * 100, MidpointRounding.AwayFromZero), ratio > 1);
    }

    /// <summary>
    /// The first-token summary over cache hits only (writes and partial hits are left out): how many hits, their average
    /// first token with and without the cache, and the speedup (0 without hits).
    /// </summary>
    public static (int Hits, double FirstToken, double Uncached, double Speedup) SpeedSummary(IEnumerable<PromptCacheResult> results)
    {
        int hits = 0;
        double first = 0;
        double uncached = 0;
        foreach (var r in results)
        {
            if (r.Kind != PromptCacheRequestKind.Hit)
            {
                continue;
            }
            hits++;
            first += r.FirstToken;
            uncached += r.UncachedFirstToken;
        }
        if (hits == 0)
        {
            return (0, 0, 0, 0);
        }
        first /= hits;
        uncached /= hits;
        return (hits, first, uncached, first > 0 ? uncached / first : 0);
    }

    /// <summary>A token count: whole numbers under 1,000, then one decimal with K (or M), dropping ".0" (6K, 48.6K, 240).</summary>
    public static string FormatTokens(double tokens)
    {
        double value = Math.Max(0, tokens);
        double whole = Math.Round(value, MidpointRounding.AwayFromZero);
        if (whole < 1000)
        {
            return whole.ToString("0", CultureInfo.InvariantCulture);
        }
        double thousands = Math.Round(value / 100, MidpointRounding.AwayFromZero) / 10;
        if (thousands < 1000)
        {
            return thousands.ToString("0.#", CultureInfo.InvariantCulture) + "K";
        }
        double millions = Math.Round(value / 100_000, MidpointRounding.AwayFromZero) / 10;
        return millions.ToString("0.#", CultureInfo.InvariantCulture) + "M";
    }

    /// <summary>A cost: "$" and four decimals.</summary>
    public static string FormatCost(double dollars) => "$" + Math.Max(0, dollars).ToString("0.0000", CultureInfo.InvariantCulture);

    /// <summary>A price per million tokens: "$" and two decimals.</summary>
    public static string FormatPrice(double dollars) => "$" + Math.Max(0, dollars).ToString("0.00", CultureInfo.InvariantCulture);

    /// <summary>Seconds: two decimals and "s".</summary>
    public static string FormatSeconds(double seconds) => Math.Max(0, seconds).ToString("0.00", CultureInfo.InvariantCulture) + "s";

    /// <summary>A speedup: one decimal and "x".</summary>
    public static string FormatSpeedup(double ratio) => Math.Max(0, ratio).ToString("0.0", CultureInfo.InvariantCulture) + "x";

    /// <summary>A percentage: a whole number and "%".</summary>
    public static string FormatPercent(double percent)
        => Math.Round(Math.Max(0, percent), MidpointRounding.AwayFromZero).ToString("0", CultureInfo.InvariantCulture) + "%";

    /// <summary>A clock reading m:ss of whole <paramref name="seconds"/>.</summary>
    public static string FormatClock(double seconds)
    {
        int total = (int)Math.Max(0, Math.Floor(seconds + 1e-9));
        return (total / 60).ToString(CultureInfo.InvariantCulture) + ":" + (total % 60).ToString("00", CultureInfo.InvariantCulture);
    }

    /// <summary>The ring and countdown's remaining whole seconds: ceil(ttl − elapsed), kept within 0 and the time to live.</summary>
    public static int RemainingSeconds(double elapsed, double ttl)
    {
        if (!(ttl > 0))
        {
            return 0;
        }
        double remaining = Math.Ceiling(ttl - Math.Max(0, elapsed) - 1e-9);
        return (int)Math.Clamp(remaining, 0, Math.Ceiling(ttl));
    }

    /// <summary>The share of the time to live that has passed (0 = just used, 1 = expired).</summary>
    public static double Drained(double elapsed, double ttl) => ttl > 0 ? Math.Clamp(elapsed / ttl, 0, 1) : 1;

    /// <summary>True when at most <see cref="LowSeconds"/> remain.</summary>
    public static bool IsLow(double elapsed, double ttl) => RemainingSeconds(elapsed, ttl) <= LowSeconds;

    /// <summary>The ring's display value after <paramref name="dt"/> story seconds of following <paramref name="target"/>.</summary>
    public static double Follow(double value, double target, double dt)
        => dt <= 0 ? value : value + (target - value) * (1 - Math.Exp(-dt / RingFollowSeconds));

    /// <summary>A time to live as words for the header ("5-minute", "90-second", "1-hour").</summary>
    public static string DescribeTtl(double ttl)
    {
        int seconds = (int)Math.Round(Math.Max(0, ttl));
        if (seconds >= 3600 && seconds % 3600 == 0)
        {
            return (seconds / 3600).ToString(CultureInfo.InvariantCulture) + "-hour";
        }
        if (seconds >= 60 && seconds % 60 == 0)
        {
            return (seconds / 60).ToString(CultureInfo.InvariantCulture) + "-minute";
        }
        return seconds.ToString(CultureInfo.InvariantCulture) + "-second";
    }

    /// <summary>A time to live as a duration in a sentence ("5 minutes", "90 seconds", "1 hour").</summary>
    public static string DurationWords(double ttl)
    {
        int seconds = (int)Math.Round(Math.Max(0, ttl));
        if (seconds >= 3600 && seconds % 3600 == 0)
        {
            int h = seconds / 3600;
            return h == 1 ? "1 hour" : h.ToString(CultureInfo.InvariantCulture) + " hours";
        }
        if (seconds >= 60 && seconds % 60 == 0)
        {
            int m = seconds / 60;
            return m == 1 ? "1 minute" : m.ToString(CultureInfo.InvariantCulture) + " minutes";
        }
        return seconds == 1 ? "1 second" : seconds.ToString(CultureInfo.InvariantCulture) + " seconds";
    }

    /// <summary>A price ratio for captions ("0.1", "1.25").</summary>
    public static string FormatRatio(double ratio) => Math.Max(0, ratio).ToString("0.##", CultureInfo.InvariantCulture);

    /// <summary>Computes the responsive width mode from content width (card width minus 50px padding+border).</summary>
    public static PromptCacheWidthMode ModeForContentWidth(double contentWidth)
        => contentWidth < 480.0 ? PromptCacheWidthMode.Compact : contentWidth < 660.0 ? PromptCacheWidthMode.Narrow : PromptCacheWidthMode.Wide;
}

/// <summary>
/// The story times of one request of a <see cref="PromptCache"/>, in story seconds (speed 1), all derived from its start.
/// Ported 1:1 from official <c>TKCode.Arc.PromptCacheRequestPlan</c>.
/// </summary>
public sealed class PromptCacheRequestPlan
{
    public PromptCacheRequestKind Kind { get; init; }
    public int? Break { get; init; }
    public double Start { get; init; }
    public double Done { get; init; }
    public int CachedTo { get; init; }
    public int SweepFrom { get; init; }
    public double[] SweepStarts { get; init; } = [];
    public double[] SweepDurations { get; init; } = [];
    public double MessageStart { get; init; }
    public double MessageDuration { get; init; }
    public double BandStart { get; init; } = double.NaN;
    public double FlightStart { get; init; } = double.NaN;
    public double Land { get; init; } = double.NaN;
    public double MarkStart { get; init; } = double.NaN;
    public double PanelWritingAt { get; init; } = double.NaN;
    public double RefreshAt { get; init; } = double.NaN;
    public bool Writes => Kind != PromptCacheRequestKind.Hit;
}

/// <summary>The pacing of a <see cref="PromptCache"/> story (measured at speed 1) and the request planner.</summary>
public static class PromptCacheTimeline
{
    public const double SweepSeconds = 1.1;
    public const double MessageSeconds = 0.12;
    public const double FlightSeconds = 0.46;
    public const double LandAfter = 0.45;
    public const double DoneAfterLand = 0.067;
    public const double HitSeconds = 0.584;
    public const double HitMessageDelay = 0.28;
    public const double BandSeconds = 0.52;
    public const double BandWidth = 0.34;
    public const double CachedFadeSeconds = 0.16;
    public const double RefreshDelay = 0.19;
    public const double PartialSweepDelay = 0.24;
    public const double MarkDelay = 0.14;
    public const double MarkSeconds = 0.2;
    public const double PartialPanelDelay = 0.134;
    public const double CloseSeconds = 0.18;
    public const double CloseStagger = 0.03;
    public const double RollSeconds = 0.42;
    public const double RowFadeSeconds = 0.24;
    public const double OpeningSeconds = 0.704;
    public const double DwellSeconds = 0.9;
    public const double ContinueSeconds = 0.235;
    public const double GapSeconds = 0.555;
    public const double IdleSeconds = 0.9;
    public const double DrainSeconds = 4.2;
    public const double ReducedOpening = 0.7;
    public const double ReducedBetween = 1.4;
    public const double ReducedIdle = 1.4;
    public const double ReducedExpired = 1.7;

    /// <summary>The S curve of the gap clock.</summary>
    public static double SmoothStep(double t)
    {
        t = Math.Clamp(t, 0, 1);
        return t * t * (3 - 2 * t);
    }

    /// <summary>Ease-out cubic (the number rolls).</summary>
    public static double EaseOutCubic(double t)
    {
        t = Math.Clamp(t, 0, 1);
        double u = 1 - t;
        return 1 - u * u * u;
    }

    /// <summary>Arc standard cubic-bezier (0.22, 1, 0.36, 1) matching <c>ArcEasings.Standard</c>.</summary>
    public static double EaseArcStandard(double x) => EvalCubicBezier(x, 0.22, 1.0, 0.36, 1.0);

    /// <summary>Arc in-out cubic-bezier (0.65, 0, 0.35, 1) matching <c>ArcEasings.InOut</c>.</summary>
    public static double EaseArcInOut(double x) => EvalCubicBezier(x, 0.65, 0.0, 0.35, 1.0);

    private static double EvalCubicBezier(double x, double x1, double y1, double x2, double y2)
    {
        if (x <= 0) return 0;
        if (x >= 1) return 1;
        // Solve Bx(u) = x using Newton-Raphson with bisection fallback
        double u = x;
        double lo = 0;
        double hi = 1;
        for (int i = 0; i < 8; i++)
        {
            double bx = BezierSample(u, x1, x2);
            double err = bx - x;
            if (Math.Abs(err) < 1e-6) break;
            if (err < 0) lo = u;
            else hi = u;
            double deriv = BezierDerivative(u, x1, x2);
            if (Math.Abs(deriv) > 1e-6)
            {
                double next = u - err / deriv;
                u = next > lo && next < hi ? next : 0.5 * (lo + hi);
            }
            else
            {
                u = 0.5 * (lo + hi);
            }
        }
        return BezierSample(u, y1, y2);
    }

    private static double BezierSample(double u, double p1, double p2)
    {
        double inv = 1 - u;
        return 3 * inv * inv * u * p1 + 3 * inv * u * u * p2 + u * u * u;
    }

    private static double BezierDerivative(double u, double p1, double p2)
    {
        double inv = 1 - u;
        return 3 * inv * inv * p1 + 6 * inv * u * (p2 - p1) + 3 * u * u * (1 - p2);
    }

    /// <summary>The square root growth of each segment (bar widths use it).</summary>
    public static double[] Grows(IReadOnlyList<int> tokens)
    {
        var grows = new double[tokens.Count];
        for (int i = 0; i < grows.Length; i++)
        {
            grows[i] = Math.Sqrt(Math.Max(0, tokens[i]));
        }
        return grows;
    }

    /// <summary>Each prefix segment's sweep time: <see cref="SweepSeconds"/> spread proportionally across prefix + message slot.</summary>
    public static double[] SweepDurations(IReadOnlyList<double> grows, double messageGrow)
    {
        double total = messageGrow;
        for (int i = 0; i < grows.Count; i++)
        {
            total += grows[i];
        }
        var durations = new double[grows.Count];
        if (total <= 0)
        {
            return durations;
        }
        for (int i = 0; i < durations.Length; i++)
        {
            durations[i] = SweepSeconds * grows[i] / total;
        }
        return durations;
    }

    /// <summary>Plans one request that starts at <paramref name="start"/>.</summary>
    public static PromptCacheRequestPlan Plan(
        PromptCacheRequestKind kind,
        int? breakIndex,
        IReadOnlyList<double> sweepDurations,
        double start,
        bool full)
    {
        int n = sweepDurations.Count;
        var starts = new double[n];
        Array.Fill(starts, double.NaN);
        if (!full)
        {
            int cachedTo = kind switch
            {
                PromptCacheRequestKind.Hit => n,
                PromptCacheRequestKind.Partial => breakIndex ?? 0,
                _ => 0,
            };
            for (int i = cachedTo; i < n; i++)
            {
                starts[i] = start;
            }
            return new PromptCacheRequestPlan
            {
                Kind = kind,
                Break = kind == PromptCacheRequestKind.Partial ? breakIndex : null,
                Start = start,
                Done = start,
                CachedTo = cachedTo,
                SweepFrom = cachedTo,
                SweepStarts = starts,
                SweepDurations = new double[n],
                MessageStart = start,
                MessageDuration = 0,
                BandStart = cachedTo > 0 ? start : double.NaN,
                FlightStart = kind == PromptCacheRequestKind.Hit ? double.NaN : start,
                Land = kind == PromptCacheRequestKind.Hit ? double.NaN : start,
                MarkStart = kind == PromptCacheRequestKind.Partial ? start : double.NaN,
                PanelWritingAt = kind == PromptCacheRequestKind.Hit ? double.NaN : start,
                RefreshAt = start,
            };
        }

        var durations = new double[n];
        for (int i = 0; i < n; i++) durations[i] = sweepDurations[i];

        switch (kind)
        {
            case PromptCacheRequestKind.Hit:
                return new PromptCacheRequestPlan
                {
                    Kind = kind,
                    Start = start,
                    Done = start + HitSeconds,
                    CachedTo = n,
                    SweepFrom = n,
                    SweepStarts = starts,
                    SweepDurations = durations,
                    MessageStart = start + HitMessageDelay,
                    MessageDuration = MessageSeconds,
                    BandStart = n > 0 ? start : double.NaN,
                    RefreshAt = start + RefreshDelay,
                };
            case PromptCacheRequestKind.Partial:
            {
                int k = Math.Clamp(breakIndex ?? 0, 0, n);
                double t = start + PartialSweepDelay;
                for (int i = k; i < n; i++)
                {
                    starts[i] = t;
                    t += durations[i];
                }
                double flight = t;
                double land = flight + LandAfter;
                return new PromptCacheRequestPlan
                {
                    Kind = kind,
                    Break = k,
                    Start = start,
                    Done = land + DoneAfterLand,
                    CachedTo = k,
                    SweepFrom = k,
                    SweepStarts = starts,
                    SweepDurations = durations,
                    MessageStart = t,
                    MessageDuration = MessageSeconds,
                    BandStart = k > 0 ? start : double.NaN,
                    FlightStart = flight,
                    Land = land,
                    MarkStart = start + MarkDelay,
                    PanelWritingAt = start + PartialPanelDelay,
                    RefreshAt = land,
                };
            }
            default:
            {
                double t = start;
                for (int i = 0; i < n; i++)
                {
                    starts[i] = t;
                    t += durations[i];
                }
                double land = t + LandAfter;
                return new PromptCacheRequestPlan
                {
                    Kind = kind,
                    Start = start,
                    Done = land + DoneAfterLand,
                    CachedTo = 0,
                    SweepFrom = 0,
                    SweepStarts = starts,
                    SweepDurations = durations,
                    MessageStart = t,
                    MessageDuration = MessageSeconds,
                    FlightStart = t,
                    Land = land,
                    PanelWritingAt = t,
                    RefreshAt = land,
                };
            }
        }
    }

    /// <summary>The longest a request can take (a write: the whole sweep, the flight and the landing).</summary>
    public static double LongestRequest => SweepSeconds + LandAfter + DoneAfterLand + PartialSweepDelay;

    /// <summary>Story seconds the idle clock takes to drain the <paramref name="remaining"/> simulated seconds of a <paramref name="ttl"/>.</summary>
    public static double DrainTime(double remaining, double ttl)
        => ttl > 0 ? DrainSeconds * Math.Clamp(remaining, 0, ttl) / ttl : 0;

    /// <summary>
    /// Lays segments out in a bar of <paramref name="width"/> starting at <paramref name="x"/>: a square root scale with
    /// <paramref name="gap"/> between segments; with a positive <paramref name="messageGrow"/> the bar ends with a message
    /// slot after one more gap, whose rectangle is returned (empty otherwise).
    /// </summary>
    public static Rect Layout(
        IReadOnlyList<double> grows,
        int from,
        int to,
        double messageGrow,
        double x,
        double y,
        double width,
        double height,
        double gap,
        Span<Rect> segments)
    {
        double prefixGrow = 0;
        for (int i = from; i < to; i++)
        {
            prefixGrow += grows[i];
        }
        int count = Math.Max(0, to - from);
        double prefixWidth = width;
        Rect message = default;
        if (messageGrow > 0)
        {
            double share = prefixGrow + messageGrow > 0 ? prefixGrow / (prefixGrow + messageGrow) : 0;
            prefixWidth = Math.Max(0, width - gap) * share;
            double messageX = x + prefixWidth + (count > 0 ? gap : 0);
            message = new Rect((float)messageX, (float)y, (float)Math.Max(0, x + width - messageX), (float)height);
        }
        double available = Math.Max(0, prefixWidth - gap * Math.Max(0, count - 1));
        double cursor = x;
        for (int i = from; i < to; i++)
        {
            double w = prefixGrow > 0 ? available * grows[i] / prefixGrow : (count > 0 ? available / count : 0);
            segments[i - from] = new Rect((float)cursor, (float)y, (float)w, (float)height);
            cursor += w + gap;
        }
        return message;
    }
}

/// <summary>Zero-allocation tweened scalar value matching official <c>ExplainerValue</c>.</summary>
internal struct PromptCacheTweenValue
{
    private double _from;
    private double _to;
    private double _start;
    private double _duration;
    private bool _cubicOut;

    public double Target => _to;

    public void Jump(double value)
    {
        _from = value;
        _to = value;
        _start = 0;
        _duration = 0;
    }

    public void Tween(double to, double now, double duration, bool cubicOut = true)
    {
        double current = Value(now);
        _from = current;
        _to = to;
        _start = now;
        _duration = Math.Max(0, duration);
        _cubicOut = cubicOut;
    }

    public readonly double Value(double now)
    {
        if (_duration <= 0 || now >= _start + _duration)
        {
            return _to;
        }
        if (now <= _start)
        {
            return _from;
        }
        double t = (now - _start) / _duration;
        double e = _cubicOut ? PromptCacheTimeline.EaseOutCubic(t) : PromptCacheTimeline.EaseArcStandard(t);
        return _from + (_to - _from) * e;
    }

    public readonly bool IsMoving(double now) => _duration > 0 && now < _start + _duration;
}
