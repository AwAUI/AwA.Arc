using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using AwAUI.Svg;
using AwAUI.UI;
using ArcButton = AwA.Arc.Button;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Blocks;

/// <summary>Topic category displayed in <see cref="HelpCenter"/>.</summary>
public sealed record HelpCenterTopic(string Id, string Title, string Description, SvgDocument Icon);

/// <summary>Named section within a <see cref="HelpCenterEntry"/>.</summary>
public sealed record HelpCenterSection(string Id, string Heading, string Body);

/// <summary>Help article entry rendered in <see cref="HelpCenter"/>.</summary>
public sealed record HelpCenterEntry(
    string Id,
    string TopicId,
    string Title,
    string Summary,
    string Updated,
    bool IsPopular,
    HelpCenterSection[] Sections);

/// <summary>
/// Dual-view Help Center screen with a Home view (live search box, topic cards grid, popular articles)
/// and an Article view (breadcrumb navigation, interactive table of contents jumping to sections,
/// structured article body, related articles, and Was-this-helpful Yes/No feedback).
/// </summary>
public sealed partial class HelpCenter : Component
{
    private static readonly HelpCenterTopic[] Topics =
    [
        new("start", "Getting started", "Set up your workspace and invite your team.", ArcIcons.Zap),
        new("billing", "Billing and plans", "Invoices, payment methods, and changing plans.", ArcIcons.CreditCard),
        new("account", "Account and security", "Sign-in, two-step verification, and data export.", ArcIcons.ShieldCheck),
        new("sharing", "Sharing and teams", "Permissions, guests, and shared folders.", ArcIcons.Users),
        new("sync", "Sync and devices", "Offline use, conflict resolution, and mobile apps.", ArcIcons.RefreshCw),
        new("api", "Integrations and API", "Webhooks, tokens, and connected applications.", ArcIcons.Code),
    ];

    private static readonly HelpCenterEntry[] Articles =
    [
        new("invite", "start", "Invite people to your workspace",
            "Send invites by email or share a join link, and choose what new members can do.",
            "Updated Oct 14, 2026", true,
            [
                new("email", "Send an invite by email", "Open Settings > Members, select Invite people, enter one or more addresses, pick a role, and select Send invites. Invites expire after 14 days."),
                new("link", "Share a join link", "A join link lets anyone with an address on your verified company domain join automatically. Select Reset link anytime to revoke the existing URL."),
                new("roles", "Choose a role", "Admins manage members, billing, and security. Editors create and organize content. Viewers can read documents and leave comments."),
            ]),
        new("change-plan", "billing", "Change or cancel your plan",
            "Move between plans at any time with automatic day-level proration.",
            "Updated Oct 7, 2026", true,
            [
                new("upgrade", "Upgrading your workspace", "Upgrades take effect immediately. You are only charged the prorated difference for the remaining days in your billing cycle."),
                new("downgrade", "Downgrading plans", "Downgrades apply at your next renewal date so your team retains current features until the paid term ends."),
                new("cancel", "Canceling and data access", "Your workspace remains readable after cancellation and you can export all content in Markdown or JSON at any time."),
            ]),
        new("two-step", "account", "Turn on two-step verification",
            "Protect your account with an authenticator app code or hardware security key.",
            "Updated Oct 11, 2026", true,
            [
                new("app", "Use an authenticator app", "Open Account > Security, choose Set up app, scan the QR code, and confirm with the six-digit rotating verification code."),
                new("key", "Use a hardware security key", "Register a FIDO2/WebAuthn key by plugging it in or tapping NFC when prompted during enrollment."),
                new("recovery", "Store recovery codes", "Download your ten single-use recovery codes and store them in your password manager in case you lose access to your device."),
            ]),
        new("permissions", "sharing", "How sharing permissions work",
            "Understand viewer, editor, and full-access inheritance across folders and guests.",
            "Updated Oct 2, 2026", true,
            [
                new("levels", "Permission tiers", "Folder permissions cascade automatically to nested pages. Can view reads and comments; Can edit modifies content; Full access also manages sharing."),
                new("guests", "Inviting external guests", "External guests see only the individual pages or folders shared with them and do not appear in your organization directory."),
            ]),
        new("offline", "sync", "Work offline and resolve conflicts",
            "Keep recent notebooks cached locally and merge edits cleanly when reconnecting.",
            "Updated Sep 24, 2026", false,
            [
                new("cache", "Keep a notebook offline", "Enable Keep offline from any notebook menu to pin attachments and pages locally across desktop and mobile."),
                new("conflicts", "Resolving sync conflicts", "If the same paragraph is edited on two offline devices, both versions are preserved side by side so nothing is lost."),
            ]),
        new("webhooks", "api", "Send events to your server with webhooks",
            "Receive signed JSON payloads whenever workspace items are created or updated.",
            "Updated Sep 10, 2026", false,
            [
                new("endpoint", "Add a webhook endpoint", "Open Settings > Developers > Webhooks, click Add endpoint, enter your HTTPS URL, and select event subscriptions."),
                new("signature", "Verify request signatures", "Validate the X-Arc-Signature HMAC-SHA256 header with your signing secret before processing incoming payloads."),
            ]),
    ];

