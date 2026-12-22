using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Globalization;
using AwAUI;
using AwAUI.Localization;
using AwAUI.Svg;

namespace AwA.Arc.Special;

/// <summary>The three stations of an <see cref="AgentLoop"/>, in the order the head visits them.</summary>
public enum AgentLoopStation
{
    /// <summary>Gather context: a block joins the context stack (12 o'clock).</summary>
    Gather = 0,

    /// <summary>Backwards-compatible alias for <see cref="Gather"/>.</summary>
    GatherContext = Gather,

    /// <summary>Take action: one to three tool calls drop out of the ring and resolve (lower right).</summary>
    Act = 1,

    /// <summary>Backwards-compatible alias for <see cref="Act"/>.</summary>
    TakeAction = Act,

    /// <summary>Verify: a check passes or sends the loop round again (lower left).</summary>
    Verify = 2,
}

/// <summary>Outcome of a single tool call inside <see cref="AgentLoop"/>.</summary>
public enum AgentLoopCallStatus
{
    /// <summary>The call is still pending / in progress.</summary>
    Pending = 0,

    /// <summary>The call returned its result (a check mark).</summary>
    Ok = 1,

    /// <summary>Official Arc alias for <see cref="Ok"/>.</summary>
    Success = Ok,

    /// <summary>The call failed (a cross, and the result reads as the reason).</summary>
    Error = 2,
}

/// <summary>Lifecycle phase of an <see cref="AgentLoop"/> run; the status line in the header shows it.</summary>
public enum AgentLoopPhase
{
    /// <summary>Before the first beat (or with no iterations).</summary>
    Ready = 0,

    /// <summary>Playing on its own or playing a step.</summary>
    Running = 1,

    /// <summary>Paused between beats.</summary>
    Paused = 2,

    /// <summary>The last check passed: the ring is drawn in and the summary shows.</summary>
    Done = 3,

    /// <summary>The last check failed: the ring stays neutral and the stopped summary shows.</summary>
    Stopped = 4,
}

/// <summary>The model named at the center of an <see cref="AgentLoop"/> ring.</summary>
public sealed record AgentLoopModel(string Name, SvgDocument? Mark = null, Color? MarkColor = null);

/// <summary>A block of context gathered at the start of a loop: a label, an optional detail, its size in tokens, and a 24×24 glyph.</summary>
public sealed record AgentLoopContext(string Label, string? Detail, int Tokens, SvgDocument? Mark = null);

/// <summary>Single tool invocation performed during an <see cref="AgentLoop"/> iteration.</summary>
public sealed record AgentLoopCall(
    string Tool,
    string Action,
    string Result,
    AgentLoopCallStatus Status = AgentLoopCallStatus.Ok,
    SvgDocument? Mark = null);

/// <summary>The check at the Verify station: passed, or a retry note that sends the loop round again.</summary>
public sealed record AgentLoopCheck(bool Passed, string Note);

/// <summary>One Gather → Act → Verify iteration in an <see cref="AgentLoop"/> run.</summary>
public sealed record AgentLoopIteration(
    string ContextTitle,
    string ContextDetail,
    int Tokens,
    IReadOnlyList<AgentLoopCall> Calls,
    bool CheckPassed,
    string CheckNote,
    SvgDocument? ContextMark = null)
{
    /// <summary>Creates an iteration using official Arc structured context and check records.</summary>
    public AgentLoopIteration(AgentLoopContext gather, IReadOnlyList<AgentLoopCall> calls, AgentLoopCheck verify)
        : this(
            gather?.Label ?? string.Empty,
            gather?.Detail ?? string.Empty,
            gather?.Tokens ?? 0,
            calls ?? Array.Empty<AgentLoopCall>(),
            verify?.Passed ?? false,
            verify?.Note ?? string.Empty,
            gather?.Mark)
    {
    }

    /// <summary>Structured view of the context block gathered at the start of this loop.</summary>
    public AgentLoopContext Gather => new(ContextTitle, string.IsNullOrEmpty(ContextDetail) ? null : ContextDetail, Tokens, ContextMark);

    /// <summary>Structured view of the check evaluated at the Verify station.</summary>
    public AgentLoopCheck Verify => new(CheckPassed, CheckNote);
}

