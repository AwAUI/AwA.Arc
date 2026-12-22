using System;
using System.Collections.Generic;
using System.Globalization;
using AwAUI.Localization;
using AwAUI.Svg;

namespace AwA.Arc.Special;

/// <summary>
/// Specialist sub-network inside <see cref="MixtureOfExperts"/>: a short name, a sentence on what it tends
/// to handle, and an optional 24×24 stroked Lucide <see cref="SvgDocument"/> icon (null renders its initial).
/// </summary>
public sealed record MixtureOfExpertsExpert(string Name, string Description, SvgDocument? Icon = null)
{
    /// <summary>Alias for <see cref="Description"/> matching official <c>TKCode.Arc</c> naming.</summary>
    public string? Handles => Description;
}

/// <summary>
/// One token routed by <see cref="MixtureOfExperts"/>: its text (spaces kept) and optional raw gate scores
/// per expert. When <see cref="Scores"/> is null or empty, stable example scores are synthesized from <see cref="Text"/>.
/// </summary>
public sealed record MixtureOfExpertsToken(string Text, IReadOnlyList<double>? Scores = null);

/// <summary>Single routed edge between a token and an expert (backwards-compatible event payload).</summary>
public sealed record MixtureOfExpertsRoute(int TokenIndex, int ExpertIndex, double Weight, int Rank, bool Dropped);

