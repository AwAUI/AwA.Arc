using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using AwAUI.Svg;

namespace AwA.Arc.Special.Ai;

/// <summary>Active mode of <see cref="AiCommandPalette"/>: searching pages/actions or asking the AI model.</summary>
public enum AiCommandPaletteMode
{
    /// <summary>The query filters the pages and actions.</summary>
    Search,

    /// <summary>The query is a question for the model; the answer streams in the palette.</summary>
    Ask,
}

/// <summary>Lifecycle state of a suggested <see cref="AiCommandPaletteAction"/>.</summary>
public enum AiCommandPaletteActionState
{
    /// <summary>Not run yet.</summary>
    Idle,

    /// <summary>Running: a spinner and the running label.</summary>
    Running,

    /// <summary>Finished: a stroke-drawn check and the done label.</summary>
    Done,

    /// <summary>Failed: an alert and the error label; Enter retries.</summary>
    Failed,
}

/// <summary>Lifecycle state of an AI answer session inside <see cref="AiCommandPalette"/>.</summary>
public enum AiCommandPaletteAnswerState
{
    /// <summary>The model is searching the workspace; no text yet.</summary>
    Thinking,

    /// <summary>Text is streaming in with paced word batches.</summary>
    Streaming,

    /// <summary>The answer is complete and its follow-up actions are listed.</summary>
    Done,

    /// <summary>The model failed; a retry row is listed.</summary>
    Failed,
}

/// <summary>
/// Searchable command or navigation entry inside <see cref="AiCommandPalette"/>.
/// Preserves full positional backward compatibility with existing callers while supporting
/// optional icon, suggested flag, and direct action execution.
/// </summary>
public sealed record AiCommandPaletteItem(
    string Id,
    string Label,
    string Group,
    string? Meta = null,
    string? Shortcut = null,
    string? Keywords = null)
{
    /// <summary>Optional 16px stroked icon glyph; null renders a subtle command or circle glyph.</summary>
    public SvgDocument? Icon { get; init; }

    /// <summary>When any item in the list sets <see cref="IsSuggested"/>, only suggested items show on an empty query.</summary>
    public bool IsSuggested { get; init; }

    /// <summary>Optional direct callback executed when the item is invoked.</summary>
    public Action? Execute { get; init; }
}

/// <summary>
/// Cited documentation or workspace source attached to an AI answer (cited as <c>[1]</c>, <c>[2]</c> in answer text).
/// Preserves positional backward compatibility <c>(Title, Section)</c>.
/// </summary>
public sealed record AiCommandPaletteSource(
    string Title,
    string Section)
{
    /// <summary>Optional stable source identifier.</summary>
    public string Id { get; init; } = string.Empty;

    /// <summary>Longer description for tooltips and accessibility; falls back to <see cref="Section"/> or <see cref="Title"/>.</summary>
    public string? Description { get; init; }

    /// <summary>Optional 13px stroked glyph for the source chip; null shows a document glyph.</summary>
    public SvgDocument? Mark { get; init; }

    /// <summary>Optional URI/href associated with the source.</summary>
    public string? Href { get; init; }
}

/// <summary>
/// Follow-up action suggested beneath an AI answer and run in place (Idle → Running → Done/Failed).
/// Preserves positional backward compatibility <c>(Id, Label, DoneLabel)</c>.
/// </summary>
public sealed record AiCommandPaletteAction(
    string Id,
    string Label,
    string DoneLabel)
{
    /// <summary>Quiet detail shown after the label (e.g. "ENG · Billing").</summary>
    public string? Meta { get; init; }

    /// <summary>Optional 16px stroked glyph; null shows an arrow glyph.</summary>
    public SvgDocument? Mark { get; init; }

    /// <summary>
    /// Optional async execution delegate. Resolve with a done label (or null to use <see cref="DoneLabel"/>);
    /// throw to enter <see cref="AiCommandPaletteActionState.Failed"/> (Enter retries).
    /// </summary>
    public Func<CancellationToken, Task<string?>>? Run { get; init; }

    /// <summary>Optional label shown while running; null uses <see cref="AiCommandPaletteLabels.Running"/>.</summary>
    public string? RunningLabel { get; init; }

    /// <summary>Optional label shown on failure; null uses <see cref="AiCommandPaletteLabels.ActionFailed"/>.</summary>
    public string? ErrorLabel { get; init; }

    /// <summary>Optional meta text once done (e.g. "Simulated, nothing was sent").</summary>
    public string? DoneMeta { get; init; }
}

/// <summary>
/// Final payload resolved by <see cref="AiCommandPalette.Responder"/>: full text (when not streamed via
/// <see cref="AiCommandPaletteAskContext.Append"/>), cited sources, and suggested follow-up actions.
/// </summary>
public sealed class AiCommandPaletteAnswer
{
    /// <summary>Plain text answer with <c>[n]</c> citations; used only when nothing was appended.</summary>
    public string? Text { get; init; }

    /// <summary>Cited sources; used only when none were set early via <see cref="AiCommandPaletteAskContext.SetSources"/>.</summary>
    public IReadOnlyList<AiCommandPaletteSource>? Sources { get; init; }

    /// <summary>Follow-up actions listed beneath the answer.</summary>
    public IReadOnlyList<AiCommandPaletteAction>? Actions { get; init; }
}

/// <summary>
/// Streaming context passed to <see cref="AiCommandPalette.Responder"/> for a single question.
/// </summary>
public sealed class AiCommandPaletteAskContext
{
    private readonly Action<string> _append;
    private readonly Action<IReadOnlyList<AiCommandPaletteSource>> _setSources;

    public AiCommandPaletteAskContext(
        string question,
        CancellationToken cancellationToken,
        Action<string> append,
        Action<IReadOnlyList<AiCommandPaletteSource>> setSources)
    {
        Question = question;
        CancellationToken = cancellationToken;
        _append = append;
        _setSources = setSources;
    }

    /// <summary>The trimmed question.</summary>
    public string Question { get; }

    /// <summary>Cancelled when the user asks again, switches back to Search, or unmounts the palette.</summary>
    public CancellationToken CancellationToken { get; }

    /// <summary>Streams more of the answer (a token, a word, or a sentence).</summary>
    public void Append(string text) => _append(text);

    /// <summary>Sets the source chips, ideally before the text that cites them.</summary>
    public void SetSources(IReadOnlyList<AiCommandPaletteSource> sources) => _setSources(sources);
}
