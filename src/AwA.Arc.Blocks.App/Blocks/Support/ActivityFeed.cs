using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using AwAUI.Svg;
using AwAUI.UI;
using ArcButton = AwA.Arc.Button;
using ArcSelect = AwA.Arc.Select;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Blocks;

/// <summary>Workspace activity stream grouped by day: kind icons, category & person filters, live/paused toggle queuing updates behind a pill.</summary>
public sealed partial class ActivityFeed : Component
{
    public sealed record ActivityEntry(
        string Id,
        string Actor,
        string Action,
        string Target,
        string Category,
        string DayGroup,
        string TimeAgo,
        SvgDocument Icon,
        BlockStatusTone Tone);

    private readonly State<List<ActivityEntry>> _entries = new(DefaultEntries());
    private readonly State<List<ActivityEntry>> _queued = new([]);
    private readonly State<string> _category = new("All");
    private readonly State<string> _person = new("All");
    private readonly State<bool> _paused = new(false);
    private int _seq = 10;

    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    private static List<ActivityEntry> DefaultEntries() =>
    [
        new("a1", "Maya Lin", "merged pull request", "PR #418 · Refresh token grace window", "Code", "Today", "8m ago", ArcIcons.GitBranch, BlockStatusTone.Success),
        new("a2", "Alex Rivera", "rotated signing key", "Production Edge Worker", "Security", "Today", "34m ago", ArcIcons.Key, BlockStatusTone.Warning),
        new("a3", "Priya Nair", "updated milestone", "Q3 Enterprise SSO launch", "Projects", "Today", "2h ago", ArcIcons.Flag, BlockStatusTone.Accent),
        new("a4", "Devon Brooks", "published design tokens", "Arc Tokens v4.2", "Design", "Yesterday", "Yesterday", ArcIcons.Palette, BlockStatusTone.Accent),
        new("a5", "Sam Okafor", "retried webhook batch", "billing.acme.dev (12 events)", "Code", "Yesterday", "Yesterday", ArcIcons.Zap, BlockStatusTone.Neutral),
    ];

