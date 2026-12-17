using System;
using System.Collections;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Threading.Tasks;
using AwAUI;

namespace AwA.Arc;

/// <summary>Syntax role of a highlighted span (Arc's syntax palette roles).</summary>
internal enum CodeBlockSyntaxKind : byte
{
    None,
    Comment,
    String,
    Number,
    Keyword,
    Type,
    Function,
    Property,
    Tag,
    Punctuation,

    /// <summary>An added line of a diff (Arc's success color).</summary>
    Inserted,

    /// <summary>A removed line of a diff (Arc's danger color).</summary>
    Deleted
}

/// <summary>A highlighted range of the displayed source.</summary>
internal readonly record struct CodeBlockSyntaxSpan(int Start, int Length, CodeBlockSyntaxKind Kind);

/// <summary>
/// A syntax highlighter that <see cref="CodeBlock"/> and <c>AwA.Arc.Markdown</c> fenced code blocks read their
/// roles from. <c>AwA.Arc</c> ships none by default; <c>ArcHighlighting.Enable()</c> (in <c>AwA.Arc.Highlighting</c>)
/// installs the pure-.NET Monarch highlighter.
/// </summary>
/// <remarks>Implementations are thread safe; a session is used by one thread at a time.</remarks>
internal interface ICodeSyntaxHighlighter
{
    /// <summary>Whether <paramref name="language"/> has a grammar.</summary>
    bool SupportsLanguage(string language);

    /// <summary>Creates an incremental session for a language <see cref="SupportsLanguage"/> accepted.</summary>
    ICodeSyntaxSession CreateSession(string language);

    /// <summary>Loads these languages' grammars in the background; unknown names are ignored. The task never fails.</summary>
    Task PrewarmAsync(IEnumerable<string> languages);
}

/// <summary>An incremental highlighting session for one source in one language.</summary>
internal interface ICodeSyntaxSession : IDisposable
{
    /// <summary>
    /// Highlights <paramref name="code"/>: one entry per '\n'-separated line, each with the line's role spans (ascending,
    /// non-overlapping, offsets relative to the line start, plain text left out). An unchanged line keeps the same
    /// array as in the previous result.
    /// </summary>
    IReadOnlyList<ImmutableArray<CodeBlockSyntaxSpan>> Update(string code);
}

/// <summary>Projects a single line's raw syntax spans (in source coordinates) into a target token array.</summary>
internal delegate ImmutableArray<TToken> SyntaxLineProjector<TToken>(ReadOnlySpan<CodeBlockSyntaxSpan> spans, int lineStart);

/// <summary>
/// Optional fast path on <see cref="ICodeSyntaxSession"/> that projects newly tokenized lines directly into a caller's
/// <see cref="AppendOnlyLineBuffer{T}"/> without intermediate <see cref="CodeBlockSyntaxSpan"/> arrays or per-update
/// O(lines) snapshot copies.
/// </summary>
internal interface IProjectedCodeSyntaxSession : ICodeSyntaxSession
{
    IReadOnlyList<ImmutableArray<TToken>> UpdateProjected<TToken>(
        string code,
        ref AppendOnlyLineBuffer<TToken> buffer,
        SyntaxLineProjector<TToken> projectLine);
}

/// <summary>
/// Immutable, thread-safe snapshot of a session's highlighted lines. Slots <c>0 .. committedCount - 1</c> live in an
/// append-only backing array whose populated entries are never overwritten; the final (active) line lives directly on
/// the snapshot so streaming appends are O(1) with zero prefix copying.
/// </summary>
internal sealed class AppendOnlyLineSnapshot<T> : IReadOnlyList<ImmutableArray<T>>
{
    private readonly ImmutableArray<T>[] _committed;
    private readonly int _committedCount;
    private readonly ImmutableArray<T> _lastLine;

    public AppendOnlyLineSnapshot(ImmutableArray<T>[] committed, int committedCount, ImmutableArray<T> lastLine)
    {
        _committed = committed;
        _committedCount = committedCount;
        _lastLine = lastLine;
    }

    public int Count => _committedCount + 1;

