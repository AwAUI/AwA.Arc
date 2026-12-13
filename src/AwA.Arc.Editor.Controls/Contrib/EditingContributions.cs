using System.Text.RegularExpressions;
using AwAUI;
using AwAUI.Platform;
using AwAUI.UI;
using AwA.Arc.Editor;
using AwA.Arc.Editor.Contrib.Comment;
using AwA.Arc.Editor.Contrib.LinesOperations;
using AwA.Arc.Editor.Contrib.WordOperations;
using AwA.Arc.Editor.Model;
using AwA.Arc.Editor.Platform;
using AwA.Arc.Editor.Platform.Markers;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc;

/// <summary>Highlights matching brackets around the cursor and supports JumpToBracket / SelectToBracket.</summary>
internal sealed class BracketMatchingController : ICodeEditorContribution
{
    public const string Id = "editor.contrib.bracketMatchingController";
    private const string MatchClass = "arc-bracket-match";

    public static EditorContributionDescription Description { get; } =
        new(Id, static e => new BracketMatchingController(e), EditorContributionInstantiation.AfterFirstRender);

    public static EditorAction JumpToBracketAction { get; } = EditorAction.Create(
        "editor.action.jumpToBracket", "Go to Bracket", null,
        static (e, _) => e.GetContribution<BracketMatchingController>(Id)?.JumpToBracket(),
        new EditorKeybinding(KeyMod.CtrlCmd | KeyMod.Shift | (int)KeyCode.Backslash));

    private readonly CodeEditor _editor;
    private readonly IDisposable _styleReg;
    private string[] _decorationIds = [];
    private (TextRange Open, TextRange Close)? _lastPair;

    private BracketMatchingController(CodeEditor editor)
    {
        _editor = editor;
        _styleReg = editor.DecorationStyles.Register(MatchClass, new CodeEditorDecorationStyle
        {
            Background = CodeEditorThemeColor.BracketMatch,
            Border = CodeEditorThemeColor.BracketMatchBorder,
        });
        _editor.DidChangeCursorSelection += OnCursorChanged;
        _editor.DidChangeModelContent += OnContentChanged;
        _editor.PointerDragEnded += OnDragEnded;
        Update();
    }

    public void JumpToBracket()
    {
        if (_lastPair is not { } pair || _editor.GetPosition() is not { } pos) return;
        var target = pair.Open.ContainsPosition(pos) ? pair.Close.Start : pair.Open.Start;
        _editor.SetPosition(target, "bracketMatching");
        _editor.RevealPosition(target);
    }

    private void OnCursorChanged(AwA.Arc.Editor.ViewModel.CursorStateChangedEvent _)
    {
        if (_editor.IsPointerDragging) return;
        Update();
    }

    private void OnDragEnded(object? _) => Update();
    private void OnContentChanged(ModelContentChangedEvent _) => Update();

    private void Update()
    {
        if (_editor.Model.IsDisposed() || _editor.GetPosition() is not { } pos) return;
        var pair = _editor.Model.GetBracketPairs(_editor.LanguageConfigurationService).MatchBracket(pos, TimeSpan.FromMilliseconds(5))
            ?? FindBracketPairFallback(_editor.Model, pos);
        if (pair == _lastPair && (pair is null ? _decorationIds.Length == 0 : _decorationIds.Length == 2))
        {
            return;
        }
        _lastPair = pair;
        if (pair is null)
        {
            if (_decorationIds.Length > 0)
            {
                _editor.Model.DeltaDecorations(_decorationIds, []);
                _decorationIds = [];
            }
            return;
        }
        var opts = new ModelDecorationOptions("bracket-match") { ClassName = MatchClass };
        _decorationIds = [.. _editor.Model.DeltaDecorations(_decorationIds,
            [new ModelDeltaDecoration(pair.Value.Open, opts), new ModelDeltaDecoration(pair.Value.Close, opts)])];
    }

    private static (TextRange Open, TextRange Close)? FindBracketPairFallback(TextModel model, TextPosition pos)
    {
        // Only needed when the model language has no configured bracket pairs (e.g. plaintext)
        if (model.GetLanguageId() != AwA.Arc.Editor.Languages.LanguageIds.PlaintextLanguageId) return null;
        var line = model.GetLineSource(pos.LineNumber);
        int col = pos.Column - 1;
        int checkCol = -1;
        if (col < line.Length && IsBracket(line[col])) checkCol = col;
        else if (col > 0 && col - 1 < line.Length && IsBracket(line[col - 1])) checkCol = col - 1;
        if (checkCol < 0) return null;

        var ch = line[checkCol];
        var (open, close, forward) = ch switch
        {
            '(' => ('(', ')', true),
            ')' => ('(', ')', false),
            '[' => ('[', ']', true),
            ']' => ('[', ']', false),
            '{' => ('{', '}', true),
            '}' => ('{', '}', false),
            _ => ('\0', '\0', true),
        };
        if (open == '\0') return null;

        var startRange = new TextRange(pos.LineNumber, checkCol + 1, pos.LineNumber, checkCol + 2);
        var depth = 0;
        var lineCount = model.GetLineCount();

        if (forward)
        {
            for (var ln = pos.LineNumber; ln <= Math.Min(lineCount, pos.LineNumber + 500); ln++)
            {
                var text = model.GetLineSource(ln);
                var startIdx = ln == pos.LineNumber ? checkCol : 0;
                for (var i = startIdx; i < text.Length; i++)
                {
                    if (text[i] == open) depth++;
                    else if (text[i] == close && --depth == 0)
                        return (startRange, new TextRange(ln, i + 1, ln, i + 2));
                }
            }
        }
        else
        {
            for (var ln = pos.LineNumber; ln >= Math.Max(1, pos.LineNumber - 500); ln--)
            {
                var text = model.GetLineSource(ln);
                var startIdx = ln == pos.LineNumber ? checkCol : text.Length - 1;
                for (var i = startIdx; i >= 0; i--)
                {
                    if (text[i] == close) depth++;
                    else if (text[i] == open && --depth == 0)
                        return (new TextRange(ln, i + 1, ln, i + 2), startRange);
                }
            }
        }
        return null;
    }

