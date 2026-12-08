using System;
using System.IO;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using AwA.Arc.Editor;
using AwA.Arc.Editor.Config;
using AwA.Arc.Editor.Diff;
using AwA.Arc.Editor.Languages;
using AwA.Arc.Editor.Languages.BuiltIn;
using AwA.Arc.Editor.Lsp.JsonRpc;
using AwA.Arc.Editor.Lsp.Protocol;
using AwA.Arc.Editor.Model;
using AwA.Arc.Editor.Platform;
using AwA.Arc.Editor.ViewModel;
using EditorViewModel = AwA.Arc.Editor.ViewModel.ViewModel;

namespace AwA.Arc.Tests;

public sealed class EditorEngineAndLspTests
{
    private sealed class NoopDisposable : IDisposable
    {
        public static NoopDisposable Instance { get; } = new();
        public void Dispose() { }
    }

    private sealed class NoDialogs : IUndoRedoDialogService
    {
        public ValueTask<UndoChoice> PromptAsync(UndoRedoPromptOptions options) => ValueTask.FromResult(UndoChoice.All);
        public ValueTask<bool> ConfirmAsync(UndoRedoConfirmOptions options) => ValueTask.FromResult(true);
    }

    private sealed class NoNotifications : IUndoRedoNotificationService
    {
        public void Warn(string message) { }
        public void Error(Exception error) { }
    }

    [Fact]
    public void TextModel_SupportsEditsUndoRedoSearchDecorationsTokenizationAndViewModel()
    {
        var services = new LanguageServices();
        foreach (var lang in BuiltInLanguages.All)
        {
            lang.RegisterPermanent(services);
        }

        var undoRedo = new UndoRedoService(new NoDialogs(), new NoNotifications());
        using var model = new TextModel(
            "public class Hello\n{\n    public int X => 1;\n}\n",
            "csharp",
            TextModelCreationOptions.Default,
            undoRedo,
            languageIdCodec: services.LanguageService.Codec,
            tokenizationRegistry: services.TokenizationRegistry);

        Assert.Equal(5, model.GetLineCount());
        Assert.Equal("public class Hello", model.GetLineContent(1));

        // Edit + Undo + Redo
        model.PushStackElement();
        model.PushEditOperations([], [new SingleEditOperation(new TextRange(3, 21, 3, 22), "42")], _ => null);
        Assert.Equal("    public int X => 42;", model.GetLineContent(3));

        model.Undo();
        Assert.Equal("    public int X => 1;", model.GetLineContent(3));

        model.Redo();
        Assert.Equal("    public int X => 42;", model.GetLineContent(3));

        // Search
        var matches = model.FindMatches("public", searchOnlyEditableRange: false, isRegex: false, matchCase: true, wordSeparators: null, captureMatches: false);
        Assert.Equal(2, matches.Count);

        // Decorations
        var decOpts = new ModelDecorationOptions("test") { InlineClassName = "kw" };
        var decIds = model.DeltaDecorations([], [new ModelDeltaDecoration(new TextRange(1, 1, 1, 7), decOpts)]);
        Assert.Single(decIds);
        Assert.Single(model.GetLineDecorations(1));

        // Tokenization via built-in Monarch csharp grammar
        model.Tokenization.ForceTokenization(1);
        var lineTokens = model.Tokenization.GetLineTokens(1);
        Assert.True(lineTokens.GetCount() >= 3);

        // ViewModel + Cursor
        var fontInfo = new FontInfo(
            pixelRatio: 1, fontFamily: BareFontInfo.DefaultFontFamily, fontWeight: BareFontInfo.DefaultFontWeight,
            fontSize: 14, fontFeatureSettings: "", fontVariationSettings: BareFontInfo.FontVariationOff,
            lineHeight: 20, letterSpacing: 0, isMonospace: true,
            typicalHalfwidthCharacterWidth: 8.4, typicalFullwidthCharacterWidth: 16.8,
            canUseHalfwidthRightwardsArrow: true, spaceWidth: 8.4, middotWidth: 8.4,
            wsmiddotWidth: 8.4, maxDigitWidth: 8.4, isTrusted: true);
        var config = new ViewModelConfiguration(new ViewModelOptions { FontInfo = fontInfo });
        var breaksFactory = new MonospaceLineBreaksComputerFactory(
            WrappingOptions.WordWrapBreakBeforeCharacters,
            WrappingOptions.WordWrapBreakAfterCharacters);
        using var vm = new EditorViewModel(
            1,
            config,
            model,
            breaksFactory,
            breaksFactory,
            _ => NoopDisposable.Instance,
            services.LanguageConfigurationService);

        vm.SetSelections("test", [new TextSelection(1, 1, 1, 7)]);
        Assert.Equal("public", model.GetValueInRange(vm.GetSelection().Range));
        Assert.True(vm.GetLineCount() >= 5);
    }

    [Fact]
    public void DefaultLinesDiffComputer_ComputesLineAndInnerChanges()
    {
        var diff = new DefaultLinesDiffComputer();
        var original = new[] { "line 1", "var x = 1;", "return x;" };
        var modified = new[] { "line 1", "var x = 2;", "var y = 3;", "return x + y;" };

        var result = diff.ComputeDiff(original, modified, new LinesDiffComputerOptions
        {
            IgnoreTrimWhitespace = false,
            MaxComputationTimeMs = 1000,
            ComputeMoves = true,
        });

        Assert.False(result.HitTimeout);
        Assert.NotEmpty(result.Changes);
    }

    [Fact]
    public async Task LspMessageFraming_RoundTripsContentLengthJsonRpc()
    {
        var markup = new LspMarkupContent("markdown", "**hello** `world`");
        var payload = new LspHover(new LspHoverContents(markup));
        var json = JsonSerializer.Serialize(payload, LspJsonContext.Default.LspHover);
        Assert.Contains("markdown", json);

        var framed = MessageWriter.Frame(Encoding.UTF8.GetBytes(json));
        using var stream = new MemoryStream(framed);
        var reader = new MessageReader(stream);

        var read = await reader.ReadAsync(CancellationToken.None);
        Assert.NotNull(read);
        var roundTripped = JsonSerializer.Deserialize(read!, LspJsonContext.Default.LspHover);
        Assert.NotNull(roundTripped);
        var roundTrippedMarkup = Assert.IsType<LspMarkupContent>(roundTripped!.Contents.Value);
        Assert.Equal("**hello** `world`", roundTrippedMarkup.Value);
    }
}
