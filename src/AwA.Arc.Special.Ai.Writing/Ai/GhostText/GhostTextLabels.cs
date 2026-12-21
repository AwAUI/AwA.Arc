using System;
using AwAUI.Localization;

namespace AwA.Arc.Special.Ai;

/// <summary>
/// Every word a <see cref="GhostText"/> shows or announces, in English by default: the chip in each state,
/// the key hints, the keys description read with the field, and polite announcements.
/// 1:1 port of official <c>TKCode.Arc.GhostTextLabels</c>.
/// </summary>
public sealed class GhostTextLabels
{
    /// <summary>The English defaults.</summary>
    public static GhostTextLabels Default { get; } = new();

    /// <summary>Creates labels whose defaults are resolved from the active localization catalogs.</summary>
    public static GhostTextLabels FromLocalization(LocalizationManager localization)
    {
        ArgumentNullException.ThrowIfNull(localization);
        return ArcLocalization.GetLabels(localization, static l => CreateLocalized(l));
    }

    internal static GhostTextLabels ResolveCached(LocalizationManager localization)
    {
        ArgumentNullException.ThrowIfNull(localization);
        return ArcLocalization.GetLabels(localization, static l => CreateLocalized(l));
    }

    private static GhostTextLabels CreateLocalized(LocalizationManager localization)
    {
        ArgumentNullException.ThrowIfNull(localization);
        _ = localization.Culture;
        _ = localization.Version.Value;
        var d = Default;
        return new GhostTextLabels
        {
            DefaultModelName = ArcLocalization.Text(localization, "arc.GhostText.DefaultModelName", d.DefaultModelName),
            Thinking = ArcLocalization.Text(localization, "arc.GhostText.Thinking", d.Thinking),
            ToAccept = ArcLocalization.Text(localization, "arc.GhostText.ToAccept", d.ToAccept),
            TapToAccept = ArcLocalization.Text(localization, "arc.GhostText.TapToAccept", d.TapToAccept),
            Accepted = ArcLocalization.Text(localization, "arc.GhostText.Accepted", d.Accepted),
            NoSuggestion = ArcLocalization.Text(localization, "arc.GhostText.NoSuggestion", d.NoSuggestion),
            Retry = ArcLocalization.Text(localization, "arc.GhostText.Retry", d.Retry),
            TabKey = ArcLocalization.Text(localization, "arc.GhostText.TabKey", d.TabKey),
            EscapeKey = ArcLocalization.Text(localization, "arc.GhostText.EscapeKey", d.EscapeKey),
            MacWordModifier = ArcLocalization.Text(localization, "arc.GhostText.MacWordModifier", d.MacWordModifier),
            WordModifier = ArcLocalization.Text(localization, "arc.GhostText.WordModifier", d.WordModifier),
            WordHint = ArcLocalization.Text(localization, "arc.GhostText.WordHint", d.WordHint),
            DismissHint = ArcLocalization.Text(localization, "arc.GhostText.DismissHint", d.DismissHint),
            NextKey = ArcLocalization.Text(localization, "arc.GhostText.NextKey", d.NextKey),
            NextHint = ArcLocalization.Text(localization, "arc.GhostText.NextHint", d.NextHint),
            AcceptSuggestion = ArcLocalization.Text(localization, "arc.GhostText.AcceptSuggestion", d.AcceptSuggestion),
            RetrySuggestion = ArcLocalization.Text(localization, "arc.GhostText.RetrySuggestion", d.RetrySuggestion),
            ModelChip = model => ArcLocalization.Text(localization, "arc.GhostText.ModelChip", "Suggestions by {0}", model),
            KeysDescription = ArcLocalization.Text(localization, "arc.GhostText.KeysDescription", d.KeysDescription),
            SuggestionAnnouncement = suggestion => ArcLocalization.Text(localization, "arc.GhostText.SuggestionAnnouncement", "Suggestion: {0}. Press Tab to accept.", suggestion),
            AcceptedAnnouncement = ArcLocalization.Text(localization, "arc.GhostText.AcceptedAnnouncement", d.AcceptedAnnouncement),
            DismissedAnnouncement = ArcLocalization.Text(localization, "arc.GhostText.DismissedAnnouncement", d.DismissedAnnouncement),
            ErrorAnnouncement = ArcLocalization.Text(localization, "arc.GhostText.ErrorAnnouncement", d.ErrorAnnouncement),
        };
    }

    /// <summary>The model name the idle chip shows when no model name is set.</summary>
    public string DefaultModelName { get; init; } = "Autocomplete";

    /// <summary>The chip while a request waits for its first words (it shimmers).</summary>
    public string Thinking { get; init; } = "Thinking";

    /// <summary>The words after the Tab key cap when a suggestion is ready ("Tab to accept").</summary>
    public string ToAccept { get; init; } = "to accept";

    /// <summary>The ready chip on touch screens, where there is no Tab key.</summary>
    public string TapToAccept { get; init; } = "Tap to accept";

    /// <summary>The chip right after a suggestion was accepted.</summary>
    public string Accepted { get; init; } = "Accepted";

    /// <summary>The chip when the suggest function failed.</summary>
    public string NoSuggestion { get; init; } = "No suggestion";

    /// <summary>The action in the failed chip.</summary>
    public string Retry { get; init; } = "Retry";

    /// <summary>The Tab key cap.</summary>
    public string TabKey { get; init; } = "Tab";

    /// <summary>The Escape key cap.</summary>
    public string EscapeKey { get; init; } = "Esc";

    /// <summary>The modifier of the word key cap on macOS.</summary>
    public string MacWordModifier { get; init; } = "⌘";

    /// <summary>The modifier of the word key cap on other systems.</summary>
    public string WordModifier { get; init; } = "Ctrl";

    /// <summary>The words after the word key cap ("⌘ → word").</summary>
    public string WordHint { get; init; } = "word";

    /// <summary>The words after the Escape key cap ("Esc dismiss").</summary>
    public string DismissHint { get; init; } = "dismiss";

    /// <summary>The candidate-cycle key cap shown when multiple candidates are available.</summary>
    public string NextKey { get; init; } = "Alt+]";

    /// <summary>The words after the candidate-cycle key cap.</summary>
    public string NextHint { get; init; } = "next";

    /// <summary>The chip's accessible name while a suggestion is ready.</summary>
    public string AcceptSuggestion { get; init; } = "Accept suggestion";

    /// <summary>The chip's accessible name when the request failed.</summary>
    public string RetrySuggestion { get; init; } = "Retry suggestion";

    /// <summary>The chip's accessible name otherwise; the argument is the model's name.</summary>
    public Func<string, string> ModelChip { get; init; } = static model => $"Suggestions by {model}";

    /// <summary>The field's description of the keys, read by screen readers.</summary>
    public string KeysDescription { get; init; } =
        "Suggestions appear after the text as you type. Press Tab to accept, Command or Control plus Right Arrow to accept one word, Alt plus Right Bracket for next suggestion, Escape to dismiss.";

    /// <summary>The announcement of a finished suggestion; the argument is its text.</summary>
    public Func<string, string> SuggestionAnnouncement { get; init; } =
        static suggestion => $"Suggestion: {suggestion}. Press Tab to accept.";

    /// <summary>The announcement after Tab or a tap on the chip.</summary>
    public string AcceptedAnnouncement { get; init; } = "Suggestion accepted";

    /// <summary>The announcement after Escape.</summary>
    public string DismissedAnnouncement { get; init; } = "Suggestion dismissed";

    /// <summary>The announcement when the suggest function failed.</summary>
    public string ErrorAnnouncement { get; init; } = "Couldn't get a suggestion";
}