    private static bool IsBracket(char c) => c is '(' or ')' or '[' or ']' or '{' or '}';

    public void Dispose()
    {
        _editor.DidChangeCursorSelection -= OnCursorChanged;
        _editor.DidChangeModelContent -= OnContentChanged;
        _editor.PointerDragEnded -= OnDragEnded;
        if (!_editor.Model.IsDisposed() && _decorationIds.Length > 0) _editor.Model.DeltaDecorations(_decorationIds, []);
        _styleReg.Dispose();
    }
}

/// <summary>Highlights all occurrences of the identifier under the cursor or selected text.</summary>
internal sealed class WordHighlighterController : ICodeEditorContribution
{
    public const string Id = "editor.contrib.wordHighlighter";
    private const string HighlightClass = "arc-word-highlight";

    public static EditorContributionDescription Description { get; } =
        new(Id, static e => new WordHighlighterController(e), EditorContributionInstantiation.AfterFirstRender);

    private readonly CodeEditor _editor;
    private readonly IDisposable _styleReg;
    private string[] _decorationIds = [];
    private IDisposable? _debounceTimer;
    private string? _lastNeedle;
    private bool _lastWholeWord;
    private int _lastVersion = -1;

    private WordHighlighterController(CodeEditor editor)
    {
        _editor = editor;
        _styleReg = editor.DecorationStyles.Register(HighlightClass, new CodeEditorDecorationStyle
        {
            Background = CodeEditorThemeColor.WordHighlight,
        });
        _editor.DidChangeCursorSelection += OnCursorChanged;
        _editor.PointerDragEnded += OnDragEnded;
    }

    private void OnCursorChanged(AwA.Arc.Editor.ViewModel.CursorStateChangedEvent _)
    {
        _debounceTimer?.Dispose();
        _debounceTimer = null;
        if (_editor.IsPointerDragging) return;
        ScheduleRefresh();
    }

    private void OnDragEnded(object? _) => ScheduleRefresh();

    private void ScheduleRefresh()
    {
        _debounceTimer?.Dispose();
        _debounceTimer = null;
        if (_editor.Root?.Clock is { } clock)
        {
            _debounceTimer = clock.Schedule(TimeSpan.FromMilliseconds(120), RefreshNow);
        }
        else
        {
            RefreshNow();
        }
    }

    private void RefreshNow()
    {
        _debounceTimer = null;
        if (_editor.Model.IsDisposed() || _editor.GetSelection() is not { } sel) return;
        string? needle = null;
        bool wholeWord = false;
        if (!sel.IsEmpty && sel.StartLineNumber == sel.EndLineNumber)
        {
            var s = _editor.Model.GetValueInRange(sel.Range);
            if (s.Length is >= 2 and <= 128 && !string.IsNullOrWhiteSpace(s)) needle = s;
        }
        else if (sel.IsEmpty)
        {
            needle = WordAt(_editor.Model, sel.Position);
            wholeWord = true;
        }

        if (string.IsNullOrEmpty(needle))
        {
            _lastNeedle = null;
            Clear();
            return;
        }

        var ver = _editor.Model.GetVersionId();
        if (ver == _lastVersion && wholeWord == _lastWholeWord && string.Equals(needle, _lastNeedle, StringComparison.Ordinal))
        {
            return;
        }
        _lastVersion = ver;
        _lastWholeWord = wholeWord;
        _lastNeedle = needle;

        var sep = wholeWord ? "`~!@#$%^&*()-=+[{]}\\|;:'\",.<>/?" : null;
        var matches = _editor.Model.FindMatches(needle, false, false, true, sep, false, limitResultCount: 256);
        if (matches.Count <= 1)
        {
            Clear();
            return;
        }

        var opts = new ModelDecorationOptions("word-highlight") { ClassName = HighlightClass };
        var decs = new ModelDeltaDecoration[matches.Count];
        for (var i = 0; i < matches.Count; i++) decs[i] = new ModelDeltaDecoration(matches[i].Range, opts);
        _decorationIds = [.. _editor.Model.DeltaDecorations(_decorationIds, decs)];
    }

    private void Clear()
    {
        if (_decorationIds.Length > 0 && !_editor.Model.IsDisposed())
        {
            _editor.Model.DeltaDecorations(_decorationIds, []);
            _decorationIds = [];
        }
    }

    internal static string? WordAt(TextModel model, TextPosition pos)
    {
        var line = model.GetLineSource(pos.LineNumber);
        if (line.Length == 0) return null;
        var idx = Math.Clamp(pos.Column - 1, 0, line.Length - 1);
        static bool IsId(char c) => char.IsLetterOrDigit(c) || c == '_';
        if (!IsId(line[idx]))
        {
            if (idx > 0 && IsId(line[idx - 1])) idx--;
            else return null;
        }
        var s = idx;
        var e = idx + 1;
        while (s > 0 && IsId(line[s - 1])) s--;
        while (e < line.Length && IsId(line[e])) e++;
        return e - s >= 2 ? line.Substring(s, e - s) : null;
    }

    public void Dispose()
    {
        _debounceTimer?.Dispose();
        _debounceTimer = null;
        _editor.DidChangeCursorSelection -= OnCursorChanged;
        _editor.PointerDragEnded -= OnDragEnded;
        Clear();
        _styleReg.Dispose();
    }
}

