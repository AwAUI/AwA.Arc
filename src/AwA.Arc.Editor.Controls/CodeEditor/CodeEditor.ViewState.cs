using AwA.Arc.Editor;
using AwA.Arc.Editor.Cursor;
using AwA.Arc.Editor.Model;
using AwA.Arc.Editor.ViewLayout;
using AwA.Arc.Editor.ViewModel;
using EditorViewModel = AwA.Arc.Editor.ViewModel.ViewModel;

namespace AwA.Arc;

/// <summary>
/// A collapsed folding range anchored to 1-based model line numbers, with an optional content checksum
/// used to skip stale ranges when edits move or replace the folded lines.
/// </summary>
public readonly record struct CodeEditorFoldRange(int StartLineNumber, int EndLineNumber, int? Checksum = null);

/// <summary>
/// Immutable per-view snapshot captured from a mounted <see cref="CodeEditor"/>:
/// directed multi-selections, scroll position (first visible model position with vertical pixel delta
/// plus horizontal scroll offset), and collapsed folding ranges.
/// </summary>
public sealed class CodeEditorViewState
{
    private readonly TextSelection[] _selections;
    private readonly CodeEditorFoldRange[] _collapsedFoldRanges;

    public CodeEditorViewState(
        IReadOnlyList<TextSelection> selections,
        TextPosition firstVisiblePosition,
        double firstVisibleLineDeltaTop = 0,
        double scrollLeft = 0,
        IReadOnlyList<CodeEditorFoldRange>? collapsedFoldRanges = null,
        Uri? documentResource = null,
        int? documentVersion = null)
    {
        ArgumentNullException.ThrowIfNull(selections);

        _selections = selections.Count == 0 ? [] : [.. selections];
        _collapsedFoldRanges = collapsedFoldRanges is { Count: > 0 } ? [.. collapsedFoldRanges] : [];
        FirstVisiblePosition = firstVisiblePosition;
        FirstVisibleLineDeltaTop = double.IsFinite(firstVisibleLineDeltaTop) ? firstVisibleLineDeltaTop : 0d;
        ScrollLeft = double.IsFinite(scrollLeft) ? Math.Max(0d, scrollLeft) : 0d;
        DocumentResource = documentResource;
        DocumentVersion = documentVersion;
    }

    internal CodeEditorViewState(
        TextModel sourceModel,
        TextSelection[] selections,
        TextPosition firstVisiblePosition,
        double firstVisibleLineDeltaTop,
        double scrollLeft,
        CodeEditorFoldRange[] collapsedFoldRanges)
    {
        SourceModel = new WeakReference<TextModel>(sourceModel);
        DocumentResource = sourceModel.Uri;
        DocumentVersion = sourceModel.GetVersionId();
        _selections = selections;
        _collapsedFoldRanges = collapsedFoldRanges;
        FirstVisiblePosition = firstVisiblePosition;
        FirstVisibleLineDeltaTop = double.IsFinite(firstVisibleLineDeltaTop) ? firstVisibleLineDeltaTop : 0d;
        ScrollLeft = double.IsFinite(scrollLeft) ? Math.Max(0d, scrollLeft) : 0d;
    }

    public Uri? DocumentResource { get; }
    public int? DocumentVersion { get; }
    public IReadOnlyList<TextSelection> Selections => _selections;
    public TextPosition FirstVisiblePosition { get; }
    public double FirstVisibleLineDeltaTop { get; }
    public double ScrollLeft { get; }
    public IReadOnlyList<CodeEditorFoldRange> CollapsedFoldRanges => _collapsedFoldRanges;

    internal WeakReference<TextModel>? SourceModel { get; }
}

public sealed partial class CodeEditor
{
    /// <summary>
    /// True when this mounted editor's text viewport itself holds focus (<c>editorTextFocus</c>),
    /// excluding overlay inputs such as Find/Replace.
    /// </summary>
    public bool HasTextFocus => _attached && _textFocused;

    /// <summary>
    /// Raised when the editor's text surface focus changes.
    /// </summary>
    public event Action<bool>? TextFocusChanged
    {
        add
        {
            if (value is not null) _onDidChangeTextFocus.Add(value);
        }
        remove
        {
            if (value is not null) _onDidChangeTextFocus.Remove(value);
        }
    }

