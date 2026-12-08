using System;
using System.Collections.Generic;
using System.Globalization;
using AwAUI;
using AwAUI.UI;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Blocks;

/// <summary>An office card shown beside the form in <see cref="ContactSection"/>.</summary>
public sealed record ContactOffice(string City, string Address, int UtcOffsetHours, string Hours);

/// <summary>
/// Validated contact form (name, email, topic, message) morphing into a confirmation card on submit,
/// paired with support channels and office cards with live local times.
/// </summary>
public sealed partial class ContactSection : Component
{
    private static readonly SelectOption[] TopicOptions =
    [
        new("sales", "Enterprise & licensing"),
        new("support", "Technical support"),
        new("partnership", "Partnerships & agencies"),
        new("security", "Security & compliance"),
    ];

    private static readonly ContactOffice[] DefaultOffices =
    [
        new("San Francisco", "548 Market St, Suite 41200", -7, "Mon–Fri · 9am–6pm PT"),
        new("London", "14 Finsbury Square, EC2A 1BR", 1, "Mon–Fri · 9am–6pm BST"),
        new("Tokyo", "Shibuya Scramble Square 24F", 9, "Mon–Fri · 10am–7pm JST"),
    ];

    private readonly State<string> _name = new("");
    private readonly State<string> _email = new("");
    private readonly State<string> _topic = new("sales");
    private readonly State<string> _message = new("");
    private readonly State<bool> _submitted = new(false);
    private readonly State<string?> _error = new((string?)null);
    private readonly State<string> _announcement = new("");

    public string Heading { get; set; } = "Talk with the Arc team";
    public string Subheading { get; set; } = "Average reply under two business hours for enterprise and support inquiries.";
    public IReadOnlyList<ContactOffice>? Offices { get; set; }
    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override Node Build()
    {
        bool submitted = _submitted.Value;
        string? error = _error.Value;
        var offices = Offices is { Count: > 0 } ? Offices : DefaultOffices;

        Node formColumn;
        if (submitted)
        {
            formColumn = new Div
            {
                Class = "rounded-panel border border-success/40 bg-success-subtle/60 p-6 flex flex-col gap-4 justify-center",
                Children =
                [
                    new Div
                    {
                        Class = "flex size-11 items-center justify-center rounded-pill bg-success text-background",
                        Children = [BlockParts.Glyph(ArcIcons.Check, "size-5")],
                    },
                    new Div { Class = "text-lg font-semibold text-foreground", Children = [new UIText("Message received")] },
                    new Div
                    {
                        Class = "text-sm text-secondary leading-relaxed",
                        Children = [new UIText("Thanks, " + _name.Value.Trim() + ". We routed your note to our team and sent a copy to " + _email.Value.Trim() + ".")],
                    },
                    new Div
                    {
                        Class = "pt-2",
                        Children =
                        [
                            new Button
                            {
                                Variant = ButtonVariant.Secondary,
                                Size = ControlSize.Small,
                                OnClick = _ =>
                                {
                                    _submitted.Value = false;
                                    _message.Value = "";
                                    _error.Value = null;
                                },
                                Children = [new UIText("Send another message")],
                            },
                        ],
                    },
                ],
            };
        }
        else
        {
            var formChildren = new NodeList
            {
                FieldBlock("Your name", new Input
                {
                    Value = _name.Value,
                    ValueChanged = v => { _name.Value = v; _error.Value = null; },
                    Placeholder = "Jordan Rivera",
                }),
                FieldBlock("Work email", new Input
                {
                    Value = _email.Value,
                    ValueChanged = v => { _email.Value = v; _error.Value = null; },
                    Placeholder = "jordan@acme.io",
                    InputType = "email",
                }),
                FieldBlock("Topic", new Select
                {
                    Options = TopicOptions,
                    Value = _topic.Value,
                    ValueChanged = v => _topic.Value = v,
                }),
                FieldBlock("How can we help?", new Textarea
                {
                    Value = _message.Value,
                    ValueChanged = v => { _message.Value = v; _error.Value = null; },
                    Placeholder = "Share your team size, timeline, or technical question...",
                    Rows = 4,
                    MaxLength = 600,
                    ShowCount = true,
                }),
            };

            if (!string.IsNullOrEmpty(error))
            {
                formChildren.Add(new Div
                {
                    Class = "rounded-control border border-danger/40 bg-danger-subtle px-3 py-2 text-xs text-danger font-medium flex items-center gap-2",
                    Children = [BlockParts.Glyph(ArcIcons.CircleAlert, "size-4 shrink-0"), new UIText(error)],
                });
            }

            formChildren.Add(new Button
            {
                Variant = ButtonVariant.Primary,
                Class = "w-full justify-center",
                OnClick = _ => SubmitForm(),
                Children = [BlockParts.Glyph(ArcIcons.Send, "size-4"), new UIText("Send message")],
            });

            formColumn = new Div
            {
                Class = "rounded-panel border border-border bg-surface-raised p-5 flex flex-col gap-4",
                Children = formChildren,
            };
        }

        // Right column: support channels + offices with local times
        var utcNow = DateTime.UtcNow;
        var officeCards = new NodeList();
        for (int i = 0; i < offices.Count; i++)
        {
            var office = offices[i];
            var local = utcNow.AddHours(office.UtcOffsetHours);
            bool open = local.Hour >= 9 && local.Hour < 18;
            string timeText = local.ToString("HH:mm", CultureInfo.InvariantCulture);

            officeCards.Add(new Div
            {
                Class = "rounded-panel border border-border-subtle bg-surface-raised px-4 py-3 flex items-center justify-between gap-3",
                Children =
                [
                    new Div
                    {
                        Class = "flex flex-col gap-0.5 min-w-0",
                        Children =
                        [
                            new Div { Class = "text-sm font-semibold text-foreground", Children = [new UIText(office.City)] },
                            new Div { Class = "text-xs text-secondary truncate", Children = [new UIText(office.Address)] },
                            new Div { Class = "text-[11px] text-muted", Children = [new UIText(office.Hours)] },
                        ],
                    },
                    new Div
                    {
                        Class = "flex flex-col items-end gap-1 shrink-0",
                        Children =
                        [
                            new Span { Class = "font-mono text-sm font-semibold text-foreground tabular-nums", Children = [new UIText(timeText)] },
                            new Badge { Variant = open ? BadgeVariant.Success : BadgeVariant.Secondary, ShowDot = true, Children = [new UIText(open ? "Open" : "Offline")] },
                        ],
                    },
                ],
            });
        }

        var channels = new Div
        {
            Class = "grid grid-cols-1 sm:grid-cols-2 gap-3",
            Children =
            [
                ChannelCard(ArcIcons.Mail, "Email support", "support@arc.dev", "2h avg SLA"),
                ChannelCard(ArcIcons.MessageSquare, "Live Discord", "discord.gg/arc-ui", "14k builders"),
            ],
        };

        var infoColumn = new Div
        {
            Class = "flex flex-col gap-4",
            Children =
            [
                channels,
                new Div
                {
                    Class = "flex flex-col gap-2.5",
                    Children =
                    [
                        new Div { Class = "text-xs font-semibold uppercase tracking-wider text-secondary", Children = [new UIText("Global studios")] },
                        new Div { Class = "flex flex-col gap-2.5", Children = officeCards },
                    ],
                },
            ],
        };

        return BlockParts.Shell(
            "arc-block-contact-section",
            Class,
            Rest,
            [
                BlockParts.HeaderBar(Heading, Subheading, null, ArcIcons.Mail),
                new Div { Class = "p-5 grid grid-cols-1 lg:grid-cols-2 gap-6", Children = [formColumn, infoColumn] },
                new BlockAnnouncer { Message = _announcement.Value },
            ]);
    }

