---
title: "Tree view"
summary: "Hierarchical collapsible navigation tree with accordion springs, gliding selection pill, file-type icon tints, lazy loading, drag-and-drop, and context menus."
---

<Demo name="File tree" />

## When to use

`TreeView` presents nested items—folders, files, documentation sections, or account hierarchies—in a collapsible navigation tree. It features smooth accordion expand/collapse row springs, a gliding selection highlight pill, OKLAB file-type icon tints (`.cs`/`.ts`/`.tsx`, `.css`/`.awaui`, `.md`, `.json`), `FileNodeStatus` badges, optional ancestor-preserving search (`ShowSearch`), async lazy child loading (`LoadChildrenAsync`), drag-and-drop reparenting (`Draggable`), and per-node context menus (`ContextMenuItems`).

- **Repository and file explorers**: Browse source folders beside a [Code block](/arc/code-block) or [Code editor](/arc/code-editor), where file extensions automatically pick up subtle semantic tints and git/sync status indicators (`FileNodeStatus`).
- **Documentation and knowledge-base sidebars**: Nest multi-level guides in uncontrolled mode (`DefaultExpandedIds` without `SelectedId`) or link selection to the active page URL.
- **Workspace resource trees with drag-and-drop**: Enable `Draggable="true"` with `CanDrop` validation and `OnMoveNode` callbacks to let users reorganize folders and files directly.
- **Lazy directory loading**: Mark remote folders with `HasChildren: true` and provide `LoadChildrenAsync` to load subtrees on demand with built-in retry support.

## When not to use

- **Nested records that also carry tabular columns** (size, owner, cost, or sortable numbers): Use [Tree table](/arc/tree-table).
- **Inspecting or searching a JSON payload by key and JSONPath**: Use [JSON viewer](/arc/json-viewer).
- **A flat sequence that users manually reorder**: Use [Reorderable list](/arc/reorderable-list).
- **A few collapsible prose or settings sections**: Use [Accordion](/arc/accordion).
- **Showing the current ancestor path at the top of a page**: Use [Breadcrumb](/arc/breadcrumb).

## Usage

Install `AwAUI.Arc` and make sure Arc theme tokens and table controls are registered once during application startup:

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

### Programmatic C# usage

```csharp
var tree = new TreeView
{
    DefaultExpandedIds = ["src", "pickers"],
    SelectedId = "color-picker",
    ShowGuides = true,
    ShowIcons = true,
    SelectedIdChanged = id => LoadFilePreview(id),
    Items =
    [
        new TreeNodeItem("src", "src/AwA.Arc", ArcIcons.Folder,
        [
            new TreeNodeItem("pickers", "Pickers", ArcIcons.Folder,
            [
                new TreeNodeItem("calendar", "Calendar.cs", ArcIcons.FileCode, Status: FileNodeStatus.Synced),
                new TreeNodeItem("color-picker", "ColorPicker.cs", ArcIcons.FileCode, Status: FileNodeStatus.Modified),
            ]),
        ]),
    ],
};
```

### Anatomy

1. **Optional search header** (`ShowSearch`, `SearchPlaceholder`, `FilterQuery`): Built-in ancestor-preserving filter input above the tree displaying `DirectFilterMatchCount` and `EmptyMessage` when no nodes match.
2. **Row slot & gliding selection pill** (`38 px` slot height / `36 px` item height): A floating `ArcMotionPresets.Morph` highlight pill glides vertically between rows when `SelectedId` changes, without rebuilding the DOM.
3. **Branch indent & guide hairlines** (`ShowGuides`): Vertical hairlines connect nested children to their parent folders, revealing smoothly on expand.
4. **Rotating chevron & file-type icon** (`ShowIcons`): Chevrons rotate smoothly (`0° ↔ 90°`) on expand/collapse; folder icons pop (`scale 0.6 → 1`) and code/style/markdown/json extensions receive OKLAB icon tints.
5. **Status badge, pill badge & metadata** (`TreeNodeItem.Status`, `Badge`, `Metadata`): Optional trailing file sync status indicators (`FileNodeStatus`), badges, or muted metadata labels.

### Docs repository browser

Omit `SelectedId` to use `TreeView` in lightweight uncontrolled mode for documentation sidebars and navigation panels while keeping `DefaultExpandedIds` focused on the active path.

