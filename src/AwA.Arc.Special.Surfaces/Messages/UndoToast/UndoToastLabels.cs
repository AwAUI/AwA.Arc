using System;
using AwAUI.Localization;

namespace AwA.Arc.Special;

/// <summary>
/// The words an <see cref="UndoToast"/> gives assistive technology and confirmation feedback, in English by default.
/// Replace the whole object to translate or reword them. Mirrors <c>TKCode.Arc.UndoToastLabels</c>.
/// </summary>
public sealed class UndoToastLabels
{
    /// <summary>The English defaults.</summary>
    public static UndoToastLabels Default { get; } = new();

    /// <summary>Creates labels whose defaults are resolved from the active localization catalogs.</summary>
    public static UndoToastLabels FromLocalization(LocalizationManager localization)
    {
        ArgumentNullException.ThrowIfNull(localization);
        return ArcLocalization.GetLabels(localization, static l => CreateLocalized(l));
    }

    internal static UndoToastLabels ResolveCached(LocalizationManager localization)
    {
        ArgumentNullException.ThrowIfNull(localization);
        return ArcLocalization.GetLabels(localization, static l => CreateLocalized(l));
    }

    private static UndoToastLabels CreateLocalized(LocalizationManager localization)
    {
        ArgumentNullException.ThrowIfNull(localization);
        _ = localization.Culture;
        _ = localization.Version.Value;
        var d = Default;
        return new UndoToastLabels
        {
            Dismiss = ArcLocalization.Text(localization, "arc.UndoToast.Dismiss", d.Dismiss),
            UndoName = (undo, message) => string.IsNullOrEmpty(message)
                ? undo
                : ArcLocalization.Text(localization, "arc.UndoToast.UndoName", "{0}: {1}", undo, message),
            ShortcutHint = gesture => ArcLocalization.Text(
                localization, "arc.UndoToast.ShortcutHint", "Press {0} to undo", gesture),
            Restored = ArcLocalization.Text(localization, "arc.UndoToast.Restored", d.Restored),
        };
    }

    /// <summary>The dismiss button's accessible name.</summary>
    public string Dismiss { get; init; } = "Dismiss";

    /// <summary>The undo button's accessible name, from its label and the message: "Undo: Conversation archived".</summary>
    public Func<string, string, string> UndoName { get; init; } = static (undo, message) =>
        string.IsNullOrEmpty(message) ? undo : undo + ": " + message;

    /// <summary>The toast's shortcut help text: "Press Ctrl+Z to undo" or "Press ⌘Z to undo".</summary>
    public Func<string, string> ShortcutHint { get; init; } = static gesture => "Press " + gesture + " to undo";

    /// <summary>Confirmation label shown briefly when the action is undone and confirmation morph is enabled.</summary>
    public string Restored { get; init; } = "Restored";
}
