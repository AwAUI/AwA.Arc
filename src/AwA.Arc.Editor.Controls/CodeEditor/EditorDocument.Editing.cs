using AwA.Arc.Editor;
using AwA.Arc.Editor.Model;
using AwA.Arc.Editor.Platform;

namespace AwA.Arc;

/// <summary>
/// A single 1-based UTF-16 edit against an <see cref="EditorDocument"/> snapshot.
/// Raw start and end coordinates are preserved without auto-swapping so inverted ranges are rejected.
/// </summary>
public readonly record struct EditorDocumentEdit(
    int StartLineNumber,
    int StartColumn,
    int EndLineNumber,
    int EndColumn,
    string Text,
    bool ForceMoveMarkers = false)
{
    public EditorDocumentEdit(TextRange range, string text, bool forceMoveMarkers = false)
        : this(range.StartLineNumber, range.StartColumn, range.EndLineNumber, range.EndColumn, text, forceMoveMarkers)
    {
    }

    public EditorDocumentEdit(TextPosition start, TextPosition end, string text, bool forceMoveMarkers = false)
        : this(start.LineNumber, start.Column, end.LineNumber, end.Column, text, forceMoveMarkers)
    {
    }

    public TextPosition Start => new(StartLineNumber, StartColumn);
    public TextPosition End => new(EndLineNumber, EndColumn);
    public bool IsOrdered => StartLineNumber < EndLineNumber || (StartLineNumber == EndLineNumber && StartColumn <= EndColumn);
    public bool IsEmptyRange => StartLineNumber == EndLineNumber && StartColumn == EndColumn;
}

/// <summary>Version-guarded batch edit transaction targeting a single <see cref="EditorDocument"/>.</summary>
public sealed record EditorDocumentEditBatch(int ExpectedVersion, IReadOnlyList<EditorDocumentEdit> Edits)
{
    public bool UndoStopBefore { get; init; } = true;
    public bool UndoStopAfter { get; init; } = true;
    public EndOfLineSequence? SetEndOfLine { get; init; }
    public string? Source { get; init; }
    public string? UndoGroupId { get; init; }
}

public enum EditorDocumentEditFailureReason
{
    None = 0,
    Disposed = 1,
    ReadOnly = 2,
    VersionMismatch = 3,
    InvalidRange = 4,
    SurrogatePairBoundary = 5,
    OverlappingRanges = 6,
    InvalidText = 7,
    InvalidEndOfLine = 8,
}

public sealed record EditorDocumentEditValidation(
    bool IsValid,
    EditorDocumentEditFailureReason FailureReason,
    string? Message,
    int ExpectedVersion,
    int CurrentVersion,
    int? FailedEditIndex = null)
{
    internal static EditorDocumentEditValidation Valid(int version) =>
        new(true, EditorDocumentEditFailureReason.None, null, version, version);

    internal static EditorDocumentEditValidation Invalid(
        EditorDocumentEditFailureReason reason,
        string message,
        int expectedVersion,
        int currentVersion,
        int? failedEditIndex = null) =>
        new(false, reason, message, expectedVersion, currentVersion, failedEditIndex);
}

public sealed record EditorDocumentEditResult(
    bool Applied,
    bool Changed,
    EditorDocumentEditFailureReason FailureReason,
    string? Message,
    int ExpectedVersion,
    int VersionBefore,
    int VersionAfter,
    int AlternativeVersionAfter,
    int? FailedEditIndex = null)
{
    internal static EditorDocumentEditResult Succeeded(
        bool changed,
        int expectedVersion,
        int versionBefore,
        int versionAfter,
        int alternativeVersionAfter) =>
        new(true, changed, EditorDocumentEditFailureReason.None, null, expectedVersion, versionBefore, versionAfter, alternativeVersionAfter);

    internal static EditorDocumentEditResult Rejected(
        EditorDocumentEditFailureReason reason,
        string message,
        int expectedVersion,
        int currentVersion,
        int alternativeVersion,
        int? failedEditIndex = null) =>
        new(false, false, reason, message, expectedVersion, currentVersion, currentVersion, alternativeVersion, failedEditIndex);
}

