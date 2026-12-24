---
title: "Swipe actions"
summary: "Coordinated swipeable rows revealing leading and trailing contextual action trays."
---

<Demo name="Inbox" />

## When to use

`SwipeActions` coordinates a list of `SwipeActionsRow` items whose foreground content slides sideways to reveal contextual leading or trailing action trays painted on an underlying `DrawingSurface`. Built for touch-first triage lists, it ensures at most one row stays open at a time, pairs every gesture with an accessible More actions menu, and handles smooth collapse and optional undo restoration for removing actions.

- **Mail and notification inboxes**: swipe right to pin or mark unread (`KeepsRow = true`, `SwipeActionTone.Accent`), and swipe left to archive or delete (`SwipeActionTone.Danger`).
- **Field service or order queues**: let mobile operators complete or reschedule tasks straight from the list row without opening a separate detail screen.
- **Approval queues with per-row safeguards**: disable `IsFullSwipeEnabled` on sensitive rejection rows so destructive actions require a deliberate tap rather than a long drag.
- **Lists with mixed row actions**: supply shared default `LeadingActions` / `TrailingActions` on `SwipeActions` and override specific rows via `SwipeActionsItem` or `SwipeActionsRow`.

## When not to use

- **Desktop-first tables or mouse-heavy lists**: use [Context menu](/arc/context-menu), [Dropdown menu](/arc/dropdown-menu), or [Table](/arc/table) when pointer menus are the primary workflow.
- **Reordering rows vertically** via drag handles: use [Reorderable list](/arc/reorderable-list) because swipe rows lock strictly to horizontal motion.
- **Thousands of tabular records** requiring virtualization, multi-column sorting, or filtering: use [Table](/arc/table) or [Data grid](/arc/data-grid).
- **A single high-stakes destructive button outside a list**: use [Hold to confirm](/arc/hold-to-confirm).
- **More than two actions per side**: keep swipe trays to one or two concise verbs per side so revealed widths remain comfortable on narrow screens.

## Usage

Install `AwAUI.Arc` and register Arc theme tokens and primitive controls once during application startup:

```bash
dotnet add package AwAUI.Arc
```

```csharp
ArcTheme.Register();
AwA.Arc.ArcControls.Register();
// On your UIRoot mount:
ArcTheme.Attach(root);
```

### Declarative `.awaui` usage

```xml
@using AwA.Arc

<SwipeActions Label="Inbox"
              Items="@_rows"
              LeadingActions="@_leading"
              TrailingActions="@_trailing"
              MoreButtonOpensMenu="true"
              OnActionInvoked="@HandleAction"
              class="w-full max-w-lg" />

@code {
    readonly SwipeAction[] _leading =
    [
        new("unread", "Unread", ArcIcons.Mail, SwipeActionTone.Accent) { KeepsRow = true },
    ];

    readonly SwipeAction[] _trailing =
    [
        new("archive", "Archive", ArcIcons.Archive, SwipeActionTone.Neutral),
        new("delete", "Delete", ArcIcons.Trash2, SwipeActionTone.Danger),
    ];

    readonly SwipeActionsItem[] _rows =
    [
        new("msg-1", "Invoice #2041 is overdue", new Text("Northwind Finance · Payment due Oct 14")),
        new("msg-2", "Acme Analytics renewal", new Text("Renewal quote for 2027 · 52 seats")),
    ];

    void HandleAction(string rowId, SwipeAction action)
        => Console.WriteLine($"{action.Label} on {rowId}");
}
```

### Programmatic C# usage

```csharp
@using AwA.Arc

new SwipeActions
{
    Label = "Support inbox",
    MoreButtonOpensMenu = true,
    DeferInvokeUntilCollapsed = true,
    LeadingActions =
    [
        new("pin", "Pin", ArcIcons.Pin, SwipeActionTone.Accent) { KeepsRow = true },
    ],
    TrailingActions =
    [
        new("archive", "Archive", ArcIcons.Archive, SwipeActionTone.Neutral),
        new("delete", "Delete", ArcIcons.Trash2, SwipeActionTone.Danger),
    ],
    Items =
    [
        new("t-101", "Build failure on main", new Text("ci-runner · 4 minutes ago")),
        new("t-102", "Seat upgrade request", new Text("billing · 18 minutes ago")),
    ],
    OnActionInvoked = (id, action) => Console.WriteLine($"{id}: {action.Id}"),
};
```

## Examples

### Rows with their own actions