    protected override Node Build()
    {
        var entries = _entries.Value;
        var queued = _queued.Value;
        string category = _category.Value;
        string person = _person.Value;
        bool paused = _paused.Value;

        var filtered = entries.Where(e =>
            (string.Equals(category, "All", StringComparison.Ordinal) || string.Equals(e.Category, category, StringComparison.Ordinal)) &&
            (string.Equals(person, "All", StringComparison.Ordinal) || string.Equals(e.Actor, person, StringComparison.Ordinal))).ToList();

        var header = BlockParts.HeaderBar(
            "Activity feed",
            paused ? "Stream paused · Incoming events queue safely" : "Live workspace stream",
            new Div
            {
                Class = "flex items-center gap-2 flex-wrap",
                Children =
                [
                    new ArcButton
                    {
                        Variant = ButtonVariant.Secondary,
                        Size = ControlSize.Small,
                        OnClick = _ => SimulateEvent(),
                        Children = [BlockParts.Glyph(ArcIcons.Plus, "size-3.5"), new UIText("Simulate event")],
                    },
                    new ArcButton
                    {
                        Variant = paused ? ButtonVariant.Primary : ButtonVariant.Ghost,
                        Size = ControlSize.Small,
                        OnClick = _ =>
                        {
                            if (paused && queued.Count > 0)
                            {
                                FlushQueued();
                            }
                            _paused.Value = !paused;
                        },
                        Children =
                        [
                            BlockParts.Glyph(paused ? ArcIcons.Play : ArcIcons.Pause, "size-3.5"),
                            new UIText(paused ? "Resume live" : "Pause live"),
                        ],
                    },
                ],
            },
            ArcIcons.Activity);

        // Category pills + person filter
        string[] categories = ["All", "Code", "Security", "Projects", "Design"];
        var catPills = new NodeList();
        foreach (string c in categories)
        {
            string cat = c;
            catPills.Add(BlockParts.PillButton(cat, string.Equals(category, cat, StringComparison.Ordinal), () => _category.Value = cat));
        }

        var people = new List<SelectOption> { new("All", "All people") };
        foreach (string actor in entries.Select(e => e.Actor).Distinct(StringComparer.Ordinal))
        {
            people.Add(new SelectOption(actor, actor));
        }

        var filterBar = new Div
        {
            Class = "flex items-center justify-between gap-3 border-b border-border-subtle bg-surface-muted/30 px-5 py-3 flex-wrap",
            Children =
            [
                new Div { Class = "flex items-center gap-1.5 flex-wrap", Children = catPills },
                new ArcSelect
                {
                    Value = person,
                    ValueChanged = v => _person.Value = v,
                    Size = ControlSize.Small,
                    Class = "w-40",
                    Options = people,
                },
            ],
        };

        var body = new NodeList { header, filterBar };

        if (queued.Count > 0)
        {
            body.Add(new Div
            {
                Class = "flex justify-center border-b border-border-subtle bg-accent-subtle/25 py-2.5",
                Children =
                [
                    new ArcButton
                    {
                        Variant = ButtonVariant.Primary,
                        Size = ControlSize.Small,
                        OnClick = _ => FlushQueued(),
                        Children =
                        [
                            BlockParts.Glyph(ArcIcons.ArrowUp, "size-3.5"),
                            new UIText(queued.Count.ToString(CultureInfo.InvariantCulture) + " new update(s) — Show now"),
                        ],
                    },
                ],
            });
        }

        var feedNodes = new NodeList();
        if (filtered.Count == 0)
        {
            feedNodes.Add(new EmptyState
            {
                Icon = ArcIcons.Activity,
                Title = "No activity matching filters",
                Description = "Clear the category or person filter to see all workspace events.",
                Class = "py-8",
            });
        }
        else
        {
            foreach (var grp in filtered.GroupBy(e => e.DayGroup, StringComparer.Ordinal))
            {
                feedNodes.Add(new Div
                {
                    Class = "px-5 pt-3.5 pb-1.5 text-[11px] font-semibold uppercase tracking-wide text-muted",
                    Children = [new UIText(grp.Key)],
                });

                foreach (var ev in grp)
                {
                    string eid = ev.Id;
                    feedNodes.Add(new Div
                    {
                        Class = "flex items-center justify-between gap-3 border-b border-border-subtle px-5 py-3 last:border-b-0 flex-wrap",
                        Children =
                        [
                            new Div
                            {
                                Class = "flex items-center gap-3 min-w-0",
                                Children =
                                [
                                    new Div
                                    {
                                        Class = "flex size-8 shrink-0 items-center justify-center rounded-control border border-border bg-surface-muted text-secondary",
                                        Children = [BlockParts.Glyph(ev.Icon, BlockParts.Cn("size-4", BlockParts.ToneTextClass(ev.Tone)))],
                                    },
                                    new Div
                                    {
                                        Class = "flex flex-col min-w-0",
                                        Children =
                                        [
                                            new Div
                                            {
                                                Class = "flex items-center gap-1.5 flex-wrap text-xs",
                                                Children =
                                                [
                                                    new Span { Class = "font-semibold text-foreground", Children = [new UIText(ev.Actor)] },
                                                    new Span { Class = "text-secondary", Children = [new UIText(ev.Action)] },
                                                    new Span { Class = "font-medium text-foreground", Children = [new UIText(ev.Target)] },
                                                ],
                                            },
                                            new Span { Class = "text-[11px] text-muted", Children = [new UIText(ev.Category + " · " + ev.TimeAgo)] },
                                        ],
                                    },
                                ],
                            },
                            new Badge { Key = "cat-" + eid, Variant = BlockParts.ToBadgeVariant(ev.Tone), Children = [new UIText(ev.Category)] },
                        ],
                    });
                }
            }
        }

        body.Add(new Div { Class = "flex flex-col", Children = feedNodes });
        body.Add(new BlockAnnouncer { Message = queued.Count > 0 ? queued.Count.ToString(CultureInfo.InvariantCulture) + " new updates queued" : null });

        return BlockParts.Shell("arc-block-activity-feed", Class, Rest, body);
    }

    private void SimulateEvent()
    {
        int id = ++_seq;
        var ev = new ActivityEntry(
            "a" + id.ToString(CultureInfo.InvariantCulture),
            id % 2 == 0 ? "Maya Lin" : "Devon Brooks",
            id % 2 == 0 ? "deployed canary build" : "commented on spec",
            id % 2 == 0 ? "v2.4.2-rc" + (id % 5).ToString(CultureInfo.InvariantCulture) : "Mobile Navigation v2",
            id % 2 == 0 ? "Code" : "Design",
            "Today",
            "Just now",
            id % 2 == 0 ? ArcIcons.Zap : ArcIcons.MessageSquare,
            BlockStatusTone.Success);

        if (_paused.Value)
        {
            var nextQ = new List<ActivityEntry>(_queued.Value.Count + 1) { ev };
            nextQ.AddRange(_queued.Value);
            _queued.Value = nextQ;
        }
        else
        {
            var next = new List<ActivityEntry>(_entries.Value.Count + 1) { ev };
            next.AddRange(_entries.Value);
            _entries.Value = next;
        }
    }

    private void FlushQueued()
    {
        if (_queued.Value.Count == 0) return;
        var next = new List<ActivityEntry>(_queued.Value.Count + _entries.Value.Count);
        next.AddRange(_queued.Value);
        next.AddRange(_entries.Value);
        _entries.Value = next;
        _queued.Value = [];
    }
}
