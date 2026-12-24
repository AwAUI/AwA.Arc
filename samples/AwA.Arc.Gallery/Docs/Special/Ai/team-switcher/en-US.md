---
title: "Team switcher"
summary: "Multi-tenant workspace switcher with a logo/plan trigger, searchable menu with roles and Cmd/Ctrl+1..9 shortcuts, and inline workspace create or join forms."
---

<Demo name="Interactive Playground" />

## When to use

`TeamSwitcher` sits at the top of an app sidebar or header and moves people between the organizations, teams, projects, or stores they belong to. The trigger shows the active workspace's mark, name, and plan line (`"Enterprise · 214 members"`). Opening the popover reveals an inline search box (filtering by name, plan, or role), a `0.24 s` spring-gliding row highlight, `Cmd/Ctrl+1..9` shortcut keycaps, and inline forms for creating a workspace or joining with an invite code without leaving the page.

- **Multi-tenant SaaS apps**: One account belongs to multiple organizations, teams, or environments that share a workspace shell.
- **Account, project, or store pickers**: Users need instant search, role visibility, and numeric keyboard shortcuts to jump between tenants.
- **Inline workspace creation or invite acceptance**: Let users spin up a new workspace or paste an invite code directly inside the switcher popover.

## When not to use

- **A short static option list in a form**: Use [Select](/arc/select) or [Segmented control](/arc/segmented-control) instead.
- **Global navigation across routes and commands**: Use [Command palette](/arc/command-palette).
- **Switching views of the same dataset**: Use [Tabs](/arc/tabs).

## Usage

Install `AwAUI.Arc.Special.Ai` and register Arc theme tokens and growth controls once during application startup:

```bash
dotnet add package AwAUI.Arc.Special.Ai
```

```csharp
ArcTheme.Register();
AwA.Arc.Special.Ai.ArcSpecialGrowthControls.Register();
// On your UIRoot mount:
ArcTheme.Attach(root);
```

### Declarative `.awaui` usage

Bind `Value` (or `SelectedId`) to the active workspace id and pass your `Workspaces` list (or rely on `Simulation` while prototyping):

```xml
@using AwA.Arc.Special.Ai

<TeamSwitcher
    Value="acme"
    AllowCreate="true"
    AllowJoin="true" />
```

### Programmatic C# usage

Wire `SwitchHandler`, `CreateHandler`, and `JoinHandler` to your session and workspace APIs. While `SwitchHandler` runs, the trigger crossfades immediately to the target workspace with a shimmering `"Switching…"` line and spinner; if the task throws, it reverts cleanly to the previous workspace and surfaces the exception message in Danger tone for 4 seconds:

```csharp
using AwA.Arc.Special.Ai;

var switcher = new TeamSwitcher
{
    Value = "acme",
    Workspaces =
    [
        new("acme", "Acme", "Enterprise", 214, "Admin") { Logo = ArcIcons.Building2 },
        new("acme-labs", "Acme Labs", "Pro", 12, "Owner"),
    ],
    SwitchHandler = (ws, ct) => sessionService.SwitchWorkspaceAsync(ws.Id, ct),
    CreateHandler = async (name, ct) =>
    {
        var created = await workspaceApi.CreateAsync(name, ct);
        return new TeamSwitcherWorkspace(created.Id, created.Name, "Free", 1, "Owner");
    },
    JoinHandler = (invite, ct) => workspaceApi.JoinByInviteAsync(invite, ct),
    OnValueChanged = e => navigation.GoHome(e.Id),
    OnWorkspaceAdded = e => myWorkspaces.Add(e.Workspace),
};
```

## Examples

### Async Switch & Error Recovery

Toggle failure mode to watch the trigger crossfade to the target workspace with a shimmering `"Switching…"` line and rotating `LoaderCircle`, fail with a Danger `CircleAlert` message when `SwitchHandler` throws, and revert cleanly to the previous workspace.

<Demo name="Async Switch & Error Recovery" />

### TeamSwitcherTile Brand Marks & Monograms

`TeamSwitcherTile` renders standalone workspace tiles on retained `DrawingSurface` layers. Solid `TileBackground` brand colors automatically select WCAG-contrasting light or dark ink for `TileForeground`, while untinted workspaces hash `Name` deterministically onto Accent and Series 1–4 tints.

<Demo name="TeamSwitcherTile Brand Marks & Monograms" />

## Anatomy and states

