---
title: "Notification preferences"
summary: "A notification routing matrix of events by channel with column ripple toggles, per-row mute, autosave ticks with undo, a project overrides drawer, and a live preview of every enabled channel."
---

<Demo name="Notification preferences" />

## When to use

`NotificationPreferences` — A notification routing matrix of events by channel with column ripple toggles, per-row mute, autosave ticks with undo, a project overrides drawer, and a live preview of every enabled channel.

- Use when you need a notification routing matrix of events by channel with column ripple toggles, per-row mute, autosave ticks with undo, a project overrides drawer, and a live preview of every enabled channel.
- **Rapid product scaffolding**: drop complete, theme-token-consistent sections into dashboards, marketing sites, or SaaS consoles.
- **Consistent interaction patterns**: reuse battle-tested headers, auth flows, billing views, and empty states across teams.

## When not to use

- Do not choose this only for visual novelty when a simpler sibling primitive or block satisfies the same user intent.

## Usage

Install `AwAUI.Arc.Blocks.App` and make sure Arc theme tokens and controls are registered once during application startup:

```bash
dotnet add package AwAUI.Arc.Blocks.App
```

```csharp
ArcTheme.Register();
AwA.Arc.Blocks.ArcBlocksAppControls.Register();
// On your UIRoot mount:
ArcTheme.Attach(root);
```

## Anatomy and states

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`, `--arc-surface-muted`, `--arc-surface-raised`, `--arc-text-muted`, `--arc-text-secondary`

## Motion

- Honors `ArcThemeManager.MotionLevel`: **Full** plays spring/transition motion, **Reduced** falls back to short crossfades without spatial movement, and **Off** snaps immediately.

## Accessibility and keyboard

- **Semantic roles**: `checkbox`, `columnheader`, `grid`, `gridcell`, `none`, `region`, `row`, `rowgroup`, `rowheader`, `status`.
- **ARIA attributes**: `aria-checked`, `aria-current`, `aria-disabled`, `aria-expanded`, `aria-haspopup`, `aria-hidden`, `aria-keyshortcuts`, `aria-label`, `aria-live`, `aria-pressed`, `aria-selected`.
- Provide a descriptive `aria-label` (via `Rest` or `Attributes`) whenever a trigger uses an icon without visible text.

### Keyboard interaction

| Key | Action |
| --- | --- |
| `ArrowDown` | Moves focus or selection to the next item, row, or step. |
| `ArrowLeft` | Moves left, decrements the value, or collapses an expanded item. |
| `ArrowRight` | Moves right, increments the value, or expands a collapsed item. |
| `ArrowUp` | Moves focus or selection to the previous item, row, or step. |
| `End` | Jumps to the last item, maximum value, or end of the view. |
| `Home` | Jumps to the first item, minimum value, or start of the view. |

## API reference

Public properties and callbacks on `NotificationPreferences`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `DefaultEvent` | `string?` | `null` | Event shown in the preview on first render. Defaults to the first event. |
| `Description` | `string` | `"Choose where each event reaches you. Changes save as you go."` | Line under the heading. Pass an empty string to hide it. |
| `Recipient` | `NotificationRecipient` | `NotificationRecipient` | Who the preview is addressed to (default Emma Collins at Northwind). |
| `Title` | `string` | `"Notifications"` | Block heading. Default `"Notifications"`. |
| `Categories` | `IReadOnlyList<NotificationCategoryDef>?` | `null` | Event groups in display order. Defaults to the built-in sample categories. |
| `Channels` | `IReadOnlyList<NotificationChannelDef>?` | `null` | Channel columns (email, push, slack, in-app by default). |
| `Muted` | `IReadOnlyList<string>?` | `null` | Event ids that start muted (default `["status"]`). A muted event keeps its channel choices but sends nothing. |
| `Overrides` | `IReadOnlyDictionary<string, IReadOnlyDictionary<string, IReadOnlyDictionary<NotificationChannelId, bool>>>?` | `null` | Initial per-project cells, keyed by project then event. Only cells that differ from the default count as overrides. |
| `Projects` | `IReadOnlyList<NotificationProjectDef>?` | `null` | Projects that can override the default, each with an id, name and lead. |
| `Routing` | `IReadOnlyDictionary<string, IReadOnlyDictionary<NotificationChannelId, bool>>?` | `null` | Initial workspace default: which channels each event goes to. |
| `OnChange` | `Func<NotificationPreferencesState, Task>?` | `null` | Called once changes settle (debounced about 380 ms) with the full routing, muted list and overrides. Return a task: while it runs the status reads Saving, when it completes the changed cells show a saved tick, and a fault shows Couldn't save with a retry. Returning `null` counts as an immediate success. Without it, saving is simulated. |
| `Class` | `string?` | `null` | Class on the root section. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## Supporting types

### `NotificationCategoryDef` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Stable identifier for the model instance. |
| `Title` | `string` | `—` | Block heading. Default `"Notifications"`. |
| `Events` | `IReadOnlyList<NotificationEventDef>` | `—` | Collection data supplied by the consuming application. |

### `NotificationChannelDef` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `NotificationChannelId` | `—` | Stable identifier for the model instance. |
| `Label` | `string` | `—` | Display label shown in the UI. |
| `ShortLabel` | `string` | `—` | Text data supplied by the consuming application. |

### `NotificationChannelId` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Email` | `0` |  |
| `Push` | `1` |  |
| `Slack` | `2` |  |
| `InApp` | `3` |  |

