using System;
using System.Collections.Generic;
using System.Globalization;
using AwAUI;
using AwAUI.Platform;
using AwAUI.UI;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Planning;

/// <summary>
/// Controlled multi-column Kanban board supporting custom <see cref="RenderCard"/> templates,
/// swimlanes, intra-column and cross-column pointer drag, Soft AND Hard WIP limits,
/// direct keyboard move/reorder (<c>Space</c> pick/drop and <c>Alt+Arrow</c>),
/// and AOT-safe JSON order/layout persistence.
/// </summary>
public sealed partial class KanbanView : Component
{
    private const string DefaultLaneKey = "__default__";

    private readonly State<int> _version = new(0);
    private readonly State<string> _announcement = new("");

    private List<KanbanColumnDef> _columns = [];
    private List<KanbanSwimlaneDef> _swimlanes = [];
    private List<KanbanCard> _cards = [];
    private readonly HashSet<string> _collapsedColumns = new(StringComparer.Ordinal);
    private readonly HashSet<string> _collapsedSwimlanes = new(StringComparer.Ordinal);

    private IReadOnlyList<KanbanColumnDef>? _syncedColumns;
    private IReadOnlyList<KanbanSwimlaneDef>? _syncedSwimlanes;
    private IReadOnlyList<KanbanCard>? _syncedCards;

    private string? _focusedCardId;
    private string? _grabbedCardId;
    private (string ColumnId, string? SwimlaneId, int Index)? _grabOrigin;
    private string? _draggingCardId;
    private string? _dropHoverColumnId;
    private string? _dropHoverSwimlaneId;
    private string? _blockedColumnId;
    private bool _initialized;

    // ---- Public Controlled API ----
    public IReadOnlyList<KanbanColumnDef>? Columns { get; set; }
    public IReadOnlyList<KanbanSwimlaneDef>? Swimlanes { get; set; }
    public IReadOnlyList<KanbanCard>? Cards { get; set; }
    public Func<KanbanCardContext, Node>? RenderCard { get; set; }
    public string? SelectedCardId { get; set; }
    public bool ReadOnly { get; set; }
    public string AriaLabel { get; set; } = "Kanban board";
    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    public Action<KanbanCardMoveEvent>? OnCardMove { get; set; }
    public Action<KanbanWipViolationEvent>? OnWipLimitExceeded { get; set; }
    public Action<KanbanCard?>? OnCardSelect { get; set; }
    public Action<KanbanBoardLayoutSnapshot>? OnLayoutChange { get; set; }

    public IReadOnlyList<KanbanCard> CurrentCards => _cards;
    public string? FocusedCardId => _focusedCardId;
    public string? GrabbedCardId => _grabbedCardId;
    public string? BlockedColumnId => _blockedColumnId;

    // ---- Public Commands ----

    /// <summary>Returns the ordered card IDs currently inside a column (and optional swimlane).</summary>
    public List<string> GetColumnCardIds(string columnId, string? swimlaneId = null)
    {
        var list = new List<string>();
        for (int i = 0; i < _cards.Count; i++)
        {
            var c = _cards[i];
            if (!string.Equals(c.ColumnId, columnId, StringComparison.Ordinal)) continue;
            if (swimlaneId is not null && !string.Equals(c.SwimlaneId, swimlaneId, StringComparison.Ordinal)) continue;
            list.Add(c.Id);
        }
        return list;
    }

    /// <summary>Counts total cards currently in <paramref name="columnId"/> across all swimlanes.</summary>
    public int GetColumnCount(string columnId)
    {
        int count = 0;
        for (int i = 0; i < _cards.Count; i++)
        {
            if (string.Equals(_cards[i].ColumnId, columnId, StringComparison.Ordinal)) count++;
        }
        return count;
    }

