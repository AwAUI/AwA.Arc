---
title: "Workflow canvas"
summary: "Interactive node-graph workflow editor with typed ports, Bézier/orthogonal edges, minimap, zoom controls, auto-layout, clipboard and undo/redo."
---

<Demo name="AI Agent Orchestration Pipeline" />

## When to use

`WorkflowCanvas` — Interactive node-graph workflow editor with typed ports, Bézier/orthogonal edges, minimap, zoom controls, auto-layout, clipboard and undo/redo.

- Use when you need interactive node-graph workflow editor with typed ports, Bézier/orthogonal edges, minimap, zoom controls, auto-layout, clipboard and undo/redo.
- **IDE and desktop workbenches**: compose dockable panes, command ribbons, node-graph editors, or spreadsheet-grade grids.
- **Agent-driven UI surfaces**: render declarative protocol payloads with two-way data bindings and typed action dispatch.
- **Long-form block authoring**: edit rich documents with code blocks, tables, and live Markdown/HTML round-tripping.

## When not to use

- Do not choose this only for visual novelty when a simpler sibling primitive or block satisfies the same user intent.

## Usage

Install `AwAUI.Arc.Workflow` and make sure Arc theme tokens and controls are registered once during application startup:

```bash
dotnet add package AwAUI.Arc.Workflow
```

```csharp
ArcTheme.Register();
AwA.Arc.Workflow.ArcWorkflowControls.Register();
// On your UIRoot mount:
ArcTheme.Attach(root);
```

## Anatomy and states

`WorkflowCanvas` renders custom geometry through AwAUI's retained drawing surface (`DrawingSurface` / `PaintSurface`), updating automatically when theme tokens or DPI change.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- Interactive multi-layer workflow graph canvas supporting pan & zoom, coordinate transforms, native DrawingSurface vector grid and edge layers with directional arrowheads, animated running edge highlights, live port-to-port connection drafting, node dragging with snap-to-grid, marquee box selection, undo/redo, clipboard operations, and keyboard shortcuts.
- Honors `ArcThemeManager.MotionLevel`: **Full** plays spring/transition motion, **Reduced** falls back to short crossfades without spatial movement, and **Off** snaps immediately.

## Accessibility and keyboard

- Interactive multi-layer workflow graph canvas supporting pan & zoom, coordinate transforms, native DrawingSurface vector grid and edge layers with directional arrowheads, animated running edge highlights, live port-to-port connection drafting, node dragging with snap-to-grid, marquee box selection, undo/redo, clipboard operations, and keyboard shortcuts.
- Provide a descriptive `aria-label` (via `Rest` or `Attributes`) whenever a trigger uses an icon without visible text.

### Keyboard interaction

| Key | Action |
| --- | --- |
| `Backspace` | Deletes the preceding character, token, or chip. |
| `Delete` | Removes the selected item or deletes the following character. |
| `Escape` | Closes the active overlay, cancels editing, or clears transient focus. |

## Responsive and performance notes

- **Responsive**: Interactive node-graph workflow editor with typed ports, Bézier/orthogonal edges, minimap, zoom controls, auto-layout, clipboard and undo/redo.

## API reference

