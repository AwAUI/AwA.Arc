using System;

namespace AwA.Arc.Special;

/// <summary>
/// The words an <see cref="UndoToast"/> gives assistive technology and confirmation feedback, in English by default.
/// Replace the whole object to translate or reword them. Mirrors <c>TKCode.Arc.UndoToastLabels</c>.
/// </summary>
public sealed class UndoToastLabels
{
    /// <summary>The English defaults.</summary>
    public static UndoToastLabels Default { get; } = new();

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