    private readonly State<string> _search = new("");
    private readonly State<string?> _selectedTopicId = new((string?)null);
    private readonly State<string?> _activeArticleId = new((string?)null);
    private readonly State<string?> _activeSectionId = new((string?)null);
    private readonly State<Dictionary<string, bool>> _feedback = new(() => new Dictionary<string, bool>(StringComparer.Ordinal));
    private readonly State<string> _announcement = new("");

    public string Title { get; set; } = "Help center";
    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override Node Build()
    {
        var activeArticle = _activeArticleId.Value is null
            ? null
            : Articles.FirstOrDefault(a => string.Equals(a.Id, _activeArticleId.Value, StringComparison.Ordinal));

        var headerActions = activeArticle is not null
            ? (Node)new ArcButton
            {
                Variant = ButtonVariant.Secondary,
                Size = ControlSize.Small,
                OnClick = _ => ReturnHome(),
                Children =
                [
                    BlockParts.Glyph(ArcIcons.ArrowLeft, "size-3.5"),
                    new UIText("All topics"),
                ],
            }
            : new Badge
            {
                Variant = BadgeVariant.Default,
                Children = [new UIText(Articles.Length.ToString(CultureInfo.InvariantCulture) + " guides")],
            };

        Node body = activeArticle is not null
            ? BuildArticleView(activeArticle)
            : BuildHomeView();

        var shell = new ScreenShell
        {
            Title = Title,
            Subtitle = activeArticle is not null ? activeArticle.Updated : "Search guides, browse topics, or jump straight into popular answers",
            Icon = ArcIcons.BookOpen,
            SearchValue = _search.Value,
            SearchPlaceholder = "Search help articles...",
            SearchChanged = v =>
            {
                _search.Value = v;
                if (!string.IsNullOrWhiteSpace(v) && _activeArticleId.Peek() is not null)
                {
                    _activeArticleId.Value = null;
                }
            },
            Actions = headerActions,
            Children = [body],
        };

        var root = new Div
        {
            Children =
            [
                shell,
                new BlockAnnouncer { Message = _announcement.Value },
            ],
        };

        return BlockParts.Style(root, "arc-screen-help-center", "w-full", Class, Rest);
    }