Public properties and callbacks on `WorkflowCanvas`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `AnimateRunningEdges` | `bool` | `true` | When true (default), animates flow indicators along running or IsAnimated edges. |
| `Clipboard` | `WorkflowClipboard?` | `null` | Clipboard instance used by copy/paste/duplicate shortcuts (defaults to Shared). |
| `EdgeStyle` | `WorkflowEdgeStyle` | `Bezier` | Edge path routing style: Bezier, Orthogonal or Straight. |
| `Graph` | `WorkflowGraph?` | `null` | Mutable graph model with typed ports, cycle checks, clipboard and transaction history. |
| `GridSize` | `double` | `20` | Spacing of the background grid and snap-to-grid increment in world units. |
| `GridStyle` | `WorkflowGridStyle` | `Dots` | Background grid pattern: Dots, Lines or None. |
| `IsLocked` | `bool` | `false` | When true, prevents interactive editing (dragging, connecting, deleting, pasting). |
| `IsPanZoomEnabled` | `bool` | `true` | When true (default), allows panning and zooming with pointer and wheel. |
| `LayoutDirection` | `WorkflowLayoutDirection` | `WorkflowLayoutDirection.LeftToRight` | Primary flow direction used for implicit ports and AutoArrange. |
| `MarqueeOnDrag` | `bool` | `false` | When true, left-dragging on empty canvas starts marquee selection instead of panning (Shift always toggles). |
| `MaxZoom` | `double` | `2.5` | Maximum allowed zoom factor (default 2.5). |
| `MinZoom` | `double` | `0.25` | Minimum allowed zoom factor (default 0.25). |
| `ShowPortLabels` | `bool` | `false` | When true, displays floating text badges next to named ports on node cards. |
| `SnapToGrid` | `bool` | `false` | When true, dragged nodes and auto-arranged nodes snap to multiples of GridSize. |
| `ZoomStep` | `double` | `0.15` | Multiplicative zoom increment used by ZoomIn and ZoomOut. |
| `Overlay` | `NodeList?` | `null` | Optional extra child overlay nodes (for example WorkflowMinimap or WorkflowZoomControls). |
| `NodeContentRenderer` | `Func<WorkflowNode, Node>?` | `null` | Optional custom content renderer injected inside each WorkflowNodeCard. |
| `OnEdgeClick` | `Action<WorkflowEdge>?` | `null` | Invoked when an edge is clicked. |
| `OnEdgeConnected` | `Action<WorkflowEdge>?` | `null` | Invoked when a new edge is created interactively by dragging between ports. |
| `OnNodeClick` | `Action<WorkflowNode>?` | `null` | Invoked when a node card is clicked. |
| `OnNodeDoubleClick` | `Action<WorkflowNode>?` | `null` | Invoked when a node card is double-clicked. |
| `OnSelectionChanged` | `Action<IReadOnlyList<WorkflowNode>, IReadOnlyList<WorkflowEdge>>?` | `null` | Invoked when node or edge selection changes. |
| `OnViewportChanged` | `Action<double, Point>?` | `null` | Invoked whenever zoom or pan changes. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `EffectiveLocked` | `bool` | `not extracted` | Read-only effective locked state exposed by the component. |
| `Offset` | `Point` | `not extracted` | Read-only offset state exposed by the component. |
| `PanX` | `double` | `not extracted` | Read-only pan x state exposed by the component. |
| `PanY` | `double` | `not extracted` | Read-only pan y state exposed by the component. |
| `ViewportSize` | `Size` | `not extracted` | Current viewport size in logical screen pixels (falls back to 800x500 before first layout). |
| `Zoom` | `double` | `not extracted` | Read-only zoom state exposed by the component. |

## Supporting types

### `WorkflowClipboard` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Current` | `WorkflowClipboardData?` | `—` | Structured data supplied by the consuming application. |
| `HasData` | `bool` | `—` | Boolean state or feature flag supplied by the consuming application. |

### `WorkflowClipboardData` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Format` | `string` | `—` | Text data supplied by the consuming application. |
| `Version` | `int` | `—` | Numeric value supplied by the consuming application. |
| `Nodes` | `List<WorkflowNodeDto>` | `—` | Collection data supplied by the consuming application. |
| `Edges` | `List<WorkflowEdgeDto>` | `—` | Collection data supplied by the consuming application. |
| `IsEmpty` | `bool` | `—` | Boolean state or feature flag supplied by the consuming application. |

### `WorkflowEdge` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Unique identifier within the WorkflowGraph. |
| `SourceNodeId` | `string` | `—` | Identifier of the upstream source WorkflowNode. |
| `SourcePortId` | `string?` | `—` | Optional output port identifier on the source node. |
| `TargetNodeId` | `string` | `—` | Identifier of the downstream target WorkflowNode. |
| `TargetPortId` | `string?` | `—` | Optional input port identifier on the target node. |
| `Label` | `string?` | `—` | Optional text label displayed near the midpoint of the edge. |
| `Style` | `WorkflowEdgeStyle?` | `—` | Optional per-edge routing style override (when null, inherits EdgeStyle). |
| `IsAnimated` | `bool` | `—` | When true, displays animated flow pulses along the edge. |
| `IsSelected` | `bool` | `—` | Whether this edge is currently selected. |
| `State` | `WorkflowNodeState` | `—` | Execution or validation state of this edge. |