1. **Trigger**: `52 px` tall button filling its container up to `360 px` wide, rendering a `32 px` `TeamSwitcherTile`, workspace name, plan/member line, and a `ChevronsUpDown` icon that turns into a spinning `LoaderCircle` during async switches.
2. **Search input**: Filters workspaces by `Name`, `Plan`, or `Role` in place with zero DOM rebuilds. Focus remains in the search field while arrow keys move the highlight. If nothing matches, pressing `Enter` opens the Create workspace view pre-filled with the query.
3. **Workspace rows**: `48 px` rows (up to six visible before scrolling) showing the `28 px` tile, truncated name and plan line, role label, `⌘1..9` / `Ctrl 1..9` shortcut keycap, and a stroke-drawn check mark on the active workspace.
4. **Action rows**: `Create workspace` (`AllowCreate`) and `Join with invite` (`AllowJoin`) below a hairline divider.
5. **Inline Create & Join views**: Crossfade in place (`±6 px` directional slide) inside the same panel height with validation error display below the input.

### Simulation and empty state

When `Workspaces` is `null`, `TeamSwitcher` plays `Simulation` (`TeamSwitcherSimulation.CreateDefault()` by default, featuring sample workspaces and invite codes). Your own `Workspaces` always take precedence, and setting `Simulation = null` with `Workspaces = null` shows the `"No workspace"` empty state above Create and Join actions.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events use standard C# delegate callbacks (`Action<T>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

All animations run on a single `UIClock` loop with zero idle timers and zero per-frame DOM rebuilds, obeying `ArcThemeManager.MotionLevel` (or `MotionLevelOverride`):

| Change | Full | Reduced | Off |
| --- | --- | --- | --- |
| Menu open / close | `180 ms` scale (`0.98 → 1.0`) + fade in; `120 ms` fade/scale out | `120 ms` opacity fade | Immediate |
| Row highlight | `0.24 s` bounce-free spring glide across rows and action items | Snaps to target row | Immediate |
| Trigger workspace swap | Independent `100 ms` out / `160 ms` in + `2 px` rise crossfades; shimmering `"Switching…"` + spinner | `120 ms` fade, no shimmer | Immediate |
| Create / Join view swap | `100 ms` out / `160 ms` in with `±6 px` directional slide | `120 ms` opacity fade | Immediate |

## Accessibility and keyboard

- The trigger exposes `aria-haspopup="dialog"`, `aria-expanded`, `aria-busy`, and a composite `aria-label` from `Labels.Trigger(name, plan)` (or `Labels.NoWorkspace` when empty).
- The workspace list uses `role="listbox"` with `role="option"` rows and `aria-selected` on the active workspace, paired with a check icon so selection is never conveyed by color alone.
- A polite live region (`aria-live="polite"`, `aria-atomic="true"`) announces switch start, completion, simulated actions, and errors.

### Keyboard interaction

| Key | Action |
| --- | --- |
| `Enter` / `Space` / `ArrowDown` | On the trigger, opens the menu and moves focus to the search input. |
| `ArrowUp` / `ArrowDown` | Moves the highlight across visible workspaces and Create/Join actions, wrapping at ends. |
| `PageUp` / `PageDown` / `Home` / `End` | Jumps by page or to the first/last item in the menu. |
| `Enter` | Switches to the highlighted workspace, opens the highlighted action, or opens Create pre-filled when search has no matches. |
| `Cmd+1..9` / `Ctrl+1..9` | Directly selects workspace 1–9 while focus is inside the switcher. |
| `Escape` | Steps back from Create/Join form, clears search, or closes the menu and returns focus to the trigger. |
| `Tab` / `Shift+Tab` | Moves through focusable controls or closes the menu when tabbing out. |

## Responsive and performance notes

- **Responsive sizing**: The trigger is `52 px` tall and stretches to fill its container; the menu enforces a `288 px` minimum width so workspace names and plan lines remain legible inside narrow sidebars, with text truncation (`truncate`) preventing multi-line wrapping.
- **Zero-rebuild architecture**: Filtering, highlight gliding, label crossfades, and inline form transitions mutate retained `DrawingSurface` engines and element style overrides directly without rebuilding the component tree.

## API reference

