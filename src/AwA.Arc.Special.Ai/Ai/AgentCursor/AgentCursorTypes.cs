using System;
using System.Collections.Generic;
using AwAUI;
using AwAUI.Svg;

namespace AwA.Arc.Special.Ai;

/// <summary>Lifecycle phase of an <see cref="AgentCursor"/> editing session (1:1 TKCode.Arc parity + legacy aliases).</summary>
public enum AgentCursorPhase
{
    /// <summary>Nothing has run yet; with <see cref="AgentCursor.AutoPlay"/> off the header offers Ask.</summary>
    Idle,

    /// <summary>The agent's cursor has left its avatar and reads the document (and fetches the edits).</summary>
    Thinking,

    /// <summary>The agent is making its edits one by one.</summary>
    Editing,

    /// <summary>The edits are done and stay tinted until someone accepts or undoes them from the review bar.</summary>
    Review,

    /// <summary>Someone accepted the changes.</summary>
    Accepted,

    /// <summary>Someone undid the changes; the document is back to where it was.</summary>
    Undone,

    /// <summary>Someone pressed Stop; finished edits stay for review.</summary>
    Stopped,

    /// <summary>The agent had no edits to make.</summary>
    Empty,

    /// <summary>Fetching the edits failed; the header offers Retry.</summary>
    Error,

    /// <summary>Alias for <see cref="Undone"/> matching official <c>TKCode.Arc.AgentCursorPhase.Reverted</c>.</summary>
    Reverted = Undone,
}

/// <summary>Structural role of a document block in <see cref="AgentCursor"/>.</summary>
public enum AgentCursorBlockKind
{
    /// <summary>The document's title.</summary>
    Title,

    /// <summary>A section heading.</summary>
    Heading,

    /// <summary>A paragraph of body text.</summary>
    Paragraph,
}

/// <summary>Kind of edit applied by the agent in <see cref="AgentCursor"/>.</summary>
public enum AgentCursorEditKind
{
    /// <summary>Selects a block and streams in new text for it.</summary>
    Rewrite,

    /// <summary>Adds a new block after another one.</summary>
    Insert,

    /// <summary>Replaces one word inside a block, flagged with a wavy underline first.</summary>
    Fix,
}

/// <summary>One block of text inside an <see cref="AgentCursor"/> document.</summary>
public sealed record AgentCursorBlock(
    string Id,
    AgentCursorBlockKind Kind,
    string Text)
{
    /// <inheritdoc />
    public override string ToString() => Text;
}

/// <summary>
/// One edit the agent makes in an <see cref="AgentCursor"/> document. Preserves 100% positional backward compatibility
/// with <c>new AgentCursorEdit(blockId, kind, newText, note)</c> while supporting full <c>TKCode.Arc.AgentCursorEdit</c>
/// features (<see cref="Rewrite"/>, <see cref="Insert"/>, <see cref="Fix"/>, <see cref="InsertKind"/>, <see cref="NewBlockId"/>,
/// <see cref="Word"/>, <see cref="Replacement"/>, <see cref="Description"/>).
/// </summary>
public sealed record AgentCursorEdit(
    string BlockId,
    AgentCursorEditKind Kind,
    string NewText,
    string? Note = null)
{
    /// <summary>What an inserted block is (a paragraph by default).</summary>
    public AgentCursorBlockKind InsertKind { get; init; } = AgentCursorBlockKind.Paragraph;

    /// <summary>The id of an inserted block; one is made up when empty.</summary>
    public string? NewBlockId { get; init; }

    /// <summary>The exact word a fix replaces (the first whole-word match in the block).</summary>
    public string? Word { get; init; }

    /// <summary>The word a fix puts in its place.</summary>
    public string? Replacement { get; init; }

    /// <summary>Alias for <see cref="NewText"/> matching official <c>TKCode.Arc.AgentCursorEdit.Text</c>.</summary>
    public string Text => NewText;

    /// <summary>Alias for <see cref="Note"/> matching official <c>TKCode.Arc.AgentCursorEdit.Description</c>.</summary>
    public string? Description => Note;

    /// <summary>A rewrite: selects block <paramref name="blockId"/> and streams in <paramref name="text"/>.</summary>
    public static AgentCursorEdit Rewrite(string blockId, string text, string? description = null) =>
        new(blockId, AgentCursorEditKind.Rewrite, text, description);

    /// <summary>An insert: adds a <paramref name="kind"/> block with <paramref name="text"/> after block <paramref name="afterBlockId"/>.</summary>
    public static AgentCursorEdit Insert(
        string afterBlockId,
        AgentCursorBlockKind kind,
        string text,
        string? newBlockId = null,
        string? description = null) =>
        new(afterBlockId, AgentCursorEditKind.Insert, text, description)
        {
            InsertKind = kind,
            NewBlockId = newBlockId,
        };

    /// <summary>A fix: replaces <paramref name="word"/> in block <paramref name="blockId"/> with <paramref name="replacement"/>.</summary>
    public static AgentCursorEdit Fix(string blockId, string word, string replacement, string? description = null) =>
        new(blockId, AgentCursorEditKind.Fix, replacement, description)
        {
            Word = word,
            Replacement = replacement,
        };
}

/// <summary>
/// Agent identity behind an <see cref="AgentCursor"/>: its display name on the cursor badge, its 24×24 SVG mark
/// in the header avatar, and an optional cursor/selection/tint color (theme accent when null).
/// </summary>
public sealed record AgentCursorAgent(
    string Name,
    SvgDocument? Mark = null,
    Color? MarkColor = null)
{
    /// <inheritdoc />
    public override string ToString() => Name;
}

/// <summary>A person in an <see cref="AgentCursor"/> document, drawn as a second cursor with their initials and first name.</summary>
public sealed record AgentCursorCollaborator(
    string Name,
    Color? Color = null)
{
    /// <inheritdoc />
    public override string ToString() => Name;
}

/// <summary>Arguments describing a phase transition of <see cref="AgentCursor"/>.</summary>
public sealed record AgentCursorPhaseChange(
    AgentCursorPhase OldPhase,
    AgentCursorPhase Phase);
