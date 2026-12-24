---
title: "Dock layout"
summary: "IDE-grade docking workspace with nested resizable split panes, document and tool tabs, auto-hide edge strips, floating windows/cards, MRU Ctrl+Tab switcher and AOT JSON layout persistence."
---

<Demo name="Interactive IDE Workspace" />

## When to use

`DockLayout` orchestrates a full IDE-style workbench around a central `DockDocumentArea` and surrounding tool groups. Users can drag tabs to reorder or re-dock panes via a 5-way compass overlay, float panes as overlay cards or native windows, pin/auto-hide tools to the four edges, cycle panes with `Ctrl+Tab`, and persist layouts as AOT-safe JSON.

- **IDEs, code editors, and studio tools**: host a persistent central document area alongside resizable Explorer, Search, Terminal, Output, and Inspector panels.
- **Trading terminals and observability workbenches**: keep multiple long-lived telemetry, order-book, and chart panes side by side so operators can arrange their own layout.
- **Multi-document applications with state preservation**: moving a `DockPane` between groups or floating windows re-parents the pane model while keeping its content host, scroll position, and selection intact.
- **Serializable user workspaces**: capture splits, proportional weights, active tabs, auto-hide edges, and floating bounds with `SaveLayout()` and restore them on next launch with `LoadLayout()`.

## When not to use

- **Two or three fixed panes that users never reorder or float**: use [Resizable panels](/arc/resizable-panels) for lightweight split containers without tab strips or docking chrome.
- **Single-level view switching**: use [Tabs](/arc/tabs) when switching between sibling views inside one card or page.
- **Transient overlay panels**: use [Popover](/arc/popover), [Drawer](/arc/drawer), or [Dialog](/arc/dialog) for temporary inspectors, confirmations, or forms that dismiss after use.

## Usage

Install `AwAUI.Arc.Dock` and register Arc theme tokens and dock controls once during application startup:

```bash
dotnet add package AwAUI.Arc.Dock
```

```csharp
ArcTheme.Register();
AwA.Arc.Dock.ArcDockControls.Register();
// On your UIRoot mount:
ArcTheme.Attach(root);
```

### Declarative `.awaui` usage

Build a `DockWorkspace` model in code and bind it to `<DockLayout />`:

```xml
@using AwA.Arc.Dock

<div class="h-[520px] w-full">
    <DockLayout Workspace="@_workspace"
                FloatingMode="@DockFloatingMode.Overlay"
                ShowDockIndicators="true"
                OnActivePaneChanged="@HandleActivePaneChanged"
                OnLayoutChanged="@HandleLayoutChanged" />
</div>
```

### Programmatic C# usage

Compose `DockSplit`, `DockGroup`, `DockDocumentArea`, and `DockPane` trees, and use `DockLayoutSerializer.Serialize` / `DockLayoutLoader.TryLoad` (or `SaveLayout()` / `LoadLayout()`) for AOT-safe JSON persistence:

```csharp
using AwA.Arc.Dock;
using AwAUI.UI;

var explorer = new DockPane("explorer", "Explorer", () => new Text("src/"))
{
    Icon = ArcIcons.Folder,
    PreferredEdge = DockEdge.Left,
};
var mainDoc = new DockPane("doc-main", "Program.cs", () => new Text("Console.WriteLine();"))
{
    Icon = ArcIcons.FileCode,
    IsDirty = true,
};
var terminal = new DockPane("terminal", "Terminal", () => new Text("$ dotnet build"))
{
    Icon = ArcIcons.Terminal,
    PreferredEdge = DockEdge.Bottom,
};

var workspace = new DockWorkspace
{
    Root = new DockSplit(
        DockOrientation.Horizontal,
        new DockGroup(DockGroupKind.Tool, explorer) { Size = 24 },
        new DockSplit(
            DockOrientation.Vertical,
            new DockDocumentArea(new DockGroup(DockGroupKind.Document, mainDoc)) { Size = 72 },
            new DockGroup(DockGroupKind.Tool, terminal) { Size = 28 })
        { Size = 76 }),
};

var layout = new DockLayout
{
    Workspace = workspace,
    Class = "w-full h-[520px]",
    OnLayoutChanged = _ => savedJson = layout.SaveLayout(),
};
```

