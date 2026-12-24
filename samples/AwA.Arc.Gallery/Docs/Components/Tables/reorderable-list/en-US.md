---
title: "Reorderable list"
summary: "Drag-and-drop and keyboard reorderable list with grip handles, accessible move buttons, locked-item support, and 60Hz FLIP glides."
---

<Demo name="Interactive sprint priority queue" />

## When to use

`ReorderableList` lets users manually arrange a short sequence of items where the order itself carries meaning—sprint priorities, release pipeline stages, playback queues, or pinned shortcuts. Every row provides a grip handle for pointer dragging, `Alt+Arrow` / `Ctrl+Arrow` keyboard shortcuts, and optional accessible move-up / move-down buttons (`ShowMoveButtons`), backed by smooth FLIP spring glides.

- **Sprint priority and roadmap queues**: Let product leads drag or nudge workstreams up and down while displaying metadata subtitles and status badges.
- **Pipeline and approval stages**: Order sequential workflow checks while pinning mandatory gates in place using `Disabled = true` on individual `ReorderableListItem` entries.
- **Playback or job queues**: Allow operators to reprioritize upcoming tasks without opening an edit dialog or typing numeric positions.
- **Pinned navigation or dashboard shortcuts**: Let users customize the top-to-bottom sequence of shortcuts stored per workspace or profile.

## When not to use

- **Order derived from column values** (such as sorting invoices by due date, amount, or status): Use [Table](/arc/table), which sorts deterministically by column headers.
- **Quick swipe-revealed row actions** (archive, snooze, delete) without reordering: Use [Swipe actions](/arc/swipe-actions).
- **Large collections of hundreds of rows**: `ReorderableList` renders every row eagerly for FLIP layout animations without virtualization; split large sets or use [Table](/arc/table).
- **Nested folders or hierarchical items**: Use [Tree view](/arc/tree-view) (which also supports `Draggable` directory reparenting) or [Tree table](/arc/tree-table).
- **Choosing options from a fixed set without ranking**: Use [Chip group](/arc/chip-group).

## Usage

Install `AwAUI.Arc` and register Arc theme tokens and table controls during application startup:

```bash
dotnet add package AwAUI.Arc
```

```csharp
ArcTheme.Register();
AwA.Arc.ArcTablesControls.Register();
// On your UIRoot mount:
ArcTheme.Attach(root);
```

### Declarative `.awaui` usage

```xml
@using AwA.Arc

<ReorderableList AriaLabel="Sprint priority queue"
                 Items="@_tasks.Value"
                 ItemsChanged="@(next => _tasks.Value = next)"
                 OnReorder="@HandleReorder"
                 ShowMoveButtons="true" />
```

### Programmatic C# usage

```csharp
var list = new ReorderableList
{
    AriaLabel = "Sprint priority queue",
    Items =
    [
        new("auth", "OAuth PKCE flow", "Security · 3 pts", Badge: "P0", Icon: ArcIcons.ShieldCheck),
        new("billing", "Invoice webhook retries", "Platform · 2 pts", Badge: "P1", Icon: ArcIcons.Server),
        new("docs", "Publish migration guide", "Docs · 1 pt", Badge: "P2", Icon: ArcIcons.FileCode),
    ],
    ItemsChanged = next => SaveOrder(next),
    OnReorder = (from, to) => Log($"Moved row {from} -> {to}"),
};
```

### Anatomy

1. **Grip handle** (`data-slot="arc-reorder-handle"`): Leading `size-7` handle displaying `ArcIcons.GripVertical`, marked `aria-hidden="true"`, starting pointer drag immediately on pointer-down (dragging anywhere else on an enabled row starts after a 4 px movement threshold).
2. **Icon, title, subtitle & badge**: Optional leading `SvgDocument` `Icon`, truncated `Title`, optional muted `Subtitle`, and trailing pill `Badge`.
3. **Move-up / move-down buttons** (`ShowMoveButtons`, `data-slot="arc-reorder-up"`, `data-slot="arc-reorder-down"`): Trailing `ChevronUp` and `ChevronDown` icon buttons labeled `"Move <Title> up"` / `"Move <Title> down"`. Buttons disable automatically at list boundaries or when adjacent to a `Disabled` item.
4. **Drop slot indicator** (`data-slot="arc-reorder-drop-slot"`): Dashed accent placeholder rendered behind the list at the target index during active pointer drags.

### Locked steps & disabled list

Set `Disabled = true` on individual `ReorderableListItem` records to pin mandatory steps in place (dragging and move buttons stop before crossing a locked item), or set `Disabled = true` on `ReorderableList` itself to make the entire order read-only.

<Demo name="Locked steps & disabled list" />

