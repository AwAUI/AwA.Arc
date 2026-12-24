---
title: "Tree view"
summary: "Hierarchical collapsible tree with rotating chevrons and accent selection highlight."
---

<Demo name="File tree" />

## When to use

`TreeView` — Hierarchical collapsible tree with rotating chevrons and accent selection highlight.

- Use when you need hierarchical collapsible tree with rotating chevrons and accent selection highlight.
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

### Declarative `.awaui` usage

```xml
@using AwA.Arc

<TreeView Items="@_items"
          DefaultExpandedIds="@(new[] { "root", "pickers", "charts" })"
          SelectedId="@_selected.Value"
          SelectedIdChanged="@(id => _selected.Value = id)" />

@code {
    readonly State<string> _selected = new("color-picker");
}
```

## Examples

### Docs repository browser

Use TreeView in uncontrolled mode by omitting SelectedId for lightweight documentation sidebars.

<Demo name="Docs repository browser" />

## Anatomy and states

Keep DefaultExpandedIds focused on the active path so deep repositories remain calm on initial render.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- Collapsible hierarchical tree navigation list (1:1 port of official Arc UI `uiarc.dev/components/tree-view`): Features smooth accordion expand/collapse row height springs (`0 ↔ 38px` via Smooth), staggered horizontal enter/exit slide (`x: -6px → 0`, `35ms` stagger), branch guide hairline reveal, gliding Morph selection highlight pill, snappy spring-rotated chevrons (`0° ↔ 90°`), folder open/close icon pop (`scale 0.6 → 1`), OKLAB file-type icon tints (`.cs/.ts/.tsx`, `.css/.awaui`, `.md`, `.json`), full WAI-ARIA tree keyboard navigation, and zero per-frame DOM rebuilds or idle timers.
- Honors `ArcThemeManager.MotionLevel`: **Full** plays spring/transition motion, **Reduced** falls back to short crossfades without spatial movement, and **Off** snaps immediately.

## Accessibility and keyboard

- Collapsible hierarchical tree navigation list (1:1 port of official Arc UI `uiarc.dev/components/tree-view`): Features smooth accordion expand/collapse row height springs (`0 ↔ 38px` via Smooth), staggered horizontal enter/exit slide (`x: -6px → 0`, `35ms` stagger), branch guide hairline reveal, gliding Morph selection highlight pill, snappy spring-rotated chevrons (`0° ↔ 90°`), folder open/close icon pop (`scale 0.6 → 1`), OKLAB file-type icon tints (`.cs/.ts/.tsx`, `.css/.awaui`, `.md`, `.json`), full WAI-ARIA tree keyboard navigation, and zero per-frame DOM rebuilds or idle timers.
- Keep DefaultExpandedIds focused on the active path so deep repositories remain calm on initial render.
- **ARIA attributes**: `aria-busy`, `aria-expanded`, `aria-hidden`, `aria-label`, `aria-level`, `aria-selected`.
- Provide a descriptive `aria-label` (via `Rest` or `Attributes`) whenever a trigger uses an icon without visible text.

### Keyboard interaction

| Key | Action |
| --- | --- |
| `ArrowDown` | Moves focus or selection to the next item, row, or step. |
| `ArrowLeft` | Moves left, decrements the value, or collapses an expanded item. |
| `ArrowRight` | Moves right, increments the value, or expands a collapsed item. |
| `ArrowUp` | Moves focus or selection to the previous item, row, or step. |
| `End` | Jumps to the last item, maximum value, or end of the view. |
| `Escape` | Closes the active overlay, cancels editing, or clears transient focus. |
| `Home` | Jumps to the first item, minimum value, or start of the view. |

## Responsive and performance notes

- **Performance**: Keep DefaultExpandedIds focused on the active path so deep repositories remain calm on initial render.

## API reference