/// <summary>The names the playback buttons of an <see cref="AgentLoop"/> carry (and their accessible labels).</summary>
public sealed class AgentLoopPlaybackLabels
{
    /// <summary>Creates labels whose defaults are resolved from the active localization catalogs.</summary>
    public static AgentLoopPlaybackLabels FromLocalization(LocalizationManager localization)
    {
        ArgumentNullException.ThrowIfNull(localization);
        return CreateLocalized(localization);
    }

    internal static AgentLoopPlaybackLabels ResolveCached(LocalizationManager localization)
    {
        ArgumentNullException.ThrowIfNull(localization);
        return ArcLocalization.GetLabels(localization, static l => CreateLocalized(l));
    }

    private static AgentLoopPlaybackLabels CreateLocalized(LocalizationManager localization)
    {
        ArgumentNullException.ThrowIfNull(localization);
        _ = localization.Culture;
        _ = localization.Version.Value;
        var d = new AgentLoopPlaybackLabels();
        return new AgentLoopPlaybackLabels
        {
            Play = ArcLocalization.Text(localization, "arc.AgentLoop.Play", d.Play),
            Pause = ArcLocalization.Text(localization, "arc.AgentLoop.Pause", d.Pause),
            Replay = ArcLocalization.Text(localization, "arc.AgentLoop.Replay", d.Replay),
            Step = ArcLocalization.Text(localization, "arc.AgentLoop.Step", d.Step),
            Restart = ArcLocalization.Text(localization, "arc.AgentLoop.Restart", d.Restart),
        };
    }

    public string Play { get; set; } = "Play";
    public string Pause { get; set; } = "Pause";
    public string Replay { get; set; } = "Play again";
    public string Step { get; set; } = "Next step";
    public string Restart { get; set; } = "Restart";
}

/// <summary>
/// Every word an <see cref="AgentLoop"/> shows or announces, in English by default.
/// Matches official <c>TKCode.Arc.AgentLoopLabels</c> 1:1.
/// </summary>
public sealed class AgentLoopLabels
{
    /// <summary>Creates labels whose defaults are resolved from the active localization catalogs.</summary>
    public static AgentLoopLabels FromLocalization(LocalizationManager localization)
    {
        ArgumentNullException.ThrowIfNull(localization);
        return CreateLocalized(localization);
    }

    internal static AgentLoopLabels ResolveCached(LocalizationManager localization)
    {
        ArgumentNullException.ThrowIfNull(localization);
        return ArcLocalization.GetLabels(localization, static l => CreateLocalized(l));
    }

