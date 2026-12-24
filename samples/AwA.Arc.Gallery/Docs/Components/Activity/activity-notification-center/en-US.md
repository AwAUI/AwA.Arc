---
title: "Notification center"
summary: "Persistent inbox-style notification center with category tabs, unread badge, popover bell mode, pagination and batch read actions."
---

<Demo name="Inline inbox panel" />

## When to use

`AwA.Arc.NotificationCenter` is where persistent updates wait until a user reviews and acts on them. Unlike transient toasts that disappear after a few seconds, the notification center keeps updates across sessions—complete with category filter tabs, unread indicators, batch selection, pagination, and either an inline inbox panel or a compact bell button that opens a floating popover.

- **Mentions and code review requests**: A teammate requests your review on a pull request or mentions you in a thread while you are working elsewhere; the update stays in the inbox with an unread badge until you click it or mark it read.
- **Completed background jobs and CI pipelines**: Builds, exports, or model evaluations finish while the user is away from the view; `"Build #412 passed"` remains accessible with its timestamp and severity icon.
- **System and billing warnings**: Storage limits, expiring credentials, or build cache thresholds surface with `NotificationSeverity.Warning` or `NotificationSeverity.Danger` so operational notices stand out from routine updates.
- **Header inbox in an application shell**: Pair `NotificationCenterMode.Popover` with a top navigation bar so users can check unread counts at a glance and triage items without leaving their current screen.

## When not to use

- **Transient confirmations that require no follow-up**, such as `"Settings saved"`: use [Toast](/arc/toast), which dismisses automatically.
- **Blocking or page-level errors the user must resolve immediately**, such as a failed payment on checkout: use [Alert](/arc/alert) inline near the affected form.
- **Chronological audit trails for a single record or deployment**: use [Timeline](/arc/timeline) to show ordered milestones along a rail.
- **Back-and-forth replies attached to a document or ticket**: use [Comment thread](/arc/comment-thread) or [Chat thread](/arc/chat-thread) when users need an inline reply composer.
- **A standalone numeric counter on a navigation item**: use [Badge](/arc/badge) when no interactive list of updates is needed.

## Usage

Install `AwAUI.Arc` and register Arc theme tokens and controls once during application startup:

```bash
dotnet add package AwAUI.Arc
```

```csharp
ArcTheme.Register();
AwA.Arc.ArcExtrasControls.Register();
// On your UIRoot mount:
ArcTheme.Attach(root);
```

### Declarative `.awaui` usage

```xml
@using AwA.Arc

<NotificationCenter Title="Inbox"
                    Mode="NotificationCenterMode.Panel"
                    Items="@_notifications"
                    Categories="@_categories"
                    PageSize="5"
                    AllowBatchSelection="true"
                    OnItemClick="@HandleOpenNotification"
                    OnMarkAllRead="@HandleMarkAllRead" />
```

### Imperative C# usage

```csharp
var center = new NotificationCenter
{
    Title = "Notifications",
    Mode = NotificationCenterMode.Popover,
    PopoverSide = Side.Bottom,
    PopoverAlign = PopperAlign.End,
    MaxBadgeCount = 99,
    Items = notifications,
    Categories =
    [
        new NotificationCategory("ci", "CI"),
        new NotificationCategory("review", "Reviews"),
        new NotificationCategory("system", "System"),
    ],
    ReadIds = readIds,
    ReadIdsChanged = next => UpdateReadState(next),
    OnItemClick = item => NavigateTo(item.TargetUrl),
    OnClearRead = () => ArchiveReadItems(),
};
```

## Examples

### Bell popover trigger

Set `Mode` to `NotificationCenterMode.Popover` to render a compact bell icon button with a live unread counter badge (`MaxBadgeCount` caps overflow as `"99+"` or `"9+"`). Clicking the bell opens the full notification inbox inside a floating `Popover` anchored via `PopoverSide` and `PopoverAlign`.

<Demo name="Bell popover trigger" />

## Anatomy and states

### Anatomy

