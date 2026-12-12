using System.Collections.Generic;

namespace AwA.Arc.Special.Ai;

/// <summary>Category of personal or sensitive data detected by <see cref="PiiRedactor"/>.</summary>
public enum PiiType
{
    /// <summary>A person's name, swapped for <c>[NAME_1]</c>.</summary>
    Name = 0,

    /// <summary>An email address, swapped for <c>[EMAIL_1]</c>.</summary>
    Email = 1,

    /// <summary>A phone number (7 to 15 digits), swapped for <c>[PHONE_1]</c>.</summary>
    Phone = 2,

    /// <summary>A payment card number (13 to 19 digits passing Luhn), swapped for <c>[CARD_1]</c>.</summary>
    Card = 3,

    /// <summary>A US Social Security Number (<c>NNN-NN-NNNN</c>), swapped for <c>[SSN_1]</c>.</summary>
    Ssn = 4,

    /// <summary>An API key or secret token (e.g. <c>sk-...</c>, <c>ghp_...</c>, <c>AKIA...</c>), swapped for <c>[APIKEY_1]</c>.</summary>
    ApiKey = 5,

    /// <summary>An IPv4 address, swapped for <c>[IP_1]</c>.</summary>
    IpAddress = 6,
}

/// <summary>Workflow stage of <see cref="PiiRedaction"/>.</summary>
public enum PiiRedactionPhase
{
    /// <summary>Nothing has run: the message can be edited and Scan starts.</summary>
    Ready = 0,

    /// <summary>Alias for <see cref="Ready"/> matching official <c>TKCode.Arc.PiiRedactionPhase.Idle</c>.</summary>
    Idle = 0,

    /// <summary>The detector runs and each entity is marked in turn.</summary>
    Scanning = 1,

    /// <summary>The message is redacted: the safe prompt shows and Send starts.</summary>
    Redacted = 2,

    /// <summary>The reply is restored for the person.</summary>
    Replied = 3,

    /// <summary>Alias for <see cref="Replied"/> matching official <c>TKCode.Arc.PiiRedactionPhase.Done</c>.</summary>
    Done = 3,

    /// <summary>The safe prompt travels from the person through the guard to the model.</summary>
    Sending = 4,

    /// <summary>The model is working on the reply.</summary>
    Thinking = 5,

    /// <summary>The reply streams in with its placeholders.</summary>
    Streaming = 6,

    /// <summary>The guard puts the original values back into the reply.</summary>
    Restoring = 7,

    /// <summary>The detector or the model failed; Retry runs the failed step again.</summary>
    Error = 8,
}

/// <summary>Visual masking style for redacted spans in <see cref="PiiRedaction"/>.</summary>
public enum PiiMaskStyle
{
    /// <summary>Colored numbered placeholder pills such as <c>[EMAIL_1]</c> (official TKCode.Arc default).</summary>
    Token = 0,

    /// <summary>Animated redaction black-bar / <c>[REDACTED]</c> wipe-over mask.</summary>
    BlackBar = 1,
}

/// <summary>Detected sensitive span in source text.</summary>
public readonly record struct PiiMatch(PiiType Type, int Start, int End)
{
    /// <summary>The number of characters in the span.</summary>
    public int Length => End - Start;
}

/// <summary>Redacted entity mapping an original sensitive value to its numbered placeholder token.</summary>
public sealed record PiiEntity(
    PiiType Type,
    int Start,
    int End,
    string Value,
    string Token,
    int PromptStart = 0)
{
    /// <summary>The placeholder written into the safe prompt, such as <c>[EMAIL_1]</c>.</summary>
    public string Placeholder => "[" + Token + "]";

    /// <summary>The exclusive end index of the placeholder in the safe prompt.</summary>
    public int PromptEnd => PromptStart + Placeholder.Length;
}

/// <summary>Result of redacting a prompt.</summary>
public sealed record PiiRedactionResult(string SafePrompt, IReadOnlyList<PiiEntity> Entities)
{
    /// <summary>Alias for <see cref="SafePrompt"/> matching official <c>TKCode.Arc.PiiRedactionResult.Prompt</c>.</summary>
    public string Prompt => SafePrompt;
}

/// <summary>Detailed payload when a model reply has been locally restored.</summary>
public readonly record struct PiiReplyRestoredInfo(string Raw, string Restored, bool IsSimulated);

/// <summary>A value <see cref="PiiRedactor.RestoreWithRanges"/> put back into a reply, and where it now sits.</summary>
internal readonly record struct PiiRestoredRange(PiiType Type, string Token, int Start, int Length);

/// <summary>What a type cell of <see cref="PiiRedaction"/> shows.</summary>
internal enum PiiRedactionCellKind
{
    NotChecked = 0,
    Checking = 1,
    Found = 2,
    None = 3,
    Disabled = 4,
}

/// <summary>A type cell's state: what it shows and, once found, the distinct tokens of its type in order.</summary>
internal readonly record struct PiiRedactionCellState(PiiRedactionCellKind Kind, IReadOnlyList<string> Tokens)
{
    public static readonly PiiRedactionCellState NotChecked = new(PiiRedactionCellKind.NotChecked, []);
    public static readonly PiiRedactionCellState Checking = new(PiiRedactionCellKind.Checking, []);
    public static readonly PiiRedactionCellState None = new(PiiRedactionCellKind.None, []);
    public static readonly PiiRedactionCellState Disabled = new(PiiRedactionCellKind.Disabled, []);
}

/// <summary>The step a failure happened in, which Retry runs again.</summary>
internal enum PiiRedactionStep
{
    None = 0,
    Scan = 1,
    Send = 2,
}
