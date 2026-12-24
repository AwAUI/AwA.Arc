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

/// <summary>Notification hub with All/Unread/Mentions filters, Today/Earlier grouping, read toggles, and expandable detail disclosure.</summary>
public sealed partial class NotificationCenter : Component
{
    public sealed record NotificationEntry(
        string Id,
        string Title,
        string Summary,
        string Detail,
        string Actor,
        string Timestamp,
        string Group,
        bool IsMention,
        bool IsUnread,
        BlockStatusTone Tone,
        SvgDocument Icon);

    private readonly State<string> _tab = new("all");
    // Read state chosen here, by id; items not in it follow their own IsUnread.
    private readonly State<Dictionary<string, bool>> _readById = new(new Dictionary<string, bool>(StringComparer.Ordinal));
    private readonly State<string?> _expandedId = new((string?)null);
    private readonly State<string?> _announcement = new((string?)null);

    public IReadOnlyList<NotificationEntry> Items { get; set; } = DefaultItems();
    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    private static IReadOnlyList<NotificationEntry> DefaultItems() =>
    [
        new("n1", "Maya Lin mentioned you in PR #418", "Can you verify the token refresh edge case before we tag v2.4?",
            "Diff touches AuthTokenStore.cs lines 84-112. CI checks passed on linux-x64 and macOS.",
            "Maya Lin", "6m ago", "Today", true, true, BlockStatusTone.Accent, ArcIcons.AtSign),
        new("n2", "Production deploy succeeded", "awaui-api v2.4.1 rolled out across 4 regions with zero errors.",
            "Canary completed in 3m 12s. p95 latency steady at 38ms.",
            "Deploy Bot", "42m ago", "Today", false, true, BlockStatusTone.Success, ArcIcons.CircleCheck),
        new("n3", "Priya Nair mentioned you in Q3 Goals", "Updated target metric for onboarding activation to 68%.",
            "Key result KR-2 was adjusted after weekly review. Please add your confidence check-in.",
            "Priya Nair", "2h ago", "Today", true, true, BlockStatusTone.Warning, ArcIcons.Flag),
        new("n4", "Webhook delivery retried", "Endpoint billing.acme.dev recovered after 2 automatic retries.",
            "HTTP 200 returned on attempt 3. Signing header verified.",
            "Webhook Engine", "Yesterday", "Earlier", false, false, BlockStatusTone.Neutral, ArcIcons.Zap),
        new("n5", "Devon Brooks shared Design Tokens v4", "Added updated focus ring and surface elevation scales.",
            "All 14 semantic variables are aligned across light and dark themes.",
            "Devon Brooks", "2d ago", "Earlier", false, false, BlockStatusTone.Accent, ArcIcons.Palette),
    ];