/// <summary>Multi-cursor actions (Ctrl/Cmd+D add next match, Ctrl+Alt+Up/Down insert cursor above/below, Ctrl+Shift+L select all matches).</summary>
internal sealed class MultiCursorController : ICodeEditorContribution
{
    public const string Id = "editor.contrib.multiCursor";

    public static EditorContributionDescription Description { get; } =
        new(Id, static e => new MultiCursorController(e), EditorContributionInstantiation.AfterFirstRender);

    public static EditorAction AddSelectionToNextMatchAction { get; } = EditorAction.Create(
        "editor.action.addSelectionToNextFindMatch", "Add Selection To Next Find Match", null,
        static (e, _) => e.GetContribution<MultiCursorController>(Id)?.AddNextMatch(),
        new EditorKeybinding(KeyMod.CtrlCmd | (int)KeyCode.KeyD));

    public static EditorAction SelectHighlightsAction { get; } = EditorAction.Create(
        "editor.action.selectHighlights", "Select All Occurrences of Find Match", null,
        static (e, _) => e.GetContribution<MultiCursorController>(Id)?.SelectAllMatches(),
        new EditorKeybinding(KeyMod.CtrlCmd | KeyMod.Shift | (int)KeyCode.KeyL));

    public static EditorAction InsertCursorAboveAction { get; } = EditorAction.Create(
        "editor.action.insertCursorAbove", "Add Cursor Above", null,
        static (e, _) => e.GetContribution<MultiCursorController>(Id)?.InsertCursor(-1),
        new EditorKeybinding(KeyMod.CtrlCmd | KeyMod.Alt | (int)KeyCode.UpArrow));

    public static EditorAction InsertCursorBelowAction { get; } = EditorAction.Create(
        "editor.action.insertCursorBelow", "Add Cursor Below", null,
        static (e, _) => e.GetContribution<MultiCursorController>(Id)?.InsertCursor(1),
        new EditorKeybinding(KeyMod.CtrlCmd | KeyMod.Alt | (int)KeyCode.DownArrow));

    private readonly CodeEditor _editor;
    private MultiCursorController(CodeEditor editor) => _editor = editor;

    public void AddNextMatch()
    {
        var sels = _editor.GetSelections().ToList();
        if (sels.Count == 0) return;
        var primary = sels[0];
        if (primary.IsEmpty)
        {
            var word = WordHighlighterController.WordAt(_editor.Model, primary.Position);
            if (string.IsNullOrEmpty(word)) return;
            var line = _editor.Model.GetLineContent(primary.Position.LineNumber);
            var idx = Math.Max(0, line.IndexOf(word, Math.Max(0, primary.Position.Column - word.Length - 1), StringComparison.Ordinal));
            _editor.SetSelection(new TextSelection(primary.Position.LineNumber, idx + 1, primary.Position.LineNumber, idx + word.Length + 1), "multiCursor");
            return;
        }

        var query = _editor.Model.GetValueInRange(primary.Range);
        var matches = _editor.Model.FindMatches(query, false, false, true, null, false, limitResultCount: 500);
        if (matches.Count <= 1) return;

        var last = sels[^1].Range.End;
        var next = matches.FirstOrDefault(m => m.Range.Start >= last && !sels.Any(s => s.Range == m.Range))
            ?? matches.FirstOrDefault(m => !sels.Any(s => s.Range == m.Range));
        if (next is null) return;

        sels.Add(new TextSelection(next.Range.StartLineNumber, next.Range.StartColumn, next.Range.EndLineNumber, next.Range.EndColumn));
        _editor.SetSelections(sels, "multiCursor");
        _editor.RevealRange(next.Range);
    }

    public void SelectAllMatches()
    {
        if (_editor.GetSelection() is not { } primary) return;
        var query = primary.IsEmpty ? WordHighlighterController.WordAt(_editor.Model, primary.Position) : _editor.Model.GetValueInRange(primary.Range);
        if (string.IsNullOrEmpty(query)) return;
        var matches = _editor.Model.FindMatches(query, false, false, true, null, false, limitResultCount: 500);
        if (matches.Count == 0) return;
        var sels = matches.Select(m => new TextSelection(m.Range.StartLineNumber, m.Range.StartColumn, m.Range.EndLineNumber, m.Range.EndColumn)).ToArray();
        _editor.SetSelections(sels, "multiCursor");
    }

    public void InsertCursor(int deltaLine)
    {
        var sels = _editor.GetSelections().ToList();
        if (sels.Count == 0) return;
        var anchor = deltaLine < 0 ? sels.MinBy(s => s.Position.LineNumber)! : sels.MaxBy(s => s.Position.LineNumber)!;
        var nextLine = Math.Clamp(anchor.Position.LineNumber + deltaLine, 1, _editor.Model.GetLineCount());
        if (nextLine == anchor.Position.LineNumber) return;
        var col = Math.Clamp(anchor.Position.Column, 1, _editor.Model.GetLineMaxColumn(nextLine));
        sels.Add(new TextSelection(nextLine, col, nextLine, col));
        _editor.SetSelections(sels, "multiCursor");
    }

    public void Dispose() { }
}

/// <summary>Cursor undo / redo history (Ctrl+U / Ctrl+Shift+U).</summary>
internal sealed class CursorUndoRedoController : ICodeEditorContribution
{
    public const string Id = "editor.contrib.cursorUndo";
    public static EditorContributionDescription Description { get; } =
        new(Id, static e => new CursorUndoRedoController(e), EditorContributionInstantiation.AfterFirstRender);

    public static EditorAction CursorUndoAction { get; } = EditorAction.Create(
        "cursorUndo", "Cursor Undo", null,
        static (e, _) => e.GetContribution<CursorUndoRedoController>(Id)?.UndoCursor(),
        new EditorKeybinding(KeyMod.CtrlCmd | (int)KeyCode.KeyU));

