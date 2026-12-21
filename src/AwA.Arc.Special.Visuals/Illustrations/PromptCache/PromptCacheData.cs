using System;
using System.Collections.Generic;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Localization;
using AwAUI.Svg;

namespace AwA.Arc.Special;

/// <summary>What the cache of a <see cref="PromptCache"/> is doing (includes legacy aliases for backwards compatibility).</summary>
public enum PromptCacheState
{
    /// <summary>Nothing has been written yet.</summary>
    Empty = 0,

    /// <summary>A request is writing (part of) the prefix.</summary>
    Writing = 1,

    /// <summary>A request is reading the cached prefix.</summary>
    Reading = 2,

    /// <summary>The prefix is cached and its time to live counts down.</summary>
    Warm = 3,

    /// <summary>The time to live ran out; the next request writes again.</summary>
    Expired = 4,

    /// <summary>Legacy alias: cold write outcome.</summary>
    Cold = 5,

    /// <summary>Legacy alias: full prefix hit outcome.</summary>
    Hit = 6,

    /// <summary>Legacy alias: partial hit / prefix invalidation outcome.</summary>
    Invalidated = 7,
}

/// <summary>What a request of a <see cref="PromptCache"/> did with the cache.</summary>
public enum PromptCacheRequestKind
{
    /// <summary>Nothing usable was cached: the whole prompt was processed and the prefix written to the cache.</summary>
    Write,

    /// <summary>The whole prefix matched the cache and was read back; only the new message was processed.</summary>
    Hit,

    /// <summary>A changed segment broke the match: the prefix before it was read, the rest processed and written again.</summary>
    Partial,
}

/// <summary>
/// One part of the stable prompt prefix of a <see cref="PromptCache"/> (tool schemas, instructions, documents, the chat so
/// far). Segments are matched against the cache from left to right, so put what changes least first.
/// </summary>
public sealed record PromptCacheSegment(string Id, string Label, int Tokens, Color? Color = null);

/// <summary>One request of a <see cref="PromptCache"/> round: the prefix plus a new message at the end.</summary>
public sealed record PromptCacheRequest(string Prompt, int Tokens, double DelaySeconds = 35)
{
    /// <summary>Alias matching official <c>TKCode.Arc.PromptCacheRequest.Message</c>.</summary>
    public string? Message => Prompt;

    /// <summary>Alias matching official <c>TKCode.Arc.PromptCacheRequest.Gap</c> (simulated seconds since the request before).</summary>
    public double Gap => DelaySeconds;
}

/// <summary>
/// The prices behind every cost a <see cref="PromptCache"/> shows, in dollars per million input tokens.
/// Defaults follow a common pattern: cache writes at 1.25× input price and cache reads at 0.1× input price.
/// </summary>
public sealed class PromptCachePricing
{
    /// <summary>Dollars per million uncached input tokens (default 3.00).</summary>
    public double InputPrice { get; set; } = 3.00;

    /// <summary>Dollars per million tokens written to the cache (default 3.75).</summary>
    public double CacheWritePrice { get; set; } = 3.75;

    /// <summary>Dollars per million tokens read from the cache (default 0.30).</summary>
    public double CacheReadPrice { get; set; } = 0.30;
}

/// <summary>
/// Estimates the seconds to the first output token of a prompt with <paramref name="processedTokens"/> new tokens and
/// <paramref name="cachedTokens"/> tokens loaded from the cache.
/// </summary>
public delegate double PromptCacheFirstTokenEstimator(int processedTokens, int cachedTokens);

/// <summary>The model named in the header of a <see cref="PromptCache"/>.</summary>
public sealed record PromptCacheModel(string Name, SvgDocument? Mark = null, Color? MarkColor = null);

/// <summary>The outcome of one simulated request of a <see cref="PromptCache"/>.</summary>
public sealed class PromptCacheResult
{
    /// <summary>The request's position in its round, from 0.</summary>
    public int Index { get; init; }

    /// <summary>The simulated seconds since the round started when the request was sent.</summary>
    public double Time { get; init; }

    /// <summary>Write, hit or partial hit.</summary>
    public PromptCacheRequestKind Kind { get; init; }

    /// <summary>For a partial hit, the index of the first segment that did not match; otherwise null.</summary>
    public int? BreakIndex { get; init; }

    /// <summary>For a partial hit, the id of the first segment that did not match; otherwise null.</summary>
    public string? BreakSegmentId { get; init; }

    /// <summary>Tokens read from the cache.</summary>
    public int CachedTokens { get; init; }