    private static AgentLoopLabels CreateLocalized(LocalizationManager localization)
    {
        ArgumentNullException.ThrowIfNull(localization);
        _ = localization.Culture;
        _ = localization.Version.Value;
        var d = new AgentLoopLabels();
        return new AgentLoopLabels
        {
            Gather = ArcLocalization.Text(localization, "arc.AgentLoop.Gather", d.Gather),
            Act = ArcLocalization.Text(localization, "arc.AgentLoop.Act", d.Act),
            Verify = ArcLocalization.Text(localization, "arc.AgentLoop.Verify", d.Verify),
            Ready = ArcLocalization.Text(localization, "arc.AgentLoop.Ready", d.Ready),
            Running = ArcLocalization.Text(localization, "arc.AgentLoop.Running", d.Running),
            Paused = ArcLocalization.Text(localization, "arc.AgentLoop.Paused", d.Paused),
            Done = ArcLocalization.Text(localization, "arc.AgentLoop.Done", d.Done),
            Stopped = ArcLocalization.Text(localization, "arc.AgentLoop.Stopped", d.Stopped),
            LoopCounter = loop => ArcLocalization.Text(localization, "arc.AgentLoop.LoopCounter", "Loop {0}", loop),
            DoneIn = loops => loops == 1
                ? ArcLocalization.Text(localization, "arc.AgentLoop.DoneInOne", "Done in 1 loop")
                : ArcLocalization.Text(localization, "arc.AgentLoop.DoneInMany", "Done in {0} loops", loops),
            DoneInShort = loops => loops == 1
                ? ArcLocalization.Text(localization, "arc.AgentLoop.DoneInShortOne", "1 loop")
                : ArcLocalization.Text(localization, "arc.AgentLoop.DoneInShortMany", "{0} loops", loops),
            StoppedAfter = loops => loops == 1
                ? ArcLocalization.Text(localization, "arc.AgentLoop.StoppedAfterOne", "Stopped after 1 loop")
                : ArcLocalization.Text(localization, "arc.AgentLoop.StoppedAfterMany", "Stopped after {0} loops", loops),
            StoppedAfterShort = loops => loops == 1
                ? ArcLocalization.Text(localization, "arc.AgentLoop.StoppedAfterShortOne", "1 loop")
                : ArcLocalization.Text(localization, "arc.AgentLoop.StoppedAfterShortMany", "{0} loops", loops),
            ChecksPlaceholder = ArcLocalization.Text(localization, "arc.AgentLoop.ChecksPlaceholder", d.ChecksPlaceholder),
            CallsPlaceholder = ArcLocalization.Text(localization, "arc.AgentLoop.CallsPlaceholder", d.CallsPlaceholder),
            LanePlaceholder = ArcLocalization.Text(localization, "arc.AgentLoop.LanePlaceholder", d.LanePlaceholder),
            Context = ArcLocalization.Text(localization, "arc.AgentLoop.Context", d.Context),
            Tokens = count => ArcLocalization.Text(localization, "arc.AgentLoop.Tokens", "{0} tokens", count),
            TokensUnit = ArcLocalization.Text(localization, "arc.AgentLoop.TokensUnit", d.TokensUnit),
            ContextPlaceholder = ArcLocalization.Text(localization, "arc.AgentLoop.ContextPlaceholder", d.ContextPlaceholder),
            ContextList = ArcLocalization.Text(localization, "arc.AgentLoop.ContextList", d.ContextList),
            Calling = tool => ArcLocalization.Text(localization, "arc.AgentLoop.Calling", "Calling {0}", tool),
            Returned = tool => ArcLocalization.Text(localization, "arc.AgentLoop.Returned", "{0} returned:", tool),
            Failed = tool => ArcLocalization.Text(localization, "arc.AgentLoop.Failed", "{0} failed:", tool),
            CheckPassed = ArcLocalization.Text(localization, "arc.AgentLoop.CheckPassed", d.CheckPassed),
            Retry = ArcLocalization.Text(localization, "arc.AgentLoop.Retry", d.Retry),
            Speed = ArcLocalization.Text(localization, "arc.AgentLoop.Speed", d.Speed),
            GatheredAnnouncement = (loop, label) => ArcLocalization.Text(
                localization, "arc.AgentLoop.GatheredAnnouncement",
                "Loop {0}: added {1} to the context", loop, label),
            CallingAnnouncement = (tool, action) => ArcLocalization.Text(
                localization, "arc.AgentLoop.CallingAnnouncement",
                "Calling {0}: {1}", tool, action),
            ReturnedAnnouncement = (tool, result) => ArcLocalization.Text(
                localization, "arc.AgentLoop.ReturnedAnnouncement",
                "{0} returned: {1}", tool, result),
            FailedAnnouncement = (tool, result) => ArcLocalization.Text(
                localization, "arc.AgentLoop.FailedAnnouncement",
                "{0} failed: {1}", tool, result),
            PassedAnnouncement = note => ArcLocalization.Text(
                localization, "arc.AgentLoop.PassedAnnouncement",
                "Check passed: {0}", note),
            RetryAnnouncement = note => ArcLocalization.Text(
                localization, "arc.AgentLoop.RetryAnnouncement",
                "Check failed: {0}. Going round again", note),
            DoneSummary = (loops, calls) =>
            {
                if (loops == 1 && calls == 1)
                {
                    return ArcLocalization.Text(localization, "arc.AgentLoop.DoneSummaryOneOne",
                        "Finished in 1 loop with 1 tool call.", loops, calls);
                }
                if (loops == 1)
                {
                    return ArcLocalization.Text(localization, "arc.AgentLoop.DoneSummaryOneMany",
                        "Finished in 1 loop with {1} tool calls.", loops, calls);
                }
                if (calls == 1)
                {
                    return ArcLocalization.Text(localization, "arc.AgentLoop.DoneSummaryManyOne",
                        "Finished in {0} loops with 1 tool call.", loops, calls);
                }
                return ArcLocalization.Text(localization, "arc.AgentLoop.DoneSummaryManyMany",
                    "Finished in {0} loops with {1} tool calls.", loops, calls);
            },
            StoppedSummary = (loops, calls) =>
            {
                if (loops == 1 && calls == 1)
                {
                    return ArcLocalization.Text(localization, "arc.AgentLoop.StoppedSummaryOneOne",
                        "Stopped after 1 loop and 1 tool call: the last check did not pass.", loops, calls);
                }
                if (loops == 1)
                {
                    return ArcLocalization.Text(localization, "arc.AgentLoop.StoppedSummaryOneMany",
                        "Stopped after 1 loop and {1} tool calls: the last check did not pass.", loops, calls);
                }
                if (calls == 1)
                {
                    return ArcLocalization.Text(localization, "arc.AgentLoop.StoppedSummaryManyOne",
                        "Stopped after {0} loops and 1 tool call: the last check did not pass.", loops, calls);
                }
                return ArcLocalization.Text(localization, "arc.AgentLoop.StoppedSummaryManyMany",
                    "Stopped after {0} loops and {1} tool calls: the last check did not pass.", loops, calls);
            },
            FormatTokens = tokens =>
            {
                double value = Math.Max(0, tokens);
                if (value < 999.5)
                {
                    return ArcLocalization.Text(localization, "arc.AgentLoop.FormatTokensPlain", "{0}",
                        Math.Round(value).ToString("0", CultureInfo.InvariantCulture));
                }
                if (value < 999_950)
                {
                    return ArcLocalization.Text(localization, "arc.AgentLoop.FormatTokensThousands", "{0}K",
                        (value / 1000.0).ToString("0.0", CultureInfo.InvariantCulture));
                }
                return ArcLocalization.Text(localization, "arc.AgentLoop.FormatTokensMillions", "{0}M",
                    (value / 1_000_000.0).ToString("0.0", CultureInfo.InvariantCulture));
            },
        };
    }

