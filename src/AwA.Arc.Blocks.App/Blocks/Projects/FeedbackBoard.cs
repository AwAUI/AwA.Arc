using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using AwAUI.UI;
using ArcButton = AwA.Arc.Button;
using ArcInput = AwA.Arc.Input;
using ArcSelect = AwA.Arc.Select;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Blocks;

/// <summary>Public feature request board: status filters, Top/Newest/Trending sort, upvote toggles, detail with CommentThread, and Suggest form.</summary>
public sealed partial class FeedbackBoard : Component
{
    public sealed record FeedbackItem(
        string Id,
        string Title,
        string Description,
        string Status,
        string Author,
        int Votes,
        int DaysAgo,
        int TrendScore,
        List<CommentItem> Comments);

    private readonly State<List<FeedbackItem>> _items = new(DefaultItems());
    private readonly State<HashSet<string>> _upvoted = new(new HashSet<string>(["fb1"], StringComparer.Ordinal));
    private readonly State<string> _statusFilter = new("All");
    private readonly State<string> _sort = new("top");
    private readonly State<string?> _selectedId = new("fb1");
    private readonly State<bool> _suggesting = new(false);
    private readonly State<string> _newTitle = new("");
    private readonly State<string> _newDesc = new("");
    private readonly State<string?> _proposalError = new((string?)null);
    private int _seq = 5;

    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    private static List<FeedbackItem> DefaultItems() =>
    [
        new("fb1", "Native SAML 2.0 & SCIM directory sync", "Allow enterprise IT admins to provision teams automatically from Okta and Entra ID.", "In Progress", "Elena Vance", 84, 3, 96,
            [new("c1", "Maya Lin", "2h ago", "SCIM group mapping is live in staging — targeting v2.5 release.")]),
        new("fb2", "Webhook delivery replay by date range", "Replay all failed deliveries across a custom time window with one click.", "Planned", "Sam Okafor", 61, 7, 88,
            [new("c2", "Priya Nair", "1d ago", "Scoped for next sprint alongside webhook filtering.")]),
        new("fb3", "Custom light/dark theme token export", "Download CSS and JSON token palettes directly from workspace appearance settings.", "Shipped", "Devon Brooks", 112, 14, 72,
            [new("c3", "Claire Zhou", "4d ago", "Shipped in v2.4! Find it under Settings -> Appearance.")]),
        new("fb4", "Keyboard shortcut cheat sheet overlay", "Press ? anywhere in the workspace to view and search available hotkeys.", "Planned", "Alex Rivera", 39, 1, 91,
            []),
    ];