    /// <summary>Tokens written to the cache.</summary>
    public int WrittenTokens { get; init; }

    /// <summary>Tokens processed: everything not read from the cache, the new message included.</summary>
    public int ProcessedTokens { get; init; }

    /// <summary>Input cost in dollars with the cache.</summary>
    public double Cost { get; init; }

    /// <summary>Input cost in dollars of the same prompt without any cache.</summary>
    public double UncachedCost { get; init; }

    /// <summary>Estimated seconds to the first output token.</summary>
    public double FirstToken { get; init; }

    /// <summary>Estimated seconds to the first output token without any cache.</summary>
    public double UncachedFirstToken { get; init; }

    /// <summary>True when the change toggle was armed for this request.</summary>
    public bool IsChanged { get; init; }

    /// <summary>True when the cache was empty or had expired, so the request had to write the prefix.</summary>
    public bool IsCold { get; init; }

    /// <summary>The request's message.</summary>
    public string? Message { get; init; }
}

/// <summary>The formatted values of one finished request, for <see cref="PromptCacheLabels.RowDone"/>.</summary>
public readonly record struct PromptCacheRowText(
    int Number,
    string Time,
    string? Message,
    string Outcome,
    string CachedTokens,
    string ProcessedTokens,
    string Cost,
    string FirstToken);

/// <summary>Names and accessible labels for the playback buttons in a <see cref="PromptCache"/>.</summary>
public sealed class PromptCachePlaybackLabels
{
    /// <summary>Creates labels whose defaults are resolved from the active localization catalogs.</summary>
    public static PromptCachePlaybackLabels FromLocalization(LocalizationManager localization)
    {
        ArgumentNullException.ThrowIfNull(localization);
        return ArcLocalization.GetLabels(localization, static l => CreateLocalized(l));
    }

    internal static PromptCachePlaybackLabels ResolveCached(LocalizationManager localization)
    {
        ArgumentNullException.ThrowIfNull(localization);
        return ArcLocalization.GetLabels(localization, static l => CreateLocalized(l));
    }

    private static PromptCachePlaybackLabels CreateLocalized(LocalizationManager localization)
    {
        ArgumentNullException.ThrowIfNull(localization);
        _ = localization.Culture;
        _ = localization.Version.Value;
        var d = new PromptCachePlaybackLabels();
        return new PromptCachePlaybackLabels
        {
            Play = ArcLocalization.Text(localization, "arc.PromptCache.Play", d.Play),
            Pause = ArcLocalization.Text(localization, "arc.PromptCache.Pause", d.Pause),
            Replay = ArcLocalization.Text(localization, "arc.PromptCache.Replay", d.Replay),
            Step = ArcLocalization.Text(localization, "arc.PromptCache.Step", d.Step),
            Restart = ArcLocalization.Text(localization, "arc.PromptCache.Restart", d.Restart),
        };
    }

    public string Play { get; init; } = "Play";
    public string Pause { get; init; } = "Pause";
    public string Replay { get; init; } = "Play again";
    public string Step { get; init; } = "Send the next request";
    public string Restart { get; init; } = "Restart";
}

/// <summary>
/// Every word a <see cref="PromptCache"/> shows or speaks, in English by default, matching official
/// <c>TKCode.Arc.PromptCacheLabels</c> 1:1.
/// </summary>
public sealed class PromptCacheLabels
{
    /// <summary>Creates labels whose defaults are resolved from the active localization catalogs.</summary>
    public static PromptCacheLabels FromLocalization(LocalizationManager localization)
    {
        ArgumentNullException.ThrowIfNull(localization);
        return ArcLocalization.GetLabels(localization, static l => CreateLocalized(l));
    }

    internal static PromptCacheLabels ResolveCached(LocalizationManager localization)
    {
        ArgumentNullException.ThrowIfNull(localization);
        return ArcLocalization.GetLabels(localization, static l => CreateLocalized(l));
    }