/// <summary>One incremental content change in pre-edit 1-based line/column and 0-based UTF-16 offset coordinates.</summary>
public readonly record struct EditorDocumentContentChange(
    TextRange Range,
    int RangeOffset,
    int RangeLength,
    string Text);

/// <summary>Incremental notification emitted once per transaction, undo, or redo on <see cref="EditorDocument"/>.</summary>
public sealed record EditorDocumentContentChangedEvent(
    Uri Resource,
    int Version,
    int AlternativeVersion,
    string EndOfLine,
    IReadOnlyList<EditorDocumentContentChange> Changes,
    bool IsUndoing,
    bool IsRedoing,
    bool IsFlush,
    bool IsEolChange,
    string? Source);

public sealed partial class EditorDocument
{
    private int deferredNotificationDepth;
    private List<ModelContentChangedEvent>? deferredEvents;
    private bool? deferredForceUndoing;
    private bool? deferredForceRedoing;

    public bool TryGetOffsetAt(TextPosition position, out int offset)
    {
        EnsureOpen();
        if (!IsValidStrictPosition(position, out _))
        {
            offset = -1;
            return false;
        }

        offset = Model.GetOffsetAt(position);
        return true;
    }

    public int GetOffsetAt(TextPosition position)
    {
        EnsureOpen();
        if (!IsValidStrictPosition(position, out var reason))
        {
            throw new ArgumentOutOfRangeException(
                nameof(position),
                position,
                reason == EditorDocumentEditFailureReason.SurrogatePairBoundary
                    ? $"Position {position} splits a UTF-16 surrogate pair."
                    : $"Position {position} is out of document bounds.");
        }

        return Model.GetOffsetAt(position);
    }

    public bool TryGetPositionAt(int offset, out TextPosition position)
    {
        EnsureOpen();
        if (offset < 0 || offset > Model.GetValueLength())
        {
            position = default;
            return false;
        }

        var candidate = Model.GetPositionAt(offset);
        // Reject offsets that land between '\r' and '\n' in a CRLF sequence.
        if (Model.GetOffsetAt(candidate) != offset)
        {
            position = default;
            return false;
        }

        if (IsInsideSurrogatePair(Model.GetLineContentSpan(candidate.LineNumber), candidate.Column))
        {
            position = default;
            return false;
        }

        position = candidate;
        return true;
    }

    public TextPosition GetPositionAt(int offset)
    {
        if (!TryGetPositionAt(offset, out var position))
        {
            throw new ArgumentOutOfRangeException(
                nameof(offset),
                offset,
                $"UTF-16 offset {offset} is out of range or splits a surrogate pair / CRLF sequence.");
        }

        return position;
    }

    public bool Undo()
    {
        EnsureOpen();
        if (IsReadOnly || !Model.CanUndo()) return false;
        CompleteSynchronously(Model.Undo());
        return true;
    }

    public bool Redo()
    {
        EnsureOpen();
        if (IsReadOnly || !Model.CanRedo()) return false;
        CompleteSynchronously(Model.Redo());
        return true;
    }

    public void PushUndoStop()
    {
        EnsureOpen();
        if (IsReadOnly) return;
        Model.PushStackElement();
    }

    public EditorDocumentEditValidation ValidateEdits(EditorDocumentEditBatch batch)
    {
        ArgumentNullException.ThrowIfNull(batch);
        ArgumentNullException.ThrowIfNull(batch.Edits);
        return ValidateEditsCore(batch, out _);
    }

