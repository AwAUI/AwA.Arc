---
title: "Dock layout"
summary: "IDE-grade docking workspace with split panes, document tabs, auto-hide strips, floating windows, MRU switcher and AOT JSON layout persistence."
---

<Demo name="Interactive IDE Workspace" />

## When to use

`DockLayout` — IDE-grade docking workspace with split panes, document tabs, auto-hide strips, floating windows, MRU switcher and AOT JSON layout persistence.

- Use when you need IDE-grade docking workspace with split panes, document tabs, auto-hide strips, floating windows, MRU switcher and AOT JSON layout persistence.
- **IDE and desktop workbenches**: compose dockable panes, command ribbons, node-graph editors, or spreadsheet-grade grids.
- **Agent-driven UI surfaces**: render declarative protocol payloads with two-way data bindings and typed action dispatch.
- **Long-form block authoring**: edit rich documents with code blocks, tables, and live Markdown/HTML round-tripping.

## When not to use

- Do not choose this only for visual novelty when a simpler sibling primitive or block satisfies the same user intent.

## Usage

Install `AwAUI.Arc.Dock` and make sure Arc theme tokens and controls are registered once during application startup:

```bash
dotnet add package AwAUI.Arc.Dock
```

```csharp
ArcTheme.Register();
AwA.Arc.Dock.ArcDockControls.Register();
// On your UIRoot mount:
ArcTheme.Attach(root);
```

## Anatomy and states

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Accessibility and keyboard

- Top-level IDE-style docking layout component: orchestrates the four auto-hide edge strips, recursive split/group/document workspace tree, maximized pane/group view, floating windows/cards, expanded auto-hide flyout drawer, drag-and-drop indicator overlay, MRU DockPaneSwitcher, and workspace keyboard shortcuts (`Ctrl+Tab`, `Ctrl+Shift+Tab`, `Escape`).
- Provide a descriptive `aria-label` (via `Rest` or `Attributes`) whenever a trigger uses an icon without visible text.

### Keyboard interaction

| Key | Action |
| --- | --- |
| `Enter` | Activates the focused control or confirms the current selection. |
| `Escape` | Closes the active overlay, cancels editing, or clears transient focus. |
| `Tab` / `Shift+Tab` | Moves keyboard focus forward or backward through focusable controls. |

## Responsive and performance notes

- **Responsive**: IDE-grade docking workspace with split panes, document tabs, auto-hide strips, floating windows, MRU switcher and AOT JSON layout persistence.
- **Responsive**: Top-level IDE-style docking layout component: orchestrates the four auto-hide edge strips, recursive split/group/document workspace tree, maximized pane/group view, floating windows/cards, expanded auto-hide flyout drawer, drag-and-drop indicator overlay, MRU DockPaneSwitcher, and workspace keyboard shortcuts (`Ctrl+Tab`, `Ctrl+Shift+Tab`, `Escape`).

## API reference

Public properties and callbacks on `DockLayout`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `FloatingMode` | `DockFloatingMode` | `DockFloatingMode.Overlay` | Presentation mode for floating containers. |
| `FloatingWindowHost` | `IDockFloatingWindowHost?` | `null` | Optional platform host used to lift Window panes into native OS windows. When `null` or SupportsNativeWindows is `false`, DockLayout falls back to the built-in in-viewport overlay cards. |
| `IsLocked` | `bool` | `false` | Locks all drag, resize, float, auto-hide, and close interactions. |
| `ShowDockIndicators` | `bool` | `true` | Shows the 5-way compass and edge drop indicators during drag operations (default true). |
| `Workspace` | `DockWorkspace?` | `null` | Root docking model owning splits, groups, floats, auto-hide strips and MRU stack. |
| `EmptyDocumentContent` | `Node?` | `null` | Fallback node rendered inside an empty DockDocumentArea. |
| `OnActivePaneChanged` | `Action<DockPane>?` | `null` | Callback invoked whenever the active pane changes. |
| `OnLayoutChanged` | `Action<DockLayoutChangedEventArgs>?` | `null` | Callback invoked whenever the workspace layout changes. |
| `Class` | `string?` | `null` | Additional Tailwind classes merged onto the dock layout root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `DragSession` | `DockDragSession` | `not extracted` | Read-only drag session state exposed by the component. |

