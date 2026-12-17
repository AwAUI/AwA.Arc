using System.Text;
using AwA.Arc.Editor;
using AwA.Arc.Editor.Languages.BuiltIn;
using AwA.Arc.Editor.Model;
using AwA.Arc.Editor.Model.BracketPairs;
using AwA.Arc.Editor.Tokens;

namespace AwA.Arc.Tests;

/// <summary>
/// The bracket pair tokenizer reads lines as <see cref="RawLineTokens"/> views plus line spans instead of
/// <see cref="LineTokens"/> (which copies every line into a string). Both paths must yield the same tokens.
/// </summary>
public sealed class BracketPairTokenizerSourceTests
{
    [Fact]
    public void RawTokenPath_MatchesLineTokensPath_AndDoesNotMaterializeOrdinaryLines()
    {
        var text = BuildSource();
        using var doc = new EditorDocument(new Uri("file:///brackets/Source.cs"), text, "csharp");
        var language = BuiltInLanguages.All.Single(static l => l.Id == "csharp");
        using var configuration = doc.Services.LanguageConfigurationService.Register(language.Id, language.CreateConfiguration());
        var brackets = new LanguageAgnosticBracketTokens(
            new DenseKeyProvider<string>(),
            id => doc.Services.LanguageConfigurationService.GetLanguageConfiguration(id));

        // Half tokenized: the rest of the lines have no stored tokens and use the default token.
        doc.Model.Tokenization.ForceTokenization(doc.LineCount / 2);
        AssertSameTokens(doc.Model, brackets, expectBrackets: true);

        doc.Model.Tokenization.ForceTokenization(doc.LineCount);
        AssertSameTokens(doc.Model, brackets, expectBrackets: true);
    }

    private static void AssertSameTokens(TextModel model, LanguageAgnosticBracketTokens brackets, bool expectBrackets)
    {
        var raw = new CountingSource(new TextModelTokenizerSource(model), allowRaw: true);
        var legacy = new CountingSource(new TextModelTokenizerSource(model), allowRaw: false);

        var rawTokens = ReadAll(new TextBufferTokenizer(raw, brackets));
        var legacyTokens = ReadAll(new TextBufferTokenizer(legacy, brackets));

        Assert.Equal(legacyTokens, rawTokens);
        if (expectBrackets)
            Assert.True(rawTokens.Count(static t => t.Kind == TokenKind.OpeningBracket) > 20);

        // Only the over-long line (>= SegmentedLineThreshold) still goes through LineTokens.
        Assert.True(legacy.LineTokensCalls >= model.GetLineCount() - 1, $"legacy reads: {legacy.LineTokensCalls}");
        Assert.InRange(raw.LineTokensCalls, 1, 2);
    }

    private static List<(TokenKind Kind, Length Length, int BracketId)> ReadAll(ITokenizer tokenizer)
    {
        var tokens = new List<(TokenKind, Length, int)>();
        while (tokenizer.Read() is { } token)
            tokens.Add((token.Kind, token.Length, token.BracketId));
        return tokens;
    }

    private static string BuildSource()
    {
        var sb = new StringBuilder();
        sb.Append("namespace Demo;\n\n");
        for (int i = 0; i < 12; i++)
        {
            sb.Append("public sealed class Widget").Append(i).Append("<T> where T : class\n{\n");
            sb.Append("    private readonly int[] _values = [1, 2, 3];\n");
            sb.Append("    // comment with brackets ( [ { } ] )\n");
            sb.Append("    /* block { comment ( */\n");
            sb.Append("    public string Name => $\"{_values[0]} ({nameof(T)}) {{literal}}\";\n");
            sb.Append("    public char Open = '{';\n");
            sb.Append("    public string Verbatim = @\"C:\\path\\(x)[y]{z}\";\n");
            sb.Append("    public int Sum(int a, int b) { return (a + b) * _values[1]; }\n");
            sb.Append("\n}\n");
        }

        // One line over TextModel.SegmentedLineThreshold, which keeps using LineTokens.
        sb.Append("var longLine = new[] { ");
        while (sb.Length < 40_000)
            sb.Append("(1), [2], {3}, ");
        sb.Append("};\n");
        sb.Append("// end\n");
        return sb.ToString();
    }

    private sealed class CountingSource(ITokenizerSource inner, bool allowRaw) : ITokenizerSource
    {
        public int LineTokensCalls { get; private set; }

        public string GetValue() => inner.GetValue();

        public int GetLineCount() => inner.GetLineCount();

        public int GetLineLength(int lineNumber) => inner.GetLineLength(lineNumber);

        public LineTokens GetLineTokens(int lineNumber)
        {
            LineTokensCalls++;
            return inner.GetLineTokens(lineNumber);
        }

        public bool TryGetRawLineTokens(int lineNumber, out RawLineTokens tokens)
        {
            if (allowRaw)
                return inner.TryGetRawLineTokens(lineNumber, out tokens);
            tokens = default;
            return false;
        }

        public ReadOnlySpan<char> GetLineContentSpan(int lineNumber) => inner.GetLineContentSpan(lineNumber);
    }
}
