using System;
using System.Collections.Generic;
using System.Linq;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Platform;
using AwAUI.UI;
using EditorPosition = AwA.Arc.Editor.TextPosition;
using EditorSelection = AwA.Arc.Editor.TextSelection;

namespace AwA.Arc.Tests;

[Collection("ArcTheme")]
public sealed class GitGutterFoldingAndMultiCursorTests
{
    private static KeyModifiers CtrlCmd =>
        OperatingSystem.IsMacOS() ? KeyModifiers.Meta : KeyModifiers.Control;

    private static int CountMatchingPixelsInRect(Bitmap bitmap, Rect region, Color target, byte tolerance = 8)
    {
        var tR = (byte)Math.Clamp((int)MathF.Round(target.R * 255f), 0, 255);
        var tG = (byte)Math.Clamp((int)MathF.Round(target.G * 255f), 0, 255);
        var tB = (byte)Math.Clamp((int)MathF.Round(target.B * 255f), 0, 255);

        var x0 = Math.Clamp((int)MathF.Floor(region.X), 0, bitmap.Width);
        var y0 = Math.Clamp((int)MathF.Floor(region.Y), 0, bitmap.Height);
        var x1 = Math.Clamp((int)MathF.Ceiling(region.X + region.Width), 0, bitmap.Width);
        var y1 = Math.Clamp((int)MathF.Ceiling(region.Y + region.Height), 0, bitmap.Height);

        var count = 0;
        for (var y = y0; y < y1; y++)
        {
            var row = bitmap.GetRow(y);
            for (var x = x0; x < x1; x++)
            {
                var off = x * 4;
                var r = bitmap.Format == PixelFormat.Bgra8888 ? row[off + 2] : row[off];
                var g = row[off + 1];
                var b = bitmap.Format == PixelFormat.Bgra8888 ? row[off] : row[off + 2];
                if (Math.Abs(r - tR) <= tolerance && Math.Abs(g - tG) <= tolerance && Math.Abs(b - tB) <= tolerance)
                {
                    count++;
                }
            }
        }
        return count;
    }

    private static float GetColumnCenterX(CodeEditor editor, string columnId)
    {
        double afterWidth = 0;
        foreach (var col in editor.Gutter.Columns)
        {
            if (!col.IsBeforeLineNumbers) afterWidth += col.EffectiveWidth;
        }
        var lineNumRight = editor.Surface.GutterWidth - 14.0 - afterWidth;
        double beforeX = 10.0;
        double afterX = lineNumRight + 4.0;
        foreach (var col in editor.Gutter.Columns)
        {
            var w = col.EffectiveWidth;
            if (w <= 0) continue;
            var x = col.IsBeforeLineNumbers ? beforeX : afterX;
            if (col.IsBeforeLineNumbers) beforeX += w;
            else afterX += w;
            if (string.Equals(col.Id, columnId, StringComparison.Ordinal))
            {
                return (float)(x + w * 0.5);
            }
        }
        throw new InvalidOperationException($"Gutter column '{columnId}' is not visible.");
    }

