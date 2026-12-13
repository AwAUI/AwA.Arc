using AwA.Arc.Editor;
using AwA.Arc.Editor.Languages;
using AwA.Arc.Editor.Languages.BuiltIn;
using AwA.Arc.Editor.Model;
using AwA.Arc.Editor.Model.BracketPairs;

namespace AwA.Arc.Tests;

[Collection("ArcTheme")]
public sealed class SegmentedEditorTests
{
    private static void Insert(EditorDocument doc, int offset, string content) =>
        doc.ApplyEdits(new EditorDocumentEditBatch(doc.Version, [new EditorDocumentEdit(1, offset + 1, 1, offset + 1, content)]));

    [Theory]
    [InlineData("<!--", 2047)]
    [InlineData("begin", 2048)]
    [InlineData("begin", 4094)]
    public void BracketWindowMatchesContiguousSearch(string marker, int start)
    {
        string prefix = new string(' ', start);
        using var doc = new EditorDocument(new Uri("file:///boundary.txt"), prefix + marker[2..] + new string(' ', 10000));
        Insert(doc, start, marker[..2]);
        var source = doc.Model.GetLineSource(1);
        Assert.True(source.IsSegmented);
        Assert.Equal(2, source.Read(start).Length);
        var rules = new BracketTokens(new(StringComparer.OrdinalIgnoreCase)
        {
            [marker] = TextTokenCache.Get(0, marker.Length),
        });
        Assert.True(rules.TryFindNextBracket(source, 0, source.Length, out int found, out var token));
        Assert.Equal(start, found);
        Assert.Same(rules.GetToken(marker), token);
        Assert.False(rules.TryFindNextBracket(source, 0, start + marker.Length - 1, out _, out _));
        if (marker == "begin")
        {
            Insert(doc, start, "x");
            var joined = doc.Model.GetLineSource(1);
            Assert.False(rules.TryFindNextBracket(joined, 0, joined.Length, out _, out _));
            Assert.True(rules.TryFindNextBracket(joined, start + 1, marker.Length, out int relative, out _));
            Assert.Equal(0, relative);
        }
    }

    [Theory]
    [InlineData("\n")]
    [InlineData("\r\n")]
    public void SegmentsPreserveTokenTextAndOldLineAcrossUndoAndUnicodeEdits(string eol)
    {
        var content = new string(' ', 8191) + "x\U0001F680";
        using var doc = new EditorDocument(new Uri("file:///segments.txt"), content + eol + "second");
        Insert(doc, 8191, "\t");
        Insert(doc, 2, "\t");
        string expected = content.Insert(8191, "\t").Insert(2, "\t");
        var tokens = doc.Model.Tokenization.GetLineTokens(1);
        var source = tokens.Source;
        Assert.True(source.IsSegmented);
        Assert.Equal(expected.Length, tokens.GetTextLength());
        Assert.Equal(TextModelUtils.ComputeIndentLevel(expected, 4), source.IndentLevel(4));
        Assert.Equal(expected[8190..], tokens.SliceAndInflate(8190, expected.Length, 0).GetLineContent());
        Assert.True(doc.Undo());
        Assert.Equal(expected, tokens.GetLineContent());
        Assert.Equal("second", doc.GetLineContent(2));
        Assert.True(doc.Redo());
        Assert.True(source.ContentEquals(doc.Model.GetLineSource(1)));
    }

    [Fact]
    public void SegmentedGridPreservesTabsAtEveryPieceAndViewportEdge()
    {
        using var doc = new EditorDocument(new Uri("file:///tabs.txt"), new string('x', 65536));
        foreach (int offset in new[] { 65536, 8192, 255, 128, 127, 0 }) Insert(doc, offset, "\t");
        using var host = new ArcTestHost();
        var editor = new CodeEditor(doc);
        host.Mount(editor);
        using var cache = new CodeEditorTextCache(editor.Surface.Metrics);
        var expected = cache.GetLine(doc.GetLineContent(1), 4, null);
        var actual = new CodeEditorShapedLine(cache, doc.Model.GetLineSource(1), 4);
        Assert.Equal(expected.Text, actual.Text);
        Assert.Equal(expected.Width, actual.Width);
        foreach (var offset in new[] { 0, 1, 126, 127, 128, 129, 130, 257, 8196, 65540, doc.Length })
        {
            double x = actual.GetX(offset + 1);
            Assert.Equal(expected.GetX(offset + 1), x);
            for (int dx = -8; dx <= 8; dx++) Assert.Equal(expected.GetColumn(x + dx), actual.GetColumn(x + dx));
            using var dc = new AwAUI.Graphics.DrawingContext(64);
            actual.Draw(dc, default, -x, 0, x, x + 700);
        }
        Assert.Empty(host.Diagnostics);
    }

    [Fact]
    public void LongCodeLinePreservesLanguageStateAndMatchedBrackets()
    {
        string text = "{" + new string(' ', 65536) + "}\nint answer = 42;";
        using var doc = new EditorDocument(new Uri("file:///long.cs"), text, "csharp");
        var language = BuiltInLanguages.All.Single(lang => lang.Id == "csharp");
        language.RegisterPermanent(doc.Services);
        using var config = doc.Services.LanguageConfigurationService.Register(language.Id, language.CreateConfiguration());
        using var host = new ArcTestHost();
        var editor = new CodeEditor(doc);
        host.Mount(editor);
        editor.FocusEditor();
        editor.SetPosition(new TextPosition(1, 2049));
        host.TypeText("x");
        doc.Model.Tokenization.ForceTokenization(2);
        var tokens = doc.Model.Tokenization.GetLineTokens(1);
        Assert.Equal(65539, tokens.GetTextLength());
        Assert.Equal("csharp", tokens.GetLanguageId(0));
        Assert.Equal(text.Insert(2048, "x"), doc.GetText());
        var brackets = doc.Model.GetBracketPairs(doc.Services.LanguageConfigurationService);
        var match = brackets.MatchBracket(new TextPosition(1, 2));
        Assert.NotNull(match);
        Assert.Equal(65539, match.Value.Close.StartColumn);
        Assert.Empty(host.Diagnostics);
    }
}