### Drag-to-dock, floating, and auto-hide

- **5-way compass and edge docking**: dragging a tab beyond its strip threshold activates `DockDragSession`, showing center, split (`Left`, `Right`, `Top`, `Bottom`), and workspace edge (`RootLeft`, `RootRight`, `RootTop`, `RootBottom`) drop targets with a live translucent preview rectangle. Set `ShowDockIndicators="false"` to dock using edge proximity without displaying the compass overlay.
- **Floating modes**: `DockFloatingMode.Overlay` renders raised cards inside the layout viewport, `DockFloatingMode.Window` delegates to an `IDockFloatingWindowHost` for native OS windows (falling back to overlay cards when `FloatingWindowHost` is `null` or unsupported), `DockFloatingMode.Auto` respects each `DockFloat.Mode`, and `DockFloatingMode.Disabled` prevents detaching.
- **Auto-hide strips and flyouts**: tool panes can collapse onto any of the four `DockEdge` strips (`Left`, `Right`, `Top`, `Bottom`). Clicking an edge button slides out a `DockAutoHideFlyout` drawer that remembers its `Extent` and restores to its `PreviousGroupId` when pinned back.
- **Workspace locking**: `IsLocked="true"` freezes drag, resize, float, auto-hide, and close actions while preserving pane activation and layout inspection.

## Anatomy and states

1. **Edge auto-hide strips**: four perimeter strips (`Left`, `Right`, `Top`, `Bottom`) hosting collapsed `DockAutoHideEntry` tabs.
2. **Main stage**: recursive `DockSplit` and `DockGroup` tree surrounding the central `DockDocumentArea` (which displays `EmptyDocumentContent` when no documents remain open), or the currently maximized group/pane.
3. **Expanded auto-hide flyout**: raised drawer sliding from the active `DockEdge` with pin and close actions.
4. **Floating layer**: `DockFloat` overlay cards ordered by `ZOrder` (or native OS windows via `FloatingWindowHost`).
5. **Drag indicator overlay & MRU switcher**: translucent drop-zone ghost (`PreviewRect`), optional 5-way compass, and the `Ctrl+Tab` `DockPaneSwitcher` overlay.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the layout root, `Rest` forwards unmatched attributes via `[CaptureUnmatchedAttributes]`, and `OnActivePaneChanged` / `OnLayoutChanged` expose standard C# delegate callbacks.

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

`DockLayout` transitions splitter dragging, auto-hide flyout slides, floating card entrances, and drag preview bounds smoothly while respecting `ArcThemeManager.MotionLevel` (**Full**, **Reduced**, **Off**). Under **Reduced** motion, spatial glides collapse into brief opacity fades; under **Off**, layout transitions snap immediately.

## Accessibility and keyboard

- Each group exposes tabbed navigation and clean focus borders; provide a descriptive `aria-label` on `DockLayout` via `Rest` when multiple workspaces share a page.
- Press `Ctrl+Tab` / `Ctrl+Shift+Tab` anywhere inside the workspace to cycle through panes in Most Recently Used (MRU) order.

### Keyboard interaction

| Key | Action |
| --- | --- |
| `Ctrl+Tab` | Opens the MRU `DockPaneSwitcher` and advances to the previous/next pane while `Ctrl` is held. |
| `Ctrl+Shift+Tab` | Moves backward through the MRU `DockPaneSwitcher` list. |
| `Enter` | Commits the highlighted pane in the MRU switcher. |
| `Escape` | Cancels an active drag session, closes the MRU switcher, collapses an expanded auto-hide flyout, or restores a maximized pane. |

## Responsive and performance notes

- **Proportional sizing**: nested `DockSplit` nodes distribute available container bounds proportionally rather than switching at fixed viewport breakpoints, so `DockLayout` adapts cleanly inside resizeable windows or side-by-side panels.
- **NativeAOT serialization**: `SaveLayout()` and `LoadLayout()` use `DockLayoutSerializer` and `DockLayoutLoader` without reflection, keeping layout persistence trimming-safe and AOT-compatible.

## API reference

