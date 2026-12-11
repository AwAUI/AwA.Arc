using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace AwA.Arc.Special.Ai;

/// <summary>
/// Streams for a <see cref="TldrToggle"/>: the stand-in summarizer behind an article with no custom
/// <see cref="TldrToggle.Summarizer"/>, and pacing for a provider that returns whole results.
/// Both send chunks of 3 to 8 words every 30 to 40 ms and honor <see cref="TldrRequest.CancellationToken"/>.
/// 1:1 port of official <c>TKCode.Arc.TldrStreams</c>.
/// </summary>
public static class TldrStreams
{
    /// <summary>The fewest words in one chunk.</summary>
    internal const int MinChunkWords = TldrToggleToken.MinChunkWords;

    /// <summary>The most words in one chunk.</summary>
    internal const int MaxChunkWords = TldrToggleToken.MaxChunkWords;

    /// <summary>The shortest wait between chunks.</summary>
    internal static readonly TimeSpan MinPace = TimeSpan.FromMilliseconds(30);

    /// <summary>The longest wait between chunks.</summary>
    internal static readonly TimeSpan MaxPace = TimeSpan.FromMilliseconds(40);

    /// <summary>The default thinking pause before the first chunk (0.7s).</summary>
    public static readonly TimeSpan DefaultThinkTime = TimeSpan.FromMilliseconds(700);

    /// <summary>
    /// A stand-in summarizer for demos and tests, not a model: it waits <paramref name="thinkTime"/> (0.7s by default),
    /// then streams the article's lead sentences as a summary (one per paragraph in turn, up to the length's word target)
    /// or each paragraph's lead sentence as a key point.
    /// </summary>
    public static IAsyncEnumerable<TldrStreamEvent> Simulate(
        TldrRequest request,
        bool fail = false,
        TimeSpan? thinkTime = null)
    {
        ArgumentNullException.ThrowIfNull(request);
        return SimulateCore(request, fail, thinkTime ?? DefaultThinkTime, paced: true);
    }

    /// <summary>
    /// Turns a finished summary into paced text events, honoring <paramref name="cancellationToken"/>.
    /// </summary>
    public static IAsyncEnumerable<TldrStreamEvent> FromResult(string text, CancellationToken cancellationToken) =>
        Paced(BuildEvents(text, null), TimeSpan.Zero, paced: true, cancellationToken);

    /// <summary>
    /// Turns finished key points into paced events (a point event, then its text in chunks),
    /// honoring <paramref name="cancellationToken"/>.
    /// </summary>
    public static IAsyncEnumerable<TldrStreamEvent> FromResult(
        IReadOnlyList<TldrKeyPoint> points,
        CancellationToken cancellationToken) =>
        Paced(BuildEvents(null, points), TimeSpan.Zero, paced: true, cancellationToken);

    internal static IAsyncEnumerable<TldrStreamEvent> SimulateCore(
        TldrRequest request,
        bool fail,
        TimeSpan thinkTime,
        bool paced) =>
        request.Mode == TldrMode.KeyPoints
            ? Stream(null, SimulatedPoints(request), thinkTime, paced, request.CancellationToken, fail)
            : Stream(SimulatedSummary(request), null, thinkTime, paced, request.CancellationToken, fail);

    internal static IAsyncEnumerable<TldrStreamEvent> Stream(
        string? text,
        IReadOnlyList<TldrKeyPoint>? points,
        TimeSpan thinkTime,
        bool paced,
        CancellationToken cancellationToken,
        bool fail) =>
        Paced(BuildEvents(text, points), thinkTime, paced, cancellationToken, fail);

    /// <summary>The stand-in summary: lead sentences, one per paragraph in turn, until the length's word target.</summary>
    internal static string SimulatedSummary(TldrRequest request)
    {
        if (request.Article.SummaryText is { Length: > 0 } given && request.Length == TldrToggleToken.DefaultLength)
        {
            return given;
        }

        int target = request.TargetWords;
        var builder = new StringBuilder();
        int words = 0;
        var paragraphs = request.Article.Paragraphs;
        var sentences = new List<List<string>>(paragraphs.Count);
        for (int i = 0; i < paragraphs.Count; i++)
        {
            sentences.Add(Sentences(paragraphs[i].Text));
        }

        for (int round = 0; words < target; round++)
        {
            bool any = false;
            for (int i = 0; i < sentences.Count; i++)
            {
                var paragraph = sentences[i];
                if (round >= paragraph.Count || words >= target)
                {
                    continue;
                }
                any = true;
                if (builder.Length > 0)
                {
                    builder.Append(' ');
                }
                builder.Append(paragraph[round]);
                words += WordCount(paragraph[round]);
            }
            if (!any) break;
        }

        if (builder.Length == 0 && !string.IsNullOrWhiteSpace(request.Article.SummaryText))
        {
            return request.Article.SummaryText;
        }

        return builder.ToString();
    }

