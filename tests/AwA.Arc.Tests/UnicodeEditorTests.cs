using AwA.Arc.Editor;
using AwA.Arc.Editor.Languages;
using AwA.Arc.Editor.Model;
using AwA.Arc.Editor.Tokens;
using AwA.Arc.Editor.ViewLayout;
using AwA.Arc.Editor.ViewModel;
using AwAUI.Platform;

namespace AwA.Arc.Tests;

[Collection("ArcTheme")]
public sealed class UnicodeEditorTests
{
    private static EditorDocument Open(string text) => new(new Uri("file:///unicode.txt"), text, "plaintext");

    [Fact]
    public void PreeditReadsOnlyRequestedRangeAndPreservesSelectionUntilCommit()
    {
        string original = new string('中', 8192) + "旧词\U0001F680" + new string('文', 57000);
        using var doc = Open(original);
        using var host = new ArcTestHost();
        var editor = new CodeEditor(doc);
        host.Mount(editor);
        editor.FocusEditor();
        editor.SetSelection(new TextSelection(1, 8193, 1, 8195));
        var ime = editor.Surface.TextInputClient;
        const string preedit = "pin\U0001F600音";
        ime.SetComposition(preedit, new TextInputRange(1, 5));
        int offset = ime.Composition!.Value.Start;
        Assert.Equal(8194, offset);
        Assert.Equal(offset + 5, ime.Selection.End);
        Assert.True(ime.GetCaretRect().Height > 0);
        string combined = original.Insert(offset, preedit);
        Assert.Equal(combined.Length, ime.Length);
        foreach (var (a, b) in new[] { (0, 4), (1, 5), (-4, 0), (-2, 7), (10, -2), (6, 8), (7, 7) })
            Assert.Equal(combined[(offset + Math.Min(a, b))..(offset + Math.Max(a, b))],
                ime.GetText(new TextInputRange(offset + a, offset + b)));
        Assert.Equal(combined, ime.GetText(new TextInputRange(-1, ime.Length + 8)));
        long before = GC.GetAllocatedBytesForCurrentThread();
        string sample = ime.GetText(new TextInputRange(offset - 1, offset + 7));
        long bytes = GC.GetAllocatedBytesForCurrentThread() - before;
        Assert.Equal(8, sample.Length);
        Assert.True(bytes < original.Length, $"Short preedit query allocated {bytes} bytes");
        ime.SetComposition("", default);
        Assert.Null(ime.Composition);
        Assert.Equal(original, doc.GetText());
        Assert.Equal(8192, ime.Selection.Start);
        Assert.Equal(8194, ime.Selection.End);
        ime.SetComposition("xin", new TextInputRange(0, 3));
        ime.Commit("新");
        host.Frame();
        Assert.Equal(original.Remove(8192, 2).Insert(8192, "新"), doc.GetText());
        Assert.Equal(new TextPosition(1, 8194), editor.GetPosition());
        Assert.True(doc.Undo());
        Assert.Equal(original, doc.GetText());
        Assert.Empty(host.Diagnostics);
    }

