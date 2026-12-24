---
title: "Team switcher"
summary: "Workspace/organization switcher pill with plan badges."
---

<Demo name="Interactive Playground" />

## When to use

`TeamSwitcher` — Workspace/organization switcher pill with plan badges.

- Use when you need workspace/organization switcher pill with plan badges.
- **Agent observability and control**: visualize live reasoning traces, tool invocations, token budgets, handoffs, and execution plans.
- **AI-assisted authoring**: pair ghost text, code diffs, tone tuning, translation, and dictation seamlessly inside user workflows.
- **AI platform operations**: manage model comparisons, provider API keys, usage costs, latency health, and upgrade prompts.

## When not to use

- Do not choose this only for visual novelty when a simpler sibling primitive or block satisfies the same user intent.

## Usage

Install `AwAUI.Arc.Special.Ai` and make sure Arc theme tokens and controls are registered once during application startup:

```bash
dotnet add package AwAUI.Arc.Special.Ai
```

```csharp
ArcTheme.Register();
AwA.Arc.Special.Ai.ArcSpecialGrowthControls.Register();
// On your UIRoot mount:
ArcTheme.Attach(root);
```

## Examples

### Async Switch & Error Recovery

Demonstrates custom SwitchHandler latency and error recovery: toggle failure mode to watch the trigger crossfade to the target workspace, fail with a Danger CircleAlert message, and revert cleanly.

<Demo name="Async Switch & Error Recovery" />

### TeamSwitcherTile Brand Marks & Monograms

Standalone workspace tiles drawn on retained DrawingSurfaces: solid brand colors pick WCAG-contrasting ink automatically, while untinted workspaces hash deterministically onto Accent and Series 1–4.

<Demo name="TeamSwitcherTile Brand Marks & Monograms" />

## Anatomy and states

`TeamSwitcher` renders custom geometry through AwAUI's retained drawing surface (`DrawingSurface` / `PaintSurface`), updating automatically when theme tokens or DPI change.

### Interaction states

- **Open / Closed** (`Open` / `DefaultOpen`): supports both controlled and uncontrolled disclosure lifecycles.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- Multi-tenant SaaS workspace & team switcher engineered for extreme performance with 0 per-frame DOM rebuilds and 0 idle timers: Trigger with retained DrawingSurface face (32 px brand/monogram tile, workspace name, plan & member count) with independent label-swap crossfades (`100 ms` out / `160 ms` in + `2 px` rise), shimmering `Switching…` state, Danger `CircleAlert` error recovery, and spring-rotated `ChevronsUpDown` / rotating `LoaderCircle` spinner.
- Dropdown popover with `180 ms` enter / `120 ms` exit scale+fade presence, zero-DOM-rebuild search filter (name, plan, role), single bounce-free spring gliding highlight (`0.24 s`), stroke-drawn active check, `⌘1..9` / `Ctrl 1..9` shortcut keycaps & keyboard handler, and full `ArrowUp`/`ArrowDown`/`PageUp`/`PageDown`/`Home`/`End`/`Enter`/`Escape`/`Tab` navigation.
- Light/Dark OKLCH parity, `Full`/`Reduced`/`Off` motion compliance, NativeAOT safe, and 100% backward compatible.
- Honors `ArcThemeManager.MotionLevel`: **Full** plays spring/transition motion, **Reduced** falls back to short crossfades without spatial movement, and **Off** snaps immediately.
- Drives time-based animations through AwAUI's `UIClock` so timing stays deterministic across desktop, headless tests, and browser frames.

## Accessibility and keyboard

- Dropdown popover with `180 ms` enter / `120 ms` exit scale+fade presence, zero-DOM-rebuild search filter (name, plan, role), single bounce-free spring gliding highlight (`0.24 s`), stroke-drawn active check, `⌘1..9` / `Ctrl 1..9` shortcut keycaps & keyboard handler, and full `ArrowUp`/`ArrowDown`/`PageUp`/`PageDown`/`Home`/`End`/`Enter`/`Escape`/`Tab` navigation.
- **Semantic roles**: `dialog`, `listbox`, `option`.
- **ARIA attributes**: `aria-atomic`, `aria-busy`, `aria-expanded`, `aria-haspopup`, `aria-hidden`, `aria-label`, `aria-live`, `aria-selected`.
- Provide a descriptive `aria-label` (via `Rest` or `Attributes`) whenever a trigger uses an icon without visible text.

### Keyboard interaction

| Key | Action |
| --- | --- |
| `ArrowDown` | Moves focus or selection to the next item, row, or step. |
| `ArrowUp` | Moves focus or selection to the previous item, row, or step. |
| `End` | Jumps to the last item, maximum value, or end of the view. |
| `Enter` | Activates the focused control or confirms the current selection. |
| `Escape` | Closes the active overlay, cancels editing, or clears transient focus. |
| `Home` | Jumps to the first item, minimum value, or start of the view. |
| `PageDown` | Moves selection or viewport forward by one page. |
| `PageUp` | Moves selection or viewport backward by one page. |
| `Tab` / `Shift+Tab` | Moves keyboard focus forward or backward through focusable controls. |