    public string Gather { get; set; } = "Gather context";
    public string Act { get; set; } = "Take action";
    public string Verify { get; set; } = "Verify";

    public string Ready { get; set; } = "Ready";
    public string Running { get; set; } = "Running";
    public string Paused { get; set; } = "Paused";
    public string Done { get; set; } = "Done";
    public string Stopped { get; set; } = "Stopped";

    public Func<int, string> LoopCounter { get; set; } = static loop => $"Loop {loop}";
    public Func<int, string> DoneIn { get; set; } = static loops => loops == 1 ? "Done in 1 loop" : $"Done in {loops} loops";
    public Func<int, string> DoneInShort { get; set; } = static loops => loops == 1 ? "1 loop" : $"{loops} loops";
    public Func<int, string> StoppedAfter { get; set; } = static loops => loops == 1 ? "Stopped after 1 loop" : $"Stopped after {loops} loops";
    public Func<int, string> StoppedAfterShort { get; set; } = static loops => loops == 1 ? "1 loop" : $"{loops} loops";

    public string ChecksPlaceholder { get; set; } = "Checks land here";
    public string CallsPlaceholder { get; set; } = "Tool calls land here";
    public string LanePlaceholder { get; set; } = "Tool calls and checks land here";

    public string Context { get; set; } = "Context";
    public Func<string, string> Tokens { get; set; } = static count => $"{count} tokens";
    public string TokensUnit { get; set; } = "tokens";
    public string ContextPlaceholder { get; set; } = "Fills as the agent gathers context";
    public string ContextList { get; set; } = "Context blocks";

    public Func<string, string> Calling { get; set; } = static tool => $"Calling {tool}";
    public Func<string, string> Returned { get; set; } = static tool => $"{tool} returned:";
    public Func<string, string> Failed { get; set; } = static tool => $"{tool} failed:";

