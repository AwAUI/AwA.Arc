using System;
using System.Collections.Generic;
using System.Globalization;
using AwAUI.Localization;

namespace AwA.Arc.Special;

/// <summary>Whether a <see cref="SpeculativeDecoding"/> card can run, is waiting for its data, or failed to get it.</summary>
public enum SpeculativeDecodingStatus
{
    /// <summary>The run is ready to play.</summary>
    Ready = 0,

    /// <summary>The data is on its way: the lanes dim, the status line shimmers, and the controls are disabled.</summary>
    Loading = 1,

    /// <summary>The data could not be loaded: the status line shows the error and, when handled, a retry button.</summary>
    Error = 2,

    /// <summary>Backwards-compatible alias treated identically to <see cref="Ready"/>.</summary>
    Running = 3,

    /// <summary>Backwards-compatible alias treated identically to <see cref="Ready"/>.</summary>
    Completed = 4,
}

/// <summary>
/// One token of the answer the target model writes, for the simulated run of a <see cref="SpeculativeDecoding"/> card.
/// The text keeps its leading space, as tokenizers do (<c>" deploy"</c>); a token without one (punctuation) stays on
/// the line of the word before it.
/// </summary>
public sealed record DecodeToken
{
    /// <summary>Creates an empty token.</summary>
    public DecodeToken()
    {
    }

    /// <summary>Creates a token with its text, how likely the draft guesses it, and what the draft guesses instead.</summary>
    public DecodeToken(string text, double? ease = null, string? miss = null)
    {
        Text = text;
        Ease = ease;
        Miss = miss;
    }

    /// <summary>The token's text, with its leading space.</summary>
    public string Text { get; init; } = string.Empty;

    /// <summary>
    /// How likely the draft model guesses this token, 0 to 1; <see langword="null"/> uses
    /// <see cref="SpeculativeDecoding.DefaultEase"/> (0.9).
    /// </summary>
    public double? Ease { get; init; }

    /// <summary>What the draft model proposes when it misses this token; <see langword="null"/> shows an ellipsis.</summary>
    public string? Miss { get; init; }

    /// <summary>Backwards-compatible alias for <see cref="Miss"/>.</summary>
    public string? WrongGuess
    {
        get => Miss;
        init => Miss = value;
    }
}

/// <summary>
/// One recorded round of a speculative run, for <see cref="SpeculativeDecoding.Rounds"/>: the tokens the draft model
/// proposed, how many of them the target accepted from the start, and the token the target wrote itself (the correction
/// of the first rejected guess, or a bonus token when every guess was accepted).
/// </summary>
public sealed class DecodeRound
{
    /// <summary>Creates an empty round.</summary>
    public DecodeRound()
    {
    }

    /// <summary>Creates a round from its drafts, the number accepted, and the target's token.</summary>
    public DecodeRound(IEnumerable<string> drafts, int accepted, string targetToken)
    {
        Drafts.AddRange(drafts);
        Accepted = accepted;
        TargetToken = targetToken;
    }

    /// <summary>The tokens the draft model proposed, in order, each with its leading space.</summary>
    public List<string> Drafts { get; } = new();

    /// <summary>How many drafts the target accepted from the start (clamped to the number of drafts).</summary>
    public int Accepted { get; set; }

    /// <summary>The token the target model wrote itself, with its leading space.</summary>
    public string TargetToken { get; set; } = string.Empty;
}

/// <summary>
/// The totals of a speculative run (or of its rounds so far). The speedup counts the draft model's time:
/// <c>tokens / (passes + draftCost * drafted)</c>.
/// </summary>
public sealed record DecodeStats
{
    /// <summary>Target passes, one per round.</summary>
    public int Passes { get; init; }

    /// <summary>Tokens the draft model proposed.</summary>
    public int Drafted { get; init; }

    /// <summary>Drafted tokens the target accepted.</summary>
    public int Accepted { get; init; }

    /// <summary>Tokens written into the answer.</summary>
    public int Tokens { get; init; }

    /// <summary>The share of drafted tokens that were accepted, 0 to 1 (0 when nothing was drafted).</summary>
    public double Acceptance { get; init; }

    /// <summary>Answer tokens per target pass.</summary>
    public double TokensPerPass { get; init; }