    private static PromptCacheLabels CreateLocalized(LocalizationManager localization)
    {
        ArgumentNullException.ThrowIfNull(localization);
        _ = localization.Culture;
        _ = localization.Version.Value;
        var d = new PromptCacheLabels();
        return new PromptCacheLabels
        {
            CardName = title => ArcLocalization.Text(
                localization, "arc.PromptCache.CardName", "{0}, a simulation with sample prices", title),
            TtlNote = ttl => ArcLocalization.Text(
                localization, "arc.PromptCache.TtlNote", "{0} cache", PromptCacheMath.DescribeTtl(ttl)),
            LegendName = ArcLocalization.Text(localization, "arc.PromptCache.LegendName", d.LegendName),
            MessageLabel = ArcLocalization.Text(localization, "arc.PromptCache.MessageLabel", d.MessageLabel),
            ProcessedKey = ArcLocalization.Text(localization, "arc.PromptCache.ProcessedKey", d.ProcessedKey),
            CachedKey = ArcLocalization.Text(localization, "arc.PromptCache.CachedKey", d.CachedKey),
            ProcessedColumn = ArcLocalization.Text(localization, "arc.PromptCache.ProcessedColumn", d.ProcessedColumn),
            CostColumn = ArcLocalization.Text(localization, "arc.PromptCache.CostColumn", d.CostColumn),
            FirstTokenColumn = ArcLocalization.Text(localization, "arc.PromptCache.FirstTokenColumn", d.FirstTokenColumn),
            RequestsName = ArcLocalization.Text(localization, "arc.PromptCache.RequestsName", d.RequestsName),
            RequestTitle = n => ArcLocalization.Text(localization, "arc.PromptCache.RequestTitle", "Request {0}", n),
            Processing = ArcLocalization.Text(localization, "arc.PromptCache.Processing", d.Processing),
            ReadingCache = ArcLocalization.Text(localization, "arc.PromptCache.ReadingCache", d.ReadingCache),
            CacheWrite = ArcLocalization.Text(localization, "arc.PromptCache.CacheWrite", d.CacheWrite),
            CacheHit = ArcLocalization.Text(localization, "arc.PromptCache.CacheHit", d.CacheHit),
            PartialHit = ArcLocalization.Text(localization, "arc.PromptCache.PartialHit", d.PartialHit),
            CacheName = ArcLocalization.Text(localization, "arc.PromptCache.CacheName", d.CacheName),
            Empty = ArcLocalization.Text(localization, "arc.PromptCache.Empty", d.Empty),
            Writing = ArcLocalization.Text(localization, "arc.PromptCache.Writing", d.Writing),
            Reading = ArcLocalization.Text(localization, "arc.PromptCache.Reading", d.Reading),
            ExpiresIn = clock => ArcLocalization.Text(localization, "arc.PromptCache.ExpiresIn", "Expires in {0}", clock),
            Expired = ArcLocalization.Text(localization, "arc.PromptCache.Expired", d.Expired),
            TokensCached = tokens => ArcLocalization.Text(localization, "arc.PromptCache.TokensCached", "{0} tokens cached", tokens),
            InputPrice = ArcLocalization.Text(localization, "arc.PromptCache.InputPrice", d.InputPrice),
            WritePrice = ArcLocalization.Text(localization, "arc.PromptCache.WritePrice", d.WritePrice),
            ReadPrice = ArcLocalization.Text(localization, "arc.PromptCache.ReadPrice", d.ReadPrice),
            PriceUnit = ArcLocalization.Text(localization, "arc.PromptCache.PriceUnit", d.PriceUnit),
            LowerCost = ArcLocalization.Text(localization, "arc.PromptCache.LowerCost", d.LowerCost),
            HigherCost = ArcLocalization.Text(localization, "arc.PromptCache.HigherCost", d.HigherCost),
            CostDetail = (cached, uncached) => ArcLocalization.Text(
                localization, "arc.PromptCache.CostDetail", "{0} instead of {1}", cached, uncached),
            NoRequests = ArcLocalization.Text(localization, "arc.PromptCache.NoRequests", d.NoRequests),
            FasterFirstToken = ArcLocalization.Text(localization, "arc.PromptCache.FasterFirstToken", d.FasterFirstToken),
            SpeedDetail = (cached, uncached) => ArcLocalization.Text(
                localization, "arc.PromptCache.SpeedDetail", "{0} instead of {1} on hits", cached, uncached),
            NoHits = ArcLocalization.Text(localization, "arc.PromptCache.NoHits", d.NoHits),
            ChangeToggle = segment => ArcLocalization.Text(
                localization, "arc.PromptCache.ChangeToggle", "Edit the {0}", Lower(segment)),
            Opening = prefix => ArcLocalization.Text(
                localization, "arc.PromptCache.Opening",
                "Every request starts with the same {0}-token prefix. Only the message at the end is new.", prefix),
            WriteStarted = (n, tokens) => ArcLocalization.Text(
                localization, "arc.PromptCache.WriteStarted",
                "Nothing is cached yet, so request {0} processes all {1} tokens and stores the prefix.", n, tokens),
            WriteDone = (ttl, ratio) => ArcLocalization.Text(
                localization, "arc.PromptCache.WriteDone",
                "Cache write. The prefix is kept for {0}; storing it costs {1}x the input price.", ttl, ratio),
            HitStarted = n => ArcLocalization.Text(
                localization, "arc.PromptCache.HitStarted",
                "Request {0} begins with the cached prefix, so it reads it back instead of processing it again.", n),
            HitDone = (cached, ratio, fresh) => ArcLocalization.Text(
                localization, "arc.PromptCache.HitDone",
                "Cache hit. {0} tokens read at {1}x the input price; only {2} new tokens processed.", cached, ratio, fresh),
            PartialStarted = (segment, n) => ArcLocalization.Text(
                localization, "arc.PromptCache.PartialStarted",
                "The {0} changed before request {1}, so it matches the cache only up to that point.", Lower(segment), n),
            PartialDone = (cached, written, segment) => ArcLocalization.Text(
                localization, "arc.PromptCache.PartialDone",
                "Partial hit. {0} tokens came from the cache; {1} from the {2} on were processed and stored again.",
                cached, written, Lower(segment)),
            Idle = ttl => ArcLocalization.Text(
                localization, "arc.PromptCache.Idle",
                "No more requests. The cache expires {0} after its last use.", ttl),
            ExpiredCaption = ArcLocalization.Text(localization, "arc.PromptCache.ExpiredCaption", d.ExpiredCaption),
            ChangeArmed = segment => ArcLocalization.Text(
                localization, "arc.PromptCache.ChangeArmed",
                "Edit armed for the {0}: the next request matches the cache only up to that point.", Lower(segment)),
            ChangeArmedCold = segment => ArcLocalization.Text(
                localization, "arc.PromptCache.ChangeArmedCold",
                "Edit armed for the {0}, but nothing is cached: the next request processes everything anyway.", Lower(segment)),
            ChangeReleased = segment => ArcLocalization.Text(
                localization, "arc.PromptCache.ChangeReleased",
                "Edit cleared: the {0} stays as it was.", Lower(segment)),
            Paused = ArcLocalization.Text(localization, "arc.PromptCache.Paused", d.Paused),
            Restarted = ArcLocalization.Text(localization, "arc.PromptCache.Restarted", d.Restarted),
            Simulated = ArcLocalization.Text(localization, "arc.PromptCache.Simulated", d.Simulated),
            RowPending = n => ArcLocalization.Text(localization, "arc.PromptCache.RowPending", "Request {0}: not sent yet.", n),
            RowDone = row => string.IsNullOrWhiteSpace(row.Message)
                ? ArcLocalization.Text(
                    localization, "arc.PromptCache.RowDone",
                    "Request {0} at {1}: {2}. {3} tokens read from the cache, {4} processed. Input cost {5}, first token after {6}.",
                    row.Number, row.Time, row.Outcome, row.CachedTokens, row.ProcessedTokens, row.Cost, row.FirstToken)
                : ArcLocalization.Text(
                    localization, "arc.PromptCache.RowDoneWithMessage",
                    "Request {0} at {1}, “{2}”: {3}. {4} tokens read from the cache, {5} processed. Input cost {6}, first token after {7}.",
                    row.Number, row.Time, row.Message, row.Outcome, row.CachedTokens, row.ProcessedTokens, row.Cost, row.FirstToken),
            Outcome = (kind, segment) => kind switch
            {
                PromptCacheRequestKind.Hit => ArcLocalization.Text(localization, "arc.PromptCache.OutcomeHit", "cache hit"),
                PromptCacheRequestKind.Partial => ArcLocalization.Text(
                    localization, "arc.PromptCache.OutcomePartial", "partial hit, changed at the {0}",
                    Lower(segment ?? string.Empty)),
                _ => ArcLocalization.Text(localization, "arc.PromptCache.OutcomeWrite", "cache write"),
            },
        };
    }