## Supporting types

### `DockAutoHideEntry` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Pane` | `DockPane` | `—` | The auto-hidden pane. |
| `Edge` | `DockEdge` | `—` | Edge strip hosting this entry. |
| `Extent` | `double` | `—` | Remembered flyout width (for Left/Right) or height (for Top/Bottom) in logical pixels. |
| `PreviousGroupId` | `string?` | `—` | Id of the group this pane belonged to before auto-hiding (used when pinning back). |
| `PreviousTabIndex` | `int` | `—` | Tab index within the previous group before auto-hiding. |
| `IsExpanded` | `bool` | `—` | True while this entry's flyout drawer is expanded. |

### `DockDocumentArea` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `LayoutMode` | `DockDocumentLayoutMode` | `—` | Active document layout mode (Tabbed or Mdi). |
| `MdiWindowStates` | `IReadOnlyDictionary<string, DockMdiWindowState>` | `—` | Collection data supplied by the consuming application. |
| `Root` | `DockNode?` | `—` | Root node (document DockGroup or DockSplit) inside this document area. |
| `ChildNodes` | `IEnumerable<DockNode>` | `—` | Collection data supplied by the consuming application. |

### `DockDocumentLayoutMode` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Tabbed` | `0` | Documents are arranged as tabbed groups and splits (default). |
| `Mdi` | `1` | Documents are hosted as overlapping draggable/resizable MDI child windows. |

### `DockDragSession` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `IsActive` | `bool` | `—` | True while a drag session is active. |
| `HasPassedThreshold` | `bool` | `—` | True once pointer travel exceeds DragThreshold. |
| `DragThreshold` | `float` | `—` | Minimum logical pixel movement before showing dock indicators and committing a drag. |
| `DraggedPane` | `DockPane?` | `—` | The pane being dragged (or active pane of the dragged group). |
| `DraggedGroup` | `DockGroup?` | `—` | The group being dragged when IsGroupDrag is true. |
| `SourceGroup` | `DockGroup?` | `—` | Original group the drag started from. |
| `SourceFloat` | `DockFloat?` | `—` | Original floating container if the drag started from a floating card. |
| `IsGroupDrag` | `bool` | `—` | True when dragging an entire group instead of a single tab. |
| `StartPosition` | `Point` | `—` | Pointer position where the drag started (in layout-local coordinates). |
| `CurrentPosition` | `Point` | `—` | Current pointer position (in layout-local coordinates). |
| `HoveredGroup` | `DockGroup?` | `—` | Currently hovered target DockGroup, if any. |
| `HoveredGroupRect` | `Rect?` | `—` | Bounds of HoveredGroup in layout-local coordinates. |
| `WorkspaceRect` | `Rect` | `—` | Bounds of the overall dock workspace host in layout-local coordinates. |
| `ComputedDropZone` | `DockDropZone` | `—` | Computed drop zone based on pointer position or explicit compass hover. |
| `PreviewRect` | `Rect?` | `—` | Computed translucent preview ghost rectangle in layout-local coordinates. |
| `TargetTabIndex` | `int?` | `—` | Optional target tab index when dropping into a group's tab strip. |
| `PointerId` | `long` | `—` | Pointer ID captured for this drag session. |

### `DockDropZone` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Center` | `0` | Join the hovered group as a tab. |
| `Left` | `1` | Split the hovered group and dock to its left. |
| `Right` | `2` | Split the hovered group and dock to its right. |
| `Top` | `3` | Split the hovered group and dock above it. |
| `Bottom` | `4` | Split the hovered group and dock below it. |
| `RootLeft` | `5` | Dock along the outer left edge of the entire workspace. |
| `RootRight` | `6` | Dock along the outer right edge of the entire workspace. |
| `RootTop` | `7` | Dock along the outer top edge of the entire workspace. |
| `RootBottom` | `8` | Dock along the outer bottom edge of the entire workspace. |
| `Float` | `9` | Detach into a floating window or card. |

### `DockEdge` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Left` | `0` | Split the hovered group and dock to its left. |
| `Right` | `1` | Split the hovered group and dock to its right. |
| `Top` | `2` | Split the hovered group and dock above it. |
| `Bottom` | `3` | Split the hovered group and dock below it. |