## Responsive and performance notes

- **Performance**: Multi-tenant SaaS workspace & team switcher engineered for extreme performance with 0 per-frame DOM rebuilds and 0 idle timers: Trigger with retained DrawingSurface face (32 px brand/monogram tile, workspace name, plan & member count) with independent label-swap crossfades (`100 ms` out / `160 ms` in + `2 px` rise), shimmering `Switching…` state, Danger `CircleAlert` error recovery, and spring-rotated `ChevronsUpDown` / rotating `LoaderCircle` spinner.

## API reference

Public properties and callbacks on `TeamSwitcher`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `AllowCreate` | `bool` | `true` | Shows the Create workspace action row in the menu (default true). |
| `AllowJoin` | `bool` | `true` | Shows the Join with invite action row in the menu (default true). |
| `DefaultOpen` | `bool` | `false` | Whether the menu starts open. |
| `IsOpen` | `bool` | `false` | Whether the menu is currently open. |
| `Labels` | `TeamSwitcherLabels` | `Default` | Complete localization table for headings, shortcuts, validation errors, and polite announcements. |
| `MotionLevelOverride` | `ArcMotionLevel?` | `Theme MotionLevel` | Per-instance Full / Reduced / Off motion compliance. |
| `SelectedId` | `string?` | `null` | Controlled or initial active workspace id (backward-compatible alias for Value). |
| `SimulatedDelay` | `TimeSpan` | `0 ms` | Duration of simulated switch, create, and join when no async handler is provided. |
| `Simulation` | `TeamSwitcherSimulation?` | `Default 6-workspace` | Demo workspaces, invite codes, and created plan/role when Workspaces is null. Set explicitly to null for empty state. |
| `Value` | `string?` | `null` | The id of the active workspace (1:1 AwA.Arc alias for SelectedId). |
| `Workspaces` | `IReadOnlyList<TeamSwitcherWorkspace>?` | `Simulation list` | Workspaces shown in order; first 9 receive Cmd/Ctrl+1..9 shortcuts. |
| `CreateHandler` | `Func<string, CancellationToken, Task<TeamSwitcherWorkspace>>?` | `null` | Custom async handler to create a workspace from its name. Return the created workspace to add and switch to it (or null to only close the menu); throw to display the error under the field. |
| `JoinHandler` | `Func<string, CancellationToken, Task<TeamSwitcherWorkspace>>?` | `null` | Custom async handler to join a workspace from an invite link or code. Return the joined workspace to add and switch to it; throw to display the error under the field. |
| `OnOpenChanged` | `Action<TeamSwitcherOpenChangedEventArgs>?` | `null` | Invoked when the menu opens or closes. |
| `OnReady` | `Action<TeamSwitcher>?` | `null` | Invoked once mounted with this component instance (useful for imperative control & tests). |
| `OnSwitch` | `Action<TeamSwitcherWorkspace>?` | `null` | Backward-compatible callback invoked when a workspace switch completes. |
| `OnSwitchFailed` | `Action<TeamSwitcherSwitchFailedEventArgs>?` | `null` | Invoked when SwitchHandler throws and the switcher reverts. |
| `OnValueChanged` | `Action<TeamSwitcherValueChangedEventArgs>?` | `null` | Invoked when a workspace switch completes with new and previous workspaces. |
| `OnWorkspaceAdded` | `Action<TeamSwitcherWorkspaceAddedEventArgs>?` | `null` | Invoked when a workspace is created or joined from the menu. |
| `OnWorkspaceCreated` | `Action<TeamSwitcherWorkspace>?` | `null` | Backward-compatible callback invoked when a new workspace is created. |
| `SwitchHandler` | `Func<TeamSwitcherWorkspace, CancellationToken, Task>?` | `null (simulated)` | Custom async workspace loader; throwing reverts to previous workspace and shows Danger alert for 4 seconds. |
| `Class` | `string?` | `null` | Optional extra CSS classes on the outer root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## Supporting types

### `ArcMotionLevel` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Full` | `0` | Full spring physics and transitions. |
| `Reduced` | `1` | Reduced motion: quick fades, no scale/stretch springs. |
| `Off` | `2` |  |

### `TeamSwitcherAddKind` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Created` | `0` | Made with Create workspace. |
| `Joined` | `1` | Joined with an invite link or code. |

