---
title: "Semantic zoom"
summary: "An organization map you zoom through from teams to projects to a single task, each level showing new detail, with breadcrumbs, a minimap, a guided tour and the numbers of whatever is in view."
---

<Demo name="Semantic zoom" />

## When to use

`SemanticZoom` renders an entire organization hierarchy (`SemanticTeam` → `SemanticProject` → `SemanticTask` + interactive checklists) as a continuous `1×`–`53×` zoomable canvas. Instead of merely magnifying the same static graphic, 9 smoothed level-of-detail (LOD) layers crossfade progressively as you zoom in: overview shows team territories and status-colored task chips; closer zoom reveals team metadata, project titles, health indicators, due dates, and people badges; deep zoom opens full task detail cards with live clickable checklist items that immediately recalculate team and project completion percentages. Breadcrumbs, zoom controls, a draggable minimap, an optional side inspector, and a 7-stop guided van Wijk tour keep orientation effortless.

- **Executive portfolio overviews**: start at the full organization map, fly into a team showing active alerts or slipping progress, then drill straight into blocked project tasks.
- **Release readiness and launch maps**: map release tracks, workstreams, and pre-launch checklists on a single shared canvas.
- **Guided stakeholder walk-throughs**: activate `AutoStartTour = true` or click `"▶ Guided tour"` to run an automated 7-stop van Wijk camera tour that immediately yields back to the user on any click, drag, or scroll.
- **Interactive planning check-ins**: toggle task checklist items either directly on the deep-zoom canvas or inside the synchronized `SidePanel` inspector and watch progress bars update live.

## When not to use

- **Scanning deep nested trees row by row**: when users mainly expand and collapse arbitrary tree levels by text, use [Tree view](/arc/tree-view).
- **Flat clustering by account attribute**: `SemanticZoom` requires nested team → project → task containers; use [Customer galaxy](/arc/customer-galaxy) for attribute-grouped customer populations.
- **Tabular sorting across dozens of projects**: use [Data grid](/arc/data-grid) or [Table](/arc/table) when comparing project metrics across many rows simultaneously.
- **Tiny sidebar widgets**: the zoomable canvas needs dedicated horizontal and vertical space (`360px`–`480px` tall) for comfortable panning and zooming.

## Usage

Install `AwAUI.Arc.Blocks.Analytics` and register Arc theme tokens and analytics block controls once during application startup:

```bash
dotnet add package AwAUI.Arc.Blocks.Analytics
```

```csharp
ArcTheme.Register();
AwA.Arc.Blocks.ArcBlocksAnalyticsControls.Register();
// On your UIRoot mount:
ArcTheme.Attach(root);
```

### Declarative `.awaui`

```xml
@using AwA.Arc.Blocks

<SemanticZoom Title="Harbor Line Transit"
              Subtitle="Zoom from the organization down to every team, project, task, and live checklist."
              SidePanel="true" />
```

### C#

```csharp
using AwA.Arc.Blocks;

var orgMap = new SemanticZoom
{
    Title = "v3.0 Launch readiness map",
    Subtitle = "Zoom from release tracks down to launch blockers and checklists.",
    SidePanel = true,
    Teams =
    [
        new("web", "Web & Docs", "Marketing site, interactive docs, and changelog.", 8, 82, 0,
        [
            new("p-site", "Launch Microsite", "Clara V.", 90,
            [
                new("lt1", "Interactive hero canvas", "Clara V.", "Done", 5),
                new("lt2", "Pricing FAQ audit", "Theo M.", "In Review", 3),
            ], "Public launch microsite and interactive showcase."),
        ], "Clara V."),
    ],
};
```

### Examples

#### Guided tour

Set `AutoStartTour="true"` (or call `ToggleTour()`) to run the automated 7-stop van Wijk camera tour from teams down to individual task checklists and back out; any pointer pan, wheel zoom, or click cancels the tour immediately.

<Demo name="Guided tour" />

#### Side panel

Set `SidePanel="true"` to dock a `244px` live inspector beside the canvas displaying the currently focused team's projects, project's tasks, or task's interactive checklist.

<Demo name="Side panel" />

#### Your data · Release launch map

Pass any custom `IReadOnlyList<SemanticTeam>` hierarchy into `Teams` to map release trains, engineering portfolios, or platform initiatives with automatic layout packing and checklist generation.