    /// <summary>
    /// Attempts to move a card to <paramref name="targetColumnId"/> / <paramref name="targetSwimlaneId"/> at <paramref name="targetIndex"/>.
    /// Respects Hard WIP limits (rejects cross-column moves when full) and Soft WIP limits (allows move and notifies).
    /// </summary>
    public KanbanCardMoveEvent TryMoveCard(string cardId, string targetColumnId, string? targetSwimlaneId = null, int targetIndex = int.MaxValue)
    {
        int curPos = FindCardIndex(cardId);
        var targetCol = FindColumn(targetColumnId);
        if (ReadOnly || curPos < 0 || targetCol is null)
        {
            return new KanbanCardMoveEvent(cardId, "", targetColumnId, null, targetSwimlaneId, -1, -1, false);
        }

        var card = _cards[curPos];
        string fromCol = card.ColumnId;
        string? fromLane = card.SwimlaneId;
        string? toLane = targetSwimlaneId ?? (_swimlanes.Count > 0 ? (fromLane ?? _swimlanes[0].Id) : null);
        bool crossColumn = !string.Equals(fromCol, targetColumnId, StringComparison.Ordinal);

        int fromCellIdx = IndexWithinCell(cardId, fromCol, fromLane);
        int currentTargetCount = GetColumnCount(targetColumnId);

        if (crossColumn && targetCol.WipLimit is { } limit && targetCol.WipMode != KanbanWipMode.None)
        {
            if (currentTargetCount >= limit)
            {
                bool block = targetCol.WipMode == KanbanWipMode.Hard;
                OnWipLimitExceeded?.Invoke(new KanbanWipViolationEvent(targetColumnId, currentTargetCount, limit, targetCol.WipMode, cardId, block));
                if (block)
                {
                    _blockedColumnId = targetColumnId;
                    _announcement.Value = string.Concat("Cannot move ", card.Title, " to ", targetCol.Title, ": hard WIP limit of ", limit.ToString(CultureInfo.InvariantCulture), " reached");
                    var blockedEvt = new KanbanCardMoveEvent(cardId, fromCol, targetColumnId, fromLane, toLane, fromCellIdx, fromCellIdx, true);
                    OnCardMove?.Invoke(blockedEvt);
                    Bump();
                    return blockedEvt;
                }
                _announcement.Value = string.Concat("Warning: ", targetCol.Title, " exceeds soft WIP limit of ", limit.ToString(CultureInfo.InvariantCulture));
            }
        }

        _blockedColumnId = null;
        _cards.RemoveAt(curPos);

        // Compute insertion index within the backing list matching target cell index
        int insertAt = _cards.Count;
        int seenInCell = 0;
        int clampedTarget = Math.Max(0, targetIndex);
        for (int i = 0; i < _cards.Count; i++)
        {
            var c = _cards[i];
            if (!string.Equals(c.ColumnId, targetColumnId, StringComparison.Ordinal)) continue;
            if (!LaneEquals(c.SwimlaneId, toLane)) continue;
            if (seenInCell == clampedTarget)
            {
                insertAt = i;
                break;
            }
            seenInCell++;
            insertAt = i + 1;
        }

        var moved = card with { ColumnId = targetColumnId, SwimlaneId = toLane };
        _cards.Insert(Math.Clamp(insertAt, 0, _cards.Count), moved);
        ReindexOrders();

        int finalIdx = IndexWithinCell(cardId, targetColumnId, toLane);
        var evt = new KanbanCardMoveEvent(cardId, fromCol, targetColumnId, fromLane, toLane, fromCellIdx, finalIdx, false);
        OnCardMove?.Invoke(evt);
        OnLayoutChange?.Invoke(ExportLayout());
        if (string.IsNullOrEmpty(_announcement.Peek()) || !crossColumn)
        {
            _announcement.Value = string.Concat("Moved ", card.Title, " to ", targetCol.Title, " position ", (finalIdx + 1).ToString(CultureInfo.InvariantCulture));
        }
        Bump();
        return evt;
    }

    /// <summary>Moves a card horizontally across columns or vertically inside its column/swimlane.</summary>
    public KanbanCardMoveEvent? MoveCardByOffset(string cardId, int columnDelta, int rowDelta)
    {
        int idx = FindCardIndex(cardId);
        if (idx < 0) return null;
        var card = _cards[idx];
        int colIdx = FindColumnIndex(card.ColumnId);
        if (colIdx < 0) return null;

        int nextColIdx = Math.Clamp(colIdx + columnDelta, 0, Math.Max(0, _columns.Count - 1));
        string targetColId = _columns[nextColIdx].Id;
        int cellIdx = IndexWithinCell(cardId, card.ColumnId, card.SwimlaneId);
        int targetIdx = columnDelta != 0 ? int.MaxValue : Math.Max(0, cellIdx + rowDelta);
        return TryMoveCard(cardId, targetColId, card.SwimlaneId, targetIdx);
    }

