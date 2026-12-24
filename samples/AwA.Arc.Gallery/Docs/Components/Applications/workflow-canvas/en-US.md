---
title: "Workflow canvas"
summary: "Interactive node-graph workflow editor with typed ports, Bézier/orthogonal/straight edges, animated running flows, minimap, zoom controls, layered auto-layout, marquee selection, clipboard and undo/redo."
---

<Demo name="AI Agent Orchestration Pipeline" />

## When to use

`WorkflowCanvas` provides a pannable, zoomable node-graph canvas for authoring and inspecting multi-step automations, data pipelines, and AI agent orchestration DAGs. Built with retained `DrawingSurface` vector grid and edge layers plus interactive `WorkflowNodeCard` nodes, it supports live port-to-port connection drafting, cycle/type validation, snap-to-grid dragging, marquee selection, clipboard serialization, and transaction-grouped undo/redo.

- **AI agent and automation builders**: let users wire triggers, LLM steps, tool calls, and conditional branches with named `WorkflowPort`s and cycle/type enforcement.
- **Live pipeline monitoring and run replay**: animate data flow along active edges (`AnimateRunningEdges`) and reflect step execution via `WorkflowNodeState` (`Idle`, `Running`, `Succeeded`, `Failed`, `Skipped`, `Warning`).
- **Large DAG inspection**: pair `WorkflowCanvas` with `WorkflowZoomControls` and `WorkflowMinimap` in `Overlay` to navigate hundreds of nodes smoothly.
- **Auto-arranged schemas**: run `WorkflowAutoLayout` (`LeftToRight` or `TopToBottom`) when rendering dynamically generated workflows without manual coordinates.

## When not to use

- **A short linear checklist or sequential wizard**: use [Stepper](/arc/stepper) when steps follow one fixed path with no branching graph.
- **Chronological event logs**: use [Timeline](/arc/timeline) or [Agent timeline](/arc/agent-timeline) for time-ordered activity feeds.
- **An agent's editable task list**: use [Agent plan](/arc/agent-plan) when steps are best read and checked off as prose items.
- **Proportional quantity flows across stages**: use [Sankey flow](/arc/sankey-flow) for analytical volume distribution diagrams.

## Usage

Install `AwAUI.Arc.Workflow` and register Arc theme tokens and workflow controls once during application startup:

```bash
dotnet add package AwAUI.Arc.Workflow
```

```csharp
ArcTheme.Register();
AwA.Arc.Workflow.ArcWorkflowControls.Register();
// On your UIRoot mount:
ArcTheme.Attach(root);
```

### Declarative `.awaui` usage

Bind a `WorkflowGraph` to `<WorkflowCanvas />` and compose `WorkflowZoomControls` or `WorkflowMinimap` inside `Overlay`:

```xml
@using AwA.Arc.Workflow

<div class="relative h-[500px] w-full overflow-hidden rounded-panel border border-border">
    <WorkflowCanvas Graph="@_graph"
                    EdgeStyle="@WorkflowEdgeStyle.Bezier"
                    GridStyle="@WorkflowGridStyle.Dots"
                    LayoutDirection="@WorkflowLayoutDirection.LeftToRight"
                    SnapToGrid="true"
                    OnEdgeConnected="@HandleEdgeConnected"
                    OnSelectionChanged="@HandleSelectionChanged">
        <Overlay>
            <WorkflowZoomControls />
            <WorkflowMinimap />
        </Overlay>
    </WorkflowCanvas>
</div>
```

### Programmatic C# usage

Construct `WorkflowGraph`, add `WorkflowNode`s with typed `WorkflowPort`s, connect edges with cycle/type checking, and attach overlay widgets pointing at the canvas `Target`:

```csharp
using AwA.Arc.Workflow;

var graph = new WorkflowGraph
{
    AllowCycles = false,
    EnforcePortDataTypes = true,
};

var trigger = new WorkflowNode { Id = "trigger", Title = "Webhook Trigger", Kind = "trigger", X = 40, Y = 120 };
var agent = new WorkflowNode { Id = "agent", Title = "Planner Agent", Kind = "action", State = WorkflowNodeState.Running, X = 300, Y = 120 };
graph.AddNode(trigger);
graph.AddNode(agent);
graph.TryConnect(trigger.Id, null, agent.Id, null, out _);

var canvas = new WorkflowCanvas
{
    Graph = graph,
    GridStyle = WorkflowGridStyle.Dots,
    EdgeStyle = WorkflowEdgeStyle.Bezier,
    LayoutDirection = WorkflowLayoutDirection.LeftToRight,
};
canvas.Overlay =
[
    new WorkflowZoomControls { Target = canvas },
    new WorkflowMinimap { Target = canvas },
];
```

### Interaction, drafting, and transaction history

- **Pan, zoom, and marquee selection**: drag empty canvas to pan (or set `MarqueeOnDrag="true"` / hold `Shift` + drag for marquee box selection), scroll/pinch to zoom between `MinZoom` (`0.25`) and `MaxZoom` (`2.5`), or call `FitToView()`, `ZoomIn()`, and `ZoomOut()`.
- **Port-to-port drafting & validation**: dragging from a port snaps within screen tolerance to compatible target ports (`WorkflowGraph.CanConnect`), validating `EnforcePortDataTypes` and `AllowCycles`, then invokes `OnEdgeConnected`.
- **Undo/redo & clipboard**: `WorkflowGraph.History` records interactive moves, connections, deletes, and pastes up to `MaxEntries` (`100` by default). Use `Undo()`, `Redo()`, `CopySelection()`, `PasteSelection()`, and `DuplicateSelection()`, or pass a shared `WorkflowClipboard`.
- **Locking & custom node content**: set `IsLocked="true"` (or `WorkflowNode.IsLocked`) to prevent editing while keeping selection and viewport navigation enabled, and supply `NodeContentRenderer` to inject custom AwAUI controls inside `WorkflowNodeCard`.

## Anatomy and states

1. **Vector grid layer** (`DrawingSurface`): draws `Dots`, `Lines`, or `None` scaled smoothly with `Zoom` and `GridSize`.
2. **Edge & arrowhead layer** (`DrawingSurface`): renders `Bezier`, `Orthogonal`, or `Straight` edges with directional arrowheads, midpoint `Label` badges, live draft connection previews, marquee rectangles, and animated flow pulses on running or `IsAnimated` edges.
3. **World node layer**: positions `WorkflowNodeCard` instances in world coordinates with named input/output ports (`ShowPortLabels`), execution state badges (`Idle`, `Running`, `Succeeded`, `Failed`, `Skipped`, `Warning`), and optional custom `NodeContentRenderer` bodies.
4. **Overlay layer** (`Overlay`): hosts corner controls such as `WorkflowZoomControls` and `WorkflowMinimap` subscribed to `SceneChanged`.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root viewport, and `Rest` forwards unmatched attributes via `[CaptureUnmatchedAttributes]`.

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

`WorkflowCanvas` drives animated flow indicators along `Running` or `IsAnimated` edges at ~30 fps when `AnimateRunningEdges` is `true`, and snaps node drags cleanly onto `GridSize` increments when `SnapToGrid` is enabled. Honors `ArcThemeManager.MotionLevel`: **Full** plays flow pulses and transitions, **Reduced** softens transitions without spatial motion, and **Off** renders static states immediately.

## Accessibility and keyboard

- Node cards and edges expose clear selection borders and semantic state badges in addition to color so execution states remain legible without relying on color alone.
- Provide a descriptive `aria-label` via `Rest` describing the workflow purpose.

### Keyboard interaction

| Key | Action |
| --- | --- |
| `Ctrl+Z` / `Ctrl+Shift+Z` (or `Ctrl+Y`) | Undoes or redoes the latest graph transaction (use `⌘` on macOS). |
| `Ctrl+C` / `Ctrl+V` / `Ctrl+D` | Copies, pastes, or duplicates selected nodes and their internal edges. |
| `Ctrl+A` | Selects all nodes and edges in `Graph`. |
| `Ctrl+0` | Fits the entire workflow into the current viewport (`FitToView`). |
| `+` / `-` | Zooms in or out by `ZoomStep` when `IsPanZoomEnabled` is `true`. |
| `Delete` / `Backspace` | Deletes selected unlocked nodes and selected edges. |
| `Escape` | Cancels an in-progress drag/connection/marquee interaction, or clears the current selection. |