Individual `SwipeActionsRow` (or `SwipeActionsItem`) entries can declare their own `LeadingActions` and `TrailingActions` and override `IsFullSwipeEnabled`—for example disabling full swipe on a sensitive row so destructive actions require a deliberate tap.

<Demo name="Rows with their own actions" />

### Resting open

Set `DefaultOpenSide="SwipeActionSide.Trailing"` (or call `row.Open(SwipeActionSide.Trailing)`) to reveal a row's actions immediately at `76 px` per action. Tapping outside, pressing `Escape`, or swiping a sibling row smoothly returns it to rest.

<Demo name="Resting open" />

## Anatomy and states

### Anatomy

1. **List frame & outline** (`arc-swipe-actions`, `role="list"`): wraps rows in `rounded-panel bg-surface` with an inset `1 px` `border-border` overlay (`arc-swipe-outline`) so revealed action fills clip cleanly inside rounded corners; fades transparently when all rows are leaving or hides via `HideWhenEmpty`.
2. **Row content host** (`data-slot="arc-swipe-row-content"`, `min-h-[64px]`): renders `Content` (or `Children`), an optional `32 × 32 px` More actions button (`data-slot="arc-swipe-more"`), and a bottom hairline separator inset by `SeparatorInset` (`16 px` default).
3. **Action surface** (`DrawingSurface`, `data-slot="arc-swipe-actions-layer"`): paints revealed actions underneath the sliding row (`76 px` width per action at rest, icon above label) with transparent hit-target buttons (`data-slot="arc-swipe-action"`).
4. **More actions popover** (`ArcMenuSurface`): opens `6 px` below the ellipsis button (`min-w-[176px]`), listing leading then trailing actions with destructive styling on `SwipeActionTone.Danger` entries.

### Drag physics, full swipe, and removing rows

- **Directional drag lock**: horizontal drags lock after `8 px` slop while vertical movement passes straight through to parent scroll containers; pulling past the tray width applies `0.55` rubber-band resistance.
- **Full-swipe threshold**: dragging past `max(openWidth + 48 px, 56% rowWidth)` (with `20 px` hysteresis) stretches the outermost action (`index 0` on leading, last index on trailing) across the row and commits it on release.
- **Keeping vs. removing rows**: actions with `KeepsRow = true` (or `KeepsRowOpen = true`) run immediately and settle the row back; removing actions slide off-screen, collapse height after `120 ms`, fade after `340 ms`, and automatically restore after `1400 ms` if the host keeps the item in `Items`. Set `DeferInvokeUntilCollapsed = true` to wait until the collapse animation finishes before firing callbacks.

### Best practices

- Place destructive (`SwipeActionTone.Danger`) actions outermost on the trailing edge and pair them with clear past-result verbs (`"Delete"`, `"Reject"`) plus an undo toast when removed.
- Mark state toggles such as `"Unread"` or `"Pin"` with `KeepsRow = true` so the row springs back cleanly instead of collapsing.
- Always supply a meaningful `Label` on `SwipeActions` and each `SwipeActionsItem` / `SwipeActionsRow` so the More actions button (`MoreActionsFormat`, `"More actions for {0}"`) announces the exact row context.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- Foreground translation, full-swipe cover stretch, height collapse, and opacity fade all update imperatively via `SetVisualOverride`, `SetStyleOverride`, and `DrawingSurfaceElement.InvalidatePaint()` driven by AwAUI's `UIClock` with zero per-frame DOM rebuilds.
- Spring channels preserve pointer release velocity using `ArcMotionPresets.Snappy` (opening a tray), `ArcMotionPresets.Smooth` (closing, collapsing, and restoring), and `ArcMotionPresets.Morph` (full-swipe cover stretch).
- Honors `ArcThemeManager.MotionLevel`: **Full** plays velocity-preserving springs and height collapses, **Reduced** jumps offsets and uses a short fade without height collapse, and **Off** snaps immediately.

## Accessibility and keyboard

- `SwipeActions` exposes `role="list"` with `aria-label="{Label}"`; each `SwipeActionsRow` exposes `role="listitem"` with `aria-label="{Label}"`.
- The underlying painted action trays mark `aria-hidden="true"` while the `32 × 32 px` More actions button (`aria-haspopup="menu"`, `aria-expanded`, `aria-label` formatted from `MoreActionsFormat`) exposes every leading and trailing action to keyboard and screen reader users.
- When a removing action completes from the menu, focus moves automatically to a neighboring row's focus target via `SwipeActionsGroup.NeighbourFocusTarget`.