Public properties and callbacks on `DockLayout`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `FloatingMode` | `DockFloatingMode` | `DockFloatingMode.Overlay` | Presentation mode for floating containers. |
| `FloatingWindowHost` | `IDockFloatingWindowHost?` | `null` | Optional platform host used to lift `Window` panes into native OS windows; falls back to in-viewport overlay cards when `null` or unsupported. |
| `IsLocked` | `bool` | `false` | Locks all drag, resize, float, auto-hide, and close interactions. |
| `ShowDockIndicators` | `bool` | `true` | Shows the 5-way compass and edge drop indicators during drag operations. |
| `Workspace` | `DockWorkspace?` | `null` | Root docking model owning splits, groups, floats, auto-hide strips, and MRU stack. |
| `EmptyDocumentContent` | `Node?` | `null` | Fallback node rendered inside an empty `DockDocumentArea`. |
| `OnActivePaneChanged` | `Action<DockPane?>?` | `null` | Callback invoked whenever the active pane changes. |
| `OnLayoutChanged` | `Action<DockLayoutChangedEventArgs>?` | `null` | Callback invoked whenever the workspace layout changes. |
| `Class` | `string?` | `null` | Additional Tailwind classes merged onto the dock layout root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `DragSession` | `DockDragSession` | `Active session` | Read-only active drag session state exposed for host inspection and testing. |

## Supporting types

### `DockAutoHideEntry` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Pane` | `DockPane` | `—` | The auto-hidden pane. |
| `Edge` | `DockEdge` | `—` | Edge strip hosting this entry. |
| `Extent` | `double` | `—` | Remembered flyout width (for `Left`/`Right`) or height (for `Top`/`Bottom`) in logical pixels. |
| `PreviousGroupId` | `string?` | `—` | Identifier of the group this pane belonged to before auto-hiding (used when pinning back). |
| `PreviousTabIndex` | `int` | `—` | Tab index within the previous group before auto-hiding. |
| `IsExpanded` | `bool` | `—` | True while this entry's flyout drawer is expanded. |

### `DockDocumentArea` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `LayoutMode` | `DockDocumentLayoutMode` | `—` | Active document layout mode (`Tabbed` or `Mdi`). |
| `MdiWindowStates` | `IReadOnlyDictionary<string, DockMdiWindowState>` | `—` | Per-pane window geometry states when `LayoutMode` is `Mdi`. |
| `Root` | `DockNode?` | `—` | Root node (document `DockGroup` or `DockSplit`) inside this document area. |
| `ChildNodes` | `IEnumerable<DockNode>` | `—` | Enumerates the direct dock tree children inside the document area. |

### `DockDocumentLayoutMode` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Tabbed` | `0` | Documents are arranged as tabbed groups and splits (default). |
| `Mdi` | `1` | Documents are hosted as overlapping draggable/resizable MDI child windows. |

### `DockDragSession` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `IsActive` | `bool` | `—` | True while a drag session is active. |
| `HasPassedThreshold` | `bool` | `—` | True once pointer travel exceeds `DragThreshold`. |
| `DragThreshold` | `float` | `—` | Minimum logical pixel movement before showing dock indicators and committing a drag. |
| `DraggedPane` | `DockPane?` | `—` | The pane being dragged (or active pane of the dragged group). |
| `DraggedGroup` | `DockGroup?` | `—` | The group being dragged when `IsGroupDrag` is true. |
| `SourceGroup` | `DockGroup?` | `—` | Original group the drag started from. |
| `SourceFloat` | `DockFloat?` | `—` | Original floating container if the drag started from a floating card. |
| `IsGroupDrag` | `bool` | `—` | True when dragging an entire group instead of a single tab. |
| `StartPosition` | `Point` | `—` | Pointer position where the drag started (in layout-local coordinates). |
| `CurrentPosition` | `Point` | `—` | Current pointer position (in layout-local coordinates). |
| `HoveredGroup` | `DockGroup?` | `—` | Currently hovered target `DockGroup`, if any. |
| `HoveredGroupRect` | `Rect?` | `—` | Bounds of `HoveredGroup` in layout-local coordinates. |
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
| `Left` | `0` | Left edge auto-hide strip. |
| `Right` | `1` | Right edge auto-hide strip. |
| `Top` | `2` | Top edge auto-hide strip. |
| `Bottom` | `3` | Bottom edge auto-hide strip. |

