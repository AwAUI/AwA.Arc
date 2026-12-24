---
title: "Inbox triage"
summary: "An inbox for getting through it fast: swipe or press a key to archive, snooze, assign or label, undo any step from the bar at the bottom, and watch the count of what is left roll down to inbox zero."
---

<Demo name="Inbox triage" />

## When to use

`InboxTriage` is a full-page Fieldnote customer support triage workspace built for fast keyboard- and pointer-driven queue processing. It combines a queue and team-load sidebar (`Inbox`, `Mine`, `Unassigned`, `Snoozed`, `Resolved`, and per-agent views), a single retained 60fps `DrawingSurface` thread list with cached `TextLayout`s, SLA countdowns, priority/channel indicators, and bulk selection checkboxes, a full message timeline with reply/internal-note composer and `/` saved replies, and a right customer/billing/issue context panel—paired with an undoable triage toast.

- **High-velocity support queues**: filter by `All`, `Unread`, or `At risk`, sort by `Newest`, `Waiting longest`, or `Reply due first`, and resolve, snooze, or assign single or bulk-selected threads with one keypress.
- **Account-aware customer support**: inspect customer MRR, seat count, duplicate-charge alerts, linked engineering issues (`GitHub`), and past ticket history right beside the active thread.
- **Keyboard-first triage with instant recovery**: step through threads with `J`/`K`, select batches with `X`, resolve (`E`), snooze (`H`), or assign (`A`), and revert mistakes via the floating Undo toast.

## When not to use

- **Deep single-ticket agent workspace with inline calendar cards and activity streams**: use [Support conversation](/arc/support-conversation) when the focus is on one rich conversation thread with customer profile tabs and attachment previews.
- **Simple swipe-list primitive without a support shell**: use [Swipe actions](/arc/swipe-actions) when you only need swipeable rows inside a custom layout.
- **Read-only status updates and notifications**: use [Notification center](/arc/activity-notification-center) for passive alerts rather than multi-agent ticket triage.

## Usage

Install `AwAUI.Arc.Blocks.Screens` and register Arc theme tokens and support screen styles once during application startup:

```bash
dotnet add package AwAUI.Arc.Blocks.Screens
```

```csharp
ArcTheme.Register();
AwA.Arc.Blocks.ArcBlocksScreensSupportControls.Register();
// On your UIRoot mount:
ArcTheme.Attach(root);
```

### Declarative `.awaui`

```xml
@using AwA.Arc.Blocks

<InboxTriage Title="Fieldnote Support"
             CurrentAgentId="hannah" />
```

### C#

```csharp
using System;
using AwA.Arc.Blocks;

var inbox = new InboxTriage
{
    Title = "Support Triage",
    CurrentAgentId = "jordan",
    OnConversationsChange = threads => Console.WriteLine($"Updated queue: {threads.Count} threads"),
};
```

### Anatomy and states

1. **Workspace & queue sidebar**: Switches workspaces, toggles agent availability (`IsAvailable`), displays queue counts (`Inbox`, `Mine`, `Unassigned`, `Snoozed`, `Resolved`), and shows live team load bars per `InboxAgent`.
2. **Thread list header & retained `DrawingSurface`**: Filters threads by queue, search query, `All` / `Unread` / `At risk` status, and sort order (`newest`, `oldest`, `sla`). The `DrawingSurface` paints scrollable thread cards with cached `TextLayout`s, channel glyphs, SLA countdowns, tag chips, and bulk checkboxes without rebuilding the root DOM.
3. **Thread detail & dual-mode composer**: Displays chronological customer replies, agent replies, and internal notes; switches between `Reply` and `Note` composer modes with saved-reply templates (`DefaultSavedReplies`), snooze presets (`DefaultSnoozeOptions`), and tag menus.
4. **Customer context sidebar**: Shows customer profile (`InboxCustomer`), billing details, duplicate charge warnings, linked engineering issue (`InboxLinkedIssue`), and ticket history (`InboxCustomerHistory`) with one-click email copying.
5. **Undoable triage toast**: Resolving, snoozing, or bulk-modifying conversations displays a bottom toast (`ToastText`) with an Undo action that restores the previous state cleanly.

### Design tokens

Tokens referenced by this screen and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- Moving between threads drives a smooth vertical highlight band spring (`_activeBandY`) on the retained thread list `DrawingSurface` at 60fps, stopping the animation loop immediately once settled.
- Honors `ArcThemeManager.MotionLevel` (or the local `MotionLevel` override): **Full** runs the active-row spring and toast/drawer transitions, **Reduced** replaces spatial motion with quick fades, and **Off** snaps selection and overlays immediately.

## Accessibility and keyboard

- **Roles and live announcements**: Queue tabs expose `aria-current`, toggle buttons expose `aria-pressed`, and triage actions (resolve, snooze, assign, undo, bulk selection, and queue switches) announce outcomes via a polite `status` live region (`aria-live="polite"`, `aria-atomic="true"`).
- **Non-color cues**: Priorities (`urgent`, `high`, `normal`, `low`), SLA urgency, unread state, and channel origin (`email`, `chat`, `github`, `x`) pair color badges with distinct vector icons and text labels.