Public properties and callbacks on `TreeView`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Draggable` | `bool` | `false` | Enables drag-and-drop move/reparent between directories. |
| `EmptyMessage` | `string` | `"No matching items."` | Message shown when the tree is empty or no items match the search filter. |
| `FilterQuery` | `string?` | `null` | Controlled search filter query. When null, filtering is managed internally. |
| `MotionLevel` | `ArcMotionLevel?` | `null` | Optional motion level override. |
| `SearchPlaceholder` | `string` | `"Search files..."` | Placeholder text for the built-in search input. |
| `SelectedId` | `string?` | `null` | Controlled selected item Id. Leave null for uncontrolled mode. |
| `ShowGuides` | `bool` | `true` | Shows subtle vertical parent branch guide hairlines when true (default: true). |
| `ShowIcons` | `bool` | `true` | Shows folder and file icons when true (default: true). |
| `ShowSearch` | `bool` | `false` | Shows a built-in ancestor-preserving search input above the tree. |
| `DefaultExpandedIds` | `IReadOnlyCollection<string>?` | `null` | Item Ids expanded on initial render. |
| `Items` | `IReadOnlyList<TreeNodeItem>` | `Empty` | Root tree items supporting recursive Children and Lucide Icon. |
| `CanDrop` | `Func<TreeNodeItem, TreeNodeItem, bool>?` | `null` | Optional validation callback `(draggedNode, targetParentOrNull) => allowDrop` for drag-and-drop reparenting. |
| `ContextMenuItems` | `Func<TreeNodeItem, IReadOnlyList<ArcMenuItem>>?` | `null` | Optional per-node context menu item factory invoked on right-click or `Shift+F10`/`ContextMenu` key. |
| `FilterQueryChanged` | `Action<string>?` | `null` | Invoked when the search query changes. |
| `LoadChildrenAsync` | `Func<TreeNodeItem, CancellationToken, Task<IReadOnlyList<TreeNodeItem>>>?` | `null` | Async callback invoked when expanding a node whose HasChildren is true and children are not yet loaded. |
| `OnMoveNode` | `Action<TreeNodeItem, TreeNodeItem>?` | `null` | Invoked when a node is moved to a new parent directory (or `null` for root). |
| `OnReady` | `Action<TreeView>?` | `null` | Optional lifecycle callback invoked once mounted. |
| `SelectedIdChanged` | `Action<string>?` | `null` | Callback fired whenever a tree node is clicked. |
| `Class` | `string?` | `null` | Additional Tailwind classes merged onto the tree panel. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `ContextMenuNodeId` | `string?` | `not extracted` | Read-only context menu node id state exposed by the component. |
| `DirectFilterMatchCount` | `int` | `not extracted` | Read-only direct filter match count state exposed by the component. |

## Supporting types

### `ArcMenuItem` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string?` | `—` | Stable identifier for the model instance. |
| `Label` | `string` | `—` | Display label shown in the UI. |
| `Shortcut` | `string?` | `—` | Text data supplied by the consuming application. |
| `Icon` | `SvgDocument?` | `—` | Structured data supplied by the consuming application. |
| `Danger` | `bool` | `—` | Boolean state or feature flag supplied by the consuming application. |
| `IsSeparator` | `bool` | `—` | Boolean state or feature flag supplied by the consuming application. |
| `IsEnabled` | `bool` | `—` | Boolean state or feature flag supplied by the consuming application. |
| `OnClick` | `Action?` | `—` | Callback invoked when the item is activated. |

### `ArcMotionLevel` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Full` | `0` | Full spring physics and transitions. |
| `Reduced` | `1` | Reduced motion: quick fades, no scale/stretch springs. |
| `Off` | `2` |  |

### `FileNodeStatus` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `None` | `0` |  |
| `Synced` | `1` |  |
| `Syncing` | `2` |  |
| `Modified` | `3` |  |
| `Conflict` | `4` |  |
| `ReadOnly` | `5` |  |
| `Error` | `6` |  |

### `TreeNodeItem` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Stable identifier for the model instance. |
| `Label` | `string` | `—` | Display label shown in the UI. |
| `Icon` | `SvgDocument?` | `—` | Structured data supplied by the consuming application. |
| `Children` | `IReadOnlyList<TreeNodeItem>?` | `—` | Collection data supplied by the consuming application. |
| `HasChildren` | `bool` | `—` | Boolean state or feature flag supplied by the consuming application. |
| `Status` | `FileNodeStatus` | `—` | Structured data supplied by the consuming application. |
| `Badge` | `string?` | `—` | Text data supplied by the consuming application. |
| `Metadata` | `string?` | `—` | Text data supplied by the consuming application. |

## Related

- [Table](/arc/table): Sortable data table with smooth FLIP row reordering, column alignment, striping, hover highlight and row selection.
- [Tree table](/arc/tree-table): Hierarchical collapsible data table with smooth FLIP sorting, row selection and keyboard navigation.
- [Reorderable list](/arc/reorderable-list): Drag-and-drop and keyboard reorderable list with grip handles and move controls.
- [Filter toolbar](/arc/filter-toolbar): Active filter chips paired with a two-step FilterMenu, search input and Clear all.
- [Text filter box](/arc/text-filter-box): Compact text filter input with cycling string comparison operator pill.

## Source

- `src/AwA.Arc.Tables/Tables/TreeView.cs`
- NuGet package: `AwAUI.Arc`