1. **Bell trigger (`Mode = Popover`)**: A 36 px square button (`arc-notification-trigger`) with a bell glyph and an overlaid danger pill badge (`arc-notification-badge`) displaying the unread count when greater than zero.
2. **Header bar**: Displays `Title`, an unread count pill, an `"All status"` / `"Unread"` toggle button (`arc-notification-unread-toggle`), `"Mark all read"`, and `"Clear read"`.
3. **Category tabs**: Automatically derived from `Items` or explicitly ordered via `Categories` when more than one category exists, each showing its per-category unread count.
4. **Batch selection bar**: Appears when `AllowBatchSelection` is `true` and one or more rows are checked, offering `"Mark read"` for selected unread items and `"Cancel"` to clear the selection.
5. **Notification rows**: Each row displays an optional batch checkbox, a severity-tinted icon pill (or custom `Icon`), the title with an unread dot indicator, optional `Body`, metadata (`Actor`, `Timestamp`, `ActionLabel`), and a quick per-row `"Mark read"` button.
6. **Footer pagination**: Renders a `"Load more"` button whenever client-side `PageSize` slicing has remaining rows or `HasMore` is `true`.

### Controlled vs. uncontrolled state

- **Read state (`ReadIds` / `ReadIdsChanged`)**: Leave `ReadIds` `null` to let `NotificationCenter` track read and cleared items internally, initialized from each `NotificationItem.IsRead` flag. Pass a controlled `ReadIds` collection and handle `ReadIdsChanged`, `OnMarkRead`, `OnMarkBatchRead`, `OnMarkAllRead`, and `OnClearRead` to persist changes to your backend or store.
- **Popover open state (`Open` / `DefaultOpen` / `OpenChanged`)**: Supports both controlled (`Open`) and uncontrolled (`DefaultOpen`) disclosure lifecycles when `Mode` is `NotificationCenterMode.Popover`.
- **Async lifecycle states**: Set `IsLoading` to display a busy spinner (`role="status"`, `aria-busy="true"`), `ErrorMessage` with `OnRetry` to display a recoverable error alert (`role="alert"`), and `EmptyText` to customize the empty state when no notifications match the current filter.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root container, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

### Best practices

- Provide stable, unique `Id` values on every `NotificationItem` so selection, read tracking, and keyed list updates remain consistent across refreshes.
- Keep `Title` concise and action-oriented (for example `"Build #412 passed"` or `"PR review requested"`), placing secondary context in `Body`, `Actor`, and `Timestamp`.
- Use `PageSize` for client-side slicing of moderate lists, or combine `HasMore`, `LoadingMore`, and `OnLoadMore` for server-driven pagination.
- In `Popover` mode, leave enough space around the bell button so the top-right unread badge is not clipped by an overflow container.

## Motion

- Hover, focus, and selection states use crisp CSS color transitions on buttons, category tabs, and notification rows without jarring layout shifts.
- In `Popover` mode, opening and closing the floating inbox panel delegates to Arc's [Popover](/arc/popover) surface, honoring `ArcThemeManager.MotionLevel` (**Full**, **Reduced**, and **Off**).

## Accessibility and keyboard

- **Semantic roles**: The panel uses `role="region"` with `aria-label` set to `Title`. Category tabs use `role="tablist"` and `role="tab"` with `aria-selected`. The list uses `role="list"` and `role="listitem"`. Checkboxes use `role="checkbox"` with `aria-checked`, loading states use `role="status"` with `aria-busy="true"`, and error banners use `role="alert"`.
- **Live updates**: Unread badges carry `aria-live="polite"` so assistive technology announces updated unread counts without stealing focus.
- **Trigger labeling**: In `Popover` mode, the bell trigger button automatically sets `aria-label` to `"Notifications (N unread)"` or `"Notifications"`.

### Keyboard interaction

| Key | Action |
| --- | --- |
| `Tab` / `Shift+Tab` | Moves focus between the bell trigger, header filter/bulk buttons, category tabs, row checkboxes, notification rows, and Load more. |
| `Enter` or `Space` | Activates focused buttons, toggles batch checkboxes or the Unread filter, or triggers `OnItemClick` (and auto-marks read) on a focused notification row. |
| `Escape` | Closes the open popover when `Mode` is `NotificationCenterMode.Popover` and returns focus to the bell trigger. |

## API reference