| Key | Action |
| --- | --- |
| `Tab` / `Shift+Tab` | Moves focus across row bodies and More actions buttons |
| `ArrowDown` / `ArrowUp` (on More button) | Opens the floating More actions menu |
| `Enter` / `Space` (on More button) | Opens the More actions menu (when `MoreButtonOpensMenu="true"`) or toggles the swipe tray |
| `Escape` | Closes the open More actions menu or returns an open swipe row to rest |

## API reference

Public properties, methods, and callbacks on `SwipeActions`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `DeferInvokeUntilCollapsed` | `bool` | `false` | When `true`, removing actions wait for slide-away, `120 ms` height collapse, and `340 ms` fade before invoking callbacks. |
| `Group` | `SwipeActionsGroup?` | `null` | Optional external coordinator synchronizing single-open behavior across multiple lists. |
| `HideWhenEmpty` | `bool` | `false` | Hides the outer surface frame when there are zero rows. |
| `IsFullSwipeEnabled` | `bool` | `true` | Allows a long swipe past `max(openWidth + 48 px, 56% width)` to commit the outermost action. |
| `Label` | `string` | `"Swipe actions list"` | Accessible name of the list (e.g., `"Inbox"`, `"Tasks"`, `"Notifications"`). |
| `MoreActionsFormat` | `string` | `"More actions for {0}"` | Format string for each row's More actions button `aria-label` (`{0}` is row `Label`). |
| `MoreButtonOpensMenu` | `bool` | `false` | When `true`, clicking the More actions button opens the floating `ArcMenuSurface` directly. |
| `Items` | `IReadOnlyList<SwipeActionsItem>` | `[]` | Data-driven rows coordinated so at most one row stays open at a time. |
| `LeadingActions` | `IReadOnlyList<SwipeAction>` | `[]` | Default actions revealed when swiping right (`index 0` is outermost and commits on full swipe). |
| `TrailingActions` | `IReadOnlyList<SwipeAction>` | `[]` | Default actions revealed when swiping left (last index is outermost and commits on full swipe). |
| `ActionInvoked` | `Action<SwipeActionInvokedEventArgs>?` | `null` | Rich event callback raised with action, side, row, and row ID. |
| `OnActionInvoked` | `Action<string, SwipeAction>?` | `null` | Invoked with `(rowId, action)` when any leading or trailing action is triggered. |
| `Children` | `NodeList?` | `null` | Inline `SwipeActionsRow` children inheriting the list's group and default actions. |
| `Class` | `string?` | `null` | Additional Tailwind classes merged onto the list container. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `ActiveGroup` | `SwipeActionsGroup` | `—` | Read-only active `SwipeActionsGroup` coordinator for this list. |
| `OpenRow` | `SwipeActionsRow?` | `null` | Read-only currently open `SwipeActionsRow`, or `null` when all rows are closed. |

## Supporting types

### `SwipeAction` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Stable action identifier passed to callbacks. |
| `Label` | `string` | `—` | Short label shown beneath the icon and inside the More actions menu. |
| `Icon` | `SvgDocument?` | `null` | Optional `20 px` glyph painted above the action label and shown in the menu. |
| `Tone` | `SwipeActionTone` | `SwipeActionTone.Neutral` | Semantic color tone for the action tray and menu item. |
| `KeepsRowOpen` | `bool` | `false` | Keeps the tray open after running the action instead of closing or removing the row. |
| `OnInvoke` | `Action?` | `null` | Optional per-action callback invoked when committed. |
| `KeepsRow` | `bool` | `false` | When `true`, runs immediately and springs the row back to rest instead of sliding away and collapsing. |

### `SwipeActionInvokedEventArgs` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Action` | `SwipeAction` | `—` | The `SwipeAction` that was committed. |
| `Side` | `SwipeActionSide` | `—` | Side (`Leading` or `Trailing`) from which the action was invoked. |
| `Row` | `SwipeActionsRow` | `—` | Source `SwipeActionsRow` component instance. |
| `RowId` | `string?` | `null` | Effective row identifier (`RowId`, `Key`, or `Label`). |

### `SwipeActionSide` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `None` | `0` | Row is closed at rest with no action tray revealed. |
| `Leading` | `1` | Actions along the left edge, revealed by swiping right. |
| `Trailing` | `2` | Actions along the right edge, revealed by swiping left. |

### `SwipeActionTone` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Neutral` | `0` | Subtle neutral fill for reversible housekeeping actions such as Archive or Snooze. |
| `Accent` | `1` | Accent fill for positive or primary toggles such as Pin or Mark unread. |
| `Success` | `2` | Success green fill for completion or approval actions. |
| `Warning` | `3` | Warning amber fill for cautionary or flagged row actions. |
| `Danger` | `4` | Danger red fill for destructive actions such as Delete or Reject. |