    [Fact]
    public void GitGutter_SetClearPaintMinimap_AndClickEvents()
    {
        var text = string.Join("\n", Enumerable.Range(1, 30).Select(i => $"public int Line_{i:D2}() => {i};"));
        CodeEditor? editor = null;
        using var host = new ArcTestHost(width: 960f, height: 540f);
        host.Mount(new CodeEditor
        {
            Text = text,
            LanguageId = "csharp",
            ShowLineNumbers = true,
            ShowMinimap = true,
            UseVsCodeDarkModernPalette = true,
            OnReady = e => editor = e,
        });

        Assert.NotNull(editor);
        Assert.Empty(editor!.GetGitLineChanges());
        Assert.False(editor.Gutter.GitDiff.IsVisible);

        var clicked = new List<CodeEditorGitChangeClickEventArgs>();
        editor.GitChangeClicked += (_, args) => clicked.Add(args);

        editor.SetGitLineChanges(
        [
            new CodeEditorGitLineChange(2, 4, CodeEditorGitChangeKind.Added),
            new CodeEditorGitLineChange(6, 7, CodeEditorGitChangeKind.Modified),
            new CodeEditorGitLineChange(9, 9, CodeEditorGitChangeKind.Deleted),
        ]);

        var stored = editor.GetGitLineChanges();
        Assert.Equal(3, stored.Count);
        Assert.Equal(CodeEditorGitChangeKind.Added, stored[0].Kind);
        Assert.Equal(CodeEditorGitChangeKind.Modified, stored[1].Kind);
        Assert.Equal(CodeEditorGitChangeKind.Deleted, stored[2].Kind);
        Assert.True(editor.Gutter.GitDiff.IsVisible);

        host.Frame();
        var editorEl = host.FindBySlot("arc-code-editor");
        Assert.NotNull(editorEl);
        var hostRect = editorEl!.GetBoundingClientRect();

        using (var bmp = host.RenderBitmap(Color.FromRgb(0x1F, 0x1F, 0x1F)))
        {
            var gutterRegion = new Rect(hostRect.X, hostRect.Y, (float)editor.Surface.GutterWidth, hostRect.Height);
            var minimapLeft = (float)(hostRect.X + editor.Surface.ViewportWidth - editor.Surface.OverviewWidth - editor.Surface.MinimapWidth);
            var minimapRegion = new Rect(minimapLeft, hostRect.Y, (float)editor.Surface.MinimapWidth, hostRect.Height);

            var addedDark = Color.FromRgb(0x2E, 0xA0, 0x43);
            var modifiedDark = Color.FromRgb(0x1B, 0x81, 0xA8);
            var deletedDark = Color.FromRgb(0xF1, 0x4C, 0x4C);

            Assert.True(CountMatchingPixelsInRect(bmp, gutterRegion, addedDark) > 10, "Expected green Added bar pixels in gutter.");
            Assert.True(CountMatchingPixelsInRect(bmp, gutterRegion, modifiedDark) > 10, "Expected blue Modified bar pixels in gutter.");
            Assert.True(CountMatchingPixelsInRect(bmp, gutterRegion, deletedDark) > 3, "Expected red Deleted triangle pixels in gutter.");

            Assert.True(CountMatchingPixelsInRect(bmp, minimapRegion, addedDark) > 3, "Expected green Added strip pixels in minimap.");
            Assert.True(CountMatchingPixelsInRect(bmp, minimapRegion, modifiedDark) > 3, "Expected blue Modified strip pixels in minimap.");
            Assert.True(CountMatchingPixelsInRect(bmp, minimapRegion, deletedDark) > 2, "Expected red Deleted strip pixels in minimap.");
        }

        // Click Added (line 3), Modified (line 6), and Deleted (line 9) in the GitDiff gutter column.
        var gitColX = hostRect.X + GetColumnCenterX(editor, CodeEditorGutter.GitDiffId);
        var lineH = (float)editor.Surface.LineHeight;
        host.ClickAt(new Point(gitColX, hostRect.Y + (float)editor.Surface.GetY(3) + lineH * 0.5f));
        host.ClickAt(new Point(gitColX, hostRect.Y + (float)editor.Surface.GetY(6) + lineH * 0.5f));
        host.ClickAt(new Point(gitColX, hostRect.Y + (float)editor.Surface.GetY(9) + lineH * 0.5f));

        Assert.Equal(3, clicked.Count);
        Assert.Equal((3, CodeEditorGitChangeKind.Added), (clicked[0].LineNumber, clicked[0].Kind));
        Assert.Equal((6, CodeEditorGitChangeKind.Modified), (clicked[1].LineNumber, clicked[1].Kind));
        Assert.Equal((9, CodeEditorGitChangeKind.Deleted), (clicked[2].LineNumber, clicked[2].Kind));

        // TrimMemoryCaches must preserve logical Git diff changes and repaint cleanly.
        editor.TrimMemoryCaches();
        Assert.Equal(3, editor.GetGitLineChanges().Count);
        Assert.True(editor.Gutter.GitDiff.IsVisible);
        using (var postTrimBmp = host.RenderBitmap(Color.FromRgb(0x1F, 0x1F, 0x1F)))
        {
            var gutterRegion = new Rect(hostRect.X, hostRect.Y, (float)editor.Surface.GutterWidth, hostRect.Height);
            Assert.True(CountMatchingPixelsInRect(postTrimBmp, gutterRegion, Color.FromRgb(0x2E, 0xA0, 0x43)) > 10);
        }

        // Light palette rendering succeeds cleanly too.
        editor.UseVsCodeDarkModernPalette = false;
        host.Frame();
        using (var lightBmp = host.RenderBitmap(Color.White))
        {
            Assert.True(lightBmp.Width > 0);
        }

        // ClearGitLineChanges hides the gutter column cleanly.
        editor.ClearGitLineChanges();
        Assert.Empty(editor.GetGitLineChanges());
        Assert.False(editor.Gutter.GitDiff.IsVisible);
        host.Frame();
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void CodeFolding_PublicApis_MultiLevelAllmanAndKR_AndShortcuts()
    {
        const string csharpAllman = """
            namespace FoldingDemo
            {
                public sealed class Engine
                {
                    public int Compute(int x)
                    {
                        if (x > 0)
                        {
                            return x * 2;
                        }
                        return 0;
                    }

                    public int Helper()
                    {
                        return 42;
                    }
                }
            }
            """;

        CodeEditor? editor = null;
        using var host = new ArcTestHost(width: 960f, height: 540f);
        host.Mount(new CodeEditor
        {
            Text = csharpAllman,
            LanguageId = "csharp",
            ShowLineNumbers = true,
            UseVsCodeDarkModernPalette = true,
            OnReady = e => editor = e,
        });

        Assert.NotNull(editor);
        var editorEl = host.FindBySlot("arc-code-editor")!;

        // FoldAtCursor inside `if (x > 0)` (line 7..9, level 4)
        editor!.SetPosition(new EditorPosition(9, 1));
        editor.FoldAtCursor();
        var collapsed = editor.GetCollapsedFoldRanges();
        Assert.Single(collapsed);
        Assert.Equal(7, collapsed[0].StartLineNumber);
        Assert.Equal(9, collapsed[0].EndLineNumber);

        // UnfoldAtCursor restores
        editor.UnfoldAtCursor();
        Assert.Empty(editor.GetCollapsedFoldRanges());

        // ToggleFoldAtCursor on method declaration line 5 (`public int Compute(int x)`)
        editor.SetPosition(new EditorPosition(5, 10));
        editor.ToggleFoldAtCursor();
        collapsed = editor.GetCollapsedFoldRanges();
        Assert.Single(collapsed);
        Assert.Equal(5, collapsed[0].StartLineNumber);
        Assert.Equal(11, collapsed[0].EndLineNumber);
        editor.ToggleFoldAtCursor();
        Assert.Empty(editor.GetCollapsedFoldRanges());

        // FoldLevel(3) collapses both methods (`Compute` at line 5, `Helper` at line 14) while leaving namespace/class open
        editor.FoldLevel(3);
        collapsed = editor.GetCollapsedFoldRanges();
        Assert.Equal(2, collapsed.Count);
        Assert.Equal(5, collapsed[0].StartLineNumber);
        Assert.Equal(14, collapsed[1].StartLineNumber);

        // FoldLevel(2) collapses the class (`Engine` at line 3)
        editor.FoldLevel(2);
        collapsed = editor.GetCollapsedFoldRanges();
        Assert.Single(collapsed);
        Assert.Equal(3, collapsed[0].StartLineNumber);

        // FoldAll / UnfoldAll
        editor.FoldAll();
        Assert.True(editor.GetCollapsedFoldRanges().Count >= 4);
        using (var foldedBmp = host.RenderBitmap())
        {
            Assert.True(foldedBmp.Width > 0);
        }
        editor.UnfoldAll();
        Assert.Empty(editor.GetCollapsedFoldRanges());

        // Keyboard shortcuts: Cmd/Ctrl+Shift+[ (Fold), Cmd/Ctrl+Shift+] (Unfold), Cmd/Ctrl+K Cmd/Ctrl+0 (FoldAll), Cmd/Ctrl+K Cmd/Ctrl+J (UnfoldAll)
        editor.SetPosition(new EditorPosition(16, 1)); // inside Helper()
        host.KeyDown(editorEl, PhysicalKey.BracketLeft, "[", CtrlCmd | KeyModifiers.Shift);
        Assert.Single(editor.GetCollapsedFoldRanges());
        Assert.Equal(14, editor.GetCollapsedFoldRanges()[0].StartLineNumber);

        host.KeyDown(editorEl, PhysicalKey.BracketRight, "]", CtrlCmd | KeyModifiers.Shift);
        Assert.Empty(editor.GetCollapsedFoldRanges());

        host.KeyDown(editorEl, PhysicalKey.KeyK, "k", CtrlCmd);
        host.KeyDown(editorEl, PhysicalKey.Digit0, "0", CtrlCmd);
        Assert.True(editor.GetCollapsedFoldRanges().Count >= 4);

        host.KeyDown(editorEl, PhysicalKey.KeyK, "k", CtrlCmd);
        host.KeyDown(editorEl, PhysicalKey.KeyJ, "j", CtrlCmd);
        Assert.Empty(editor.GetCollapsedFoldRanges());

        // Click fold chevron on line 5 in the gutter toggles fold cleanly
        var hostRect = editorEl.GetBoundingClientRect();
        var foldX = hostRect.X + GetColumnCenterX(editor, "folding");
        var line5Y = hostRect.Y + (float)editor.Surface.GetY(5) + (float)editor.Surface.LineHeight * 0.5f;
        host.ClickAt(new Point(foldX, line5Y));
        Assert.Single(editor.GetCollapsedFoldRanges());
        Assert.Equal(5, editor.GetCollapsedFoldRanges()[0].StartLineNumber);
        host.ClickAt(new Point(foldX, line5Y));
        Assert.Empty(editor.GetCollapsedFoldRanges());

        // K&R TypeScript multi-level folding works identically
        const string tsKr = """
            export class Service {
                run() {
                    if (true) {
                        return 1;
                    }
                }
            }
            """;
        editor.LanguageId = "typescript";
        editor.SetText(tsKr);
        editor.FoldLevel(2);
        var tsCollapsed = editor.GetCollapsedFoldRanges();
        Assert.Single(tsCollapsed);
        Assert.Equal(2, tsCollapsed[0].StartLineNumber);
        Assert.Equal(5, tsCollapsed[0].EndLineNumber);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void MultiCursor_PublicApis_AltClick_Escape_Shortcuts_AndSingleUndo()
    {
        const string initial = "var item = 1;\nvar item = 2;\nvar item = 3;\nvar other = 4;";
        CodeEditor? editor = null;
        using var host = new ArcTestHost(width: 900f, height: 480f);
        host.Mount(new CodeEditor
        {
            Text = initial,
            LanguageId = "csharp",
            OnReady = e => editor = e,
        });

        Assert.NotNull(editor);
        var editorEl = host.FindBySlot("arc-code-editor")!;
        Assert.Equal(1, editor!.CursorCount);

        // Cmd/Ctrl+D selects word under caret, then adds next matches
        editor.SetPosition(new EditorPosition(1, 6)); // inside `item`
        host.KeyDown(editorEl, PhysicalKey.KeyD, "d", CtrlCmd);
        Assert.Equal(1, editor.CursorCount);
        Assert.Equal(new EditorSelection(1, 5, 1, 9), editor.GetSelection());

        host.KeyDown(editorEl, PhysicalKey.KeyD, "d", CtrlCmd);
        Assert.Equal(2, editor.CursorCount);

        editor.AddSelectionToNextFindMatch();
        Assert.Equal(3, editor.CursorCount);

        // UndoCursorSelection (and Cmd/Ctrl+U) steps back
        editor.UndoCursorSelection();
        Assert.Equal(2, editor.CursorCount);

        // Multi-cursor typing edits all selected occurrences and rolls back atomically in a single Undo
        editor.SelectAllOccurrences();
        Assert.Equal(3, editor.CursorCount);
        editor.PushUndoStop();
        host.TypeText("entry");
        Assert.Equal("var entry = 1;\nvar entry = 2;\nvar entry = 3;\nvar other = 4;", editor.GetText());
        Assert.True(editor.Undo());
        Assert.Equal(initial, editor.GetText());

        // Escape collapses secondary cursors back to primary cursor
        host.KeyDown(editorEl, PhysicalKey.Escape, "Escape");
        Assert.Equal(1, editor.CursorCount);

        // AddCursorBelow / AddCursorAbove via public API and shortcuts
        editor.SetPosition(new EditorPosition(2, 5));
        editor.AddCursorBelow();
        Assert.Equal(2, editor.CursorCount);
        editor.AddCursorAbove();
        Assert.Equal(3, editor.CursorCount);

        host.KeyDown(editorEl, PhysicalKey.Escape, "Escape");
        Assert.Equal(1, editor.CursorCount);

        host.KeyDown(editorEl, PhysicalKey.ArrowDown, "ArrowDown", CtrlCmd | KeyModifiers.Alt);
        Assert.Equal(2, editor.CursorCount);
        host.KeyDown(editorEl, PhysicalKey.ArrowUp, "ArrowUp", CtrlCmd | KeyModifiers.Alt);
        Assert.Equal(3, editor.CursorCount);

        host.KeyDown(editorEl, PhysicalKey.Escape, "Escape");
        Assert.Equal(1, editor.CursorCount);

        // Alt+Click adds secondary cursor, Escape collapses back to 1
        var hostRect = editorEl.GetBoundingClientRect();
        editor.SetPosition(new EditorPosition(1, 1));
        var line3Pt = new Point(
            hostRect.X + (float)editor.Surface.GutterWidth + 24f,
            hostRect.Y + (float)editor.Surface.GetY(3) + (float)editor.Surface.LineHeight * 0.5f);
        host.PointerDown(line3Pt, PointerButtons.Left, KeyModifiers.Alt);
        host.PointerUp(line3Pt, PointerButtons.Left, KeyModifiers.Alt);
        Assert.Equal(2, editor.CursorCount);

        host.KeyDown(editorEl, PhysicalKey.Escape, "Escape");
        Assert.Equal(1, editor.CursorCount);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void ProEditingActions_CommentsMoveCopyDeleteInsertIndentSortTrim_AndEdgeCases()
    {
        CodeEditor? editor = null;
        using var host = new ArcTestHost(width: 900f, height: 480f);
        host.Mount(new CodeEditor
        {
            Text = "alpha\nbeta\ngamma",
            LanguageId = "csharp",
            OnReady = e => editor = e,
        });

        Assert.NotNull(editor);
        var editorEl = host.FindBySlot("arc-code-editor")!;

        // ToggleLineComment (multi-cursor + shortcut Cmd/Ctrl+/)
        editor!.SetSelections([new EditorSelection(1, 1, 1, 1), new EditorSelection(3, 1, 3, 1)]);
        host.KeyDown(editorEl, PhysicalKey.Slash, "/", CtrlCmd);
        Assert.Equal("// alpha\nbeta\n// gamma", editor.GetText());
        Assert.True(editor.Undo());
        Assert.Equal("alpha\nbeta\ngamma", editor.GetText());

        // ToggleLineComment via API toggles on & off cleanly
        editor.SetPosition(new EditorPosition(2, 1));
        editor.ToggleLineComment();
        Assert.Equal("alpha\n// beta\ngamma", editor.GetText());
        editor.ToggleLineComment();
        Assert.Equal("alpha\nbeta\ngamma", editor.GetText());

        // ToggleBlockComment (Shift+Alt+A & API)
        editor.SetSelection(new EditorSelection(2, 1, 2, 5));
        host.KeyDown(editorEl, PhysicalKey.KeyA, "a", KeyModifiers.Shift | KeyModifiers.Alt);
        Assert.Equal("alpha\n/* beta */\ngamma", editor.GetText());
        editor.ToggleBlockComment();
        Assert.Equal("alpha\nbeta\ngamma", editor.GetText());

        // MoveLinesUp / MoveLinesDown (Alt+Up / Alt+Down)
        editor.SetPosition(new EditorPosition(2, 1));
        host.KeyDown(editorEl, PhysicalKey.ArrowUp, "ArrowUp", KeyModifiers.Alt);
        Assert.Equal("beta\nalpha\ngamma", editor.GetText());
        host.KeyDown(editorEl, PhysicalKey.ArrowDown, "ArrowDown", KeyModifiers.Alt);
        Assert.Equal("alpha\nbeta\ngamma", editor.GetText());

        // CopyLinesDown / CopyLinesUp (Shift+Alt+Down / Shift+Alt+Up)
        editor.SetPosition(new EditorPosition(2, 1));
        host.KeyDown(editorEl, PhysicalKey.ArrowDown, "ArrowDown", KeyModifiers.Shift | KeyModifiers.Alt);
        Assert.Equal("alpha\nbeta\nbeta\ngamma", editor.GetText());
        editor.CopyLinesUp();
        Assert.Equal("alpha\nbeta\nbeta\nbeta\ngamma", editor.GetText());

        // DeleteLines with multi-cursor (Cmd/Ctrl+Shift+K) in a single undo stop
        editor.SetSelections([new EditorSelection(2, 1, 2, 1), new EditorSelection(3, 1, 3, 1)]);
        host.KeyDown(editorEl, PhysicalKey.KeyK, "k", CtrlCmd | KeyModifiers.Shift);
        Assert.Equal("alpha\nbeta\ngamma", editor.GetText());
        Assert.True(editor.Undo());
        Assert.Equal("alpha\nbeta\nbeta\nbeta\ngamma", editor.GetText());
        Assert.True(editor.Redo());
        Assert.Equal("alpha\nbeta\ngamma", editor.GetText());

        // InsertLineBelow (Cmd/Ctrl+Enter) & InsertLineAbove (Cmd/Ctrl+Shift+Enter)
        editor.SetPosition(new EditorPosition(1, 2));
        host.KeyDown(editorEl, PhysicalKey.Enter, "Enter", CtrlCmd);
        Assert.Equal("alpha\n\nbeta\ngamma", editor.GetText());
        Assert.Equal(2, editor.GetPosition()!.Value.LineNumber);

        editor.SetPosition(new EditorPosition(3, 2));
        host.KeyDown(editorEl, PhysicalKey.Enter, "Enter", CtrlCmd | KeyModifiers.Shift);
        Assert.Equal("alpha\n\n\nbeta\ngamma", editor.GetText());

        // IndentLines / OutdentLines (Cmd/Ctrl+] and Cmd/Ctrl+[)
        editor.SetText("alpha\nbeta");
        editor.SetSelection(new EditorSelection(1, 1, 2, 5));
        editor.IndentLines();
        Assert.Equal("    alpha\n    beta", editor.GetText());
        editor.OutdentLines();
        Assert.Equal("alpha\nbeta", editor.GetText());

        // SortLinesAscending
        editor.SetText("charlie\nalpha\nbravo");
        editor.SetPosition(new EditorPosition(1, 1));
        editor.SortLinesAscending();
        Assert.Equal("alpha\nbravo\ncharlie", editor.GetText());

        // TrimTrailingWhitespace (Cmd/Ctrl+K Cmd/Ctrl+X)
        editor.SetText("alpha   \nbeta\t \ngamma");
        editor.SetPosition(new EditorPosition(1, 1));
        host.KeyDown(editorEl, PhysicalKey.KeyK, "k", CtrlCmd);
        host.KeyDown(editorEl, PhysicalKey.KeyX, "x", CtrlCmd);
        Assert.Equal("alpha\nbeta\ngamma", editor.GetText());

        // Empty / single-line / EOF boundary safety — zero exceptions
        foreach (var edgeText in new[] { "", "single" })
        {
            editor.SetText(edgeText);
            editor.SetPosition(new EditorPosition(1, editor.Model.GetLineMaxColumn(1)));
            editor.FoldAtCursor();
            editor.UnfoldAtCursor();
            editor.ToggleFoldAtCursor();
            editor.FoldAll();
            editor.UnfoldAll();
            editor.FoldLevel(1);
            editor.AddCursorAbove();
            editor.AddCursorBelow();
            editor.AddSelectionToNextFindMatch();
            editor.SelectAllOccurrences();
            editor.UndoCursorSelection();
            editor.MoveLinesUp();
            editor.MoveLinesDown();
            editor.CopyLinesUp();
            editor.CopyLinesDown();
            editor.DeleteLines();
            editor.InsertLineAbove();
            editor.InsertLineBelow();
            editor.IndentLines();
            editor.OutdentLines();
            editor.SortLinesAscending();
            editor.TrimTrailingWhitespace();
            editor.ToggleLineComment();
            editor.ToggleBlockComment();
        }

        Assert.Empty(host.Diagnostics);
    }
}
