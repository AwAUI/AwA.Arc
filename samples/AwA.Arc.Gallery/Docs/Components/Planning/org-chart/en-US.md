---
title: "Org chart"
summary: "Hierarchical organization chart supporting TopToBottom and LeftToRight orientations, custom node templates, search highlighting, pan/zoom/fit, cycle-guarded reparenting, and XML-escaped SVG export."
---

<Demo name="Interactive org hierarchy" />

## When to use

`OrgChart` lays out multi-level reporting structures with orthogonal connector lines, interactive subtree expand/collapse toggles showing descendant counts, live search match highlighting, pan/zoom/fit navigation, cycle-guarded drag-to-reparenting, and XML-escaped SVG export. Applications can supply a custom `RenderNode` template using `OrgNodeContext` to render avatars, role badges, or invalid-drop indicators directly inside every card.

- **Company & reporting line visualization**: display executives, departments, and individual contributors in `TopToBottom` or `LeftToRight` orientation with descendant counts (`+{count}`) on collapsed managers.
- **Interactive org restructuring**: enable `AllowReparent = true` so planners can drag a direct report onto a new manager while `OrgChartEngine.ValidateReparent` blocks self-parenting and descendant cycles and fires `OnReparentRejected`.
- **Large directory lookup**: bind `SearchQuery` or use the built-in toolbar search box to highlight matching employees across branches.
- **Document & slide export**: call `ExportSvg()` or click the **SVG** toolbar button to emit standalone, XML-escaped vector markup via `OnExportSvg`.

## When not to use

- **Searchable card/table directory without tree connectors**: use [Team directory](/arc/team-directory) when filtering people by department or role matters more than reporting lines.
- **Freeform brainstorming & inline topic editing**: use [Mind map](/arc/mind-map) for `Radial` / `Balanced` layouts, `F2` inline text editing, and undo/redo history.
- **Compact tree list inside a navigation drawer**: use [Tree view](/arc/tree-view) for indented sidebar hierarchies.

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

<OrgChart Nodes="@_nodes"
          Orientation="OrgChartOrientation.TopToBottom"
          AllowReparent="true"
          SearchQuery="@_query"
          Height="420"
          OnReparent="@HandleReparent"
          OnNodeSelect="@HandleSelect" />

@code {
    string _query = "";

    readonly OrgNode[] _nodes =
    [
        new("ceo", null, "Alice Chen", "Chief Executive Officer", Badge: "Exec"),
        new("vp-eng", "ceo", "Bob Patel", "VP Engineering", Badge: "Eng"),
        new("vp-des", "ceo", "Eve Novak", "Head of Design", Badge: "Design"),
        new("em", "vp-eng", "Carol Kim", "Platform Lead"),
        new("ic", "em", "Dan Rivera", "Staff Engineer"),
    ];

    void HandleReparent(OrgReparentEvent e) { }
    void HandleSelect(OrgNode? node) { }
}
```

### Programmatic C# usage

```csharp
using AwA.Arc.Planning;
using AwAUI.UI;