    public Func<string, string> CardName { get; init; } = title => $"{title}, a simulation with sample prices";
    public Func<double, string> TtlNote { get; init; } = ttl => $"{PromptCacheMath.DescribeTtl(ttl)} cache";
    public string LegendName { get; init; } = "Prompt segments";
    public string MessageLabel { get; init; } = "New message";
    public string ProcessedKey { get; init; } = "Processed";
    public string CachedKey { get; init; } = "From cache";
    public string ProcessedColumn { get; init; } = "Processed";
    public string CostColumn { get; init; } = "Input cost";
    public string FirstTokenColumn { get; init; } = "First token";
    public string RequestsName { get; init; } = "Requests";
    public Func<int, string> RequestTitle { get; init; } = n => $"Request {n}";
    public string Processing { get; init; } = "Processing";
    public string ReadingCache { get; init; } = "Reading cache";
    public string CacheWrite { get; init; } = "Cache write";
    public string CacheHit { get; init; } = "Cache hit";
    public string PartialHit { get; init; } = "Partial hit";
    public string CacheName { get; init; } = "Cache";
    public string Empty { get; init; } = "Empty";
    public string Writing { get; init; } = "Writing";
    public string Reading { get; init; } = "Reading";
    public Func<string, string> ExpiresIn { get; init; } = clock => $"Expires in {clock}";
    public string Expired { get; init; } = "Expired";
    public Func<string, string> TokensCached { get; init; } = tokens => $"{tokens} tokens cached";
    public string InputPrice { get; init; } = "Input";
    public string WritePrice { get; init; } = "Cache write";
    public string ReadPrice { get; init; } = "Cache read";
    public string PriceUnit { get; init; } = "Per million tokens";
    public string LowerCost { get; init; } = "lower input cost";
    public string HigherCost { get; init; } = "higher input cost";
    public Func<string, string, string> CostDetail { get; init; } = (cached, uncached) => $"{cached} instead of {uncached}";
    public string NoRequests { get; init; } = "No requests yet";
    public string FasterFirstToken { get; init; } = "faster first token";
    public Func<string, string, string> SpeedDetail { get; init; } = (cached, uncached) => $"{cached} instead of {uncached} on hits";
    public string NoHits { get; init; } = "No cache hits yet";
    public Func<string, string> ChangeToggle { get; init; } = segment => $"Edit the {Lower(segment)}";
    public Func<string, string> Opening { get; init; } =
        prefix => $"Every request starts with the same {prefix}-token prefix. Only the message at the end is new.";
    public Func<int, string, string> WriteStarted { get; init; } =
        (n, tokens) => $"Nothing is cached yet, so request {n} processes all {tokens} tokens and stores the prefix.";
    public Func<string, string, string> WriteDone { get; init; } =
        (ttl, ratio) => $"Cache write. The prefix is kept for {ttl}; storing it costs {ratio}x the input price.";
    public Func<int, string> HitStarted { get; init; } =
        n => $"Request {n} begins with the cached prefix, so it reads it back instead of processing it again.";
    public Func<string, string, string, string> HitDone { get; init; } =
        (cached, ratio, fresh) => $"Cache hit. {cached} tokens read at {ratio}x the input price; only {fresh} new tokens processed.";
    public Func<string, int, string> PartialStarted { get; init; } =
        (segment, n) => $"The {Lower(segment)} changed before request {n}, so it matches the cache only up to that point.";
    public Func<string, string, string, string> PartialDone { get; init; } =
        (cached, written, segment) => $"Partial hit. {cached} tokens came from the cache; {written} from the {Lower(segment)} on were processed and stored again.";
    public Func<string, string> Idle { get; init; } =
        ttl => $"No more requests. The cache expires {ttl} after its last use.";
    public string ExpiredCaption { get; init; } = "The cache expired. The next request has to store the prefix again.";
    public Func<string, string> ChangeArmed { get; init; } =
        segment => $"Edit armed for the {Lower(segment)}: the next request matches the cache only up to that point.";
    public Func<string, string> ChangeArmedCold { get; init; } =
        segment => $"Edit armed for the {Lower(segment)}, but nothing is cached: the next request processes everything anyway.";
    public Func<string, string> ChangeReleased { get; init; } =
        segment => $"Edit cleared: the {Lower(segment)} stays as it was.";
    public string Paused { get; init; } = "Paused.";
    public string Restarted { get; init; } = "Restarted. The cache is empty.";
    public string Simulated { get; init; } = "Simulated.";
    public Func<int, string> RowPending { get; init; } = n => $"Request {n}: not sent yet.";
    public Func<PromptCacheRowText, string> RowDone { get; init; } = DefaultRowDone;
    public Func<PromptCacheRequestKind, string?, string> Outcome { get; init; } = (kind, segment) => kind switch
    {
        PromptCacheRequestKind.Hit => "cache hit",
        PromptCacheRequestKind.Partial => $"partial hit, changed at the {Lower(segment ?? string.Empty)}",
        _ => "cache write",
    };

