using System.Collections.Immutable;
using System.Diagnostics;
using StreamMark.Core.Highlighting;
using TextMateSharp.Grammars;
using TextMateSharp.Internal.Grammars;
using TmFontStyle = TextMateSharp.Themes.FontStyle;

namespace StreamMark.Highlighting.TextMate;

internal sealed class TextMateHighlightSession : IHighlightSession
{
    internal static readonly TimeSpan LineTimeLimit = TimeSpan.FromMilliseconds(50);
    internal const int MaxLineLength = 4000;
    internal static readonly TimeSpan RetryTimeLimit = TimeSpan.FromSeconds(1);

    private readonly ThemeContext? _context;
    private readonly string? _scopeName;
    private IGrammar? _grammar;
    private bool _grammarResolved;

    private string _code = string.Empty;
    private List<LineInfo> _lines = [];
    private ImmutableArray<HighlightToken>[]? _result;
    private bool _disposed;

    public TextMateHighlightSession(ThemeContext? context, string? scopeName)
    {
        _context = context;
        _scopeName = scopeName;
        _grammarResolved = context is null || scopeName is null;
    }

    internal int TokenizedLineCount { get; private set; }
    internal bool HasGrammar => _grammar is not null;

    public IReadOnlyList<ImmutableArray<HighlightToken>> Update(string code)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        code ??= string.Empty;

        if (_result is not null && string.Equals(code, _code, StringComparison.Ordinal))
        {
            return _result;
        }

        string old = _code;
        int prefix = old.AsSpan().CommonPrefixLength(code);

        int keep = _lines.Count;
        while (keep > 0 && (_lines[keep - 1].Newline < 0 || _lines[keep - 1].Newline >= prefix))
        {
            keep--;
        }

        bool pureAppend = prefix == old.Length;
        List<LineInfo> oldLines = _lines;
        List<LineInfo> lines;
        int suffix = 0;
        if (pureAppend)
        {
            lines = _lines;
            lines.RemoveRange(keep, lines.Count - keep);
        }
        else
        {
            lines = new List<LineInfo>(Math.Max(16, oldLines.Count + 8));
            for (int i = 0; i < keep; i++)
            {
                lines.Add(oldLines[i]);
            }

            int max = Math.Min(old.Length, code.Length) - prefix;
            while (suffix < max && old[old.Length - 1 - suffix] == code[code.Length - 1 - suffix])
            {
                suffix++;
            }
        }

        int delta = code.Length - old.Length;
        int suffixStart = code.Length - suffix;

        if (!_grammarResolved || _grammar is not null)
        {
            lock (_context!.Gate)
            {
                if (!_grammarResolved)
                {
                    _grammar = _context.GetGrammarLocked(_scopeName!);
                    _grammarResolved = true;
                }

                Retokenize(code, lines, keep, pureAppend ? null : oldLines, delta, suffixStart);
            }
        }
        else
        {
            Retokenize(code, lines, keep, null, delta, suffixStart);
        }

        _code = code;
        _lines = lines;

        var result = new ImmutableArray<HighlightToken>[lines.Count];
        for (int i = 0; i < result.Length; i++)
        {
            result[i] = lines[i].Tokens;
        }