var org = new OrgChart
{
    Nodes = nodes,
    Orientation = OrgChartOrientation.LeftToRight,
    AllowReparent = true,
    Height = 500.0,
    RenderNode = (node, ctx) => new Div
    {
        Class = "flex items-center gap-2 min-w-0",
        Children =
        [
            new Avatar { Fallback = node.AvatarInitials ?? node.Title[..1], Size = AvatarSize.Small },
            new Div
            {
                Class = "flex flex-col min-w-0",
                Children =
                [
                    new Text(node.Title) { Class = "text-xs font-semibold text-foreground truncate" },
                    new Text(node.Subtitle ?? "") { Class = "text-[11px] text-secondary truncate" },
                ],
            },
        ],
    },
    OnReparentRejected = res => Console.WriteLine($"Blocked: {res.ErrorReason}"),
};
```

## Anatomy and states

`OrgChart` combines a search/zoom toolbar with an interactive world stage (`[data-slot="arc-orgchart-stage"]`) containing orthogonal SVG connectors and positioned node cards (`[data-slot="arc-orgchart-node"]`):

1. **Toolbar**: provides a live `"Search org chart..."` `Input`, `−` / `+` zoom buttons with percentage readout, **Fit** (`FitToView()`), and **SVG** (`ExportSvg()`).
2. **Orthogonal connector overlay**: renders stepped SVG `<path>` segments between parents and children (vertical mid-step in `TopToBottom`, horizontal mid-step in `LeftToRight`) in an `aria-hidden="true"` overlay.
3. **Node cards**: render either `RenderNode(OrgNode, OrgNodeContext)` or the default stack (`Title`, optional `Subtitle`, optional `Badge`), plus a bottom pill toggle (`[data-slot="arc-orgchart-toggle"]`) showing `−` or `+{DescendantCount}` when `HasChildren` is `true`.

### Interaction states

- **Search match (`IsSearchMatch`)**: highlights matching cards with `--arc-accent` border, subtle accent background, and `--arc-focus-ring`.
- **Valid vs. invalid drop target**: dragging a node over a valid manager highlights the target with `FocusRing` (`IsDropTarget`); dragging over self or a descendant highlights `--arc-danger` (`IsInvalidDropTarget`) and fires `OnReparentRejected` on drop.
- **Collapsed (`IsCollapsed`)**: hides the node's subtree and displays `+{DescendantCount}` on the toggle pill while setting `aria-expanded="false"`.
- **Reparent disabled (`AllowReparent = false`)**: keeps pan, zoom, search, collapse/expand, and selection active while preventing drag reparenting.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by `OrgChart` and `AwAUI.Arc.Planning`:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-danger`, `--arc-focus-ring`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`, `--arc-surface-raised`

## Motion

- Stage pan (`PanX`, `PanY`) and zoom (`Zoom` clamped to `0.25..2.5`) apply directly to the world container transform during pointer drag and wheel input.
- Toolbar buttons honor `ArcThemeManager.MotionLevel` via `arc-planning.css`, disabling button transitions under **Reduced** and **Off**.

## Accessibility and keyboard

- **Semantic roles**: the root exposes `role="tree"` with `aria-label` (`AriaLabel`, default `"Organization chart"`); each node card exposes `role="treeitem"`, `TabIndex="0"`, and `aria-expanded="true|false"` when `HasChildren` is `true`; connector SVG paths carry `aria-hidden="true"`.
- **Live announcements**: valid reparenting and rejected cycle attempts announce messages through `[data-slot="arc-planning-announcer"]` (`role="status"`, `aria-live="polite"`).
- **Button labels**: zoom in, zoom out, fit, export SVG, and node collapse toggles (`"Expand {Title}"` / `"Collapse {Title}"`) carry explicit `aria-label` attributes.

### Keyboard interaction

| Key | Action |
| --- | --- |
| `Tab` / `Shift+Tab` | Moves focus across the search input, zoom/fit/SVG toolbar buttons, and focusable `treeitem` node cards. |
| `Enter` / `Space` | Activates focused toolbar buttons or node collapse/expand toggles. |

## Responsive and performance notes

- **Responsive**: `FitToView` inspects the rendered stage `BoundingRect` and computes a clamped zoom (`0.25..1.5`) with `48px` padding so wide hierarchies fit cleanly inside arbitrary panel widths.
- **Performance**: `OrgChartEngine.ComputeLayout` performs a single-pass tidy tree layout (`DefaultNodeWidth = 188`, `DefaultNodeHeight = 68`) and `ExportSvg()` escapes all node text XML entities via `PlanningParts.EscapeXml`.

## API reference

Public properties, read-only state, and callbacks on `OrgChart`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Nodes` | `IReadOnlyList<OrgNode>?` | `null` | Hierarchical organization nodes linked by `ParentId`. |
| `RenderNode` | `Func<OrgNode, OrgNodeContext, Node>?` | `null` | Optional custom template receiving the `OrgNode` and computed `OrgNodeContext`. |
| `Orientation` | `OrgChartOrientation` | `OrgChartOrientation.TopToBottom` | Tree layout flow direction (`TopToBottom` or `LeftToRight`). |
| `SearchQuery` | `string?` | `null` | Controlled query string highlighting matching nodes. |
| `SelectedNodeId` | `string?` | `null` | Externally controlled selected node identifier. |
| `AllowReparent` | `bool` | `true` | Enables cycle-guarded drag-to-reparent and `TryReparentNode`. |
| `Height` | `double` | `500` | Viewport stage height in logical pixels (minimum `200`). |
| `AriaLabel` | `string` | `"Organization chart"` | Accessible name exposed on the root `tree` container. |
| `OnReparent` | `Action<OrgReparentEvent>?` | `null` | Raised when a drag or programmatic reparent succeeds with updated nodes. |
| `OnReparentRejected` | `Action<OrgReparentResult>?` | `null` | Raised when cycle detection or validation rejects a reparent attempt. |
| `OnNodeSelect` | `Action<OrgNode?>?` | `null` | Raised when a node card is selected. |
| `OnToggleCollapse` | `Action<string, bool>?` | `null` | Raised with `(nodeId, isCollapsed)` when a manager subtree is toggled. |
| `OnExportSvg` | `Action<string>?` | `null` | Receives the generated XML-escaped SVG string on export. |
| `CurrentNodes` | `IReadOnlyList<OrgNode>` | `—` | Read-only current node list reflecting any reparent edits. |
| `Zoom` | `double` | `—` | Read-only current zoom factor (`0.25..2.5`). |
| `PanX` | `double` | `—` | Read-only current horizontal pan offset in pixels. |
| `PanY` | `double` | `—` | Read-only current vertical pan offset in pixels. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## Supporting types

