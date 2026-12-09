using System;
using AwAUI;
using AwAUI.Platform;

namespace AwA.Arc.RichTextEditor;

/// <summary>
/// <see cref="ITextInputClient"/> bridge connecting AwAUI's native platform IME
/// (macOS NSTextInputClient, Windows TSF, Linux IBus/Fcitx, Web Composition) and headless text input
/// directly to <see cref="RichTextEditorSurface"/>.
/// </summary>
internal sealed class RichTextEditorTextInputClient(RichTextEditorSurface surface) : ITextInputClient
{
    private string _preedit = string.Empty;
    private TextInputRange _preeditSelection;

    public TextInputOptions Options => new(TextInputContentType.Text, multiline: true, autoCorrect: false)
    {
        IsReadOnly = surface.Owner.ReadOnly,
    };

    private string ActiveBlockText()
    {
        if (surface.ActiveTableCell is { } tc &&
            tc.BlockIndex >= 0 && tc.BlockIndex < surface.Engine.Blocks.Length &&
            surface.Engine.Blocks[tc.BlockIndex].Kind == RichTextBlockKind.Table &&
            tc.Row < surface.Engine.Blocks[tc.BlockIndex].TableRows.Length &&
            tc.Col < surface.Engine.Blocks[tc.BlockIndex].TableRows[tc.Row].Cells.Length)
        {
            return surface.Engine.Blocks[tc.BlockIndex].TableRows[tc.Row].Cells[tc.Col].PlainText;
        }

        int idx = Math.Clamp(surface.Engine.Selection.Focus.BlockIndex, 0, Math.Max(0, surface.Engine.Blocks.Length - 1));
        return surface.Engine.Blocks[idx].PlainText;
    }

    private int ActiveOffset()
    {
        if (surface.ActiveTableCell is { } tc)
        {
            return Math.Clamp(tc.FocusOffset, 0, ActiveBlockText().Length);
        }
        return Math.Clamp(surface.Engine.Selection.Focus.Offset, 0, ActiveBlockText().Length);
    }

    public int Length => ActiveBlockText().Length + _preedit.Length;

    public TextInputRange Selection
    {
        get
        {
            int off = ActiveOffset();
            if (_preedit.Length > 0)
            {
                return new TextInputRange(off + _preeditSelection.Start, off + _preeditSelection.End);
            }
            if (surface.ActiveTableCell is { } tc)
            {
                return new TextInputRange(tc.Start, tc.End);
            }
            var sel = surface.Engine.Selection;
            if (sel.Start.BlockIndex == sel.End.BlockIndex)
            {
                return new TextInputRange(sel.Start.Offset, sel.End.Offset);
            }
            return new TextInputRange(off, off);
        }
        set
        {
            if (surface.ActiveTableCell is not null) return;
            int idx = Math.Clamp(surface.Engine.Selection.Focus.BlockIndex, 0, surface.Engine.Blocks.Length - 1);
            int max = surface.Engine.Blocks[idx].Length;
            int s = Math.Clamp(value.Start, 0, max);
            int e = Math.Clamp(value.End, 0, max);
            surface.Engine.SetSelection(RichTextSelection.Range(idx, s, e));
        }
    }

    public TextInputRange? Composition
    {
        get
        {
            if (_preedit.Length == 0) return null;
            int off = ActiveOffset();
            return new TextInputRange(off, off + _preedit.Length);
        }
    }

    public string GetText(TextInputRange range)
    {
        string text = ActiveBlockText();
        int off = Math.Clamp(ActiveOffset(), 0, text.Length);
        string combined = _preedit.Length == 0 ? text : string.Concat(text.AsSpan(0, off), _preedit, text.AsSpan(off));
        int s = Math.Clamp(Math.Min(range.Start, range.End), 0, combined.Length);
        int e = Math.Clamp(Math.Max(range.Start, range.End), s, combined.Length);
        return combined.Substring(s, e - s);
    }

    public Rect GetCaretRect() => surface.GetImeCaretWindowRect();

    public Rect GetTextBounds(TextInputRange range) => GetCaretRect();

    public void SetComposition(string text, TextInputRange selection)
    {
        if (surface.Owner.ReadOnly) return;
        _preedit = text ?? string.Empty;
        int s = Math.Clamp(selection.Start, 0, _preedit.Length);
        int e = Math.Clamp(selection.End, 0, _preedit.Length);
        _preeditSelection = new TextInputRange(s, e);
        surface.SetComposition(_preedit, e);
    }

    public void Commit(string text)
    {
        _preedit = string.Empty;
        _preeditSelection = default;
        surface.ClearComposition();
        if (!string.IsNullOrEmpty(text))
        {
            surface.HandleCommittedText(text);
        }
    }

    public void ReplaceRange(TextInputRange range, string text)
    {
        if (surface.Owner.ReadOnly) return;
        _preedit = string.Empty;
        _preeditSelection = default;
        surface.ClearComposition();

        if (surface.ActiveTableCell is { } tc)
        {
            surface.HandleCommittedText(text ?? string.Empty);
            return;
        }

        int idx = Math.Clamp(surface.Engine.Selection.Focus.BlockIndex, 0, surface.Engine.Blocks.Length - 1);
        int max = surface.Engine.Blocks[idx].Length;
        int s = Math.Clamp(Math.Min(range.Start, range.End), 0, max);
        int e = Math.Clamp(Math.Max(range.Start, range.End), s, max);
        surface.Engine.SetSelection(RichTextSelection.Range(idx, s, e));
        if (string.IsNullOrEmpty(text))
        {
            surface.Engine.DeleteSelection();
        }
        else
        {
            surface.HandleCommittedText(text);
        }
    }
}
