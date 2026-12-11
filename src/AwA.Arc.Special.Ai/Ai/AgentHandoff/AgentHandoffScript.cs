namespace AwA.Arc.Special.Ai;

/// <summary>
/// The words of the support chat an <see cref="AgentHandoffSimulation"/> plays, in the order they come:
/// the customer opens, the assistant answers, the customer asks for a person, the assistant hands off
/// with a <see cref="Summary"/>, the customer adds a note, the person (<see cref="Agent"/>) joins,
/// greets, resolves and closes. A line left null is skipped. Share one script between simulations; it is only read.
/// (1:1 port of official <c>TKCode.Arc.AgentHandoffScript</c>.)
/// </summary>
public sealed class AgentHandoffScript
{
    /// <summary>The customer's first message.</summary>
    public string? CustomerOpening { get; set; }

    /// <summary>The assistant's answer, streamed in chunks.</summary>
    public string? AssistantAnswer { get; set; }

    /// <summary>The customer asking for a person.</summary>
    public string? CustomerRequest { get; set; }

    /// <summary>The assistant's message as it hands off, streamed in chunks.</summary>
    public string? AssistantHandoff { get; set; }

    /// <summary>What the assistant passes to the person, shown in the handoff card.</summary>
    public AgentHandoffSummary? Summary { get; set; }

    /// <summary>A note the customer adds while the transfer waits.</summary>
    public string? CustomerNote { get; set; }

    /// <summary>The person who joins.</summary>
    public AgentHandoffAgent? Agent { get; set; }

    /// <summary>The person's first message.</summary>
    public string? AgentGreeting { get; set; }

    /// <summary>The person's message that resolves the issue.</summary>
    public string? AgentResolution { get; set; }

    /// <summary>Said to screen readers with the resolution, such as "Refund issued.".</summary>
    public string? ResolutionNotice { get; set; }

    /// <summary>The customer's thanks.</summary>
    public string? CustomerThanks { get; set; }

    /// <summary>The person's closing message, before the chat is resolved.</summary>
    public string? AgentClosing { get; set; }

    /// <summary>The assistant's reply when the customer cancels the transfer.</summary>
    public string? AssistantCancelled { get; set; }

    /// <summary>The assistant's reply to a message the customer types.</summary>
    public string? AssistantReply { get; set; }

    /// <summary>The person's reply to a message the customer types.</summary>
    public string? AgentReply { get; set; }

    /// <summary>Creates the built-in billing escalation script for demos and live playgrounds.</summary>
    public static AgentHandoffScript CreateDefault() => new()
    {
        CustomerOpening = "We were double-charged on invoice #INV-4821 after upgrading seats this morning.",
        AssistantAnswer = "I checked invoice #INV-4821 and confirmed two $240 charges within four minutes. I can attach the billing ledger and flag the duplicate entry, or pass you straight to a billing specialist who can approve refunds over $200.",
        CustomerRequest = "Please connect me with a billing specialist so we can get the duplicate charge refunded.",
        AssistantHandoff = "Of course—I'm passing your invoice details and seat-upgrade verification to our billing team so you won't have to repeat anything.",
        Summary = new AgentHandoffSummary(
            "Duplicate $240 charge on invoice #INV-4821 after a seat upgrade; refund over $200 needs specialist approval.",
            new AgentHandoffSummaryField("Workspace", "Northwind Labs (Pro)"),
            new AgentHandoffSummaryField("Invoice", "#INV-4821 · $240 duplicate"),
            new AgentHandoffSummaryField("Verification", "Billing admin confirmed"),
            new AgentHandoffSummaryField("Priority", "High · Refund approval")),
        CustomerNote = "Card ending in 4242 if you need to match the authorization.",
        Agent = new AgentHandoffAgent("Elena Park", "Billing Specialist", "10:16"),
        AgentGreeting = "Hi! I'm Elena. I've read the summary from Arc AI and pulled up both authorizations for #INV-4821.",
        AgentResolution = "I've issued a full $240 refund back to your card ending in 4242—you'll see it post within 2–3 business days.",
        ResolutionNotice = "Refund of $240 issued.",
        CustomerThanks = "That was fast, thank you!",
        AgentClosing = "Happy to help! Your updated receipt is attached to the ticket—I'll mark this conversation resolved.",
        AssistantCancelled = "No problem—I've cancelled the transfer. Let me know if you'd like me to look into anything else or reconnect you later.",
        AssistantReply = "Got it—I've noted that on invoice #INV-4821. Tap Talk to a person whenever you'd like me to bring in a specialist.",
        AgentReply = "Thanks—I've added that note to your billing ticket and updated the receipt.",
    };
}
