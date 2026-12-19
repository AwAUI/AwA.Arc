using System.Globalization;
using System.Text;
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
using AwA.Arc.Editor.Tokens;
using TokenFontStyle = AwA.Arc.Editor.Tokens.FontStyle;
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
        if (_editor.Model.IsDisposed() || _editor.GetPosition() is not { } pos) return;
        Update();
        var pair = _lastPair ?? FindEnclosingBracketPair(_editor.Model, pos);
        if (pair is not { } p) return;

        var target = p.Open.ContainsPosition(pos) && pos != p.Close.Start
            ? p.Close.Start
            : p.Open.Start;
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

    private static (TextRange Open, TextRange Close)? FindEnclosingBracketPair(TextModel model, TextPosition pos)
    {
        var openParens = 0;
        var openBrackets = 0;
        var openBraces = 0;
        TextPosition? foundOpen = null;
        char openChar = '\0';
        char closeChar = '\0';

        for (var ln = pos.LineNumber; ln >= Math.Max(1, pos.LineNumber - 500) && foundOpen is null; ln--)
        {
            var text = model.GetLineSource(ln);
            var startIdx = ln == pos.LineNumber ? Math.Min(text.Length - 1, pos.Column - 2) : text.Length - 1;
            for (var i = startIdx; i >= 0; i--)
            {
                switch (text[i])
                {
                    case ')': openParens++; break;
                    case ']': openBrackets++; break;
                    case '}': openBraces++; break;
                    case '(':
                        if (openParens == 0) { foundOpen = new TextPosition(ln, i + 1); openChar = '('; closeChar = ')'; }
                        else openParens--;
                        break;
                    case '[':
                        if (openBrackets == 0) { foundOpen = new TextPosition(ln, i + 1); openChar = '['; closeChar = ']'; }
                        else openBrackets--;
                        break;
                    case '{':
                        if (openBraces == 0) { foundOpen = new TextPosition(ln, i + 1); openChar = '{'; closeChar = '}'; }
                        else openBraces--;
                        break;
                }
                if (foundOpen is not null) break;
            }
        }

        if (foundOpen is not { } openPos) return null;

        var openRange = new TextRange(openPos.LineNumber, openPos.Column, openPos.LineNumber, openPos.Column + 1);
        var depth = 0;
        var lineCount = model.GetLineCount();
        for (var ln = openPos.LineNumber; ln <= Math.Min(lineCount, openPos.LineNumber + 500); ln++)
        {
            var text = model.GetLineSource(ln);
            var startIdx = ln == openPos.LineNumber ? openPos.Column - 1 : 0;
            for (var i = startIdx; i < text.Length; i++)
            {
                if (text[i] == openChar) depth++;
                else if (text[i] == closeChar && --depth == 0)
                {
                    return (openRange, new TextRange(ln, i + 1, ln, i + 2));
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
            var line = _editor.Model.GetLineContent(primary.Position.LineNumber);
            if (line.Length == 0) return;
            var idx = Math.Clamp(primary.Position.Column - 1, 0, line.Length - 1);
            if (!IsIdentifierChar(line[idx]) && idx > 0 && IsIdentifierChar(line[idx - 1])) idx--;
            if (!IsIdentifierChar(line[idx])) return;
            var start = idx;
            var end = idx + 1;
            while (start > 0 && IsIdentifierChar(line[start - 1])) start--;
            while (end < line.Length && IsIdentifierChar(line[end])) end++;
            _editor.SetSelection(new TextSelection(primary.Position.LineNumber, start + 1, primary.Position.LineNumber, end + 1), "multiCursor");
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

    private static bool IsIdentifierChar(char c) => char.IsLetterOrDigit(c) || c == '_';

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
        static (e, _) => ToggleLineComment(e),
        new EditorKeybinding(KeyMod.CtrlCmd | (int)KeyCode.Slash));

    public static EditorAction ToggleBlockCommentAction { get; } = EditorAction.Create(
        "editor.action.blockComment", "Toggle Block Comment", EditorContextKeys.Writable,
        static (e, _) => ToggleBlockComment(e),
        new EditorKeybinding(KeyMod.Shift | KeyMod.Alt | (int)KeyCode.KeyA));

    public static EditorAction DeleteLinesAction { get; } = EditorAction.Create(
        "editor.action.deleteLines", "Delete Line", EditorContextKeys.Writable,
        static (e, _) => DeleteLines(e),
        new EditorKeybinding(KeyMod.CtrlCmd | KeyMod.Shift | (int)KeyCode.KeyK));

    public static EditorAction MoveLinesUpAction { get; } = EditorAction.Create(
        "editor.action.moveLinesUpAction", "Move Line Up", EditorContextKeys.Writable,
        static (e, _) => MoveLines(e, down: false),
        new EditorKeybinding(KeyMod.Alt | (int)KeyCode.UpArrow));

    public static EditorAction MoveLinesDownAction { get; } = EditorAction.Create(
        "editor.action.moveLinesDownAction", "Move Line Down", EditorContextKeys.Writable,
        static (e, _) => MoveLines(e, down: true),
        new EditorKeybinding(KeyMod.Alt | (int)KeyCode.DownArrow));

    public static EditorAction CopyLinesUpAction { get; } = EditorAction.Create(
        "editor.action.copyLinesUpAction", "Copy Line Up", EditorContextKeys.Writable,
        static (e, _) => CopyLines(e, down: false),
        new EditorKeybinding(KeyMod.Shift | KeyMod.Alt | (int)KeyCode.UpArrow));

    public static EditorAction CopyLinesDownAction { get; } = EditorAction.Create(
        "editor.action.copyLinesDownAction", "Copy Line Down", EditorContextKeys.Writable,
        static (e, _) => CopyLines(e, down: true),
        new EditorKeybinding(KeyMod.Shift | KeyMod.Alt | (int)KeyCode.DownArrow));

    public static EditorAction InsertLineAfterAction { get; } = EditorAction.Create(
        "editor.action.insertLineAfter", "Insert Line Below", EditorContextKeys.Writable,
        static (e, _) => InsertLineBelow(e),
        new EditorKeybinding(KeyMod.CtrlCmd | (int)KeyCode.Enter));

    public static EditorAction InsertLineBeforeAction { get; } = EditorAction.Create(
        "editor.action.insertLineBefore", "Insert Line Above", EditorContextKeys.Writable,
        static (e, _) => InsertLineAbove(e),
        new EditorKeybinding(KeyMod.CtrlCmd | KeyMod.Shift | (int)KeyCode.Enter));

    public static EditorAction IndentLinesAction { get; } = EditorAction.Create(
        "editor.action.indentLines", "Indent Line", EditorContextKeys.Writable,
        static (e, _) => IndentLines(e),
        new EditorKeybinding(KeyMod.CtrlCmd | (int)KeyCode.BracketRight));

    public static EditorAction OutdentLinesAction { get; } = EditorAction.Create(
        "editor.action.outdentLines", "Outdent Line", EditorContextKeys.Writable,
        static (e, _) => OutdentLines(e),
        new EditorKeybinding(KeyMod.CtrlCmd | (int)KeyCode.BracketLeft));

    public static EditorAction SortLinesAscendingAction { get; } = EditorAction.Create(
        "editor.action.sortLinesAscending", "Sort Lines Ascending", EditorContextKeys.Writable,
        static (e, _) => SortLinesAscending(e));

    public static EditorAction TrimTrailingWhitespaceAction { get; } = EditorAction.Create(
        "editor.action.trimTrailingWhitespace", "Trim Trailing Whitespace", EditorContextKeys.Writable,
        static (e, _) => TrimTrailingWhitespace(e),
        new EditorKeybinding(KeyCodes.KeyChord(KeyMod.CtrlCmd | (int)KeyCode.KeyK, KeyMod.CtrlCmd | (int)KeyCode.KeyX)));

    private static bool CanEdit(CodeEditor editor) =>
        !editor.IsEffectiveReadOnly && !editor.Model.IsDisposed() && editor.ViewModel is not null && editor.GetSelections().Count > 0;

    internal static void ToggleLineComment(CodeEditor editor)
    {
        if (!CanEdit(editor)) return;
        var comments = editor.LanguageConfigurationService.GetLanguageConfiguration(editor.Model.GetLanguageId()).Comments;
        if (!string.IsNullOrEmpty(comments?.LineCommentToken))
        {
            CommentOperations.CommentLine(editor, LineCommentType.Toggle, "editor.action.commentLine");
            return;
        }
        if (!string.IsNullOrEmpty(comments?.BlockCommentStartToken) && !string.IsNullOrEmpty(comments.BlockCommentEndToken))
        {
            CommentOperations.BlockComment(editor, "editor.action.commentLine");
            return;
        }

        // Plaintext / unconfigured language fallback using "//".
        const string token = "//";
        var sels = editor.GetSelections();
        var visited = new HashSet<int>();
        var lines = new List<int>();
        foreach (var s in sels)
        {
            for (var ln = s.StartLineNumber; ln <= s.EndLineNumber; ln++)
            {
                if (visited.Add(ln)) lines.Add(ln);
            }
        }
        if (lines.Count == 0) return;

        var nonEmptyLines = lines.Where(ln => !string.IsNullOrWhiteSpace(editor.Model.GetLineContent(ln))).ToList();
        var targetLines = nonEmptyLines.Count > 0 ? nonEmptyLines : lines;
        var allCommented = targetLines.All(ln => editor.Model.GetLineContent(ln).TrimStart().StartsWith(token, StringComparison.Ordinal));
        var edits = new List<SingleEditOperation>(targetLines.Count);
        foreach (var ln in targetLines)
        {
            var content = editor.Model.GetLineContent(ln);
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
        editor.PushUndoStop();
        editor.ExecuteEdits("editor.action.commentLine", edits);
        editor.PushUndoStop();
    }

    internal static void ToggleBlockComment(CodeEditor editor)
    {
        if (!CanEdit(editor)) return;
        var comments = editor.LanguageConfigurationService.GetLanguageConfiguration(editor.Model.GetLanguageId()).Comments;
        if (!string.IsNullOrEmpty(comments?.BlockCommentStartToken) && !string.IsNullOrEmpty(comments.BlockCommentEndToken))
        {
            CommentOperations.BlockComment(editor, "editor.action.blockComment");
            return;
        }

        // Plaintext / unconfigured language fallback using "/* */".
        var sels = editor.GetSelections();
        var edits = new List<SingleEditOperation>(sels.Count);
        foreach (var s in sels)
        {
            var text = editor.Model.GetValueInRange(s.Range);
            if (text.StartsWith("/*", StringComparison.Ordinal) && text.EndsWith("*/", StringComparison.Ordinal) && text.Length >= 4)
            {
                var inner = text[2..^2];
                if (inner.StartsWith(' ') && inner.EndsWith(' ') && inner.Length >= 2) inner = inner[1..^1];
                edits.Add(new SingleEditOperation(s.Range, inner));
            }
            else
            {
                var replacement = text.Length == 0 ? "/*  */" : $"/* {text} */";
                edits.Add(new SingleEditOperation(s.Range, replacement));
            }
        }
        editor.PushUndoStop();
        editor.ExecuteEdits("editor.action.blockComment", edits);
        editor.PushUndoStop();
    }

    internal static void MoveLines(CodeEditor editor, bool down)
    {
        if (!CanEdit(editor)) return;
        LinesOperations.MoveLines(editor, down, down ? "editor.action.moveLinesDownAction" : "editor.action.moveLinesUpAction");
    }

    internal static void CopyLines(CodeEditor editor, bool down)
    {
        if (!CanEdit(editor)) return;
        LinesOperations.CopyLines(editor, down, down ? "editor.action.copyLinesDownAction" : "editor.action.copyLinesUpAction");
    }

    internal static void DeleteLines(CodeEditor editor)
    {
        if (!CanEdit(editor)) return;
        LinesOperations.DeleteLines(editor, "editor.action.deleteLines");
    }

    internal static void InsertLineBelow(CodeEditor editor)
    {
        if (!CanEdit(editor)) return;
        LinesOperations.InsertLineAfter(editor, "editor.action.insertLineAfter");
        editor.PushUndoStop();
    }

    internal static void InsertLineAbove(CodeEditor editor)
    {
        if (!CanEdit(editor)) return;
        LinesOperations.InsertLineBefore(editor, "editor.action.insertLineBefore");
        editor.PushUndoStop();
    }

    internal static void IndentLines(CodeEditor editor)
    {
        if (!CanEdit(editor)) return;
        LinesOperations.IndentLines(editor, "editor.action.indentLines");
    }

    internal static void OutdentLines(CodeEditor editor)
    {
        if (!CanEdit(editor)) return;
        LinesOperations.OutdentLines(editor);
    }

    internal static void SortLinesAscending(CodeEditor editor)
    {
        if (!CanEdit(editor)) return;
        LinesOperations.SortLines(editor, descending: false, "editor.action.sortLinesAscending");
    }

    internal static void TrimTrailingWhitespace(CodeEditor editor)
    {
        if (!CanEdit(editor)) return;
        LinesOperations.TrimTrailingWhitespace(editor, null, "editor.action.trimTrailingWhitespace");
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
        ToggleBlockCommentAction,
        DeleteLinesAction,
        MoveLinesUpAction,
        MoveLinesDownAction,
        CopyLinesUpAction,
        CopyLinesDownAction,
        InsertLineAfterAction,
        InsertLineBeforeAction,
        IndentLinesAction,
        OutdentLinesAction,
        SortLinesAscendingAction,
        TrimTrailingWhitespaceAction,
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
    private const int MaxUpwardScanLines = 2000;
    private const int MaxBraceHeaderLookback = 20;
    private const int MaxNamespaceScanLine = 50;
    private const int MaxDisplayedLineChars = 512;

    public static EditorContributionDescription Description { get; } =
        new(Id, static e => new StickyScrollController(e), EditorContributionInstantiation.AfterFirstRender);

    private readonly CodeEditor _editor;
    private readonly List<(int LineNumber, string Text)> _stickyLines = [];
    private readonly List<(int LineNumber, string Text)> _nextLines = [];
    private readonly List<(int LineNumber, string Text)> _candidates = [];
    private readonly List<(int LineNumber, string Text)> _bestCandidates = [];
    private bool _overlayActive;
    private double _lastScrollTop = double.NaN;
    private double _lastLineHeight = -1;
    private int _lastModelVersion = -1;
    private int _lastMaxLines = -1;

    private StickyScrollController(CodeEditor editor)
    {
        _editor = editor;
        _editor.DidScrollChange += OnScrollChanged;
        _editor.DidChangeModelContent += OnContentChanged;
        _editor.DidChangeModelTokens += OnTokensChanged;
        _editor.DidChangeConfiguration += OnConfigurationChanged;
        _editor.DidChangeTheme += OnThemeChanged;
        _editor.DidLayoutChange += OnLayoutChanged;
        _editor.DidChangeModelLanguage += OnLanguageChanged;
        _editor.DidChangeViewZones += OnViewZonesChanged;
        _editor.DidChangeHiddenAreas += OnHiddenAreasChanged;
        Recompute();
    }

    public IReadOnlyList<(int LineNumber, string Text)> StickyLines => _stickyLines;
    internal double VisibleHeight => _overlayActive && _stickyLines.Count > 0 ? _stickyLines.Count * _editor.Surface.LineHeight + 1.0 : 0.0;

    private void OnScrollChanged(AwA.Arc.Editor.ViewModel.ScrollChangedEvent e)
    {
        if (e.ScrollTopChanged) Recompute();
    }

    private void OnContentChanged(ModelContentChangedEvent _) => Recompute();

    private void OnTokensChanged(ModelTokensChangedEvent e)
    {
        if (!_overlayActive || _stickyLines.Count == 0 || e.Ranges.Count == 0) return;
        for (var i = 0; i < _stickyLines.Count; i++)
        {
            var ln = _stickyLines[i].LineNumber;
            for (var r = 0; r < e.Ranges.Count; r++)
            {
                var range = e.Ranges[r];
                if (ln >= range.FromLineNumber && ln <= range.ToLineNumber)
                {
                    _editor.InvalidateOverlays();
                    return;
                }
            }
        }
    }

    private void OnConfigurationChanged(object? _) => Recompute(forceOverlayRefresh: true);

    private void OnThemeChanged(object? _)
    {
        if (_overlayActive && _stickyLines.Count > 0) _editor.InvalidateOverlays();
    }

    private void OnLayoutChanged(Size _)
    {
        _lastScrollTop = double.NaN;
        Recompute(forceOverlayRefresh: _overlayActive && _stickyLines.Count > 0);
    }

    private void OnLanguageChanged(ModelLanguageChangedEvent _)
    {
        _lastScrollTop = double.NaN;
        Recompute(forceOverlayRefresh: true);
    }

    private void OnViewZonesChanged(object? _)
    {
        _lastScrollTop = double.NaN;
        Recompute();
    }

    private void OnHiddenAreasChanged(object? _)
    {
        _lastScrollTop = double.NaN;
        Recompute();
    }

    private void Recompute(bool forceOverlayRefresh = false)
    {
        if (!_editor.StickyScroll || _editor.ViewModel is not { } vm || _editor.Model.IsDisposed())
        {
            _lastScrollTop = double.NaN;
            _lastLineHeight = -1;
            _lastModelVersion = -1;
            _lastMaxLines = -1;
            _nextLines.Clear();
            ApplyNextLines(forceOverlayRefresh: false);
            return;
        }

        var surface = _editor.Surface;
        var lineHeight = Math.Max(1.0, surface.LineHeight);
        var scrollTop = vm.ViewLayout.GetCurrentScrollTop();
        var model = _editor.Model;
        var ver = model.GetVersionId();
        var maxLines = Math.Clamp(_editor.StickyScrollMaxLineCount, 1, 10);

        if (scrollTop < lineHeight)
        {
            _lastScrollTop = scrollTop;
            _lastLineHeight = lineHeight;
            _lastModelVersion = ver;
            _lastMaxLines = maxLines;
            _nextLines.Clear();
            ApplyNextLines(forceOverlayRefresh: false);
            return;
        }

        if (!forceOverlayRefresh
            && !double.IsNaN(_lastScrollTop)
            && Math.Abs(scrollTop - _lastScrollTop) < 0.5
            && Math.Abs(lineHeight - _lastLineHeight) < 0.01
            && ver == _lastModelVersion
            && maxLines == _lastMaxLines)
        {
            return;
        }

        _lastScrollTop = scrollTop;
        _lastLineHeight = lineHeight;
        _lastModelVersion = ver;
        _lastMaxLines = maxLines;

        var viewLineCount = Math.Max(1, vm.GetLineCount());
        var topViewLine = Math.Clamp(vm.ViewLayout.GetLineNumberAtVerticalOffset(scrollTop), 1, viewLineCount);
        var topModelLine = vm.CoordinatesConverter.ConvertViewPositionToModelPosition(new TextPosition(topViewLine, 1)).LineNumber;
        var tabSize = Math.Max(1, model.GetOptions().TabSize);
        var languageId = model.GetLanguageId();

        // Monaco-style fixed-point convergence at the bottom edge of the sticky widget:
        // recompute enclosing scopes at scrollTop + stickyCount * lineHeight until the sticky set stabilizes,
        // dropping scopes that have already closed or scrolled past the sticky bottom edge.
        var stickyCount = 0;
        var seenCounts = 0u;
        var hasBest = false;
        var oscillated = false;
        _nextLines.Clear();
        _bestCandidates.Clear();

        for (var iter = 0; iter < 6; iter++)
        {
            var effectiveScrollTop = scrollTop + stickyCount * lineHeight;
            var effectiveViewLine = Math.Clamp(vm.ViewLayout.GetLineNumberAtVerticalOffset(effectiveScrollTop), 1, viewLineCount);
            var effectiveModelLine = vm.CoordinatesConverter.ConvertViewPositionToModelPosition(new TextPosition(effectiveViewLine, 1)).LineNumber;

            ComputeEnclosingCandidates(model, topModelLine, effectiveModelLine, maxLines, tabSize, languageId, _candidates);

            if (_candidates.Count == stickyCount)
            {
                _nextLines.Clear();
                _nextLines.AddRange(_candidates);
                oscillated = false;
                break;
            }

            if (iter >= 1 && (!hasBest || _candidates.Count < _bestCandidates.Count))
            {
                _bestCandidates.Clear();
                _bestCandidates.AddRange(_candidates);
                hasBest = true;
            }

            var nextCount = _candidates.Count;
            if (nextCount < 32 && (seenCounts & (1u << nextCount)) != 0)
            {
                oscillated = true;
                break;
            }

            if (stickyCount < 32)
            {
                seenCounts |= 1u << stickyCount;
            }
            stickyCount = nextCount;
            _nextLines.Clear();
            _nextLines.AddRange(_candidates);
        }

        if (oscillated && hasBest)
        {
            _nextLines.Clear();
            _nextLines.AddRange(_bestCandidates);
        }

        ApplyNextLines(forceOverlayRefresh);
    }

    private static void ComputeEnclosingCandidates(
        TextModel model,
        int topModelLine,
        int effectiveModelLine,
        int maxLines,
        int tabSize,
        string languageId,
        List<(int LineNumber, string Text)> output)
    {
        output.Clear();
        var lineCount = model.GetLineCount();

        // Determine current scope indentation at effectiveModelLine (if blank, look ahead to the next non-blank line)
        var curIndent = int.MaxValue;
        var topSpan = model.GetLineContentSpan(effectiveModelLine);
        if (!IsBlank(topSpan))
        {
            curIndent = IndentOf(topSpan, tabSize);
        }
        else
        {
            var lookAheadLimit = Math.Min(lineCount, effectiveModelLine + 20);
            for (var k = effectiveModelLine + 1; k <= lookAheadLimit; k++)
            {
                var nextSpan = model.GetLineContentSpan(k);
                if (IsBlank(nextSpan)) continue;
                var nextIndent = IndentOf(nextSpan, tabSize);
                curIndent = IsBareClosingPunctuation(nextSpan.Trim()) ? nextIndent + 1 : nextIndent;
                break;
            }
        }

        // Walk upward collecting strictly decreasing indent declaration headers
        var minScanLine = Math.Max(1, effectiveModelLine - MaxUpwardScanLines);
        for (var ln = effectiveModelLine - 1; ln >= minScanLine; ln--)
        {
            var span = model.GetLineContentSpan(ln);
            if (IsBlank(span)) continue;
            var ind = IndentOf(span, tabSize);
            if (ind >= curIndent) continue;

            var trimmed = span.Trim();
            if (IsPureCommentLine(trimmed, languageId)) continue;

            if (IsBareClosingPunctuation(trimmed) || StartsWithClosingBrace(trimmed))
            {
                // Do not descend into a previously closed sibling block
                curIndent = ind;
                if (curIndent == 0) break;
                continue;
            }

            if (IsBareOpeningBrace(trimmed))
            {
                // Allman-style opening brace: pin the declaration header immediately above it
                var headerLine = FindDeclarationHeaderAbove(model, ln, ind, tabSize, languageId);
                if (headerLine > 0)
                {
                    var headerText = model.GetLineContent(headerLine);
                    var headerIndent = IndentOf(headerText.AsSpan(), tabSize);
                    output.Add((headerLine, headerText));
                    curIndent = Math.Min(ind, headerIndent);
                    ln = headerLine;
                }
                else
                {
                    curIndent = ind;
                }
                if (curIndent == 0) break;
                continue;
            }

            if (IsBarePunctuationLine(trimmed) || IsAttributeOrDecoratorLine(trimmed)) continue;

            output.Add((ln, model.GetLineContent(ln)));
            curIndent = ind;
            if (ind == 0) break;
        }

        output.Reverse();

        // File-scoped namespace support: prepend top-level `namespace ...;` when outermost header is at indent 0
        var checkNamespace = false;
        var searchMaxLine = 0;
        if (output.Count > 0)
        {
            var outermost = output[0];
            if (IndentOf(outermost.Text.AsSpan(), tabSize) == 0
                && !IsFileScopedNamespace(outermost.Text.AsSpan().Trim())
                && outermost.LineNumber > 1)
            {
                checkNamespace = true;
                searchMaxLine = Math.Min(MaxNamespaceScanLine, outermost.LineNumber - 1);
            }
        }
        else if (effectiveModelLine > 1)
        {
            checkNamespace = true;
            searchMaxLine = Math.Min(MaxNamespaceScanLine, effectiveModelLine - 1);
        }

        if (checkNamespace)
        {
            for (var nsLine = searchMaxLine; nsLine >= 1; nsLine--)
            {
                var nsSpan = model.GetLineContentSpan(nsLine);
                if (IsBlank(nsSpan) || IndentOf(nsSpan, tabSize) != 0) continue;
                if (IsFileScopedNamespace(nsSpan.Trim()))
                {
                    output.Insert(0, (nsLine, model.GetLineContent(nsLine)));
                    break;
                }
            }
        }

        // Drop candidates already visible at/below topModelLine or effectiveModelLine,
        // or whose block has already closed before effectiveModelLine.
        for (var i = output.Count - 1; i >= 0; i--)
        {
            var (headerLine, headerText) = output[i];
            if (headerLine >= topModelLine
                || headerLine >= effectiveModelLine
                || IsScopeClosedBefore(model, headerLine, headerText, effectiveModelLine, tabSize, languageId))
            {
                output.RemoveAt(i);
            }
        }

        while (output.Count > maxLines)
        {
            output.RemoveAt(output.Count - 1);
        }
    }

    private static bool StartsWithClosingBrace(ReadOnlySpan<char> trimmed) =>
        !trimmed.IsEmpty && trimmed[0] == '}';

    private static bool IsScopeClosedBefore(
        TextModel model,
        int headerLine,
        string headerText,
        int effectiveModelLine,
        int tabSize,
        string languageId)
    {
        var headerTrimmed = headerText.AsSpan().Trim();
        if (IsFileScopedNamespace(headerTrimmed))
        {
            return false;
        }

        if (IsSelfClosedSingleLineBlock(headerTrimmed))
        {
            return true;
        }

        var headerIndent = IndentOf(headerText.AsSpan(), tabSize);
        var scanEnd = Math.Min(effectiveModelLine - 1, headerLine + MaxUpwardScanLines);
        for (var ln = headerLine + 1; ln <= scanEnd; ln++)
        {
            var span = model.GetLineContentSpan(ln);
            if (IsBlank(span)) continue;
            var trimmed = span.Trim();
            if (IsPureCommentLine(trimmed, languageId)) continue;
            if (StartsWithClosingBrace(trimmed) && IndentOf(span, tabSize) <= headerIndent)
            {
                return true;
            }
        }

        return false;
    }

    private static bool IsSelfClosedSingleLineBlock(ReadOnlySpan<char> trimmed)
    {
        var openBraces = 0;
        var closeBraces = 0;
        var quote = '\0';
        var escaped = false;
        var lastSignificant = '\0';

        for (var i = 0; i < trimmed.Length; i++)
        {
            var ch = trimmed[i];
            if (quote != '\0')
            {
                if (escaped) { escaped = false; continue; }
                if (ch == '\\') { escaped = true; continue; }
                if (ch == quote) quote = '\0';
                continue;
            }
            if (ch == '/' && i + 1 < trimmed.Length && trimmed[i + 1] == '/')
            {
                break;
            }
            if (ch is '"' or '\'')
            {
                quote = ch;
                lastSignificant = ch;
                continue;
            }
            if (ch == '{') openBraces++;
            else if (ch == '}') closeBraces++;
            if (!char.IsWhiteSpace(ch)) lastSignificant = ch;
        }

        return openBraces > 0
            && openBraces == closeBraces
            && (lastSignificant == '}' || lastSignificant == ';' || lastSignificant == ',');
    }

    private static int FindDeclarationHeaderAbove(TextModel model, int braceLine, int braceIndent, int tabSize, string languageId)
    {
        var minLine = Math.Max(1, braceLine - MaxBraceHeaderLookback);
        for (var cand = braceLine - 1; cand >= minLine; cand--)
        {
            var span = model.GetLineContentSpan(cand);
            if (IsBlank(span)) continue;
            var trimmed = span.Trim();
            if (IsPureCommentLine(trimmed, languageId)) continue;
            if (IsBarePunctuationLine(trimmed)) continue;
            if (IsAttributeOrDecoratorLine(trimmed)) continue;

            var candIndent = IndentOf(span, tabSize);
            if (candIndent <= braceIndent)
            {
                return cand;
            }
        }
        return -1;
    }

    private void ApplyNextLines(bool forceOverlayRefresh)
    {
        // Only invalidate overlay & trigger CodeEditor.Build() when sticky scope headers actually changed (or refresh forced)
        if (!forceOverlayRefresh && _nextLines.Count == _stickyLines.Count)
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
        if (_stickyLines.Count == 0 || _editor.Model.IsDisposed()) return null;

        var surface = _editor.Surface;
        var palette = surface.Palette;
        var rightInset = surface.MinimapWidth + surface.OverviewWidth;
        var bgHex = FormatHexRgb(palette.Background);
        var dividerColor = palette.ChromeDivider.A > 0
            ? palette.ChromeDivider
            : (palette.GutterBorder.A > 0 ? palette.GutterBorder : Color.FromRgba(0x2B, 0x2B, 0x2B, 0xFF));
        var dividerCss = FormatCssColor(dividerColor);
        var lineNumHex = FormatHexRgb(palette.LineNumber);
        var fgHex = FormatHexRgb(palette.Foreground);
        var lineHeight = surface.LineHeight;
        var fontSize = surface.Metrics.FontSize;
        var fontFamily = FormatCssFontFamily(_editor.EffectiveFontFamilies);
        var gutterWidth = surface.GutterWidth;
        var lineNumRightPad = surface.GutterLineNumberRightPadding;
        var tabSize = Math.Max(1, _editor.Model.GetOptions().TabSize);
        var showLineNumbers = _editor.ShowLineNumbers;
        var rowHoverClass = palette.IsDark ? "hover:bg-[#2a2d2e]" : "hover:bg-surface-muted";

        var rowStyle = string.Create(
            CultureInfo.InvariantCulture,
            $"display:flex;flex-direction:row;align-items:center;justify-content:flex-start;width:100%;height:{lineHeight:0.##}px;padding:0;margin:0;border:none;border-radius:0;background:transparent;text-align:left;cursor:pointer;overflow:hidden;");
        var lineNumStyle = string.Create(
            CultureInfo.InvariantCulture,
            $"width:{gutterWidth:0.##}px;padding-right:{lineNumRightPad:0.##}px;box-sizing:border-box;text-align:right;flex-shrink:0;color:{lineNumHex};font-family:{fontFamily};font-size:{fontSize:0.##}px;line-height:{lineHeight:0.##}px;user-select:none;");
        var codeCellStyle = string.Create(
            CultureInfo.InvariantCulture,
            $"display:flex;flex-direction:row;align-items:center;justify-content:flex-start;white-space:pre;overflow:hidden;flex:1;min-width:0;height:{lineHeight:0.##}px;font-family:{fontFamily};font-size:{fontSize:0.##}px;line-height:{lineHeight:0.##}px;");

        var rows = new NodeList(_stickyLines.Count);
        foreach (var (ln, text) in _stickyLines)
        {
            var targetLine = ln;
            var lineNumText = showLineNumbers ? ln.ToString(CultureInfo.InvariantCulture) : string.Empty;
            var lineNumNode = new UIText(lineNumText)
            {
                Style = lineNumStyle,
            };
            lineNumNode.Attributes["data-slot"] = "arc-sticky-scroll-line-number";

            var codeCell = new Div
            {
                Style = codeCellStyle,
                Children = BuildSyntaxSpans(ln, text, tabSize, fgHex),
            };
            codeCell.Attributes["data-slot"] = "arc-sticky-scroll-code";

            var row = new Div
            {
                Class = rowHoverClass,
                Style = rowStyle,
                OnClick = e =>
                {
                    e.StopPropagation();
                    _editor.SetPosition(new TextPosition(targetLine, 1), "stickyScroll");
                    _editor.RevealLine(targetLine);
                },
                Children = [lineNumNode, codeCell],
            };
            row.Attributes["data-slot"] = "arc-sticky-scroll-row";
            row.Attributes["data-line"] = ln.ToString(CultureInfo.InvariantCulture);
            rows.Add(row);
        }

        var containerStyle = string.Create(
            CultureInfo.InvariantCulture,
            $"position:absolute;top:0;left:0;right:{rightInset:0.##}px;z-index:20;background-color:{bgHex};border-bottom:1px solid {dividerCss};box-shadow:0 3px 6px rgba(0,0,0,0.35);display:flex;flex-direction:column;align-items:stretch;overflow:hidden;");
        var container = new Div
        {
            Style = containerStyle,
            OnPointerDown = e => e.StopPropagation(),
            Children = rows,
        };
        container.Attributes["data-slot"] = "arc-sticky-scroll";
        return container;
    }

    private NodeList BuildSyntaxSpans(int lineNumber, string text, int tabSize, string fallbackFgHex)
    {
        var maxLen = Math.Min(text.Length, MaxDisplayedLineChars);
        if (maxLen == 0) return [];

        var model = _editor.Model;
        if (!model.IsDisposed() && lineNumber >= 1 && lineNumber <= model.GetLineCount())
        {
            if (!model.Tokenization.HasAccurateTokensForLine(lineNumber) && lineNumber <= 500)
            {
                model.Tokenization.ForceTokenization(lineNumber);
            }

            var tokens = model.Tokenization.GetLineTokens(lineNumber);
            var tokenCount = tokens.GetCount();
            if (tokenCount > 0)
            {
                var spans = new NodeList(Math.Min(tokenCount, 32));
                var sb = new StringBuilder(32);
                string? activeHex = null;
                var activeFontStyle = TokenFontStyle.None;
                var visualCol = 0;

                for (var i = 0; i < tokenCount; i++)
                {
                    var start = Math.Clamp(tokens.GetStartOffset(i), 0, maxLen);
                    var end = Math.Clamp(tokens.GetEndOffset(i), start, maxLen);
                    if (end <= start) continue;

                    var color = _editor.Surface.ResolveTokenColor((int)tokens.GetForeground(i));
                    var hex = FormatHexRgb(color);
                    var fontStyle = TokenMetadata.GetFontStyle(tokens.GetMetadata(i)) & (TokenFontStyle.Bold | TokenFontStyle.Italic);

                    if (activeHex is not null && (!string.Equals(activeHex, hex, StringComparison.Ordinal) || activeFontStyle != fontStyle))
                    {
                        EmitTokenSpan(spans, sb.ToString(), activeHex, activeFontStyle);
                        sb.Clear();
                    }

                    activeHex = hex;
                    activeFontStyle = fontStyle;
                    AppendExpandedTabs(sb, text.AsSpan(start, end - start), tabSize, ref visualCol);
                    if (end >= maxLen) break;
                }

                if (activeHex is not null && sb.Length > 0)
                {
                    EmitTokenSpan(spans, sb.ToString(), activeHex, activeFontStyle);
                }

                if (spans.Count > 0) return spans;
            }
        }

        var fallbackSb = new StringBuilder(maxLen);
        var fallbackCol = 0;
        AppendExpandedTabs(fallbackSb, text.AsSpan(0, maxLen), tabSize, ref fallbackCol);
        var fallbackList = new NodeList(1);
        EmitTokenSpan(fallbackList, fallbackSb.ToString(), fallbackFgHex, TokenFontStyle.None);
        return fallbackList;
    }

    private static void EmitTokenSpan(NodeList spans, string content, string colorHex, TokenFontStyle fontStyle)
    {
        if (content.Length == 0) return;
        var extra = fontStyle switch
        {
            TokenFontStyle.Bold => "font-weight:bold;",
            TokenFontStyle.Italic => "font-style:italic;",
            TokenFontStyle.Bold | TokenFontStyle.Italic => "font-weight:bold;font-style:italic;",
            _ => string.Empty,
        };
        var node = new UIText(content)
        {
            Style = $"color:{colorHex};white-space:pre;flex-shrink:0;{extra}",
        };
        node.Attributes["data-slot"] = "arc-sticky-scroll-token";
        spans.Add(node);
    }

    private static void AppendExpandedTabs(StringBuilder sb, ReadOnlySpan<char> slice, int tabSize, ref int visualCol)
    {
        for (var i = 0; i < slice.Length; i++)
        {
            var ch = slice[i];
            if (ch == '\t')
            {
                var spaces = tabSize - (visualCol % tabSize);
                sb.Append(' ', spaces);
                visualCol += spaces;
            }
            else
            {
                sb.Append(ch);
                visualCol++;
            }
        }
    }

    private static bool IsBlank(ReadOnlySpan<char> s)
    {
        for (var i = 0; i < s.Length; i++)
        {
            if (!char.IsWhiteSpace(s[i])) return false;
        }
        return true;
    }

    private static int IndentOf(ReadOnlySpan<char> s, int tabSize)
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

    private static bool IsBareOpeningBrace(ReadOnlySpan<char> trimmed) =>
        trimmed.Length == 1 && trimmed[0] == '{';

    private static bool IsBareClosingPunctuation(ReadOnlySpan<char> trimmed) =>
        trimmed.SequenceEqual("}")
        || trimmed.SequenceEqual("};")
        || trimmed.SequenceEqual("},")
        || trimmed.SequenceEqual(")")
        || trimmed.SequenceEqual(");")
        || trimmed.SequenceEqual("),")
        || trimmed.SequenceEqual("]")
        || trimmed.SequenceEqual("];")
        || trimmed.SequenceEqual("],");

    private static bool IsBarePunctuationLine(ReadOnlySpan<char> trimmed) =>
        IsBareOpeningBrace(trimmed)
        || IsBareClosingPunctuation(trimmed)
        || (trimmed.Length == 1 && trimmed[0] is '(' or '[');

    private static bool IsPureCommentLine(ReadOnlySpan<char> trimmed, string languageId)
    {
        if (trimmed.IsEmpty) return false;
        if (trimmed.StartsWith("//", StringComparison.Ordinal)
            || trimmed.StartsWith("/*", StringComparison.Ordinal)
            || trimmed.StartsWith("*/", StringComparison.Ordinal))
        {
            return true;
        }
        if (!string.Equals(languageId, "markdown", StringComparison.OrdinalIgnoreCase))
        {
            if (trimmed.Length == 1 && trimmed[0] == '*') return true;
            if (trimmed.StartsWith("* ", StringComparison.Ordinal) || trimmed.StartsWith("*\t", StringComparison.Ordinal))
            {
                return true;
            }
        }
        return false;
    }

    private static bool IsAttributeOrDecoratorLine(ReadOnlySpan<char> trimmed) =>
        (trimmed.Length >= 2 && trimmed[0] == '[' && trimmed[^1] == ']')
        || (trimmed.Length >= 2 && trimmed[0] == '@');

    private static bool IsFileScopedNamespace(ReadOnlySpan<char> trimmed)
    {
        if (!trimmed.StartsWith("namespace ", StringComparison.Ordinal)
            && !trimmed.StartsWith("namespace\t", StringComparison.Ordinal))
        {
            return false;
        }
        var commentIdx = trimmed.IndexOf("//", StringComparison.Ordinal);
        if (commentIdx >= 0) trimmed = trimmed[..commentIdx].TrimEnd();
        return trimmed.EndsWith(";", StringComparison.Ordinal);
    }

    private static byte ToByte(float channel) =>
        (byte)Math.Clamp((int)Math.Round(channel * 255f), 0, 255);

    private static string FormatHexRgb(Color c) =>
        string.Create(CultureInfo.InvariantCulture, $"#{ToByte(c.R):X2}{ToByte(c.G):X2}{ToByte(c.B):X2}");

    private static string FormatCssColor(Color c)
    {
        var r = ToByte(c.R);
        var g = ToByte(c.G);
        var b = ToByte(c.B);
        var a = ToByte(c.A);
        return a >= 255
            ? string.Create(CultureInfo.InvariantCulture, $"#{r:X2}{g:X2}{b:X2}")
            : string.Create(CultureInfo.InvariantCulture, $"rgba({r},{g},{b},{Math.Clamp(c.A, 0f, 1f):0.###})");
    }

    private static string FormatCssFontFamily(IReadOnlyList<string> families)
    {
        if (families.Count == 0) return "monospace";
        var sb = new StringBuilder(64);
        for (var i = 0; i < families.Count; i++)
        {
            if (i > 0) sb.Append(", ");
            var f = families[i];
            if (f.IndexOf(' ') >= 0 && !f.StartsWith('\'') && !f.StartsWith('"'))
            {
                sb.Append('\'').Append(f).Append('\'');
            }
            else
            {
                sb.Append(f);
            }
        }
        return sb.ToString();
    }

    public void Dispose()
    {
        _editor.DidScrollChange -= OnScrollChanged;
        _editor.DidChangeModelContent -= OnContentChanged;
        _editor.DidChangeModelTokens -= OnTokensChanged;
        _editor.DidChangeConfiguration -= OnConfigurationChanged;
        _editor.DidChangeTheme -= OnThemeChanged;
        _editor.DidLayoutChange -= OnLayoutChanged;
        _editor.DidChangeModelLanguage -= OnLanguageChanged;
        _editor.DidChangeViewZones -= OnViewZonesChanged;
        _editor.DidChangeHiddenAreas -= OnHiddenAreasChanged;
        _editor.SetOverlay(Id, null);
    }
}

/// <summary>Detects URL links and opens them on Ctrl/Cmd+Click via AwAUI <c>Platform.Launcher</c>.</summary>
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
                if (_editor.Root?.Platform.Launcher is { IsSupported: true } launcher)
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
            // Copy only lines that can contain a link.
            if (!model.GetLineContentSpan(ln).Contains("http", StringComparison.Ordinal)) continue;
            var line = model.GetLineContent(ln);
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