    protected override Node Build()
    {
        var items = _items.Value;
        var upvoted = _upvoted.Value;
        string statusFilter = _statusFilter.Value;
        string sort = _sort.Value;

        var filtered = items
            .Where(i => string.Equals(statusFilter, "All", StringComparison.Ordinal) || string.Equals(i.Status, statusFilter, StringComparison.Ordinal))
            .ToList();

        if (string.Equals(sort, "newest", StringComparison.Ordinal))
        {
            filtered = filtered.OrderBy(a => a.DaysAgo).ThenBy(a => a.Id, StringComparer.Ordinal).ToList();
        }
        else if (string.Equals(sort, "trending", StringComparison.Ordinal))
        {
            filtered = filtered.OrderByDescending(a => a.TrendScore).ThenBy(a => a.Id, StringComparer.Ordinal).ToList();
        }
        else
        {
            filtered = filtered.OrderByDescending(a => a.Votes).ThenBy(a => a.Id, StringComparer.Ordinal).ToList();
        }

        var selected = filtered.FirstOrDefault(i => string.Equals(i.Id, _selectedId.Value, StringComparison.Ordinal))
            ?? filtered.FirstOrDefault();

        var header = BlockParts.HeaderBar(
            "Feature requests",
            "Vote on roadmap priorities or propose an improvement",
            new ArcButton
            {
                Variant = _suggesting.Value ? ButtonVariant.Secondary : ButtonVariant.Primary,
                Size = ControlSize.Small,
                OnClick = _ => _suggesting.Value = !_suggesting.Value,
                Children = [BlockParts.Glyph(_suggesting.Value ? ArcIcons.X : ArcIcons.Plus, "size-3.5"), new UIText(_suggesting.Value ? "Close" : "Suggest feature")],
            },
            ArcIcons.Lightbulb);

        var body = new NodeList { header };

        if (_suggesting.Value)
        {
            body.Add(new Div
            {
                Class = "flex flex-col gap-3 border-b border-border-subtle bg-surface-muted/40 p-5",
                Children =
                [
                    AppBlockHelpers.FieldLabel("Feature title", new ArcInput
                    {
                        Value = _newTitle.Value,
                        ValueChanged = v => { _newTitle.Value = v; _proposalError.Value = null; },
                        OnSubmit = _ => AddProposal(),
                        Invalid = !string.IsNullOrEmpty(_proposalError.Value),
                        Placeholder = "Short, descriptive proposal...",
                        Size = ControlSize.Small,
                    }, error: _proposalError.Value),
                    AppBlockHelpers.FieldLabel("Details", new ArcInput
                    {
                        Value = _newDesc.Value,
                        ValueChanged = v => _newDesc.Value = v,
                        Placeholder = "What workflow does this unblock?",
                        Size = ControlSize.Small,
                    }),
                    new Div
                    {
                        Class = "flex justify-end",
                        Children =
                        [
                            new ArcButton
                            {
                                Variant = ButtonVariant.Primary,
                                Size = ControlSize.Small,
                                OnClick = _ => AddProposal(),
                                Children = [new UIText("Submit proposal")],
                            },
                        ],
                    },
                ],
            });
        }

        // Filter & Sort bar
        string[] statuses = ["All", "Planned", "In Progress", "Shipped"];
        var pills = new NodeList();
        foreach (string s in statuses)
        {
            string st = s;
            int cnt = string.Equals(st, "All", StringComparison.Ordinal) ? items.Count : items.Count(i => string.Equals(i.Status, st, StringComparison.Ordinal));
            pills.Add(BlockParts.PillButton(st, string.Equals(statusFilter, st, StringComparison.Ordinal), () => _statusFilter.Value = st, cnt.ToString(CultureInfo.InvariantCulture)));
        }

        body.Add(new Div
        {
            Class = "flex items-center justify-between gap-3 border-b border-border-subtle bg-surface-muted/30 px-5 py-3 flex-wrap",
            Children =
            [
                new Div { Class = "flex items-center gap-1.5 flex-wrap", Children = pills },
                new ArcSelect
                {
                    Value = sort,
                    ValueChanged = v => _sort.Value = v,
                    Size = ControlSize.Small,
                    Class = "w-36",
                    Options = [new("top", "Top voted"), new("trending", "Trending"), new("newest", "Newest")],
                },
            ],
        });

        // Request list + Detail with comments
        var listCol = new NodeList();
        foreach (var item in filtered)
        {
            string fid = item.Id;
            bool voted = upvoted.Contains(fid);
            bool isSel = selected is not null && string.Equals(selected.Id, fid, StringComparison.Ordinal);

            var voteBtn = new UIButton
            {
                Class = BlockParts.Cn(
                    "flex w-14 shrink-0 flex-col items-center justify-center gap-0.5 rounded-control border py-2 text-xs font-semibold cursor-pointer",
                    voted ? "border-accent bg-accent-subtle text-accent" : "border-border bg-surface text-secondary hover:border-border-strong"),
                OnClick = e =>
                {
                    // Prevent upvote click from bubbling into row selection.
                    e.StopPropagation();
                    ToggleVote(fid);
                },
                Children =
                [
                    BlockParts.Glyph(ArcIcons.ChevronUp, "size-3.5"),
                    new AnimatedCounter { Key = "v-" + fid, Value = item.Votes },
                ],
            };
            voteBtn.Attributes["type"] = "button";
            voteBtn.Attributes["aria-pressed"] = voted ? "true" : "false";
            voteBtn.Attributes["aria-label"] = (voted ? "Remove vote for " : "Upvote ") + item.Title;

            listCol.Add(new Div
            {
                Class = BlockParts.Cn(
                    "arc-app-row flex items-start gap-3 rounded-panel border p-3.5 cursor-pointer",
                    isSel ? "border-accent bg-accent-subtle/20" : "border-border bg-surface-raised hover:border-border-strong"),
                OnClick = _ => _selectedId.Value = fid,
                Children =
                [
                    voteBtn,
                    new Div
                    {
                        Class = "flex flex-col gap-1 min-w-0 flex-1",
                        Children =
                        [
                            new Div
                            {
                                Class = "flex items-center justify-between gap-2 flex-wrap",
                                Children =
                                [
                                    new Span { Class = "text-sm font-semibold text-foreground", Children = [new UIText(item.Title)] },
                                    new Badge { Key = "st-" + fid, Variant = StatusVariant(item.Status), Children = [new UIText(item.Status)] },
                                ],
                            },
                            new Span { Class = "text-xs text-secondary leading-relaxed", Children = [new UIText(item.Description)] },
                            new Span { Class = "text-[11px] text-muted", Children = [new UIText("By " + item.Author + " · " + item.Comments.Count.ToString(CultureInfo.InvariantCulture) + " comment(s)")] },
                        ],
                    },
                ],
            });
        }

        Node detailCol = selected is null
            ? new Div { Class = "rounded-panel border border-dashed border-border p-6 text-xs text-muted text-center", Children = [new UIText("Select a request to view discussion.")] }
            : new Div
            {
                Class = "flex flex-col gap-3 rounded-panel border border-border bg-surface-raised p-4",
                Children =
                [
                    new Div
                    {
                        Class = "flex items-center justify-between gap-2",
                        Children =
                        [
                            new Badge { Variant = StatusVariant(selected.Status), ShowDot = true, Children = [new UIText(selected.Status)] },
                            new Span { Class = "text-xs text-muted tabular-nums", Children = [new UIText(selected.Votes.ToString(CultureInfo.InvariantCulture) + " votes")] },
                        ],
                    },
                    new Div { Class = "text-sm font-semibold text-foreground", Children = [new UIText(selected.Title)] },
                    new Div { Class = "text-xs text-secondary leading-relaxed", Children = [new UIText(selected.Description)] },
                    new Div { Class = "border-t border-border-subtle pt-3 text-[11px] font-semibold uppercase tracking-wide text-muted", Children = [new UIText("Discussion")] },
                    new CommentThread
                    {
                        Key = "ct-" + selected.Id,
                        Comments = selected.Comments,
                        OnReply = (_, replyText) => AddReply(selected.Id, replyText),
                    },
                ],
            };

        body.Add(new Div
        {
            Class = "grid grid-cols-1 lg:grid-cols-5 gap-4 p-5",
            Children =
            [
                new Div { Class = "lg:col-span-3 flex flex-col gap-2.5", Children = listCol },
                new Div { Class = "lg:col-span-2", Children = [detailCol] },
            ],
        });

        return BlockParts.Shell("arc-block-feedback-board", Class, Rest, body);
    }