    public EditorDocumentEditResult ApplyEdits(EditorDocumentEditBatch batch)
    {
        ArgumentNullException.ThrowIfNull(batch);
        ArgumentNullException.ThrowIfNull(batch.Edits);

        var validation = ValidateEditsCore(batch, out var effectiveOps);
        if (!validation.IsValid)
        {
            var altVersion = IsDisposed ? 0 : Model.GetAlternativeVersionId();
            return EditorDocumentEditResult.Rejected(
                validation.FailureReason,
                validation.Message ?? "Edit validation failed.",
                validation.ExpectedVersion,
                validation.CurrentVersion,
                altVersion,
                validation.FailedEditIndex);
        }

        var versionBefore = Model.GetVersionId();
        var altBefore = Model.GetAlternativeVersionId();
        var currentEol = Model.GetEndOfLineSequence();
        var targetEol = batch.SetEndOfLine ?? currentEol;
        var eolChanged = targetEol != currentEol;
        var hasTextChanges = effectiveOps.Count > 0;

        if (!hasTextChanges && !eolChanged)
        {
            return EditorDocumentEditResult.Succeeded(
                changed: false,
                expectedVersion: batch.ExpectedVersion,
                versionBefore: versionBefore,
                versionAfter: versionBefore,
                alternativeVersionAfter: altBefore);
        }

        var reason = string.IsNullOrEmpty(batch.Source)
            ? EditSources.ApplyEdits()
            : EditSources.Unknown(batch.Source);

        if (hasTextChanges && eolChanged)
        {
            ApplyCombinedEditsAndEndOfLine(effectiveOps, currentEol, targetEol, batch, reason);
        }
        else if (hasTextChanges)
        {
            if (batch.UndoStopBefore) Model.PushStackElement();
            Model.PushEditOperations(null, effectiveOps, null, reason: reason);
            if (batch.UndoStopAfter) Model.PushStackElement();
        }
        else
        {
            if (batch.UndoStopBefore) Model.PushStackElement();
            Model.PushEOL(targetEol);
            if (batch.UndoStopAfter) Model.PushStackElement();
        }

        var versionAfter = Model.GetVersionId();
        var altAfter = Model.GetAlternativeVersionId();
        return EditorDocumentEditResult.Succeeded(
            changed: versionAfter != versionBefore,
            expectedVersion: batch.ExpectedVersion,
            versionBefore: versionBefore,
            versionAfter: versionAfter,
            alternativeVersionAfter: altAfter);
    }

    private void ApplyCombinedEditsAndEndOfLine(
        List<SingleEditOperation> operations,
        EndOfLineSequence beforeEol,
        EndOfLineSequence afterEol,
        EditorDocumentEditBatch batch,
        TextModelEditSource reason)
    {
        var beforeAltVersion = Model.GetAlternativeVersionId();
        // Close any currently open typing step so combined edits + EOL forms one atomic undo step.
        Model.PushStackElement();

        var label = string.IsNullOrEmpty(batch.UndoGroupId) ? EditStack.TypingLabel : batch.UndoGroupId;
        BeginDeferredNotification();
        try
        {
            var inverseEdits = Model.ApplyEdits(operations, computeUndoEdits: true, reason: reason)
                ?? [];
            var sortedChanges = ExtractSortedTextChanges(inverseEdits);
            // Push before SetEOL so mounted CodeEditor views observe CanUndo == true on the final content event.
            var element = new CombinedEditAndEolUndoElement(
                this,
                label,
                "undoredo.editorDocumentBatchEdit",
                sortedChanges,
                beforeEol,
                afterEol,
                beforeAltVersion);
            history.PushElement(element);
            Model.SetEOL(afterEol);
            element.AfterAlternativeVersion = Model.GetAlternativeVersionId();
        }
        finally
        {
            EndDeferredNotification();
        }
    }

    private static List<TextChange> ExtractSortedTextChanges(List<ValidEditOperation> inverseEdits)
    {
        var indexed = new List<(int Index, TextChange Change)>(inverseEdits.Count);
        for (var i = 0; i < inverseEdits.Count; i++)
        {
            indexed.Add((i, inverseEdits[i].TextChange));
        }

        indexed.Sort(static (a, b) =>
            a.Change.OldPosition == b.Change.OldPosition
                ? a.Index.CompareTo(b.Index)
                : a.Change.OldPosition.CompareTo(b.Change.OldPosition));

        var result = new List<TextChange>(indexed.Count);
        for (var i = 0; i < indexed.Count; i++)
        {
            result.Add(indexed[i].Change);
        }

        return result;
    }