### `DockFloat` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Stable identifier of this floating window/card. |
| `Title` | `string` | `—` | Explicit title, or falls back to the active pane's title when empty. |
| `Root` | `DockNode?` | `—` | Root dock node inside this floating window (cannot be a DockDocumentArea). |
| `X` | `double` | `—` | Horizontal position in logical pixels. |
| `Y` | `double` | `—` | Vertical position in logical pixels. |
| `Width` | `double` | `—` | Width in logical pixels. |
| `Height` | `double` | `—` | Height in logical pixels. |
| `Bounds` | `Rect` | `—` | Bounding rectangle synchronized with X, Y, Width, and Height. |
| `ZOrder` | `int` | `—` | Stacking z-order relative to sibling floating cards. |
| `IsMaximized` | `bool` | `—` | Whether this floating container is maximized within the workspace. |
| `Mode` | `DockFloatingMode` | `—` | Presentation mode for this floating container. |
| `Workspace` | `DockWorkspace?` | `—` | Owning DockWorkspace, or null when detached. |

### `DockFloatingMode` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Auto` | `0` | Automatically selects overlay cards or native windows depending on host capabilities. |
| `Window` | `1` | Prefers dedicated floating window presentation. |
| `Overlay` | `2` | Renders floating panes as raised overlay cards inside the layout bounds. |
| `Disabled` | `3` | Disables floating panes. |

### `DockGroup` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Panes` | `IReadOnlyList<DockPane>` | `—` | Collection data supplied by the consuming application. |
| `Kind` | `DockGroupKind` | `—` | Role of this group (Tool or Document). |
| `IsDocumentGroup` | `bool` | `—` | Boolean state or feature flag supplied by the consuming application. |
| `IsEmpty` | `bool` | `—` | Boolean state or feature flag supplied by the consuming application. |
| `ActivePaneId` | `string?` | `—` | Id of the active pane in this group, or null when empty. |
| `ActivePane` | `DockPane?` | `—` | The active DockPane in this group, or null when empty. |
| `ChildNodes` | `IEnumerable<DockNode>` | `—` | Collection data supplied by the consuming application. |

### `DockGroupKind` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Tool` | `0` | Tool window group (Explorer, Terminal, Inspector, etc.). |
| `Document` | `1` | Document editor group inside a DockDocumentArea. |

### `DockLayoutChangeKind` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Move` | `0` |  |
| `Close` | `1` |  |
| `Open` | `2` |  |
| `Float` | `3` | Detach into a floating window or card. |
| `Dock` | `4` |  |
| `AutoHide` | `5` |  |
| `Pin` | `6` |  |
| `Resize` | `7` |  |
| `Activate` | `8` |  |
| `Maximize` | `9` |  |
| `Restore` | `10` |  |
| `Reorder` | `11` |  |
| `Load` | `12` |  |
| `Structure` | `13` |  |

### `DockLayoutChangedEventArgs` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Kind` | `DockLayoutChangeKind` | `—` | Structured data supplied by the consuming application. |
| `Pane` | `DockPane?` | `—` | Structured data supplied by the consuming application. |

## Related

- [Ribbon](/arc/ribbon): Responsive Office-style command ribbon with contextual tabs, Quick Access Toolbar, progressive collapse priorities and minimized mode.
- [Workflow canvas](/arc/workflow-canvas): Interactive node-graph workflow editor with typed ports, Bézier/orthogonal edges, minimap, zoom controls, auto-layout, clipboard and undo/redo.
- [Rich text editor](/arc/rich-text-editor): Structured block-based rich text editor with formatting toolbar, syntax-highlighted code blocks, tables, task lists and Markdown/HTML round-trip.
- [DataGrid (Spreadsheet)](/arc/spreadsheet-grid): Virtualized spreadsheet-grade data grid supporting 10k+ rows, pinned columns/rows, grouping, inline editing, smart fill series, find and CSV/TSV/JSON/XLSX export.
- [A2UI surface](/arc/a2ui-surface): Agent-driven declarative UI protocol (A2UI v1.0) renderer with Basic & Arc catalogs, JSON Pointer two-way bindings, functions and outbound action dispatch.

## Source

- `src/AwA.Arc.Dock/Components/DockLayout.cs`
- NuGet package: `AwAUI.Arc.Dock`