## Responsive and performance notes

- **Retained canvas layers**: grid dots/lines and all edges draw onto dedicated `DrawingSurface` layers with batched `Point` and `LineSegment` buffers, keeping pan and zoom fluid for large workflows.
- **Coordinate helpers**: use `WorldToScreen`, `ScreenToWorld`, and `GetVisibleWorldRect` when synchronizing external toolbars or drop handlers with canvas coordinates.

## API reference

Public properties and callbacks on `WorkflowCanvas`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `AnimateRunningEdges` | `bool` | `true` | Animates flow indicators along `Running` or `IsAnimated` edges. |
| `Clipboard` | `WorkflowClipboard?` | `null` | Clipboard instance used by copy/paste/duplicate shortcuts (defaults to `WorkflowClipboard.Shared`). |
| `EdgeStyle` | `WorkflowEdgeStyle` | `WorkflowEdgeStyle.Bezier` | Default edge path routing style (`Bezier`, `Orthogonal`, or `Straight`). |
| `Graph` | `WorkflowGraph?` | `null` | Mutable graph model with typed ports, cycle checks, clipboard, and transaction history. |
| `GridSize` | `double` | `20` | Spacing of the background grid and snap-to-grid increment in world units. |
| `GridStyle` | `WorkflowGridStyle` | `WorkflowGridStyle.Dots` | Background grid pattern (`Dots`, `Lines`, or `None`). |
| `IsLocked` | `bool` | `false` | Prevents interactive editing (dragging, connecting, deleting, pasting). |
| `IsPanZoomEnabled` | `bool` | `true` | Allows panning and zooming with pointer and wheel. |
| `LayoutDirection` | `WorkflowLayoutDirection` | `WorkflowLayoutDirection.LeftToRight` | Primary flow direction used for implicit ports and `AutoArrange`. |
| `MarqueeOnDrag` | `bool` | `false` | When `true`, left-dragging on empty canvas starts marquee selection instead of panning (`Shift` always toggles). |
| `MaxZoom` | `double` | `2.5` | Maximum allowed zoom factor. |
| `MinZoom` | `double` | `0.25` | Minimum allowed zoom factor. |
| `ShowPortLabels` | `bool` | `false` | Displays floating text badges next to named ports on node cards. |
| `SnapToGrid` | `bool` | `false` | Snaps dragged and auto-arranged nodes to multiples of `GridSize`. |
| `ZoomStep` | `double` | `0.15` | Multiplicative zoom increment used by `ZoomIn` and `ZoomOut`. |
| `Overlay` | `NodeList?` | `null` | Optional overlay nodes (such as `WorkflowMinimap` or `WorkflowZoomControls`). |
| `NodeContentRenderer` | `Func<WorkflowNode, Node?>?` | `null` | Optional custom content renderer injected inside each `WorkflowNodeCard`. |
| `OnEdgeClick` | `Action<WorkflowEdge>?` | `null` | Invoked when an edge is clicked. |
| `OnEdgeConnected` | `Action<WorkflowEdge>?` | `null` | Invoked when a new edge is created interactively by dragging between ports. |
| `OnNodeClick` | `Action<WorkflowNode>?` | `null` | Invoked when a node card is clicked. |
| `OnNodeDoubleClick` | `Action<WorkflowNode>?` | `null` | Invoked when a node card is double-clicked. |
| `OnSelectionChanged` | `Action<IReadOnlyList<WorkflowNode>, IReadOnlyList<WorkflowEdge>>?` | `null` | Invoked when node or edge selection changes. |
| `OnViewportChanged` | `Action<double, Point>?` | `null` | Invoked whenever zoom or pan changes. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `EffectiveLocked` | `bool` | `false` | Read-only effective interactive lock state combining `IsLocked` and `ToggleLock()`. |
| `Offset` | `Point` | `(0, 0)` | Read-only screen offset of world origin `(0, 0)` as a `Point`. |
| `PanX` | `double` | `0` | Read-only horizontal screen translation of world origin. |
| `PanY` | `double` | `0` | Read-only vertical screen translation of world origin. |
| `ViewportSize` | `Size` | `800×500` | Current viewport size in logical screen pixels (falls back to `800×500` before first layout). |
| `Zoom` | `double` | `1.0` | Read-only current zoom factor clamped within `[MinZoom, MaxZoom]`. |