```csharp
new ReorderableList
{
    AriaLabel = "Release pipeline",
    Items =
    [
        new("lint", "Static analysis", "Locked pre-flight gate", Badge: "Locked", Icon: ArcIcons.ShieldCheck, Disabled: true),
        new("unit", "Unit test suite", "1,420 assertions", Badge: "CI", Icon: ArcIcons.Check),
        new("canary", "Canary rollout", "5% edge traffic", Badge: "Deploy", Icon: ArcIcons.Globe),
    ],
};
```

### Controlled vs. uncontrolled order

- **Controlled**: Bind `Items` and update your state inside `ItemsChanged` (and optionally react to `(fromIndex, toIndex)` in `OnReorder`).
- **Uncontrolled**: Pass initial `Items` and omit `ItemsChanged`; `ReorderableList` maintains the reordered array internally and emits `OnReorder` after each move.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`, `--arc-surface-muted`

## Motion

- **Pointer drag lift & displacement**: The active dragged row scales slightly (`scale(1.015)`) with a floating shadow while sibling rows slide smoothly (`ease-arc-snappy`) around the dashed drop target.
- **60Hz FLIP spring glide**: Reordering via move buttons, `Alt+Arrow` / `Ctrl+Arrow`, pointer drop, or external `Items` updates triggers `RowFlipAnimator` so surviving rows glide smoothly to their new vertical slots without DOM teardown.
- Honors `ArcThemeManager.MotionLevel`: **Full** plays spring FLIP glides and drag lift, **Reduced** reduces motion to short fades without spatial springs, and **Off** snaps immediately.

## Accessibility and keyboard

- **Semantic roles**: The root container uses `role="list"` with `AriaLabel` (defaults to `"Reorderable list"`), and each row carries `role="listitem"`, `data-item-id`, and `data-index`.
- **ARIA attributes**: Grip handles carry `aria-hidden="true"`, while up/down buttons expose explicit accessible labels (`"Move <Title> up"` and `"Move <Title> down"`).
- **Focus & disabled items**: Enabled rows are keyboard focusable (`tabindex="0"`) with `focus-visible:ring-2 focus-visible:ring-focus-ring`; locked/disabled rows set `tabindex="-1"` and block moves across them.

### Keyboard interaction

| Key | Action |
| --- | --- |
| `Tab` / `Shift+Tab` | Moves focus between enabled list rows and their move-up / move-down buttons. |
| `Alt+ArrowUp` / `Ctrl+ArrowUp` | Moves the focused row one position up (unless blocked by a disabled neighbor). |
| `Alt+ArrowDown` / `Ctrl+ArrowDown` | Moves the focused row one position down (unless blocked by a disabled neighbor). |
| `Enter` / `Space` (on move buttons) | Moves the row one position up or down. |
| `Escape` | Cancels an active pointer drag and restores the pre-drag row order. |

## API reference

Public properties and callbacks on `ReorderableList`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `AriaLabel` | `string?` | `null` | Accessible label for the list container (defaults to `"Reorderable list"`). |
| `Disabled` | `bool` | `false` | Disables all drag, keyboard, and button reordering. |
| `ShowMoveButtons` | `bool` | `true` | Displays accessible move-up and move-down buttons on each row. |
| `Items` | `IReadOnlyList<ReorderableListItem>` | `[]` | Ordered items rendered in the list. |
| `ItemsChanged` | `Action<IReadOnlyList<ReorderableListItem>>?` | `null` | Invoked with the updated list order after a reorder operation. |
| `OnReorder` | `Action<int, int>?` | `null` | Invoked with `(fromIndex, toIndex)` whenever an item moves. |
| `Class` | `string?` | `null` | Additional Tailwind classes merged onto the root list container. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## Supporting types

### `ReorderableListItem` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Stable unique identifier used as the row key for FLIP animations. |
| `Title` | `string` | `—` | Primary display title shown on the row and in move-button accessible labels. |
| `Subtitle` | `string?` | `null` | Optional secondary description rendered beneath `Title`. |
| `Badge` | `string?` | `null` | Optional trailing pill badge (such as priority, stage, or rank). |
| `Icon` | `SvgDocument?` | `null` | Optional leading icon rendered between the grip handle and title. |
| `Disabled` | `bool` | `false` | Locks this item in place and prevents dragging or moving across it. |

## Related

- [Table](/arc/table): Sortable data table when order is determined by column values.
- [Tree view](/arc/tree-view): Hierarchical tree supporting optional `Draggable` directory reparenting.
- [Tree table](/arc/tree-table): Collapsible hierarchical data table with sorting and tri-state selection.
- [Swipe actions](/arc/swipe-actions): Touch/pointer swipe row actions without changing row order.

## Source

- `src/AwA.Arc.Tables/Tables/ReorderableList.cs`
- NuGet package: `AwAUI.Arc`
