using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using AwAUI.UI;
using ArcButton = AwA.Arc.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Blocks;

/// <summary>Sprint card displayed inside <see cref="ProjectBoard"/>.</summary>
public sealed record SprintWorkItem(
    string Id,
    string Key,
    string Title,
    string Assignee,
    int StageIndex,
    int Points,
    bool IsMine);

/// <summary>
/// Compact sprint board screen with a live sprint progress header bar, team <see cref="AvatarGroup"/>,
/// All work / My work scope switch, and stage columns with forward/backward arrow step buttons.
/// </summary>
public sealed partial class ProjectBoard : Component
{
    private static readonly string[] Stages = ["To Do", "Active", "In Review", "Shipped"];

    private static readonly SegmentedOption[] ScopeOptions =
    [
        new("all", "All work"),
        new("mine", "My work"),
    ];

    private readonly State<List<SprintWorkItem>> _items = new(CreateDefaultItems);
    private readonly State<string> _scope = new("all");
    private readonly State<string> _announcement = new("");

    public string SprintName { get; set; } = "Sprint 24 · Arc Blocks";
    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override Node Build()
    {
        var allItems = _items.Value;
        bool mineOnly = string.Equals(_scope.Value, "mine", StringComparison.Ordinal);
        var visible = mineOnly ? allItems.Where(i => i.IsMine).ToList() : allItems;

        int totalPoints = allItems.Sum(i => i.Points);
        int shippedPoints = allItems.Where(i => i.StageIndex == Stages.Length - 1).Sum(i => i.Points);
        int shippedCount = allItems.Count(i => i.StageIndex == Stages.Length - 1);
        double pct = totalPoints > 0 ? shippedPoints / (double)totalPoints * 100.0 : 0.0;

        var actions = new Div
        {
            Class = "flex items-center gap-3 flex-wrap",
            Children =
            [
                new AvatarGroup
                {
                    Max = 4,
                    Size = ControlSize.Small,
                    Children =
                    [
                        new Avatar { Name = "Nadia Chen", Status = PresenceStatus.Online },
                        new Avatar { Name = "Devon Brooks", Status = PresenceStatus.Online },
                        new Avatar { Name = "Sora Takahashi", Status = PresenceStatus.Away },
                        new Avatar { Name = "Liam Patel", Status = PresenceStatus.Online },
                    ],
                },
                new SegmentedControl
                {
                    Options = ScopeOptions,
                    Value = _scope.Value,
                    ValueChanged = v =>
                    {
                        _scope.Value = v;
                        _announcement.Value = string.Equals(v, "mine", StringComparison.Ordinal) ? "Showing only your sprint items" : "Showing all sprint items";
                    },
                    Size = ControlSize.Small,
                },
            ],
        };

        var toolbar = new Div
        {
            Class = "flex w-full items-center justify-between gap-4 flex-wrap",
            Children =
            [
                new Div
                {
                    Class = "flex flex-1 min-w-[240px] flex-col gap-1.5",
                    Children =
                    [
                        new Div
                        {
                            Class = "flex items-center justify-between text-xs",
                            Children =
                            [
                                new Span { Class = "font-semibold text-foreground", Children = [new UIText("Sprint progress")] },
                                new Span
                                {
                                    Class = "text-secondary tabular-nums",
                                    Children = [new UIText(shippedCount.ToString(CultureInfo.InvariantCulture) + "/" + allItems.Count.ToString(CultureInfo.InvariantCulture) + " shipped · " + shippedPoints.ToString(CultureInfo.InvariantCulture) + "/" + totalPoints.ToString(CultureInfo.InvariantCulture) + " pts (" + ((int)Math.Round(pct)).ToString(CultureInfo.InvariantCulture) + "%)")],
                                },
                            ],
                        },
                        new Progress
                        {
                            Value = pct,
                            Max = 100,
                            Tone = pct >= 80 ? ProgressTone.Success : ProgressTone.Accent,
                            Size = ControlSize.Small,
                        },
                    ],
                },
                new Badge
                {
                    Variant = BadgeVariant.Default,
                    Children = [new UIText("4 days left")],
                },
            ],
        };

        var cols = new NodeList();
        for (int s = 0; s < Stages.Length; s++)
        {
            var stageItems = visible.Where(i => i.StageIndex == s).ToList();
            var cards = new NodeList();
            for (int idx = 0; idx < stageItems.Count; idx++)
            {
                cards.Add(BuildSprintCard(stageItems[idx]));
            }

            if (stageItems.Count == 0)
            {
                cards.Add(new Div
                {
                    Class = "rounded-control border border-dashed border-border-subtle py-6 text-center text-[11px] text-muted",
                    Children = [new UIText("No items")],
                });
            }

            cols.Add(new Div
            {
                Class = "flex flex-col gap-2.5 rounded-panel border border-border bg-surface-muted/25 p-3",
                Children =
                [
                    new Div
                    {
                        Class = "flex items-center justify-between gap-2",
                        Children =
                        [
                            new Span { Class = "text-xs font-semibold uppercase tracking-wider text-foreground", Children = [new UIText(Stages[s])] },
                            new Badge
                            {
                                Variant = s == Stages.Length - 1 ? BadgeVariant.Success : BadgeVariant.Default,
                                Children = [new UIText(stageItems.Count.ToString(CultureInfo.InvariantCulture))],
                            },
                        ],
                    },
                    new Div { Class = "flex flex-col gap-2", Children = cards },
                ],
            });
        }

        var shell = new ScreenShell
        {
            Title = SprintName,
            Subtitle = "Step cards forward or backward across sprint stages",
            Icon = ArcIcons.ListChecks,
            Actions = actions,
            Toolbar = toolbar,
            Children =
            [
                new Div { Class = "grid grid-cols-1 md:grid-cols-2 xl:grid-cols-4 gap-3 items-start", Children = cols },
            ],
        };

        var root = new Div
        {
            Children =
            [
                shell,
                new BlockAnnouncer { Message = _announcement.Value },
            ],
        };

        return BlockParts.Style(root, "arc-screen-project-board", "w-full", Class, Rest);
    }