    /// <summary>How many times faster than the target alone (one token per pass), counting the draft model's time.</summary>
    public double Speedup { get; init; }
}

/// <summary>
/// The built-in sample data of <see cref="SpeculativeDecoding"/>: the default 22-token maintenance notice with ease
/// values and wrong guesses, plus a 6-round recorded code completion run. With <see cref="Seed"/> (25) and a draft
/// length of 4 the default answer takes 6 passes: 24 drafted, 16 accepted, 2.6× faster, 3.7 tokens per pass.
/// </summary>
public static class SpeculativeDecodingSamples
{
    /// <summary>The default seed: with <see cref="Tokens"/> it gives the exact 6-pass run.</summary>
    public const int Seed = 25;

    /// <summary>
    /// The default answer: "Tomorrow at 7, the east wing switches to backup power for 25 minutes, while crews replace
    /// two old panels."
    /// </summary>
    public static IReadOnlyList<DecodeToken> Tokens { get; } =
    [
        new("Tomorrow", 0.97),
        new(" at", 0.97),
        new(" 7", 0.1, " 9"),
        new(",", 0.97),
        new(" the", 0.97),
        new(" east", 0.15, " north"),
        new(" wing", 0.85, " side"),
        new(" switches", 0.8, " moves"),
        new(" to", 0.97),
        new(" backup", 0.8, " main"),
        new(" power", 0.9, " lights"),
        new(" for", 0.95),
        new(" 25", 0.6, " 30"),
        new(" minutes", 0.95),
        new(",", 0.97),
        new(" while", 0.7, " and"),
        new(" crews", 0.15, " we"),
        new(" replace", 0.85, " check"),
        new(" two", 0.6, " the"),
        new(" old", 0.8, " main"),
        new(" panels", 0.9, " fuses"),
        new(".", 0.99),
    ];

    /// <summary>
    /// A recorded run of a code completion to replay with <see cref="SpeculativeDecoding.Rounds"/>: six rounds writing
    /// <c>const total = items.reduce((sum, item) =&gt; sum + item.price * item.qty, 0);</c> in 24 tokens (23 drafted,
    /// 18 accepted).
    /// </summary>
    public static IReadOnlyList<DecodeRound> CodeCompletion =>
    [
        new(["const", " total", " =", " items"], 4, "."),
        new(["reduce", "((", "acc", ","], 2, "sum"),
        new([",", " row", ")", " =>"], 1, " item"),
        new([")", " =>", " sum", " +"], 4, " item"),
        new([".", "price", " *", " item"], 4, "."),
        new(["qty", ",", " 0"], 3, ");"),
    ];
}

/// <summary>
/// Every word <see cref="SpeculativeDecoding"/> shows or announces, apart from the title and lane names.
/// English by default; replace the instance to translate or reword.
/// </summary>
public sealed class SpeculativeDecodingLabels
{
    private static readonly CultureInfo s_en = global::AwA.Arc.ArcCulture.Get("en-US");

    /// <summary>Shared default English label set.</summary>
    public static SpeculativeDecodingLabels Default { get; } = new();

    /// <summary>Creates labels whose defaults are resolved from the active localization catalogs.</summary>
    public static SpeculativeDecodingLabels FromLocalization(LocalizationManager localization)
    {
        ArgumentNullException.ThrowIfNull(localization);
        return ArcLocalization.GetLabels(localization, static l => CreateLocalized(l));
    }

    internal static SpeculativeDecodingLabels ResolveCached(LocalizationManager localization)
    {
        ArgumentNullException.ThrowIfNull(localization);
        return ArcLocalization.GetLabels(localization, static l => CreateLocalized(l));
    }