    [Theory]
    [InlineData("e\u0301", 1)]
    [InlineData("\U0001F469\u200D\U0001F4BB", 1)]
    [InlineData("\U0001F469\u200D\U0001F4BB", 3)]
    [InlineData("\U0001F1E8\U0001F1F3", 2)]
    public void ShapingKeepsWholeGraphemesAtPieceEdges(string cluster, int split)
    {
        int prefix = CodeEditorTextCache.ChunkLength - split;
        string text = new string('x', prefix) + cluster + "\t中\u05d0" + new string('x', 9000);
        using var doc = Open(text);
        using var host = new ArcTestHost();
        var editor = new CodeEditor(doc);
        host.Mount(editor);
        using var cache = new CodeEditorTextCache(editor.Surface.Metrics);
        // Split the source itself at a UTF-16 boundary, including inside a surrogate pair.
        int cut = prefix + split;
        LineTextSource source = text.Remove(cut, 1);
        using var actual = new CodeEditorShapedLine(cache, source.Insert(cut, text.Substring(cut, 1)), 4);
        using var expected = new CodeEditorShapedLine(cache, text[prefix..(prefix + cluster.Length)], 4);
        Assert.Equal(cache.GetLine(text, 4, null).Text, actual.Text);
        double origin = prefix * editor.Surface.Metrics.CharWidth;
        Assert.Equal(origin + expected.GetX(1), actual.GetX(prefix + 1), 3);
        Assert.Equal(origin + expected.Width, actual.GetX(prefix + cluster.Length + 1), 3);
        Assert.Equal(prefix + 1, actual.GetColumn(origin));
        editor.SetSelection(new TextSelection(1, prefix + 1, 1, prefix + cluster.Length + 1));
        host.Frame();
        Assert.Equal(cluster, editor.Surface.TextInputClient.GetText(editor.Surface.TextInputClient.Selection));
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void DenseTabsAcrossSnapshotEdgesPreserveExpandedTextAndHitTesting()
    {
        string text = string.Concat(Enumerable.Repeat("\t中\t\tx", 2600));
        using var doc = Open(text);
        doc.ApplyEdits(new EditorDocumentEditBatch(doc.Version, [new EditorDocumentEdit(1, 513, 1, 513, "\t")]));
        using var host = new ArcTestHost();
        var editor = new CodeEditor(doc);
        host.Mount(editor);
        using var cache = new CodeEditorTextCache(editor.Surface.Metrics);
        using var shaped = new CodeEditorShapedLine(cache, doc.Model.GetLineSource(1), 4);
        var reference = cache.GetLine(text.Insert(512, "\t"), 4, null);
        Assert.Equal(reference.Text, shaped.Text);
        foreach (int column in new[] { 1, 510, 512, 513, 514, 4096, 8193, doc.Length + 1 })
        {
            double x = reference.GetX(column);
            Assert.Equal(x, shaped.GetX(column));
            Assert.Equal(reference.GetColumn(x), shaped.GetColumn(x));
        }
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void DenseJoinersRemainVisibleAfterScrollingAndEditing()
    {
        const string emoji = "\U0001F469\u200D\U0001F4BB";
        using var doc = Open(string.Concat(Enumerable.Repeat(emoji, 3000)));
        using var host = new ArcTestHost();
        var editor = new CodeEditor(doc);
        host.Mount(editor);
        editor.FocusEditor();
        host.Frame();
        var warnings = editor.GetContribution<UnicodeHighlighterController>(UnicodeHighlighterController.Id)!;
        Assert.Equal(3000, warnings.HighlightCount);
        Assert.Single(doc.Model.GetAllDecorations(), d => d.Options.ClassName == UnicodeHighlighterController.SegmentedClass);
        editor.Surface.UpdateMaxLineWidth(reset: true);
        var layout = editor.ViewModel!.ViewLayout;
        layout.SetScrollPosition(new NewScrollPosition(ScrollLeft: 15000), ScrollType.Immediate);
        host.Frame();
        double left = layout.GetCurrentScrollLeft();
        Assert.True(left > 0);
        var shaped = editor.Surface.GetShapedLine(1, new TextRange(1, 1, 1, doc.Length + 1));
        var (start, end) = shaped.VisibleOffsets(left, left + 600);
        Assert.InRange(start, 1, doc.Length - 1);
        Assert.InRange(end - start, 1, 2048);
        int index = UnicodeHighlighterController.NextWarning(doc.Model.GetLineSource(1), start, end);
        Assert.InRange(index, start, end - 1);
        Assert.Equal(2, index % emoji.Length);
        using (var bitmap = host.RenderBitmap(AwAUI.Color.Black))
        {
            int different = ArcTestHost.CountNonColorPixels(bitmap, editor.Surface.Palette.Warning, 12);
            Assert.True(bitmap.Width * bitmap.Height - different > 10, "No warning border after horizontal scroll");
        }
        editor.SetSelection(new TextSelection(1, 1, 1, 1 + emoji.Length));
        host.TypeText("中");
        host.AdvanceClock(300);
        host.Frame();
        Assert.Equal(2999, warnings.HighlightCount);
        Assert.Empty(host.Diagnostics);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void CustomLexerPreservesAbsoluteOffsetsColorAndCrossLineState(bool segmented)
    {
        string line = new string('中', 65536) + "\U0001F680#token";
        using var doc = Open(line + "\nnext");
        var meta = NullTokenize.TokenizeEncoded(doc.Services.LanguageService.Codec.EncodeLanguageId("plaintext"), NullState.Instance).Tokens[1];
        Lexer lexer = segmented ? new SegmentedLexer(meta) : new Lexer(meta);
        doc.Services.TokenizationRegistry.Register("plaintext", lexer);
        doc.ApplyEdits(new EditorDocumentEditBatch(doc.Version, [new EditorDocumentEdit(1, 1025, 1, 1025, "字")]));
        var tokenizer = doc.Model.Tokenization;
        tokenizer.ForceTokenization(2);
        var tokens = tokenizer.GetLineTokens(1);
        Assert.Equal(line.IndexOf('#') + 1, tokens.GetEndOffset(0));
        Assert.Equal(line.Length + 1, tokens.GetEndOffset(1));
        Assert.Equal(StandardTokenType.Comment, tokens.GetStandardTokenType(1));
        Assert.NotEqual(tokens.GetForeground(0), tokens.GetForeground(1));
        Assert.True(lexer.SawState);
        Assert.Equal(segmented, lexer.Segments > 0);
        Assert.Equal(!segmented, lexer.LongStrings > 0);
        Assert.Equal(StandardTokenType.Comment, tokenizer.GetTokenTypeIfInsertingCharacter(1, 513, "#"));
        Assert.Equal(line.Insert(1024, "字"), doc.GetLineContent(1));
        if (!segmented) return;
        long before = GC.GetAllocatedBytesForCurrentThread();
        var predicted = tokenizer.GetTokenTypeIfInsertingCharacter(1, 514, "#");
        long bytes = GC.GetAllocatedBytesForCurrentThread() - before;
        Assert.Equal(StandardTokenType.Comment, predicted);
        Assert.True(bytes < line.Length, $"Prediction allocated {bytes} bytes");
        Assert.Equal(0, lexer.LongStrings);
        lexer.Throw = true;
        Assert.Equal(StandardTokenType.Other, tokenizer.GetTokenTypeIfInsertingCharacter(1, 513, "#"));
    }

    private sealed class AfterMarker : IState
    {
        public IState Clone() => new AfterMarker();
        public bool Equals(IState other) => other is AfterMarker;
    }

    private class Lexer(uint meta) : ITokenizationSupport
    {
        public int LongStrings, Segments;
        public bool SawState, Throw;
        public IState GetInitialState() => NullState.Instance;
        public TokenizationResult Tokenize(string line, bool hasEOL, IState state) => NullTokenize.Tokenize("plaintext", state);
        public EncodedTokenizationResult TokenizeEncoded(string line, bool hasEOL, IState state)
        {
            if (line.Length >= TextModel.SegmentedLineThreshold) LongStrings++;
            if (line == "next" && state is AfterMarker) SawState = true;
            return Result(line.IndexOf('#'), state);
        }

        protected EncodedTokenizationResult Result(int index, IState state)
        {
            uint comment = (meta ^ (3u << MetadataConsts.ForegroundOffset)) | ((uint)StandardTokenType.Comment << MetadataConsts.TokenTypeOffset);
            return index > 0 ? new([0, meta, (uint)index, comment], new AfterMarker()) : new([0, meta], state);
        }
    }

    private sealed class SegmentedLexer(uint meta) : Lexer(meta), ISegmentedTokenizationSupport
    {
        public EncodedTokenizationResult TokenizeEncoded(LineTextSource line, bool hasEOL, IState state)
        {
            Segments++;
            if (Throw) throw new InvalidOperationException("test lexer failure");
            for (int pos = 0; pos < line.Length;)
            {
                var part = line.Read(pos);
                int index = part.IndexOf('#');
                if (index >= 0) return Result(pos + index, state);
                pos += part.Length;
            }
            return Result(-1, state);
        }
    }
}