### `DockFloat` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Stable identifier of this floating window/card. |
| `Title` | `string` | `—` | Explicit title, or falls back to the active pane's title when empty. |
| `Root` | `DockNode?` | `—` | Root dock node inside this floating window (cannot be a `DockDocumentArea`). |
| `X` | `double` | `—` | Horizontal position in logical pixels. |
| `Y` | `double` | `—` | Vertical position in logical pixels. |
| `Width` | `double` | `—` | Width in logical pixels. |
| `Height` | `double` | `—` | Height in logical pixels. |
| `Bounds` | `Rect` | `—` | Bounding rectangle synchronized with `X`, `Y`, `Width`, and `Height`. |
| `ZOrder` | `int` | `—` | Stacking z-order relative to sibling floating cards. |
| `IsMaximized` | `bool` | `—` | Whether this floating container is maximized within the workspace. |
| `Mode` | `DockFloatingMode` | `—` | Presentation mode for this floating container. |
| `Workspace` | `DockWorkspace?` | `—` | Owning `DockWorkspace`, or `null` when detached. |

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
| `Panes` | `IReadOnlyList<DockPane>` | `—` | Ordered panes hosted as tabs in this group. |
| `Kind` | `DockGroupKind` | `—` | Role of this group (`Tool` or `Document`). |
| `IsDocumentGroup` | `bool` | `—` | True when `Kind` is `DockGroupKind.Document`. |
| `IsEmpty` | `bool` | `—` | True when the group contains no panes. |
| `ActivePaneId` | `string?` | `—` | Id of the active pane in this group, or `null` when empty. |
| `ActivePane` | `DockPane?` | `—` | The active `DockPane` in this group, or `null` when empty. |
| `ChildNodes` | `IEnumerable<DockNode>` | `—` | Enumerates child nodes contained in the group. |

### `DockGroupKind` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Tool` | `0` | Tool window group (Explorer, Terminal, Inspector, etc.). |
| `Document` | `1` | Document editor group inside a `DockDocumentArea`. |

### `DockLayoutChangeKind` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Move` | `0` | A pane or group moved to a different group or split position. |
| `Close` | `1` | A pane closed and was removed from the workspace. |
| `Open` | `2` | A new pane was opened in the workspace. |
| `Float` | `3` | A pane or group detached into a floating window or card. |
| `Dock` | `4` | A floating container re-docked back into the main workspace tree. |
| `AutoHide` | `5` | A tool pane collapsed onto an outer auto-hide edge strip. |
| `Pin` | `6` | An auto-hidden pane was pinned back into a docked group. |
| `Resize` | `7` | A split divider or floating container was resized. |
| `Activate` | `8` | The active pane selection changed. |
| `Maximize` | `9` | A group or pane expanded to fill the workspace stage. |
| `Restore` | `10` | A maximized group or pane restored to its normal bounds. |
| `Reorder` | `11` | Tabs within a group were reordered. |
| `Load` | `12` | A serialized layout snapshot was loaded into the workspace. |
| `Structure` | `13` | General structural mutation of the workspace tree. |

### `DockLayoutChangedEventArgs` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Kind` | `DockLayoutChangeKind` | `—` | Classification of the layout mutation that occurred. |
| `Pane` | `DockPane?` | `—` | Primary `DockPane` involved in the layout change, if applicable. |

## Related

- [Resizable panels](/arc/resizable-panels): Fixed row or column of resizable panes without tab strips or docking.
- [Tabs](/arc/tabs): Lightweight single-level view switcher inside cards and settings pages.
- [Ribbon](/arc/ribbon): Responsive Office-style command ribbon often paired above a `DockLayout` workbench.
- [Workflow canvas](/arc/workflow-canvas): Interactive node-graph workflow editor with typed ports, Bézier/orthogonal edges, minimap, zoom controls, auto-layout, clipboard and undo/redo.
- [DataGrid (Spreadsheet)](/arc/spreadsheet-grid): Virtualized spreadsheet-grade data grid supporting 10k+ rows, pinned columns/rows, grouping, inline editing, smart fill series, find and CSV/TSV/JSON/XLSX export.

## Source

- `src/AwA.Arc.Dock/Components/DockLayout.cs`
- NuGet package: `AwAUI.Arc.Dock`