    private const int MaxHistory = 100;
    private readonly CodeEditor _editor;
    private readonly LinkedList<IReadOnlyList<TextSelection>> _undo = new();
    private IReadOnlyList<TextSelection>? _dragInitialSelections;
    private bool _applying;

    private CursorUndoRedoController(CodeEditor editor)
    {
        _editor = editor;
        _editor.DidChangeCursorSelection += OnCursorChanged;
        _editor.PointerDragEnded += OnDragEnded;
    }

    private void OnCursorChanged(AwA.Arc.Editor.ViewModel.CursorStateChangedEvent e)
    {
        if (_applying || e.OldSelections is null || e.OldSelections.Count == 0) return;
        if (_editor.IsPointerDragging)
        {
            _dragInitialSelections ??= e.OldSelections;
            return;
        }
        _undo.AddLast(e.OldSelections);
        while (_undo.Count > MaxHistory) _undo.RemoveFirst();
    }

    private void OnDragEnded(object? _)
    {
        if (_dragInitialSelections is { } initial)
        {
            _dragInitialSelections = null;
            _undo.AddLast(initial);
            while (_undo.Count > MaxHistory) _undo.RemoveFirst();
        }
    }

    public void UndoCursor()
    {
        if (_undo.Last is not { } last) return;
        var sels = last.Value;
        _undo.RemoveLast();
        _applying = true;
        try { _editor.SetSelections(sels, "cursorUndo"); }
        finally { _applying = false; }
    }

    public void Dispose()
    {
        _editor.DidChangeCursorSelection -= OnCursorChanged;
        _editor.PointerDragEnded -= OnDragEnded;
    }
}

/// <summary>Clipboard integration via AwAUI <c>Root.Clipboard</c> (Ctrl/Cmd+C, Ctrl/Cmd+X, Ctrl/Cmd+V).</summary>
internal sealed class ClipboardController : ICodeEditorContribution
{
    public const string Id = "editor.contrib.clipboard";
    public static EditorContributionDescription Description { get; } =
        new(Id, static e => new ClipboardController(e), EditorContributionInstantiation.Eager);

    public static EditorCommand CopyCommand { get; } = EditorCommand.Create(
        "editor.action.clipboardCopyAction", null,
        static (e, _) => e.GetContribution<ClipboardController>(Id)?.CopyAsync() ?? Task.CompletedTask,
        new EditorKeybinding(KeyMod.CtrlCmd | (int)KeyCode.KeyC));

    public static EditorCommand CutCommand { get; } = EditorCommand.Create(
        "editor.action.clipboardCutAction", EditorContextKeys.Writable,
        static (e, _) => e.GetContribution<ClipboardController>(Id)?.CutAsync() ?? Task.CompletedTask,
        new EditorKeybinding(KeyMod.CtrlCmd | (int)KeyCode.KeyX));

    public static EditorCommand PasteCommand { get; } = EditorCommand.Create(
        "editor.action.clipboardPasteAction", EditorContextKeys.Writable,
        static (e, _) => e.GetContribution<ClipboardController>(Id)?.PasteAsync() ?? Task.CompletedTask,
        new EditorKeybinding(KeyMod.CtrlCmd | (int)KeyCode.KeyV));

    private readonly CodeEditor _editor;
    private ClipboardController(CodeEditor editor) => _editor = editor;

    public async Task CopyAsync()
    {
        var sels = _editor.GetSelections();
        if (sels.Count == 0 || _editor.Root?.Input.Clipboard is not { } clip) return;
        var parts = new List<string>(sels.Count);
        foreach (var s in sels)
        {
            parts.Add(s.IsEmpty
                ? _editor.Model.GetLineContent(s.Position.LineNumber) + "\n"
                : _editor.Model.GetValueInRange(s.Range));
        }
        await clip.SetTextAsync(string.Join("\n", parts));
    }

    public async Task CutAsync()
    {
        if (_editor.IsReadOnly) return;
        await CopyAsync().ConfigureAwait(false);
        RunOnUi(() =>
        {
            if (!_editor.Model.IsDisposed() && !_editor.IsReadOnly)
            {
                _editor.Trigger("keyboard", EditorHandler.Cut, null);
            }
        });
    }

    public async Task PasteAsync()
    {
        if (_editor.IsReadOnly || _editor.Root?.Input.Clipboard is not { } clip) return;
        var text = await clip.GetTextAsync().ConfigureAwait(false);
        if (string.IsNullOrEmpty(text)) return;
        RunOnUi(() =>
        {
            if (!_editor.Model.IsDisposed() && !_editor.IsReadOnly)
            {
                _editor.PasteText("keyboard", text, pasteOnNewLine: false, multicursorText: null);
            }
        });
    }

    private static void RunOnUi(Action action)
    {
        var disp = Reactive.CurrentThreadDispatcher ?? Reactive.DefaultDispatcher;
        if (disp is not null) disp.Post(action);
        else action();
    }

    public void Dispose() { }
}

/// <summary>Core Monaco line/comment/undo/redo/select-all editing commands.</summary>
internal static class CoreEditingActions
{
    public static EditorCommand UndoCommand { get; } = EditorCommand.Create(
        "undo", EditorContextKeys.Writable,
        static (e, _) => e.Undo(),
        new EditorKeybinding(KeyMod.CtrlCmd | (int)KeyCode.KeyZ));

    public static EditorCommand RedoCommand { get; } = EditorCommand.Create(
        "redo", EditorContextKeys.Writable,
        static (e, _) => e.Redo(),
        new EditorKeybinding(KeyMod.CtrlCmd | (int)KeyCode.KeyY)
        {
            Mac = new PlatformKeybindings { Primary = KeyMod.CtrlCmd | KeyMod.Shift | (int)KeyCode.KeyZ },
            Secondary = [KeyMod.CtrlCmd | KeyMod.Shift | (int)KeyCode.KeyZ],
        });

