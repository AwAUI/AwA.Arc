using System;
using System.Collections.Generic;
using System.Globalization;
using AwAUI.UI;
using ArcButton = AwA.Arc.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Blocks;

/// <summary>Message entry in a <see cref="SupportConversation"/> thread.</summary>
public sealed record SupportThreadEntry(
    string Id,
    string Author,
    string Role,
    string Timestamp,
    string Body,
    bool IsCustomer,
    bool IsInternalNote = false);

/// <summary>
/// Support agent workspace screen with a conversation thread, Reply vs Internal Note composer mode,
/// clickable Saved Replies templates, ticket status selector (Open/Pending/Solved),
/// and a right customer context sidebar with profile details and editable team notes.
/// </summary>
public sealed partial class SupportConversation : Component
{
    private static readonly SelectOption[] StatusOptions =
    [
        new("Open", "Open"),
        new("Pending", "Pending"),
        new("Solved", "Solved"),
    ];

    private static readonly SegmentedOption[] ComposerModeOptions =
    [
        new("reply", "Reply to customer"),
        new("note", "Internal note"),
    ];

    private static readonly (string Name, string Body)[] SavedReplies =
    [
        ("Billing receipt", "I have regenerated the receipt with your updated VAT number and emailed a PDF copy to your billing address."),
        ("Verify webhook", "I checked delivery logs for your endpoint — retries succeeded after 20s. Please confirm if events are flowing cleanly now."),
        ("Escalate eng", "Looping in @platform-eng to inspect the SAML assertion clock skew on this tenant."),
    ];

    private readonly State<string> _status = new("Open");
    private readonly State<string> _composerMode = new("reply");
    private readonly State<string> _draft = new("");
    private readonly State<List<SupportThreadEntry>> _messages = new(CreateDefaultMessages);
    private readonly State<string> _teamNotes = new("Enterprise annual plan · Primary contact prefers concise technical answers. Renewal check-in scheduled for Nov 15.");
    private readonly State<bool> _notesSaved = new(false);
    private readonly State<string> _announcement = new("");

    public string TicketId { get; set; } = "#SUP-4821";
    public string Subject { get; set; } = "SAML SSO certificate rotation and invoice copy";
    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override Node Build()
    {
        string status = _status.Value;
        bool isNoteMode = string.Equals(_composerMode.Value, "note", StringComparison.Ordinal);

        BadgeVariant statusTone = status switch
        {
            "Solved" => BadgeVariant.Success,
            "Pending" => BadgeVariant.Warning,
            _ => BadgeVariant.Accent,
        };

        var headerActions = new Div
        {
            Class = "flex items-center gap-2.5 flex-wrap",
            Children =
            [
                new Badge { Variant = statusTone, ShowDot = true, Children = [new UIText(status)] },
                new Select
                {
                    Options = StatusOptions,
                    Value = status,
                    ValueChanged = s =>
                    {
                        _status.Value = s;
                        _announcement.Value = "Ticket status changed to " + s;
                    },
                    Size = ControlSize.Small,
                    Class = "w-32",
                },
            ],
        };

        var threadPane = BuildThreadAndComposer(isNoteMode);
        var customerSidebar = BuildCustomerSidebar();

        var split = new Div
        {
            Class = "grid grid-cols-1 2xl:grid-cols-[minmax(0,1fr)_300px] gap-5 items-start",
            Children = [threadPane, customerSidebar],
        };

        var shell = new ScreenShell
        {
            Title = TicketId + " · " + Subject,
            Subtitle = "Assigned to Nadia Chen · SLA response in 14m",
            Icon = ArcIcons.MessageSquare,
            Actions = headerActions,
            Children = [split],
        };

        var root = new Div
        {
            Children =
            [
                shell,
                new BlockAnnouncer { Message = _announcement.Value },
            ],
        };

        return BlockParts.Style(root, "arc-screen-support-conversation", "w-full", Class, Rest);
    }