Public properties and callbacks on `TeamSwitcher`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `AllowCreate` | `bool` | `true` | Shows the Create workspace action row in the menu. |
| `AllowJoin` | `bool` | `true` | Shows the Join with invite action row in the menu. |
| `DefaultOpen` | `bool` | `false` | Whether the menu starts open on initial mount. |
| `IsOpen` | `bool` | `false` | Controls whether the popover menu is open. |
| `Labels` | `TeamSwitcherLabels` | `Default` | Localization table for headings, shortcuts, validation errors, and announcements. |
| `MotionLevelOverride` | `ArcMotionLevel?` | `null` | Per-instance `Full` / `Reduced` / `Off` motion override; `null` follows `ArcThemeManager`. |
| `SelectedId` | `string?` | `null` | Controlled or initial active workspace id (alias for `Value`). |
| `SimulatedDelay` | `TimeSpan` | `0 ms` | Duration of simulated switch, create, and join when no async handler is provided. |
| `Simulation` | `TeamSwitcherSimulation?` | `CreateDefault()` | Demo workspaces, invite codes, and create defaults used when `Workspaces` is `null`; set explicitly to `null` for empty state. |
| `Value` | `string?` | `null` | Active workspace id (`SelectedId` alias). |
| `Workspaces` | `IReadOnlyList<TeamSwitcherWorkspace>?` | `null` | Ordered workspaces; the first 9 receive `Cmd/Ctrl+1..9` shortcuts. |
| `CreateHandler` | `Func<string, CancellationToken, Task<TeamSwitcherWorkspace?>>?` | `null` | Async handler creating a workspace from its name; return it to add and switch, or throw to show an inline error. |
| `JoinHandler` | `Func<string, CancellationToken, Task<TeamSwitcherWorkspace?>>?` | `null` | Async handler joining a workspace from an invite code or link; throw to show an inline error. |
| `OnOpenChanged` | `Action<TeamSwitcherOpenChangedEventArgs>?` | `null` | Invoked when the popover menu opens or closes. |
| `OnReady` | `Action<TeamSwitcher>?` | `null` | Invoked once on mount with this live `TeamSwitcher` instance. |
| `OnSwitch` | `Action<TeamSwitcherWorkspace>?` | `null` | Backward-compatible callback invoked when a workspace switch completes. |
| `OnSwitchFailed` | `Action<TeamSwitcherSwitchFailedEventArgs>?` | `null` | Invoked when `SwitchHandler` throws and the switcher reverts. |
| `OnValueChanged` | `Action<TeamSwitcherValueChangedEventArgs>?` | `null` | Invoked when a workspace switch completes with new and previous workspaces. |
| `OnWorkspaceAdded` | `Action<TeamSwitcherWorkspaceAddedEventArgs>?` | `null` | Invoked when a workspace is created or joined from the menu. |
| `OnWorkspaceCreated` | `Action<TeamSwitcherWorkspace>?` | `null` | Backward-compatible callback invoked when a new workspace is created. |
| `SwitchHandler` | `Func<TeamSwitcherWorkspace, CancellationToken, Task>?` | `null` | Async workspace loader; throwing reverts to the previous workspace and shows a Danger alert for 4 seconds. |
| `Class` | `string?` | `null` | Additional CSS utility classes on the outer root. |
| `Rest` | `AttributeDictionary?` | `null` | Unmatched attributes forwarded to the rendered root element. |

## Supporting types

### `ArcMotionLevel` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Full` | `0` | Full spring physics, scale/fade popover presence, and shimmer effects. |
| `Reduced` | `1` | Reduced motion: plain `120 ms` opacity fades without glides or shimmer. |
| `Off` | `2` | Motion disabled: all popover and label transitions snap immediately. |

### `TeamSwitcherAddKind` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Created` | `0` | Workspace added through the inline Create workspace form. |
| `Joined` | `1` | Workspace added through the inline Join with invite form. |

### `TeamSwitcherLabels` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Trigger` | `Func<string, string, string>` | `—` | Trigger accessible name formatted from workspace name and plan. |
| `PlanLine` | `Func<string, int?, string>` | `—` | Secondary trigger/row line formatting plan and member count (e.g. `"Enterprise · 214 members"`). |
| `NoWorkspace` | `string` | `"No workspace"` | Label shown on the trigger and empty list when no workspaces exist. |
| `Switching` | `string` | `"Switching..."` | Shimmering trigger line displayed while an async switch is running. |
| `Search` | `string` | `"Search workspaces..."` | Search field placeholder and accessible name. |
| `Workspaces` | `string` | `"Workspaces"` | Heading displayed above the workspace list. |
| `ListName` | `string` | `"Workspaces"` | Accessible `aria-label` of the workspace `listbox`. |
| `NoMatches` | `Func<string, string>` | `—` | Empty search message formatted with the active query. |
| `NoMatchesHint` | `string` | `"Press Enter to create"` | Hint shown below `NoMatches` explaining the Enter-to-create shortcut. |
| `Shortcut` | `Func<int, bool, string>` | `—` | Keycap text for the nth workspace (`1..9`) for macOS (`⌘`) or Windows/Linux (`Ctrl`). |
| `ShortcutName` | `Func<int, bool, string>` | `—` | Screen-reader shortcut text (`"Command 1"`, `"Control 1"`). |
| `Current` | `string` | `"current"` | Suffix appended to the active workspace's accessible name. |
| `CreateWorkspace` | `string` | `"Create workspace"` | Action row label and Create view heading. |
| `JoinWorkspace` | `string` | `"Join with invite"` | Action row label and Join view heading. |
| `Back` | `string` | `"Back"` | Accessible name of the back button inside Create and Join views. |
| `NameLabel` | `string` | `"Workspace name"` | Field label in the Create workspace view. |
| `NamePlaceholder` | `string` | `"Acme Labs"` | Field placeholder in the Create workspace view. |
| `NameDescription` | `string` | `—` | Helper caption shown under the workspace name input. |
| `Create` | `string` | `"Create"` | Submit button label in the Create workspace view. |
| `InviteLabel` | `string` | `"Invite link or code"` | Field label in the Join with invite view. |