    private EditorDocumentEditValidation ValidateEditsCore(
        EditorDocumentEditBatch batch,
        out List<SingleEditOperation> effectiveOperations)
    {
        effectiveOperations = [];

        if (IsDisposed)
        {
            return EditorDocumentEditValidation.Invalid(
                EditorDocumentEditFailureReason.Disposed,
                "EditorDocument has been disposed.",
                batch.ExpectedVersion,
                0);
        }

        var currentVersion = Model.GetVersionId();

        if (IsReadOnly)
        {
            return EditorDocumentEditValidation.Invalid(
                EditorDocumentEditFailureReason.ReadOnly,
                "EditorDocument is read-only.",
                batch.ExpectedVersion,
                currentVersion);
        }

        if (batch.ExpectedVersion != currentVersion)
        {
            return EditorDocumentEditValidation.Invalid(
                EditorDocumentEditFailureReason.VersionMismatch,
                $"Stale document version: expected {batch.ExpectedVersion}, actual {currentVersion}.",
                batch.ExpectedVersion,
                currentVersion);
        }

        if (batch.SetEndOfLine is { } requestedEol &&
            requestedEol != EndOfLineSequence.LF &&
            requestedEol != EndOfLineSequence.CRLF)
        {
            return EditorDocumentEditValidation.Invalid(
                EditorDocumentEditFailureReason.InvalidEndOfLine,
                $"Unsupported EndOfLineSequence value '{requestedEol}'.",
                batch.ExpectedVersion,
                currentVersion);
        }

        var count = batch.Edits.Count;
        if (count == 0)
        {
            return EditorDocumentEditValidation.Valid(currentVersion);
        }

        var lineCount = Model.GetLineCount();
        var sorted = new List<(TextRange Range, int OriginalIndex)>(count);
        var ops = new List<SingleEditOperation>(count);

        for (var i = 0; i < count; i++)
        {
            var edit = batch.Edits[i];
            if (edit.Text is null)
            {
                return EditorDocumentEditValidation.Invalid(
                    EditorDocumentEditFailureReason.InvalidText,
                    $"Edit at index {i} has null replacement text.",
                    batch.ExpectedVersion,
                    currentVersion,
                    i);
            }

            if (HasUnpairedSurrogate(edit.Text))
            {
                return EditorDocumentEditValidation.Invalid(
                    EditorDocumentEditFailureReason.SurrogatePairBoundary,
                    $"Edit at index {i} contains an unpaired UTF-16 surrogate code unit.",
                    batch.ExpectedVersion,
                    currentVersion,
                    i);
            }

            if (!edit.IsOrdered)
            {
                return EditorDocumentEditValidation.Invalid(
                    EditorDocumentEditFailureReason.InvalidRange,
                    $"Edit at index {i} has an inverted range ({edit.Start} -> {edit.End}).",
                    batch.ExpectedVersion,
                    currentVersion,
                    i);
            }

            if (!ValidatePositionInBounds(edit.Start, lineCount, out var startFailure))
            {
                return EditorDocumentEditValidation.Invalid(
                    startFailure,
                    startFailure == EditorDocumentEditFailureReason.SurrogatePairBoundary
                        ? $"Edit at index {i} start position {edit.Start} splits a UTF-16 surrogate pair."
                        : $"Edit at index {i} start position {edit.Start} is outside document bounds.",
                    batch.ExpectedVersion,
                    currentVersion,
                    i);
            }

            if (!ValidatePositionInBounds(edit.End, lineCount, out var endFailure))
            {
                return EditorDocumentEditValidation.Invalid(
                    endFailure,
                    endFailure == EditorDocumentEditFailureReason.SurrogatePairBoundary
                        ? $"Edit at index {i} end position {edit.End} splits a UTF-16 surrogate pair."
                        : $"Edit at index {i} end position {edit.End} is outside document bounds.",
                    batch.ExpectedVersion,
                    currentVersion,
                    i);
            }

            var range = new TextRange(edit.StartLineNumber, edit.StartColumn, edit.EndLineNumber, edit.EndColumn);
            sorted.Add((range, i));

            if (!range.IsEmpty || edit.Text.Length > 0)
            {
                ops.Add(new SingleEditOperation(range, edit.Text, edit.ForceMoveMarkers));
            }
        }

        // Match PieceTreeTextBuffer.ApplyEdits ordering (End first, then Start, then original order)
        // so overlapping non-empty ranges and inserts strictly inside non-empty ranges are caught.
        sorted.Sort(static (a, b) =>
        {
            var cmp = TextRange.CompareRangesUsingEnds(a.Range, b.Range);
            return cmp != 0 ? cmp : a.OriginalIndex.CompareTo(b.OriginalIndex);
        });

        for (var i = 0; i < sorted.Count - 1; i++)
        {
            var prev = sorted[i];
            var next = sorted[i + 1];
            if (next.Range.Start.IsBefore(prev.Range.End))
            {
                return EditorDocumentEditValidation.Invalid(
                    EditorDocumentEditFailureReason.OverlappingRanges,
                    $"Edits at indices {prev.OriginalIndex} ({prev.Range}) and {next.OriginalIndex} ({next.Range}) overlap.",
                    batch.ExpectedVersion,
                    currentVersion,
                    next.OriginalIndex);
            }
        }

        effectiveOperations = ops;
        return EditorDocumentEditValidation.Valid(currentVersion);
    }