### `NotificationEventDef` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Stable identifier for the model instance. |
| `Label` | `string` | `—` | Display label shown in the UI. |
| `Preview` | `NotificationPreviewCopy` | `—` | Structured data supplied by the consuming application. |
| `ActorName` | `string?` | `—` | Text data supplied by the consuming application. |
| `ActorInitials` | `string?` | `—` | Text data supplied by the consuming application. |
| `LockedChannels` | `IReadOnlySet<NotificationChannelId>?` | `—` | Collection data supplied by the consuming application. |
| `LockReason` | `string?` | `—` | Text data supplied by the consuming application. |
| `UnmutableReason` | `string?` | `—` | Text data supplied by the consuming application. |
| `ActorPhoto` | `string?` | `—` | Text data supplied by the consuming application. |

### `NotificationPreferencesState` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Routing` | `IReadOnlyDictionary<string, IReadOnlyDictionary<NotificationChannelId, bool>>` | `—` | Initial workspace default: which channels each event goes to. |
| `Muted` | `IReadOnlyList<string>` | `—` | Event ids that start muted (default `["status"]`). A muted event keeps its channel choices but sends nothing. |
| `Overrides` | `IReadOnlyDictionary<string, IReadOnlyDictionary<string, IReadOnlyDictionary<NotificationChannelId, bool>>>` | `—` | Initial per-project cells, keyed by project then event. Only cells that differ from the default count as overrides. |

### `NotificationProjectDef` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Stable identifier for the model instance. |
| `Name` | `string` | `—` | Display or lookup name for the model instance. |
| `Lead` | `string` | `—` | Text data supplied by the consuming application. |

### `NotificationRecipient` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Name` | `string` | `—` | Display or lookup name for the model instance. |
| `Email` | `string` | `—` | Text data supplied by the consuming application. |
| `Workspace` | `string` | `—` | Text data supplied by the consuming application. |

## Related

- [Settings page](/arc/settings-page): A full settings page: section navigation with an account card, the chosen section beside it, and a save bar for unsaved changes.
- [Settings command](/arc/settings-command): Find any setting from one search field and change it in place: toggles flip, choices cycle and links open, all from the keyboard.
- [Security settings](/arc/security-settings): A security checkup, password change, two-step verification and signed-in sessions, each handled in place.
- [Billing overview](/arc/billing-overview): The current plan, next charge, payment method and invoice history on one page, with the actions next to each.
- [Usage billing](/arc/usage-billing): A metered billing period: spend so far, a projected total, daily spend, overage per meter and a spending limit.

## Source

- `src/AwA.Arc.Blocks.App/Blocks/Settings/NotificationPreferences.cs`
- NuGet package: `AwAUI.Arc.Blocks.App`