<Demo name="Your data · Release launch map" />

#### Narrow container

Setting `CompactLayout="true"` reduces the stage height from `480px` to `360px` and hides the side panel column so the canvas stays spacious on smaller screens.

<Demo name="Narrow container" />

### Anatomy and states

1. **Header**: Displays `Title` and `Subtitle` at the top of the block.
2. **Infinite zoom canvas (`DrawingSurface`)**: Renders multi-scale background dot grids (`96 · 4^n · k`) with occlusion culling behind opaque project cards, team territories, project cards with batched people dots, and 9 LOD layers transitioning from overview task chips to interactive checklists.
3. **Top-left breadcrumb pill**: Tracks the focused node's ancestor path (`Organization › Team › Project › Task`), allowing one-click flight back to any level.
4. **Top-right guided tour button**: Toggles `"▶ Guided tour"` / `"■ Stop tour"`.
5. **Bottom-left minimap (`148 × 92`)**: Renders a retained static overview of teams and projects with a live accent viewport rectangle; clicking or dragging on the minimap jumps the camera immediately.
6. **Bottom-right zoom bar**: Provides `−`, live zoom readout (`1.0×`–`53.0×`), `+`, and `Fit` controls.
7. **Optional side inspector (`SidePanel = true`)**: Synchronizes with `_focusedBox` to navigate child items or toggle checklist checkboxes in sync with the canvas.

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-danger`, `--arc-foreground`, `--arc-scrim`, `--arc-success`, `--arc-surface`, `--arc-surface-muted`, `--arc-surface-raised`, `--arc-warning`

## Motion

- **Van Wijk zoom-and-pan flights**: Calling `FlyToTeam`, `FlyToProject`, clicking any node, or stepping through the guided tour follows a smooth van Wijk curve (`460 + 380·S ms` on `cubic-bezier(.65,0,.35,1)`), zooming out before panning across distant nodes and zooming cleanly into the target bounds.
- **LOD crossfades & scope dimming**: The 9 LOD layers and focus dimming (`TeamDim`, `ProjectDim`) ease smoothly (`τ ≈ 140ms`) as scale crosses level thresholds; dragging pans with release inertia (`×0.941/frame`) and rubber-band zoom limits.
- **Reduced & Off modes**: Honors `MotionLevel` and `ArcThemeManager.MotionLevel`, jumping camera positions, LOD crossfades, and tour stops immediately without continuous frame-loop interpolation.

## Accessibility and keyboard

- The main map `DrawingSurface` is keyboard-focusable (`tabindex="0"`), and every breadcrumb item, tour toggle button, zoom button, and side-panel row or checklist toggle is a standard `<button type="button">`.
- Health (`"On track"`, `"At risk"`, `"Off track"`) and task statuses (`"Done"`, `"In Review"`, `"In Progress"`, `"Blocked"`) are rendered with both semantic status colors and explicit text labels in project headers, task pills, and side-panel rows.
- Checklist toggles update team and project completion percentages across both the canvas and side inspector in lockstep.

### Keyboard interaction

| Key | Action |
| --- | --- |
| `+` / `=` | Zooms the organization canvas in by `1.5×`. |
| `-` / `_` | Zooms the organization canvas out by `1.5×`. |
| `0` / `Home` | Flies back to the full organization overview (`FitAll`). |
| `Escape` | Stops the guided tour if playing; otherwise zooms out one hierarchy level to the parent node or `FitAll`. |
| `Tab` / `Enter` | Navigates and activates breadcrumbs, tour toggle, zoom controls, and side-panel items. |

## API reference

Public properties and methods on `SemanticZoom` (inherits `AwAUI.UI.Component`):

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Title` | `string` | `"Harbor Line Transit"` | Primary organization title shown in the header and root breadcrumb. |
| `Subtitle` | `string` | `"Zoom from the organization down to every team, project, task, and live checklist."` | Descriptive subtitle rendered beneath `Title`. |
| `Teams` | `IReadOnlyList<SemanticTeam>` | `DefaultTeams (5)` | Organization tree of teams, projects, and tasks (5 teams, 22 projects, ~150 tasks by default). |
| `AutoStartTour` | `bool` | `false` | Automatically starts the 7-stop guided van Wijk camera tour on mount. |
| `SidePanel` | `bool` | `false` | Displays a `244px` scope & checklist inspector beside the map when not in compact mode. |
| `CompactLayout` | `bool` | `false` | Reduces stage height to `360px` and hides the side panel for compact screens. |
| `MotionLevel` | `ArcMotionLevel?` | `null` | Overrides `ArcThemeManager.MotionLevel` for this component instance. |
| `OnReady` | `Action<SemanticZoom>?` | `null` | Invoked once after mount so host code can trigger tours or programmatic flights. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