    public static EditorAction SelectAllAction { get; } = EditorAction.Create(
        "editor.action.selectAll", "Select All", null,
        static (e, _) =>
        {
            var lastLine = e.Model.GetLineCount();
            var lastCol = e.Model.GetLineMaxColumn(lastLine);
            e.SetSelection(new TextSelection(1, 1, lastLine, lastCol), "keyboard");
        },
        new EditorKeybinding(KeyMod.CtrlCmd | (int)KeyCode.KeyA));

    public static EditorAction ToggleLineCommentAction { get; } = EditorAction.Create(
        "editor.action.commentLine", "Toggle Line Comment", EditorContextKeys.Writable,
        static (e, _) =>
        {
            if (e.ViewModel is not { } vm) return;
            var lang = e.LanguageConfigurationService.GetLanguageConfiguration(e.Model.GetLanguageId());
            var token = lang.Comments?.LineCommentToken ?? "//";
            var sels = e.GetSelections();
            var edits = new List<SingleEditOperation>();
            var visited = new HashSet<int>();
            var lines = new List<int>();
            foreach (var s in sels)
            {
                for (var ln = s.StartLineNumber; ln <= s.EndLineNumber; ln++)
                {
                    if (visited.Add(ln)) lines.Add(ln);
                }
            }
            var allCommented = lines.All(ln => e.Model.GetLineContent(ln).TrimStart().StartsWith(token, StringComparison.Ordinal));
            foreach (var ln in lines)
            {
                var content = e.Model.GetLineContent(ln);
                var firstNonWs = 0;
                while (firstNonWs < content.Length && char.IsWhiteSpace(content[firstNonWs])) firstNonWs++;
                if (allCommented)
                {
                    var len = token.Length + (firstNonWs + token.Length < content.Length && content[firstNonWs + token.Length] == ' ' ? 1 : 0);
                    edits.Add(new SingleEditOperation(new TextRange(ln, firstNonWs + 1, ln, firstNonWs + 1 + len), ""));
                }
                else
                {
                    edits.Add(new SingleEditOperation(new TextRange(ln, firstNonWs + 1, ln, firstNonWs + 1), token + " "));
                }
            }
            e.PushUndoStop();
            e.ExecuteEdits("commentLine", edits);
            e.PushUndoStop();
        },
        new EditorKeybinding(KeyMod.CtrlCmd | (int)KeyCode.Slash));

    public static EditorAction DeleteLinesAction { get; } = EditorAction.Create(
        "editor.action.deleteLines", "Delete Line", EditorContextKeys.Writable,
        static (e, _) =>
        {
            if (e.GetSelection() is not { } sel) return;
            var lineCount = e.Model.GetLineCount();
            TextRange delRange;
            if (sel.EndLineNumber < lineCount)
                delRange = new TextRange(sel.StartLineNumber, 1, sel.EndLineNumber + 1, 1);
            else if (sel.StartLineNumber > 1)
                delRange = new TextRange(sel.StartLineNumber - 1, e.Model.GetLineMaxColumn(sel.StartLineNumber - 1), sel.EndLineNumber, e.Model.GetLineMaxColumn(sel.EndLineNumber));
            else
                delRange = new TextRange(1, 1, 1, e.Model.GetLineMaxColumn(1));
            e.PushUndoStop();
            e.ExecuteEdits("deleteLines", [new SingleEditOperation(delRange, "")]);
            e.PushUndoStop();
        },
        new EditorKeybinding(KeyMod.CtrlCmd | KeyMod.Shift | (int)KeyCode.KeyK));

    public static EditorAction MoveLinesUpAction { get; } = EditorAction.Create(
        "editor.action.moveLinesUpAction", "Move Line Up", EditorContextKeys.Writable,
        static (e, _) => MoveLines(e, -1),
        new EditorKeybinding(KeyMod.Alt | (int)KeyCode.UpArrow));

    public static EditorAction MoveLinesDownAction { get; } = EditorAction.Create(
        "editor.action.moveLinesDownAction", "Move Line Down", EditorContextKeys.Writable,
        static (e, _) => MoveLines(e, 1),
        new EditorKeybinding(KeyMod.Alt | (int)KeyCode.DownArrow));

    public static EditorAction InsertLineAfterAction { get; } = EditorAction.Create(
        "editor.action.insertLineAfter", "Insert Line Below", EditorContextKeys.Writable,
        static (e, _) =>
        {
            if (e.GetPosition() is not { } pos) return;
            var endCol = e.Model.GetLineMaxColumn(pos.LineNumber);
            e.SetPosition(new TextPosition(pos.LineNumber, endCol), "insertLineAfter");
            e.TypeText("keyboard", "\n");
        },
        new EditorKeybinding(KeyMod.CtrlCmd | (int)KeyCode.Enter));

    private static void MoveLines(CodeEditor editor, int dir)
    {
        if (editor.GetSelection() is not { } sel) return;
        var cmd = new MoveLinesCommand(sel, isMovingDown: dir > 0, AwA.Arc.Editor.Config.EditorAutoIndentStrategy.None, editor.LanguageConfigurationService);
        editor.PushUndoStop();
        editor.ViewModel?.ExecuteCommands([cmd], "moveLines");
        editor.PushUndoStop();
    }

    public static EditorCommand CursorWordLeftCommand { get; } = CreateWordCommand(
        "cursorWordLeft", writable: false,
        new EditorKeybinding(KeyMod.CtrlCmd | (int)KeyCode.LeftArrow)
        {
            Mac = new PlatformKeybindings { Primary = KeyMod.Alt | (int)KeyCode.LeftArrow },
            When = EditorContextKeys.TextInputFocus,
        });