/// <summary>
/// Parameter counts behind the active-parameters readout, in billions: <see cref="Shared"/> runs for every
/// token, plus <see cref="PerExpert"/> for each expert a token uses. Parses from <c>"480, 6, 12"</c>.
/// </summary>
public readonly record struct MixtureOfExpertsParameters(double Total, double Shared, double PerExpert)
{
    /// <summary>Default model: 480B total, 6B shared, 12B per expert (18B active at Top 1, 30B at Top 2).</summary>
    public static MixtureOfExpertsParameters Default => new(480, 6, 12);

    /// <summary>Active parameters (in billions) for one token when using <paramref name="k"/> experts.</summary>
    public double Active(int k) => Shared + Math.Max(0, k) * PerExpert;

    /// <summary>Parses <c>"total, shared, perExpert"</c> (commas or spaces, invariant culture).</summary>
    public static MixtureOfExpertsParameters Parse(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        string[] parts = text.Split([',', ' '], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        if (parts.Length != 3)
        {
            throw new FormatException("Expected three numbers: total, shared, per expert.");
        }
        return new MixtureOfExpertsParameters(
            double.Parse(parts[0], NumberStyles.Float, CultureInfo.InvariantCulture),
            double.Parse(parts[1], NumberStyles.Float, CultureInfo.InvariantCulture),
            double.Parse(parts[2], NumberStyles.Float, CultureInfo.InvariantCulture));
    }

    internal static bool HasFraction(double value) => Math.Abs(value - Math.Round(value)) > 1e-9;

    /// <summary>Billions as displayed: whole numbers plain, fractions with one decimal (<c>"7.5"</c>).</summary>
    public static string FormatBillions(double value)
        => HasFraction(value)
            ? value.ToString("0.#", CultureInfo.InvariantCulture)
            : value.ToString("0", CultureInfo.InvariantCulture);
}

/// <summary>
/// How one token was routed in a <see cref="MixtureOfExperts"/> plan: normalized gate scores, chosen Top-K
/// experts (best first), renormalized weights, dropped experts at capacity, cumulative loads, total routes,
/// and resulting load balance.
/// </summary>
public sealed class MixtureOfExpertsTokenRoute
{
    private readonly int[] _experts;
    private readonly int[] _dropped;

    internal MixtureOfExpertsTokenRoute(
        int index,
        string token,
        double[] scores,
        int[] experts,
        double[] weights,
        int[] dropped,
        int[] loads,
        int routes,
        double? loadBalance)
    {
        Index = index;
        Token = token;
        Scores = scores;
        _experts = experts;
        Weights = weights;
        _dropped = dropped;
        Loads = loads;
        Routes = routes;
        LoadBalance = loadBalance;
    }

    /// <summary>The token's position in the sequence.</summary>
    public int Index { get; }

    /// <summary>The token's text (including leading/trailing whitespace).</summary>
    public string Token { get; }

    /// <summary>The gate's normalized score for every expert (sums to 1).</summary>
    public IReadOnlyList<double> Scores { get; }

    /// <summary>The experts chosen by the gate (Top-K), best first.</summary>
    public IReadOnlyList<int> Experts => _experts;

    /// <summary>Renormalized weights within the chosen experts, in the order of <see cref="Experts"/>.</summary>
    public IReadOnlyList<double> Weights { get; }

    /// <summary>Chosen experts that were already at capacity and skipped this token.</summary>
    public IReadOnlyList<int> Dropped => _dropped;

    /// <summary>True when every chosen expert was full so the token passed through unchanged.</summary>
    public bool IsPassThrough => _dropped.Length == _experts.Length && _experts.Length > 0;

    /// <summary>Cumulative token count per expert once this token has been routed.</summary>
    public IReadOnlyList<int> Loads { get; }

    /// <summary>Total accepted expert assignments up to and including this token.</summary>
    public int Routes { get; }

    /// <summary>
    /// Load balance once this token is routed: <c>(E - max / mean) / (E - 1)</c> clamped to [0, 1];
    /// null while nothing has been routed.
    /// </summary>
    public double? LoadBalance { get; }

    /// <summary>True when <paramref name="expert"/> was chosen but skipped the token due to capacity.</summary>
    public bool IsDropped(int expert) => Array.IndexOf(_dropped, expert) >= 0;

    /// <summary>The rank of <paramref name="expert"/> in the choice (0 = first choice), or -1 if not chosen.</summary>
    public int RankOf(int expert) => Array.IndexOf(_experts, expert);

    /// <summary>Converts this route into backwards-compatible edge records for <see cref="MixtureOfExperts.OnTokenRouted"/>.</summary>
    internal MixtureOfExpertsRoute[] ToLegacyEdges()
    {
        var edges = new MixtureOfExpertsRoute[_experts.Length];
        for (int r = 0; r < _experts.Length; r++)
        {
            int e = _experts[r];
            edges[r] = new MixtureOfExpertsRoute(Index, e, Weights[r], r, IsDropped(e));
        }
        return edges;
    }
}

/// <summary>
/// Every visible and spoken string used by <see cref="MixtureOfExperts"/>, ported 1:1 from <c>TKCode.Arc</c>.
/// Footer notes may include <c>{token}</c>, which renders as an inline surface-muted chip.
/// </summary>
public sealed class MixtureOfExpertsLabels
{
    public static MixtureOfExpertsLabels Default { get; } = new();

    /// <summary>Creates labels whose defaults are resolved from the active localization catalogs.</summary>
    public static MixtureOfExpertsLabels FromLocalization(LocalizationManager localization)
    {
        ArgumentNullException.ThrowIfNull(localization);
        return ArcLocalization.GetLabels(localization, static l => CreateLocalized(l));
    }

    internal static MixtureOfExpertsLabels ResolveCached(LocalizationManager localization)
    {
        ArgumentNullException.ThrowIfNull(localization);
        return ArcLocalization.GetLabels(localization, static l => CreateLocalized(l));
    }

    private static MixtureOfExpertsLabels CreateLocalized(LocalizationManager localization)
    {
        ArgumentNullException.ThrowIfNull(localization);
        _ = localization.Culture;
        _ = localization.Version.Value;
        var d = new MixtureOfExpertsLabels();
        return new MixtureOfExpertsLabels
        {
            TopOne = ArcLocalization.Text(localization, "arc.MixtureOfExperts.TopOne", d.TopOne),
            TopTwo = ArcLocalization.Text(localization, "arc.MixtureOfExperts.TopTwo", d.TopTwo),
            TopKGroup = ArcLocalization.Text(localization, "arc.MixtureOfExperts.TopKGroup", d.TopKGroup),
            ActiveParameters = ArcLocalization.Text(localization, "arc.MixtureOfExperts.ActiveParameters", d.ActiveParameters),
            OfTotal = total => ArcLocalization.Text(localization, "arc.MixtureOfExperts.OfTotal", "of {0}B", total),
            ParametersSpoken = (active, total) => ArcLocalization.Text(localization,
                "arc.MixtureOfExperts.ParametersSpoken",
                "{0}B of {1}B parameters active per token", active, total),
            Input = ArcLocalization.Text(localization, "arc.MixtureOfExperts.Input", d.Input),
            Router = ArcLocalization.Text(localization, "arc.MixtureOfExperts.Router", d.Router),
            Experts = ArcLocalization.Text(localization, "arc.MixtureOfExperts.Experts", d.Experts),
            Output = ArcLocalization.Text(localization, "arc.MixtureOfExperts.Output", d.Output),
            Scoring = experts => ArcLocalization.Text(localization, "arc.MixtureOfExperts.Scoring",
                "Rating all {0} experts", experts),
            ScoringNote = (k, _) => k == 1
                ? ArcLocalization.Text(localization, "arc.MixtureOfExperts.ScoringNoteOne",
                    "The router rates every expert and hands the token to the single best fit.")
                : ArcLocalization.Text(localization, "arc.MixtureOfExperts.ScoringNote",
                    "The router rates every expert and hands the token to the best {0}.", k),
            Full = ArcLocalization.Text(localization, "arc.MixtureOfExperts.Full", d.Full),
            NotePair = (first, second, a, b) => ArcLocalization.Text(localization,
                "arc.MixtureOfExperts.NotePair",
                "{0} and {1} both work on {token}, and the result mixes them {2} to {3}.",
                first, second, a, b),
            NoteSingle = (expert, idle) => ArcLocalization.Text(localization,
                "arc.MixtureOfExperts.NoteSingle",
                "Only {0} works on {token}; the other {1} experts sit this one out.", expert, idle),
            NoteDropped = (full, kept) => ArcLocalization.Text(localization,
                "arc.MixtureOfExperts.NoteDropped",
                "{0} has no room left, so {1} handles {token} alone.", full, kept),
            NotePassThrough = experts => ArcLocalization.Text(localization,
                "arc.MixtureOfExperts.NotePassThrough",
                "No room with {0}, so {token} passes through this layer unchanged.", experts),
            And = (a, b) => ArcLocalization.Text(localization, "arc.MixtureOfExperts.And", "{0} and {1}", a, b),
            Summary = count => count == 1
                ? ArcLocalization.Text(localization, "arc.MixtureOfExperts.SummaryOne", "1 token routed")
                : ArcLocalization.Text(localization, "arc.MixtureOfExperts.Summary", "{0} tokens routed", count),
            SummaryNote = (k, experts, active, total) => ArcLocalization.Text(localization,
                "arc.MixtureOfExperts.SummaryNote",
                "Each token woke {0} of {1} experts, so {2}B of the {3}B parameters did the work.",
                k, experts, active, total),
            NoTokens = ArcLocalization.Text(localization, "arc.MixtureOfExperts.NoTokens", d.NoTokens),
            ExpertLoad = (count, capacity) => capacity is { } c
                ? ArcLocalization.Text(localization, "arc.MixtureOfExperts.ExpertLoadWithCapacity",
                    "{0} of {1} slots used", count, c)
                : count == 1
                    ? ArcLocalization.Text(localization, "arc.MixtureOfExperts.ExpertLoadOne", "1 token")
                    : ArcLocalization.Text(localization, "arc.MixtureOfExperts.ExpertLoad", "{0} tokens", count),
            LoadBalance = ArcLocalization.Text(localization, "arc.MixtureOfExperts.LoadBalance", d.LoadBalance),
            NothingRouted = ArcLocalization.Text(localization, "arc.MixtureOfExperts.NothingRouted", d.NothingRouted),
            LoadBalanceSpoken = (percent, experts, routes) => ArcLocalization.Text(localization,
                "arc.MixtureOfExperts.LoadBalanceSpoken",
                "Load balance {0} percent across {1} experts, {2} routes", percent, experts, routes),
            Play = ArcLocalization.Text(localization, "arc.MixtureOfExperts.Play", d.Play),
            Pause = ArcLocalization.Text(localization, "arc.MixtureOfExperts.Pause", d.Pause),
            Replay = ArcLocalization.Text(localization, "arc.MixtureOfExperts.Replay", d.Replay),
            Paused = ArcLocalization.Text(localization, "arc.MixtureOfExperts.Paused", d.Paused),
            Resumed = ArcLocalization.Text(localization, "arc.MixtureOfExperts.Resumed", d.Resumed),
            Restarted = ArcLocalization.Text(localization, "arc.MixtureOfExperts.Restarted", d.Restarted),
            Pinned = name => ArcLocalization.Text(localization, "arc.MixtureOfExperts.Pinned",
                "{0} pinned. Press Escape to let routing continue.", name),
            UnpinnedResumed = ArcLocalization.Text(localization, "arc.MixtureOfExperts.UnpinnedResumed", d.UnpinnedResumed),
            Unpinned = ArcLocalization.Text(localization, "arc.MixtureOfExperts.Unpinned", d.Unpinned),
            TopKChanged = (k, active, total) => k == 1
                ? ArcLocalization.Text(localization, "arc.MixtureOfExperts.TopKChangedOne",
                    "1 expert per token: {1}B of {2}B parameters active", k, active, total)
                : ArcLocalization.Text(localization, "arc.MixtureOfExperts.TopKChanged",
                    "{0} experts per token: {1}B of {2}B parameters active", k, active, total),
        };
    }

    public string TopOne { get; init; } = "Top 1";
    public string TopTwo { get; init; } = "Top 2";
    public string TopKGroup { get; init; } = "Experts per token";
    public string ActiveParameters { get; init; } = "Active parameters";
    public Func<string, string> OfTotal { get; init; } = total => $"of {total}B";
    public Func<string, string, string> ParametersSpoken { get; init; } =
        (active, total) => $"{active}B of {total}B parameters active per token";

    public string Input { get; init; } = "Input";
    public string Router { get; init; } = "Router";
    public string Experts { get; init; } = "Experts";
    public string Output { get; init; } = "Output";

    public Func<int, string> Scoring { get; init; } = experts => $"Rating all {experts} experts";
    public Func<int, int, string> ScoringNote { get; init; } = (k, _) => k == 1
        ? "The router rates every expert and hands the token to the single best fit."
        : $"The router rates every expert and hands the token to the best {k}.";

    public string Full { get; init; } = "full";
    public Func<string, string, int, int, string> NotePair { get; init; } =
        (first, second, a, b) => $"{first} and {second} both work on {{token}}, and the result mixes them {a} to {b}.";
    public Func<string, int, string> NoteSingle { get; init; } =
        (expert, idle) => $"Only {expert} works on {{token}}; the other {idle} experts sit this one out.";
    public Func<string, string, string> NoteDropped { get; init; } =
        (full, kept) => $"{full} has no room left, so {kept} handles {{token}} alone.";
    public Func<string, string> NotePassThrough { get; init; } =
        experts => $"No room with {experts}, so {{token}} passes through this layer unchanged.";
    public Func<string, string, string> And { get; init; } = (a, b) => $"{a} and {b}";

    public Func<int, string> Summary { get; init; } = count => count == 1 ? "1 token routed" : $"{count} tokens routed";
    public Func<int, int, string, string, string> SummaryNote { get; init; } =
        (k, experts, active, total) => $"Each token woke {k} of {experts} experts, so {active}B of the {total}B parameters did the work.";
    public string NoTokens { get; init; } = "There are no tokens to route.";

    public Func<int, int?, string> ExpertLoad { get; init; } = (count, capacity) => capacity is { } c
        ? $"{count} of {c} slots used"
        : count == 1 ? "1 token" : $"{count} tokens";

    public string LoadBalance { get; init; } = "Load balance";
    public string NothingRouted { get; init; } = "Nothing routed yet";
    public Func<int, int, int, string> LoadBalanceSpoken { get; init; } =
        (percent, experts, routes) => $"Load balance {percent} percent across {experts} experts, {routes} routes";

    public string Play { get; init; } = "Play";
    public string Pause { get; init; } = "Pause";
    public string Replay { get; init; } = "Route again";

    public string Paused { get; init; } = "Paused";
    public string Resumed { get; init; } = "Routing continues";
    public string Restarted { get; init; } = "Starting over from the first token";
    public Func<string, string> Pinned { get; init; } = name => $"{name} pinned. Press Escape to let routing continue.";
    public string UnpinnedResumed { get; init; } = "Unpinned. Routing continues.";
    public string Unpinned { get; init; } = "Unpinned";
    public Func<int, string, string, string> TopKChanged { get; init; } = (k, active, total) =>
        $"{(k == 1 ? "1 expert" : $"{k} experts")} per token: {active}B of {total}B parameters active";
}

/// <summary>
/// Official <c>TKCode.Arc</c> default story for <see cref="MixtureOfExperts"/>: eight specialist experts and
/// fifteen tokens mixing a name, a verb, code, symbols, numbers, and a date. With capacity factor 1, Top 2
/// makes 28 accepted routes with 2 second choices dropped for capacity, and Top 1 lets the final period pass through.
/// </summary>
public static class MixtureOfExpertsSamples
{
    public static IReadOnlyList<MixtureOfExpertsExpert> CreateExperts() =>
    [
        new("Syntax", "Brackets, identifiers and language names.", MixtureOfExpertsIcons.Braces),
        new("Digits", "Whole numbers and digits inside dates.", MixtureOfExpertsIcons.Binary),
        new("Marks", "Commas, parentheses and sentence ends.", ArcIcons.Pilcrow),
        new("People", "Names of people, places and products.", MixtureOfExpertsIcons.Contact),
        new("Glue", "Short function words that join a sentence.", ArcIcons.Link),
        new("Actions", "Verbs and things someone does.", MixtureOfExpertsIcons.Rocket),
        new("Time", "Months, weekdays and relative times.", ArcIcons.Clock),
        new("Math", "Operators, variables and equations.", MixtureOfExpertsIcons.SquareFunction),
    ];

    public static IReadOnlyList<MixtureOfExpertsToken> CreateTokens() =>
    [
        new("Ada", [24, 6, 3, 58, 7, 3, 5, 4]),
        new("wrote", [5, 3, 6, 4, 17, 61, 4, 5]),
        new("f", [47, 5, 4, 6, 5, 4, 7, 29]),
        new("(", [18, 4, 55, 3, 4, 6, 3, 5]),
        new("x", [31, 6, 3, 5, 7, 3, 5, 44]),
        new(")", [5, 3, 57, 4, 3, 7, 4, 21]),
        new("=", [3, 5, 23, 6, 5, 4, 7, 52]),
        new("7", [6, 63, 5, 3, 4, 6, 3, 20]),
        new("on", [4, 6, 3, 5, 46, 3, 27, 4]),
        new("Jan", [5, 3, 6, 22, 3, 7, 56, 5]),
        new("3", [3, 41, 4, 6, 5, 4, 36, 3]),
        new("in", [6, 4, 5, 3, 50, 19, 3, 5]),
        new("Rust", [38, 6, 3, 45, 7, 3, 5, 4]),
        new("today", [5, 3, 6, 4, 3, 26, 48, 5]),
        new(".", [3, 5, 60, 6, 18, 4, 7, 3]),
    ];
}

/// <summary>
/// Lucide 1.59.0 stroked glyphs (24×24, stroke-width 1.75) used by the default <see cref="MixtureOfExperts"/>
/// experts beyond Core <see cref="ArcIcons"/>.
/// </summary>
internal static class MixtureOfExpertsIcons
{
    private const string BracesData =
        "M8 3H7a2 2 0 0 0-2 2v5a2 2 0 0 1-2 2 2 2 0 0 1 2 2v5c0 1.1.9 2 2 2h1 M16 21h1a2 2 0 0 0 2-2v-5c0-1.1.9-2 2-2a2 2 0 0 1-2-2V5a2 2 0 0 0-2-2h-1";

    private const string BinaryData =
        "M16 14h0a2 2 0 0 1 2 2v2a2 2 0 0 1 -2 2h0a2 2 0 0 1 -2 -2v-2a2 2 0 0 1 2 -2z M8 4h0a2 2 0 0 1 2 2v2a2 2 0 0 1 -2 2h0a2 2 0 0 1 -2 -2v-2a2 2 0 0 1 2 -2z M6 20h4 M14 10h4 M6 14h2v6 M14 4h2v6";

    private const string ContactData =
        "M16 2v2 M7 21v-2a2 2 0 012-2h6a2 2 0 012 2v2 M8 2v2 M9 10a3 3 0 1 0 6 0a3 3 0 1 0 -6 0z M5 3h14a2 2 0 0 1 2 2v14a2 2 0 0 1 -2 2h-14a2 2 0 0 1 -2 -2v-14a2 2 0 0 1 2 -2z";

    private const string RocketData =
        "M12 15v5s3.03-.55 4-2c1.08-1.62 0-5 0-5 M4.5 16.5c-1.5 1.26-2 5-2 5s3.74-.5 5-2c.71-.84.7-2.13-.09-2.91a2.18 2.18 0 0 0-2.91-.09 M9 12a22 22 0 0 1 2-3.95A12.88 12.88 0 0 1 22 2c0 2.72-.78 7.5-6 11a22.4 22.4 0 0 1-4 2z M9 12H4s.55-3.03 2-4c1.62-1.08 5 .05 5 .05";

    private const string SquareFunctionData =
        "M5 3h14a2 2 0 0 1 2 2v14a2 2 0 0 1 -2 2h-14a2 2 0 0 1 -2 -2v-14a2 2 0 0 1 2 -2z M9 17c2 0 2.8-1 2.8-2.8V10c0-2 1-3.3 3.2-3 M9 11.2h5.7";

    public static SvgDocument Braces { get; } = ParseIcon(BracesData);
    public static SvgDocument Binary { get; } = ParseIcon(BinaryData);
    public static SvgDocument Contact { get; } = ParseIcon(ContactData);
    public static SvgDocument Rocket { get; } = ParseIcon(RocketData);
    public static SvgDocument SquareFunction { get; } = ParseIcon(SquareFunctionData);

    private static SvgDocument ParseIcon(string pathData) => SvgDocument.Parse(
        "<svg xmlns=\"http://www.w3.org/2000/svg\" width=\"24\" height=\"24\" viewBox=\"0 0 24 24\" " +
        "fill=\"none\" stroke=\"currentColor\" stroke-width=\"1.75\" stroke-linecap=\"round\" stroke-linejoin=\"round\">" +
        "<path d=\"" + pathData + "\"/></svg>");
}