<Demo name="Docs repository browser" />

```csharp
new TreeView
{
    Items = docsItems,
    DefaultExpandedIds = ["docs", "components"],
};
```

### Search, lazy loading, drag-and-drop & context menus

- **Built-in search**: Set `ShowSearch="true"` (or drive `FilterQuery` / `FilterQueryChanged` externally) to filter rows while preserving ancestor folders; call `SetFilterQuery(query)` programmatically.
- **Lazy loading**: Set `TreeNodeItem.HasChildren = true` and `LoadChildrenAsync`; call `RetryLoadChildrenAsync(id)` or `ReloadChildrenAsync(id)` when needed.
- **Drag-and-drop & context menus**: Enable `Draggable="true"` with `CanDrop` and `OnMoveNode`, or provide `ContextMenuItems` (invoked on right-click, `Ctrl+Click`, `Shift+F10`, or the `ContextMenu` key).

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- **Accordion row springs & staggered slides**: Expanding or collapsing folders animates row heights (`0 ↔ 38 px` via `ArcMotionPresets.Smooth`), slides child rows horizontally (`x: -6 px → 0` with `35 ms` stagger), pops folder icons (`scale 0.6 → 1`), and turns chevrons (`0° ↔ 90°`) with zero per-frame DOM rebuilds.
- **Gliding selection pill**: Changing `SelectedId` glides the highlight pill smoothly to the newly selected row via `ArcMotionPresets.Morph`.
- Honors `ArcThemeManager.MotionLevel` (and `MotionLevel`): **Full** plays all springs and staggers, **Reduced** updates rows with quick fades and no spatial springs, and **Off** snaps immediately with zero timers.

## Accessibility and keyboard

- **ARIA attributes**: Exposes `aria-expanded`, `aria-selected`, `aria-level`, `aria-busy` (during async child loading), `aria-label`, and `aria-hidden` on decorative icons and guide hairlines.
- **Keyboard focus & context menu**: Full WAI-ARIA tree keyboard navigation plus `Shift+F10` / `ContextMenu` support when `ContextMenuItems` is supplied.

### Keyboard interaction

| Key | Action |
| --- | --- |
| `ArrowDown` / `ArrowUp` | Moves focus to the next or previous visible row (wrapping around list ends). |
| `ArrowRight` | Expands a collapsed folder, or moves focus to its first child when already expanded. |
| `ArrowLeft` | Collapses an expanded folder, or moves focus to its parent folder. |
| `Home` / `End` | Jumps focus to the first or last visible row. |
| `Shift+F10` / `ContextMenu` | Opens the node context menu when `ContextMenuItems` is configured. |
| `Escape` | Cancels an active drag-and-drop operation when dragging. |

## API reference