    public static EditorCommand CursorWordLeftSelectCommand { get; } = CreateWordCommand(
        "cursorWordLeftSelect", writable: false,
        new EditorKeybinding(KeyMod.CtrlCmd | KeyMod.Shift | (int)KeyCode.LeftArrow)
        {
            Mac = new PlatformKeybindings { Primary = KeyMod.Alt | KeyMod.Shift | (int)KeyCode.LeftArrow },
            When = EditorContextKeys.TextInputFocus,
        });

    public static EditorCommand CursorWordRightCommand { get; } = CreateWordCommand(
        "cursorWordRight", writable: false,
        new EditorKeybinding(KeyMod.CtrlCmd | (int)KeyCode.RightArrow)
        {
            Mac = new PlatformKeybindings { Primary = KeyMod.Alt | (int)KeyCode.RightArrow },
            When = EditorContextKeys.TextInputFocus,
        });

    public static EditorCommand CursorWordRightSelectCommand { get; } = CreateWordCommand(
        "cursorWordRightSelect", writable: false,
        new EditorKeybinding(KeyMod.CtrlCmd | KeyMod.Shift | (int)KeyCode.RightArrow)
        {
            Mac = new PlatformKeybindings { Primary = KeyMod.Alt | KeyMod.Shift | (int)KeyCode.RightArrow },
            When = EditorContextKeys.TextInputFocus,
        });

    public static EditorCommand DeleteWordLeftCommand { get; } = CreateWordCommand(
        "deleteWordLeft", writable: true,
        new EditorKeybinding(KeyMod.CtrlCmd | (int)KeyCode.Backspace)
        {
            Mac = new PlatformKeybindings { Primary = KeyMod.Alt | (int)KeyCode.Backspace },
            When = EditorContextKeys.TextInputFocus,
        });

    public static EditorCommand DeleteWordRightCommand { get; } = CreateWordCommand(
        "deleteWordRight", writable: true,
        new EditorKeybinding(KeyMod.CtrlCmd | (int)KeyCode.Delete)
        {
            Mac = new PlatformKeybindings { Primary = KeyMod.Alt | (int)KeyCode.Delete },
            When = EditorContextKeys.TextInputFocus,
        });

    private static EditorCommand CreateWordCommand(string id, bool writable, EditorKeybinding keybinding)
    {
        var def = WordCommands.Get(id)!;
        return EditorCommand.Create(
            id,
            writable ? EditorContextKeys.Writable : null,
            (e, _) => def.Run(e),
            keybinding);
    }

    public static IReadOnlyList<EditorCommand> All { get; } =
    [
        UndoCommand,
        RedoCommand,
        SelectAllAction,
        ToggleLineCommentAction,
        DeleteLinesAction,
        MoveLinesUpAction,
        MoveLinesDownAction,
        InsertLineAfterAction,
        CursorWordLeftCommand,
        CursorWordLeftSelectCommand,
        CursorWordRightCommand,
        CursorWordRightSelectCommand,
        DeleteWordLeftCommand,
        DeleteWordRightCommand,
    ];
}

/// <summary>Sticky Scroll controller pinning enclosing scope headers at the top of the editor viewport.</summary>
internal sealed class StickyScrollController : ICodeEditorContribution
{
    public const string Id = "editor.contrib.stickyScrollController";
    public static EditorContributionDescription Description { get; } =
        new(Id, static e => new StickyScrollController(e), EditorContributionInstantiation.AfterFirstRender);

    private readonly CodeEditor _editor;
    private readonly List<(int LineNumber, string Text)> _stickyLines = [];
    private readonly List<(int LineNumber, string Text)> _nextLines = [];
    private bool _overlayActive;
    private int _lastTopModelLine = -1;
    private int _lastModelVersion = -1;

    private StickyScrollController(CodeEditor editor)
    {
        _editor = editor;
        _editor.DidScrollChange += OnScrollChanged;
        _editor.DidChangeModelContent += OnContentChanged;
    }

    public IReadOnlyList<(int LineNumber, string Text)> StickyLines => _stickyLines;

    private void OnScrollChanged(AwA.Arc.Editor.ViewModel.ScrollChangedEvent e)
    {
        if (e.ScrollTopChanged) Recompute();
    }

    private void OnContentChanged(ModelContentChangedEvent _) => Recompute();

    private void Recompute()
    {
        if (!_editor.StickyScroll || _editor.ViewModel is not { } vm)
        {
            _lastTopModelLine = -1;
            _lastModelVersion = -1;
            _nextLines.Clear();
            ApplyNextLines();
            return;
        }

        var scrollTop = vm.ViewLayout.GetCurrentScrollTop();
        if (scrollTop < _editor.Surface.LineHeight)
        {
            _lastTopModelLine = 0;
            _lastModelVersion = _editor.Model.GetVersionId();
            _nextLines.Clear();
            ApplyNextLines();
            return;
        }

        var topViewLine = vm.ViewLayout.GetLineNumberAtVerticalOffset(scrollTop);
        var topModelLine = vm.CoordinatesConverter.ConvertViewPositionToModelPosition(new TextPosition(topViewLine, 1)).LineNumber;
        var model = _editor.Model;
        var ver = model.GetVersionId();
        if (topModelLine == _lastTopModelLine && ver == _lastModelVersion)
        {
            return;
        }
        _lastTopModelLine = topModelLine;
        _lastModelVersion = ver;
        _nextLines.Clear();
        var tabSize = model.GetOptions().TabSize;
        var maxLines = Math.Clamp(_editor.StickyScrollMaxLineCount, 1, 10);

        // Walk upward collecting strictly decreasing indent scope headers
        var curIndent = int.MaxValue;
        var topText = model.GetLineContent(topModelLine);
        if (!string.IsNullOrWhiteSpace(topText)) curIndent = IndentOf(topText, tabSize);

        for (var ln = topModelLine - 1; ln >= Math.Max(1, topModelLine - 200) && _nextLines.Count < maxLines; ln--)
        {
            var text = model.GetLineContent(ln);
            if (string.IsNullOrWhiteSpace(text)) continue;
            var ind = IndentOf(text, tabSize);
            if (ind < curIndent)
            {
                _nextLines.Add((ln, text));
                curIndent = ind;
                if (ind == 0) break;
            }
        }
        _nextLines.Reverse();
        ApplyNextLines();
    }