### `WorkflowEdgeDto` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Stable identifier for the model instance. |
| `SourceNodeId` | `string` | `—` | Text data supplied by the consuming application. |
| `SourcePortId` | `string?` | `—` | Text data supplied by the consuming application. |
| `TargetNodeId` | `string` | `—` | Text data supplied by the consuming application. |
| `TargetPortId` | `string?` | `—` | Text data supplied by the consuming application. |
| `Label` | `string?` | `—` | Display label shown in the UI. |
| `Style` | `WorkflowEdgeStyle?` | `—` | Structured data supplied by the consuming application. |
| `IsAnimated` | `bool` | `—` | Boolean state or feature flag supplied by the consuming application. |
| `State` | `WorkflowNodeState` | `—` | Structured data supplied by the consuming application. |

### `WorkflowEdgeStyle` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Bezier` | `0` | Smooth cubic Bezier curve leaving and entering along port normals. |
| `Orthogonal` | `1` | Right-angle orthogonal step routing with subtle rounded corners. |
| `Straight` | `2` | Direct straight segment between endpoints. |

### `WorkflowGraph` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Nodes` | `IReadOnlyList<WorkflowNode>` | `—` | Collection data supplied by the consuming application. |
| `Edges` | `IReadOnlyList<WorkflowEdge>` | `—` | Collection data supplied by the consuming application. |
| `History` | `WorkflowHistory` | `—` | Undo/redo history bound to this graph. |
| `AllowCycles` | `bool` | `—` | When false (default), CanConnect rejects edges that would introduce a cycle. |
| `EnforcePortDataTypes` | `bool` | `—` | When true (default), CanConnect validates port DataType compatibility. |
| `IconRegistry` | `Func<string, SvgDocument>?` | `—` | Optional lookup hook mapping serialized IconKey strings back to live SvgDocument instances during JSON import and paste. |
| `Version` | `int` | `—` | Monotonically incremented on every structural, geometric, or selection change. |
| `SelectedNodes` | `IReadOnlyList<WorkflowNode>` | `—` | Returns all currently selected nodes. |
| `SelectedEdges` | `IReadOnlyList<WorkflowEdge>` | `—` | Returns all currently selected edges. |

### `WorkflowGridStyle` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Dots` | `0` | Regular dot matrix scaled with the viewport. |
| `Lines` | `1` | Regular orthogonal grid lines. |
| `None` | `2` | Plain canvas background with no grid markings. |

### `WorkflowHistory` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `IsEnabled` | `bool` | `—` | Whether edits are recorded (default true). |
| `MaxEntries` | `int` | `—` | Maximum number of undo entries retained (default 100). |
| `CanUndo` | `bool` | `—` | Boolean state or feature flag supplied by the consuming application. |
| `CanRedo` | `bool` | `—` | Boolean state or feature flag supplied by the consuming application. |
| `UndoCount` | `int` | `—` | Numeric value supplied by the consuming application. |
| `RedoCount` | `int` | `—` | Numeric value supplied by the consuming application. |
| `IsInTransaction` | `bool` | `—` | Boolean state or feature flag supplied by the consuming application. |
| `NextUndoLabel` | `string?` | `—` | Text data supplied by the consuming application. |
| `NextRedoLabel` | `string?` | `—` | Text data supplied by the consuming application. |

### `WorkflowLayoutDirection` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `LeftToRight` | `0` | Nodes progress horizontally from left to right. |
| `TopToBottom` | `1` | Nodes progress vertically from top to bottom. |

