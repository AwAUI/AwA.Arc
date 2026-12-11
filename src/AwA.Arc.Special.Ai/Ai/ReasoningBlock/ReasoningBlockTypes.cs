using System;

namespace AwA.Arc.Special.Ai;

/// <summary>Lifecycle phase of <see cref="ReasoningBlock"/>.</summary>
public enum ReasoningStatus
{
    /// <summary>Idle / ready before thinking starts (backward-compatible state).</summary>
    Idle = 0,

    /// <summary>The model is thinking: the label shimmers, the seconds count, and the latest reasoning streams.</summary>
    Thinking = 1,

    /// <summary>The model has finished: "Thought for 7s", with the full reasoning behind the toggle.</summary>
    Done = 2,

    /// <summary>The thinking failed: "Thinking interrupted", with Retry and the reason at the end of the reasoning.</summary>
    Error = 3,

    /// <summary>The user stopped thinking: "Stopped after 4s", preserving what streamed so far.</summary>
    Stopped = 4,
}

/// <summary>Visual chrome density for <see cref="ReasoningBlock"/>.</summary>
public enum ReasoningBlockVariant
{
    /// <summary>A quiet bordered surface card (16 px radius, 1 px border).</summary>
    Card = 0,

    /// <summary>Quiet tinted inline panel styling (backward-compatible variant).</summary>
    Minimal = 1,

    /// <summary>No border and no side padding, sitting flush inside a message bubble (1:1 TKCode.Arc Plain).</summary>
    Plain = 2,
}

/// <summary>
/// One structured chain-of-thought step rendered inside <see cref="ReasoningBlock"/>:
/// an optional heading and the text under it.
/// </summary>
public sealed record ReasoningStep(string? Heading, string? Text)
{
    /// <summary>Creates an empty reasoning step.</summary>
    public ReasoningStep() : this(null, null)
    {
    }

    /// <summary>Whether the step has a non-empty heading.</summary>
    public bool HasHeading => !string.IsNullOrEmpty(Heading);
}