    /// <summary>The stand-in key points: article's pre-authored key points or each paragraph's lead sentence.</summary>
    internal static IReadOnlyList<TldrKeyPoint> SimulatedPoints(TldrRequest request)
    {
        if (request.Article.KeyPoints is { Count: > 0 } preauthored)
        {
            int take = Math.Min(preauthored.Count, request.PointCount);
            var list = new TldrKeyPoint[take];
            for (int i = 0; i < take; i++) list[i] = preauthored[i];
            return list;
        }

        var paragraphs = request.Article.Paragraphs;
        var result = new List<TldrKeyPoint>(Math.Min(paragraphs.Count, request.PointCount));
        for (int i = 0; i < paragraphs.Count && result.Count < request.PointCount; i++)
        {
            var p = paragraphs[i];
            if (string.IsNullOrWhiteSpace(p.Text)) continue;
            var s = Sentences(p.Text);
            string lead = s.Count > 0 ? s[0] : p.Text.Trim();
            result.Add(new TldrKeyPoint(p.Id, lead));
        }
        return result;
    }

    /// <summary>Splits text into chunks of 3 to 8 words; the chunks joined give the text back exactly.</summary>
    internal static List<string> Chunk(string text, Random random)
    {
        var chunks = new List<string>();
        int start = 0;
        int i = 0;
        while (i < text.Length)
        {
            int want = random.Next(MinChunkWords, MaxChunkWords + 1);
            int words = 0;
            while (i < text.Length && words < want)
            {
                while (i < text.Length && char.IsWhiteSpace(text[i]))
                {
                    i++;
                }
                if (i >= text.Length) break;
                while (i < text.Length && !char.IsWhiteSpace(text[i]))
                {
                    i++;
                }
                words++;
            }
            if (i > start)
            {
                chunks.Add(text[start..i]);
            }
            start = i;
        }
        return chunks;
    }

    /// <summary>The words in <paramref name="text"/> (runs of non-space characters).</summary>
    internal static int WordCount(string? text)
    {
        if (string.IsNullOrEmpty(text)) return 0;
        int count = 0;
        bool inWord = false;
        for (int i = 0; i < text.Length; i++)
        {
            bool space = char.IsWhiteSpace(text[i]);
            if (!space && !inWord) count++;
            inWord = !space;
        }
        return count;
    }

    /// <summary>Counts total words across all paragraphs of an article.</summary>
    internal static int ArticleWordCount(TldrArticle article)
    {
        int total = 0;
        var paragraphs = article.Paragraphs;
        for (int i = 0; i < paragraphs.Count; i++)
        {
            total += WordCount(paragraphs[i].Text);
        }
        return total;
    }

    /// <summary>Splits a paragraph into sentences at ". ", "! " and "? ".</summary>
    internal static List<string> Sentences(string text)
    {
        var result = new List<string>();
        if (string.IsNullOrEmpty(text)) return result;

        int start = 0;
        for (int i = 0; i < text.Length; i++)
        {
            bool end = text[i] is '.' or '!' or '?'
                && (i + 1 == text.Length || char.IsWhiteSpace(text[i + 1]));
            if (end)
            {
                string sentence = text[start..(i + 1)].Trim();
                if (sentence.Length > 0) result.Add(sentence);
                start = i + 1;
            }
        }
        string rest = text[start..].Trim();
        if (rest.Length > 0) result.Add(rest);
        return result;
    }

    /// <summary>Builds the deterministic sequence of <see cref="TldrStreamEvent"/>s for a summary or key-point list.</summary>
    internal static List<TldrStreamEvent> BuildEvents(string? text, IReadOnlyList<TldrKeyPoint>? points)
    {
        var list = new List<TldrStreamEvent>();
        var random = new Random((text?.Length ?? 0) * 31 + (points?.Count ?? 0) * 17 + 7);
        if (text is not null)
        {
            var chunks = Chunk(text, random);
            for (int i = 0; i < chunks.Count; i++)
            {
                list.Add(TldrStreamEvent.OfText(chunks[i]));
            }
        }
        if (points is not null)
        {
            for (int p = 0; p < points.Count; p++)
            {
                var point = points[p];
                list.Add(TldrStreamEvent.OfPoint(point.SourceId));
                var chunks = Chunk(point.Text, random);
                for (int i = 0; i < chunks.Count; i++)
                {
                    list.Add(TldrStreamEvent.OfText(chunks[i]));
                }
            }
        }
        return list;
    }

    private static async IAsyncEnumerable<TldrStreamEvent> Paced(
        IReadOnlyList<TldrStreamEvent> events,
        TimeSpan thinkTime,
        bool paced,
        [EnumeratorCancellation] CancellationToken cancellationToken,
        bool fail = false)
    {
        if (thinkTime > TimeSpan.Zero)
        {
            await Task.Delay(thinkTime, cancellationToken).ConfigureAwait(false);
        }
        cancellationToken.ThrowIfCancellationRequested();
        if (fail)
        {
            throw new InvalidOperationException("The model did not answer in time.");
        }
        var random = new Random(11);
        bool first = true;
        for (int i = 0; i < events.Count; i++)
        {
            var item = events[i];
            cancellationToken.ThrowIfCancellationRequested();
            if (paced && !first && item.Kind == TldrStreamEventKind.Text)
            {
                int ms = random.Next((int)MinPace.TotalMilliseconds, (int)MaxPace.TotalMilliseconds + 1);
                await Task.Delay(TimeSpan.FromMilliseconds(ms), cancellationToken).ConfigureAwait(false);
            }
            first = false;
            yield return item;
        }
    }
}