    private static SpeculativeDecodingLabels CreateLocalized(LocalizationManager localization)
    {
        ArgumentNullException.ThrowIfNull(localization);
        _ = localization.Culture;
        _ = localization.Version.Value;
        var d = Default;
        return new SpeculativeDecodingLabels
        {
            Ready = n => ArcLocalization.Text(
                localization, "arc.SpeculativeDecoding.Ready",
                "Guess {0} tokens cheaply, then check them in one target pass", n),
            Drafting = k => k == 1
                ? ArcLocalization.Text(localization, "arc.SpeculativeDecoding.DraftingOne",
                    "Draft model guesses the next token")
                : ArcLocalization.Text(localization, "arc.SpeculativeDecoding.Drafting",
                    "Draft model guesses the next {0} tokens", k),
            Verifying = k => k == 1
                ? ArcLocalization.Text(localization, "arc.SpeculativeDecoding.VerifyingOne",
                    "Target model checks the guess in one pass")
                : ArcLocalization.Text(localization, "arc.SpeculativeDecoding.Verifying",
                    "Target model checks all {0} guesses in one pass", k),
            LastToken = ArcLocalization.Text(localization, "arc.SpeculativeDecoding.LastToken", d.LastToken),
            Kept = (a, k) => ArcLocalization.Text(
                localization, "arc.SpeculativeDecoding.Kept",
                "{0} of {1} kept, the target corrects the {2}", a, k, Ordinal(a + 1), a + 1),
            FirstMissed = ArcLocalization.Text(localization, "arc.SpeculativeDecoding.FirstMissed", d.FirstMissed),
            AllKept = k => k == 1
                ? ArcLocalization.Text(localization, "arc.SpeculativeDecoding.AllKeptOne",
                    "The guess is kept, and the target adds one more")
                : ArcLocalization.Text(localization, "arc.SpeculativeDecoding.AllKept",
                    "All {0} kept, and the target adds one more", k),
            Done = passes => passes == 1
                ? ArcLocalization.Text(localization, "arc.SpeculativeDecoding.DoneOne", "Finished in 1 target pass")
                : ArcLocalization.Text(localization, "arc.SpeculativeDecoding.Done",
                    "Finished in {0} target passes", passes),
            SpeculationDone = passes => passes == 1
                ? ArcLocalization.Text(localization, "arc.SpeculativeDecoding.SpeculationDoneOne",
                    "Drafting finished in 1 target pass, the target alone is still writing")
                : ArcLocalization.Text(localization, "arc.SpeculativeDecoding.SpeculationDone",
                    "Drafting finished in {0} target passes, the target alone is still writing", passes),
            CompareDone = (passes, alone) => ArcLocalization.Text(
                localization, "arc.SpeculativeDecoding.CompareDone",
                "{0} passes with drafting, {1} without", passes, alone),
            Loading = ArcLocalization.Text(localization, "arc.SpeculativeDecoding.Loading", d.Loading),
            Error = ArcLocalization.Text(localization, "arc.SpeculativeDecoding.Error", d.Error),
            Retry = ArcLocalization.Text(localization, "arc.SpeculativeDecoding.Retry", d.Retry),
            Output = ArcLocalization.Text(localization, "arc.SpeculativeDecoding.Output", d.Output),
            Speculative = ArcLocalization.Text(localization, "arc.SpeculativeDecoding.Speculative", d.Speculative),
            TargetOnly = ArcLocalization.Text(localization, "arc.SpeculativeDecoding.TargetOnly", d.TargetOnly),
            PassCount = n => n == 1
                ? ArcLocalization.Text(localization, "arc.SpeculativeDecoding.PassCountOne", "1 pass")
                : ArcLocalization.Text(localization, "arc.SpeculativeDecoding.PassCount", "{0} passes", n),
            DraftSummary = (drafted, accepted) => ArcLocalization.Text(
                localization, "arc.SpeculativeDecoding.DraftSummary",
                "{0} of {1} drafted tokens kept", accepted, drafted),
            PassSummary = (passes, tokens) => passes == 1
                ? ArcLocalization.Text(localization, "arc.SpeculativeDecoding.PassSummaryOne",
                    "{0} tokens in 1 target pass", tokens)
                : ArcLocalization.Text(localization, "arc.SpeculativeDecoding.PassSummary",
                    "{0} tokens in {1} target passes", tokens, passes),
            Speedup = ArcLocalization.Text(localization, "arc.SpeculativeDecoding.Speedup", d.Speedup),
            Acceptance = ArcLocalization.Text(localization, "arc.SpeculativeDecoding.Acceptance", d.Acceptance),
            TokensPerPass = ArcLocalization.Text(localization, "arc.SpeculativeDecoding.TokensPerPass", d.TokensPerPass),
            SpeedupSpoken = x => ArcLocalization.Text(
                localization, "arc.SpeculativeDecoding.SpeedupSpoken", "{0} times", x.ToString("0.0", s_en)),
            AcceptanceSpoken = p => ArcLocalization.Text(
                localization, "arc.SpeculativeDecoding.AcceptanceSpoken", "{0} percent", p),
            TokensPerPassSpoken = x => ArcLocalization.Text(
                localization, "arc.SpeculativeDecoding.TokensPerPassSpoken", "{0}", x.ToString("0.0", s_en)),
            NotYet = ArcLocalization.Text(localization, "arc.SpeculativeDecoding.NotYet", d.NotYet),
            DraftLength = ArcLocalization.Text(localization, "arc.SpeculativeDecoding.DraftLength", d.DraftLength),
            DraftLengthValue = n => n == 1
                ? ArcLocalization.Text(localization, "arc.SpeculativeDecoding.DraftLengthValueOne", "1 token")
                : ArcLocalization.Text(localization, "arc.SpeculativeDecoding.DraftLengthValue", "{0} tokens", n),
            Compare = ArcLocalization.Text(localization, "arc.SpeculativeDecoding.Compare", d.Compare),
            OutputName = text => text.Length == 0
                ? ArcLocalization.Text(localization, "arc.SpeculativeDecoding.OutputNameEmpty", "Output: nothing yet")
                : ArcLocalization.Text(localization, "arc.SpeculativeDecoding.OutputName", "Output: {0}", text),
            TargetOnlyName = text => text.Length == 0
                ? ArcLocalization.Text(localization, "arc.SpeculativeDecoding.TargetOnlyNameEmpty", "Target only: nothing yet")
                : ArcLocalization.Text(localization, "arc.SpeculativeDecoding.TargetOnlyName", "Target only: {0}", text),
            RoundCorrected = (round, drafts, accepted, wrote, instead) => ArcLocalization.Text(
                localization, "arc.SpeculativeDecoding.RoundCorrected",
                "Round {0}. Draft proposed {1}. Target kept {2} and wrote {3} instead of {4}.",
                round, drafts, accepted, wrote, instead),
            RoundAllKept = (round, drafts, kept, added) => ArcLocalization.Text(
                localization, "arc.SpeculativeDecoding.RoundAllKept",
                "Round {0}. Draft proposed {1}. Target kept all {2} and added {3}.", round, drafts, kept, added),
            RoundTargetOnly = (round, wrote) => ArcLocalization.Text(
                localization, "arc.SpeculativeDecoding.RoundTargetOnly",
                "Round {0}. Target wrote {1}.", round, wrote),
            Playing = ArcLocalization.Text(localization, "arc.SpeculativeDecoding.Playing", d.Playing),
            Paused = ArcLocalization.Text(localization, "arc.SpeculativeDecoding.Paused", d.Paused),
            Restarted = ArcLocalization.Text(localization, "arc.SpeculativeDecoding.Restarted", d.Restarted),
            PlayingFromStart = ArcLocalization.Text(localization, "arc.SpeculativeDecoding.PlayingFromStart", d.PlayingFromStart),
            DraftLengthChanged = (n, percent, speedup) => ArcLocalization.Text(
                localization, "arc.SpeculativeDecoding.DraftLengthChanged",
                "Draft length {0}. {1} percent of guesses kept, {2} times faster.",
                n, percent, speedup.ToString("0.0", s_en)),
            CompareOn = ArcLocalization.Text(localization, "arc.SpeculativeDecoding.CompareOn", d.CompareOn),
            CompareOff = ArcLocalization.Text(localization, "arc.SpeculativeDecoding.CompareOff", d.CompareOff),
            Finished = (tokens, passes, speedup) => passes == 1
                ? ArcLocalization.Text(localization, "arc.SpeculativeDecoding.FinishedOne",
                    "Finished. {0} tokens in 1 target pass, {1} times the speed of the target alone.",
                    tokens, speedup.ToString("0.0", s_en))
                : ArcLocalization.Text(localization, "arc.SpeculativeDecoding.Finished",
                    "Finished. {0} tokens in {1} target passes, {2} times the speed of the target alone.",
                    tokens, passes, speedup.ToString("0.0", s_en)),
            TargetOnlyFinished = n => ArcLocalization.Text(
                localization, "arc.SpeculativeDecoding.TargetOnlyFinished",
                "The target alone needed {0} passes.", n),
        };
    }

