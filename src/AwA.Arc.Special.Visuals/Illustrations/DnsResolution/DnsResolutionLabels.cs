using System;
using System.ComponentModel;
using AwAUI.Localization;

namespace AwA.Arc.Special;

/// <summary>The chapters of a <see cref="DnsResolution"/> story.</summary>
public enum DnsResolutionStep
{
    /// <summary>Nothing has happened yet.</summary>
    Ready = 0,

    /// <summary>The browser asks its resolver, which finds nothing in its cache.</summary>
    Query = 1,

    /// <summary>A root server refers the resolver to the top-level domain's servers.</summary>
    Root = 2,

    /// <summary>The top-level domain's server refers the resolver to the domain's own name servers.</summary>
    Tld = 3,

    /// <summary>The domain's authoritative server answers with the address.</summary>
    Authoritative = 4,

    /// <summary>The resolver caches the answer and hands it to the browser.</summary>
    Answer = 5,

    /// <summary>A second lookup is answered from the resolver's cache.</summary>
    Cached = 6,

    /// <summary>The story has ended.</summary>
    Done = 7,

    // Legacy AwA.Arc.Special enum members retained at non-overlapping values for source backwards-compatibility.
    [EditorBrowsable(EditorBrowsableState.Never)] ClientQuery = 100,
    [EditorBrowsable(EditorBrowsableState.Never)] CacheMiss = 101,
    [EditorBrowsable(EditorBrowsableState.Never)] RootQuery = 102,
    [EditorBrowsable(EditorBrowsableState.Never)] RootReferral = 103,
    [EditorBrowsable(EditorBrowsableState.Never)] TldQuery = 104,
    [EditorBrowsable(EditorBrowsableState.Never)] TldReferral = 105,
    [EditorBrowsable(EditorBrowsableState.Never)] AuthQuery = 106,
    [EditorBrowsable(EditorBrowsableState.Never)] AuthAnswer = 107,
    [EditorBrowsable(EditorBrowsableState.Never)] CacheStore = 108,
    [EditorBrowsable(EditorBrowsableState.Never)] ClientAnswer = 109,
    [EditorBrowsable(EditorBrowsableState.Never)] RepeatCached = 110,
}

/// <summary>The parts of the <see cref="DnsResolution"/> diagram.</summary>
public enum DnsResolutionNode
{
    /// <summary>The browser that wants the address.</summary>
    Client = 0,

    /// <summary>The recursive resolver that does the asking (with its cache).</summary>
    Resolver = 1,

    /// <summary>A root name server.</summary>
    Root = 2,

    /// <summary>A name server of the top-level domain.</summary>
    Tld = 3,

    /// <summary>A name server that is authoritative for the domain.</summary>
    Authoritative = 4,

    // Legacy AwA.Arc.Special enum members retained at non-overlapping values for source backwards-compatibility.
    [EditorBrowsable(EditorBrowsableState.Never)] Browser = 100,
    [EditorBrowsable(EditorBrowsableState.Never)] RootServer = 102,
    [EditorBrowsable(EditorBrowsableState.Never)] TldServer = 103,
}

/// <summary>Arguments of <see cref="DnsResolution.StepChanged"/>.</summary>
public sealed class DnsResolutionStepChangedEventArgs : EventArgs
{
    public DnsResolutionStepChangedEventArgs(DnsResolutionStep step)
    {
        Step = step;
    }

    /// <summary>The chapter the story entered.</summary>
    public DnsResolutionStep Step { get; }
}

/// <summary>The names the playback buttons of <see cref="DnsResolution"/> carry (and their tooltips / accessible names).</summary>
public sealed class DnsResolutionPlaybackLabels
{
    /// <summary>Creates labels whose defaults are resolved from the active localization catalogs.</summary>
    public static DnsResolutionPlaybackLabels FromLocalization(LocalizationManager localization)
    {
        ArgumentNullException.ThrowIfNull(localization);
        return CreateLocalized(localization);
    }