    public ImmutableArray<T> this[int index]
    {
        get
        {
            if ((uint)index < (uint)_committedCount)
            {
                return _committed[index];
            }
            if (index == _committedCount)
            {
                return _lastLine;
            }
            throw new ArgumentOutOfRangeException(nameof(index));
        }
    }

    public IEnumerator<ImmutableArray<T>> GetEnumerator()
    {
        for (var i = 0; i < _committedCount; i++)
        {
            yield return _committed[i];
        }
        yield return _lastLine;
    }

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
}

/// <summary>
/// Single-threaded append-only line storage owned by an incremental highlighting session. Populated slots in
/// <see cref="_committed"/> are strictly write-once; growth and non-append edits allocate a new array so previously
/// published <see cref="AppendOnlyLineSnapshot{T}"/> instances remain immutable and safe for concurrent UI reads.
/// </summary>
internal struct AppendOnlyLineBuffer<T>
{
    private ImmutableArray<T>[]? _committed;
    private int _committedCount;
    private ImmutableArray<T> _lastLine;
    private bool _hasSnapshot;

    public readonly int CommittedCount => _committedCount;

    public readonly void CapturePrevious(out ImmutableArray<T>[]? committed, out int committedCount, out ImmutableArray<T> lastLine)
    {
        committed = _committed;
        committedCount = _committedCount;
        lastLine = _lastLine;
    }

    public static ImmutableArray<T> ReadLine(ImmutableArray<T>[]? committed, int committedCount, ImmutableArray<T> lastLine, int index)
        => index < committedCount ? committed![index] : lastLine;

    public void PrepareForUpdate(int keepCompleteLines)
    {
        if (_committed is null)
        {
            _committed = new ImmutableArray<T>[Math.Max(16, keepCompleteLines + 8)];
            _committedCount = 0;
            return;
        }
        if (keepCompleteLines < _committedCount)
        {
            var next = new ImmutableArray<T>[Math.Max(16, keepCompleteLines + 8)];
            if (keepCompleteLines > 0)
            {
                Array.Copy(_committed, 0, next, 0, keepCompleteLines);
            }
            _committed = next;
            _committedCount = keepCompleteLines;
        }
    }

    public void CommitCompleteLine(ImmutableArray<T> line)
    {
        var committed = _committed!;
        if (_committedCount == committed.Length)
        {
            var next = new ImmutableArray<T>[committed.Length * 2];
            Array.Copy(committed, 0, next, 0, _committedCount);
            committed = next;
            _committed = committed;
        }
        committed[_committedCount++] = line;
    }

    public AppendOnlyLineSnapshot<T> CompleteSnapshot(ImmutableArray<T> lastLine)
    {
        _lastLine = lastLine;
        _hasSnapshot = true;
        return new AppendOnlyLineSnapshot<T>(_committed!, _committedCount, lastLine);
    }

    public void Reset()
    {
        _committed = null;
        _committedCount = 0;
        _lastLine = default;
        _hasSnapshot = false;
    }

    public readonly bool HasSnapshot => _hasSnapshot;
}

/// <summary>
/// The installed <see cref="ICodeSyntaxHighlighter"/> and helpers shared by <see cref="CodeBlock"/> and Markdown.
/// </summary>
internal static class CodeBlockHighlighter
{
    private static volatile ICodeSyntaxHighlighter? s_provider;

    /// <summary>The number of <see cref="CodeBlockSyntaxKind"/> values (palettes are indexed by role).</summary>
    public const int KindCount = (int)CodeBlockSyntaxKind.Deleted + 1;

    /// <summary>
    /// The highlighter in use, or null for plain text. Installed by <c>ArcHighlighting.Enable()</c>.
    /// </summary>
    public static ICodeSyntaxHighlighter? Provider
    {
        get => s_provider;
        set => s_provider = value;
    }

    /// <summary>Arc's <c>normaliseLanguage</c> for the header label: lower case, no leading dot.</summary>
    public static string NormalizeLanguage(string? language)
    {
        if (string.IsNullOrEmpty(language))
        {
            return string.Empty;
        }
        var lower = language.ToLowerInvariant();
        return lower.StartsWith('.') ? lower[1..] : lower;
    }