### `SwipeActionsGroup` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `OpenRow` | `SwipeActionsRow?` | `null` | Currently open row coordinated by this group, or `null`. |
| `OpenRowId` | `string?` | `null` | Effective identifier of `OpenRow`, or `null`. |
| `AreAllRowsLeaving` | `bool` | `false` | True when at least one row is registered and every row is currently leaving. |

### `SwipeActionsItem` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Stable row key and `RowId`. |
| `Label` | `string` | `—` | Accessible row label used in `aria-label` and the More actions button. |
| `Content` | `Node` | `—` | Primary foreground row content node. |
| `LeadingActions` | `IReadOnlyList<SwipeAction>?` | `null` | Optional per-row leading actions overriding the list's `LeadingActions`. |
| `TrailingActions` | `IReadOnlyList<SwipeAction>?` | `null` | Optional per-row trailing actions overriding the list's `TrailingActions`. |
| `IsFullSwipeEnabled` | `bool?` | `null` | Per-row full-swipe override; `null` inherits from the parent `SwipeActions`. |
| `SeparatorInset` | `double?` | `null` | Optional left inset in pixels for the row's bottom hairline separator. |

### `SwipeActionsRow` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `RowId` | `string?` | `null` | Optional row identifier reported to `SwipeActionsGroup` and callbacks. |
| `Label` | `string` | `"Row"` | Accessible row label used for `role="listitem"` and More actions naming. |
| `LeadingActions` | `IReadOnlyList<SwipeAction>` | `[]` | Leading actions revealed when swiping right (`index 0` commits on full swipe). |
| `TrailingActions` | `IReadOnlyList<SwipeAction>` | `[]` | Trailing actions revealed when swiping left (last index commits on full swipe). |
| `OpenSide` | `SwipeActionSide?` | `null` | Controlled currently revealed side. |
| `DefaultOpenSide` | `SwipeActionSide` | `SwipeActionSide.None` | Initial uncontrolled open side rendered at rest on mount. |
| `OpenSideChanged` | `Action<SwipeActionSide>?` | `null` | Invoked whenever the revealed side changes. |
| `OnActionInvoked` | `Action<SwipeAction>?` | `null` | Invoked when any leading or trailing action on this row is triggered. |
| `ActionInvoked` | `Action<SwipeActionInvokedEventArgs>?` | `null` | Rich event callback raised with action, side, row, and row ID. |
| `IsFullSwipeEnabled` | `bool?` | `null` | Per-row full-swipe override; `null` inherits from the parent `SwipeActions`. |
| `SeparatorInset` | `double` | `16` | Left inset in pixels for the bottom hairline separator. |
| `ActionExtent` | `double` | `76` | Width in pixels of a single revealed action at rest. |
| `ShowMoreButton` | `bool` | `true` | Displays the `32 × 32` More actions button for keyboard and pointer users. |
| `MoreButtonOpensMenu` | `bool?` | `null` | When `true`, clicking More opens the dropdown menu; `false` toggles the swipe tray; `null` inherits from parent. |
| `DeferInvokeUntilCollapsed` | `bool?` | `null` | When `true`, removing actions wait for collapse and fade completion before firing callbacks; `null` inherits from parent. |
| `MoreActionsFormat` | `string?` | `null` | Format string override for the More actions button `aria-label`. |
| `Group` | `SwipeActionsGroup?` | `null` | Optional external coordinator; automatically inherited inside `SwipeActions`. |
| `Content` | `Node?` | `null` | Primary foreground row content. |
| `Children` | `NodeList?` | `null` | Alternative child nodes rendered when `Content` is `null`. |
| `Class` | `string?` | `null` | Additional Tailwind classes merged onto the row container. |

## Related

- [Hold to confirm](/arc/hold-to-confirm): Press-and-hold destructive trigger with a smooth progress sweep that cancels on early release.
- [Reactions](/arc/reactions): Pill reaction counters that toggle active accent state and update counts interactively.
- [Card stack](/arc/card-stack): Layered swipeable card deck with Pass/Keep stamps, Undo history, and Reset.
- [Context menu](/arc/context-menu): Right-click contextual action menus for desktop pointer lists.
- [Reorderable list](/arc/reorderable-list): Drag-to-reorder vertical lists when row ordering changes.

## Source

- `src/AwA.Arc.Primitives/Gestures/SwipeActions.cs`
- NuGet package: `AwAUI.Arc`