### Keyboard interaction

| Key | Action |
| --- | --- |
| `J` / `ArrowDown` | Moves selection to the next visible conversation in the queue. |
| `K` / `ArrowUp` | Moves selection to the previous visible conversation in the queue. |
| `E` | Resolves/archives the active or bulk-selected open threads (or reopens if already closed/snoozed). |
| `H` | Snoozes the active or bulk-selected open threads until tomorrow. |
| `A` | Assigns the active or bulk-selected threads to `CurrentAgentId`. |
| `X` | Toggles bulk selection on the active conversation row. |
| `R` | Focuses the composer in `Reply` mode. |
| `N` | Focuses the composer in `Note` (internal note) mode. |
| `?` | Opens or closes the keyboard shortcuts modal. |
| `Escape` | Closes open menus or shortcuts modal, clears bulk selection, or exits the narrow thread view. |

## API reference

Public properties and callbacks on `InboxTriage`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Title` | `string` | `"Fieldnote"` | Workspace display name shown in the sidebar switcher and root label. |
| `Workspace` | `string` | `"Fieldnote"` | Alias for `Title` matching workspace naming conventions. |
| `CurrentAgentId` | `string` | `"hannah"` | Signed-in support agent ID used for `Mine` filtering and quick assignment (`A`). |
| `DefaultConversations` | `IReadOnlyList<InboxConversation>?` | `null` | Optional initial conversations; loads the default 16-thread Fieldnote dataset when `null`. |
| `Customers` | `IReadOnlyList<InboxCustomer>` | `12 items` | Customer account directory displayed in the right context sidebar. |
| `Agents` | `IReadOnlyList<InboxAgent>` | `4 items` | Support agents available for assignment and team load bars. |
| `Tags` | `IReadOnlyList<InboxTag>` | `5 items` | Tag taxonomy available for categorizing conversations. |
| `MotionLevel` | `ArcMotionLevel?` | `null` | Optional motion level override for testing or local control. |
| `OnConversationsChange` | `Action<IReadOnlyList<InboxConversation>>?` | `null` | Invoked whenever the conversation list mutates (triage, reply, assign, or undo). |
| `OnReady` | `Action<InboxTriage>?` | `null` | Invoked once on mount for programmatic control or test inspection. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the outer screen container. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `ActiveConversationId` | `string?` | `not extracted` | Read-only ID of the currently open conversation thread, or `null`. |
| `ActiveFilter` | `string` | `not extracted` | Read-only queue sub-filter (`"all"`, `"unread"`, or `"risk"`). |
| `ActiveQueue` | `string` | `not extracted` | Read-only active sidebar queue (`"inbox"`, `"mine"`, `"unassigned"`, `"snoozed"`, `"resolved"`, or `"agent-<id>"`). |
| `ComposerMode` | `string` | `not extracted` | Read-only composer tab (`"reply"` or `"note"`). |
| `Conversations` | `IReadOnlyList<InboxConversation>` | `not extracted` | Read-only full list of conversations in the workspace. |
| `HasToast` | `bool` | `not extracted` | Read-only flag indicating whether a triage toast is currently displayed. |
| `IsAvailable` | `bool` | `not extracted` | Read-only agent online availability toggle state. |
| `IsEmailCopied` | `bool` | `not extracted` | Read-only flag indicating recent customer email copy confirmation. |
| `IsShortcutsOpen` | `bool` | `not extracted` | Read-only flag indicating whether the keyboard shortcuts modal is open. |
| `IsSignedOut` | `bool` | `not extracted` | Read-only flag indicating whether the workspace sign-out screen is active. |
| `SearchQuery` | `string` | `not extracted` | Read-only live search query filtering conversations. |
| `SelectedConversationIds` | `IReadOnlyCollection<string>` | `not extracted` | Read-only set of bulk-checked conversation IDs. |
| `SortBy` | `string` | `not extracted` | Read-only thread sort key (`"newest"`, `"oldest"`, or `"sla"`). |
| `ToastText` | `string?` | `not extracted` | Read-only active toast notification message, or `null`. |
| `VisibleConversations` | `IReadOnlyList<InboxConversation>` | `not extracted` | Read-only filtered and sorted conversations currently rendered in the list. |
| `WorkspaceId` | `string` | `not extracted` | Read-only active workspace identifier. |

## Supporting types

### `ArcMotionLevel` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Full` | `0` | Full spring physics and transitions. |
| `Reduced` | `1` | Reduced motion: quick fades, no scale/stretch springs. |
| `Off` | `2` | Disables motion and applies all visual updates immediately. |

### `InboxAgent` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Stable unique identifier for the support agent. |
| `Name` | `string` | `—` | Agent display name rendered in the sidebar, assignee picker, and thread header. |
| `Role` | `string` | `—` | Agent title or specialization (for example `"Support lead"`). |
| `Away` | `string?` | `null` | Optional away status note (for example `"Back at 2 PM"`). |