    private static string DefaultRowDone(PromptCacheRowText row)
    {
        string message = string.IsNullOrWhiteSpace(row.Message) ? string.Empty : $", “{row.Message}”";
        return $"Request {row.Number} at {row.Time}{message}: {row.Outcome}. {row.CachedTokens} tokens read from the cache, " +
               $"{row.ProcessedTokens} processed. Input cost {row.Cost}, first token after {row.FirstToken}.";
    }

    internal static string Lower(string text)
        => text.Length == 0 || (text.Length > 1 && char.IsUpper(text[1])) ? text : char.ToLowerInvariant(text[0]) + text[1..];
}

/// <summary>
/// The built-in story of a <see cref="PromptCache"/>: a support assistant for a freight company with four prefix
/// segments (45.5K tokens) and four questions, an invented model and sample prices.
/// </summary>
public static class PromptCacheDefaults
{
    /// <summary>The default model name shown in the header.</summary>
    public const string ModelName = "Nimbus 4 Pro";

    /// <summary>The default time to live in seconds (five minutes).</summary>
    public const double Ttl = 300;

    /// <summary>The id of the segment the change toggle edits by default.</summary>
    public const string ChangeSegmentId = "rules";

    /// <summary>The most requests one round shows.</summary>
    public const int MaxRequests = 4;