    /// <summary>The status line before the run starts; the argument is the draft length.</summary>
    public Func<int, string> Ready { get; init; } = n => $"Guess {n} tokens cheaply, then check them in one target pass";

    /// <summary>The status line while the draft model proposes; the argument is the number of drafts this round.</summary>
    public Func<int, string> Drafting { get; init; } = k => k == 1 ? "Draft model guesses the next token" : $"Draft model guesses the next {k} tokens";

    /// <summary>The status line while the target checks the drafts; the argument is the number of drafts.</summary>
    public Func<int, string> Verifying { get; init; } = k => k == 1 ? "Target model checks the guess in one pass" : $"Target model checks all {k} guesses in one pass";

    /// <summary>The status line of a round without drafts (one token left, which the target writes).</summary>
    public string LastToken { get; init; } = "One token left, the target writes it";

    /// <summary>The status line after a round kept some guesses; the arguments are the kept and the drafted count.</summary>
    public Func<int, int, string> Kept { get; init; } = (a, k) => $"{a} of {k} kept, the target corrects the {Ordinal(a + 1)}";

    /// <summary>The status line after a round whose first guess was rejected.</summary>
    public string FirstMissed { get; init; } = "First guess missed, the target writes its own token";

    /// <summary>The status line after a round kept every guess; the argument is the number of drafts.</summary>
    public Func<int, string> AllKept { get; init; } = k => k == 1 ? "The guess is kept, and the target adds one more" : $"All {k} kept, and the target adds one more";

