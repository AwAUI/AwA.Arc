using System;
using System.Collections.Generic;
using System.Text;

namespace AwA.Arc.Special.Ai;

/// <summary>Lifecycle stage of an <see cref="AgentHandoff"/> conversation.</summary>
public enum AgentHandoffStage
{
    /// <summary>The AI assistant answers; Talk to a person can be offered under its last answer.</summary>
    Assistant = 0,

    /// <summary>The assistant has handed off: the handoff card shows the summary and the typical wait.</summary>
    Transferring = 1,

    /// <summary>A person has accepted the transfer and takes over (legacy alias for <see cref="Connected"/>).</summary>
    Human = 2,

    /// <summary>A person has accepted the transfer and takes over.</summary>
    Connected = Human,

    /// <summary>The person has resolved the conversation.</summary>
    Resolved = 3,

    /// <summary>Nobody picked the transfer up: the card says so and can offer Try again.</summary>
    Unavailable = 4,
}

/// <summary>Sender role for a message in <see cref="AgentHandoff"/>.</summary>
public enum AgentHandoffSender
{
    /// <summary>The customer: a bubble on the right (legacy alias for <see cref="Customer"/>).</summary>
    User = 0,

    /// <summary>The customer: a bubble on the right.</summary>
    Customer = User,

    /// <summary>The AI assistant: a bubble on the left.</summary>
    Assistant = 1,

    /// <summary>The human specialist who took over: a bubble on the left (legacy alias for <see cref="Agent"/>).</summary>
    Human = 2,

    /// <summary>The person who took over: a bubble on the left.</summary>
    Agent = Human,

    /// <summary>System-level informational note.</summary>
    System = 3,
}

/// <summary>Who is typing in an <see cref="AgentHandoff"/>.</summary>
public enum AgentHandoffTyping
{
    /// <summary>Nobody.</summary>
    None = 0,

    /// <summary>The assistant: a short shimmering Thinking line.</summary>
    Assistant = 1,

    /// <summary>The person: typing dots in a bubble.</summary>
    Agent = 2,
}

/// <summary>Which story an <see cref="AgentHandoffSimulation"/> plays.</summary>
public enum AgentHandoffScenario
{
    /// <summary>The assistant hands off, a person joins, resolves the issue and the chat.</summary>
    Handoff = 0,

    /// <summary>The assistant hands off but nobody picks the transfer up, so Try again shows.</summary>
    Unavailable = 1,
}

/// <summary>What a status label of <see cref="AgentHandoff"/> shows (its icon and semantic color).</summary>
internal enum AgentHandoffStatusKind
{
    Assistant = 0,
    Transferring = 1,
    Connected = 2,
    Resolved = 3,
    Unavailable = 4,
}

/// <summary>
/// A single chat message inside <see cref="AgentHandoff"/>. Preserves the original 5-argument positional
/// constructor while supporting official TKCode.Arc <see cref="From"/>, <see cref="Time"/>, and
/// <see cref="IsStreaming"/> chunk-fade semantics.
/// </summary>
public sealed record AgentHandoffMessage(
    string Id,
    AgentHandoffSender Sender,
    string Author,
    string Text,
    string Timestamp)
{
    /// <summary>Creates a message using official TKCode.Arc ordering (<paramref name="from"/>, <paramref name="text"/>, optional <paramref name="time"/>).</summary>
    public AgentHandoffMessage(
        AgentHandoffSender from,
        string? text,
        string? time = null,
        string? author = null,
        string? id = null,
        bool isStreaming = false)
        : this(
            id ?? ArcSpecialAiParts.NextId("ahm"),
            from,
            author ?? DefaultAuthor(from),
            text ?? string.Empty,
            time ?? string.Empty)
    {
        IsStreaming = isStreaming;
    }

    /// <summary>Alias for <see cref="Sender"/> matching official <c>TKCode.Arc.AgentHandoffMessage.From</c>.</summary>
    public AgentHandoffSender From => Sender;

    /// <summary>Optional time shown under the bubble (null when <see cref="Timestamp"/> is empty).</summary>
    public string? Time => string.IsNullOrEmpty(Timestamp) ? null : Timestamp;

    /// <summary>Whether the message text is actively streaming in; newly appended chunks fade in over 140 ms at Full motion.</summary>
    public bool IsStreaming { get; init; }

    private static string DefaultAuthor(AgentHandoffSender sender) => sender switch
    {
        AgentHandoffSender.Customer => "You",
        AgentHandoffSender.Assistant => "Assistant",
        AgentHandoffSender.Agent => "Support agent",
        _ => "System",
    };
}