        _result = result;
        return result;
    }

    private void Retokenize(string code, List<LineInfo> lines, int keep, List<LineInfo>? oldLines, int delta, int suffixStart)
    {
        int pos = keep == 0 ? 0 : lines[keep - 1].Newline + 1;
        IStateStack? state = keep == 0 ? null : lines[keep - 1].EndState;

        while (true)
        {
            int nl = code.IndexOf('\n', pos);
            int end = nl < 0 ? code.Length : nl;
            (ImmutableArray<HighlightToken> tokens, IStateStack? endState) = TokenizeLine(code, pos, end, state);
            lines.Add(new LineInfo(pos, nl, tokens, endState));
            if (nl < 0)
            {
                return;
            }

            state = endState;
            pos = nl + 1;

            if (oldLines is not null && nl >= suffixStart && endState is not null)
            {
                int m = FindLineByNewline(oldLines, nl - delta);
                if (m >= 0 && endState.Equals(oldLines[m].EndState))
                {
                    for (int k = m + 1; k < oldLines.Count; k++)
                    {
                        LineInfo o = oldLines[k];
                        lines.Add(new LineInfo(o.Start + delta, o.Newline < 0 ? -1 : o.Newline + delta, o.Tokens, o.EndState));
                    }

                    return;
                }
            }
        }
    }

    private (ImmutableArray<HighlightToken> Tokens, IStateStack? EndState) TokenizeLine(string code, int start, int end, IStateStack? state)
    {
        int contentEnd = end > start && code[end - 1] == '\r' ? end - 1 : end;
        int length = contentEnd - start;
        if (_grammar is null || length > MaxLineLength)
        {
            return (ImmutableArray<HighlightToken>.Empty, state);
        }

        int sliceLength = contentEnd == end && end < code.Length ? length + 1 : length;
        ReadOnlyMemory<char> text = sliceLength == code.Length
            ? code.AsMemory()
            : code.Substring(start, sliceLength).AsMemory();

        ITokenizeLineResult2 result;
        bool stoppedEarly;
        try
        {
            result = TokenizeTimed(text, state, LineTimeLimit, out stoppedEarly);
            if (stoppedEarly)
            {
                result = TokenizeTimed(text, state, RetryTimeLimit, out stoppedEarly);
            }
        }
        catch (Exception)
        {
            return (ImmutableArray<HighlightToken>.Empty, state);
        }

        TokenizedLineCount++;
        int[] raw = result.Tokens;
        IStateStack? endState = stoppedEarly ? state : result.RuleStack ?? state;
        if (raw is null || raw.Length < 2 || length == 0)
        {
            return (ImmutableArray<HighlightToken>.Empty, endState);
        }

        ImmutableArray<HighlightToken>.Builder builder = ImmutableArray.CreateBuilder<HighlightToken>(raw.Length / 2);
        int count = raw.Length / 2;
        for (int i = 0; i < count; i++)
        {
            int tokenStart = raw[2 * i];
            if (tokenStart >= length)
            {
                break;
            }

            int tokenEnd = i + 1 < count ? Math.Min(raw[2 * i + 2], length) : length;
            if (tokenEnd <= tokenStart)
            {
                continue;
            }

            int metadata = raw[2 * i + 1];
            uint foreground = _context!.ResolveForegroundLocked(EncodedTokenAttributes.GetForeground(metadata));
            HighlightFontStyle style = MapFontStyle(EncodedTokenAttributes.GetFontStyle(metadata));

            if (builder.Count > 0)
            {
                HighlightToken last = builder[^1];
                if (last.Foreground == foreground && last.Style == style && last.Start + last.Length == tokenStart)
                {
                    builder[^1] = last with { Length = tokenEnd - last.Start };
                    continue;
                }
            }

            builder.Add(new HighlightToken(tokenStart, tokenEnd - tokenStart, foreground, style));
        }

        return (builder.Count == builder.Capacity ? builder.MoveToImmutable() : builder.ToImmutable(), endState);
    }

    private ITokenizeLineResult2 TokenizeTimed(ReadOnlyMemory<char> text, IStateStack? state, TimeSpan limit, out bool stoppedEarly)
    {
        long started = Stopwatch.GetTimestamp();
        ITokenizeLineResult2 result = _grammar!.TokenizeLine2(text, state, limit);
        stoppedEarly = Stopwatch.GetElapsedTime(started) >= limit;
        return result;
    }

    private static HighlightFontStyle MapFontStyle(TmFontStyle style)
    {
        if (style <= TmFontStyle.None)
        {
            return HighlightFontStyle.None;
        }

        HighlightFontStyle result = HighlightFontStyle.None;
        if ((style & TmFontStyle.Bold) != 0) result |= HighlightFontStyle.Bold;
        if ((style & TmFontStyle.Italic) != 0) result |= HighlightFontStyle.Italic;
        if ((style & TmFontStyle.Underline) != 0) result |= HighlightFontStyle.Underline;
        if ((style & TmFontStyle.Strikethrough) != 0) result |= HighlightFontStyle.Strikethrough;
        return result;
    }

    private static int FindLineByNewline(List<LineInfo> lines, int newline)
    {
        int lo = 0, hi = lines.Count - 1;
        while (lo <= hi)
        {
            int mid = (lo + hi) >>> 1;
            int value = lines[mid].Newline;
            if (value < 0 || value > newline) hi = mid - 1;
            else if (value < newline) lo = mid + 1;
            else return mid;
        }

        return -1;
    }

    public void Dispose()
    {
        _disposed = true;
        _lines = [];
        _result = null;
        _code = string.Empty;
        _grammar = null;
    }

    private readonly record struct LineInfo(int Start, int Newline, ImmutableArray<HighlightToken> Tokens, IStateStack? EndState);
}