    /// <summary>
    /// Captures the current view state (directed multi-selections, visible model position + pixel delta,
    /// horizontal scroll offset, and collapsed folding ranges). Returns <see langword="null"/> when the
    /// editor is not mounted/bound or its document has been disposed.
    /// </summary>
    public CodeEditorViewState? CaptureViewState()
    {
        if (!_attached || ViewModel is not { } vm || Model.IsDisposed() || Document?.IsDisposed == true)
        {
            return null;
        }

        var liveSelections = vm.GetSelections();
        var selections = liveSelections.Count > 0
            ? [.. liveSelections]
            : new[] { new TextSelection(1, 1, 1, 1) };

        var viewState = vm.SaveState();
        var firstVisiblePosition = viewState.FirstPosition ?? new TextPosition(1, 1);
        var collapsedFoldRanges = CaptureCollapsedFoldRanges(vm);

        return new CodeEditorViewState(
            Model,
            selections,
            firstVisiblePosition,
            viewState.FirstPositionDeltaTop,
            viewState.ScrollLeft,
            collapsedFoldRanges);
    }

    /// <summary>
    /// Restores a view state snapshot onto this mounted editor without altering document text or undo history.
    /// Returns <see langword="false"/> if the view is not mounted/bound, the document is disposed, or the
    /// snapshot belongs to a different document. Out-of-bounds positions and scroll offsets are clamped, and
    /// expired or non-foldable ranges are skipped.
    /// </summary>
    public bool RestoreViewState(CodeEditorViewState state)
    {
        ArgumentNullException.ThrowIfNull(state);

        if (!_attached || ViewModel is not { } vm || Model.IsDisposed() || Document?.IsDisposed == true)
        {
            return false;
        }

        if (!IsViewStateCompatibleWithCurrentDocument(state))
        {
            return false;
        }

        // 1. Restore collapsed folding ranges first so hidden-area line mapping is in place before scroll/cursor mapping.
        RestoreCollapsedFoldRanges(state.CollapsedFoldRanges);

        // 2. Restore directed multi-selections clamped to current model & surrogate-pair boundaries.
        //    Calling ViewModel.SetSelections avoids auto-reveal fighting the saved scroll offset and never resets text/undo.
        var clampedSelections = BuildClampedSelections(state.Selections);
        vm.SetSelections("restoreViewState", clampedSelections, CursorChangeReason.NotSet);

        // 3. Restore vertical scroll from the visible model position + pixel delta, measure visible widths, then apply ScrollLeft.
        var clampedFirstPosition = Model.ValidatePosition(state.FirstVisiblePosition);
        var deltaTop = double.IsFinite(state.FirstVisibleLineDeltaTop) ? state.FirstVisibleLineDeltaTop : 0d;
        var scrollLeft = double.IsFinite(state.ScrollLeft) ? Math.Max(0d, state.ScrollLeft) : 0d;

        var reduced = vm.ReduceRestoreState(new ViewModelViewState(scrollLeft, clampedFirstPosition, deltaTop));
        var targetScrollTop = double.IsFinite(reduced.ScrollTop) ? Math.Max(0d, reduced.ScrollTop) : 0d;
        var targetScrollLeft = double.IsFinite(reduced.ScrollLeft) ? Math.Max(0d, reduced.ScrollLeft) : 0d;

        vm.ViewLayout.SetScrollPosition(new NewScrollPosition(ScrollTop: targetScrollTop), ScrollType.Immediate);
        _surface.UpdateMaxLineWidth(reset: true);
        vm.ViewLayout.SetScrollPosition(new NewScrollPosition(ScrollLeft: targetScrollLeft), ScrollType.Immediate);

        // 4. Record viewport start so subsequent layout/wrap updates keep the restored top model line anchored.
        var vp = vm.ViewLayout.GetLinesViewportData();
        vm.SetViewport(vp.StartLineNumber, vp.EndLineNumber, vp.CenteredLineNumber);
        vm.VisibleLinesStabilized();
        _surface.InvalidateLayers(CodeEditorLayers.All);

        return true;
    }

    private bool IsViewStateCompatibleWithCurrentDocument(CodeEditorViewState state)
    {
        if (state.SourceModel is { } sourceRef)
        {
            if (!sourceRef.TryGetTarget(out var sourceModel) || !ReferenceEquals(sourceModel, Model))
            {
                return false;
            }
        }

        if (state.DocumentResource is { } expectedUri && !AreSameDocumentResource(expectedUri, Model.Uri))
        {
            return false;
        }

        return true;
    }