### `TeamSwitcherLabels` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Trigger` | `Func<string, string, string>` | `—` | The trigger's accessible name, from the workspace and its plan: "Northwind, Enterprise plan". |
| `PlanLine` | `Func<string, int?, string>` | `—` | The line under a name: the plan and the member count, "Enterprise · 214 members". |
| `NoWorkspace` | `string` | `—` | The trigger's name line, and the menu's list, when there is no workspace. |
| `Switching` | `string` | `—` | The shimmering line on the trigger while a workspace loads. |
| `Search` | `string` | `—` | The search field's placeholder and accessible name. |
| `Workspaces` | `string` | `—` | The heading over the list. |
| `ListName` | `string` | `—` | The list's accessible name for screen readers. |
| `NoMatches` | `Func<string, string>` | `—` | What the list says when nothing matches the search. |
| `NoMatchesHint` | `string` | `—` | The hint under NoMatches: Enter opens Create workspace with the name filled in. |
| `Shortcut` | `Func<int, bool, string>` | `—` | The keyboard shortcut of the nth workspace (1 to 9). The flag is true on macOS/iOS (Command), false elsewhere (Ctrl). |
| `ShortcutName` | `Func<int, bool, string>` | `—` | The shortcut as screen readers read it: "Command 1", "Control 1". |
| `Current` | `string` | `—` | Added to the accessible name of the active workspace's row. |
| `CreateWorkspace` | `string` | `—` | The action row and the title of the create view. |
| `JoinWorkspace` | `string` | `—` | The action row and the title of the join view. |
| `Back` | `string` | `—` | The back button of the create and join views. |
| `NameLabel` | `string` | `—` | The create view's field label. |
| `NamePlaceholder` | `string` | `—` | The create view's field placeholder. |
| `NameDescription` | `string` | `—` | The create view's note under the field. |
| `Create` | `string` | `—` | The create view's submit button. |
| `InviteLabel` | `string` | `—` | The join view's field label. |

### `TeamSwitcherOpenChangedEventArgs` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `IsOpen` | `bool` | `—` | True when the menu opened, false when it closed. |

### `TeamSwitcherSimulation` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Workspaces` | `IReadOnlyList<TeamSwitcherWorkspace>` | `—` | The workspaces the switcher shows, in order (the first nine get Cmd/Ctrl+1 to 9). |
| `Invites` | `IReadOnlyList<TeamSwitcherSimulationInvite>` | `—` | The invites the simulated join accepts. |
| `CreatedPlan` | `string?` | `—` | The plan of a workspace the simulated create makes, such as "Free"; null shows none. |
| `CreatedRole` | `string?` | `—` | Your role in a workspace the simulated create makes, such as "Owner"; null shows none. |

### `TeamSwitcherSimulationInvite` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Code` | `string` | `—` | The code, such as "ADATUM-4821"; matches ignoring case, on its own or as the last path segment of a link. |
| `Workspace` | `TeamSwitcherWorkspace?` | `—` | The workspace the code joins. |

### `TeamSwitcherSwitchFailedEventArgs` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Workspace` | `TeamSwitcherWorkspace` | `—` | The workspace that is now active. |
| `Error` | `Exception` | `—` | What the switch delegate threw; its message is shown on the trigger. |

### `TeamSwitcherValueChangedEventArgs` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Stable identifier for the model instance. |
| `Workspace` | `TeamSwitcherWorkspace` | `—` | The workspace that is now active. |
| `Previous` | `TeamSwitcherWorkspace?` | `—` | The workspace that was active before, if any. |

### `TeamSwitcherWorkspace` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Stable identifier for the model instance. |
| `Name` | `string` | `—` | Display or lookup name for the model instance. |
| `Plan` | `string?` | `—` | The plan and member count. |
| `Members` | `int?` | `—` | Structured data supplied by the consuming application. |
| `Role` | `string?` | `—` | Text data supplied by the consuming application. |
| `Logo` | `SvgDocument?` | `—` | Optional 24 × 24 brand mark drawn in the tile instead of the first letter, scaled with the tile. Null draws the uppercase monogram letter. |
| `TileBackground` | `Color?` | `—` | Optional solid brand color for the tile background. Null tints the tile from the theme's accent and series colors deterministically from Name. |
| `TileForeground` | `Color?` | `—` | Optional color for the letter or mark on TileBackground. Null selects light or dark ink via WCAG relative luminance contrast (or the tint color on a tinted tile). |

### `TeamSwitcherWorkspaceAddedEventArgs` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Workspace` | `TeamSwitcherWorkspace` | `—` | The workspace that is now active. |
| `Kind` | `TeamSwitcherAddKind` | `—` | Whether it was created or joined. |
| `IsSimulated` | `bool` | `—` | True when the switcher's built-in simulation created or joined it (no delegate was set). |

## Related

- [Agent status](/arc/agent-status): Compact live agent activity status pill.
- [Tool call](/arc/tool-call): Expandable structured tool invocation arguments & result card.
- [Agent plan](/arc/agent-plan): Step-by-step executable agent plan checklist.
- [Agent timeline](/arc/agent-timeline): Chronological trace of agent steps, latency and tokens.
- [Context window](/arc/context-window): Token budget meter visualizing system, prompt and history usage.

## Source

- `src/AwA.Arc.Special.Growth/Ai/TeamSwitcher.cs`
- NuGet package: `AwAUI.Arc.Special.Ai`