    private Div BuildHomeView()
    {
        string query = _search.Value.Trim();
        string? topicFilter = _selectedTopicId.Value;

        var topicCards = new NodeList();
        for (int i = 0; i < Topics.Length; i++)
        {
            var topic = Topics[i];
            string tId = topic.Id;
            int count = Articles.Count(a => string.Equals(a.TopicId, tId, StringComparison.Ordinal));
            bool selected = string.Equals(topicFilter, tId, StringComparison.Ordinal);

            var card = new UIButton
            {
                Class = BlockParts.Cn(
                    "arc-screen-tile flex flex-col items-start gap-2 rounded-panel border p-4 text-left cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
                    selected ? "border-accent bg-accent-subtle/30" : "border-border bg-surface-raised hover:border-border-strong hover:shadow-resting"),
                OnClick = _ =>
                {
                    _selectedTopicId.Value = selected ? null : tId;
                    _announcement.Value = selected ? "Cleared topic filter" : "Filtered help topics to " + topic.Title;
                },
                Children =
                [
                    new Div
                    {
                        Class = "flex w-full items-center justify-between gap-2",
                        Children =
                        [
                            new Div
                            {
                                Class = "flex size-9 items-center justify-center rounded-control border border-border bg-surface text-accent",
                                Children = [BlockParts.Glyph(topic.Icon, "size-4")],
                            },
                            new Badge { Variant = BadgeVariant.Default, Children = [new UIText(count.ToString(CultureInfo.InvariantCulture) + " articles")] },
                        ],
                    },
                    new Div { Class = "text-sm font-semibold text-foreground", Children = [new UIText(topic.Title)] },
                    new Div { Class = "text-xs text-secondary leading-relaxed", Children = [new UIText(topic.Description)] },
                ],
            };
            card.Attributes["type"] = "button";
            topicCards.Add(card);
        }

        var matchedArticles = Articles.Where(a =>
        {
            if (topicFilter is not null && !string.Equals(a.TopicId, topicFilter, StringComparison.Ordinal))
            {
                return false;
            }
            if (!string.IsNullOrEmpty(query) &&
                !a.Title.Contains(query, StringComparison.OrdinalIgnoreCase) &&
                !a.Summary.Contains(query, StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }
            return true;
        }).ToList();

        var articleNodes = new NodeList();
        if (matchedArticles.Count == 0)
        {
            articleNodes.Add(new Div
            {
                Class = "rounded-panel border border-dashed border-border p-6 text-center text-xs text-muted",
                Children = [new UIText("No articles matched \"" + query + "\".")],
            });
        }
        else
        {
            for (int i = 0; i < matchedArticles.Count; i++)
            {
                var article = matchedArticles[i];
                string aId = article.Id;
                var topic = Topics.FirstOrDefault(t => string.Equals(t.Id, article.TopicId, StringComparison.Ordinal));
                var row = new UIButton
                {
                    Class = "arc-screen-tile flex w-full items-center justify-between gap-3 rounded-panel border border-border bg-surface-raised px-4 py-3 text-left hover:border-border-strong cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
                    OnClick = _ => OpenArticle(article),
                    Children =
                    [
                        new Div
                        {
                            Class = "flex flex-col gap-0.5 min-w-0",
                            Children =
                            [
                                new Div
                                {
                                    Class = "flex items-center gap-2",
                                    Children =
                                    [
                                        new Span { Class = "text-sm font-semibold text-foreground", Children = [new UIText(article.Title)] },
                                        article.IsPopular ? new Badge { Variant = BadgeVariant.Secondary, Children = [new UIText("Popular")] } : new Span(),
                                    ],
                                },
                                new Span { Class = "text-xs text-secondary truncate", Children = [new UIText(article.Summary)] },
                            ],
                        },
                        new Div
                        {
                            Class = "flex items-center gap-2 shrink-0",
                            Children =
                            [
                                topic is not null ? new Badge { Variant = BadgeVariant.Default, Children = [new UIText(topic.Title)] } : new Span(),
                                BlockParts.Glyph(ArcIcons.ChevronRight, "size-4 text-muted"),
                            ],
                        },
                    ],
                };
                row.Attributes["type"] = "button";
                articleNodes.Add(row);
            }
        }

        string listHeading = !string.IsNullOrEmpty(query)
            ? "Search results (" + matchedArticles.Count.ToString(CultureInfo.InvariantCulture) + ")"
            : topicFilter is not null
                ? "Articles in " + (Topics.FirstOrDefault(t => string.Equals(t.Id, topicFilter, StringComparison.Ordinal))?.Title ?? topicFilter)
                : "Popular articles";

        return new Div
        {
            Class = "flex flex-col gap-6",
            Children =
            [
                new Div
                {
                    Class = "flex flex-col gap-3",
                    Children =
                    [
                        new Span { Class = "text-xs font-semibold uppercase tracking-wider text-muted", Children = [new UIText("Browse by topic")] },
                        new Div { Class = "grid grid-cols-1 sm:grid-cols-2 lg:grid-cols-3 gap-3", Children = topicCards },
                    ],
                },
                new Div
                {
                    Class = "flex flex-col gap-2.5",
                    Children =
                    [
                        new Span { Class = "text-xs font-semibold uppercase tracking-wider text-muted", Children = [new UIText(listHeading)] },
                        new Div { Class = "flex flex-col gap-2", Children = articleNodes },
                    ],
                },
            ],
        };
    }

    private Div BuildArticleView(HelpCenterEntry article)
    {
        var topic = Topics.FirstOrDefault(t => string.Equals(t.Id, article.TopicId, StringComparison.Ordinal));
        string currentSection = _activeSectionId.Value ?? (article.Sections.Length > 0 ? article.Sections[0].Id : "");

        var tocNodes = new NodeList();
        for (int i = 0; i < article.Sections.Length; i++)
        {
            var sec = article.Sections[i];
            string sId = sec.Id;
            bool active = string.Equals(currentSection, sId, StringComparison.Ordinal);
            var btn = new UIButton
            {
                Class = BlockParts.Cn(
                    "w-full rounded-control px-2.5 py-1.5 text-left text-xs font-medium cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
                    active ? "bg-accent-subtle text-accent font-semibold" : "text-secondary hover:bg-surface-muted hover:text-foreground"),
                OnClick = _ =>
                {
                    _activeSectionId.Value = sId;
                    _announcement.Value = "Jumped to section " + sec.Heading;
                },
                Children = [new UIText(sec.Heading)],
            };
            btn.Attributes["type"] = "button";
            tocNodes.Add(btn);
        }

        var sectionBlocks = new NodeList();
        for (int i = 0; i < article.Sections.Length; i++)
        {
            var sec = article.Sections[i];
            bool focused = string.Equals(currentSection, sec.Id, StringComparison.Ordinal);
            sectionBlocks.Add(new Div
            {
                Class = BlockParts.Cn(
                    "flex flex-col gap-1.5 rounded-panel border p-4 transition-colors",
                    focused ? "border-accent/45 bg-accent-subtle/15" : "border-border-subtle bg-surface"),
                Children =
                [
                    new Div { Class = "text-base font-semibold text-foreground", Children = [new UIText(sec.Heading)] },
                    new Div { Class = "text-sm text-secondary leading-relaxed", Children = [new UIText(sec.Body)] },
                ],
            });
        }

        bool hasVote = _feedback.Value.TryGetValue(article.Id, out bool wasHelpful);
        var feedbackBox = new Div
        {
            Class = "flex items-center justify-between gap-3 rounded-panel border border-border bg-surface-raised p-4 flex-wrap",
            Children =
            [
                new Div
                {
                    Class = "flex flex-col gap-0.5",
                    Children =
                    [
                        new Span { Class = "text-sm font-semibold text-foreground", Children = [new UIText("Was this article helpful?")] },
                        new Span
                        {
                            Class = "text-xs text-secondary",
                            Children = [new UIText(hasVote
                                ? (wasHelpful ? "Thanks for the feedback — glad this helped." : "Thanks — we will review and expand this guide.")
                                : "Your feedback helps us improve documentation.")],
                        },
                    ],
                },
                new Div
                {
                    Class = "flex items-center gap-2",
                    Children =
                    [
                        new ArcButton
                        {
                            Variant = hasVote && wasHelpful ? ButtonVariant.Primary : ButtonVariant.Secondary,
                            Size = ControlSize.Small,
                            OnClick = _ => SubmitFeedback(article.Id, true),
                            Children = [BlockParts.Glyph(ArcIcons.ThumbsUp, "size-3.5"), new UIText("Yes")],
                        },
                        new ArcButton
                        {
                            Variant = hasVote && !wasHelpful ? ButtonVariant.Primary : ButtonVariant.Secondary,
                            Size = ControlSize.Small,
                            OnClick = _ => SubmitFeedback(article.Id, false),
                            Children = [BlockParts.Glyph(ArcIcons.ThumbsDown, "size-3.5"), new UIText("No")],
                        },
                    ],
                },
            ],
        };

        var related = Articles.Where(a => !string.Equals(a.Id, article.Id, StringComparison.Ordinal)).Take(3).ToList();
        var relatedNodes = new NodeList();
        for (int i = 0; i < related.Count; i++)
        {
            var rel = related[i];
            var btn = new UIButton
            {
                Class = "arc-screen-tile flex flex-col items-start gap-1 rounded-control border border-border bg-surface p-3 text-left hover:border-border-strong cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
                OnClick = _ => OpenArticle(rel),
                Children =
                [
                    new Span { Class = "text-xs font-semibold text-foreground", Children = [new UIText(rel.Title)] },
                    new Span { Class = "text-[11px] text-secondary line-clamp-2", Children = [new UIText(rel.Summary)] },
                ],
            };
            btn.Attributes["type"] = "button";
            relatedNodes.Add(btn);
        }

        return new Div
        {
            Class = "flex flex-col gap-5",
            Children =
            [
                new Breadcrumb
                {
                    Items =
                    [
                        new BreadcrumbItem("Help center", OnClick: ReturnHome),
                        new BreadcrumbItem(topic?.Title ?? "Guides", OnClick: () =>
                        {
                            _activeArticleId.Value = null;
                            _selectedTopicId.Value = article.TopicId;
                        }),
                        new BreadcrumbItem(article.Title, IsCurrent: true),
                    ],
                },
                new Div
                {
                    Class = "grid grid-cols-1 2xl:grid-cols-[minmax(0,1fr)_240px] gap-6 items-start",
                    Children =
                    [
                        new Div
                        {
                            Class = "flex flex-col gap-4",
                            Children =
                            [
                                new Div
                                {
                                    Class = "flex flex-col gap-1",
                                    Children =
                                    [
                                        new Div { Class = "text-2xl font-semibold tracking-tight text-foreground", Children = [new UIText(article.Title)] },
                                        new Div { Class = "text-sm text-secondary", Children = [new UIText(article.Summary)] },
                                    ],
                                },
                                new Div { Class = "flex flex-col gap-3", Children = sectionBlocks },
                                feedbackBox,
                                new Div
                                {
                                    Class = "flex flex-col gap-2",
                                    Children =
                                    [
                                        new Span { Class = "text-xs font-semibold uppercase tracking-wider text-muted", Children = [new UIText("Related articles")] },
                                        new Div { Class = "grid grid-cols-1 sm:grid-cols-3 gap-2.5", Children = relatedNodes },
                                    ],
                                },
                            ],
                        },
                        new Div
                        {
                            Class = "flex flex-col gap-2 rounded-panel border border-border bg-surface-raised p-4",
                            Children =
                            [
                                new Span { Class = "text-xs font-semibold uppercase tracking-wider text-muted", Children = [new UIText("On this page")] },
                                new Div { Class = "flex flex-col gap-1", Children = tocNodes },
                            ],
                        },
                    ],
                },
            ],
        };
    }

    private void OpenArticle(HelpCenterEntry article)
    {
        _activeArticleId.Value = article.Id;
        _activeSectionId.Value = article.Sections.Length > 0 ? article.Sections[0].Id : null;
        _announcement.Value = "Opened article " + article.Title;
    }

    private void ReturnHome()
    {
        _activeArticleId.Value = null;
        _activeSectionId.Value = null;
        _announcement.Value = "Returned to Help Center home";
    }

    private void SubmitFeedback(string articleId, bool helpful)
    {
        var next = new Dictionary<string, bool>(_feedback.Peek(), StringComparer.Ordinal)
        {
            [articleId] = helpful,
        };
        _feedback.Value = next;
        _announcement.Value = helpful ? "Marked article as helpful" : "Marked article for improvement";
    }
}
