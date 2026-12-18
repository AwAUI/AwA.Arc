using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using AwAUI;
using AwA.Arc.Editor;
using AwA.Arc.Editor.Languages;
using AwA.Arc.Editor.Model;
using AwA.Arc.Editor.Platform.Markers;
using EditorPosition = AwA.Arc.Editor.TextPosition;
using EditorRange = AwA.Arc.Editor.TextRange;
using EditorSelection = AwA.Arc.Editor.TextSelection;

namespace AwA.Arc.Tests;

[Collection("ArcTheme")]
public sealed class CodeEditorFullParityTests
{
    private sealed class DemoCompletionProvider : ICompletionItemProvider
    {
        public IReadOnlyList<string> TriggerCharacters => ["."];

        public Task<CompletionList?> ProvideCompletionItems(TextModel model, EditorPosition pos, CompletionContext ctx, CancellationToken ct)
        {
            var range = new EditorRange(pos.LineNumber, Math.Max(1, pos.Column - 2), pos.LineNumber, pos.Column);
            return Task.FromResult<CompletionList?>(new CompletionList(
            [
                new CompletionItem
                {
                    Label = "WriteLine",
                    Kind = CompletionItemKind.Method,
                    Detail = "void Console.WriteLine(string value)",
                    Documentation = new MarkdownString("Writes a **line** to standard output."),
                    InsertText = "WriteLine(${1:value})$0",
                    InsertTextRules = CompletionItemInsertTextRule.InsertAsSnippet,
                    Range = range,
                },
                new CompletionItem
                {
                    Label = "Write",
                    Kind = CompletionItemKind.Method,
                    InsertText = "Write()",
                    Range = range,
                },
            ]));
        }
    }

    private sealed class DemoHoverProvider : IHoverProvider
    {
        public Task<Hover?> ProvideHover(TextModel model, EditorPosition pos, CancellationToken ct, HoverContext? ctx = null) =>
            Task.FromResult<Hover?>(new Hover([new MarkdownString("```csharp\nint sum\n```\nComputed total.")]));
    }

    private sealed class DemoSignatureProvider : ISignatureHelpProvider
    {
        public IReadOnlyList<string> SignatureHelpTriggerCharacters => ["(", ","];

        public Task<SignatureHelpResult?> ProvideSignatureHelp(TextModel model, EditorPosition pos, CancellationToken ct, SignatureHelpContext ctx) =>
            Task.FromResult<SignatureHelpResult?>(new SignatureHelpResult(new SignatureHelp(
            [
                new SignatureInformation("Add(int a, int b)",
                [
                    new ParameterInformation { Label = "int a", Documentation = "First addend" },
                    new ParameterInformation { Label = "int b", Documentation = "Second addend" },
                ]),
                new SignatureInformation("Add(double a, double b)",
                [
                    new ParameterInformation { Label = "double a" },
                    new ParameterInformation { Label = "double b" },
                ]),
            ], ActiveSignature: 0, ActiveParameter: 1)));
    }

    private sealed class DemoCodeActionProvider : ICodeActionProvider
    {
        public Task<CodeActionList?> ProvideCodeActions(TextModel model, EditorRange range, CodeActionContext ctx, CancellationToken ct) =>
            Task.FromResult<CodeActionList?>(new CodeActionList(
            [
                new CodeAction("Convert 'var' to 'int'")
                {
                    Kind = "quickfix",
                    IsPreferred = true,
                    Edit = new WorkspaceEdit([new WorkspaceTextEdit(model.Uri, new TextEdit(new EditorRange(1, 1, 1, 4), "int"))]),
                },
            ]));
    }

    private sealed class DemoRenameProvider : IRenameProvider
    {
        public Task<RenameEdits?> ProvideRenameEdits(TextModel model, EditorPosition pos, string newName, CancellationToken ct) =>
            Task.FromResult<RenameEdits?>(new RenameEdits(new WorkspaceEdit(
            [
                new WorkspaceTextEdit(model.Uri, new TextEdit(new EditorRange(1, 5, 1, 8), newName)),
                new WorkspaceTextEdit(model.Uri, new TextEdit(new EditorRange(2, 8, 2, 11), newName)),
            ])));
    }

    private sealed class DemoNavProvider : IDefinitionProvider, IReferenceProvider
    {
        public Task<IReadOnlyList<LocationLink>?> ProvideDefinition(TextModel model, EditorPosition pos, CancellationToken ct) =>
            Task.FromResult<IReadOnlyList<LocationLink>?>([new LocationLink(model.Uri, new EditorRange(1, 5, 1, 8))]);