### `InboxConversation` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Stable unique identifier for the conversation thread. |
| `CustomerId` | `string` | `—` | Identifier referencing an `InboxCustomer` in `Customers`. |
| `Subject` | `string` | `—` | Thread subject line rendered in the list card and conversation header. |
| `Channel` | `string` | `—` | Originating channel (`"email"`, `"chat"`, `"github"`, or `"x"`). |
| `Status` | `string` | `—` | Lifecycle status (`"open"`, `"snoozed"`, or `"resolved"`). |
| `Priority` | `string` | `—` | Urgency level (`"urgent"`, `"high"`, `"normal"`, or `"low"`). |
| `Tags` | `IReadOnlyList<string>` | `—` | List of tag IDs referencing `Tags`. |
| `AssigneeId` | `string?` | `null` | Identifier of the assigned `InboxAgent`, or `null` when unassigned. |
| `Unread` | `bool` | `—` | Whether the thread is marked unread in the queue. |
| `Age` | `int` | `—` | Relative age in minutes used for `Newest` / `Waiting longest` sorting. |
| `Time` | `string` | `—` | Human-readable relative timestamp shown on the thread row. |
| `Messages` | `IReadOnlyList<InboxThreadMessage>` | `—` | Ordered timeline of customer messages, agent replies, and internal notes. |
| `SlaMinutes` | `int?` | `null` | Optional remaining SLA minutes shown as an urgency badge and used by `sla` sort. |
| `SnoozedUntil` | `string?` | `null` | Optional scheduled wake-up label when `Status` is `"snoozed"`. |
| `ResolvedAt` | `string?` | `null` | Optional resolution timestamp when `Status` is `"resolved"`. |
| `Issue` | `InboxLinkedIssue?` | `null` | Optional linked engineering issue rendered in the context sidebar. |
| `Refunded` | `bool` | `false` | Whether a duplicate-charge refund has already been issued for this thread. |

### `InboxCustomer` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Stable unique customer identifier. |
| `Name` | `string` | `—` | Customer full name. |
| `Email` | `string` | `—` | Customer email address with one-click copy support. |
| `Company` | `string` | `—` | Customer company or organization name. |
| `Plan` | `string` | `—` | Subscription plan tier and billing cadence. |
| `Seats` | `int` | `—` | Active seat count on the customer account. |
| `Mrr` | `int` | `—` | Monthly recurring revenue in USD. |
| `Since` | `string` | `—` | Customer tenure start date label. |
| `Location` | `string` | `—` | Customer city or region. |
| `LocalTime` | `string` | `—` | Customer local clock time shown in the context panel. |
| `LastInvoice` | `string` | `—` | Summary string for the most recent invoice payment. |
| `NextInvoice` | `string` | `—` | Upcoming billing date label. |
| `DuplicateCharge` | `int?` | `null` | Optional duplicate charge amount surfaced for one-click refund handling. |
| `History` | `IReadOnlyList<InboxCustomerHistory>?` | `null` | Optional prior conversation summaries for this customer. |

### `InboxCustomerHistory` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Subject` | `string` | `—` | Subject line of the past conversation. |
| `Date` | `string` | `—` | Date label when the past conversation occurred. |

### `InboxLinkedIssue` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Repo` | `string` | `—` | Repository name where the engineering issue is tracked. |
| `Number` | `int` | `—` | Issue number (rendered as `#<Number>`). |
| `Title` | `string` | `—` | Issue title displayed in the customer context panel. |
| `State` | `string` | `—` | Issue state (`"open"`, `"in progress"`, or `"closed"`). |

### `InboxTag` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Stable tag identifier referenced by `InboxConversation.Tags`. |
| `Label` | `string` | `—` | Display text rendered inside the tag pill. |
| `Tone` | `string` | `—` | Semantic color tone applied to the tag pill. |

### `InboxThreadMessage` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Stable identifier for the message entry. |
| `Kind` | `string` | `—` | Entry kind (`"customer"`, `"agent"`, `"note"`, or `"system"`). |
| `Body` | `string` | `—` | Message or internal note body text. |
| `Time` | `string` | `—` | Display timestamp for the timeline entry. |
| `AuthorId` | `string?` | `null` | Optional `InboxAgent` ID for agent replies and internal notes. |

## Related

- [Support conversation](/arc/support-conversation): Single-ticket workspace with calendar card previews, activity stream, and customer drawer.
- [Help center](/arc/help-center): Knowledge base studio, customer help site, and feedback inbox.
- [Docs site](/arc/docs-site): Developer API documentation portal.
- [Swipe actions](/arc/swipe-actions): Standalone swipeable list row primitive.

## Source

- `src/AwA.Arc.Blocks.Screens.Support/Screens/InboxSupport/InboxTriage.cs`
- NuGet package: `AwAUI.Arc.Blocks.Screens`