### `TeamSwitcherOpenChangedEventArgs` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `IsOpen` | `bool` | `—` | `true` when the popover menu opened, `false` when it closed. |

### `TeamSwitcherSimulation` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Workspaces` | `IReadOnlyList<TeamSwitcherWorkspace>` | `—` | Ordered demo workspaces displayed when `Workspaces` is `null`. |
| `Invites` | `IReadOnlyList<TeamSwitcherSimulationInvite>` | `—` | Sample invite codes accepted by the simulated join flow. |
| `CreatedPlan` | `string?` | `"Free"` | Plan assigned to workspaces created by the simulated create flow. |
| `CreatedRole` | `string?` | `"Owner"` | Role assigned to workspaces created by the simulated create flow. |

### `TeamSwitcherSimulationInvite` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Code` | `string` | `—` | Case-insensitive invite code (or last path segment of an invite URL). |
| `Workspace` | `TeamSwitcherWorkspace?` | `null` | Workspace joined when the code is submitted. |

### `TeamSwitcherSwitchFailedEventArgs` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Workspace` | `TeamSwitcherWorkspace` | `—` | Target workspace that failed to load before reverting. |
| `Error` | `Exception` | `—` | Exception thrown by `SwitchHandler`; its message is shown on the trigger. |

### `TeamSwitcherValueChangedEventArgs` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Identifier of the newly active workspace. |
| `Workspace` | `TeamSwitcherWorkspace` | `—` | Newly active `TeamSwitcherWorkspace`. |
| `Previous` | `TeamSwitcherWorkspace?` | `null` | Previously active workspace, or `null` if none. |

### `TeamSwitcherWorkspace` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Stable unique workspace identifier. |
| `Name` | `string` | `—` | Human-readable workspace name displayed in the trigger and list. |
| `Plan` | `string?` | `null` | Subscription tier name (e.g. `"Enterprise"`, `"Pro"`). |
| `Members` | `int?` | `null` | Optional member count rendered alongside `Plan`. |
| `Role` | `string?` | `null` | Current user's role in the workspace (e.g. `"Admin"`, `"Owner"`). |
| `Logo` | `SvgDocument?` | `null` | Optional `24 × 24` brand mark drawn in the tile instead of the monogram letter. |
| `TileBackground` | `Color?` | `null` | Optional solid tile background color; `null` hashes `Name` deterministically across Accent and Series 1–4. |
| `TileForeground` | `Color?` | `null` | Optional ink color for the glyph or monogram; `null` chooses WCAG-contrasting light or dark ink automatically. |

### `TeamSwitcherWorkspaceAddedEventArgs` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Workspace` | `TeamSwitcherWorkspace` | `—` | Newly created or joined workspace that is now active. |
| `Kind` | `TeamSwitcherAddKind` | `—` | Indicates whether the workspace was `Created` or `Joined`. |
| `IsSimulated` | `bool` | `false` | `true` when the built-in simulation handled creation or joining. |

## Related

- [Dropdown menu](/arc/dropdown-menu): Focused action menu anchored to a trigger button.
- [Popover](/arc/popover): Lightweight anchored surface for contextual controls.
- [Avatar](/arc/avatar): Compact identity badge with monogram fallback.
- [Command palette](/arc/command-palette): Searchable global launcher for routes and actions.
- [Sidebar](/arc/sidebar): Collapsible navigation shell hosting workspace switchers.

## Source

- `src/AwA.Arc.Special.Growth/Ai/TeamSwitcher.cs`
- NuGet package: `AwAUI.Arc.Special.Ai`
