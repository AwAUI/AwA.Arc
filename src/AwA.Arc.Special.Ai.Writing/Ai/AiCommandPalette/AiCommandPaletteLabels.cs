using System;
using AwAUI.Localization;

namespace AwA.Arc.Special.Ai;

/// <summary>
/// Every user-facing string <see cref="AiCommandPalette"/> displays or announces, matching official
/// <c>TKCode.Arc.AiCommandPaletteLabels</c> 1:1. Replace the object to localize or customize copy.
/// </summary>
public sealed class AiCommandPaletteLabels
{
    /// <summary>The English defaults.</summary>
    public static AiCommandPaletteLabels Default { get; } = new();

    /// <summary>Creates labels whose defaults are resolved from the active localization catalogs.</summary>
    public static AiCommandPaletteLabels FromLocalization(LocalizationManager localization)
    {
        ArgumentNullException.ThrowIfNull(localization);
        return ArcLocalization.GetLabels(localization, static l => CreateLocalized(l));
    }

    internal static AiCommandPaletteLabels ResolveCached(LocalizationManager localization)
    {
        ArgumentNullException.ThrowIfNull(localization);
        return ArcLocalization.GetLabels(localization, static l => CreateLocalized(l));
    }

    private static AiCommandPaletteLabels CreateLocalized(LocalizationManager localization)
    {
        ArgumentNullException.ThrowIfNull(localization);
        _ = localization.Culture;
        _ = localization.Version.Value;
        var d = Default;
        return new AiCommandPaletteLabels
        {
            PaletteName = ArcLocalization.Text(localization, "arc.AiCommandPalette.PaletteName", d.PaletteName),
            SearchPlaceholder = ArcLocalization.Text(localization, "arc.AiCommandPalette.SearchPlaceholder", d.SearchPlaceholder),
            AskPlaceholder = ArcLocalization.Text(localization, "arc.AiCommandPalette.AskPlaceholder", d.AskPlaceholder),
            SearchMode = ArcLocalization.Text(localization, "arc.AiCommandPalette.SearchMode", d.SearchMode),
            AskMode = ArcLocalization.Text(localization, "arc.AiCommandPalette.AskMode", d.AskMode),
            AskAbout = query => ArcLocalization.Text(localization, "arc.AiCommandPalette.AskAbout", "Ask AI about “{0}”", query),
            AskGroup = ArcLocalization.Text(localization, "arc.AiCommandPalette.AskGroup", d.AskGroup),
            DefaultGroup = ArcLocalization.Text(localization, "arc.AiCommandPalette.DefaultGroup", d.DefaultGroup),
            NoResults = query => ArcLocalization.Text(localization, "arc.AiCommandPalette.NoResults", "No pages or actions match “{0}”", query),
            SuggestedQuestions = ArcLocalization.Text(localization, "arc.AiCommandPalette.SuggestedQuestions", d.SuggestedQuestions),
            Thinking = ArcLocalization.Text(localization, "arc.AiCommandPalette.Thinking", d.Thinking),
            SuggestedActions = ArcLocalization.Text(localization, "arc.AiCommandPalette.SuggestedActions", d.SuggestedActions),
            AnswerFailed = ArcLocalization.Text(localization, "arc.AiCommandPalette.AnswerFailed", d.AnswerFailed),
            Retry = ArcLocalization.Text(localization, "arc.AiCommandPalette.Retry", d.Retry),
            Running = label => ArcLocalization.Text(localization, "arc.AiCommandPalette.Running", "{0}…", label),
            Done = ArcLocalization.Text(localization, "arc.AiCommandPalette.Done", d.Done),
            ActionFailed = ArcLocalization.Text(localization, "arc.AiCommandPalette.ActionFailed", d.ActionFailed),
            Simulated = ArcLocalization.Text(localization, "arc.AiCommandPalette.Simulated", d.Simulated),
            SourceName = (number, title) => ArcLocalization.Text(localization, "arc.AiCommandPalette.SourceName", "Source {0}: {1}", number, title),
            AnsweredBy = model => ArcLocalization.Text(localization, "arc.AiCommandPalette.AnsweredBy", "Answered by {0}", model),
            Asking = question => ArcLocalization.Text(localization, "arc.AiCommandPalette.Asking", "Asking: {0}", question),
            Copy = ArcLocalization.Text(localization, "arc.AiCommandPalette.Copy", d.Copy),
            Copied = ArcLocalization.Text(localization, "arc.AiCommandPalette.Copied", d.Copied),
            Regenerate = ArcLocalization.Text(localization, "arc.AiCommandPalette.Regenerate", d.Regenerate),
            HintNavigate = ArcLocalization.Text(localization, "arc.AiCommandPalette.HintNavigate", d.HintNavigate),
            HintOpen = ArcLocalization.Text(localization, "arc.AiCommandPalette.HintOpen", d.HintOpen),
            HintAsk = ArcLocalization.Text(localization, "arc.AiCommandPalette.HintAsk", d.HintAsk),
            HintRun = ArcLocalization.Text(localization, "arc.AiCommandPalette.HintRun", d.HintRun),
            HintRetry = ArcLocalization.Text(localization, "arc.AiCommandPalette.HintRetry", d.HintRetry),
            HintAskAi = ArcLocalization.Text(localization, "arc.AiCommandPalette.HintAskAi", d.HintAskAi),
            HintSearch = ArcLocalization.Text(localization, "arc.AiCommandPalette.HintSearch", d.HintSearch),
            HintBack = ArcLocalization.Text(localization, "arc.AiCommandPalette.HintBack", d.HintBack),
            HintClear = ArcLocalization.Text(localization, "arc.AiCommandPalette.HintClear", d.HintClear),
            HintClose = ArcLocalization.Text(localization, "arc.AiCommandPalette.HintClose", d.HintClose),
        };
    }