    private static BadgeVariant StatusVariant(string status) => status switch
    {
        "Shipped" => BadgeVariant.Success,
        "In Progress" => BadgeVariant.Secondary,
        _ => BadgeVariant.Default,
    };

    private void ToggleVote(string fid)
    {
        var nextSet = new HashSet<string>(_upvoted.Value, StringComparer.Ordinal);
        bool added = nextSet.Add(fid);
        if (!added) nextSet.Remove(fid);
        _upvoted.Value = nextSet;
        _items.Value = _items.Value.Select(i => string.Equals(i.Id, fid, StringComparison.Ordinal) ? i with { Votes = i.Votes + (added ? 1 : -1) } : i).ToList();
    }

    private void AddProposal()
    {
        string title = _newTitle.Value.Trim();
        if (string.IsNullOrEmpty(title))
        {
            _proposalError.Value = "Enter a feature title before submitting.";
            return;
        }
        _proposalError.Value = null;
        int id = ++_seq;
        string fid = "fb" + id.ToString(CultureInfo.InvariantCulture);
        var entry = new FeedbackItem(fid, title, string.IsNullOrWhiteSpace(_newDesc.Value) ? "Community submitted proposal." : _newDesc.Value.Trim(), "Planned", "You", 1, 0, 99, []);
        var next = new List<FeedbackItem>(_items.Value.Count + 1) { entry };
        next.AddRange(_items.Value);
        _items.Value = next;
        var nextVoted = new HashSet<string>(_upvoted.Value, StringComparer.Ordinal) { fid };
        _upvoted.Value = nextVoted;
        _selectedId.Value = fid;
        _newTitle.Value = "";
        _newDesc.Value = "";
        _suggesting.Value = false;
    }

    private void AddReply(string fid, string text)
    {
        if (string.IsNullOrWhiteSpace(text)) return;
        _items.Value = _items.Value.Select(i =>
        {
            if (!string.Equals(i.Id, fid, StringComparison.Ordinal)) return i;
            var nextComments = new List<CommentItem>(i.Comments)
            {
                new("c" + (++_seq).ToString(CultureInfo.InvariantCulture), "You", "Just now", text.Trim()),
            };
            return i with { Comments = nextComments };
        }).ToList();
    }
}
