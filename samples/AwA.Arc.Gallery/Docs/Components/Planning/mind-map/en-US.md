---
title: "Mind map"
summary: "Interactive mind map supporting Radial, Balanced, TreeRight, and TreeLeft layouts, inline node editing, undo/redo history, cycle-guarded drag reparenting, AOT-safe JSON persistence, and SVG export."
---

<Demo name="Balanced & radial mind map" />

## When to use

`MindMap` organizes hierarchical ideas, architecture outlines, and brainstorming trees around a central root topic with four automatic layout algorithms (`Radial`, `Balanced`, `TreeRight`, `TreeLeft`). Users can double-click or press `F2` to edit nodes inline, insert child or sibling branches, drag nodes onto other topics to reparent subtrees safely (blocked automatically on cycles), pan and zoom the canvas, step through `Undo` / `Redo` history, and export curved cubic-Bézier SVG diagrams or AOT-safe JSON documents.

- **Product discovery & brainstorming boards**: rapidly capture ideas with `Tab` (add child) and `Enter` (add sibling), then toggle between `Balanced` and `Radial` views without manually positioning nodes.
- **System architecture & documentation outlines**: structure subsystems with custom node `Color` accents and `Note` metadata, collapsing completed branches via per-node `−` / `+` buttons.
- **Persisted diagram workflows**: call `SaveJson()` / `LoadJson()` (`MindMapDocument.ToJson()` / `FromJson()`) to store mind maps without runtime reflection under NativeAOT, or `ExportSvg()` to download clean vector graphics.

## When not to use

- **Strict reporting chains with custom card templates and search filtering**: use [Org chart](/arc/org-chart) when nodes need multi-line titles, badges, custom `RenderNode` cards, and live query highlighting.
- **Multi-step automation or agent node graphs with arbitrary wiring**: use [Workflow canvas](/arc/workflow-canvas) for non-tree directed flowcharts.
- **AI reasoning step trees**: use [Reasoning tree](/arc/reasoning-tree) for model thought-branch inspection.
- **Compact expandable outline list**: use [Tree view](/arc/tree-view) inside sidebars or file browsers.

## Usage

Install `AwAUI.Arc.Planning` and register Arc theme tokens and planning controls once during application startup:

```bash
dotnet add package AwAUI.Arc.Planning
```

```csharp
ArcTheme.Register();
AwA.Arc.Planning.ArcPlanningControls.Register();
// On your UIRoot mount:
ArcTheme.Attach(root);
```

### Declarative `.awaui` usage

```xml
@using AwA.Arc.Planning

<MindMap Document="@_doc"
         Height="420"
         OnDocumentChange="@HandleDocumentChange"
         OnExportSvg="@HandleExportSvg" />

@code {
    readonly MindMapDocument _doc = new(
        "root",
        MindMapLayoutMode.Balanced,
        [
            new("root", null, "AwA.Arc Architecture"),
            new("core", "root", "Core & Tokens", Order: 0),
            new("controls", "root", "Controls", Order: 1),
            new("planning", "controls", "Planning Suite", Order: 0),
            new("reporting", "controls", "Reporting & Print", Order: 1),
        ]);

    void HandleDocumentChange(MindMapDocument updated) { }
    void HandleExportSvg(string svgMarkup) { }
}
```

### Programmatic C# usage

```csharp
using AwA.Arc.Planning;

var map = new MindMap
{
    Document = new MindMapDocument(
        RootId: "root",
        Layout: MindMapLayoutMode.Radial,
        Nodes:
        [
            new("root", null, "Q4 Launch Plan"),
            new("eng", "root", "Engineering", Order: 0),
            new("docs", "root", "Documentation", Order: 1),
            new("perf", "eng", "AOT Benchmarks", Order: 0, Note: "Verify zero reflection warnings"),
        ]),
    Height = 480.0,
    OnNodeSelect = node => Console.WriteLine(node?.Text),
    OnDocumentChange = doc => SaveJson(doc.ToJson()),
};
```

## Anatomy and states

`MindMap` combines a top editing toolbar with a pannable, zoomable stage (`[data-slot="arc-mindmap-stage"]`) containing an SVG edge layer and positioned pill nodes (`[data-slot="arc-mindmap-node"]`):

1. **Toolbar**: includes a `SegmentedControl` for `Radial`, `Balanced`, `Right` (`TreeRight`), and `Left` (`TreeLeft`) layouts, **Child**, **Sibling**, and **Delete** mutation buttons, **Undo** / **Redo** history controls, **Fit** (`FitToView()`), and **SVG** (`ExportSvg()`).
2. **Curved Bézier edge overlay**: renders smooth cubic-Bézier `<path>` curves connecting parent and child ports in an `aria-hidden="true"` `Svg` overlay.
3. **Topic pill nodes**: the root node (`Depth == 0`) uses `--arc-accent` fill with `--arc-accent-foreground` text; child branches render surface pills with optional collapse toggles (`[data-slot="arc-mindmap-toggle"]`) when `HasChildren` is `true`.

### Interaction states

- **Selected**: highlights the focused node with `--arc-accent` border and `--arc-focus-ring` halo.
- **Inline editing (`EditingNodeId`)**: double-clicking a node (within `400ms`) or pressing `F2` swaps the node text for an inline small `Input` (`Enter` commits, `Escape` cancels).
- **Drag-to-reparent**: dragging one node and releasing over another invokes `ReparentNode`, which validates against cycles via `MindMapEngine.CanReparent` before recording an undo snapshot.
- **Read-only (`ReadOnly`)**: disables Child, Sibling, Delete, inline editing, and drag reparenting while keeping layout switching, collapse/expand, pan/zoom, Fit, and SVG export enabled.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by `MindMap` and `AwAUI.Arc.Planning`:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-focus-ring`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`, `--arc-surface-raised`