    /// <summary>New copies of the default prefix: tool schemas, instructions, a knowledge base and chat history.</summary>
    public static IReadOnlyList<PromptCacheSegment> CreateSegments() =>
    [
        new("tools", "Tool schemas", 4_100),
        new("rules", "Instructions", 2_200),
        new("kb", "Knowledge base", 33_800),
        new("history", "Chat history", 5_400),
    ];

    /// <summary>New copies of the default requests: four questions of 160 to 420 tokens, 33 to 54 simulated seconds apart.</summary>
    public static IReadOnlyList<PromptCacheRequest> CreateRequests() =>
    [
        new("List the parcels held at customs today", 190, 0),
        new("Draft a delay notice for the Pinewood order", 260, 38),
        new("Compare the two freight quotes in the sheet", 420, 33),
        new("Which depots are short on pallet wrap?", 160, 54),
    ];

    /// <summary>New default prices: $3.00 input, $3.75 cache write and $0.30 cache read per million tokens.</summary>
    public static PromptCachePricing CreatePricing() => new();

    /// <summary>Default model descriptor.</summary>
    public static PromptCacheModel CreateModel() => new(ModelName, ArcIcons.Sparkles);
}

/// <summary>
/// Lucide glyphs required by <see cref="PromptCache"/> that are not part of core <see cref="ArcIcons"/>,
/// parsed once from the exact path data in official <c>TKCode.Arc.ExplainerIcons</c>.
/// </summary>
internal static class PromptCacheIcons
{
    public static readonly SvgDocument StepForward = BuildStrokeIcon(
        "M10.029 4.285A2 2 0 0 0 7 6v12a2 2 0 0 0 3.029 1.715l9.997-5.998a2 2 0 0 0 .003-3.432z M3 4v16");

    public static readonly SvgDocument CircleDashed = BuildStrokeIcon(
        "M10.1 2.182a10 10 0 0 1 3.8 0 M13.9 21.818a10 10 0 0 1-3.8 0 M17.609 3.721a10 10 0 0 1 2.69 2.7 " +
        "M2.182 13.9a10 10 0 0 1 0-3.8 M20.279 17.609a10 10 0 0 1-2.7 2.69 M21.818 10.1a10 10 0 0 1 0 3.8 " +
        "M3.721 6.391a10 10 0 0 1 2.7-2.69 M6.391 20.279a10 10 0 0 1-2.69-2.7");

    public static readonly SvgDocument TimerOff = BuildStrokeIcon(
        "M10 2h4 M4.6 11a8 8 0 0 0 1.7 8.7 8 8 0 0 0 8.7 1.7 M7.4 7.4a8 8 0 0 1 10.3 1 8 8 0 0 1 .9 10.2 M2 2l20 20 M12 12v-2");

    private static SvgDocument BuildStrokeIcon(string pathData)
    {
        string svg = "<svg xmlns=\"http://www.w3.org/2000/svg\" viewBox=\"0 0 24 24\" fill=\"none\" " +
                     "stroke=\"currentColor\" stroke-width=\"1.75\" stroke-linecap=\"round\" stroke-linejoin=\"round\">" +
                     $"<path d=\"{pathData}\"/></svg>";
        return SvgDocument.Parse(svg);
    }
}