    internal static DnsResolutionPlaybackLabels ResolveCached(LocalizationManager localization)
    {
        ArgumentNullException.ThrowIfNull(localization);
        return ArcLocalization.GetLabels(localization, static l => CreateLocalized(l));
    }

    private static DnsResolutionPlaybackLabels CreateLocalized(LocalizationManager localization)
    {
        ArgumentNullException.ThrowIfNull(localization);
        _ = localization.Culture;
        _ = localization.Version.Value;
        var d = new DnsResolutionPlaybackLabels();
        return new DnsResolutionPlaybackLabels
        {
            Play = ArcLocalization.Text(localization, "arc.DnsResolution.Play", d.Play),
            Pause = ArcLocalization.Text(localization, "arc.DnsResolution.Pause", d.Pause),
            Replay = ArcLocalization.Text(localization, "arc.DnsResolution.Replay", d.Replay),
            Step = ArcLocalization.Text(localization, "arc.DnsResolution.Step", d.Step),
            Restart = ArcLocalization.Text(localization, "arc.DnsResolution.Restart", d.Restart),
        };
    }

    /// <summary>The play button while the story is paused or ready.</summary>
    public string Play { get; set; } = "Play";

    /// <summary>The play button while the story plays.</summary>
    public string Pause { get; set; } = "Pause";

    /// <summary>The play button once the story has finished.</summary>
    public string Replay { get; set; } = "Play again";

    /// <summary>The step button: plays to the next beat and stops there.</summary>
    public string Step { get; set; } = "Next step";

    /// <summary>The restart button.</summary>
    public string Restart { get; set; } = "Restart";
}

/// <summary>
/// Every word a <see cref="DnsResolution"/> shows or announces, in English by default (the playback buttons are named by
/// <see cref="DnsResolution.PlaybackLabels"/>). Replace the instance to translate or reword; texts with names or numbers
/// are functions so the word order can change.
/// </summary>
public sealed class DnsResolutionLabels
{
    /// <summary>Creates labels whose defaults are resolved from the active localization catalogs.</summary>
    public static DnsResolutionLabels FromLocalization(LocalizationManager localization)
    {
        ArgumentNullException.ThrowIfNull(localization);
        return CreateLocalized(localization);
    }

    internal static DnsResolutionLabels ResolveCached(LocalizationManager localization)
    {
        ArgumentNullException.ThrowIfNull(localization);
        return ArcLocalization.GetLabels(localization, static l => CreateLocalized(l));
    }