    private bool IsValidStrictPosition(TextPosition position, out EditorDocumentEditFailureReason failure) =>
        ValidatePositionInBounds(position, Model.GetLineCount(), out failure);

    private bool ValidatePositionInBounds(TextPosition position, int lineCount, out EditorDocumentEditFailureReason failure)
    {
        if (position.LineNumber < 1 || position.LineNumber > lineCount || position.Column < 1)
        {
            failure = EditorDocumentEditFailureReason.InvalidRange;
            return false;
        }

        var lineSpan = Model.GetLineContentSpan(position.LineNumber);
        var maxColumn = lineSpan.Length + 1;
        if (position.Column > maxColumn)
        {
            failure = EditorDocumentEditFailureReason.InvalidRange;
            return false;
        }

        if (IsInsideSurrogatePair(lineSpan, position.Column))
        {
            failure = EditorDocumentEditFailureReason.SurrogatePairBoundary;
            return false;
        }

        failure = EditorDocumentEditFailureReason.None;
        return true;
    }

    private static bool IsInsideSurrogatePair(ReadOnlySpan<char> lineSpan, int oneBasedColumn)
    {
        var index = oneBasedColumn - 1;
        return index > 0
            && index < lineSpan.Length
            && char.IsHighSurrogate(lineSpan[index - 1])
            && char.IsLowSurrogate(lineSpan[index]);
    }

    private static bool HasUnpairedSurrogate(string text)
    {
        for (var i = 0; i < text.Length; i++)
        {
            var c = text[i];
            if (char.IsHighSurrogate(c))
            {
                if (i + 1 >= text.Length || !char.IsLowSurrogate(text[i + 1]))
                {
                    return true;
                }
                i++;
            }
            else if (char.IsLowSurrogate(c))
            {
                return true;
            }
        }

        return false;
    }

    private void BeginDeferredNotification(bool? forceUndoing = null, bool? forceRedoing = null)
    {
        deferredNotificationDepth++;
        if (forceUndoing.HasValue) deferredForceUndoing = forceUndoing;
        if (forceRedoing.HasValue) deferredForceRedoing = forceRedoing;
    }

    private void EndDeferredNotification()
    {
        if (deferredNotificationDepth == 0) return;
        deferredNotificationDepth--;
        if (deferredNotificationDepth > 0) return;

        var events = deferredEvents;
        var forceUndoing = deferredForceUndoing;
        var forceRedoing = deferredForceRedoing;
        deferredEvents = null;
        deferredForceUndoing = null;
        deferredForceRedoing = null;

        if (events is null || events.Count == 0) return;

        if (events.Count == 1 && !forceUndoing.HasValue && !forceRedoing.HasValue)
        {
            DispatchContentChanged(events[0]);
            return;
        }

        DispatchMergedContentChanged(events, forceUndoing, forceRedoing);
    }

    private void Notify(ModelContentChangedEvent e)
    {
        if (deferredNotificationDepth > 0)
        {
            deferredEvents ??= [];
            deferredEvents.Add(e);
            return;
        }

        DispatchContentChanged(e);
    }