## Supporting types

### `WorkflowClipboard` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Current` | `WorkflowClipboardData?` | `—` | Most recently copied or cut graph fragment payload. |
| `HasData` | `bool` | `—` | True when `Current` holds non-empty nodes or edges ready to paste. |

### `WorkflowClipboardData` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Format` | `string` | `—` | Serialization format identifier for clipboard payloads. |
| `Version` | `int` | `—` | Schema version number of the serialized payload. |
| `Nodes` | `List<WorkflowNodeDto>` | `—` | Serialized node snapshots copied to the clipboard. |
| `Edges` | `List<WorkflowEdgeDto>` | `—` | Serialized edge snapshots connecting copied nodes. |
| `IsEmpty` | `bool` | `—` | True when `Nodes` contains no entries. |

### `WorkflowEdge` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Unique identifier within the `WorkflowGraph`. |
| `SourceNodeId` | `string` | `—` | Identifier of the upstream source `WorkflowNode`. |
| `SourcePortId` | `string?` | `—` | Optional output port identifier on the source node. |
| `TargetNodeId` | `string` | `—` | Identifier of the downstream target `WorkflowNode`. |
| `TargetPortId` | `string?` | `—` | Optional input port identifier on the target node. |
| `Label` | `string?` | `—` | Optional text label displayed near the midpoint of the edge. |
| `Style` | `WorkflowEdgeStyle?` | `—` | Optional per-edge routing style override (when `null`, inherits `EdgeStyle`). |
| `IsAnimated` | `bool` | `—` | When `true`, displays animated flow pulses along the edge. |
| `IsSelected` | `bool` | `—` | Whether this edge is currently selected. |
| `State` | `WorkflowNodeState` | `—` | Execution or validation state of this edge. |

### `WorkflowEdgeDto` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Serializable edge identifier. |
| `SourceNodeId` | `string` | `—` | Serialized source node identifier. |
| `SourcePortId` | `string?` | `—` | Serialized optional source port identifier. |
| `TargetNodeId` | `string` | `—` | Serialized target node identifier. |
| `TargetPortId` | `string?` | `—` | Serialized optional target port identifier. |
| `Label` | `string?` | `—` | Serialized midpoint edge label. |
| `Style` | `WorkflowEdgeStyle?` | `—` | Serialized per-edge routing style override. |
| `IsAnimated` | `bool` | `—` | Serialized flow-pulse animation flag. |
| `State` | `WorkflowNodeState` | `—` | Serialized execution state of the edge. |

### `WorkflowEdgeStyle` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Bezier` | `0` | Smooth cubic Bézier curve leaving and entering along port normals. |
| `Orthogonal` | `1` | Right-angle orthogonal step routing with subtle rounded corners. |
| `Straight` | `2` | Direct straight segment between endpoints. |