/// <summary>Key-value metadata row inside the collapsible handoff summary.</summary>
public sealed record AgentHandoffSummaryField(
    string Label,
    string Value);

/// <summary>One fact of an <see cref="AgentHandoffSummary"/> (official <c>TKCode.Arc.AgentHandoffField</c> alias/record).</summary>
public sealed record AgentHandoffField(
    string Label,
    string Value)
{
    public AgentHandoffField()
        : this(string.Empty, string.Empty)
    {
    }

    public static implicit operator AgentHandoffSummaryField(AgentHandoffField field)
        => new(field.Label, field.Value);

    public static implicit operator AgentHandoffField(AgentHandoffSummaryField field)
        => new(field.Label, field.Value);
}

/// <summary>What the assistant passes to the person: the issue in a sentence or two and a few structured facts.</summary>
public sealed class AgentHandoffSummary
{
    /// <summary>Creates an empty summary.</summary>
    public AgentHandoffSummary()
    {
    }

    /// <summary>Creates a summary with an issue and <see cref="AgentHandoffSummaryField"/> items.</summary>
    public AgentHandoffSummary(string issue, params AgentHandoffSummaryField[] fields)
    {
        Issue = issue ?? string.Empty;
        if (fields is { Length: > 0 })
        {
            Fields.AddRange(fields);
        }
    }

    /// <summary>Creates a summary with an issue and <see cref="AgentHandoffField"/> items.</summary>
    public AgentHandoffSummary(string issue, params AgentHandoffField[] fields)
    {
        Issue = issue ?? string.Empty;
        if (fields is { Length: > 0 })
        {
            for (int i = 0; i < fields.Length; i++)
            {
                Fields.Add(new AgentHandoffSummaryField(fields[i].Label, fields[i].Value));
            }
        }
    }

    /// <summary>The issue in a sentence or two.</summary>
    public string Issue { get; set; } = string.Empty;

    /// <summary>Facts shown as label and value rows under the issue.</summary>
    public List<AgentHandoffSummaryField> Fields { get; } = [];
}

/// <summary>The person who takes over an <see cref="AgentHandoff"/> conversation.</summary>
public sealed class AgentHandoffAgent
{
    /// <summary>Creates an empty agent; set <see cref="Name"/> before showing it.</summary>
    public AgentHandoffAgent()
    {
    }

    /// <summary>Creates an agent.</summary>
    public AgentHandoffAgent(string name, string? role = null, string? joinedAt = null, string? avatarUrl = null)
    {
        Name = name ?? string.Empty;
        Role = role;
        JoinedAt = joinedAt;
        AvatarUrl = avatarUrl;
    }

    /// <summary>The person's name; the avatar shows its initials unless <see cref="AvatarUrl"/> is set.</summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>The person's role, such as "Support specialist".</summary>
    public string? Role { get; set; }

    /// <summary>Optional avatar URL; null renders deterministic OKLCH initials avatar.</summary>
    public string? AvatarUrl { get; set; }

    /// <summary>When the person joined, such as "14:05"; shown on the join step.</summary>
    public string? JoinedAt { get; set; }

    /// <summary>The first name, used in short labels such as "With Jordan".</summary>
    public string FirstName
    {
        get
        {
            string name = (Name ?? string.Empty).Trim();
            int space = name.IndexOf(' ');
            return space > 0 ? name[..space] : name;
        }
    }

