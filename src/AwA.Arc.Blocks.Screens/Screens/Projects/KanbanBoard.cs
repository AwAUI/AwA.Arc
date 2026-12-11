using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using AwAUI.UI;
using ArcButton = AwA.Arc.Button;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Blocks;

/// <summary>Kanban card rendered in <see cref="KanbanBoard"/>.</summary>
public sealed record KanbanCardItem(
    string Id,
    string ColumnId,
    string Title,
    string Assignee,
    string Priority,
    string Tag,
    string Description);

/// <summary>
/// Multi-column team Kanban board (Backlog, In Progress, Review, Done) with live WIP limit indicators,
/// assignee swimlane filter pills, left/right card move actions, quick-add card form, and a slide-in card details inspector.
/// </summary>
public sealed partial class KanbanBoard : Component
{
    private static readonly (string Id, string Title, int? WipLimit)[] Columns =
    [
        ("backlog", "Backlog", null),
        ("in-progress", "In Progress", 3),
        ("review", "Review", 2),
        ("done", "Done", null),
    ];

    private static readonly string[] Assignees = ["All", "Nadia Chen", "Devon Brooks", "Sora Takahashi", "Liam Patel"];

    private static readonly SelectOption[] ColumnOptions =
        Columns.Select(c => new SelectOption(c.Id, c.Title)).ToArray();

    private readonly State<List<KanbanCardItem>> _cards = new(CreateDefaultCards);
    private readonly State<string> _assigneeFilter = new("All");
    private readonly State<string?> _inspectedCardId = new("kb-3");
    private readonly State<string> _newCardTitle = new("");
    private readonly State<string> _newCardColumn = new("backlog");
    private readonly State<string> _announcement = new("");