    public string CheckPassed { get; set; } = "Check passed";
    public string Retry { get; set; } = "Retry";
    public string Speed { get; set; } = "Speed";

    public Func<int, string, string> GatheredAnnouncement { get; set; } = static (loop, label) => $"Loop {loop}: added {label} to the context";
    public Func<string, string, string> CallingAnnouncement { get; set; } = static (tool, action) => $"Calling {tool}: {action}";
    public Func<string, string, string> ReturnedAnnouncement { get; set; } = static (tool, result) => $"{tool} returned: {result}";
    public Func<string, string, string> FailedAnnouncement { get; set; } = static (tool, result) => $"{tool} failed: {result}";
    public Func<string, string> PassedAnnouncement { get; set; } = static note => $"Check passed: {note}";
    public Func<string, string> RetryAnnouncement { get; set; } = static note => $"Check failed: {note}. Going round again";

    public Func<int, int, string> DoneSummary { get; set; } = static (loops, calls) =>
        $"Finished in {Count(loops, "loop")} with {Count(calls, "tool call")}.";

    public Func<int, int, string> StoppedSummary { get; set; } = static (loops, calls) =>
        $"Stopped after {Count(loops, "loop")} and {Count(calls, "tool call")}: the last check did not pass.";

    public Func<double, string> FormatTokens { get; set; } = FormatCompact;

    /// <summary>The default token format: "993", "1.0K", "15.8K", "1.2M".</summary>
    public static string FormatCompact(double tokens)
    {
        double value = Math.Max(0, tokens);
        if (value < 999.5)
        {
            return Math.Round(value).ToString("0", CultureInfo.InvariantCulture);
        }
        if (value < 999_950)
        {
            return (value / 1000.0).ToString("0.0", CultureInfo.InvariantCulture) + "K";
        }
        return (value / 1_000_000.0).ToString("0.0", CultureInfo.InvariantCulture) + "M";
    }

    private static string Count(int count, string noun) => count == 1 ? $"1 {noun}" : $"{count} {noun}s";
}

/// <summary>
/// The sample run an <see cref="AgentLoop"/> plays when given no iterations: an invented triage of a nightly export
/// missing rows across three loops (matching official <c>TKCode.Arc.AgentLoopDefaults</c> 1:1).
/// </summary>
public static class AgentLoopDefaults
{
    public const string Task = "Find out why the nightly export is missing rows, then tell the data team.";

    public const string Summary =
        "The export job timed out on the largest table. The batch size is fixed, ticket DATA-204 is open and the team knows.";

    public const string ModelName = "Nimbus Pro 3";

    public static AgentLoopModel CreateModel() => new(ModelName, ArcIcons.Sparkles);

    public static IReadOnlyList<AgentLoopIteration> CreateIterations()
    {
        var ticket = AgentLoopIcons.Ticket;
        var database = ArcIcons.Database;
        var chat = ArcIcons.MessageCircle;
        return
        [
            new AgentLoopIteration(
                new AgentLoopContext("Request from Lena", "Nightly export short on rows", 1400, AgentLoopIcons.MessageSquareText),
                [new AgentLoopCall("Tracker", "Open ticket #418", "Rows missing since Mar 3", AgentLoopCallStatus.Ok, ticket)],
                new AgentLoopCheck(false, "Cause not found yet")),
            new AgentLoopIteration(
                new AgentLoopContext("Ticket #418", "9 comments, opened Mar 3", 5800, ticket),
                [
                    new AgentLoopCall("Warehouse", "Count exported rows", "Query timed out after 30s", AgentLoopCallStatus.Error, database),
                    new AgentLoopCall("Warehouse", "Check last 7 days", "41,920 rows, one table short", AgentLoopCallStatus.Ok, database),
                ],
                new AgentLoopCheck(true, "Largest table times out")),
            new AgentLoopIteration(
                new AgentLoopContext("Query output", "41,920 exported rows", 8600, database),
                [
                    new AgentLoopCall("Tracker", "Update status", "DATA-204 now in progress", AgentLoopCallStatus.Ok, ticket),
                    new AgentLoopCall("Chat", "Post update", "Posted in #data-team", AgentLoopCallStatus.Ok, chat),
                ],
                new AgentLoopCheck(true, "Ticket and team updated")),
        ];
    }

