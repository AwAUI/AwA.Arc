using AwAUI;
using AwAUI.Platform;
using AwA.Arc.Editor;

namespace AwA.Arc;

/// <summary>
/// Wave 0 <see cref="ITextInputClient"/> bridge connecting AwAUI's native platform IME
/// (macOS NSTextInputClient, Windows TSF, Linux IBus/Fcitx, Web Composition) to <see cref="CodeEditorSurface"/>.
/// Tracks active preedit composition text &amp; caret and reports exact window-space caret bounds for the IME candidate window.
/// </summary>
internal sealed class CodeEditorTextInputClient(CodeEditorSurface surface) : ITextInputClient
{
    private string _preedit = string.Empty;
    private TextInputRange _preeditSelection;

    public string PreeditText => _preedit;
    public TextInputRange PreeditSelection => _preeditSelection;
    public bool IsComposing => _preedit.Length > 0;

    public TextInputOptions Options => new(TextInputContentType.Text, multiline: true, autoCorrect: false)
    {
        IsReadOnly = surface.Editor?.IsReadOnly ?? false,
    };

    private string ActiveLineText()
    {
        if (surface.Editor is not { ViewModel: { } vm } ed) return string.Empty;
        var pos = vm.GetPosition();
        return ed.Model.GetLineContent(pos.LineNumber);
    }

    private int ActiveLineLength()
    {
        if (surface.Editor is not { ViewModel: { } vm } ed) return 0;
        var pos = vm.GetPosition();
        return ed.Model.GetLineLength(pos.LineNumber);
    }

    private int ActiveColumnOffset()
    {
        if (surface.Editor is not { ViewModel: { } vm } ed) return 0;
        var pos = vm.GetPosition();
        return Math.Clamp(pos.Column - 1, 0, ed.Model.GetLineLength(pos.LineNumber));
    }

    public int Length => ActiveLineLength() + _preedit.Length;

    public TextInputRange Selection
    {
        get
        {
            var col = ActiveColumnOffset();
            if (_preedit.Length > 0)
            {
                return new TextInputRange(col + _preeditSelection.Start, col + _preeditSelection.End);
            }
            if (surface.Editor is { ViewModel: { } vm } ed)
            {
                var sel = vm.GetSelection();
                if (sel.StartLineNumber == sel.EndLineNumber)
                {
                    var lineLen = ed.Model.GetLineLength(sel.StartLineNumber);
                    return new TextInputRange(
                        Math.Clamp(sel.StartColumn - 1, 0, lineLen),
                        Math.Clamp(sel.EndColumn - 1, 0, lineLen));
                }
            }
            return new TextInputRange(col, col);
        }
        set
        {
            if (surface.Editor is not { ViewModel: { } vm } ed) return;
            var pos = vm.GetPosition();
            var lineLen = ed.Model.GetLineLength(pos.LineNumber);
            var start = Math.Clamp(value.Start, 0, lineLen) + 1;
            var end = Math.Clamp(value.End, 0, lineLen) + 1;
            vm.SetSelections("ime", [new TextSelection(pos.LineNumber, start, pos.LineNumber, end)]);
        }
    }

    public TextInputRange? Composition
    {
        get
        {
            if (_preedit.Length == 0) return null;
            var col = ActiveColumnOffset();
            return new TextInputRange(col, col + _preedit.Length);
        }
    }

    public string GetText(TextInputRange range)
    {
        var line = ActiveLineText();
        var col = Math.Clamp(ActiveColumnOffset(), 0, line.Length);
        var combined = _preedit.Length == 0 ? line : string.Concat(line.AsSpan(0, col), _preedit, line.AsSpan(col));
        var start = Math.Clamp(Math.Min(range.Start, range.End), 0, combined.Length);
        var end = Math.Clamp(Math.Max(range.Start, range.End), start, combined.Length);
        return combined.Substring(start, end - start);
    }

    public Rect GetCaretRect() => surface.GetImeCaretRect(_preedit, _preeditSelection.End);

    public Rect GetTextBounds(TextInputRange range) => GetCaretRect();

    public void SetComposition(string text, TextInputRange selection)
    {
        text ??= string.Empty;
        var wasComposing = _preedit.Length > 0;
        if (text.Length == 0)
        {
            _preedit = string.Empty;
            _preeditSelection = default;
            if (wasComposing)
            {
                surface.Editor?.Trigger("keyboard", EditorHandler.CompositionEnd, null);
            }
        }
        else
        {
            if (!wasComposing)
            {
                surface.Editor?.Trigger("keyboard", EditorHandler.CompositionStart, null);
            }
            _preedit = text;
            var s = Math.Clamp(selection.Start, 0, text.Length);
            var e = Math.Clamp(selection.End, 0, text.Length);
            _preeditSelection = new TextInputRange(s, e);
        }
        surface.ResetBlinkTimer();
    }

    public void Commit(string text)
    {
        var wasComposing = _preedit.Length > 0;
        _preedit = string.Empty;
        _preeditSelection = default;
        if (!string.IsNullOrEmpty(text))
        {
            surface.Editor?.TypeText("keyboard", text);
        }
        if (wasComposing)
        {
            surface.Editor?.Trigger("keyboard", EditorHandler.CompositionEnd, null);
        }
        surface.ResetBlinkTimer();
    }

    public void ReplaceRange(TextInputRange range, string text)
    {
        if (surface.Editor is not { IsReadOnly: false, ViewModel: { } vm } editor) return;
        if (_preedit.Length > 0)
        {
            var pre = _preedit;
            _preedit = string.Empty;
            _preeditSelection = default;
            editor.TypeText("keyboard", pre);
            editor.Trigger("keyboard", EditorHandler.CompositionEnd, null);
        }
        var pos = vm.GetPosition();
        var lineLen = editor.Model.GetLineLength(pos.LineNumber);
        var s = Math.Clamp(Math.Min(range.Start, range.End), 0, lineLen) + 1;
        var e = Math.Clamp(Math.Max(range.Start, range.End), 0, lineLen) + 1;
        editor.ExecuteEdits("ime", [new SingleEditOperation(new TextRange(pos.LineNumber, s, pos.LineNumber, e), text ?? string.Empty)]);
    }

    public void ClearPreedit()
    {
        if (_preedit.Length == 0) return;
        _preedit = string.Empty;
        _preeditSelection = default;
        surface.InvalidateLayers(CodeEditorLayers.Cursors);
    }
}
