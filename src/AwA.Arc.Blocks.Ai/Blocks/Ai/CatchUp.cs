using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using AwAUI.UI;
using ArcButton = AwA.Arc.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Blocks;

/// <summary>While-you-were-away workspace digest with executive recap, group filters, per-item read toggles, and Mark all read control.</summary>
public sealed partial class CatchUp : Component
{
    private sealed record DigestItem(string Id, string Group, string Author, string Channel, string TimeAgo, string Summary);

    private static readonly DigestItem[] s_items =
    [
        new("cu-1", "Decisions", "Maya Lin", "#design-systems", "18m ago", "Approved semantic border-subtle token contrast bump for dark mode across all block shells."),
        new("cu-2", "Mentions", "Devon Park", "#release-4-18", "42m ago", "@you — Can you sign off on the zero-warning AOT check for AwA.Arc.Blocks.Ai before 5 PM?"),
        new("cu-3", "Highlights", "Release Copilot", "#deployments", "1h ago", "Staging canary completed 2 hours with p95 latency down 14% after Tailwind stylesheet pre-compilation."),
        new("cu-4", "Decisions", "Sora Sato", "#product-ai", "2h ago", "Locked default reasoning effort to Medium for Claude Sonnet 4.5 and GPT-5.2 across chat blocks."),
        new("cu-5", "Mentions", "Elena Rostova", "#enterprise-deals", "3h ago", "@you — Northwind Labs requested the EU-Central residency addendum ahead of Friday's renewal."),
    ];

    private readonly State<string> _group = new("All");
    private readonly State<int> _revision = new(0);
    private readonly State<string> _announcement = new("");
    private readonly HashSet<string> _readIds = new(StringComparer.Ordinal) { "cu-3" };

    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override Node Build()
    {
        _ = _revision.Value;
        string group = _group.Value;

        int unreadCount = s_items.Count(i => !_readIds.Contains(i.Id));
        var filtered = s_items.Where(i => group == "All" || i.Group == group).ToArray();

        var filters = new NodeList();
        foreach (var g in new[] { "All", "Highlights", "Mentions", "Decisions" })
        {
            string grp = g;
            int cnt = grp == "All" ? s_items.Length : s_items.Count(i => i.Group == grp);
            filters.Add(BlockParts.PillButton(grp, group == grp, () => _group.Value = grp, cnt.ToString(CultureInfo.InvariantCulture)));
        }

        var rows = new NodeList();
        foreach (var item in filtered)
        {
            var it = item;
            bool read = _readIds.Contains(it.Id);
            var badgeVar = it.Group switch
            {
                "Decisions" => BadgeVariant.Success,
                "Mentions" => BadgeVariant.Warning,
                _ => BadgeVariant.Secondary,
            };

            rows.Add(new Div
            {
                Class = BlockParts.Cn(
                    "arc-ai-card flex items-start justify-between gap-3 rounded-panel border p-3.5",
                    read ? "border-border-subtle bg-surface opacity-75" : "border-border bg-surface-raised"),
                Children =
                [
                    new Div
                    {
                        Class = "flex items-start gap-3 min-w-0",
                        Children =
                        [
                            new Avatar { Key = it.Id + "-av", Name = it.Author, Initials = BlockParts.InitialsOf(it.Author), Size = ControlSize.Small },
                            new Div
                            {
                                Class = "flex flex-col gap-1 min-w-0",
                                Children =
                                [
                                    new Div
                                    {
                                        Class = "flex items-center gap-2 flex-wrap",
                                        Children =
                                        [
                                            new Span { Class = "text-xs font-semibold text-foreground", Children = [new UIText(it.Author)] },
                                            new Span { Class = "text-[11px] font-mono text-muted", Children = [new UIText(it.Channel)] },
                                            new Span { Class = "text-[11px] text-muted", Children = [new UIText("· " + it.TimeAgo)] },
                                            new Badge { Key = it.Id + "-grp", Variant = badgeVar, Children = [new UIText(it.Group)] },
                                        ],
                                    },
                                    new Div { Class = "text-xs text-secondary leading-relaxed", Children = [new UIText(it.Summary)] },
                                ],
                            },
                        ],
                    },
                    new ArcButton
                    {
                        Key = it.Id + "-read",
                        Variant = ButtonVariant.Ghost,
                        Size = ControlSize.Small,
                        OnClick = _ =>
                        {
                            if (!_readIds.Add(it.Id)) _readIds.Remove(it.Id);
                            _announcement.Value = read ? "Marked item unread." : "Marked item read.";
                            _revision.Value = _revision.Peek() + 1;
                        },
                        Children = [BlockParts.Glyph(read ? ArcIcons.CheckCheck : ArcIcons.Check, "size-3.5 mr-1"), new UIText(read ? "Read" : "Mark read")],
                    },
                ],
            });
        }

        return BlockParts.Shell(
            "arc-block-catch-up",
            Class,
            Rest,
            [
                BlockParts.HeaderBar(
                    "Catch up",
                    "While you were away (last 4 hours) · Synthesized from 38 messages across 5 channels.",
                    new ArcButton
                    {
                        Variant = ButtonVariant.Secondary,
                        Size = ControlSize.Small,
                        Disabled = unreadCount == 0,
                        OnClick = _ =>
                        {
                            foreach (var i in s_items) _readIds.Add(i.Id);
                            _announcement.Value = "Marked all digest items read.";
                            _revision.Value = _revision.Peek() + 1;
                        },
                        Children = [BlockParts.Glyph(ArcIcons.CheckCheck, "size-3.5 mr-1"), new UIText(unreadCount == 0 ? "All caught up" : $"Mark all read ({unreadCount})")],
                    },
                    ArcIcons.Inbox),
                new Div
                {
                    Class = "flex flex-col gap-4 p-5",
                    Children =
                    [
                        new Div
                        {
                            Class = "flex items-start gap-2.5 rounded-panel border border-accent/30 bg-accent-subtle/20 px-4 py-3 text-xs text-foreground leading-relaxed",
                            Children =
                            [
                                BlockParts.Glyph(ArcIcons.Sparkles, "size-4 text-accent shrink-0 mt-0.5"),
                                new UIText("Executive recap: Staging canary latency improved 14%, dark-mode border contrast was approved, and two direct @mentions await your sign-off before 5 PM."),
                            ],
                        },
                        new Div { Class = "flex items-center gap-1.5 flex-wrap", Children = filters },
                        new Div { Class = "flex flex-col gap-2", Children = rows },
                    ],
                },
                new BlockAnnouncer { Message = _announcement.Value },
            ]);
    }
}