    /// <summary>Whether the installed highlighter has a grammar for <paramref name="language"/>.</summary>
    public static bool SupportsLanguage(string? language)
        => !string.IsNullOrWhiteSpace(language) && s_provider is { } provider && provider.SupportsLanguage(language);

    /// <summary>Creates a session, or null when nothing highlights the language (plain text).</summary>
    public static ICodeSyntaxSession? CreateSession(string? language)
        => !string.IsNullOrWhiteSpace(language) && s_provider is { } provider && provider.SupportsLanguage(language)
            ? provider.CreateSession(language)
            : null;

    /// <summary>
    /// Appends a session result as absolute spans of <paramref name="code"/> (lines are separated by '\n').
    /// </summary>
    public static void AppendSpans(string code, IReadOnlyList<ImmutableArray<CodeBlockSyntaxSpan>> lines, List<CodeBlockSyntaxSpan> output)
    {
        var lineStart = 0;
        for (var i = 0; i < lines.Count && lineStart <= code.Length; i++)
        {
            var line = lines[i];
            if (!line.IsDefaultOrEmpty)
            {
                foreach (var span in line)
                {
                    output.Add(span with { Start = lineStart + span.Start });
                }
            }
            var newline = code.IndexOf('\n', lineStart);
            if (newline < 0)
            {
                break;
            }
            lineStart = newline + 1;
        }
    }
}

/// <summary>
/// Arc's syntax role colors: comments and punctuation use neutral text roles, the rest use hand-tuned OKLCH colors
/// per light/dark appearance. Shared by <see cref="CodeBlock"/> and Markdown fenced code blocks.
/// </summary>
internal static class CodeBlockSyntaxColors
{
    public static Color Get(CodeBlockSyntaxKind kind, bool isDarkMode)
    {
        var n = ArcPalette.Neutrals(isDarkMode);
        return kind switch
        {
            CodeBlockSyntaxKind.Comment => n.TextMuted,
            CodeBlockSyntaxKind.Punctuation => n.TextSecondary,
            CodeBlockSyntaxKind.Inserted => n.Success,
            CodeBlockSyntaxKind.Deleted => n.Danger,
            CodeBlockSyntaxKind.String => isDarkMode ? Oklch.ToColor(0.77, 0.15, 150) : Oklch.ToColor(0.46, 0.13, 150),
            CodeBlockSyntaxKind.Number => isDarkMode ? Oklch.ToColor(0.80, 0.14, 75) : Oklch.ToColor(0.50, 0.14, 55),
            CodeBlockSyntaxKind.Keyword => isDarkMode ? Oklch.ToColor(0.78, 0.16, 285) : Oklch.ToColor(0.48, 0.15, 285),
            CodeBlockSyntaxKind.Type => isDarkMode ? Oklch.ToColor(0.79, 0.13, 230) : Oklch.ToColor(0.46, 0.13, 230),
            CodeBlockSyntaxKind.Function => isDarkMode ? Oklch.ToColor(0.80, 0.13, 25) : Oklch.ToColor(0.43, 0.12, 25),
            CodeBlockSyntaxKind.Property => isDarkMode ? Oklch.ToColor(0.79, 0.12, 85) : Oklch.ToColor(0.44, 0.12, 85),
            CodeBlockSyntaxKind.Tag => isDarkMode ? Oklch.ToColor(0.79, 0.13, 230) : Oklch.ToColor(0.46, 0.13, 230),
            _ => n.Foreground
        };
    }

    public static uint ToArgb(Color color)
    {
        byte a = (byte)Math.Clamp((int)Math.Round(color.A * 255f), 0, 255);
        byte r = (byte)Math.Clamp((int)Math.Round(color.R * 255f), 0, 255);
        byte g = (byte)Math.Clamp((int)Math.Round(color.G * 255f), 0, 255);
        byte b = (byte)Math.Clamp((int)Math.Round(color.B * 255f), 0, 255);
        return ((uint)a << 24) | ((uint)r << 16) | ((uint)g << 8) | b;
    }
}