        public Task<IReadOnlyList<Location>?> ProvideReferences(TextModel model, EditorPosition pos, ReferenceContext ctx, CancellationToken ct) =>
            Task.FromResult<IReadOnlyList<Location>?>([
                new Location(model.Uri, new EditorRange(1, 5, 1, 8)),
                new Location(model.Uri, new EditorRange(2, 8, 2, 11)),
            ]);
    }

    private sealed class DemoInlineProviders : ICodeLensProvider, IInlayHintsProvider, IInlineCompletionsProvider,
        IDocumentSemanticTokensProvider, IDocumentFormattingEditProvider
    {
        public Task<CodeLensList?> ProvideCodeLenses(TextModel model, CancellationToken ct) =>
            Task.FromResult<CodeLensList?>(new CodeLensList([new CodeLens(new EditorRange(1, 1, 1, 1)) { Command = new LanguageCommand("noop", "2 references") }]));

        public Task<InlayHintList?> ProvideInlayHints(TextModel model, EditorRange range, CancellationToken ct) =>
            Task.FromResult<InlayHintList?>(new InlayHintList([new InlayHint(new EditorPosition(1, 10)) { Label = ": int", Kind = InlayHintKind.Type, PaddingLeft = true }]));

        public Task<InlineCompletions?> ProvideInlineCompletions(TextModel model, EditorPosition pos, InlineCompletionContext ctx, CancellationToken ct) =>
            Task.FromResult<InlineCompletions?>(new InlineCompletions([new InlineCompletion { InsertText = " + 42;" }]));

        public SemanticTokensLegend GetLegend() => new(["class", "variable"], ["deprecated"]);

        public Task<SemanticTokensOrEdits?> ProvideDocumentSemanticTokens(TextModel model, string? lastResultId, CancellationToken ct) =>
            Task.FromResult<SemanticTokensOrEdits?>(new SemanticTokens([0u, 4u, 3u, 1u, 1u])); // line 1 col 5 len 3 deprecated

        public void ReleaseDocumentSemanticTokens(string? resultId) { }

        public Task<IReadOnlyList<TextEdit>?> ProvideDocumentFormattingEdits(TextModel model, FormattingOptions opts, CancellationToken ct) =>
            Task.FromResult<IReadOnlyList<TextEdit>?>([new TextEdit(new EditorRange(1, 1, 1, model.GetLineMaxColumn(1)), "int total = 1;")]);
    }

