---
title: "Notification preferences"
summary: "A notification routing matrix of events by channel with column ripple toggles, per-row mute, autosave ticks with undo, a project overrides drawer, and a live preview of every enabled channel."
---

<Demo name="Notification preferences" />

## When to use

`NotificationPreferences` renders a full notification routing matrix paired with a live multi-channel preview and a per-project overrides drawer. Events are grouped by category (`Activity`, `Releases`, `Security` by default), channels form columns of compact checkboxes (`Email`, `Push`, `Slack`, `InApp`), and every edit debounces into an autosave pipeline with per-cell saved ticks, an undo toast (`Ctrl+Z` / `Cmd+Z`), and keyboard grid navigation.

- **Workspace or user notification settings**: let people decide event-by-event which notifications reach Email, Push, Slack, or In-app, while seeing the exact formatted preview for each enabled channel update in real time.
- **Compliance-locked security alerts**: pin mandatory channels with `LockedChannels` and `LockReason` (such as forcing `Email` on `"New sign-in"`), and prevent muting critical rows with `UnmutableReason`.
- **Per-project routing exceptions**: let team leads override workspace defaults for specific projects (`Projects` and `Overrides`) inside a responsive `Drawer` (opens from the right on wide containers and from the bottom under `560px`) with per-row and per-project reset controls.
- **Optimistic autosave with rollback**: connect `OnChange` to your API so changes debounce (~`380ms`), display `"Saving…"` -> `"Saved"` (or `"Couldn't save"` with `"Retry"`), tick saved cells, and support multi-step undo.

## When not to use

- **Inbox viewing and triaging of delivered notifications**: use [Notification center](/arc/activity-notification-center) (or the app-shell [Notification center](/arc/notification-center) block) for reading, marking read, and acting on incoming notifications.
- **A broad multi-section account settings shell**: embed `NotificationPreferences` inside a section of [Settings page](/arc/settings-page), or use [Settings page](/arc/settings-page) for general profile/appearance/billing forms.
- **Quick keyboard search across flat toggles and choices**: use [Settings command](/arc/settings-command) when users want to filter settings by keyword and flip switches without a channel matrix.
- **Role-based permission matrices across workspace roles**: use [Roles and permissions](/arc/roles-permissions) for RBAC capability grids rather than notification delivery channels.

## Usage

Install `AwAUI.Arc.Blocks.App` and register Arc theme tokens and app block styles once during application startup:

```bash
dotnet add package AwAUI.Arc.Blocks.App
```

```csharp
ArcTheme.Register();
AwA.Arc.Blocks.ArcBlocksAppControls.Register();
// On your UIRoot mount:
ArcTheme.Attach(root);
```

### Declarative `.awaui` example

```xml
@using AwA.Arc.Blocks

<NotificationPreferences Title="Workspace notifications"
                         Description="Choose how each event reaches you. Changes autosave."
                         DefaultEvent="mentions"
                         OnChange="@SavePreferencesAsync" />
```

### C# example

```csharp
using AwA.Arc.Blocks;

var prefs = new NotificationPreferences
{
    Title = "Workspace notifications",
    Recipient = new NotificationRecipient("Nadia Sato", "nadia@northwind.dev", "Northwind"),
    Categories =
    [
        new("activity", "Activity",
        [
            new("mentions", "Mentions & replies",
                new(
                    EmailSubject: "Noah mentioned you in Launch Checklist",
                    EmailPreheader: "\"@nadia can you verify the migration notes?\"",
                    PushTitle: "Noah Lin mentioned you",
                    PushBody: "Can you verify the migration notes?",
                    SlackLead: "Noah Lin mentioned you in #product-launch",
                    SlackDetail: "\"@nadia can you verify the migration notes?\"",
                    InAppText: "Noah Lin mentioned you in Launch Checklist",
                    InAppContext: "Just now · Core Platform"),
                ActorName: "Noah Lin",
                ActorInitials: "NL"),
        ]),
    ],
    Muted = ["status"],
    OnChange = async state =>
    {
        await api.SaveNotificationStateAsync(state);
    },
};
```