    /// <summary>The status line at the end; the argument is the number of target passes.</summary>
    public Func<int, string> Done { get; init; } = passes => $"Finished in {Passes(passes)}";

    /// <summary>The status line when the speculative line is done and the target-only line still writes.</summary>
    public Func<int, string> SpeculationDone { get; init; } = passes => $"Drafting finished in {Passes(passes)}, the target alone is still writing";

    /// <summary>The status line when both lines are done; the arguments are speculative passes and target-only passes.</summary>
    public Func<int, int, string> CompareDone { get; init; } = (passes, alone) => $"{passes} passes with drafting, {alone} without";

    /// <summary>The status line while <see cref="SpeculativeDecoding.Status"/> is Loading.</summary>
    public string Loading { get; init; } = "Loading the run…";

    /// <summary>The status line in the error state when <see cref="SpeculativeDecoding.ErrorText"/> is empty.</summary>
    public string Error { get; init; } = "The run could not be loaded";

    /// <summary>The retry button in the error state.</summary>
    public string Retry { get; init; } = "Retry";

    /// <summary>The name of the answer line.</summary>
    public string Output { get; init; } = "Output";

    /// <summary>The name of the answer line while the target-only line is shown.</summary>
    public string Speculative { get; init; } = "Speculative";

    /// <summary>The name of the target-only line.</summary>
    public string TargetOnly { get; init; } = "Target only";

    /// <summary>The pass count under a line's name; the argument is the number of passes.</summary>
    public Func<int, string> PassCount { get; init; } = n => n == 1 ? "1 pass" : $"{n} passes";

    /// <summary>The first summary line in the lanes at the end; the arguments are the drafted and the accepted count.</summary>
    public Func<int, int, string> DraftSummary { get; init; } = (drafted, accepted) => $"{accepted} of {drafted} drafted tokens kept";

    /// <summary>The second summary line in the lanes at the end; the arguments are the passes and the answer's tokens.</summary>
    public Func<int, int, string> PassSummary { get; init; } = (passes, tokens) => $"{tokens} tokens in {Passes(passes)}";

    /// <summary>The label of the speedup statistic.</summary>
    public string Speedup { get; init; } = "Speedup";

    /// <summary>The label of the acceptance statistic.</summary>
    public string Acceptance { get; init; } = "Drafts accepted";

    /// <summary>The label of the tokens-per-pass statistic.</summary>
    public string TokensPerPass { get; init; } = "Tokens per pass";

    /// <summary>The spoken speedup; the argument is the speedup rounded to one decimal.</summary>
    public Func<double, string> SpeedupSpoken { get; init; } = x => $"{x.ToString("0.0", s_en)} times";