### `OrgChartOrientation` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `TopToBottom` | `0` | Places the root at the top and fans child teams downward. |
| `LeftToRight` | `1` | Places the root on the left and fans child teams rightward. |

### `OrgNode` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Unique node identifier. |
| `ParentId` | `string?` | `—` | Manager/parent node ID, or `null` for top-level roots. |
| `Title` | `string` | `—` | Primary node title (person or team name). |
| `Subtitle` | `string?` | `null` | Secondary line such as job role or department. |
| `Badge` | `string?` | `null` | Optional compact `Badge` pill displayed below `Subtitle`. |
| `AvatarInitials` | `string?` | `null` | Optional initials surfaced for custom `RenderNode` templates. |
| `AccentColor` | `Color?` | `null` | Optional accent color metadata attached to the node. |
| `Collapsed` | `bool` | `false` | Initial collapsed state of the node's subtree. |
| `Tag` | `object?` | `null` | Optional domain object attached to the node. |

### `OrgNodeContext` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `IsSelected` | `bool` | `—` | Whether the node is currently selected. |
| `IsSearchMatch` | `bool` | `—` | Whether the node matches the active `SearchQuery`. |
| `IsCollapsed` | `bool` | `—` | Whether the node's descendants are currently collapsed. |
| `HasChildren` | `bool` | `—` | Whether the node has one or more direct reports. |
| `DescendantCount` | `int` | `—` | Total number of nested descendants beneath this node. |
| `IsDropTarget` | `bool` | `—` | `true` when hovered during a valid drag-to-reparent gesture. |
| `IsInvalidDropTarget` | `bool` | `—` | `true` when hovered during a self or cyclic reparent gesture. |

### `OrgReparentEvent` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `NodeId` | `string` | `—` | Identifier of the moved node. |
| `OldParentId` | `string?` | `—` | Previous parent node ID, or `null`. |
| `NewParentId` | `string?` | `—` | New parent node ID, or `null`. |
| `UpdatedNodes` | `IReadOnlyList<OrgNode>` | `—` | Updated node list reflecting the new hierarchy. |

### `OrgReparentResult` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Succeeded` | `bool` | `—` | `true` if validation passed and the node was reparented. |
| `NodeId` | `string` | `—` | Target node ID evaluated. |
| `OldParentId` | `string?` | `—` | Original parent ID before the attempt. |
| `NewParentId` | `string?` | `—` | Requested parent ID. |
| `ErrorReason` | `string?` | `null` | Human-readable rejection reason (e.g. cycle detected or disabled). |

## Related

- [Team directory](/arc/team-directory): Filterable people directory block with role and department views.
- [Mind map](/arc/mind-map): Multi-layout brainstorming tree with inline editing and undo/redo.
- [Tree view](/arc/tree-view): Compact indented tree list for sidebars and navigation.
- [Dashboard host](/arc/dashboard-host): Draggable/resizable widget container with global filter bus.

## Source

- `src/AwA.Arc.Planning/OrgChart/OrgChart.cs`
- `src/AwA.Arc.Planning/OrgChart/OrgChartModels.cs`
- `src/AwA.Arc.Planning/OrgChart/OrgChartEngine.cs`
- NuGet package: `AwAUI.Arc.Planning`