    private Div BuildThreadAndComposer(bool isNoteMode)
    {
        var messages = _messages.Value;
        var msgNodes = new NodeList();
        for (int i = 0; i < messages.Count; i++)
        {
            var m = messages[i];
            string cardClass = m.IsInternalNote
                ? "border-warning/40 bg-warning-subtle/35"
                : m.IsCustomer
                    ? "border-border bg-surface"
                    : "border-accent/30 bg-accent-subtle/20";

            msgNodes.Add(new Div
            {
                Class = BlockParts.Cn("flex flex-col gap-2 rounded-panel border p-4", cardClass),
                Children =
                [
                    new Div
                    {
                        Class = "flex items-center justify-between gap-2 flex-wrap",
                        Children =
                        [
                            new Div
                            {
                                Class = "flex items-center gap-2",
                                Children =
                                [
                                    new Avatar { Name = m.Author, Size = ControlSize.Small },
                                    new Span { Class = "text-xs font-semibold text-foreground", Children = [new UIText(m.Author)] },
                                    new Span { Class = "text-[11px] text-muted", Children = [new UIText(m.Role)] },
                                    m.IsInternalNote
                                        ? new Badge { Variant = BadgeVariant.Warning, Children = [new UIText("Internal note")] }
                                        : new Span(),
                                ],
                            },
                            new Span { Class = "text-[11px] text-muted tabular-nums", Children = [new UIText(m.Timestamp)] },
                        ],
                    },
                    new Div { Class = "text-sm text-foreground leading-relaxed", Children = [new UIText(m.Body)] },
                ],
            });
        }

        var templatePills = new NodeList();
        for (int i = 0; i < SavedReplies.Length; i++)
        {
            var (name, body) = SavedReplies[i];
            string capturedBody = body;
            string capturedName = name;
            templatePills.Add(BlockParts.PillButton(name, false, () =>
            {
                _draft.Value = capturedBody;
                _announcement.Value = "Inserted saved reply " + capturedName;
            }, icon: ArcIcons.Sparkles));
        }

        var composer = new Div
        {
            Class = BlockParts.Cn(
                "flex flex-col gap-3 rounded-panel border p-4",
                isNoteMode ? "border-warning/45 bg-warning-subtle/20" : "border-border bg-surface-raised"),
            Children =
            [
                new Div
                {
                    Class = "flex items-center justify-between gap-2 flex-wrap",
                    Children =
                    [
                        new SegmentedControl
                        {
                            Options = ComposerModeOptions,
                            Value = _composerMode.Value,
                            ValueChanged = v => _composerMode.Value = v,
                            Size = ControlSize.Small,
                        },
                        new Span
                        {
                            Class = "text-[11px] text-muted",
                            Children = [new UIText(isNoteMode ? "Visible only to teammates" : "Sends email + in-app notification")],
                        },
                    ],
                },
                new Div
                {
                    Class = "flex items-center gap-1.5 flex-wrap",
                    Children = templatePills,
                },
                new Textarea
                {
                    Value = _draft.Value,
                    ValueChanged = v => _draft.Value = v,
                    Rows = 3,
                    Placeholder = isNoteMode ? "Write an internal note for your team..." : "Write a reply to Elena Vance...",
                },
                new Div
                {
                    Class = "flex items-center justify-end gap-2",
                    Children =
                    [
                        new ArcButton
                        {
                            Variant = ButtonVariant.Primary,
                            Size = ControlSize.Small,
                            Disabled = string.IsNullOrWhiteSpace(_draft.Value),
                            OnClick = _ => SendMessage(isNoteMode),
                            Children =
                            [
                                BlockParts.Glyph(isNoteMode ? ArcIcons.Lock : ArcIcons.Send, "size-3.5"),
                                new UIText(isNoteMode ? "Add internal note" : "Send reply"),
                            ],
                        },
                    ],
                },
            ],
        };

        return new Div
        {
            Class = "flex flex-col gap-3",
            Children =
            [
                new Div { Class = "flex flex-col gap-3", Children = msgNodes },
                composer,
            ],
        };
    }

