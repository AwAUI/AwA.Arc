using System;
using System.Collections.Generic;
using System.Threading;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Svg;

namespace AwA.Arc.Special.Ai;

/// <summary>Display mode of <see cref="TldrToggle"/>.</summary>
public enum TldrMode
{
    /// <summary>The article itself, paragraph by paragraph.</summary>
    Full,

    /// <summary>A prose summary, streamed in place of the article.</summary>
    Summary,

    /// <summary>A checklist of key points, each linking back to the paragraph it came from.</summary>
    KeyPoints,
}

/// <summary>Lifecycle phase of <see cref="TldrToggle"/>.</summary>
public enum TldrTogglePhase
{
    /// <summary>No active summary run: the article (or empty state) shows.</summary>
    Idle,

    /// <summary>Waiting for the first stream event: the body's reading line shimmers.</summary>
    Thinking,

    /// <summary>Text is streaming in chunks: the footer's Writing label shimmers.</summary>
    Writing,

    /// <summary>The result is complete (and cached per mode and length).</summary>
    Done,

    /// <summary>Stopped by the reader; what arrived stays visible.</summary>
    Stopped,

    /// <summary>The summarizer failed: an alert with Try again is shown.</summary>
    Failed,
}

/// <summary>One paragraph of a <see cref="TldrArticle"/> addressable by <see cref="Id"/>.</summary>
public sealed record TldrParagraph(string Id, string Text);

/// <summary>Bullet takeaway linked back to a source paragraph in <see cref="TldrArticle"/>.</summary>
public sealed record TldrKeyPoint(string? SourceId, string Text)
{
    /// <summary>Alias for <see cref="SourceId"/> matching official <c>TKCode.Arc.TldrKeyPoint.Source</c>.</summary>
    public string? Source => SourceId;
}

/// <summary>
/// Article content displayed and summarized by <see cref="TldrToggle"/>: its title, paragraphs with stable ids,
/// and optional source, author, date, reading time, and pre-written summary/key-points metadata.
/// </summary>
public sealed record TldrArticle(
    string Title,
    IReadOnlyList<TldrParagraph> Paragraphs,
    string? SourceName = null,
    string? AuthorName = null,
    string? Date = null,
    string? ReadingTime = null,
    string? SummaryText = null,
    IReadOnlyList<TldrKeyPoint>? KeyPoints = null)
{
    /// <summary>Optional 14×14 stroked source mark; null shows the source's first letter in a tinted monogram square.</summary>
    public SvgDocument? SourceMark { get; init; }

    /// <summary>Optional author avatar URL; null shows the author's initials.</summary>
    public string? AuthorAvatarUrl { get; init; }
}

/// <summary>Model credit shown in the <see cref="TldrToggle"/> footer.</summary>
public sealed record TldrModel(
    string Name,
    SvgDocument? Mark = null,
    Color? MarkColor = null);

/// <summary>What a <see cref="TldrToggle"/> asks its summarizer for.</summary>
public sealed class TldrRequest
{
    /// <summary>Creates a summarization request.</summary>
    public TldrRequest(TldrMode mode, int length, TldrArticle article, CancellationToken cancellationToken)
    {
        Mode = mode;
        Length = Math.Clamp(length, TldrToggleToken.MinLength, TldrToggleToken.MaxLength);
        Article = article;
        CancellationToken = cancellationToken;
    }

    /// <summary><see cref="TldrMode.Summary"/> for prose or <see cref="TldrMode.KeyPoints"/> for a checklist.</summary>
    public TldrMode Mode { get; }

    /// <summary>The requested length from 1 (shortest) to 5 (longest).</summary>
    public int Length { get; }

    /// <summary>The words a summary aims for at this length: 35, 60, 85, 100 or 130.</summary>
    public int TargetWords => TldrToggleToken.TargetWordsFor(Length);

    /// <summary>The key points a list returns at this length: 3 to 7.</summary>
    public int PointCount => TldrToggleToken.PointCountFor(Length);

    /// <summary>The article to summarize.</summary>
    public TldrArticle Article { get; }

    /// <summary>Cancelled on Stop, Escape, a mode or length change, a new article, or unmount.</summary>
    public CancellationToken CancellationToken { get; }
}

/// <summary>The kind of a <see cref="TldrStreamEvent"/>.</summary>
public enum TldrStreamEventKind
{
    /// <summary>More text: prose for a summary, or the current point's text.</summary>
    Text,

    /// <summary>A new key point starts; its text follows as <see cref="Text"/> events.</summary>
    Point,
}

/// <summary>One event of a summary stream: a piece of text, or the start of a key point with its source paragraph.</summary>
public readonly record struct TldrStreamEvent
{
    private TldrStreamEvent(TldrStreamEventKind kind, string? text, string? source)
    {
        Kind = kind;
        Text = text;
        Source = source;
    }

    /// <summary>What the event carries.</summary>
    public TldrStreamEventKind Kind { get; }

    /// <summary>The text of a <see cref="TldrStreamEventKind.Text"/> event.</summary>
    public string? Text { get; }

    /// <summary>The source paragraph id of a <see cref="TldrStreamEventKind.Point"/> event.</summary>
    public string? Source { get; }

    /// <summary>More text (include the spaces between words).</summary>
    public static TldrStreamEvent OfText(string text) => new(TldrStreamEventKind.Text, text, null);

    /// <summary>A new key point that came from paragraph <paramref name="source"/>; send its text after it.</summary>
    public static TldrStreamEvent OfPoint(string? source) => new(TldrStreamEventKind.Point, null, source);
}

/// <summary>
/// Produces a summary or key points for a <see cref="TldrToggle"/> as a stream of events. Honor
/// <see cref="TldrRequest.CancellationToken"/>. A provider that returns whole results can use
/// <see cref="TldrStreams.FromResult(string, CancellationToken)"/> so the card still streams.
/// </summary>
public delegate IAsyncEnumerable<TldrStreamEvent> TldrSummarizer(TldrRequest request);

/// <summary>Payload emitted when a <see cref="TldrToggle"/> run completes and is cached.</summary>
public sealed record TldrCompletedEvent(
    TldrMode Mode,
    int Length,
    string Text,
    IReadOnlyList<TldrKeyPoint>? Points,
    int Words);

/// <summary>A finished result, cached per mode and length.</summary>
internal sealed record TldrToggleResult(
    string Text,
    IReadOnlyList<TldrKeyPoint>? Points,
    int Words);