    /// <summary>One- or two-letter uppercase initials derived from <see cref="Name"/>.</summary>
    public string Initials => ComputeInitials(Name);

    internal static string ComputeInitials(string? name)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            return "?";
        }
        ReadOnlySpan<char> span = name.AsSpan().Trim();
        char first = char.ToUpperInvariant(span[0]);
        int lastSpace = span.LastIndexOf(' ');
        if (lastSpace > 0 && lastSpace + 1 < span.Length)
        {
            char second = char.ToUpperInvariant(span[lastSpace + 1]);
            return string.Create(2, (first, second), static (dst, pair) =>
            {
                dst[0] = pair.first;
                dst[1] = pair.second;
            });
        }
        return first.ToString();
    }
}

/// <summary>Row kinds in the ordered <see cref="AgentHandoff"/> thread timeline.</summary>
internal enum AgentHandoffRowKind
{
    AssistantStep = 0,
    Message = 1,
    AssistantTyping = 2,
    Suggestion = 3,
    Card = 4,
    JoinStep = 5,
    AgentTyping = 6,
    LateAssistantTyping = 7,
    ResolvedStep = 8,
}

/// <summary>Immutable descriptor for one planned row in the <see cref="AgentHandoff"/> timeline.</summary>
internal readonly record struct AgentHandoffPlannedRow(
    string Key,
    AgentHandoffRowKind Kind,
    AgentHandoffMessage? Message,
    bool IsMarker,
    bool LineAbove,
    bool LineBelow,
    bool IsPending,
    bool IsTravelling);

/// <summary>
/// Pure thread timeline planner (1:1 port of official <c>TKCode.Arc.AgentHandoff.Plan</c> and timeline rail line rules).
/// </summary>
internal static class AgentHandoffPlanner
{
    public const string AssistantStepKey = "__step_assistant";
    public const string AssistantTypingKey = "__typing_assistant";
    public const string SuggestionKey = "__suggestion";
    public const string CardKey = "__handoff_card";
    public const string JoinStepKey = "__step_join";
    public const string AgentTypingKey = "__typing_agent";
    public const string LateAssistantTypingKey = "__typing_late_assistant";
    public const string ResolvedStepKey = "__step_resolved";

    public static bool IsMarkerKind(AgentHandoffRowKind kind)
        => kind is AgentHandoffRowKind.AssistantStep
            or AgentHandoffRowKind.Card
            or AgentHandoffRowKind.JoinStep
            or AgentHandoffRowKind.ResolvedStep;