### `WorkflowNode` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Unique identifier within the WorkflowGraph. |
| `Title` | `string` | `—` | Primary heading displayed on the node card. |
| `Subtitle` | `string?` | `—` | Secondary description or status detail shown below Title. |
| `Kind` | `string?` | `—` | Semantic node kind (for example `"trigger"`, `"action"`, `"condition"`). |
| `Category` | `string?` | `—` | Optional display category / group tag. |
| `Icon` | `SvgDocument?` | `—` | Optional vector glyph rendered in the node header. |
| `IconKey` | `string?` | `—` | Optional serializable icon identifier preserved across JSON export/import. |
| `X` | `double` | `—` | Left coordinate in world space. |
| `Y` | `double` | `—` | Top coordinate in world space. |
| `Width` | `double` | `—` | Width of the node card in world units. |
| `Height` | `double` | `—` | Height of the node card in world units. |
| `State` | `WorkflowNodeState` | `—` | Current execution or validation state. |
| `Ports` | `List<WorkflowPort>` | `—` | Input and output ports attached to this node. |
| `Data` | `object?` | `—` | Arbitrary in-process payload associated with the node (not serialized to JSON). |
| `Metadata` | `Dictionary<string, string>` | `—` | Serializable string key/value metadata preserved across copy/paste and JSON export/import. |
| `IsLocked` | `bool` | `—` | When true, interactive dragging and deletion of this node are prevented. |
| `IsSelected` | `bool` | `—` | Whether this node is currently selected. |
| `Bounds` | `Rect` | `—` | Structured data supplied by the consuming application. |
| `Center` | `Point` | `—` | Structured data supplied by the consuming application. |

### `WorkflowNodeDto` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Stable identifier for the model instance. |
| `Title` | `string` | `—` | Display title shown in the UI. |
| `Subtitle` | `string?` | `—` | Text data supplied by the consuming application. |
| `Kind` | `string?` | `—` | Text data supplied by the consuming application. |
| `Category` | `string?` | `—` | Text data supplied by the consuming application. |
| `IconKey` | `string?` | `—` | Text data supplied by the consuming application. |
| `X` | `double` | `—` | Numeric value supplied by the consuming application. |
| `Y` | `double` | `—` | Numeric value supplied by the consuming application. |
| `Width` | `double` | `—` | Numeric value supplied by the consuming application. |
| `Height` | `double` | `—` | Numeric value supplied by the consuming application. |
| `State` | `WorkflowNodeState` | `—` | Structured data supplied by the consuming application. |
| `IsLocked` | `bool` | `—` | Boolean state or feature flag supplied by the consuming application. |
| `Ports` | `List<WorkflowPortDto>?` | `—` | Collection data supplied by the consuming application. |
| `Metadata` | `Dictionary<string, string>?` | `—` | Collection data supplied by the consuming application. |

### `WorkflowNodeState` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Idle` | `0` |  |
| `Running` | `1` |  |
| `Succeeded` | `2` |  |
| `Failed` | `3` |  |
| `Skipped` | `4` |  |
| `Warning` | `5` |  |

## Related

- [Dock layout](/arc/dock-layout): IDE-grade docking workspace with split panes, document tabs, auto-hide strips, floating windows, MRU switcher and AOT JSON layout persistence.
- [Ribbon](/arc/ribbon): Responsive Office-style command ribbon with contextual tabs, Quick Access Toolbar, progressive collapse priorities and minimized mode.
- [Rich text editor](/arc/rich-text-editor): Structured block-based rich text editor with formatting toolbar, syntax-highlighted code blocks, tables, task lists and Markdown/HTML round-trip.
- [DataGrid (Spreadsheet)](/arc/spreadsheet-grid): Virtualized spreadsheet-grade data grid supporting 10k+ rows, pinned columns/rows, grouping, inline editing, smart fill series, find and CSV/TSV/JSON/XLSX export.
- [A2UI surface](/arc/a2ui-surface): Agent-driven declarative UI protocol (A2UI v1.0) renderer with Basic & Arc catalogs, JSON Pointer two-way bindings, functions and outbound action dispatch.

## Source

- `src/AwA.Arc.Workflow/WorkflowCanvas.cs`
- NuGet package: `AwAUI.Arc.Workflow`
