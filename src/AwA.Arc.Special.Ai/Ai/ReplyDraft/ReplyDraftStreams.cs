using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;

namespace AwA.Arc.Special.Ai;

/// <summary>
/// Streams for <see cref="ReplyDraft"/> (1:1 port of <c>TKCode.Arc.ReplyDraftStreams</c>): a wrapper that streams
/// a whole text locally and the deterministic chunker (3 to 8 words every 34ms). Nothing is sent.
/// </summary>
public static partial class ReplyDraftStreams
{
    /// <summary>The time between two chunks.</summary>
    internal static readonly TimeSpan ChunkInterval = TimeSpan.FromMilliseconds(34);

    /// <summary>How long a simulation "reads" before a fresh draft starts.</summary>
    internal static readonly TimeSpan ReadDelay = TimeSpan.FromMilliseconds(480);

    /// <summary>How long a simulated rewrite takes before its text arrives.</summary>
    internal static readonly TimeSpan RewriteDelay = TimeSpan.FromMilliseconds(560);

    /// <summary>
    /// Wraps a writer that returns the whole reply at once: its text is streamed locally in chunks of 3 to 8 words every
    /// 34ms, so the card looks the same as with a real stream.
    /// </summary>
    public static ReplyDraftGenerator FromText(Func<ReplyDraftRequest, Task<string>> write)
    {
        ArgumentNullException.ThrowIfNull(write);
        return request => FromTextCore(write, request);
    }

    private static async IAsyncEnumerable<string> FromTextCore(
        Func<ReplyDraftRequest, Task<string>> write,
        ReplyDraftRequest request)
    {
        string text = await write(request).ConfigureAwait(false);
        await foreach (string chunk in Chunk(text, request.CancellationToken).ConfigureAwait(false))
        {
            yield return chunk;
        }
    }

    /// <summary>Streams <paramref name="text"/> in chunks of 3 to 8 words (with their spaces) every 34ms.</summary>
    public static async IAsyncEnumerable<string> Chunk(
        string? text,
        [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        bool first = true;
        foreach (string chunk in Split(text))
        {
            if (!first)
            {
                await Task.Delay(ChunkInterval, cancellationToken).ConfigureAwait(false);
            }
            first = false;
            cancellationToken.ThrowIfCancellationRequested();
            yield return chunk;
        }
    }

    /// <summary>Cuts a text into chunks of 3 to 8 words, each with the whitespace that follows it (deterministic).</summary>
    public static IReadOnlyList<string> Split(string? text)
    {
        var chunks = new List<string>();
        if (string.IsNullOrEmpty(text))
        {
            return chunks;
        }

        MatchCollection words = Words().Matches(text);
        if (words.Count == 0)
        {
            return chunks;
        }

        var random = new Random(text.Length);
        int index = 0;
        while (index < words.Count)
        {
            int take = Math.Min(random.Next(3, 9), words.Count - index);
            int start = index == 0 ? 0 : words[index].Index;
            Match last = words[index + take - 1];
            chunks.Add(text[start..(last.Index + last.Length)]);
            index += take;
        }
        return chunks;
    }

    /// <summary>The first word of a name ("Maya" from "Maya Chen"), or the whole name.</summary>
    public static string FirstName(string? name)
    {
        string trimmed = name?.Trim() ?? string.Empty;
        int space = trimmed.IndexOf(' ', StringComparison.Ordinal);
        return space > 0 ? trimmed[..space] : trimmed;
    }

    /// <summary>The number of words in a text.</summary>
    public static int WordCount(string? text) =>
        string.IsNullOrWhiteSpace(text) ? 0 : Words().Matches(text).Count;

    [GeneratedRegex(@"\S+\s*")]
    private static partial Regex Words();
}