## Motion

- Stage pan (`_panX`, `_panY`) and zoom (`_zoom` clamped to `0.3..2.5`) update the world container transform directly during pointer drag and wheel input.
- Toolbar actions follow `ArcThemeManager.MotionLevel` via `arc-planning.css`, disabling button transitions when **Reduced** or **Off** is active.

## Accessibility and keyboard

- **Semantic roles**: the root exposes `role="tree"` with `aria-label` (`AriaLabel`, default `"Mind map"`); each topic node exposes `role="treeitem"` and `TabIndex="0"`; decorative connector SVG paths carry `aria-hidden="true"`.
- **Live announcements**: adding children/siblings, deleting subtrees, undoing, and redoing announce actions through `[data-slot="arc-planning-announcer"]` (`role="status"`, `aria-live="polite"`).
- **Toggle labels**: collapse buttons carry `"Expand {Text}"` / `"Collapse {Text}"` `aria-label` attributes.

### Keyboard interaction

| Key | Action |
| --- | --- |
| `Tab` | Adds a child topic under the selected node (when stage is focused and not `ReadOnly`). |
| `Enter` | Adds a sibling topic next to the selected node (or commits text when editing inline). |
| `F2` | Enters inline editing mode on the selected node. |
| `Escape` | Cancels active inline editing without saving changes. |
| `Delete` / `Backspace` | Deletes the selected node and its subtree (root node cannot be deleted). |
| `Ctrl+Z` / `Cmd+Z` | Undoes the last document mutation via `MindMapHistory`. |
| `Ctrl+Shift+Z` / `Cmd+Shift+Z` / `Ctrl+Y` | Redoes the previously undone mutation. |

## Responsive and performance notes

- **Responsive**: `FitToView` measures the rendered stage `BoundingRect` and scales the graph (`0.3..1.5`) to center all visible nodes with `56px` padding.
- **Performance**: `MindMapHistory` stores immutable `MindMapDocument` snapshots (capped at `100` entries by default) and `MindMapDocument.ToJson()` / `FromJson()` serialize through source-generated `PlanningJsonContext` with zero reflection.

## API reference

Public properties, read-only state, and callbacks on `MindMap`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Document` | `MindMapDocument?` | `null` | Root ID, layout mode, and immutable node collection. |
| `ReadOnly` | `bool` | `false` | Disables adding, deleting, inline editing, and drag-to-reparent. |
| `Height` | `double` | `480` | Stage height in logical pixels (clamped to `>= 200`). |
| `AriaLabel` | `string` | `"Mind map"` | Accessible name exposed on the root `tree` element. |
| `OnDocumentChange` | `Action<MindMapDocument>?` | `null` | Invoked whenever nodes, text, collapse state, or layout change (including Undo/Redo). |
| `OnNodeSelect` | `Action<MindMapNode?>?` | `null` | Invoked when a topic node is clicked and selected. |
| `OnExportSvg` | `Action<string>?` | `null` | Receives the generated SVG markup string when `ExportSvg()` runs. |
| `CurrentDocument` | `MindMapDocument` | `—` | Read-only current `MindMapDocument` including local edits. |
| `SelectedNodeId` | `string?` | `—` | Read-only identifier of the currently selected node. |
| `EditingNodeId` | `string?` | `—` | Read-only identifier of the node currently in inline edit mode, or `null`. |
| `CanUndo` | `bool` | `—` | Read-only indicator of whether the undo stack has entries. |
| `CanRedo` | `bool` | `—` | Read-only indicator of whether the redo stack has entries. |
| `Zoom` | `double` | `—` | Read-only current zoom scale (`0.3..2.5`). |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## Supporting types

### `MindMapLayoutMode` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Radial` | `0` | Distributes top-level branches radially around the centered root topic. |
| `Balanced` | `1` | Splits top-level branches evenly to the left and right of the root topic. |
| `TreeRight` | `2` | Expands all branches outward to the right of the root topic. |
| `TreeLeft` | `3` | Expands all branches outward to the left of the root topic. |

### `MindMapDocument` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `RootId` | `string` | `—` | Identifier of the central root topic node. |
| `Layout` | `MindMapLayoutMode` | `—` | Active auto-layout mode (`Radial`, `Balanced`, `TreeRight`, or `TreeLeft`). |
| `Nodes` | `IReadOnlyList<MindMapNode>` | `—` | Flat list of nodes linked by `ParentId`. |

### `MindMapNode` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Unique node identifier. |
| `ParentId` | `string?` | `—` | Parent node ID, or `null` for the root node. |
| `Text` | `string` | `—` | Display text rendered inside the topic pill. |
| `Color` | `Color?` | `null` | Optional custom branch stroke/accent color. |
| `Collapsed` | `bool` | `false` | Whether child branches beneath this node are hidden. |
| `Order` | `int` | `0` | Sibling sort order within the parent branch. |
| `Note` | `string?` | `null` | Optional extended note string preserved in JSON snapshots. |

## Related

- [Org chart](/arc/org-chart): Hierarchical organization chart with custom node templates, search highlighting, and cycle-guarded reparenting.
- [Workflow canvas](/arc/workflow-canvas): Directed node-and-edge graph for multi-step automation pipelines.
- [Reasoning tree](/arc/reasoning-tree): Expandable branch tree for inspecting AI reasoning steps.
- [Tree view](/arc/tree-view): Compact hierarchical list control for navigation and outlines.

## Source

- `src/AwA.Arc.Planning/MindMap/MindMap.cs`
- `src/AwA.Arc.Planning/MindMap/MindMapModels.cs`
- `src/AwA.Arc.Planning/MindMap/MindMapEngine.cs`
- NuGet package: `AwAUI.Arc.Planning`