    private Div BuildCustomerSidebar() => new()
    {
        Class = "flex flex-col gap-4 rounded-panel border border-border bg-surface-raised p-4",
        Children =
        [
            new Div
            {
                Class = "flex items-center gap-3 border-b border-border-subtle pb-3",
                Children =
                [
                    new Avatar { Name = "Elena Vance", Size = ControlSize.Medium, Status = PresenceStatus.Online },
                    new Div
                    {
                        Class = "flex flex-col min-w-0",
                        Children =
                        [
                            new Span { Class = "text-sm font-semibold text-foreground truncate", Children = [new UIText("Elena Vance")] },
                            new Span { Class = "text-xs text-secondary truncate", Children = [new UIText("Harbor & Pine Studio")] },
                        ],
                    },
                ],
            },
            new Div
            {
                Class = "flex flex-col gap-2 text-xs",
                Children =
                [
                    MetaRow("Plan", "Enterprise (42 seats)"),
                    MetaRow("MRR", "$3,480 / mo"),
                    MetaRow("Timezone", "America/Los_Angeles"),
                    MetaRow("Past tickets", "7 resolved · 4.9 CSAT"),
                ],
            },
            new Div
            {
                Class = "flex items-center justify-between gap-2 rounded-control border border-border-subtle bg-surface px-2.5 py-2",
                Children =
                [
                    new Span { Class = "text-xs text-foreground truncate", Children = [new UIText("elena@harborpine.example")] },
                    new CopyButton { Text = "elena@harborpine.example", Label = "Copy", CopiedLabel = "Copied", Size = ControlSize.Small },
                ],
            },
            new Div
            {
                Class = "flex flex-col gap-2 border-t border-border-subtle pt-3",
                Children =
                [
                    new Div
                    {
                        Class = "flex items-center justify-between",
                        Children =
                        [
                            new Span { Class = "text-xs font-semibold uppercase tracking-wider text-muted", Children = [new UIText("Team notes")] },
                            _notesSaved.Value ? new Badge { Variant = BadgeVariant.Success, Children = [new UIText("Saved")] } : new Span(),
                        ],
                    },
                    new Textarea
                    {
                        Value = _teamNotes.Value,
                        ValueChanged = v =>
                        {
                            _teamNotes.Value = v;
                            _notesSaved.Value = false;
                        },
                        Rows = 4,
                        Placeholder = "Add internal account context...",
                    },
                    new ArcButton
                    {
                        Variant = ButtonVariant.Secondary,
                        Size = ControlSize.Small,
                        OnClick = _ =>
                        {
                            _notesSaved.Value = true;
                            _announcement.Value = "Saved customer team notes";
                        },
                        Children = [BlockParts.Glyph(ArcIcons.Check, "size-3.5"), new UIText("Save notes")],
                    },
                ],
            },
        ],
    };

    private static Div MetaRow(string label, string value) => new()
    {
        Class = "flex items-center justify-between gap-2",
        Children =
        [
            new Span { Class = "text-muted", Children = [new UIText(label)] },
            new Span { Class = "font-medium text-foreground text-right", Children = [new UIText(value)] },
        ],
    };

    private void SendMessage(bool isInternalNote)
    {
        string text = _draft.Peek().Trim();
        if (string.IsNullOrEmpty(text)) return;

        var next = new List<SupportThreadEntry>(_messages.Peek())
        {
            new(
                BlockParts.NextId("sup"),
                "Nadia Chen",
                "Support Engineer",
                "Just now",
                text,
                IsCustomer: false,
                IsInternalNote: isInternalNote),
        };
        _messages.Value = next;
        _draft.Value = "";
        _announcement.Value = isInternalNote ? "Added internal team note" : "Sent reply to customer";
    }

    private static List<SupportThreadEntry> CreateDefaultMessages() =>
    [
        new("sup-1", "Elena Vance", "Customer", "10:12 AM",
            "Hi! We are rotating our Okta SAML signing certificate next Tuesday and also need an updated PDF copy of invoice INV-0041 with our VAT ID.",
            IsCustomer: true),
        new("sup-2", "Nadia Chen", "Support Engineer", "10:18 AM",
            "Checked their tenant config — dual-certificate rollover is already enabled on Enterprise workspaces, so they can stage the new X.509 cert without interrupting active sessions.",
            IsCustomer: false, IsInternalNote: true),
        new("sup-3", "Nadia Chen", "Support Engineer", "10:21 AM",
            "Hi Elena! You can upload the secondary SAML certificate right now under Settings > Security > SSO — both certificates stay valid simultaneously during rollover.",
            IsCustomer: false),
    ];
}
