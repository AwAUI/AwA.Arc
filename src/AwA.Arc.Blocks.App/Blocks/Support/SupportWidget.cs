using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using AwAUI.UI;
using ArcButton = AwA.Arc.Button;
using ArcInput = AwA.Arc.Input;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Blocks;

/// <summary>Floating corner support widget with Home (article search & popular guides), Messages (live team chat), History tabs, and collapse toggle.</summary>
public sealed partial class SupportWidget : Component
{
    private sealed record HelpArticle(string Id, string Title, string Summary, string ReadTime);
    private sealed record ChatMessage(string Id, string Sender, bool FromUser, string Body, string Time);
    private sealed record PastTicket(string Id, string Subject, string Status, string UpdatedAt);

    private static readonly HelpArticle[] Articles =
    [
        new("ar1", "Configure custom domains & TLS", "Point CNAME/TXT records and verify HTTPS certificates.", "3m read"),
        new("ar2", "Rotate API keys without downtime", "Create overlapping secrets and revoke old tokens safely.", "2m read"),
        new("ar3", "Set up SAML SSO & team roles", "Connect Okta or Entra ID and map workspace permissions.", "5m read"),
    ];

    private static readonly PastTicket[] Tickets =
    [
        new("tk1", "Webhook signature verification on Node 22", "Resolved", "2d ago"),
        new("tk2", "Annual invoice VAT number update", "Resolved", "Last week"),
    ];

    private readonly State<bool> _open = new(true);
    private readonly State<string> _tab = new("home"); // home, messages, history
    private readonly State<string> _articleQuery = new("");
    private readonly State<string?> _readingArticleId = new((string?)null);
    private readonly State<string> _chatDraft = new("");
    private readonly State<List<ChatMessage>> _messages = new(
    [
        new("cm1", "Arc Support", false, "Hi Maya! Ask us anything about billing, domains, or API integration.", "2m ago"),
    ]);
    private int _msgSeq = 2;