    private Div BuildSprintCard(SprintWorkItem item)
    {
        string id = item.Id;
        return new Div
        {
            Class = "arc-screen-tile flex flex-col gap-2 rounded-control border border-border bg-surface p-3 hover:border-border-strong",
            Children =
            [
                new Div
                {
                    Class = "flex items-center justify-between gap-2",
                    Children =
                    [
                        new Span { Class = "text-[11px] font-semibold text-muted tabular-nums", Children = [new UIText(item.Key)] },
                        new Badge
                        {
                            Variant = item.IsMine ? BadgeVariant.Secondary : BadgeVariant.Default,
                            Children = [new UIText(item.Points.ToString(CultureInfo.InvariantCulture) + " pts")],
                        },
                    ],
                },
                new Div { Class = "text-xs font-semibold text-foreground leading-snug", Children = [new UIText(item.Title)] },
                new Div
                {
                    Class = "flex items-center justify-between gap-2 pt-1",
                    Children =
                    [
                        new Div
                        {
                            Class = "flex items-center gap-1.5 min-w-0",
                            Children =
                            [
                                new Avatar { Name = item.Assignee, Size = ControlSize.Small },
                                new Span { Class = "text-[11px] text-secondary truncate", Children = [new UIText(item.Assignee)] },
                            ],
                        },
                        new Div
                        {
                            Class = "flex items-center gap-1 shrink-0",
                            Children =
                            [
                                new ArcButton
                                {
                                    Variant = ButtonVariant.Secondary,
                                    Size = ControlSize.Small,
                                    Disabled = item.StageIndex <= 0,
                                    OnClick = _ => StepItem(id, -1),
                                    Children = [BlockParts.Glyph(ArcIcons.ArrowLeft, "size-3")],
                                },
                                new ArcButton
                                {
                                    Variant = ButtonVariant.Secondary,
                                    Size = ControlSize.Small,
                                    Disabled = item.StageIndex >= Stages.Length - 1,
                                    OnClick = _ => StepItem(id, 1),
                                    Children = [BlockParts.Glyph(ArcIcons.ArrowRight, "size-3")],
                                },
                            ],
                        },
                    ],
                },
            ],
        };
    }

    private void StepItem(string id, int delta)
    {
        string? movedStage = null;
        string? movedKey = null;
        _items.Value = _items.Peek().Select(i =>
        {
            if (!string.Equals(i.Id, id, StringComparison.Ordinal)) return i;
            int nextStage = Math.Clamp(i.StageIndex + delta, 0, Stages.Length - 1);
            movedStage = Stages[nextStage];
            movedKey = i.Key;
            return i with { StageIndex = nextStage };
        }).ToList();

        if (movedStage is not null && movedKey is not null)
        {
            _announcement.Value = "Moved " + movedKey + " to " + movedStage;
        }
    }

    private static List<SprintWorkItem> CreateDefaultItems() =>
    [
        new("sp-1", "ARC-401", "Publish Blocks.Screens package metadata", "Nadia Chen", 0, 3, true),
        new("sp-2", "ARC-402", "Add free-gap quick-block action", "Nadia Chen", 1, 5, true),
        new("sp-3", "ARC-403", "Candlestick zoom & hover crosshair", "Devon Brooks", 1, 8, false),
        new("sp-4", "ARC-404", "Invoice tax & discount live preview", "Sora Takahashi", 2, 5, false),
        new("sp-5", "ARC-405", "Inbox triage undo snackbar", "Nadia Chen", 2, 3, true),
        new("sp-6", "ARC-406", "ScreenShell shared responsive chrome", "Liam Patel", 3, 5, false),
        new("sp-7", "ARC-407", "TeamDirectory email copy button", "Nadia Chen", 3, 2, true),
    ];
}