### Anatomy and interactive flow

1. **Header bar (`BlockParts.HeaderBar`)**: renders `ArcIcons.Bell`, `Title`, optional `Description`, a fixed-width `SaveState` indicator (`"Autosave on"`, `"Saving…"`, `"Saved"`, `"Couldn't save"` via `ArcBlurSwap`), and the `"Project overrides"` trigger button with a live count pill (`overrideCount`).
2. **Routing matrix (`role="grid"`, `aria-label="Notification routing"`)**:
   - **Tri-state column headers**: clicking a channel header toggles all unlocked events in that column on or off, using `aria-checked="mixed"` when partially enabled and triggering a staggered ripple ring in `Full` motion.
   - **Category row groups & gliding selection bar**: groups events under uppercase category headers; selecting an event glides the accent-subtle highlight bar (`__selected-bar`) behind the active row and crossfades the live preview.
   - **Channel checkboxes & row mute**: each unlocked cell toggles routing, queues a `380ms` debounced save, and flashes a green check tick (`arc-notif-saved-tick`) on completion; the trailing mute button toggles row muting (unless `UnmutableReason` is set).
3. **Live preview (`role="region"`)**: stacks `ArcSpringDisclosure` cards for every enabled channel (`Email`, `Push`, `Slack`, `InApp`) styled natively per channel and addressed to `Recipient` (showing `ActorName` / `ActorPhoto` in-app or the workspace mark). Muted rows or rows with all channels off display dedicated empty-state cards.
4. **Project overrides drawer (`Drawer`)**: lets users pick a `NotificationProjectDef` via `Select`, spot overridden cells marked with a warning dot and tinted background, toggle overrides, reset single rows or the entire project, and undo any edit.
5. **Toast & undo stack**: displays the latest action with an `"Undo"` button (`Ctrl+Z` / `Cmd+Z`) or a `"Retry"` button if `OnChange` faults.

### Design tokens

Tokens referenced by this block and its package stylesheet:

`--arc-accent`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`, `--arc-surface-muted`, `--arc-surface-raised`, `--arc-text-muted`, `--arc-text-secondary`

## Motion

- Honors `ArcThemeManager.MotionLevel`:
  - **Full**: glides the selected-event highlight bar on `--ease-arc-morph` (`733ms`), plays staggered (`45ms`) spring ripple rings on column-header toggles, scales/pops checkmarks and saved ticks (`467ms` snappy ease), slides toast notifications (`467ms`), crossfades previews (`180ms`–`240ms`), and opens/closes preview channel cards via `ArcSpringDisclosure` (`ArcSpring.Smooth`).
  - **Reduced**: replaces spatial slides, ripples, and scale springs with short opacity crossfades (`120ms`).
  - **Off**: updates row highlights, checkmarks, previews, and toasts immediately without animation.

## Accessibility and keyboard

- **Semantic grid roles**: the matrix uses `role="grid"`, `role="rowgroup"`, `role="row"`, `role="columnheader"`, `role="rowheader"`, and `role="gridcell"`, with tri-state `role="checkbox"` (`aria-checked="true" | "mixed" | "false"`) headers, locked cells exposing `aria-disabled="true"` plus `LockReason`, and mute buttons exposing `aria-pressed`.
- **Roving tabindex & live announcements**: maintains a single roving `TabIndex = 0` cell across the grid while `BlockAnnouncer` (`role="status"`, `aria-live="polite"`) and the toast (`role="status"`) announce toggles, lock/mute reasons, undo actions, and save failures.
- **Responsive drawer focus management**: closing the project overrides `Drawer` restores keyboard focus to the `"Project overrides"` trigger button via `OnCloseAutoFocus`.

### Keyboard interaction

| Key | Action |
| --- | --- |
| `ArrowLeft` / `ArrowRight` | Move focus across columns within the current row (or between channel column headers on row 0). |
| `ArrowUp` / `ArrowDown` | Move focus up or down across event rows and into the column header row. |
| `Home` / `End` | Jump to the first or last cell in the current row (`Ctrl+Home` / `Cmd+Home` and `Ctrl+End` / `Cmd+End` jump to the first/last cell in the grid). |
| `Enter` / `Space` | Select the focused event for preview, toggle the focused channel/column checkbox, or toggle mute. |
| `Ctrl+Z` / `Cmd+Z` | Undo the most recent routing, mute, or project-override edit from anywhere in the block or overrides drawer. |

## API reference

Public properties and callbacks on `NotificationPreferences` (inherits `AwAUI.UI.Component`):

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Title` | `string` | `"Notifications"` | Block heading shown in the header bar. |
| `Description` | `string` | `"Choose where each event reaches you. Changes save as you go."` | Subtitle under the heading; pass an empty string to hide it. |
| `Categories` | `IReadOnlyList<NotificationCategoryDef>?` | `null` | Event groups in display order. Defaults to built-in `Activity`, `Releases`, and `Security` categories when `null` or empty. |
| `Channels` | `IReadOnlyList<NotificationChannelDef>?` | `null` | Delivery channel columns (`Email`, `Push`, `Slack`, `In-app` by default). |
| `Routing` | `IReadOnlyDictionary<string, IReadOnlyDictionary<NotificationChannelId, bool>>?` | `null` | Initial workspace default routing map keyed by event ID and channel ID. |
| `Muted` | `IReadOnlyList<string>?` | `null` | Event IDs that start muted (defaults to `["status"]`). Muted events preserve channel selections while suppressing delivery. |
| `Projects` | `IReadOnlyList<NotificationProjectDef>?` | `null` | Projects selectable in the overrides drawer, each with an ID, name, and lead. |
| `Overrides` | `IReadOnlyDictionary<string, IReadOnlyDictionary<string, IReadOnlyDictionary<NotificationChannelId, bool>>>?` | `null` | Initial per-project overrides keyed by project ID, then event ID, then channel ID. Only cells differing from the workspace default count as overrides. |
| `Recipient` | `NotificationRecipient` | `new("Emma Collins", "emma@northwind.co", "Northwind")` | Recipient name, email address, and workspace sender name rendered in channel previews. |
| `DefaultEvent` | `string?` | `null` | Event ID shown in the live preview on initial render; defaults to the first event. |
| `OnChange` | `Func<NotificationPreferencesState, Task?>?` | `null` | Invoked ~`380ms` after edits settle with the full `NotificationPreferencesState`. Return a `Task` to drive `"Saving…"`, `"Saved"`, or `"Couldn't save"` states (returning `null` counts as immediate success; omitting it simulates a `520ms` save). |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the root container. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## Supporting types

### `NotificationChannelId` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Email` | `0` | Email delivery channel rendered with From/To headers, subject, and preheader preview. |
| `Push` | `1` | Mobile/desktop push notification channel rendered as a compact OS-style alert card. |
| `Slack` | `2` | Slack workspace integration channel rendered with app badge, lead line, and quoted detail bar. |
| `InApp` | `3` | In-app notification feed channel rendered with actor `Avatar` (or workspace mark) and unread dot. |

### `NotificationChannelDef` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `NotificationChannelId` | `—` | Channel enum identifier used as the routing dictionary key. |
| `Label` | `string` | `—` | Full channel name displayed in wide layouts, previews, and accessible labels. |
| `ShortLabel` | `string` | `—` | Abbreviated label displayed in narrow (`<= 560px`) column headers and the overrides drawer. |