    internal static SvgDocument ContextMark => AgentLoopIcons.MessageSquareText;
    internal static SvgDocument CallMark => ArcIcons.Wrench;
}

/// <summary>
/// Lucide glyphs required by <see cref="AgentLoop"/> and <c>Explainer</c> chrome that Core <see cref="ArcIcons"/>
/// does not ship (lucide-static 1.59.0, ISC).
/// </summary>
internal static class AgentLoopIcons
{
    private static readonly ConcurrentDictionary<string, SvgDocument> s_cache = new(StringComparer.Ordinal);

    private const string MessageSquareTextData =
        "M22 17a2 2 0 0 1-2 2H6.828a2 2 0 0 0-1.414.586l-2.202 2.202A.71.71 0 0 1 2 21.286V5a2 2 0 0 1 2-2h16a2 2 0 0 1 2 2z M7 11h10 M7 15h6 M7 7h8";

    private const string TicketData =
        "M2 9a3 3 0 0 1 0 6v2a2 2 0 0 0 2 2h16a2 2 0 0 0 2-2v-2a3 3 0 0 1 0-6V7a2 2 0 0 0-2-2H4a2 2 0 0 0-2 2Z M13 5v2 M13 17v2 M13 11v2";

    private const string WorkflowData =
        "M5 3h4a2 2 0 0 1 2 2v4a2 2 0 0 1 -2 2h-4a2 2 0 0 1 -2 -2v-4a2 2 0 0 1 2 -2z M7 11v4a2 2 0 0 0 2 2h4 " +
        "M15 13h4a2 2 0 0 1 2 2v4a2 2 0 0 1 -2 2h-4a2 2 0 0 1 -2 -2v-4a2 2 0 0 1 2 -2z";

    private const string CircleStopData =
        "M2 12a10 10 0 1 0 20 0a10 10 0 1 0 -20 0z M10 9h4a1 1 0 0 1 1 1v4a1 1 0 0 1 -1 1h-4a1 1 0 0 1 -1 -1v-4a1 1 0 0 1 1 -1z";

    private const string StepForwardData =
        "M10.029 4.285A2 2 0 0 0 7 6v12a2 2 0 0 0 3.029 1.715l9.997-5.998a2 2 0 0 0 .003-3.432z M3 4v16";

    private const string CircleDashedData =
        "M10.1 2.182a10 10 0 0 1 3.8 0 M13.9 21.818a10 10 0 0 1-3.8 0 M17.609 3.721a10 10 0 0 1 2.69 2.7 " +
        "M2.182 13.9a10 10 0 0 1 0-3.8 M20.279 17.609a10 10 0 0 1-2.7 2.69 M21.818 10.1a10 10 0 0 1 0 3.8 " +
        "M3.721 6.391a10 10 0 0 1 2.7-2.69 M6.391 20.279a10 10 0 0 1-2.69-2.7";

    public static SvgDocument MessageSquareText => Get("message-square-text", MessageSquareTextData);
    public static SvgDocument Ticket => Get("ticket", TicketData);
    public static SvgDocument Workflow => Get("workflow", WorkflowData);
    public static SvgDocument CircleStop => Get("circle-stop", CircleStopData);
    public static SvgDocument StepForward => Get("step-forward", StepForwardData);
    public static SvgDocument CircleDashed => Get("circle-dashed", CircleDashedData);

    private static SvgDocument Get(string name, string pathData) => s_cache.GetOrAdd(name, _ =>
    {
        string xml = $"<svg xmlns=\"http://www.w3.org/2000/svg\" viewBox=\"0 0 24 24\" fill=\"none\" stroke=\"currentColor\" stroke-width=\"2\" stroke-linecap=\"round\" stroke-linejoin=\"round\"><path d=\"{pathData}\"/></svg>";
        return SvgDocument.Parse(xml);
    });
}