    /// <summary>
    /// Plans the thread top to bottom: assistant step, assistant conversation (with Thinking or Talk to a person
    /// under the last finished assistant answer), then from Transferring on: handoff card, customer notes &amp;
    /// human messages (join step right before the person's first message), typing indicator, and resolved step.
    /// </summary>
    public static void Plan(
        List<AgentHandoffPlannedRow> output,
        AgentHandoffStage stage,
        IReadOnlyList<AgentHandoffMessage> messages,
        IReadOnlyList<AgentHandoffMessage> agentMessages,
        AgentHandoffTyping typing,
        bool offersHuman)
    {
        output.Clear();
        output.Add(Entry(AssistantStepKey, AgentHandoffRowKind.AssistantStep, null));

        for (int i = 0; i < messages.Count; i++)
        {
            var msg = messages[i];
            output.Add(Entry("msg:" + msg.Id, AgentHandoffRowKind.Message, msg));
        }

        if (stage == AgentHandoffStage.Assistant)
        {
            if (typing == AgentHandoffTyping.Assistant)
            {
                output.Add(Entry(AssistantTypingKey, AgentHandoffRowKind.AssistantTyping, null));
            }
            else if (offersHuman
                && messages.Count > 0
                && messages[^1] is { From: AgentHandoffSender.Assistant, IsStreaming: false })
            {
                output.Add(Entry(SuggestionKey, AgentHandoffRowKind.Suggestion, null));
            }
        }
        else
        {
            output.Add(Entry(CardKey, AgentHandoffRowKind.Card, null));

            bool personPresent = stage is AgentHandoffStage.Connected or AgentHandoffStage.Resolved;
            bool joined = false;
            for (int i = 0; i < agentMessages.Count; i++)
            {
                var msg = agentMessages[i];
                if (!joined && personPresent && msg.From == AgentHandoffSender.Agent)
                {
                    output.Add(Entry(JoinStepKey, AgentHandoffRowKind.JoinStep, null));
                    joined = true;
                }
                output.Add(Entry("amsg:" + msg.Id, AgentHandoffRowKind.Message, msg));
            }

            if (personPresent && !joined)
            {
                output.Add(Entry(JoinStepKey, AgentHandoffRowKind.JoinStep, null));
            }

            if (typing == AgentHandoffTyping.Agent)
            {
                output.Add(Entry(AgentTypingKey, AgentHandoffRowKind.AgentTyping, null));
            }
            else if (typing == AgentHandoffTyping.Assistant)
            {
                output.Add(Entry(LateAssistantTypingKey, AgentHandoffRowKind.LateAssistantTyping, null));
            }

            if (stage == AgentHandoffStage.Resolved)
            {
                output.Add(Entry(ResolvedStepKey, AgentHandoffRowKind.ResolvedStep, null));
            }
        }

        // Compute timeline gutter line connectivity (exact TKCode.Arc SyncRows rules)
        int firstMarker = -1;
        int lastMarker = -1;
        for (int i = 0; i < output.Count; i++)
        {
            if (output[i].IsMarker)
            {
                if (firstMarker < 0) firstMarker = i;
                lastMarker = i;
            }
        }

        for (int i = 0; i < output.Count; i++)
        {
            var row = output[i];
            bool pending = row.Kind == AgentHandoffRowKind.Card
                && i == lastMarker
                && stage == AgentHandoffStage.Transferring;
            if (row.IsMarker)
            {
                output[i] = row with
                {
                    LineAbove = i > firstMarker,
                    LineBelow = i < lastMarker,
                    IsPending = pending,
                    IsTravelling = pending,
                };
            }
            else
            {
                bool through = firstMarker >= 0 && i > firstMarker && i < lastMarker;
                output[i] = row with
                {
                    LineAbove = through,
                    LineBelow = through,
                    IsPending = false,
                    IsTravelling = false,
                };
            }
        }
    }

    /// <summary>Compact human-readable plan signature for verification tests (matching TKCode.Arc's <c>Kinds(plan)</c>).</summary>
    public static string FormatKinds(IReadOnlyList<AgentHandoffPlannedRow> plan)
    {
        var sb = new StringBuilder(plan.Count * 8);
        for (int i = 0; i < plan.Count; i++)
        {
            if (i > 0) sb.Append(',');
            var r = plan[i];
            sb.Append(r.Kind switch
            {
                AgentHandoffRowKind.AssistantStep => "Step",
                AgentHandoffRowKind.Message => r.Message?.From switch
                {
                    AgentHandoffSender.Customer => "Customer",
                    AgentHandoffSender.Assistant => "Assistant",
                    AgentHandoffSender.Agent => "Agent",
                    _ => "System",
                },
                AgentHandoffRowKind.AssistantTyping => "Thinking",
                AgentHandoffRowKind.Suggestion => "Talk",
                AgentHandoffRowKind.Card => "Card",
                AgentHandoffRowKind.JoinStep => "Join",
                AgentHandoffRowKind.AgentTyping => "Dots",
                AgentHandoffRowKind.LateAssistantTyping => "Thinking",
                AgentHandoffRowKind.ResolvedStep => "Resolved",
                _ => "?",
            });
        }
        return sb.ToString();
    }

    private static AgentHandoffPlannedRow Entry(string key, AgentHandoffRowKind kind, AgentHandoffMessage? msg)
        => new(key, kind, msg, IsMarkerKind(kind), false, false, false, false);
}
