using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Svg;

namespace AwA.Arc.Special.Ai;

/// <summary>The voice tone of a <see cref="ReplyDraft"/> reply.</summary>
public enum ReplyDraftTone
{
    /// <summary>Warm and personal (the default).</summary>
    Friendly,

    /// <summary>Straight to the point, no pleasantries.</summary>
    Concise,

    /// <summary>Polite and businesslike.</summary>
    Formal,
}

/// <summary>How long a <see cref="ReplyDraft"/> reply is.</summary>
public enum ReplyDraftLength
{
    /// <summary>One or two sentences.</summary>
    Short,

    /// <summary>A short paragraph (the default).</summary>
    Medium,

    /// <summary>A fuller reply with the details spelled out.</summary>
    Long,
}

/// <summary>
/// Where a <see cref="ReplyDraft"/> is in its lifecycle.
/// <see cref="Streaming"/> is an alias for <see cref="Drafting"/> for 100% backward compatibility.
/// </summary>
public enum ReplyDraftStatus
{
    /// <summary>No draft yet: waiting to start, or showing Draft reply.</summary>
    Idle = 0,

    /// <summary>A fresh draft is being written and streams into the draft box.</summary>
    Drafting = 1,

    /// <summary>Legacy alias for <see cref="Drafting"/>.</summary>
    Streaming = Drafting,

    /// <summary>A tone or length rewrite runs; the old draft is dimmed until the new one crossfades in.</summary>
    Rewriting = 2,

    /// <summary>The draft is finished and editable.</summary>
    Ready = 3,

    /// <summary>The insert handler runs; Insert shows a spinner.</summary>
    Inserting = 4,

    /// <summary>The draft was inserted (or, without a handler, the insert was simulated).</summary>
    Inserted = 5,

    /// <summary>The generator failed; the draft box offers Try again.</summary>
    Failed = 6,
}

/// <summary>What a <see cref="ReplyDraftRequest"/> asks the generator for.</summary>
public enum ReplyDraftMode
{
    /// <summary>A fresh draft, streamed into the draft box (the first draft, a quick reply, Regenerate).</summary>
    Draft,

    /// <summary>
    /// Restyle <see cref="ReplyDraftRequest.Previous"/> (the current text, with the reader's edits) for a new tone or length.
    /// The card collects the whole text and swaps it in with one crossfade.
    /// </summary>
    Rewrite,
}

/// <summary>
/// Incoming message that <see cref="ReplyDraft"/> composes a reply to: sender, subject, body (blank lines split paragraphs),
/// optional email address, recipient line, and arrival timestamp or label.
/// </summary>
public sealed record ReplyDraftMessage(
    string FromName,
    string Subject,
    string Body,
    string? FromEmail = null,
    string? ReceivedLabel = null)
{
    /// <summary>Who the message was sent to ("me", "Design team"); null shows <see cref="ReplyDraftLabels.ToMe"/>.</summary>
    public string? To { get; init; }

    /// <summary>When the message arrived; takes precedence when <see cref="ReceivedLabel"/> is null.</summary>
    public DateTimeOffset? ReceivedAt { get; init; }

    /// <summary>The body's paragraphs: split on blank lines, trimmed, empty ones dropped.</summary>
    public IReadOnlyList<string> Paragraphs
    {
        get
        {
            if (string.IsNullOrWhiteSpace(Body)) return [];
            string normalized = Body.Replace("\r\n", "\n", StringComparison.Ordinal);
            string[] raw = normalized.Split("\n\n", StringSplitOptions.None);
            var list = new List<string>(raw.Length);
            for (int i = 0; i < raw.Length; i++)
            {
                string trimmed = raw[i].Trim();
                if (trimmed.Length > 0) list.Add(trimmed);
            }
            return list;
        }
    }
}

/// <summary>Quick-reply intent chip for <see cref="ReplyDraft"/>.</summary>
public sealed record ReplyDraftSuggestion(string Id, string Label)
{
    /// <inheritdoc />
    public override string ToString() => Label;
}

/// <summary>Model credit shown in the <see cref="ReplyDraft"/> reply header.</summary>
public sealed record ReplyDraftModel(
    string Name,
    SvgDocument? Mark = null,
    Color? MarkColor = null);

/// <summary>What a <see cref="ReplyDraftGenerator"/> is asked to write.</summary>
public sealed class ReplyDraftRequest
{
    public ReplyDraftRequest(
        ReplyDraftMessage message,
        ReplyDraftTone tone,
        ReplyDraftLength length,
        ReplyDraftSuggestion? suggestion,
        ReplyDraftMode mode,
        string? previous,
        CancellationToken cancellationToken)
    {
        Message = message;
        Tone = tone;
        Length = length;
        Suggestion = suggestion;
        Mode = mode;
        Previous = previous;
        CancellationToken = cancellationToken;
    }

    /// <summary>The email being answered.</summary>
    public ReplyDraftMessage Message { get; }

    /// <summary>The tone to write in.</summary>
    public ReplyDraftTone Tone { get; }

    /// <summary>The length to aim for.</summary>
    public ReplyDraftLength Length { get; }

    /// <summary>The quick reply steering the draft, or null when there are none.</summary>
    public ReplyDraftSuggestion? Suggestion { get; }

    /// <summary>A fresh draft, or a rewrite of <see cref="Previous"/>.</summary>
    public ReplyDraftMode Mode { get; }

    /// <summary>The text on screen with the reader's edits (a rewrite restyles it); null when there is none.</summary>
    public string? Previous { get; }

    /// <summary>Cancelled when a newer action replaces this request or the card unmounts.</summary>
    public CancellationToken CancellationToken { get; }
}

/// <summary>
/// Writes a <see cref="ReplyDraft"/> reply as a stream of text deltas. Yield chunks from your model's stream,
/// or wrap a whole text with <see cref="ReplyDraftStreams.FromText"/> to have it streamed locally in chunks.
/// </summary>
public delegate IAsyncEnumerable<string> ReplyDraftGenerator(ReplyDraftRequest request);

/// <summary>
/// Puts a finished <see cref="ReplyDraft"/> reply into your composer. While the returned task runs, Insert shows a
/// spinner; a fault shows the error in the status line and keeps the draft.
/// </summary>
public delegate Task ReplyDraftInsertHandler(ReplyDraftEventArgs draft);

/// <summary>
/// Arguments of <see cref="ReplyDraft.OnDraftCompleted"/> and <see cref="ReplyDraft.OnInsertRequested"/>:
/// the text and how it was written.
/// </summary>
public sealed class ReplyDraftEventArgs
{
    public ReplyDraftEventArgs(
        string draft,
        ReplyDraftTone tone,
        ReplyDraftLength length,
        ReplyDraftSuggestion? suggestion,
        ReplyDraftMode mode)
    {
        Draft = draft;
        Tone = tone;
        Length = length;
        Suggestion = suggestion;
        Mode = mode;
    }

    /// <summary>The reply text, including the reader's edits.</summary>
    public string Draft { get; }

    /// <summary>The tone it was written in.</summary>
    public ReplyDraftTone Tone { get; }

    /// <summary>The length it was written for.</summary>
    public ReplyDraftLength Length { get; }

    /// <summary>The quick reply that steered it, or null.</summary>
    public ReplyDraftSuggestion? Suggestion { get; }

    /// <summary>Whether the text came from a fresh draft or a rewrite.</summary>
    public ReplyDraftMode Mode { get; }

    /// <summary>Mark handled inside <see cref="ReplyDraft.OnInsertRequested"/> so the card does not announce it as simulated.</summary>
    public bool Handled { get; set; }
}