    public void FocusCard(string? cardId)
    {
        _focusedCardId = cardId;
        if (cardId is not null)
        {
            int idx = FindCardIndex(cardId);
            if (idx >= 0) OnCardSelect?.Invoke(_cards[idx]);
        }
        Bump();
    }

    public void ToggleColumnCollapsed(string columnId)
    {
        if (!_collapsedColumns.Add(columnId)) _collapsedColumns.Remove(columnId);
        OnLayoutChange?.Invoke(ExportLayout());
        Bump();
    }

    public void ToggleSwimlaneCollapsed(string swimlaneId)
    {
        if (!_collapsedSwimlanes.Add(swimlaneId)) _collapsedSwimlanes.Remove(swimlaneId);
        OnLayoutChange?.Invoke(ExportLayout());
        Bump();
    }

    /// <summary>Exports current column order, card orders per swimlane, and collapsed states.</summary>
    public KanbanBoardLayoutSnapshot ExportLayout()
    {
        var cols = new List<KanbanColumnLayoutSnapshot>(_columns.Count);
        for (int c = 0; c < _columns.Count; c++)
        {
            var col = _columns[c];
            var byLane = new Dictionary<string, List<string>>(StringComparer.Ordinal);
            for (int i = 0; i < _cards.Count; i++)
            {
                var card = _cards[i];
                if (!string.Equals(card.ColumnId, col.Id, StringComparison.Ordinal)) continue;
                string laneKey = card.SwimlaneId ?? DefaultLaneKey;
                if (!byLane.TryGetValue(laneKey, out var list))
                {
                    list = [];
                    byLane[laneKey] = list;
                }
                list.Add(card.Id);
            }
            cols.Add(new KanbanColumnLayoutSnapshot(col.Id, _collapsedColumns.Contains(col.Id), byLane));
        }
        return new KanbanBoardLayoutSnapshot(
            KanbanLayoutSerializer.CurrentVersion,
            cols,
            _collapsedSwimlanes.Count > 0 ? new List<string>(_collapsedSwimlanes) : null);
    }

    /// <summary>Serializes the board layout and card order as AOT-safe JSON.</summary>
    public string SerializeLayoutJson() => KanbanLayoutSerializer.Serialize(ExportLayout());

    /// <summary>Applies a previously persisted layout snapshot (reordering columns, cards, and collapsed states).</summary>
    public void ApplyLayoutSnapshot(KanbanBoardLayoutSnapshot snapshot)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        _collapsedColumns.Clear();
        _collapsedSwimlanes.Clear();
        if (snapshot.CollapsedSwimlanes is not null)
        {
            for (int i = 0; i < snapshot.CollapsedSwimlanes.Count; i++) _collapsedSwimlanes.Add(snapshot.CollapsedSwimlanes[i]);
        }

        // Reorder columns
        var colMap = new Dictionary<string, KanbanColumnDef>(_columns.Count, StringComparer.Ordinal);
        for (int i = 0; i < _columns.Count; i++) colMap[_columns[i].Id] = _columns[i];
        var nextCols = new List<KanbanColumnDef>(_columns.Count);
        var addedCols = new HashSet<string>(StringComparer.Ordinal);
        for (int i = 0; i < snapshot.Columns.Count; i++)
        {
            var snapCol = snapshot.Columns[i];
            if (colMap.TryGetValue(snapCol.ColumnId, out var def) && addedCols.Add(def.Id))
            {
                nextCols.Add(def);
                if (snapCol.Collapsed) _collapsedColumns.Add(def.Id);
            }
        }
        for (int i = 0; i < _columns.Count; i++)
        {
            if (addedCols.Add(_columns[i].Id)) nextCols.Add(_columns[i]);
        }
        _columns = nextCols;

        // Reorder cards according to snapshot
        var cardMap = new Dictionary<string, KanbanCard>(_cards.Count, StringComparer.Ordinal);
        for (int i = 0; i < _cards.Count; i++) cardMap[_cards[i].Id] = _cards[i];
        var nextCards = new List<KanbanCard>(_cards.Count);
        var placed = new HashSet<string>(StringComparer.Ordinal);