    private void DispatchContentChanged(ModelContentChangedEvent e)
    {
        if (ContentChanged is { } handler)
        {
            var changes = new EditorDocumentContentChange[e.Changes.Count];
            for (var i = 0; i < e.Changes.Count; i++)
            {
                var c = e.Changes[i];
                changes[i] = new EditorDocumentContentChange(c.Range, c.RangeOffset, c.RangeLength, c.Text);
            }

            var source = e.DetailedReasons.Count > 0 ? e.DetailedReasons[0].GetSourceType() : null;
            var evt = new EditorDocumentContentChangedEvent(
                Resource,
                e.VersionId,
                Model.GetAlternativeVersionId(),
                e.Eol,
                changes,
                e.IsUndoing,
                e.IsRedoing,
                e.IsFlush,
                e.IsEolChange,
                source);
            handler.Invoke(evt);
        }

        Changed?.Invoke();
    }

    private void DispatchMergedContentChanged(
        List<ModelContentChangedEvent> events,
        bool? forceUndoing,
        bool? forceRedoing)
    {
        if (ContentChanged is { } handler)
        {
            var totalChanges = 0;
            var isUndoing = false;
            var isRedoing = false;
            var isFlush = false;
            var allEolChanges = true;
            string? source = null;

            for (var i = 0; i < events.Count; i++)
            {
                var ev = events[i];
                totalChanges += ev.Changes.Count;
                isUndoing |= ev.IsUndoing;
                isRedoing |= ev.IsRedoing;
                isFlush |= ev.IsFlush;
                allEolChanges &= ev.IsEolChange;
                if (source is null && ev.DetailedReasons.Count > 0)
                {
                    source = ev.DetailedReasons[0].GetSourceType();
                }
            }

            var changes = new List<EditorDocumentContentChange>(totalChanges);
            for (var i = 0; i < events.Count; i++)
            {
                var ev = events[i];
                for (var j = 0; j < ev.Changes.Count; j++)
                {
                    var c = ev.Changes[j];
                    changes.Add(new EditorDocumentContentChange(c.Range, c.RangeOffset, c.RangeLength, c.Text));
                }
            }

            var last = events[^1];
            var evt = new EditorDocumentContentChangedEvent(
                Resource,
                last.VersionId,
                Model.GetAlternativeVersionId(),
                last.Eol,
                changes,
                forceUndoing ?? isUndoing,
                forceRedoing ?? isRedoing,
                isFlush,
                allEolChanges,
                source);
            handler.Invoke(evt);
        }

        Changed?.Invoke();
    }

    private static void CompleteSynchronously(ValueTask task)
    {
        if (task.IsCompleted)
        {
            task.GetAwaiter().GetResult();
            return;
        }

        task.AsTask().GetAwaiter().GetResult();
    }

    private sealed class CombinedEditAndEolUndoElement(
        EditorDocument owner,
        string label,
        string code,
        List<TextChange> changes,
        EndOfLineSequence beforeEol,
        EndOfLineSequence afterEol,
        int beforeAlternativeVersion) : IResourceUndoRedoElement
    {
        public UndoRedoElementType Type => UndoRedoElementType.Resource;
        public string Label { get; } = label;
        public string Code { get; } = code;
        public bool ConfirmBeforeUndo => false;
        public Uri Resource => owner.Resource;
        public int AfterAlternativeVersion { get; set; }

        public ValueTask Undo()
        {
            if (owner.Model.IsDisposed()) return ValueTask.CompletedTask;
            owner.BeginDeferredNotification(forceUndoing: true, forceRedoing: false);
            try
            {
                // Restore pre-edit EOL first so TextChange NewPosition offsets match the buffer.
                owner.Model.SetEOL(beforeEol);
                owner.Model.ApplyUndo(changes, beforeEol, beforeAlternativeVersion, null);
            }
            finally
            {
                owner.EndDeferredNotification();
            }

            return ValueTask.CompletedTask;
        }

        public ValueTask Redo()
        {
            if (owner.Model.IsDisposed()) return ValueTask.CompletedTask;
            owner.BeginDeferredNotification(forceUndoing: false, forceRedoing: true);
            try
            {
                // Buffer is currently in beforeEol, so TextChange OldPosition offsets match directly;
                // ApplyRedo then transitions the buffer to afterEol and restores AfterAlternativeVersion.
                owner.Model.ApplyRedo(changes, afterEol, AfterAlternativeVersion, null);
            }
            finally
            {
                owner.EndDeferredNotification();
            }

            return ValueTask.CompletedTask;
        }
    }
}
