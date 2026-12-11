using System;
using System.Globalization;

namespace AwA.Arc.Special.Ai;

/// <summary>
/// Every visible word and screen-reader string <see cref="SmartFormFill"/> displays or announces,
/// matching official <c>TKCode.Arc.SmartFormFillLabels</c> 1:1.
/// </summary>
public sealed class SmartFormFillLabels
{
    /// <summary>The English defaults.</summary>
    public static SmartFormFillLabels Default { get; } = new();

    /// <summary>The heading of the paste well.</summary>
    public string PasteHeading { get; init; } = "Paste text";

    /// <summary>The hint in the empty paste area.</summary>
    public string PastePlaceholder { get; init; } = "Paste an email signature, a forwarded message or notes";

    /// <summary>The accessible name of the paste area and of the pasted text view.</summary>
    public string PastedText { get; init; } = "Pasted text";

    /// <summary>The model chip beside the paste well: "Read by" and the name (empty without one).</summary>
    public Func<string, string> ReadBy { get; init; } =
        model => string.IsNullOrWhiteSpace(model) ? string.Empty : "Read by " + model;

    /// <summary>The button that pastes the next sample.</summary>
    public string TrySample { get; init; } = "Try sample";

    /// <summary>The accessible name of Try sample, from the sample's label: "Try sample: Email signature".</summary>
    public Func<string, string> TrySampleNamed { get; init; } =
        sample => "Try sample: " + sample;

    /// <summary>The button that reads the text.</summary>
    public string Fill { get; init; } = "Fill";

    /// <summary>The button that stops a read.</summary>
    public string Stop { get; init; } = "Stop";

    /// <summary>The button that returns from the pasted text view to the paste area.</summary>
    public string EditText { get; init; } = "Edit text";

    /// <summary>The Undo button.</summary>
    public string Undo { get; init; } = "Undo";

    /// <summary>The Reset button.</summary>
    public string Reset { get; init; } = "Reset";

    /// <summary>The badge of a field that asks for review.</summary>
    public string Review { get; init; } = "Review";

    /// <summary>The badge of a field the user confirmed.</summary>
    public string Checked { get; init; } = "Checked";

    /// <summary>The badge of a filled field the user changed.</summary>
    public string Edited { get; init; } = "Edited";

    /// <summary>The badge of a confident field, from the confidence 0 to 1: "94%".</summary>
    public Func<double, string> Confidence { get; init; } =
        confidence => Math.Round(Math.Clamp(confidence, 0.0, 1.0) * 100.0).ToString(CultureInfo.InvariantCulture) + "%";

    /// <summary>The accessible name of a field's check button: "Mark Phone as checked".</summary>
    public Func<string, string> CheckField { get; init; } =
        field => "Mark " + field + " as checked";

    /// <summary>The accessible name of a field's clear button: "Clear Phone".</summary>
    public Func<string, string> ClearField { get; init; } =
        field => "Clear " + field;

    /// <summary>The input's description for a confident field: "Filled by AI, 94% confident".</summary>
    public Func<double, string> ConfidenceDescription { get; init; } =
        confidence => "Filled by AI, " + Math.Round(Math.Clamp(confidence, 0.0, 1.0) * 100.0).ToString(CultureInfo.InvariantCulture) + "% confident";

    /// <summary>The input's description for a field that needs review.</summary>
    public Func<double, string, string> ReviewDescription { get; init; } = (confidence, note) =>
        "Needs review, " + Math.Round(Math.Clamp(confidence, 0.0, 1.0) * 100.0).ToString(CultureInfo.InvariantCulture) + "% confident"
        + (string.IsNullOrEmpty(note) ? string.Empty : ". " + note);

    /// <summary>The note under a field that needs review when the reader gave no reason.</summary>
    public string ReviewNote { get; init; } = "Low confidence. Check this value.";

    /// <summary>The status before anything was read.</summary>
    public string Ready { get; init; } = "Paste text and AI fills the form";

    /// <summary>The status while reading: "Reading with Claude Sonnet 4", or "Reading" without a model name.</summary>
    public Func<string, string> Reading { get; init; } =
        model => string.IsNullOrWhiteSpace(model) ? "Reading" : "Reading with " + model;

    /// <summary>The status while values flow in.</summary>
    public string Filling { get; init; } = "Filling the form";

    /// <summary>The status after a read: "Filled 6 fields, 1 to review".</summary>
    public Func<int, int, string> Filled { get; init; } = (filled, review) =>
        FormattableString.Invariant($"Filled {filled} {(filled == 1 ? "field" : "fields")}")
        + (review > 0 ? FormattableString.Invariant($", {review} to review") : string.Empty);

    /// <summary>The status once every field that asked for review was checked or edited.</summary>
    public string AllChecked { get; init; } = "All fields checked";

    /// <summary>The status when a field was checked and others still ask for review.</summary>
    public Func<string, int, string> CheckedField { get; init; } = (field, left) =>
        FormattableString.Invariant($"{field} checked, {left} left to review");

    /// <summary>The status when a read found nothing.</summary>
    public string NothingFound { get; init; } = "No contact details found in the text";

    /// <summary>The status after Stop or Escape during a read.</summary>
    public string Stopped { get; init; } = "Stopped. Nothing changed.";

    /// <summary>The status when the read failed.</summary>
    public string ReadFailed { get; init; } = "Couldn't read the text. Try again.";

    /// <summary>The status after Undo.</summary>
    public string Undone { get; init; } = "Restored the previous values";

    /// <summary>The status when Save is pressed while fields still need review.</summary>
    public Func<int, string> SaveBlocked { get; init; } = review =>
        FormattableString.Invariant($"Check {review} {(review == 1 ? "field" : "fields")} before saving");

    /// <summary>The status while saving.</summary>
    public string Saving { get; init; } = "Saving";

    /// <summary>The status after a save.</summary>
    public string Saved { get; init; } = "Contact saved";

    /// <summary>The status when the save failed.</summary>
    public string SaveFailed { get; init; } = "Couldn't save. Try again.";

    /// <summary>Appended to the live announcement when the built-in simulated reader ran.</summary>
    public string Simulated { get; init; } = "Simulated";
}
