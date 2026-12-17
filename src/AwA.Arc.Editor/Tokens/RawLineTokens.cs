// Not in vscode: a line's tokens without the line text, for readers that only need token boundaries and metadata.

using AwA.Arc.Editor.Languages;

namespace AwA.Arc.Editor.Tokens;

/// <summary>
/// The tokens of one line as <see cref="LineTokens"/> sees them (end offset / metadata pairs), but without the line
/// text and without allocating: it either points at the token array the store already holds or describes the single
/// default token of a line that has no stored tokens. The bracket pair tokenizer reads every line this way and asks
/// for the text only where a token can contain brackets, instead of copying each line into a string.
/// </summary>
internal readonly struct RawLineTokens
{
    private readonly uint[]? _tokens;
    private readonly uint _defaultMetadata;
    private readonly int _lineLength;

    internal RawLineTokens(uint[]? tokens, uint defaultMetadata, int lineLength, ILanguageIdCodec languageIdCodec)
    {
        _tokens = tokens;
        _defaultMetadata = defaultMetadata;
        _lineLength = lineLength;
        LanguageIdCodec = languageIdCodec;
    }

    public ILanguageIdCodec LanguageIdCodec { get; }

    public int GetCount() => _tokens is null ? 1 : _tokens.Length >> 1;

    public uint GetMetadata(int tokenIndex) => _tokens is null ? _defaultMetadata : TokenAt((tokenIndex << 1) + 1);

    public int GetEndOffset(int tokenIndex) => _tokens is null ? _lineLength : (int)TokenAt(tokenIndex << 1);

    public int FindTokenIndexAtOffset(int offset) => _tokens is null ? 0 : LineTokens.FindIndexInTokensArray(_tokens, offset);

    private uint TokenAt(int index) => (uint)index < (uint)_tokens!.Length ? _tokens[index] : 0;
}
