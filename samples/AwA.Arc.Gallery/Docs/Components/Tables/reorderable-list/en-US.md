---
title: "Reorderable list"
summary: "Drag-and-drop and keyboard reorderable list with grip handles and move controls."
---

<Demo name="Interactive sprint priority queue" />

## When to use

`ReorderableList` — Drag-and-drop and keyboard reorderable list with grip handles and move controls.

- Use when you need drag-and-drop and keyboard reorderable list with grip handles and move controls.
- **Structured record browsers**: present logs, invoices, users, or hierarchical trees with sortable columns and row selection.
- **Filtered exploration bars**: combine search inputs with typed text/numeric operator pills and removable filter chips.
- **Developer and inspector views**: display formatted code blocks, collapsible JSON payloads, or reorderable priority lists.

## When not to use

- Do not choose this only for visual novelty when a simpler sibling primitive or block satisfies the same user intent.

## Usage

Install `AwAUI.Arc` and make sure Arc theme tokens and controls are registered once during application startup:

```bash
dotnet add package AwAUI.Arc
```

```csharp
ArcTheme.Register();
AwA.Arc.ArcTablesControls.Register();
// On your UIRoot mount:
ArcTheme.Attach(root);
```

## Examples

### Locked steps & disabled list

Pin mandatory pipeline stages using Disabled = true on individual items or lock the entire list.

<Demo name="Locked steps & disabled list" />

## Anatomy and states

### Interaction states

- **Disabled** (`Disabled`): suppresses pointer/keyboard activation and dims contrast while preserving layout geometry.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`, `--arc-surface-muted`

## Motion

- Honors `ArcThemeManager.MotionLevel`: **Full** plays spring/transition motion, **Reduced** falls back to short crossfades without spatial movement, and **Off** snaps immediately.

## Accessibility and keyboard

- Drag-and-drop and keyboard reorderable list with grip handles and move controls.
- Interactive reorderable list supporting pointer drag-and-drop, keyboard Alt+Arrow reordering, and accessible move-up / move-down controls.
- **ARIA attributes**: `aria-hidden`.
- Provide a descriptive `aria-label` (via `Rest` or `Attributes`) whenever a trigger uses an icon without visible text.

### Keyboard interaction

| Key | Action |
| --- | --- |
| `ArrowDown` | Moves focus or selection to the next item, row, or step. |
| `ArrowUp` | Moves focus or selection to the previous item, row, or step. |
| `Escape` | Closes the active overlay, cancels editing, or clears transient focus. |

## Responsive and performance notes

- **Responsive**: Interactive reorderable list supporting pointer drag-and-drop, keyboard Alt+Arrow reordering, and accessible move-up / move-down controls.

## API reference

Public properties and callbacks on `ReorderableList`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `AriaLabel` | `string?` | `null` | Accessible label for the reorderable list. |
| `Disabled` | `bool` | `false` | Disables all reordering. |
| `ShowMoveButtons` | `bool` | `true` | Displays accessible up/down reorder buttons. |
| `Items` | `IReadOnlyList<ReorderableListItem>` | `[]` | Ordered items rendered in the list. |
| `ItemsChanged` | `Action<IReadOnlyList<ReorderableListItem>>?` | `null` | Called with the reordered list. |
| `OnReorder` | `Action<int, int>?` | `null` | Called with (fromIndex, toIndex) after a move. |
| `Class` | `string?` | `null` | Additional Tailwind classes merged onto the root list container. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## Supporting types

### `ReorderableListItem` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Stable identifier for the model instance. |
| `Title` | `string` | `—` | Display title shown in the UI. |
| `Subtitle` | `string?` | `—` | Text data supplied by the consuming application. |
| `Badge` | `string?` | `—` | Text data supplied by the consuming application. |
| `Icon` | `SvgDocument?` | `—` | Structured data supplied by the consuming application. |
| `Disabled` | `bool` | `—` | Disables all drag and keyboard reordering. |

## Related

- [Table](/arc/table): Sortable data table with smooth FLIP row reordering, column alignment, striping, hover highlight and row selection.
- [Tree table](/arc/tree-table): Hierarchical collapsible data table with smooth FLIP sorting, row selection and keyboard navigation.
- [Filter toolbar](/arc/filter-toolbar): Active filter chips paired with a two-step FilterMenu, search input and Clear all.
- [Text filter box](/arc/text-filter-box): Compact text filter input with cycling string comparison operator pill.
- [Number filter box](/arc/number-filter-box): Numeric comparison filter supporting single values and Between (a..b) ranges.

## Source

- `src/AwA.Arc.Tables/Tables/ReorderableList.cs`
- NuGet package: `AwAUI.Arc`
