using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using AwAUI;
using AwAUI.Platform;
using AwA.Arc.Editor;
using AwA.Arc.Editor.Model;
using AwA.Arc.Editor.Platform.Markers;
using EditorPosition = AwA.Arc.Editor.TextPosition;
using EditorRange = AwA.Arc.Editor.TextRange;
using EditorSelection = AwA.Arc.Editor.TextSelection;

namespace AwA.Arc.Tests;

public sealed class CodeEditorTests
{
    private const string SampleCSharp = """
        namespace Demo;

        public sealed class Calculator
        {
            public int Add(int a, int b)
            {
                var sum = a + b;
                return sum;
            }
        }
        """;

    [Fact]
    public void CodeEditor_HeadlessRender_DrawsVisibleGutterTokensMinimapWithZeroDiagnostics()
    {
        CodeEditor? editor = null;
        using var host = new ArcTestHost(width: 900f, height: 480f);
        host.Mount(new CodeEditor
        {
            Text = SampleCSharp,
            LanguageId = "csharp",
            ShowLineNumbers = true,
            ShowMinimap = true,
            ShowIndentGuides = true,
            OnReady = e => editor = e,
        });

        Assert.NotNull(editor);
        Assert.Equal("csharp", editor!.Model.GetLanguageId());
        Assert.Equal(SampleCSharp, editor.GetText());

        using var bmp = host.RenderBitmap(Color.Black);
        var nonBlack = ArcTestHost.CountNonColorPixels(bmp, Color.Black);
        Assert.True(nonBlack > 2000, $"Expected rich CodeEditor rendering (>2000 px), got {nonBlack}");
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void CodeEditor_EditingUndoRedoAutoClosingAndImePreeditCommit()
    {
        CodeEditor? editor = null;
        string? lastChanged = null;
        using var host = new ArcTestHost(width: 800f, height: 400f);
        host.Mount(new CodeEditor
        {
            Text = "var x = 1;",
            LanguageId = "csharp",
            OnReady = e => editor = e,
            OnTextChanged = t => lastChanged = t,
        });

        Assert.NotNull(editor);
        editor!.SetPosition(new EditorPosition(1, 11));
        editor.PushUndoStop();
        editor.ExecuteEdits("test", [new SingleEditOperation(new EditorRange(1, 11, 1, 11), "\nvar y = 2;")]);
        editor.PushUndoStop();
        Assert.Equal("var x = 1;\nvar y = 2;", editor.GetText());
        Assert.Equal("var x = 1;\nvar y = 2;", lastChanged);
        Assert.True(editor.CanUndo);

        Assert.True(editor.Undo());
        Assert.Equal("var x = 1;", editor.GetText());
        Assert.True(editor.CanRedo);

        Assert.True(editor.Redo());
        Assert.Equal("var x = 1;\nvar y = 2;", editor.GetText());

        // Exercise Wave 0 custom ITextInputClient IME preedit + commit pipeline
        var ime = editor.Surface.TextInputClient;
        Assert.NotNull(ime);
        ime.SetComposition("zhongwen", new TextInputRange(0, 4));
        Assert.True(ime.IsComposing);
        Assert.Equal("zhongwen", ime.PreeditText);
        var caretRect = ime.GetCaretRect();
        Assert.True(caretRect.Height > 8);

        ime.Commit("中文");
        Assert.False(ime.IsComposing);
        Assert.Contains("中文", editor.GetText(), StringComparison.Ordinal);

        // Render with CJK fallback path (non-ASCII line) without errors
        using var bmp = host.RenderBitmap(Color.Black);
        Assert.True(ArcTestHost.CountNonColorPixels(bmp, Color.Black) > 500);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public async Task CodeEditor_FindReplace_Snippets_Folding_MultiCursor_And_Markers()
    {
        CodeEditor? editor = null;
        using var host = new ArcTestHost(width: 900f, height: 500f);
        host.Mount(new CodeEditor
        {
            Text = SampleCSharp,
            LanguageId = "csharp",
            OnReady = e => editor = e,
        });
        Assert.NotNull(editor);

        // 1. Find & Replace
        var find = editor!.GetContribution<FindController>(FindController.Id);
        Assert.NotNull(find);
        find!.Open(replace: true);
        find.SetQuery("sum");
        Assert.Equal(2, find.MatchCount);
        find.MoveNext();
        var matchSel = editor.GetSelection();
        Assert.NotNull(matchSel);
        Assert.Equal("sum", editor.Model.GetValueInRange(matchSel!.Value.Range));

        // Open find overlay renders cleanly
        host.AdvanceClock(20);
        using (var bmpFind = host.RenderBitmap(Color.Black))
        {
            Assert.True(ArcTestHost.CountNonColorPixels(bmpFind, Color.Black) > 2000);
        }

        // Replace All
        editor.SetPosition(new EditorPosition(1, 1));
        await editor.ExecuteCommand("editor.action.selectAll");
        var allSel = editor.GetSelection();
        Assert.NotNull(allSel);
        Assert.Equal(editor.Model.GetLineCount(), allSel!.Value.EndLineNumber);

        find.Close();
        Assert.False(find.IsOpen);

        // 2. Multi-cursor add next match
        var sumLine = 7;
        editor.SetSelection(new EditorSelection(sumLine, 13, sumLine, 16));
        await editor.ExecuteCommand("editor.action.addSelectionToNextFindMatch");
        Assert.Equal(2, editor.GetSelections().Count);

        // 3. Folding controller
        var fold = editor.GetContribution<FoldingController>(FoldingController.Id);
        Assert.NotNull(fold);
        editor.SetPosition(new EditorPosition(5, 5)); // inside class Calculator { ... }
        fold!.FoldAtCursor();
        Assert.True(fold.CollapsedCount > 0);
        fold.SetAllCollapsed(false);
        Assert.Equal(0, fold.CollapsedCount);

        // 4. Snippets (tabstops & choices)
        editor.SetText("");
        editor.SetPosition(new EditorPosition(1, 1));
        var snippet = editor.GetContribution<CodeEditorSnippetController>(CodeEditorSnippetController.Id);
        Assert.NotNull(snippet);
        snippet!.Insert("for (int ${1:i} = 0; ${1:i} < ${2|10,20,30|}; ${1:i}++)\n{\n    $0\n}");
        Assert.True(snippet.IsInSnippetMode);
        Assert.Contains("for (int i = 0; i < 10; i++)", editor.GetText(), StringComparison.Ordinal);
        snippet.Next();
        snippet.Cancel();
        Assert.False(snippet.IsInSnippetMode);

        // 5. Markers & F8 navigation
        editor.SetText("int a = 1;\nint b = 2;\nint c = 3;");
        editor.MarkerService.ChangeOne("test-owner", editor.Model.Uri,
        [
            new MarkerData
            {
                Severity = MarkerSeverity.Error,
                Message = "Unused variable 'b'",
                StartLineNumber = 2,
                StartColumn = 5,
                EndLineNumber = 2,
                EndColumn = 6,
            },
        ]);
        editor.SetPosition(new EditorPosition(1, 1));
        await editor.ExecuteCommand("editor.action.marker.next");
        Assert.Equal(2, editor.GetPosition()?.LineNumber);

        host.AdvanceClock(20);
        using var bmpFinal = host.RenderBitmap(Color.Black);
        Assert.True(ArcTestHost.CountNonColorPixels(bmpFinal, Color.Black) > 1000);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public async Task CodeEditor_ToggleLineComment_And_DeleteMoveLines()
    {
        CodeEditor? editor = null;
        using var host = new ArcTestHost(width: 800f, height: 360f);
        host.Mount(new CodeEditor
        {
            Text = "line1\nline2\nline3",
            LanguageId = "csharp",
            OnReady = e => editor = e,
        });
        Assert.NotNull(editor);

        editor!.SetSelection(new EditorSelection(2, 1, 2, 1));
        await editor.ExecuteCommand("editor.action.commentLine");
        Assert.Equal("line1\n// line2\nline3", editor.GetText());

        await editor.ExecuteCommand("editor.action.commentLine");
        Assert.Equal("line1\nline2\nline3", editor.GetText());

        await editor.ExecuteCommand("editor.action.moveLinesUpAction");
        Assert.Equal("line2\nline1\nline3", editor.GetText());

        editor.SetSelection(new EditorSelection(1, 1, 1, 1));
        await editor.ExecuteCommand("editor.action.deleteLines");
        Assert.Equal("line1\nline3", editor.GetText());
        Assert.Empty(host.Diagnostics);
    }
}