        for (int i = 0; i < snapshot.Columns.Count; i++)
        {
            var snapCol = snapshot.Columns[i];
            if (!colMap.ContainsKey(snapCol.ColumnId)) continue;
            foreach (var laneKv in snapCol.CardOrderBySwimlane)
            {
                string? laneId = string.Equals(laneKv.Key, DefaultLaneKey, StringComparison.Ordinal) ? null : laneKv.Key;
                for (int k = 0; k < laneKv.Value.Count; k++)
                {
                    if (cardMap.TryGetValue(laneKv.Value[k], out var card) && placed.Add(card.Id))
                    {
                        nextCards.Add(card with { ColumnId = snapCol.ColumnId, SwimlaneId = laneId });
                    }
                }
            }
        }
        for (int i = 0; i < _cards.Count; i++)
        {
            if (placed.Add(_cards[i].Id)) nextCards.Add(_cards[i]);
        }
        _cards = nextCards;
        ReindexOrders();
        Bump();
    }

    /// <summary>Deserializes and applies an AOT-safe JSON layout snapshot.</summary>
    public bool ApplyLayoutJson(string json)
    {
        var snap = KanbanLayoutSerializer.Deserialize(json);
        if (snap is null) return false;
        ApplyLayoutSnapshot(snap);
        return true;
    }

    /// <summary>Handles keyboard move/reorder directly (Space pick/drop, Alt+Arrow direct move, Escape cancel).</summary>
    public bool HandleCardKeyDown(string cardId, string key, KeyModifiers modifiers)
    {
        if (ReadOnly) return false;

        // Alt+Arrow direct move/reorder
        if ((modifiers & KeyModifiers.Alt) != 0)
        {
            return key switch
            {
                "ArrowLeft" => MoveCardByOffset(cardId, -1, 0) is not null,
                "ArrowRight" => MoveCardByOffset(cardId, 1, 0) is not null,
                "ArrowUp" => MoveCardByOffset(cardId, 0, -1) is not null,
                "ArrowDown" => MoveCardByOffset(cardId, 0, 1) is not null,
                _ => false,
            };
        }

        // Space pick / drop mode
        if (key is " " or "Space")
        {
            if (_grabbedCardId is null)
            {
                int idx = FindCardIndex(cardId);
                if (idx < 0) return false;
                var card = _cards[idx];
                _focusedCardId = cardId;
                _grabbedCardId = cardId;
                _grabOrigin = (card.ColumnId, card.SwimlaneId, IndexWithinCell(cardId, card.ColumnId, card.SwimlaneId));
                _announcement.Value = string.Concat("Grabbed ", card.Title, ". Use arrow keys to move, Space to drop, Escape to cancel.");
                Bump();
                return true;
            }
            if (string.Equals(_grabbedCardId, cardId, StringComparison.Ordinal))
            {
                _grabbedCardId = null;
                _grabOrigin = null;
                _announcement.Value = "Dropped card.";
                Bump();
                return true;
            }
        }

        if (_grabbedCardId is not null && string.Equals(_grabbedCardId, cardId, StringComparison.Ordinal))
        {
            if (key == "Escape")
            {
                if (_grabOrigin is { } orig)
                {
                    TryMoveCard(cardId, orig.ColumnId, orig.SwimlaneId, orig.Index);
                }
                _grabbedCardId = null;
                _grabOrigin = null;
                _announcement.Value = "Cancelled move and restored original position.";
                Bump();
                return true;
            }
            if (key == "Enter")
            {
                _grabbedCardId = null;
                _grabOrigin = null;
                _announcement.Value = "Dropped card.";
                Bump();
                return true;
            }
            if (key == "ArrowLeft") return MoveCardByOffset(cardId, -1, 0) is not null;
            if (key == "ArrowRight") return MoveCardByOffset(cardId, 1, 0) is not null;
            if (key == "ArrowUp") return MoveCardByOffset(cardId, 0, -1) is not null;
            if (key == "ArrowDown") return MoveCardByOffset(cardId, 0, 1) is not null;
        }
        else
        {
            // Normal keyboard navigation between cards
            if (key is "ArrowDown" or "ArrowUp")
            {
                int idx = FindCardIndex(cardId);
                if (idx >= 0)
                {
                    var card = _cards[idx];
                    var ids = GetColumnCardIds(card.ColumnId, card.SwimlaneId);
                    int pos = ids.IndexOf(cardId);
                    int next = Math.Clamp(pos + (key == "ArrowDown" ? 1 : -1), 0, ids.Count - 1);
                    if (next >= 0 && next < ids.Count) { FocusCard(ids[next]); return true; }
                }
            }
        }
        return false;
    }

    // ---- Build ----
    protected override Node Build()
    {
        SyncProps();
        _ = _version.Value;

        var board = new Div
        {
            Class = "flex flex-col gap-3 p-3 overflow-x-auto",
            Children = _swimlanes.Count > 0 ? BuildSwimlaneRows() : [BuildColumnsRow(null)],
        };
        board.Attributes["role"] = "region";
        board.Attributes["aria-label"] = AriaLabel;

        var root = new Div
        {
            Children = [board, PlanningParts.Announcer(() => _announcement.Value)],
        };

        return PlanningParts.Style(
            root,
            "arc-kanban-view",
            "flex w-full min-w-0 flex-col rounded-panel border border-border bg-surface text-foreground",
            Class,
            Rest);
    }

    private NodeList BuildSwimlaneRows()
    {
        var rows = new NodeList(_swimlanes.Count);
        for (int s = 0; s < _swimlanes.Count; s++)
        {
            var lane = _swimlanes[s];
            bool collapsed = _collapsedSwimlanes.Contains(lane.Id);
            var header = new Div
            {
                Class = "flex items-center justify-between gap-2 rounded-control bg-surface-muted/70 px-3 py-1.5 border border-border-subtle",
                Children =
                [
                    PlanningParts.ToolbarButton(
                        lane.Title,
                        () => ToggleSwimlaneCollapsed(lane.Id),
                        collapsed ? ArcIcons.ChevronRight : ArcIcons.ChevronDown,
                        ariaLabel: (collapsed ? "Expand " : "Collapse ") + lane.Title,
                        slot: "arc-kanban-swimlane-toggle",
                        extraClass: "border-0 bg-transparent px-1"),
                ],
            };
            header.Attributes["data-swimlane-id"] = lane.Id;
            rows.Add(header);
            if (!collapsed)
            {
                rows.Add(BuildColumnsRow(lane.Id));
            }
        }
        return rows;
    }

    private Div BuildColumnsRow(string? swimlaneId)
    {
        var colsNodeList = new NodeList(_columns.Count);
        for (int c = 0; c < _columns.Count; c++)
        {
            colsNodeList.Add(BuildColumn(_columns[c], swimlaneId));
        }
        return new Div
        {
            Class = "flex items-stretch gap-3 min-w-0",
            Children = colsNodeList,
        };
    }

    private Div BuildColumn(KanbanColumnDef col, string? swimlaneId)
    {
        bool collapsed = _collapsedColumns.Contains(col.Id);
        int totalInCol = GetColumnCount(col.Id);
        bool overSoft = col.WipLimit is { } lim1 && col.WipMode == KanbanWipMode.Soft && totalInCol > lim1;
        bool atOrOverHard = col.WipLimit is { } lim2 && col.WipMode == KanbanWipMode.Hard && totalInCol >= lim2;
        bool isBlocked = string.Equals(_blockedColumnId, col.Id, StringComparison.Ordinal);
        bool isDropTarget = string.Equals(_dropHoverColumnId, col.Id, StringComparison.Ordinal) && LaneEquals(_dropHoverSwimlaneId, swimlaneId);

        string headerCount = col.WipLimit is { } lim
            ? string.Create(CultureInfo.InvariantCulture, $"{totalInCol}/{lim}")
            : totalInCol.ToString(CultureInfo.InvariantCulture);

        var badgeVariant = isBlocked || atOrOverHard ? BadgeVariant.Danger : (overSoft ? BadgeVariant.Warning : BadgeVariant.Default);
        var header = new Div
        {
            Class = "flex items-center justify-between gap-2 px-2.5 py-2 border-b border-border-subtle",
            Children =
            [
                new Div
                {
                    Class = "flex items-center gap-1.5 min-w-0",
                    Children =
                    [
                        new UIText(col.Title) { Class = "text-xs font-semibold text-foreground truncate" },
                        new Badge
                        {
                            Variant = badgeVariant,
                            Children = [new UIText(headerCount)],
                        },
                    ],
                },
                PlanningParts.ToolbarButton(
                    null,
                    () => ToggleColumnCollapsed(col.Id),
                    collapsed ? ArcIcons.ChevronRight : ArcIcons.ChevronLeft,
                    ariaLabel: (collapsed ? "Expand " : "Collapse ") + col.Title),
            ],
        };

        var cardNodes = new NodeList();
        if (!collapsed)
        {
            int cellIdx = 0;
            for (int i = 0; i < _cards.Count; i++)
            {
                var card = _cards[i];
                if (!string.Equals(card.ColumnId, col.Id, StringComparison.Ordinal)) continue;
                if (swimlaneId is not null && !string.Equals(card.SwimlaneId, swimlaneId, StringComparison.Ordinal)) continue;
                cardNodes.Add(BuildCardElement(card, col, swimlaneId, cellIdx++));
            }
        }

        string colClass = PlanningParts.Cn(
            collapsed ? "w-14 shrink-0" : "w-64 shrink-0 flex-1 min-w-[220px]",
            "flex flex-col rounded-panel border bg-surface-muted/45 overflow-hidden",
            isBlocked ? "border-danger bg-danger-subtle/20" : (isDropTarget ? "border-accent bg-accent-subtle/25" : (overSoft ? "border-warning" : "border-border")));

        var colEl = new Div
        {
            Class = colClass,
            Children = [header, new Div { Class = "flex flex-col gap-2 p-2 min-h-[84px] flex-1", Children = cardNodes }],
            OnPointerEnter = _ =>
            {
                if (_draggingCardId is not null)
                {
                    _dropHoverColumnId = col.Id;
                    _dropHoverSwimlaneId = swimlaneId;
                }
            },
            OnPointerUp = _ =>
            {
                if (_draggingCardId is { } dragId)
                {
                    _draggingCardId = null;
                    _dropHoverColumnId = null;
                    _dropHoverSwimlaneId = null;
                    TryMoveCard(dragId, col.Id, swimlaneId);
                }
            },
        };
        colEl.Attributes["data-slot"] = "arc-kanban-column";
        colEl.Attributes["data-column-id"] = col.Id;
        colEl.Attributes["role"] = "list";
        colEl.Attributes["aria-label"] = col.Title;
        if (col.WipLimit is { } w) colEl.Attributes["data-wip-limit"] = w.ToString(CultureInfo.InvariantCulture);
        if (col.WipMode != KanbanWipMode.None) colEl.Attributes["data-wip-mode"] = col.WipMode.ToString();
        return colEl;
    }

    private Div BuildCardElement(KanbanCard card, KanbanColumnDef col, string? swimlaneId, int indexInCell)
    {
        bool isSelected = string.Equals(SelectedCardId ?? _focusedCardId, card.Id, StringComparison.Ordinal);
        bool isGrabbed = string.Equals(_grabbedCardId, card.Id, StringComparison.Ordinal);
        bool isDragging = string.Equals(_draggingCardId, card.Id, StringComparison.Ordinal);
        var ctx = new KanbanCardContext(card, col, swimlaneId, indexInCell, isSelected, isGrabbed, isDragging);

        Node body = RenderCard?.Invoke(ctx) ?? BuildDefaultCardBody(card);
        string cardClass = PlanningParts.Cn(
            "arc-plan-card rounded-control border bg-surface p-2.5 cursor-grab outline-none select-none focus-visible:ring-2 focus-visible:ring-focus-ring",
            isGrabbed ? "border-accent ring-2 ring-focus-ring shadow-floating" : (isSelected ? "border-accent" : "border-border hover:border-border-strong"),
            isDragging ? "opacity-60" : null);

        var el = new Div
        {
            Class = cardClass,
            TabIndex = 0,
            Children = [body],
            OnPointerDown = e =>
            {
                _focusedCardId = card.Id;
                OnCardSelect?.Invoke(card);
                if (!ReadOnly) _draggingCardId = card.Id;
                e.StopPropagation();
            },
            OnKeyDown = e =>
            {
                HandleCardKeyDown(card.Id, e.Key, e.Modifiers);
            },
        };
        el.Attributes["data-slot"] = "arc-kanban-card";
        el.Attributes["data-card-id"] = card.Id;
        el.Attributes["role"] = "listitem";
        el.Attributes["aria-grabbed"] = isGrabbed ? "true" : "false";
        el.Attributes["aria-label"] = card.Title;
        return el;
    }

    private static Div BuildDefaultCardBody(KanbanCard card)
    {
        var items = new NodeList(3)
        {
            new UIText(card.Title) { Class = "text-xs font-medium text-foreground" },
        };
        if (!string.IsNullOrEmpty(card.Subtitle))
        {
            items.Add(new UIText(card.Subtitle) { Class = "text-[11px] text-secondary mt-0.5" });
        }
        if (card.Tags is { Count: > 0 } tags)
        {
            var tagRow = new NodeList(tags.Count);
            for (int i = 0; i < tags.Count; i++)
            {
                tagRow.Add(new Badge { Variant = BadgeVariant.Default, Children = [new UIText(tags[i])] });
            }
            items.Add(new Div { Class = "flex items-center gap-1 flex-wrap mt-1.5", Children = tagRow });
        }
        return new Div { Class = "flex flex-col", Children = items };
    }

    private void SyncProps()
    {
        var cols = Columns ?? Array.Empty<KanbanColumnDef>();
        var lanes = Swimlanes ?? Array.Empty<KanbanSwimlaneDef>();
        var cards = Cards ?? Array.Empty<KanbanCard>();

        bool changed = !_initialized
            || !ReferenceEquals(_syncedColumns, cols)
            || !ReferenceEquals(_syncedSwimlanes, lanes)
            || !ReferenceEquals(_syncedCards, cards);

        if (!changed) return;
        _initialized = true;
        _syncedColumns = cols;
        _syncedSwimlanes = lanes;
        _syncedCards = cards;
        _columns = new List<KanbanColumnDef>(cols);
        _swimlanes = new List<KanbanSwimlaneDef>(lanes);
        _cards = new List<KanbanCard>(cards);
        _cards.Sort(static (a, b) => a.Order.CompareTo(b.Order));
        _collapsedColumns.Clear();
        for (int i = 0; i < _columns.Count; i++)
        {
            if (_columns[i].Collapsed) _collapsedColumns.Add(_columns[i].Id);
        }
        _collapsedSwimlanes.Clear();
        for (int i = 0; i < _swimlanes.Count; i++)
        {
            if (_swimlanes[i].Collapsed) _collapsedSwimlanes.Add(_swimlanes[i].Id);
        }
    }

    private int FindCardIndex(string id)
    {
        for (int i = 0; i < _cards.Count; i++)
        {
            if (string.Equals(_cards[i].Id, id, StringComparison.Ordinal)) return i;
        }
        return -1;
    }

    private int FindColumnIndex(string id)
    {
        for (int i = 0; i < _columns.Count; i++)
        {
            if (string.Equals(_columns[i].Id, id, StringComparison.Ordinal)) return i;
        }
        return -1;
    }

    private KanbanColumnDef? FindColumn(string id)
    {
        int i = FindColumnIndex(id);
        return i >= 0 ? _columns[i] : null;
    }

    private int IndexWithinCell(string cardId, string columnId, string? swimlaneId)
    {
        int idx = 0;
        for (int i = 0; i < _cards.Count; i++)
        {
            var c = _cards[i];
            if (!string.Equals(c.ColumnId, columnId, StringComparison.Ordinal)) continue;
            if (!LaneEquals(c.SwimlaneId, swimlaneId)) continue;
            if (string.Equals(c.Id, cardId, StringComparison.Ordinal)) return idx;
            idx++;
        }
        return -1;
    }

    private void ReindexOrders()
    {
        for (int i = 0; i < _cards.Count; i++)
        {
            if (_cards[i].Order != i) _cards[i] = _cards[i] with { Order = i };
        }
    }

    private static bool LaneEquals(string? a, string? b)
        => string.Equals(a ?? DefaultLaneKey, b ?? DefaultLaneKey, StringComparison.Ordinal);

    private void Bump() => _version.Value = _version.Peek() + 1;
}
