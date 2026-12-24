---
title: "Notification center"
summary: "Persistent inbox-style notification center with category tabs, unread badge, popover bell mode, pagination and batch read actions."
---

<Demo name="Inline inbox panel" />

## When to use

`AwA.Arc.NotificationCenter` — Persistent inbox-style notification center with category tabs, unread badge, popover bell mode, pagination and batch read actions.

- Use when you need persistent inbox-style notification center with category tabs, unread badge, popover bell mode, pagination and batch read actions.
- **Audit logs and incident feeds**: trace chronological events, status changes, and timestamps along a clean visual rail.
- **Threaded collaboration**: host review comments, inline replies, and mentions beside documents or issues.
- **Persistent notification inboxes**: organize alerts by category and unread state with batch read actions.

## When not to use

- Do not choose this only for visual novelty when a simpler sibling primitive or block satisfies the same user intent.

## Usage

Install `AwAUI.Arc` and make sure Arc theme tokens and controls are registered once during application startup:

```bash
dotnet add package AwAUI.Arc
```

```csharp
ArcTheme.Register();
AwA.Arc.ArcExtrasControls.Register();
// On your UIRoot mount:
ArcTheme.Attach(root);
```

## Examples

### Bell popover trigger

Collapse the notification center behind a compact bell button with an unread counter badge.

<Demo name="Bell popover trigger" />

## Anatomy and states

### Interaction states

- **Loading** (`IsLoading`): indicates asynchronous progress and prevents duplicate triggers while active.
- **Error / Invalid**: surfaces semantic danger styling and validation feedback without shifting surrounding layout.
- **Open / Closed** (`Open` / `DefaultOpen`): supports both controlled and uncontrolled disclosure lifecycles.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Accessibility and keyboard

- **ARIA attributes**: `aria-busy`, `aria-checked`, `aria-label`, `aria-live`, `aria-pressed`, `aria-selected`.
- Provide a descriptive `aria-label` (via `Rest` or `Attributes`) whenever a trigger uses an icon without visible text.

### Keyboard interaction

| Key | Action |
| --- | --- |
| `Enter` | Activates the focused control or confirms the current selection. |

## API reference

Public properties and callbacks on `AwA.Arc.NotificationCenter`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `AllowBatchSelection` | `bool` | `true` | Enables multi-select checkboxes for batch mark-read actions (default true). |
| `AutoMarkReadOnClick` | `bool` | `true` | Automatically marks an item as read when clicked (default true). |
| `DefaultOpen` | `bool` | `false` | Initial uncontrolled popover open state. |
| `EmptyText` | `string` | `"You're all caught up."` | Empty state message when no notifications match. |
| `ErrorMessage` | `string?` | `null` | Optional error message shown as an error state with retry hook. |
| `HasMore` | `bool` | `false` | Controlled flag indicating more server-side notifications are available. |
| `IsLoading` | `bool` | `false` | Displays the initial loading state. |
| `LoadingMore` | `bool` | `false` | True while loading additional pages via OnLoadMore. |
| `MaxBadgeCount` | `int` | `99` | Maximum unread badge count before capping to `"N+"` (default 99). |
| `Mode` | `NotificationCenterMode` | `Panel` | Inline Panel or bell Popover shell. |
| `Open` | `bool?` | `null` | Controlled open state when Mode is Popover. |
| `PageSize` | `int` | `0` | Items shown per page before Load more (0 shows all). |
| `PopoverAlign` | `PopperAlign` | `PopperAlign.End` | Popover alignment when Mode is Popover. |
| `PopoverSide` | `Side` | `Side.Bottom` | Popover placement side when Mode is Popover. |
| `Title` | `string` | `"Notifications"` | Panel heading text (default `"Notifications"`). |
| `Categories` | `IReadOnlyList<NotificationCategory>?` | `Auto` | Optional category filter tabs. |
| `Items` | `IReadOnlyList<NotificationItem>` | `[]` | Notification records displayed newest first. |
| `ReadIds` | `IReadOnlyCollection<string>?` | `null` | Controlled set of read notification IDs. Leave null to manage read state internally. |
| `OnClearRead` | `Action?` | `null` | Invoked when "Clear read" is clicked. |
| `OnItemClick` | `Action<NotificationItem>?` | `null` | Invoked when a notification item is clicked (navigate / open detail). |
| `OnLoadMore` | `Action?` | `null` | Invoked when the user clicks "Load more". |
| `OnMarkAllRead` | `Action?` | `null` | Invoked when "Mark all read" is clicked. |
| `OnMarkBatchRead` | `Action<IReadOnlyList<string>>?` | `null` | Invoked when a batch of selected notifications is marked read. |
| `OnMarkRead` | `Action<string>?` | `null` | Invoked when a single notification is marked read. |
| `OnRetry` | `Action?` | `null` | Invoked when clicking Retry in the error state. |
| `OpenChanged` | `Action<bool>?` | `null` | Invoked when the popover open state changes. |
| `ReadIdsChanged` | `Action<IReadOnlySet<string>>?` | `null` | Invoked with the next read ID set whenever read state changes. |
| `Class` | `string?` | `null` | Additional Tailwind classes merged onto the root container. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## Supporting types

### `NotificationCategory` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Stable identifier for the model instance. |
| `Label` | `string` | `—` | Display label shown in the UI. |

### `NotificationCenterMode` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Panel` | `0` | Renders the inbox panel inline. |
| `Popover` | `1` | Renders a bell trigger button with unread badge that opens the inbox in a floating Popover. |

### `NotificationItem` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Stable identifier for the model instance. |
| `Title` | `string` | `—` | Display title shown in the UI. |
| `Body` | `string?` | `—` | Text data supplied by the consuming application. |
| `Category` | `string` | `—` | Text data supplied by the consuming application. |
| `Timestamp` | `string?` | `—` | Text data supplied by the consuming application. |
| `IsRead` | `bool` | `—` | Boolean state or feature flag supplied by the consuming application. |
| `Severity` | `NotificationSeverity` | `—` | Structured data supplied by the consuming application. |
| `TargetUrl` | `string?` | `—` | Text data supplied by the consuming application. |
| `ActionLabel` | `string?` | `—` | Text data supplied by the consuming application. |
| `Icon` | `SvgDocument?` | `—` | Structured data supplied by the consuming application. |
| `Actor` | `string?` | `—` | Text data supplied by the consuming application. |

### `NotificationSeverity` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Info` | `0` |  |
| `Success` | `1` |  |
| `Warning` | `2` |  |
| `Danger` | `3` |  |

## Related

- [Timeline](/arc/timeline): Vertical chronological feed with tone-colored milestones, rail lines and timestamps.
- [Comment thread](/arc/comment-thread): Nested discussion feed with avatars, timestamps and inline reply composer.

## Source

- `src/AwA.Arc.Extras/Activity/NotificationCenter.cs`
- NuGet package: `AwAUI.Arc`
