using AwA.Arc.Editor;
using AwA.Arc.Editor.Cursor;

namespace AwA.Arc;

public enum CodeEditorCursorChangeReason
{
    NotSet = 0,
    ContentFlush = 1,
    RecoverFromMarkers = 2,
    Explicit = 3,
    Paste = 4,
    Undo = 5,
    Redo = 6,
}

public sealed class CodeEditorCursorPositionChangedEventArgs : EventArgs
{
    internal CodeEditorCursorPositionChangedEventArgs(TextPosition position, IReadOnlyList<TextPosition> secondaryPositions, string source, CodeEditorCursorChangeReason reason)
    {
        Position = position;
        SecondaryPositions = secondaryPositions;
        Source = source;
        Reason = reason;
    }

    public TextPosition Position { get; }
    public IReadOnlyList<TextPosition> SecondaryPositions { get; }
    public string Source { get; }
    public CodeEditorCursorChangeReason Reason { get; }

    internal static CodeEditorCursorChangeReason Convert(CursorChangeReason reason) => (CodeEditorCursorChangeReason)(int)reason;
}

public sealed class CodeEditorCursorSelectionChangedEventArgs : EventArgs
{
    internal CodeEditorCursorSelectionChangedEventArgs(
        TextSelection selection,
        IReadOnlyList<TextSelection> secondarySelections,
        IReadOnlyList<TextSelection>? oldSelections,
        string source,
        CodeEditorCursorChangeReason reason)
    {
        Selection = selection;
        SecondarySelections = secondarySelections;
        OldSelections = oldSelections;
        Source = source;
        Reason = reason;
    }

    public TextSelection Selection { get; }
    public IReadOnlyList<TextSelection> SecondarySelections { get; }
    public IReadOnlyList<TextSelection>? OldSelections { get; }
    public string Source { get; }
    public CodeEditorCursorChangeReason Reason { get; }
}
