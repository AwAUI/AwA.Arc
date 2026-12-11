using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Svg;

namespace AwA.Arc.Special.Ai;

/// <summary>Completion status of <see cref="GhostText"/>.</summary>
public enum GhostTextStatus
{
    /// <summary>No suggestion and no request: the chip shows the model's name.</summary>
    Idle = 0,

    /// <summary>A request is waiting for its first words: the chip shows a shimmering "Thinking".</summary>
    Thinking = 1,

    /// <summary>1:1 alias for <see cref="Thinking"/> matching official <c>TKCode.Arc.GhostTextStatus.Loading</c>.</summary>
    Loading = Thinking,

    /// <summary>A suggestion sits at the caret (it may still be streaming): Tab accepts it.</summary>
    Ready = 2,

    /// <summary>The suggest function threw or faulted: the chip shows "No suggestion" with Retry.</summary>
    Error = 3,
}

/// <summary>Visual chrome / density variant of <see cref="GhostText"/>.</summary>
public enum GhostTextVariant
{
    /// <summary>A bordered field with its own background, hover border and keyboard focus ring (default).</summary>
    Default = 0,

    /// <summary>1:1 alias for <see cref="Default"/> matching official <c>TKCode.Arc.GhostTextVariant.Field</c>.</summary>
    Field = Default,

    /// <summary>Compact bordered field without the starter prompt row.</summary>
    Compact = 1,

    /// <summary>No border, background or ring: the text sits flush inside a card you already have.</summary>
    Plain = 2,
}

/// <summary>How much of a suggestion was accepted.</summary>
public enum GhostTextAcceptMode
{
    /// <summary>The whole suggestion (Tab, a tap on the chip, or <see cref="GhostText.AcceptAll"/>).</summary>
    All = 0,

    /// <summary>The next word (Cmd, Ctrl, Option or Alt + Right, or <see cref="GhostText.AcceptWord"/>).</summary>
    Word = 1,
}

/// <summary>Model metadata shown in the <see cref="GhostText"/> chip (name and 12 px mark).</summary>
public sealed record GhostTextModel(
    string Name,
    SvgDocument? Mark = null,
    Color? MarkColor = null);

/// <summary>
/// Asks for a continuation of <paramref name="text"/> (the text before the caret, which is always the end of the field).
/// Return a <see cref="GhostTextResponse"/> (a string, a task of one, a stream of chunks, or candidate list), or null
/// to skip this text without showing Thinking. Cancel work when <paramref name="cancellationToken"/> fires.
/// </summary>
public delegate GhostTextResponse? GhostTextSuggest(string text, CancellationToken cancellationToken);

/// <summary>
/// The answer of a <see cref="GhostTextSuggest"/> function: a whole suggestion now, a task that completes with one,
/// a stream of chunks that appear one after another (each fades in on its own over 140 ms), or multiple candidates
/// that can be cycled with <c>Alt+]</c>.
/// </summary>
public sealed class GhostTextResponse
{
    private GhostTextResponse(
        string? text,
        Task<string?>? task,
        IAsyncEnumerable<string>? stream,
        IReadOnlyList<string>? candidates)
    {
        Text = text;
        Task = task;
        Stream = stream;
        Candidates = candidates;
    }

    internal string? Text { get; }
    internal Task<string?>? Task { get; }
    internal IAsyncEnumerable<string>? Stream { get; }
    internal IReadOnlyList<string>? Candidates { get; }

    /// <summary>A whole suggestion, shown at once.</summary>
    public static GhostTextResponse FromText(string text) => new(text, null, null, null);

    /// <summary>A whole suggestion that arrives later; Thinking shows until the task completes.</summary>
    public static GhostTextResponse FromTask(Task<string?> task)
        => new(null, task ?? throw new ArgumentNullException(nameof(task)), null, null);

    /// <summary>A suggestion streamed chunk by chunk (an async iterator over your model's stream).</summary>
    public static GhostTextResponse FromStream(IAsyncEnumerable<string> chunks)
        => new(null, null, chunks ?? throw new ArgumentNullException(nameof(chunks)), null);

    /// <summary>Multiple alternative completions that the user can cycle through with <c>Alt+]</c>.</summary>
    public static GhostTextResponse FromCandidates(IReadOnlyList<string> candidates)
        => new(null, null, null, candidates ?? throw new ArgumentNullException(nameof(candidates)));

    /// <summary>A whole suggestion; null stays null (no suggestion, no Thinking).</summary>
    public static implicit operator GhostTextResponse?(string? text) => text is null ? null : FromText(text);

    /// <summary>A suggestion that arrives later; null stays null.</summary>
    public static implicit operator GhostTextResponse?(Task<string?>? task) => task is null ? null : FromTask(task);
}

/// <summary>Arguments describing an accepted suggestion.</summary>
public sealed class GhostTextAcceptedEventArgs : EventArgs
{
    public GhostTextAcceptedEventArgs(string acceptedText, GhostTextAcceptMode mode)
    {
        AcceptedText = acceptedText;
        Mode = mode;
    }

    /// <summary>The text that was accepted: the whole suggestion or the next word.</summary>
    public string AcceptedText { get; }

    /// <summary>Whether the whole suggestion or one word was accepted.</summary>
    public GhostTextAcceptMode Mode { get; }
}

/// <summary>Arguments describing a dismissed suggestion.</summary>
public sealed class GhostTextDismissedEventArgs : EventArgs
{
    public GhostTextDismissedEventArgs(string suggestion)
    {
        Suggestion = suggestion;
    }

    /// <summary>The suggestion that was dismissed (what was still showing).</summary>
    public string Suggestion { get; }
}

/// <summary>Arguments describing a <see cref="GhostTextStatus"/> transition.</summary>
public sealed class GhostTextStatusChangedEventArgs : EventArgs
{
    public GhostTextStatusChangedEventArgs(GhostTextStatus oldStatus, GhostTextStatus newStatus)
    {
        OldStatus = oldStatus;
        NewStatus = newStatus;
    }

    public GhostTextStatus OldStatus { get; }
    public GhostTextStatus NewStatus { get; }
}

/// <summary>What the chip of a <see cref="GhostText"/> shows.</summary>
internal enum GhostTextChipState
{
    Idle = 0,
    Thinking = 1,
    Ready = 2,
    Accepted = 3,
    Error = 4,
}

/// <summary>Lifecycle state of a <see cref="GhostTextSimulation"/> attached to a <see cref="GhostText"/>.</summary>
internal enum GhostTextSampleState
{
    None = 0,
    Playing = 1,
    Finished = 2,
    TakenOver = 3,
    Declined = 4,
}