### `NotificationPreviewCopy` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `EmailSubject` | `string` | `—` | Subject line shown in the Email channel preview card. |
| `EmailPreheader` | `string` | `—` | Preheader summary text shown below the email subject. |
| `PushTitle` | `string` | `—` | Title shown in the Push notification preview card. |
| `PushBody` | `string` | `—` | Body copy shown below the Push title. |
| `SlackLead` | `string` | `—` | Bold lead message line shown in the Slack preview card. |
| `SlackDetail` | `string` | `—` | Quoted detail text rendered beside a vertical accent bar in the Slack preview. |
| `InAppText` | `string` | `—` | Primary activity text shown in the In-app preview row. |
| `InAppContext` | `string` | `—` | Timestamp and project context subtitle shown beneath `InAppText`. |

### `NotificationEventDef` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Unique event identifier used in `Routing`, `Muted`, `Overrides`, and `DefaultEvent`. |
| `Label` | `string` | `—` | Human-readable event title rendered in the row header and preview header. |
| `Preview` | `NotificationPreviewCopy` | `—` | Per-channel sample copy rendered in the live preview panel when this event is selected. |
| `ActorName` | `string?` | `null` | Optional actor name shown in the In-app preview avatar (`null` falls back to the workspace mark). |
| `ActorInitials` | `string?` | `null` | Optional fallback initials passed to `Avatar` when `ActorPhoto` is absent. |
| `LockedChannels` | `IReadOnlySet<NotificationChannelId>?` | `null` | Channels forced permanently on for this event (rendered with a lock glyph and `aria-disabled="true"`). |
| `LockReason` | `string?` | `null` | Explanation announced when a user clicks a locked channel cell. |
| `UnmutableReason` | `string?` | `null` | Non-null text disables the row's mute button and announces why muting is disallowed. |
| `ActorPhoto` | `string?` | `null` | Optional avatar image URL passed to `Avatar.Src` in the In-app preview. |

### `NotificationCategoryDef` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Stable category identifier used for row-group keys. |
| `Title` | `string` | `—` | Uppercase section title rendered above the category's event rows. |
| `Events` | `IReadOnlyList<NotificationEventDef>` | `—` | Ordered list of routable events belonging to this category. |

### `NotificationProjectDef` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Stable project identifier used as the outer key in `Overrides`. |
| `Name` | `string` | `—` | Project display name shown in the overrides drawer `Select` and summary line. |
| `Lead` | `string` | `—` | Project lead name displayed in the `Select` description and avatar. |

### `NotificationRecipient` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Name` | `string` | `—` | Recipient display name rendered in the Email preview `To` header. |
| `Email` | `string` | `—` | Recipient email address rendered in the Email preview `To` header. |
| `Workspace` | `string` | `—` | Workspace sender name and initial letter used across Email, Push, Slack, and system In-app previews. |

### `NotificationPreferencesState` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Routing` | `IReadOnlyDictionary<string, IReadOnlyDictionary<NotificationChannelId, bool>>` | `—` | Current workspace default routing matrix keyed by event ID and channel ID. |
| `Muted` | `IReadOnlyList<string>` | `—` | Event IDs currently muted by the user. |
| `Overrides` | `IReadOnlyDictionary<string, IReadOnlyDictionary<string, IReadOnlyDictionary<NotificationChannelId, bool>>>` | `—` | Current per-project override map containing only cells that differ from `Routing`. |

## Related

- [Settings page](/arc/settings-page): Multi-section settings shell where notification preferences often live as a dedicated section.
- [Settings command](/arc/settings-command): Searchable settings command list for quick keyboard toggling outside a routing matrix.
- [Security settings](/arc/security-settings): Account security checkup, password change, 2FA toggle, and signed-in sessions.
- [Notification center](/arc/activity-notification-center): Interactive notification inbox panel and bell popover for delivered alerts.
- [Drawer](/arc/drawer): Slide-over panel primitive used to host the per-project overrides matrix.

## Source

- `src/AwA.Arc.Blocks.App/Blocks/Settings/NotificationPreferences.cs`
- NuGet package: `AwAUI.Arc.Blocks.App`