    public string Title { get; set; } = "Kanban board";
    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override Node Build()
    {
        var cards = _cards.Value;
        string filter = _assigneeFilter.Value;
        var visibleCards = string.Equals(filter, "All", StringComparison.Ordinal)
            ? cards
            : cards.Where(c => string.Equals(c.Assignee, filter, StringComparison.Ordinal)).ToList();

        var inspected = _inspectedCardId.Value is null
            ? null
            : cards.FirstOrDefault(c => string.Equals(c.Id, _inspectedCardId.Value, StringComparison.Ordinal));

        var quickAdd = new Div
        {
            Class = "flex items-center gap-2 flex-wrap",
            Children =
            [
                new Input
                {
                    Value = _newCardTitle.Value,
                    ValueChanged = v => _newCardTitle.Value = v,
                    Placeholder = "New task title...",
                    Size = ControlSize.Small,
                    Class = "w-48",
                },
                new Select
                {
                    Options = ColumnOptions,
                    Value = _newCardColumn.Value,
                    ValueChanged = v => _newCardColumn.Value = v,
                    Size = ControlSize.Small,
                    Class = "w-32",
                },
                new ArcButton
                {
                    Variant = ButtonVariant.Primary,
                    Size = ControlSize.Small,
                    OnClick = _ => AddCard(),
                    Children = [BlockParts.Glyph(ArcIcons.Plus, "size-3.5"), new UIText("Add card")],
                },
            ],
        };

        var filterPills = new NodeList();
        for (int i = 0; i < Assignees.Length; i++)
        {
            string person = Assignees[i];
            int count = string.Equals(person, "All", StringComparison.Ordinal)
                ? cards.Count
                : cards.Count(c => string.Equals(c.Assignee, person, StringComparison.Ordinal));
            filterPills.Add(BlockParts.PillButton(person, string.Equals(filter, person, StringComparison.Ordinal), () =>
            {
                _assigneeFilter.Value = person;
                _announcement.Value = "Filtered swimlane to " + person;
            }, count.ToString(CultureInfo.InvariantCulture)));
        }

        var toolbar = new Div
        {
            Class = "flex w-full items-center justify-between gap-3 flex-wrap",
            Children =
            [
                new Div { Class = "flex items-center gap-2 flex-wrap", Children = filterPills },
                new Span
                {
                    Class = "text-xs text-secondary tabular-nums",
                    Children = [new UIText(visibleCards.Count.ToString(CultureInfo.InvariantCulture) + " cards in view")],
                },
            ],
        };

        var columnNodes = new NodeList();
        for (int colIdx = 0; colIdx < Columns.Length; colIdx++)
        {
            var (colId, colTitle, wipLimit) = Columns[colIdx];
            var colCards = visibleCards.Where(c => string.Equals(c.ColumnId, colId, StringComparison.Ordinal)).ToList();
            int totalInCol = cards.Count(c => string.Equals(c.ColumnId, colId, StringComparison.Ordinal));
            bool overWip = wipLimit.HasValue && totalInCol > wipLimit.Value;
            bool atWip = wipLimit.HasValue && totalInCol == wipLimit.Value;

            var cardNodes = new NodeList();
            for (int i = 0; i < colCards.Count; i++)
            {
                cardNodes.Add(BuildCard(colCards[i], colIdx));
            }

            string wipLabel = wipLimit.HasValue
                ? totalInCol.ToString(CultureInfo.InvariantCulture) + "/" + wipLimit.Value.ToString(CultureInfo.InvariantCulture)
                : totalInCol.ToString(CultureInfo.InvariantCulture);

            columnNodes.Add(new Div
            {
                Class = BlockParts.Cn(
                    "flex flex-col gap-2.5 rounded-panel border p-3",
                    overWip ? "border-danger/45 bg-danger-subtle/20" : "border-border bg-surface-muted/30"),
                Children =
                [
                    new Div
                    {
                        Class = "flex items-center justify-between gap-2",
                        Children =
                        [
                            new Span { Class = "text-xs font-semibold uppercase tracking-wider text-foreground", Children = [new UIText(colTitle)] },
                            new Badge
                            {
                                Variant = overWip ? BadgeVariant.Danger : atWip ? BadgeVariant.Warning : BadgeVariant.Default,
                                Children = [new UIText(wipLimit.HasValue ? "WIP " + wipLabel : wipLabel)],
                            },
                        ],
                    },
                    new Div { Class = "flex flex-col gap-2", Children = cardNodes },
                ],
            });
        }

        var boardGrid = new Div
        {
            Class = "grid grid-cols-1 md:grid-cols-2 xl:grid-cols-4 gap-3 items-start",
            Children = columnNodes,
        };

        Node body = inspected is not null
            ? new Div
            {
                Class = "grid grid-cols-1 2xl:grid-cols-[minmax(0,1fr)_300px] gap-4 items-start",
                Children = [boardGrid, BuildInspector(inspected)],
            }
            : boardGrid;

        var shell = new ScreenShell
        {
            Title = Title,
            Subtitle = "Move cards across stages with live WIP limits and assignee swimlanes",
            Icon = ArcIcons.Columns2,
            Actions = quickAdd,
            Toolbar = toolbar,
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

        return BlockParts.Style(root, "arc-screen-kanban-board", "w-full", Class, Rest);
    }

    private Div BuildCard(KanbanCardItem card, int colIdx)
    {
        bool selected = string.Equals(_inspectedCardId.Value, card.Id, StringComparison.Ordinal);
        string id = card.Id;
        BadgeVariant priorityTone = card.Priority switch
        {
            "High" => BadgeVariant.Danger,
            "Medium" => BadgeVariant.Warning,
            _ => BadgeVariant.Default,
        };

        return new Div
        {
            Class = BlockParts.Cn(
                "arc-screen-tile flex flex-col gap-2 rounded-control border p-3 cursor-pointer",
                selected ? "border-accent bg-accent-subtle/25 shadow-resting" : "border-border bg-surface hover:border-border-strong"),
            OnClick = _ => _inspectedCardId.Value = id,
            Children =
            [
                new Div
                {
                    Class = "flex items-center justify-between gap-1.5",
                    Children =
                    [
                        new Badge { Variant = BadgeVariant.Outline, Children = [new UIText(card.Tag)] },
                        new Badge { Variant = priorityTone, Children = [new UIText(card.Priority)] },
                    ],
                },
                new Div { Class = "text-xs font-semibold text-foreground leading-snug", Children = [new UIText(card.Title)] },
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
                                new Avatar { Name = card.Assignee, Size = ControlSize.Small },
                                new Span { Class = "text-[11px] text-secondary truncate", Children = [new UIText(card.Assignee)] },
                            ],
                        },
                        new Div
                        {
                            Class = "flex items-center gap-1 shrink-0",
                            Children =
                            [
                                new ArcButton
                                {
                                    Variant = ButtonVariant.Ghost,
                                    Size = ControlSize.Small,
                                    Disabled = colIdx <= 0,
                                    OnClick = _ => MoveCard(id, -1),
                                    Children = [BlockParts.Glyph(ArcIcons.ChevronLeft, "size-3")],
                                },
                                new ArcButton
                                {
                                    Variant = ButtonVariant.Ghost,
                                    Size = ControlSize.Small,
                                    Disabled = colIdx >= Columns.Length - 1,
                                    OnClick = _ => MoveCard(id, 1),
                                    Children = [BlockParts.Glyph(ArcIcons.ChevronRight, "size-3")],
                                },
                            ],
                        },
                    ],
                },
            ],
        };
    }

    private Div BuildInspector(KanbanCardItem card)
    {
        string id = card.Id;
        int colIdx = Array.FindIndex(Columns, c => string.Equals(c.Id, card.ColumnId, StringComparison.Ordinal));
        var closeBtn = new UIButton
        {
            Class = "inline-flex size-7 items-center justify-center rounded-control text-muted hover:bg-surface-muted hover:text-foreground cursor-pointer",
            OnClick = _ => _inspectedCardId.Value = null,
            Children = [BlockParts.Glyph(ArcIcons.X, "size-3.5")],
        };
        closeBtn.Attributes["type"] = "button";

        return new Div
        {
            Class = "arc-screen-drawer flex flex-col gap-3.5 rounded-panel border border-border bg-surface-raised p-4 shadow-raised",
            Children =
            [
                new Div
                {
                    Class = "flex items-center justify-between gap-2 border-b border-border-subtle pb-2.5",
                    Children =
                    [
                        new Span { Class = "text-xs font-semibold uppercase tracking-wider text-muted", Children = [new UIText("Card details")] },
                        closeBtn,
                    ],
                },
                new Div { Class = "text-sm font-semibold text-foreground leading-snug", Children = [new UIText(card.Title)] },
                new Div { Class = "text-xs text-secondary leading-relaxed", Children = [new UIText(card.Description)] },
                new Div
                {
                    Class = "flex items-center gap-2 flex-wrap",
                    Children =
                    [
                        new Badge { Variant = BadgeVariant.Accent, Children = [new UIText(colIdx >= 0 ? Columns[colIdx].Title : card.ColumnId)] },
                        new Badge { Variant = BadgeVariant.Default, Children = [new UIText(card.Priority + " priority")] },
                        new Badge { Variant = BadgeVariant.Outline, Children = [new UIText(card.Tag)] },
                    ],
                },
                new Div
                {
                    Class = "flex items-center gap-2 rounded-control border border-border-subtle bg-surface p-2.5",
                    Children =
                    [
                        new Avatar { Name = card.Assignee, Size = ControlSize.Small },
                        new Div
                        {
                            Class = "flex flex-col",
                            Children =
                            [
                                new Span { Class = "text-xs font-semibold text-foreground", Children = [new UIText(card.Assignee)] },
                                new Span { Class = "text-[10px] text-muted", Children = [new UIText("Assignee")] },
                            ],
                        },
                    ],
                },
                new Div
                {
                    Class = "flex items-center gap-2 pt-1",
                    Children =
                    [
                        new ArcButton
                        {
                            Variant = ButtonVariant.Secondary,
                            Size = ControlSize.Small,
                            Disabled = colIdx <= 0,
                            Class = "flex-1",
                            OnClick = _ => MoveCard(id, -1),
                            Children = [BlockParts.Glyph(ArcIcons.ArrowLeft, "size-3"), new UIText("Move left")],
                        },
                        new ArcButton
                        {
                            Variant = ButtonVariant.Primary,
                            Size = ControlSize.Small,
                            Disabled = colIdx >= Columns.Length - 1,
                            Class = "flex-1",
                            OnClick = _ => MoveCard(id, 1),
                            Children = [new UIText("Move right"), BlockParts.Glyph(ArcIcons.ArrowRight, "size-3")],
                        },
                    ],
                },
            ],
        };
    }

    private void MoveCard(string cardId, int delta)
    {
        string targetColumnTitle = "";
        _cards.Value = _cards.Peek().Select(c =>
        {
            if (!string.Equals(c.Id, cardId, StringComparison.Ordinal)) return c;
            int idx = Array.FindIndex(Columns, col => string.Equals(col.Id, c.ColumnId, StringComparison.Ordinal));
            int nextIdx = Math.Clamp(idx + delta, 0, Columns.Length - 1);
            targetColumnTitle = Columns[nextIdx].Title;
            return c with { ColumnId = Columns[nextIdx].Id };
        }).ToList();
        if (!string.IsNullOrEmpty(targetColumnTitle))
        {
            _announcement.Value = "Moved card to " + targetColumnTitle;
        }
    }

    private void AddCard()
    {
        string title = _newCardTitle.Peek().Trim();
        if (string.IsNullOrEmpty(title))
        {
            title = "Follow-up polish task";
        }
        string colId = _newCardColumn.Peek();
        string assignee = string.Equals(_assigneeFilter.Peek(), "All", StringComparison.Ordinal)
            ? "Nadia Chen"
            : _assigneeFilter.Peek();
        string id = BlockParts.NextId("kb");
        var next = new List<KanbanCardItem>(_cards.Peek())
        {
            new(id, colId, title, assignee, "Medium", "Feature", "Added from the Kanban board quick-add toolbar."),
        };
        _cards.Value = next;
        _newCardTitle.Value = "";
        _inspectedCardId.Value = id;
        _announcement.Value = "Added card " + title;
    }

    private static List<KanbanCardItem> CreateDefaultCards() =>
    [
        new("kb-1", "backlog", "Keyboard roving tabindex for grid cells", "Nadia Chen", "Medium", "A11y", "Ensure arrow-key navigation wraps smoothly across day and week calendar cells."),
        new("kb-2", "backlog", "Export invoice preview as PDF", "Liam Patel", "Low", "Billing", "Add print stylesheet rules and page-break protection for multi-page invoices."),
        new("kb-3", "in-progress", "Candlestick crosshair tooltip alignment", "Devon Brooks", "High", "Charts", "Pin OHLC readout to chart header and highlight active candle wick on hover."),
        new("kb-4", "in-progress", "Reduced-motion fallback tokens", "Sora Takahashi", "Medium", "Motion", "Verify data-arc-motion=reduced disables spatial transforms while retaining opacity cues."),
        new("kb-5", "in-progress", "Saved reply keyboard shortcut", "Nadia Chen", "High", "Support", "Allow agents to insert saved replies cleanly into Reply or Internal Note mode."),
        new("kb-6", "review", "Product detail size stock badges", "Sora Takahashi", "Medium", "Commerce", "Show low-stock warning state when inventory drops to 3 or fewer units."),
        new("kb-7", "done", "ScreenShell unified header chrome", "Devon Brooks", "High", "Core", "Shared header bar, search slot, toolbar, sidebar, and footer used by all 14 screens."),
    ];
}