    private void ApplyNextLines()
    {
        // Only invalidate overlay & trigger CodeEditor.Build() when sticky scope headers actually changed
        if (_nextLines.Count == _stickyLines.Count)
        {
            var same = true;
            for (var i = 0; i < _nextLines.Count; i++)
            {
                if (_nextLines[i].LineNumber != _stickyLines[i].LineNumber
                    || !string.Equals(_nextLines[i].Text, _stickyLines[i].Text, StringComparison.Ordinal))
                {
                    same = false;
                    break;
                }
            }
            if (same)
            {
                if (_stickyLines.Count == 0 && _overlayActive)
                {
                    _overlayActive = false;
                    _editor.SetOverlay(Id, null);
                }
                return;
            }
        }

        _stickyLines.Clear();
        _stickyLines.AddRange(_nextLines);
        var shouldShow = _stickyLines.Count > 0;
        if (shouldShow)
        {
            _overlayActive = true;
            _editor.SetOverlay(Id, BuildOverlay);
        }
        else if (_overlayActive)
        {
            _overlayActive = false;
            _editor.SetOverlay(Id, null);
        }
    }

    private Node? BuildOverlay()
    {
        if (_stickyLines.Count == 0) return null;
        var rows = new NodeList(_stickyLines.Count);
        foreach (var (ln, text) in _stickyLines)
        {
            var targetLine = ln;
            rows.Add(new UIButton
            {
                Class = "flex items-center gap-3 w-full px-3 py-0.5 text-left font-mono text-xs text-foreground hover:bg-surface-muted cursor-pointer",
                OnClick = _ => { _editor.SetPosition(new TextPosition(targetLine, 1), "stickyScroll"); _editor.RevealLine(targetLine); },
                Children =
                [
                    new UIText(ln.ToString(System.Globalization.CultureInfo.InvariantCulture)) { Class = "min-w-[28px] shrink-0 text-right text-muted tabular-nums select-none" },
                    new UIText(text) { Class = "truncate whitespace-pre" },
                ],
            });
        }
        return new Div
        {
            Style = "position:absolute;top:0;left:0;right:12px;z-index:20;",
            Class = "border-b border-border bg-surface/95 shadow-resting flex flex-col",
            OnPointerDown = e => e.StopPropagation(),
            Children = rows,
        };
    }

    private static int IndentOf(string s, int tabSize)
    {
        var n = 0;
        for (var i = 0; i < s.Length; i++)
        {
            if (s[i] == ' ') n++;
            else if (s[i] == '\t') n += tabSize - (n % tabSize);
            else break;
        }
        return n;
    }

    public void Dispose()
    {
        _editor.DidScrollChange -= OnScrollChanged;
        _editor.DidChangeModelContent -= OnContentChanged;
        _editor.SetOverlay(Id, null);
    }
}

/// <summary>Detects URL links and opens them on Ctrl/Cmd+Click via AwAUI <c>Root.Launcher</c>.</summary>
internal sealed partial class LinkDetector : ICodeEditorContribution
{
    public const string Id = "editor.linkDetector";
    private const string LinkClass = "arc-editor-link";

    public static EditorContributionDescription Description { get; } =
        new(Id, static e => new LinkDetector(e), EditorContributionInstantiation.AfterFirstRender);

    [GeneratedRegex(@"https?://[^\s<>""'`)\]]+", RegexOptions.CultureInvariant)]
    private static partial Regex UrlRegex();

    private readonly CodeEditor _editor;
    private readonly IDisposable _styleReg;
    private string[] _decorationIds = [];
    private readonly List<(TextRange Range, string Url)> _links = [];
    private IDisposable? _debounceTimer;

    private LinkDetector(CodeEditor editor)
    {
        _editor = editor;
        _styleReg = editor.DecorationStyles.Register(LinkClass, new CodeEditorDecorationStyle
        {
            Underline = DecorationUnderlineKind.Solid,
            UnderlineBrush = CodeEditorThemeColor.Link,
        });
        _editor.DidChangeModelContent += OnContentChanged;
        _editor.MouseDown += OnMouseDown;
        Scan();
    }

    private void OnContentChanged(ModelContentChangedEvent _)
    {
        _debounceTimer?.Dispose();
        _debounceTimer = null;
        if (_editor.Root?.Clock is { } clock)
        {
            _debounceTimer = clock.Schedule(TimeSpan.FromMilliseconds(250), Scan);
        }
        else
        {
            Scan();
        }
    }

    private void OnMouseDown(CodeEditorMouseEvent e)
    {
        if ((e.Event.Modifiers & (KeyModifiers.Control | KeyModifiers.Meta)) == 0 || e.Target.Position is not { } pos) return;
        foreach (var (range, url) in _links)
        {
            if (range.ContainsPosition(pos) && Uri.TryCreate(url, UriKind.Absolute, out var uri))
            {
                if (_editor.Root?.Launcher is { } launcher)
                {
                    _ = launcher.LaunchUriAsync(uri);
                    e.Handled = true;
                }
                return;
            }
        }
    }