    /// <summary>The accessible name of the palette.</summary>
    public string PaletteName { get; init; } = "Command palette";

    /// <summary>The input placeholder in Search mode.</summary>
    public string SearchPlaceholder { get; init; } = "Search pages and actions";

    /// <summary>The input placeholder in Ask AI mode.</summary>
    public string AskPlaceholder { get; init; } = "Ask anything about your workspace";

    /// <summary>The Search half of the mode toggle.</summary>
    public string SearchMode { get; init; } = "Search";

    /// <summary>The Ask AI half of the mode toggle.</summary>
    public string AskMode { get; init; } = "Ask AI";

    /// <summary>The fallback row that asks the model about the query: "Ask AI about “billing”".</summary>
    public Func<string, string> AskAbout { get; init; } = static query => "Ask AI about “" + query + "”";

    /// <summary>The section heading over the row that asks the model.</summary>
    public string AskGroup { get; init; } = "Ask AI";

    /// <summary>The heading of rows that have no group.</summary>
    public string DefaultGroup { get; init; } = "Results";

    /// <summary>The line shown when nothing matches the query.</summary>
    public Func<string, string> NoResults { get; init; } = static query => "No pages or actions match “" + query + "”";

    /// <summary>The heading over the suggested questions.</summary>
    public string SuggestedQuestions { get; init; } = "Suggested questions";

    /// <summary>The status while the model works, before any text arrives.</summary>
    public string Thinking { get; init; } = "Searching your workspace";

    /// <summary>The heading over the suggested actions under an answer.</summary>
    public string SuggestedActions { get; init; } = "Suggested actions";

    /// <summary>The title line of an answer that failed.</summary>
    public string AnswerFailed { get; init; } = "Couldn’t get an answer";

    /// <summary>The row that asks the failed question again.</summary>
    public string Retry { get; init; } = "Try again";

    /// <summary>An action's label while it runs, from its label: "Create issue in Linear…".</summary>
    public Func<string, string> Running { get; init; } = static label => label + "…";

    /// <summary>An action's label once done when it returned nothing.</summary>
    public string Done { get; init; } = "Done";

    /// <summary>An action's label after a failure.</summary>
    public string ActionFailed { get; init; } = "Failed. Press Enter to retry";

    /// <summary>What a simulated action reports as meta once done: nothing was sent.</summary>
    public string Simulated { get; init; } = "Simulated, nothing was sent";

    /// <summary>Accessible name of a citation or chip: "Source 2: billing-api #1893".</summary>
    public Func<int, string, string> SourceName { get; init; } = static (number, title) => "Source " + number + ": " + title;

    /// <summary>Accessible name of the model: "Answered by Claude Sonnet".</summary>
    public Func<string, string> AnsweredBy { get; init; } = static model => "Answered by " + model;

    /// <summary>Announcement when a question is asked.</summary>
    public Func<string, string> Asking { get; init; } = static question => "Asking: " + question;

    /// <summary>Copy answer button tooltip/label.</summary>
    public string Copy { get; init; } = "Copy";

    /// <summary>Copied confirmation label.</summary>
    public string Copied { get; init; } = "Copied";

    /// <summary>Regenerate answer button tooltip/label.</summary>
    public string Regenerate { get; init; } = "Regenerate";

    /// <summary>Footer hint for the arrow keys.</summary>
    public string HintNavigate { get; init; } = "Navigate";

    /// <summary>Footer hint for Enter on a page or action.</summary>
    public string HintOpen { get; init; } = "Open";

    /// <summary>Footer hint for Enter on a question.</summary>
    public string HintAsk { get; init; } = "Ask";

    /// <summary>Footer hint for Enter on a suggested action.</summary>
    public string HintRun { get; init; } = "Run";

    /// <summary>Footer hint for Enter on a failed answer or action.</summary>
    public string HintRetry { get; init; } = "Retry";

    /// <summary>Footer hint for Tab in Search mode.</summary>
    public string HintAskAi { get; init; } = "Ask AI";

    /// <summary>Footer hint for Tab in an empty Ask AI.</summary>
    public string HintSearch { get; init; } = "Search";

    /// <summary>Footer hint for Escape in Ask AI.</summary>
    public string HintBack { get; init; } = "Back";

    /// <summary>Footer hint for Escape in Search with a query.</summary>
    public string HintClear { get; init; } = "Clear";

    /// <summary>Footer hint for Escape in an empty Search.</summary>
    public string HintClose { get; init; } = "Close";
}