    private static DnsResolutionLabels CreateLocalized(LocalizationManager localization)
    {
        ArgumentNullException.ThrowIfNull(localization);
        _ = localization.Culture;
        _ = localization.Version.Value;
        var d = new DnsResolutionLabels();
        return new DnsResolutionLabels
        {
            Ready = ArcLocalization.Text(localization, "arc.DnsResolution.Ready", d.Ready),
            Resolving = ArcLocalization.Text(localization, "arc.DnsResolution.Resolving", d.Resolving),
            Paused = ArcLocalization.Text(localization, "arc.DnsResolution.Paused", d.Paused),
            Resolved = ArcLocalization.Text(localization, "arc.DnsResolution.Resolved", d.Resolved),
            Speed = ArcLocalization.Text(localization, "arc.DnsResolution.Speed", d.Speed),
            Client = ArcLocalization.Text(localization, "arc.DnsResolution.Client", d.Client),
            Resolver = ArcLocalization.Text(localization, "arc.DnsResolution.Resolver", d.Resolver),
            ResolverNote = ArcLocalization.Text(localization, "arc.DnsResolution.ResolverNote", d.ResolverNote),
            Root = ArcLocalization.Text(localization, "arc.DnsResolution.Root", d.Root),
            Tld = ArcLocalization.Text(localization, "arc.DnsResolution.Tld", d.Tld),
            Authoritative = ArcLocalization.Text(localization, "arc.DnsResolution.Authoritative", d.Authoritative),
            Cache = ArcLocalization.Text(localization, "arc.DnsResolution.Cache", d.Cache),
            CacheEmpty = ArcLocalization.Text(localization, "arc.DnsResolution.CacheEmpty", d.CacheEmpty),
            RoundTrips = ArcLocalization.Text(localization, "arc.DnsResolution.RoundTrips", d.RoundTrips),
            LookupTime = ArcLocalization.Text(localization, "arc.DnsResolution.LookupTime", d.LookupTime),
            Ask = domain => ArcLocalization.Text(localization, "arc.DnsResolution.Ask", "Where is {0}?", domain),
            NotCached = ArcLocalization.Text(localization, "arc.DnsResolution.NotCached", d.NotCached),
            FoundInCache = ArcLocalization.Text(localization, "arc.DnsResolution.FoundInCache", d.FoundInCache),
            ReferToTld = tld => ArcLocalization.Text(localization, "arc.DnsResolution.ReferToTld", "Ask the {0} servers", tld),
            ReferToZone = server => ArcLocalization.Text(localization, "arc.DnsResolution.ReferToZone", "Ask {0}", server),
            Answer = (address, ttl) => ArcLocalization.Text(localization, "arc.DnsResolution.Answer",
                "{0}, keep it {1} s", address, ttl),
            ReadyCaption = domain => ArcLocalization.Text(localization, "arc.DnsResolution.ReadyCaption",
                "How a browser finds the address of {0}, one name server at a time.", domain),
            QueryCaption = domain => ArcLocalization.Text(localization, "arc.DnsResolution.QueryCaption",
                "The browser asks its recursive resolver for {0}. Its cache is empty, so the resolver starts at the top.", domain),
            RootCaption = tld => ArcLocalization.Text(localization, "arc.DnsResolution.RootCaption",
                "A root server does not know the address, but it knows who runs {0} and sends the resolver there.", tld),
            TldCaption = (tld, zone) => ArcLocalization.Text(localization, "arc.DnsResolution.TldCaption",
                "The {0} server does not know it either. It names the servers that hold the records for {1}.", tld, zone),
            AuthoritativeCaption = (domain, address) => ArcLocalization.Text(localization, "arc.DnsResolution.AuthoritativeCaption",
                "The authoritative server owns the record: {0} is at {1}.", domain, address),
            AnswerCaption = (address, ttl) => ArcLocalization.Text(localization, "arc.DnsResolution.AnswerCaption",
                "The resolver keeps the answer for {1} seconds and hands {0} to the browser.", address, ttl),
            CachedCaption = ArcLocalization.Text(localization, "arc.DnsResolution.CachedCaption", d.CachedCaption),
            DoneCaption = (first, cached) => cached > 0
                ? ArcLocalization.Text(localization, "arc.DnsResolution.DoneCaptionCached",
                    "The first lookup took {0} ms over four round trips. From the cache it took {1} ms.", first, cached)
                : ArcLocalization.Text(localization, "arc.DnsResolution.DoneCaption",
                    "The first lookup took {0} ms over four round trips. Until the answer expires, the cache answers at once.", first, cached),
        };
    }

    /// <summary>The status before the story starts.</summary>
    public string Ready { get; set; } = "Ready";

    /// <summary>The status while the story plays or steps.</summary>
    public string Resolving { get; set; } = "Resolving";

    /// <summary>The status while paused.</summary>
    public string Paused { get; set; } = "Paused";

    /// <summary>The status once the story has ended.</summary>
    public string Resolved { get; set; } = "Resolved";

    /// <summary>The words before the speed control, also its accessible name.</summary>
    public string Speed { get; set; } = "Speed";

    /// <summary>The browser's name in the diagram.</summary>
    public string Client { get; set; } = "Browser";

    /// <summary>The recursive resolver's name.</summary>
    public string Resolver { get; set; } = "Resolver";