### `WorkflowGraph` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Nodes` | `IReadOnlyList<WorkflowNode>` | `—` | Ordered collection of nodes in the workflow graph. |
| `Edges` | `IReadOnlyList<WorkflowEdge>` | `—` | Ordered collection of directed edges in the workflow graph. |
| `History` | `WorkflowHistory` | `—` | Undo/redo history bound to this graph. |
| `AllowCycles` | `bool` | `false` | When `false` (default), `CanConnect` rejects edges that would introduce a cycle. |
| `EnforcePortDataTypes` | `bool` | `true` | When `true` (default), `CanConnect` validates port `DataType` compatibility. |
| `IconRegistry` | `Func<string, SvgDocument>?` | `null` | Lookup hook mapping serialized `IconKey` strings back to live `SvgDocument` instances during JSON import and paste. |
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
| `IsEnabled` | `bool` | `true` | Whether edits are recorded into the undo stack. |
| `MaxEntries` | `int` | `100` | Maximum number of undo entries retained. |
| `CanUndo` | `bool` | `—` | True when at least one undo entry is available. |
| `CanRedo` | `bool` | `—` | True when at least one redo entry is available. |
| `UndoCount` | `int` | `—` | Number of available undo steps in the history stack. |
| `RedoCount` | `int` | `—` | Number of available redo steps in the history stack. |
| `IsInTransaction` | `bool` | `—` | True while a grouped edit transaction is open. |
| `NextUndoLabel` | `string?` | `—` | Descriptive label for the next undoable transaction. |
| `NextRedoLabel` | `string?` | `—` | Descriptive label for the next redoable transaction. |

### `WorkflowLayoutDirection` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `LeftToRight` | `0` | Nodes progress horizontally from left to right. |
| `TopToBottom` | `1` | Nodes progress vertically from top to bottom. |

### `WorkflowNode` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Unique identifier within the `WorkflowGraph`. |
| `Title` | `string` | `—` | Primary heading displayed on the node card. |
| `Subtitle` | `string?` | `—` | Secondary description or status detail shown below `Title`. |
| `Kind` | `string?` | `—` | Semantic node kind (for example `"trigger"`, `"action"`, `"condition"`). |
| `Category` | `string?` | `—` | Optional display category or group tag. |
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
| `IsLocked` | `bool` | `—` | When `true`, interactive dragging and deletion of this node are prevented. |
| `IsSelected` | `bool` | `—` | Whether this node is currently selected. |
| `Bounds` | `Rect` | `—` | World-space bounding rectangle derived from `X`, `Y`, `Width`, and `Height`. |
| `Center` | `Point` | `—` | World-space center point of the node card. |

### `WorkflowNodeDto` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Serializable unique node identifier. |
| `Title` | `string` | `—` | Serializable primary node heading. |
| `Subtitle` | `string?` | `—` | Serialized optional node subtitle. |
| `Kind` | `string?` | `—` | Serialized semantic node kind. |
| `Category` | `string?` | `—` | Serialized display category tag. |
| `IconKey` | `string?` | `—` | Serialized icon lookup key resolved via `WorkflowGraph.IconRegistry`. |
| `X` | `double` | `—` | Serialized world X position. |
| `Y` | `double` | `—` | Serialized world Y position. |
| `Width` | `double` | `—` | Serialized card width in world units. |
| `Height` | `double` | `—` | Serialized card height in world units. |
| `State` | `WorkflowNodeState` | `—` | Serialized node execution state. |
| `IsLocked` | `bool` | `—` | Serialized per-node lock flag. |
| `Ports` | `List<WorkflowPortDto>?` | `—` | Serialized list of node ports. |
| `Metadata` | `Dictionary<string, string>?` | `—` | Serialized string metadata dictionary. |

### `WorkflowNodeState` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Idle` | `0` | Default resting state before a workflow run starts. |
| `Running` | `1` | Step is actively executing and triggers animated flow pulses. |
| `Succeeded` | `2` | Step completed successfully. |
| `Failed` | `3` | Step terminated with an error and displays danger styling. |
| `Skipped` | `4` | Step was bypassed by an untaken branch. |
| `Warning` | `5` | Step completed or paused with a non-fatal warning. |

## Related

- [Stepper](/arc/stepper): Straight linear sequence of steps without branching edges.
- [Agent plan](/arc/agent-plan): Editable checklist view of an AI agent's execution plan.
- [Agent timeline](/arc/agent-timeline): Chronological multi-agent run trace along a single time axis.
- [Sankey flow](/arc/sankey-flow): Proportional quantity flow chart across stages.
- [Dock layout](/arc/dock-layout): IDE-grade docking workbench often hosting `WorkflowCanvas` editors.

## Source

- `src/AwA.Arc.Workflow/WorkflowCanvas.cs`
- NuGet package: `AwAUI.Arc.Workflow`