### Imperative methods

| Method | Signature | Description |
| --- | --- | --- |
| `FlyToTeam` | `void FlyToTeam(string teamId)` | Stops any active tour and flies along a van Wijk path into the matching team territory. |
| `FlyToProject` | `void FlyToProject(string teamId, string projectId)` | Stops any active tour and flies into the matching project card so task tiles crossfade in. |
| `FitAll` | `void FitAll()` | Stops any active tour, clears node focus, and returns smoothly to the `1×` overview. |
| `ToggleTour` | `void ToggleTour()` | Starts or stops the automated 7-stop guided van Wijk tour. |

## Supporting types

### `SemanticTeam` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Unique team identifier used by `FlyToTeam`. |
| `Name` | `string` | `—` | Team territory title rendered on the canvas, breadcrumbs, and side inspector. |
| `Description` | `string` | `—` | Short team summary displayed in the side panel when the team is focused. |
| `Headcount` | `int` | `—` | Team member count metadata. |
| `VelocityPts` | `int` | `—` | Sprint velocity points metadata for the team. |
| `ActiveAlerts` | `int` | `—` | Number of active alerts associated with the team. |
| `Projects` | `IReadOnlyList<SemanticProject>` | `—` | Nested projects laid out inside the team territory. |
| `Lead` | `string` | `"Team Lead"` | Name of the team lead shown in team metadata lines. |

### `SemanticProject` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Unique project identifier used by `FlyToProject`. |
| `Name` | `string` | `—` | Project card title rendered on the canvas, breadcrumbs, and side inspector. |
| `Owner` | `string` | `—` | Project lead name included in project metadata and contributor lists. |
| `ProgressPct` | `int` | `—` | Initial project completion percentage (`0`–`100`) updated dynamically as checklists change. |
| `Tasks` | `IReadOnlyList<SemanticTask>` | `—` | Tasks rendered inside the project card as overview chips, medium tiles, and deep detail cards. |
| `Description` | `string` | `""` | Optional project summary text. |

### `SemanticTask` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Unique task identifier. |
| `Title` | `string` | `—` | Task title displayed at task-tile and full-detail zoom levels. |
| `Assignee` | `string` | `—` | Task owner displayed in detail cards and the side panel. |
| `Status` | `string` | `—` | Task status (`"Done"`, `"In Review"`, `"In Progress"`, `"Blocked"`, or `"Todo"`), controlling chip color and initial checklist state. |
| `Points` | `int` | `—` | Story point estimate shown alongside the task due date. |

### `ArcMotionLevel` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Full` | `0` | Smooth van Wijk flights, inertial panning, LOD crossfades, and guided tour transitions. |
| `Reduced` | `1` | Reduced motion: jumps camera flights, tour stops, and LOD visibility directly. |
| `Off` | `2` | Motion disabled: all zoom, flight, and focus changes apply immediately. |

## Related

- [Tree view](/arc/tree-view): Expandable row-based hierarchy browser for deep trees.
- [Customer galaxy](/arc/customer-galaxy): 2,400-account spiral and attribute-clustered canvas explorer.
- [Activity terrain](/arc/activity-terrain): Weekly 7×24 hourly activity as a 3D bar terrain and heat map.
- [Revenue globe](/arc/revenue-globe): Live global payments map with great-circle arcs and 24-hour UTC replay.
- [Layout morph](/arc/layout-morph): Multi-layout card showcase morphing across Grid, Masonry, List, Stack, Carousel, and Helix.
- [Breadcrumb](/arc/breadcrumb): Standalone hierarchical path navigation primitive.

## Source

- `src/AwA.Arc.Blocks.Analytics/Blocks/Showpieces/SemanticZoom.cs`
- NuGet package: `AwAUI.Arc.Blocks.Analytics`