    private static bool AreSameDocumentResource(Uri left, Uri right)
    {
        if (ReferenceEquals(left, right))
        {
            return true;
        }

        if (left.IsAbsoluteUri && right.IsAbsoluteUri)
        {
            return string.Equals(left.AbsoluteUri, right.AbsoluteUri, StringComparison.Ordinal);
        }

        return string.Equals(left.OriginalString, right.OriginalString, StringComparison.Ordinal);
    }

    private TextSelection[] BuildClampedSelections(IReadOnlyList<TextSelection> requested)
    {
        if (requested.Count == 0)
        {
            return [new TextSelection(1, 1, 1, 1)];
        }

        var result = new TextSelection[requested.Count];
        for (var i = 0; i < requested.Count; i++)
        {
            var s = requested[i];
            var anchor = Model.ValidatePosition(new TextPosition(s.SelectionStartLineNumber, s.SelectionStartColumn));
            var active = Model.ValidatePosition(new TextPosition(s.PositionLineNumber, s.PositionColumn));
            result[i] = new TextSelection(anchor.LineNumber, anchor.Column, active.LineNumber, active.Column);
        }

        return result;
    }

    private CodeEditorFoldRange[] CaptureCollapsedFoldRanges(EditorViewModel vm)
    {
        var hiddenAreas = vm.GetHiddenAreas();
        if (hiddenAreas.Count == 0)
        {
            return [];
        }

        var lineCount = Model.GetLineCount();
        var result = new List<CodeEditorFoldRange>(hiddenAreas.Count);
        for (var i = 0; i < hiddenAreas.Count; i++)
        {
            var hidden = hiddenAreas[i];
            var startLine = hidden.StartLineNumber - 1;
            var endLine = hidden.EndLineNumber;
            if (startLine < 1 || endLine <= startLine || endLine > lineCount)
            {
                continue;
            }

            result.Add(new CodeEditorFoldRange(
                startLine,
                endLine,
                ComputeFoldChecksum(Model, startLine, endLine)));
        }

        return result.Count == 0 ? [] : [.. result];
    }

    private void RestoreCollapsedFoldRanges(IReadOnlyList<CodeEditorFoldRange> collapsedFoldRanges)
    {
        var folding = GetContribution<FoldingController>(FoldingController.Id);
        if (folding is null)
        {
            return;
        }

        folding.SetAllCollapsed(false);
        if (collapsedFoldRanges.Count == 0)
        {
            return;
        }

        var lineCount = Model.GetLineCount();
        HashSet<int>? appliedStartLines = null;

        for (var i = 0; i < collapsedFoldRanges.Count; i++)
        {
            var fold = collapsedFoldRanges[i];
            if (fold.StartLineNumber < 1
                || fold.EndLineNumber <= fold.StartLineNumber
                || fold.EndLineNumber > lineCount)
            {
                continue;
            }

            if (fold.Checksum is { } expectedChecksum
                && ComputeFoldChecksum(Model, fold.StartLineNumber, fold.EndLineNumber) != expectedChecksum)
            {
                continue;
            }

            appliedStartLines ??= [];
            if (!appliedStartLines.Add(fold.StartLineNumber))
            {
                continue;
            }

            folding.ToggleLine(fold.StartLineNumber);
        }
    }

    private static int ComputeFoldChecksum(TextModel model, int startLineNumber, int endLineNumber)
    {
        var hash = NumberHash(149417, 0);
        hash = HashLine(model.GetLineContent(startLineNumber), hash);
        hash = NumberHash('\n', hash);
        hash = HashLine(model.GetLineContent(startLineNumber + 1), hash);
        hash = NumberHash('\n', hash);
        hash = HashLine(model.GetLineContent(endLineNumber), hash);
        return hash % 1_000_000;

        static int HashLine(string line, int initial)
        {
            var h = initial;
            for (var i = 0; i < line.Length; i++)
            {
                h = NumberHash(line[i], h);
            }
            return h;
        }

        static int NumberHash(int val, int initial) => unchecked(((initial << 5) - initial) + val);
    }
}