    public string Greeting { get; set; } = "Hi Maya, how can we help?";
    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override Node Build()
    {
        bool open = _open.Value;
        string tab = _tab.Value;

        if (!open)
        {
            var launcher = new Div
            {
                Children =
                [
                    new ArcButton
                    {
                        Variant = ButtonVariant.Primary,
                        Size = ControlSize.Medium,
                        OnClick = _ => _open.Value = true,
                        Children = [BlockParts.Glyph(ArcIcons.MessageCircle, "size-4"), new UIText("Help & support")],
                    },
                ],
            };
            return BlockParts.Style(launcher, "arc-block-support-widget", "inline-flex", Class, Rest);
        }

        // Top widget header
        var widgetHeader = new Div
        {
            Class = "flex items-center justify-between gap-3 bg-foreground px-4 py-3.5 text-background",
            Children =
            [
                new Div
                {
                    Class = "flex items-center gap-2.5",
                    Children =
                    [
                        new AvatarGroup
                        {
                            Size = ControlSize.Small,
                            Max = 2,
                            Items = [("Arc Support", null), ("Priya Nair", null)],
                        },
                        new Div
                        {
                            Class = "flex flex-col",
                            Children =
                            [
                                new Span { Class = "text-xs font-semibold", Children = [new UIText("Arc Support")] },
                                new Span { Class = "text-[11px] text-background/75", Children = [new UIText("Typical reply under 3 min")] },
                            ],
                        },
                    ],
                },
                new UIButton
                {
                    Class = "inline-flex size-7 items-center justify-center rounded-control text-background/80 hover:bg-background/15 hover:text-background cursor-pointer",
                    OnClick = _ => _open.Value = false,
                    Children = [BlockParts.Glyph(ArcIcons.X, "size-4")],
                },
            ],
        };

        Node bodyContent;
        if (string.Equals(tab, "messages", StringComparison.Ordinal))
        {
            var msgs = _messages.Value;
            var msgNodes = new NodeList();
            foreach (var m in msgs)
            {
                msgNodes.Add(new Div
                {
                    Class = BlockParts.Cn("flex flex-col gap-0.5 max-w-[85%]", m.FromUser ? "self-end items-end" : "self-start items-start"),
                    Children =
                    [
                        new Div
                        {
                            Class = BlockParts.Cn(
                                "rounded-panel px-3 py-2 text-xs leading-relaxed",
                                m.FromUser ? "bg-accent text-accent-foreground" : "bg-surface-muted text-foreground"),
                            Children = [new UIText(m.Body)],
                        },
                        new Span { Class = "text-[10px] text-muted px-1", Children = [new UIText(m.Sender + " · " + m.Time)] },
                    ],
                });
            }

            bodyContent = new Div
            {
                Class = "flex flex-col gap-3 p-4",
                Children =
                [
                    new Div { Class = "flex flex-col gap-2.5 min-h-[190px] max-h-[240px] overflow-y-auto", Children = msgNodes },
                    new Div
                    {
                        Class = "flex items-center gap-2 pt-2 border-t border-border-subtle",
                        Children =
                        [
                            new ArcInput
                            {
                                Value = _chatDraft.Value,
                                ValueChanged = v => _chatDraft.Value = v,
                                Placeholder = "Write a message...",
                                Size = ControlSize.Small,
                                Class = "flex-1",
                            },
                            new ArcButton
                            {
                                Variant = ButtonVariant.Primary,
                                Size = ControlSize.Small,
                                OnClick = _ => SendMessage(),
                                Children = [BlockParts.Glyph(ArcIcons.Send, "size-3.5")],
                            },
                        ],
                    },
                ],
            };
        }
        else if (string.Equals(tab, "history", StringComparison.Ordinal))
        {
            var rows = new NodeList();
            foreach (var tk in Tickets)
            {
                string tid = tk.Id;
                rows.Add(new Div
                {
                    Class = "flex items-center justify-between gap-2 rounded-panel border border-border bg-surface-raised p-3",
                    Children =
                    [
                        new Div
                        {
                            Class = "flex flex-col gap-0.5 min-w-0",
                            Children =
                            [
                                new Span { Class = "text-xs font-semibold text-foreground truncate", Children = [new UIText(tk.Subject)] },
                                new Span { Class = "text-[11px] text-muted", Children = [new UIText("Updated " + tk.UpdatedAt)] },
                            ],
                        },
                        new Badge { Key = "tk-" + tid, Variant = BadgeVariant.Success, Children = [new UIText(tk.Status)] },
                    ],
                });
            }

            bodyContent = new Div
            {
                Class = "flex flex-col gap-2.5 p-4 min-h-[240px]",
                Children =
                [
                    new Span { Class = "text-[11px] font-semibold uppercase tracking-wide text-muted", Children = [new UIText("Previous conversations")] },
                    new Div { Class = "flex flex-col gap-2", Children = rows },
                ],
            };
        }
        else
        {
            string q = _articleQuery.Value.Trim();
            var matched = string.IsNullOrEmpty(q)
                ? Articles
                : Articles.Where(a => a.Title.Contains(q, StringComparison.OrdinalIgnoreCase) || a.Summary.Contains(q, StringComparison.OrdinalIgnoreCase)).ToArray();

            var artNodes = new NodeList();
            foreach (var art in matched)
            {
                string aid = art.Id;
                bool reading = string.Equals(_readingArticleId.Value, aid, StringComparison.Ordinal);
                var artBtn = new UIButton
                {
                    Class = BlockParts.Cn(
                        "arc-app-row flex w-full flex-col gap-1 rounded-panel border p-3 text-left cursor-pointer",
                        reading ? "border-accent bg-accent-subtle/20" : "border-border bg-surface-raised hover:border-border-strong"),
                    OnClick = _ => _readingArticleId.Value = reading ? null : aid,
                    Children =
                    [
                        new Div
                        {
                            Class = "flex items-center justify-between gap-2",
                            Children =
                            [
                                new Span { Class = "text-xs font-semibold text-foreground", Children = [AppBlockHelpers.HighlightText(art.Title, q)] },
                                new Span { Class = "text-[10px] text-muted shrink-0", Children = [new UIText(art.ReadTime)] },
                            ],
                        },
                        new Span { Class = "text-[11px] text-secondary leading-relaxed", Children = [new UIText(art.Summary)] },
                    ],
                };
                artBtn.Attributes["type"] = "button";
                artNodes.Add(artBtn);
            }

            bodyContent = new Div
            {
                Class = "flex flex-col gap-3 p-4 min-h-[240px]",
                Children =
                [
                    new Div { Class = "text-sm font-semibold text-foreground", Children = [new UIText(Greeting)] },
                    new SearchField
                    {
                        Value = _articleQuery.Value,
                        ValueChanged = v => _articleQuery.Value = v,
                        Placeholder = "Search help articles...",
                        Size = ControlSize.Small,
                    },
                    new Span { Class = "text-[11px] font-semibold uppercase tracking-wide text-muted", Children = [new UIText("Popular guides")] },
                    new Div { Class = "flex flex-col gap-2", Children = artNodes },
                ],
            };
        }

        // Bottom tab bar
        var tabBar = new Div
        {
            Class = "grid grid-cols-3 border-t border-border-subtle bg-surface-muted/30",
            Children =
            [
                TabNavBtn("Home", "home", ArcIcons.House, tab),
                TabNavBtn("Messages", "messages", ArcIcons.MessageSquare, tab),
                TabNavBtn("History", "history", ArcIcons.Clock, tab),
            ],
        };

        return BlockParts.Shell(
            "arc-block-support-widget",
            Class,
            Rest,
            [
                widgetHeader,
                bodyContent,
                tabBar,
            ],
            "w-88 max-w-full shadow-floating");
    }

    private UIButton TabNavBtn(string label, string id, AwAUI.Svg.SvgDocument icon, string active)
    {
        bool isSel = string.Equals(id, active, StringComparison.Ordinal);
        var btn = new UIButton
        {
            Class = BlockParts.Cn(
                "flex flex-col items-center justify-center gap-0.5 py-2.5 text-[11px] font-medium cursor-pointer outline-none",
                isSel ? "text-accent font-semibold bg-surface" : "text-secondary hover:text-foreground"),
            OnClick = _ => _tab.Value = id,
            Children = [BlockParts.Glyph(icon, "size-4"), new UIText(label)],
        };
        btn.Attributes["type"] = "button";
        return btn;
    }

    private void SendMessage()
    {
        string text = _chatDraft.Value.Trim();
        if (string.IsNullOrEmpty(text)) return;
        int id1 = ++_msgSeq;
        int id2 = ++_msgSeq;
        var next = new List<ChatMessage>(_messages.Value)
        {
            new("cm" + id1.ToString(CultureInfo.InvariantCulture), "You", true, text, "Just now"),
            new("cm" + id2.ToString(CultureInfo.InvariantCulture), "Arc Support", false, "Got it! Our team is looking into \"" + text + "\" and will reply shortly.", "Just now"),
        };
        _messages.Value = next;
        _chatDraft.Value = "";
    }
}