    protected override Node Build()
    {
        var items = Items ?? Array.Empty<NotificationEntry>();
        var readById = _readById.Value;
        bool IsUnread(NotificationEntry i) => readById.TryGetValue(i.Id, out bool read) ? !read : i.IsUnread;
        string tab = _tab.Value;
        string? expandedId = _expandedId.Value;

        int unreadCount = items.Count(IsUnread);
        int mentionCount = items.Count(i => i.IsMention);

        var filtered = items.Where(i => tab switch
        {
            "unread" => IsUnread(i),
            "mentions" => i.IsMention,
            _ => true,
        }).ToList();

        var header = BlockParts.HeaderBar(
            "Notifications",
            unreadCount > 0
                ? unreadCount.ToString(CultureInfo.InvariantCulture) + " unread updates"
                : "All caught up",
            new ArcButton
            {
                Variant = ButtonVariant.Ghost,
                Size = ControlSize.Small,
                Disabled = unreadCount == 0,
                OnClick = _ =>
                {
                    var next = new Dictionary<string, bool>(readById, StringComparer.Ordinal);
                    foreach (var i in items) next[i.Id] = true;
                    _readById.Value = next;
                    _announcement.Value = "Marked all notifications as read";
                },
                Children = [BlockParts.Glyph(ArcIcons.CheckCheck, "size-3.5"), new UIText("Mark all read")],
            },
            ArcIcons.Bell);

        var filterBar = new Div
        {
            Class = "flex items-center gap-2 border-b border-border-subtle px-5 py-3 flex-wrap",
            Children =
            [
                BlockParts.PillButton("All", string.Equals(tab, "all", StringComparison.Ordinal), () => _tab.Value = "all", items.Count.ToString(CultureInfo.InvariantCulture)),
                BlockParts.PillButton("Unread", string.Equals(tab, "unread", StringComparison.Ordinal), () => _tab.Value = "unread", unreadCount.ToString(CultureInfo.InvariantCulture)),
                BlockParts.PillButton("Mentions", string.Equals(tab, "mentions", StringComparison.Ordinal), () => _tab.Value = "mentions", mentionCount.ToString(CultureInfo.InvariantCulture)),
            ],
        };

        var contentNodes = new NodeList();
        if (filtered.Count == 0)
        {
            contentNodes.Add(new EmptyState
            {
                Icon = ArcIcons.BellOff,
                Title = "No notifications here",
                Description = "Everything in this view has been handled.",
                Class = "py-8",
            });
        }
        else
        {
            foreach (var grp in filtered.GroupBy(i => i.Group, StringComparer.Ordinal))
            {
                contentNodes.Add(new Div
                {
                    Class = "px-5 pt-3 pb-1.5 text-[11px] font-semibold uppercase tracking-wide text-muted",
                    Children = [new UIText(grp.Key)],
                });

                foreach (var item in grp)
                {
                    bool isUnread = IsUnread(item);
                    bool isExpanded = string.Equals(expandedId, item.Id, StringComparison.Ordinal);
                    string id = item.Id;

                    var rowMain = new Div
                    {
                        Class = "flex items-start gap-3 flex-1 min-w-0",
                        Children =
                        [
                            new Div
                            {
                                Class = "relative shrink-0",
                                Children =
                                [
                                    new Avatar { Key = "av-" + id, Name = item.Actor, Size = ControlSize.Small },
                                    new Div
                                    {
                                        Class = BlockParts.Cn("absolute -right-1 -bottom-1 flex size-4 items-center justify-center rounded-pill border border-border bg-surface", BlockParts.ToneTextClass(item.Tone)),
                                        Children = [BlockParts.Glyph(item.Icon, "size-2.5")],
                                    },
                                ],
                            },
                            new Div
                            {
                                Class = "flex flex-col gap-0.5 min-w-0 flex-1",
                                Children =
                                [
                                    new Div
                                    {
                                        Class = "flex items-center gap-2 flex-wrap",
                                        Children =
                                        [
                                            new Span { Class = BlockParts.Cn("text-sm", isUnread ? "font-semibold text-foreground" : "font-medium text-secondary"), Children = [new UIText(item.Title)] },
                                            isUnread ? new Div { Class = BlockParts.Cn("size-2 rounded-pill shrink-0", BlockParts.ToneDotClass(item.Tone)) } : new Span(),
                                        ],
                                    },
                                    new Div { Class = "text-xs text-secondary leading-relaxed", Children = [new UIText(item.Summary)] },
                                    new Div { Class = "text-[11px] text-muted pt-0.5", Children = [new UIText(item.Actor + " · " + item.Timestamp)] },
                                ],
                            },
                        ],
                    };

                    var actions = new Div
                    {
                        Class = "flex items-center gap-1 shrink-0",
                        Children =
                        [
                            new ArcButton
                            {
                                Key = "read-" + id,
                                Variant = ButtonVariant.Ghost,
                                Size = ControlSize.Small,
                                OnClick = _ =>
                                {
                                    _readById.Value = new Dictionary<string, bool>(readById, StringComparer.Ordinal) { [id] = isUnread };
                                    _announcement.Value = isUnread ? "Marked read" : "Marked unread";
                                },
                                Children = [new UIText(isUnread ? "Mark read" : "Unread")],
                            },
                            new UIButton
                            {
                                Attributes =
                                {
                                    ["type"] = "button",
                                    ["aria-label"] = "Details for " + item.Title,
                                    ["aria-expanded"] = isExpanded ? "true" : "false",
                                },
                                Class = "inline-flex size-7 items-center justify-center rounded-control text-muted hover:bg-surface-muted hover:text-foreground cursor-pointer",
                                OnClick = _ => _expandedId.Value = isExpanded ? null : id,
                                Children = [BlockParts.Glyph(isExpanded ? ArcIcons.ChevronUp : ArcIcons.ChevronDown, "size-4")],
                            },
                        ],
                    };

                    var itemStack = new NodeList
                    {
                        new Div { Class = "flex items-start justify-between gap-3", Children = [rowMain, actions] },
                    };

                    if (isExpanded)
                    {
                        itemStack.Add(new Div
                        {
                            Class = "mt-2.5 ml-11 rounded-control border border-border-subtle bg-surface-muted/50 px-3.5 py-2.5 text-xs text-secondary leading-relaxed",
                            Children = [new UIText(item.Detail)],
                        });
                    }

                    contentNodes.Add(new Div
                    {
                        Class = BlockParts.Cn(
                            "arc-app-row border-b border-border-subtle px-5 py-3.5 last:border-b-0",
                            isUnread ? "bg-accent-subtle/20" : "bg-surface"),
                        Children = itemStack,
                    });
                }
            }
        }

        return BlockParts.Shell(
            "arc-block-notification-center",
            Class,
            Rest,
            [
                header,
                filterBar,
                new Div { Class = "flex flex-col", Children = contentNodes },
                new BlockAnnouncer { Message = _announcement.Value },
            ],
            "max-w-2xl w-full");
    }
}
