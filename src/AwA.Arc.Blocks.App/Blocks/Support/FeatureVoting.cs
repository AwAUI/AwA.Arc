using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using AwAUI.UI;
using ArcButton = AwA.Arc.Button;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Blocks;

/// <summary>Compact feature poll card: selectable proposals with rolling vote counts & share bars, Submit vote transitioning to results state.</summary>
public sealed partial class FeatureVoting : Component
{
    public sealed record ProposalOption(string Id, string Title, string Subtitle, int BaseVotes);

    private readonly State<string?> _selectedId = new("opt1");
    private readonly State<bool> _submitted = new(false);

    public string PollTitle { get; set; } = "What should we ship next?";
    public string PollSubtitle { get; set; } = "Cast your vote to help prioritize Q3 engineering work.";
    public IReadOnlyList<ProposalOption> Options { get; set; } = DefaultOptions();
    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    private static IReadOnlyList<ProposalOption> DefaultOptions() =>
    [
        new("opt1", "Offline sync & conflict resolver", "Keep editing while disconnected with automatic CRDT merges", 148),
        new("opt2", "Visual workflow debugger", "Step through webhook and agent runs frame by frame", 112),
        new("opt3", "Custom role templates", "Save and share RBAC presets across workspaces", 74),
        new("opt4", "Scheduled PDF reports", "Deliver weekly KPI snapshots straight to Slack and email", 56),
    ];

    protected override Node Build()
    {
        var opts = Options ?? Array.Empty<ProposalOption>();
        string? selected = _selectedId.Value;
        bool submitted = _submitted.Value;

        int totalVotes = opts.Sum(o => o.BaseVotes + (string.Equals(o.Id, selected, StringComparison.Ordinal) ? 1 : 0));
        totalVotes = Math.Max(1, totalVotes);

        var header = BlockParts.HeaderBar(
            submitted ? "Thanks for voting!" : PollTitle,
            submitted ? "Live community tally (" + totalVotes.ToString(CultureInfo.InvariantCulture) + " votes)" : PollSubtitle,
            new Badge { Variant = submitted ? BadgeVariant.Success : BadgeVariant.Secondary, Children = [new UIText(totalVotes.ToString(CultureInfo.InvariantCulture) + " votes")] },
            ArcIcons.ThumbsUp);

        var optionNodes = new NodeList();
        foreach (var opt in opts)
        {
            string oid = opt.Id;
            bool isSel = string.Equals(oid, selected, StringComparison.Ordinal);
            int votes = opt.BaseVotes + (isSel ? 1 : 0);
            double share = votes / (double)totalVotes;
            int pct = (int)Math.Round(share * 100.0, MidpointRounding.AwayFromZero);

            var btn = new UIButton
            {
                Class = BlockParts.Cn(
                    "arc-app-row flex w-full flex-col gap-2 rounded-panel border p-3.5 text-left cursor-pointer outline-none",
                    isSel ? "border-accent bg-accent-subtle/25" : "border-border bg-surface-raised hover:border-border-strong"),
                OnClick = _ =>
                {
                    if (!submitted) _selectedId.Value = oid;
                },
                Children =
                [
                    new Div
                    {
                        Class = "flex items-start justify-between gap-2",
                        Children =
                        [
                            new Div
                            {
                                Class = "flex flex-col gap-0.5 min-w-0",
                                Children =
                                [
                                    new Span { Class = "text-sm font-semibold text-foreground", Children = [new UIText(opt.Title)] },
                                    new Span { Class = "text-xs text-secondary", Children = [new UIText(opt.Subtitle)] },
                                ],
                            },
                            new Div
                            {
                                Class = "flex items-center gap-1.5 shrink-0 text-xs font-semibold tabular-nums text-foreground",
                                Children =
                                [
                                    new AnimatedCounter { Key = "vc-" + oid, Value = votes },
                                    new Span { Class = "text-muted font-normal", Children = [new UIText("(" + pct.ToString(CultureInfo.InvariantCulture) + "%)")] },
                                ],
                            },
                        ],
                    },
                    BlockParts.ProgressBar(share, isSel ? "bg-accent" : "bg-foreground/30", "h-1.5"),
                ],
            };
            btn.Attributes["type"] = "button";
            btn.Attributes["aria-pressed"] = isSel ? "true" : "false";
            optionNodes.Add(btn);
        }

        var footer = new Div
        {
            Class = "flex items-center justify-between gap-2 border-t border-border-subtle bg-surface-muted/30 px-5 py-3.5",
            Children = submitted
                ? new NodeList
                {
                    new Span { Class = "text-xs text-success font-medium", Children = [new UIText("Your vote has been recorded.")] },
                    new ArcButton
                    {
                        Variant = ButtonVariant.Ghost,
                        Size = ControlSize.Small,
                        OnClick = _ => _submitted.Value = false,
                        Children = [new UIText("Change vote")],
                    },
                }
                : new NodeList
                {
                    new Span { Class = "text-xs text-muted", Children = [new UIText("Select an option above")] },
                    new ArcButton
                    {
                        Variant = ButtonVariant.Primary,
                        Size = ControlSize.Small,
                        Disabled = string.IsNullOrEmpty(selected),
                        OnClick = _ => _submitted.Value = true,
                        Children = [BlockParts.Glyph(ArcIcons.Check, "size-3.5"), new UIText("Submit vote")],
                    },
                },
        };

        return BlockParts.Shell(
            "arc-block-feature-voting",
            Class,
            Rest,
            [
                header,
                new Div { Class = "flex flex-col gap-2.5 p-5", Children = optionNodes },
                footer,
                new BlockAnnouncer { Message = submitted ? "Vote submitted" : null },
            ],
            "max-w-lg w-full");
    }
}