    private void SubmitForm()
    {
        string name = _name.Peek().Trim();
        string email = _email.Peek().Trim();
        string msg = _message.Peek().Trim();

        if (name.Length < 2)
        {
            _error.Value = "Please enter your name.";
            return;
        }
        int at = email.IndexOf('@');
        if (at <= 0 || at >= email.Length - 3 || !email[(at + 1)..].Contains('.'))
        {
            _error.Value = "Please enter a valid work email address.";
            return;
        }
        if (msg.Length < 10)
        {
            _error.Value = "Please include at least 10 characters so we can route your request.";
            return;
        }

        _error.Value = null;
        _submitted.Value = true;
        _announcement.Value = "Contact form submitted for " + name;
    }

    private static Div FieldBlock(string label, Node control) => new()
    {
        Class = "flex flex-col gap-1.5",
        Children =
        [
            new Span { Class = "text-xs font-medium text-secondary", Children = [new UIText(label)] },
            control,
        ],
    };

    private static Div ChannelCard(AwAUI.Svg.SvgDocument icon, string title, string detail, string badge) => new()
    {
        Class = "rounded-panel border border-border-subtle bg-surface-raised p-4 flex flex-col gap-2",
        Children =
        [
            new Div
            {
                Class = "flex items-center justify-between",
                Children =
                [
                    BlockParts.Glyph(icon, "size-4 text-accent"),
                    new Badge { Variant = BadgeVariant.Outline, Children = [new UIText(badge)] },
                ],
            },
            new Div { Class = "text-sm font-semibold text-foreground", Children = [new UIText(title)] },
            new Div { Class = "text-xs text-secondary font-mono", Children = [new UIText(detail)] },
        ],
    };
}