Public properties and callbacks on `AwA.Arc.NotificationCenter`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `AllowBatchSelection` | `bool` | `true` | Enables multi-select checkboxes for batch mark-read actions. |
| `AutoMarkReadOnClick` | `bool` | `true` | Automatically marks an item as read when clicked. |
| `DefaultOpen` | `bool` | `false` | Initial uncontrolled popover open state. |
| `EmptyText` | `string` | `"You're all caught up."` | Empty state message when no notifications match. |
| `ErrorMessage` | `string?` | `null` | Optional error message shown as an error state with retry hook. |
| `HasMore` | `bool` | `false` | Controlled flag indicating more server-side notifications are available. |
| `IsLoading` | `bool` | `false` | Displays the initial loading state. |
| `LoadingMore` | `bool` | `false` | True while loading additional pages via `OnLoadMore`. |
| `MaxBadgeCount` | `int` | `99` | Maximum unread badge count before capping to `"N+"`. |
| `Mode` | `NotificationCenterMode` | `Panel` | Display mode: inline `Panel` or bell `Popover` shell. |
| `Open` | `bool?` | `null` | Controlled open state when `Mode` is `Popover`. |
| `PageSize` | `int` | `0` | Items shown per page before Load more (`0` shows all items unless `HasMore` is true). |
| `PopoverAlign` | `PopperAlign` | `PopperAlign.End` | Popover alignment when `Mode` is `Popover`. |
| `PopoverSide` | `Side` | `Side.Bottom` | Popover placement side when `Mode` is `Popover`. |
| `Title` | `string` | `"Notifications"` | Panel heading text and accessible region label. |
| `Categories` | `IReadOnlyList<NotificationCategory>?` | `Auto` | Optional category filter tabs; auto-derived from `Items` when `null`. |
| `Items` | `IReadOnlyList<NotificationItem>` | `[]` | Notification records displayed newest first. |
| `ReadIds` | `IReadOnlyCollection<string>?` | `null` | Controlled set of read notification IDs. Leave `null` to manage read state internally. |
| `OnClearRead` | `Action?` | `null` | Invoked when `"Clear read"` is clicked. |
| `OnItemClick` | `Action<NotificationItem>?` | `null` | Invoked when a notification item is clicked. |
| `OnLoadMore` | `Action?` | `null` | Invoked when the user clicks `"Load more"`. |
| `OnMarkAllRead` | `Action?` | `null` | Invoked when `"Mark all read"` is clicked. |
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
| `Id` | `string` | `—` | Stable category identifier matched against `NotificationItem.Category`. |
| `Label` | `string` | `—` | Display label shown on the category filter tab. |

### `NotificationCenterMode` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Panel` | `0` | Renders the inbox panel inline within the surrounding layout. |
| `Popover` | `1` | Renders a bell trigger button with an unread badge that opens the inbox in a floating `Popover`. |

### `NotificationItem` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Stable unique identifier used for read tracking, selection, and keyed rendering. |
| `Title` | `string` | `—` | Primary headline shown on the notification row. |
| `Body` | `string?` | `null` | Optional secondary description rendered below the title. |
| `Category` | `string` | `"general"` | Category key used for tab filtering and badge counts. |
| `Timestamp` | `string?` | `null` | Pre-formatted relative or absolute time label (e.g. `"2m ago"`). |
| `IsRead` | `bool` | `false` | Initial read state when `ReadIds` is uncontrolled. |
| `Severity` | `NotificationSeverity` | `Info` | Semantic severity controlling default icon and color tint. |
| `TargetUrl` | `string?` | `null` | Optional destination URL read by your `OnItemClick` handler. |
| `ActionLabel` | `string?` | `null` | Optional inline action cue rendered in the metadata row. |
| `Icon` | `SvgDocument?` | `null` | Custom icon overriding the default severity glyph. |
| `Actor` | `string?` | `null` | Optional person or service name shown in the metadata row. |

### `NotificationSeverity` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Info` | `0` | Neutral informational update styled with accent hues and an info glyph. |
| `Success` | `1` | Completed or positive outcome styled with success hues and a check-circle glyph. |
| `Warning` | `2` | Threshold or attention-needed notice styled with warning hues and an alert triangle glyph. |
| `Danger` | `3` | Error or critical incident styled with danger hues and an error-circle glyph. |

## Related

- [Timeline](/arc/timeline): Vertical chronological feed with tone-colored milestones, rail lines and timestamps.
- [Comment thread](/arc/comment-thread): Nested discussion feed with avatars, timestamps and inline reply composer.
- [Popover](/arc/popover): Floating anchored container used by `NotificationCenterMode.Popover`.
- [Toast](/arc/toast): Transient confirmation banner for feedback that does not require persistence.

## Source

- `src/AwA.Arc.Extras/Activity/NotificationCenter.cs`
- NuGet package: `AwAUI.Arc`