    /// <summary>The note under the resolver's name.</summary>
    public string ResolverNote { get; set; } = "recursive";

    /// <summary>The root server's name.</summary>
    public string Root { get; set; } = "Root server";

    /// <summary>The top-level domain server's name.</summary>
    public string Tld { get; set; } = "TLD server";

    /// <summary>The authoritative server's name.</summary>
    public string Authoritative { get; set; } = "Authoritative";

    /// <summary>The cache box's heading.</summary>
    public string Cache { get; set; } = "Cache";

    /// <summary>The cache box while it holds nothing for the domain.</summary>
    public string CacheEmpty { get; set; } = "Empty";

    /// <summary>The readout of round trips the resolver made.</summary>
    public string RoundTrips { get; set; } = "Round trips";

    /// <summary>The readout of the time the lookup took.</summary>
    public string LookupTime { get; set; } = "Lookup time";

    /// <summary>The question every query asks; the argument is the domain.</summary>
    public Func<string, string> Ask { get; set; } = domain => $"Where is {domain}?";

    /// <summary>The resolver's note when its cache has nothing.</summary>
    public string NotCached { get; set; } = "Not in my cache";

    /// <summary>The resolver's note when its cache has the answer.</summary>
    public string FoundInCache { get; set; } = "Found in my cache";

    /// <summary>The root server's referral; the argument is the top-level domain with its dot (".dev").</summary>
    public Func<string, string> ReferToTld { get; set; } = tld => $"Ask the {tld} servers";

    /// <summary>The top-level domain server's referral; the argument is the domain's name server.</summary>
    public Func<string, string> ReferToZone { get; set; } = server => $"Ask {server}";

    /// <summary>The authoritative answer; the arguments are the address and the time to live in seconds.</summary>
    public Func<string, int, string> Answer { get; set; } = (address, ttl) => $"{address}, keep it {ttl} s";

    /// <summary>The caption before the story starts; the argument is the domain.</summary>
    public Func<string, string> ReadyCaption { get; set; } =
        domain => $"How a browser finds the address of {domain}, one name server at a time.";

    /// <summary>The caption of the first chapter; the argument is the domain.</summary>
    public Func<string, string> QueryCaption { get; set; } =
        domain => $"The browser asks its recursive resolver for {domain}. Its cache is empty, so the resolver starts at the top.";

    /// <summary>The caption of the root chapter; the argument is the top-level domain with its dot.</summary>
    public Func<string, string> RootCaption { get; set; } =
        tld => $"A root server does not know the address, but it knows who runs {tld} and sends the resolver there.";

    /// <summary>The caption of the top-level domain chapter; the arguments are the top-level domain and the domain's zone.</summary>
    public Func<string, string, string> TldCaption { get; set; } =
        (tld, zone) => $"The {tld} server does not know it either. It names the servers that hold the records for {zone}.";

    /// <summary>The caption of the authoritative chapter; the arguments are the domain and the address.</summary>
    public Func<string, string, string> AuthoritativeCaption { get; set; } =
        (domain, address) => $"The authoritative server owns the record: {domain} is at {address}.";

    /// <summary>The caption of the answer chapter; the arguments are the address and the time to live in seconds.</summary>
    public Func<string, int, string> AnswerCaption { get; set; } =
        (address, ttl) => $"The resolver keeps the answer for {ttl} seconds and hands {address} to the browser.";

    /// <summary>The caption of the cached chapter.</summary>
    public string CachedCaption { get; set; } = "Asked again, the resolver answers from its cache, with no trip to the name servers.";

    /// <summary>The caption at the end; the arguments are the first lookup's and the cached lookup's time in milliseconds.</summary>
    public Func<int, int, string> DoneCaption { get; set; } =
        (first, cached) => cached > 0
            ? $"The first lookup took {first} ms over four round trips. From the cache it took {cached} ms."
            : $"The first lookup took {first} ms over four round trips. Until the answer expires, the cache answers at once.";
}