    /// <summary>The spoken acceptance; the argument is the percentage.</summary>
    public Func<int, string> AcceptanceSpoken { get; init; } = p => $"{p} percent";

    /// <summary>The spoken tokens per pass; the argument is the value rounded to one decimal.</summary>
    public Func<double, string> TokensPerPassSpoken { get; init; } = x => x.ToString("0.0", s_en);

    /// <summary>The spoken value of a statistic before the first round has settled.</summary>
    public string NotYet { get; init; } = "not yet";

    /// <summary>The label of the draft length slider.</summary>
    public string DraftLength { get; init; } = "Draft length";

    /// <summary>The slider's readout; the argument is the draft length.</summary>
    public Func<int, string> DraftLengthValue { get; init; } = n => n == 1 ? "1 token" : $"{n} tokens";

    /// <summary>The compare switch label.</summary>
    public string Compare { get; init; } = "Compare with the target alone";

    /// <summary>The accessible name of the answer line.</summary>
    public Func<string, string> OutputName { get; init; } = text => text.Length == 0 ? "Output: nothing yet" : $"Output: {text}";

    /// <summary>The accessible name of the target-only line.</summary>
    public Func<string, string> TargetOnlyName { get; init; } = text => text.Length == 0 ? "Target only: nothing yet" : $"Target only: {text}";

    /// <summary>The hidden summary of a round that corrected a guess.</summary>
    public Func<int, string, int, string, string, string> RoundCorrected { get; init; } =
        (round, drafts, accepted, wrote, instead) => $"Round {round}. Draft proposed {drafts}. Target kept {accepted} and wrote {wrote} instead of {instead}.";

    /// <summary>The hidden summary of a round that kept every guess.</summary>
    public Func<int, string, int, string, string> RoundAllKept { get; init; } =
        (round, drafts, kept, added) => $"Round {round}. Draft proposed {drafts}. Target kept all {kept} and added {added}.";

    /// <summary>The hidden summary of a round without drafts.</summary>
    public Func<int, string, string> RoundTargetOnly { get; init; } = (round, wrote) => $"Round {round}. Target wrote {wrote}.";

    /// <summary>Announced when playback resumes.</summary>
    public string Playing { get; init; } = "Playing";

    /// <summary>Announced when playback pauses.</summary>
    public string Paused { get; init; } = "Paused";

    /// <summary>Announced when the run restarts.</summary>
    public string Restarted { get; init; } = "Restarted";

    /// <summary>Announced when a finished run plays again.</summary>
    public string PlayingFromStart { get; init; } = "Playing from the start";

    /// <summary>Announced when the draft length changes.</summary>
    public Func<int, int, double, string> DraftLengthChanged { get; init; } =
        (n, percent, speedup) => $"Draft length {n}. {percent} percent of guesses kept, {speedup.ToString("0.0", s_en)} times faster.";

    /// <summary>Announced when the target-only line is turned on.</summary>
    public string CompareOn { get; init; } = "Racing the target alone, one token per pass.";

    /// <summary>Announced when the target-only line is turned off.</summary>
    public string CompareOff { get; init; } = "Comparison off.";

    /// <summary>Announced at the end of the speculative run.</summary>
    public Func<int, int, double, string> Finished { get; init; } =
        (tokens, passes, speedup) => $"Finished. {tokens} tokens in {Passes(passes)}, {speedup.ToString("0.0", s_en)} times the speed of the target alone.";

    /// <summary>Announced when the target-only line is done.</summary>
    public Func<int, string> TargetOnlyFinished { get; init; } = n => $"The target alone needed {n} passes.";

    /// <summary>English ordinals for the status line ("first" to "eighth", then "9th").</summary>
    public static string Ordinal(int n) => n switch
    {
        1 => "first",
        2 => "second",
        3 => "third",
        4 => "fourth",
        5 => "fifth",
        6 => "sixth",
        7 => "seventh",
        8 => "eighth",
        _ => n.ToString(s_en) + (n % 100 is 11 or 12 or 13 ? "th" : (n % 10) switch { 1 => "st", 2 => "nd", 3 => "rd", _ => "th" }),
    };

    private static string Passes(int n) => n == 1 ? "1 target pass" : $"{n} target passes";
}