Public properties and callbacks on `TreeView`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Draggable` | `bool` | `false` | Enables drag-and-drop move/reparent between directories. |
| `EmptyMessage` | `string` | `"No matching items."` | Message shown when the tree is empty or no items match the search filter. |
| `FilterQuery` | `string?` | `null` | Controlled search filter query. When null, filtering is managed internally. |
| `MotionLevel` | `ArcMotionLevel?` | `null` | Optional per-instance motion level override. |
| `SearchPlaceholder` | `string` | `"Search files..."` | Placeholder text for the built-in search input. |
| `SelectedId` | `string?` | `null` | Controlled selected item ID. Leave null for uncontrolled mode. |
| `ShowGuides` | `bool` | `true` | Shows subtle vertical parent branch guide hairlines. |
| `ShowIcons` | `bool` | `true` | Shows folder and file icons with file-type OKLAB tints. |
| `ShowSearch` | `bool` | `false` | Shows a built-in ancestor-preserving search input above the tree. |
| `DefaultExpandedIds` | `IReadOnlyCollection<string>?` | `null` | Item IDs expanded on initial render. |
| `Items` | `IReadOnlyList<TreeNodeItem>` | `[]` | Root tree items supporting recursive `Children`, icons, and status badges. |
| `CanDrop` | `Func<TreeNodeItem, TreeNodeItem?, bool>?` | `null` | Optional validation callback `(draggedNode, targetParentOrNull) => allowDrop` for drag-and-drop reparenting. |
| `ContextMenuItems` | `Func<TreeNodeItem, IReadOnlyList<ArcMenuItem>>?` | `null` | Optional per-node context menu item factory invoked on right-click or `Shift+F10`/`ContextMenu`. |
| `FilterQueryChanged` | `Action<string>?` | `null` | Invoked when the search query changes. |
| `LoadChildrenAsync` | `Func<TreeNodeItem, CancellationToken, Task<IReadOnlyList<TreeNodeItem>>>?` | `null` | Async callback invoked when expanding a node whose `HasChildren` is true and children are not yet loaded. |
| `OnMoveNode` | `Action<TreeNodeItem, TreeNodeItem?>?` | `null` | Invoked when a node is moved to a new parent directory (or `null` for root). |
| `OnReady` | `Action<TreeView>?` | `null` | Optional lifecycle callback invoked once mounted. |
| `SelectedIdChanged` | `Action<string>?` | `null` | Callback fired whenever a tree node is selected. |
| `Class` | `string?` | `null` | Additional Tailwind classes merged onto the tree panel. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `ContextMenuNodeId` | `string?` | `null` | Read-only ID of the node whose context menu is currently open. |
| `DirectFilterMatchCount` | `int` | `0` | Read-only count of direct search matches in the most recent build. |

## Supporting types

### `ArcMenuItem` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string?` | `null` | Optional unique identifier for the context menu item. |
| `Label` | `string` | `—` | Display text shown for the menu action. |
| `Shortcut` | `string?` | `null` | Optional trailing keyboard shortcut hint text. |
| `Icon` | `SvgDocument?` | `null` | Optional leading icon rendered beside `Label`. |
| `Danger` | `bool` | `false` | Styles the menu item with destructive danger foreground tokens. |
| `IsSeparator` | `bool` | `false` | Renders a horizontal divider line instead of an interactive item. |
| `IsEnabled` | `bool` | `true` | Controls whether the menu item can be clicked or activated. |
| `OnClick` | `Action?` | `null` | Callback invoked when the menu item is activated. |

### `ArcMotionLevel` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Full` | `0` | Full spring physics for accordion rows, chevrons, and gliding selection pill. |
| `Reduced` | `1` | Reduced motion: quick fades without scale, stagger, or height springs. |
| `Off` | `2` | Immediate state updates with all animation timers disabled. |

### `FileNodeStatus` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `None` | `0` | No status indicator badge displayed. |
| `Synced` | `1` | Item is clean and synchronized with its source. |
| `Syncing` | `2` | Item is actively syncing or indexing. |
| `Modified` | `3` | Item has unsaved or uncommitted local modifications. |
| `Conflict` | `4` | Item has merge or sync conflicts requiring resolution. |
| `ReadOnly` | `5` | Item is locked or read-only. |
| `Error` | `6` | Item encountered a validation, build, or sync error. |

### `TreeNodeItem` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Stable unique node identifier used for expansion, selection, and animations. |
| `Label` | `string` | `—` | Primary node label (file extensions drive automatic OKLAB icon tinting). |
| `Icon` | `SvgDocument?` | `null` | Optional custom icon overriding the default folder/file icon. |
| `Children` | `IReadOnlyList<TreeNodeItem>?` | `null` | Optional nested child items making this node a folder. |
| `HasChildren` | `bool` | `false` | Enables async lazy-loading via `LoadChildrenAsync` when `Children` is empty. |
| `Status` | `FileNodeStatus` | `FileNodeStatus.None` | Optional file sync/git status badge rendered at the trailing edge. |
| `Badge` | `string?` | `null` | Optional custom pill badge text displayed beside the node. |
| `Metadata` | `string?` | `null` | Optional secondary muted metadata text (such as file size or timestamp). |

## Related

- [Tree table](/arc/tree-table): Hierarchical multi-column data table with sorting, aggregation, and tri-state selection.
- [Code block](/arc/code-block): Read-only code viewer commonly placed beside `TreeView` for file previews.
- [JSON viewer](/arc/json-viewer): Collapsible JSON inspector with syntax coloring and JSONPath copy actions.
- [Accordion](/arc/accordion): Collapsible prose/content sections without a deep tree model.
- [Breadcrumb](/arc/breadcrumb): Horizontal ancestor path bar for current page location.

## Source

- `src/AwA.Arc.Tables/Tables/TreeView.cs`
- NuGet package: `AwAUI.Arc`