    [Fact]
    public async Task CodeEditor_Suggest_Hover_ParameterHints_CodeAction_Rename_GoToPeek_EndToEnd()
    {
        CodeEditor? editor = null;
        using var host = new ArcTestHost(width: 960f, height: 520f);
        host.Mount(new CodeEditor
        {
            Text = "var foo = 1;\nreturn foo;",
            LanguageId = "csharp",
            OnReady = e => editor = e,
        });
        Assert.NotNull(editor);

        var lf = editor!.LanguageFeatures;
        LanguageSelector sel = "csharp";
        lf.CompletionProvider.Register(sel, new DemoCompletionProvider());
        lf.HoverProvider.Register(sel, new DemoHoverProvider());
        lf.SignatureHelpProvider.Register(sel, new DemoSignatureProvider());
        lf.CodeActionProvider.Register(sel, new DemoCodeActionProvider());
        lf.RenameProvider.Register(sel, new DemoRenameProvider());
        var nav = new DemoNavProvider();
        lf.DefinitionProvider.Register(sel, nav);
        lf.ReferenceProvider.Register(sel, nav);

        // 1. Suggest popup + Markdown docs + snippet accept
        editor.SetText("Console.Wr");
        editor.SetPosition(new EditorPosition(1, 11));
        var suggest = editor.GetContribution<SuggestController>(SuggestController.Id)!;
        await suggest.TriggerAsync(CompletionTriggerKind.Invoke, null);
        Assert.True(suggest.IsOpen);
        Assert.Equal(2, suggest.VisibleItemCount);
        host.AdvanceClock(20);
        using (var bmp = host.RenderBitmap(Color.Black))
            Assert.True(ArcTestHost.CountNonColorPixels(bmp, Color.Black) > 2000);
        suggest.MoveSelection(1); // "Write" -> "WriteLine" (snippet)
        Assert.True(suggest.AcceptSelected());
        Assert.Contains("WriteLine(value)", editor.GetText(), StringComparison.Ordinal);

        // 2. ContentHover with Markdown + Marker diagnostic
        editor.SetText("var foo = 1;\nreturn foo;");
        editor.MarkerService.ChangeOne("diag", editor.Model.Uri,
        [
            new MarkerData { Severity = MarkerSeverity.Warning, Message = "Demo warning", StartLineNumber = 1, StartColumn = 5, EndLineNumber = 1, EndColumn = 8 },
        ]);
        var hover = editor.GetContribution<ContentHoverController>(ContentHoverController.Id)!;
        await hover.ShowAtAsync(new EditorPosition(1, 6));
        Assert.True(hover.IsOpen);
        Assert.Contains("Computed total", hover.ContentMarkdown, StringComparison.Ordinal);
        host.AdvanceClock(20);
        using (var bmp = host.RenderBitmap(Color.Black))
            Assert.True(ArcTestHost.CountNonColorPixels(bmp, Color.Black) > 2000);
        hover.Hide();

        // 3. ParameterHints + overload switch
        var sig = editor.GetContribution<ParameterHintsController>(ParameterHintsController.Id)!;
        await sig.TriggerAsync(SignatureHelpTriggerKind.Invoke, "(");
        Assert.True(sig.IsOpen);
        Assert.Equal(2, sig.ActiveSignatureHelp?.Signatures.Count);
        sig.CycleOverload(1);
        sig.Hide();

        // 4. CodeAction QuickFix applying WorkspaceEdit
        editor.SetSelection(new EditorSelection(1, 1, 1, 4));
        var ca = editor.GetContribution<CodeActionController>(CodeActionController.Id)!;
        await ca.ShowAsync(CodeActionTriggerType.Invoke);
        Assert.True(ca.IsOpen);
        Assert.Single(ca.AvailableActions);
        Assert.True(await ca.ApplyIndexAsync(0));
        Assert.StartsWith("int foo = 1;", editor.GetText(), StringComparison.Ordinal);

        // 5. Rename Symbol (F2) across multiple lines
        editor.SetPosition(new EditorPosition(1, 6));
        var rename = editor.GetContribution<RenameController>(RenameController.Id)!;
        await rename.StartAsync();
        Assert.True(rename.IsOpen);
        Assert.Equal("foo", rename.NewName);
        Assert.True(await rename.CommitAsync("bar"));
        Assert.Equal("int bar = 1;\nreturn bar;", editor.GetText());

        // 6. GoTo Definition & Peek References
        editor.SetPosition(new EditorPosition(2, 9));
        var go = editor.GetContribution<NavigationAndPeekController>(NavigationAndPeekController.Id)!;
        await go.GoToDefinitionAsync(peek: false);
        Assert.Equal(1, editor.GetPosition()?.LineNumber);

        await go.FindReferencesAsync();
        Assert.True(go.IsPeekOpen);
        Assert.Equal(2, go.PeekLocations.Count);
        go.JumpTo(1);
        Assert.False(go.IsPeekOpen);
        Assert.Equal(2, editor.GetPosition()?.LineNumber);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public async Task CodeEditor_CodeLens_InlayHints_InlineCompletions_SemanticTokens_ColorPicker_Format_SmartSelect_Unicode()
    {
        CodeEditor? editor = null;
        using var host = new ArcTestHost(width: 900f, height: 480f);
        host.Mount(new CodeEditor
        {
            Text = "var val = 1\nconst color = \"#3b82f6\";\nconst hidden = \"a\u200Bb\";",
            LanguageId = "typescript",
            ColorDecorators = true,
            SemanticHighlighting = true,
            OnReady = e => editor = e,
        });
        Assert.NotNull(editor);

        var lf = editor!.LanguageFeatures;
        LanguageSelector sel = "typescript";
        var demo = new DemoInlineProviders();
        lf.CodeLensProvider.Register(sel, demo);
        lf.InlayHintsProvider.Register(sel, demo);
        lf.InlineCompletionsProvider.Register(sel, demo);
        lf.DocumentSemanticTokensProvider.Register(sel, demo);
        lf.DocumentFormattingEditProvider.Register(sel, demo);

        // CodeLens + InlayHints + SemanticTokens + ColorPicker + UnicodeHighlighter
        var lens = editor.GetContribution<CodeLensController>(CodeLensController.Id)!;
        await lens.RefreshAsync();
        Assert.Equal(1, lens.LensCount);

        var inlay = editor.GetContribution<InlayHintsController>(InlayHintsController.Id)!;
        await inlay.RefreshAsync();
        Assert.Equal(1, inlay.HintCount);

        var sem = editor.GetContribution<SemanticTokensController>(SemanticTokensController.Id)!;
        await sem.RefreshAsync();
        Assert.Equal(1, sem.AppliedTokenCount);

        var color = editor.GetContribution<ColorPickerController>(ColorPickerController.Id)!;
        await color.RefreshAsync();
        Assert.Equal(1, color.ColorCount);

        var unicode = editor.GetContribution<UnicodeHighlighterController>(UnicodeHighlighterController.Id)!;
        Assert.Equal(1, unicode.HighlightCount);

        // Inline Completions ghost text + Tab accept
        editor.SetPosition(new EditorPosition(1, 12));
        var inline = editor.GetContribution<InlineCompletionsController>(InlineCompletionsController.Id)!;
        await inline.TriggerAsync(InlineCompletionTriggerKind.Explicit);
        Assert.True(inline.HasActiveSuggestion);
        Assert.Equal(" + 42;", inline.ActiveGhostText);

        host.AdvanceClock(20);
        using (var bmp = host.RenderBitmap(Color.Black))
            Assert.True(ArcTestHost.CountNonColorPixels(bmp, Color.Black) > 2000);

        Assert.True(inline.Accept());
        Assert.StartsWith("var val = 1 + 42;", editor.GetText(), StringComparison.Ordinal);

        // SmartSelect expand & shrink
        editor.SetPosition(new EditorPosition(1, 6));
        var smart = editor.GetContribution<SmartSelectController>(SmartSelectController.Id)!;
        await smart.ExpandAsync();
        Assert.Equal("val", editor.Model.GetValueInRange(editor.GetSelection()!.Value.Range));
        smart.Shrink();
        Assert.True(editor.GetSelection()!.Value.IsEmpty);

        // Format Document
        var fmt = editor.GetContribution<FormatController>(FormatController.Id)!;
        Assert.True(await fmt.FormatDocumentAsync());
        Assert.StartsWith("int total = 1;", editor.GetText(), StringComparison.Ordinal);
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void DiffEditor_SideBySide_Inline_HideUnchangedRegions_Navigate_And_Revert()
    {
        const string original = """
            line 01
            line 02
            line 03
            line 04
            line 05
            line 06
            line 07
            line 08
            old value = 10;
            line 10
            line 11
            line 12
            line 13
            line 14
            line 15
            line 16
            """;

        const string modified = """
            line 01
            line 02
            line 03
            line 04
            line 05
            line 06
            line 07
            line 08
            new value = 20;
            extra line = 30;
            line 10
            line 11
            line 12
            line 13
            line 14
            line 15
            line 16
            """;

        DiffEditor? diff = null;
        DiffComputedEventArgs? lastArgs = null;
        using var host = new ArcTestHost(width: 1100f, height: 520f);
        host.Mount(new DiffEditor
        {
            OriginalText = original,
            ModifiedText = modified,
            LanguageId = "csharp",
            RenderSideBySide = true,
            HideUnchangedRegions = true,
            OnReady = d => diff = d,
            OnDiffComputed = a => lastArgs = a,
        });

        Assert.NotNull(diff);
        Assert.NotNull(lastArgs);
        Assert.False(lastArgs!.IsIdentical);
        Assert.Equal(1, lastArgs.ChangeCount);
        Assert.Equal(2, lastArgs.InsertedLineCount);
        Assert.Equal(1, lastArgs.RemovedLineCount);
        Assert.True(diff!.UnchangedRegions.Count >= 1);

        // Side-by-side render
        using (var bmpSide = host.RenderBitmap(Color.Black))
            Assert.True(ArcTestHost.CountNonColorPixels(bmpSide, Color.Black) > 3000);

        // Navigate with GoToNextDiff
        Assert.True(diff.GoToNextDiff());
        Assert.Equal(9, diff.ModifiedEditor?.GetPosition()?.LineNumber);

        // Expand unchanged regions
        diff.ExpandAllUnchangedRegions();
        Assert.All(diff.UnchangedRegions, r => Assert.True(r.IsFullyVisible));

        // Switch to Inline mode & verify deleted ViewZone renders cleanly
        host.Mount(new DiffEditor
        {
            OriginalText = original,
            ModifiedText = modified,
            LanguageId = "csharp",
            RenderSideBySide = false,
            HideUnchangedRegions = false,
            OnReady = d => diff = d,
            OnDiffComputed = a => lastArgs = a,
        });
        host.AdvanceClock(20);
        using (var bmpInline = host.RenderBitmap(Color.Black))
            Assert.True(ArcTestHost.CountNonColorPixels(bmpInline, Color.Black) > 2000);

        // Revert hunk restores exact original text
        Assert.True(diff!.RevertChange(9));
        Assert.Equal(original, diff.ModifiedEditor!.GetText());
        Assert.True(lastArgs!.IsIdentical);
        Assert.Empty(host.Diagnostics);
    }
}