    private void Scan()
    {
        _debounceTimer = null;
        _links.Clear();
        var model = _editor.Model;
        if (model.IsDisposed()) return;
        var limit = Math.Min(model.GetLineCount(), 2000);
        var decs = new List<ModelDeltaDecoration>();
        var opts = new ModelDecorationOptions("link") { ClassName = LinkClass };
        for (var ln = 1; ln <= limit; ln++)
        {
            var line = model.GetLineContent(ln);
            if (!line.Contains("http", StringComparison.Ordinal)) continue;
            foreach (Match m in UrlRegex().Matches(line))
            {
                var range = new TextRange(ln, m.Index + 1, ln, m.Index + m.Length + 1);
                _links.Add((range, m.Value));
                decs.Add(new ModelDeltaDecoration(range, opts));
            }
        }
        if (decs.Count == 0 && _decorationIds.Length == 0) return;
        _decorationIds = [.. model.DeltaDecorations(_decorationIds, decs)];
    }

    public void Dispose()
    {
        _debounceTimer?.Dispose();
        _debounceTimer = null;
        _editor.DidChangeModelContent -= OnContentChanged;
        _editor.MouseDown -= OnMouseDown;
        if (!_editor.Model.IsDisposed() && _decorationIds.Length > 0) _editor.Model.DeltaDecorations(_decorationIds, []);
        _styleReg.Dispose();
    }
}

/// <summary>F8 / Shift+F8 diagnostic marker navigation widget.</summary>
internal sealed class MarkerController : ICodeEditorContribution
{
    public const string Id = "editor.contrib.markerController";
    public static EditorContributionDescription Description { get; } =
        new(Id, static e => new MarkerController(e), EditorContributionInstantiation.AfterFirstRender);

    public static EditorAction NextMarkerAction { get; } = EditorAction.Create(
        "editor.action.marker.next", "Go to Next Problem", null,
        static (e, _) => e.GetContribution<MarkerController>(Id)?.Move(1),
        new EditorKeybinding((int)KeyCode.F8));

    public static EditorAction PrevMarkerAction { get; } = EditorAction.Create(
        "editor.action.marker.prev", "Go to Previous Problem", null,
        static (e, _) => e.GetContribution<MarkerController>(Id)?.Move(-1),
        new EditorKeybinding(KeyMod.Shift | (int)KeyCode.F8));

    private readonly CodeEditor _editor;
    private Marker? _active;
    private int _activeIndex;
    private int _total;

    private MarkerController(CodeEditor editor) => _editor = editor;

    public void Move(int delta)
    {
        var markers = _editor.MarkerService.Read(new MarkerReadOptions { Resource = _editor.Model.Uri })
            .OrderBy(m => m.StartLineNumber).ThenBy(m => m.StartColumn).ToList();
        if (markers.Count == 0)
        {
            Close();
            return;
        }
        _total = markers.Count;
        var pos = _editor.GetPosition() ?? new TextPosition(1, 1);
        var idx = _active is null
            ? markers.FindIndex(m => m.StartLineNumber > pos.LineNumber || (m.StartLineNumber == pos.LineNumber && m.StartColumn >= pos.Column))
            : (_activeIndex + delta + markers.Count) % markers.Count;
        if (idx < 0) idx = delta > 0 ? 0 : markers.Count - 1;

        _activeIndex = idx;
        _active = markers[idx];
        var range = new TextRange(_active.StartLineNumber, _active.StartColumn, _active.EndLineNumber, _active.EndColumn);
        _editor.SetSelection(new TextSelection(range.StartLineNumber, range.StartColumn, range.EndLineNumber, range.EndColumn), "marker");
        _editor.RevealRangeInCenter(range);
        _editor.SetOverlay(Id, BuildOverlay);
    }

    public void Close()
    {
        _active = null;
        _editor.SetOverlay(Id, null);
    }

    private Node? BuildOverlay()
    {
        if (_active is not { } m) return null;
        var vis = _editor.GetScrolledVisiblePosition(new TextPosition(m.StartLineNumber, m.StartColumn));
        var top = vis is { } v ? v.Top + v.Height + 4 : 32;
        var borderCls = m.Severity == MarkerSeverity.Error ? "border-danger" : m.Severity == MarkerSeverity.Warning ? "border-warning" : "border-accent";
        return new Div
        {
            Style = FormattableString.Invariant($"position:absolute;left:{_editor.Surface.GutterWidth + 8:F0}px;right:20px;top:{top:F0}px;z-index:35;"),
            Class = ArcParts.Cn("rounded-control border-l-4 border bg-surface-raised px-3 py-2 shadow-floating flex items-center justify-between gap-2", borderCls),
            OnPointerDown = e => e.StopPropagation(),
            Children =
            [
                new UIText($"{m.Message} ({_activeIndex + 1}/{_total})") { Class = "text-xs text-foreground flex-1" },
                new Div
                {
                    Class = "flex items-center gap-1",
                    Children =
                    [
                        new UIButton { Class = "px-1.5 py-0.5 text-xs text-secondary hover:bg-surface-muted rounded cursor-pointer", OnClick = _ => Move(-1), Children = [new UIText("↑")] },
                        new UIButton { Class = "px-1.5 py-0.5 text-xs text-secondary hover:bg-surface-muted rounded cursor-pointer", OnClick = _ => Move(1), Children = [new UIText("↓")] },
                        new UIButton { Class = "px-1.5 py-0.5 text-xs text-secondary hover:bg-surface-muted rounded cursor-pointer", OnClick = _ => Close(), Children = [new UIText("×")] },
                    ],
                },
            ],
        };
    }

    public void Dispose() => Close();
}
