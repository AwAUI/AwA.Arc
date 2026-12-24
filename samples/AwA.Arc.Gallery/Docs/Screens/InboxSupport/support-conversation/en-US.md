---
title: "Support conversation"
summary: "A support agent's view of one customer conversation: the messages, a composer for replies or internal notes with saved replies, the status, and a panel with the customer's details and the team's notes."
---

<Demo name="Support conversation" />

## When to use

`SupportConversation` is a full-page Kitewing customer support workspace focused on deep single-thread resolution. It pairs a queue and SLA-sorted `Waiting on you` sidebar with a single retained 60fps `DrawingSurface` conversation timeline (rendering customer bubbles, agent replies, amber internal notes with `@mention` highlights, embedded vector calendar screenshots with lightbox zoom, linked help articles, and file attachments), a Reply vs. Internal Note composer with `/` saved-reply macros and help-article linking, and a right Customer Profile & Activity sidebar.

- **Help desk conversation desks**: manage active customer threads with assignee, snooze presets, priority flag toggling, and close/reopen lifecycle controls (`OnSend`, `OnResolve`).
- **Context-rich troubleshooting**: inspect customer plan, seat count, browser/last page, connected app sync status (Google Calendar resync, Stripe billing), linked engineering issue toggle, past conversation summaries, and filterable product/billing activity in one view.
- **Fast macro-assisted agent authoring**: switch between public `Reply` and team-only `Note` modes, insert `{first}`-personalized saved replies via `/` or the toolbar picker, and attach help center articles or files before sending.

## When not to use

- **Keyboard-driven triage across a large multi-select inbox**: use [Inbox triage](/arc/inbox-triage) when agents primarily archive, snooze, and bulk-assign rows from a queue.
- **Customer-facing embedded help chat**: use [Support widget](/arc/support-widget) for the end-user chat launcher inside your app.
- **Standalone message stream without queues or customer context**: use [Chat thread](/arc/chat-thread) when you only need a message list and composer.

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

<SupportConversation Workspace="Kitewing"
                     CurrentAgentId="jordan"
                     DefaultConversationId="c4821"
                     TicketId="#4821" />
```

### C#

```csharp
using System;
using AwA.Arc.Blocks;

var conversation = new SupportConversation
{
    Workspace = "Kitewing",
    CurrentAgentId = "jordan",
    DefaultConversationId = "c4821",
    OnSend = text => Console.WriteLine($"Sent reply: {text}"),
    OnResolve = closed => Console.WriteLine(closed ? "Ticket closed" : "Ticket reopened"),
};
```

### Anatomy and states

1. **Workspace & waiting queue sidebar**: Groups folders (`Your inbox`, `Mentions`, `Unassigned`, `All open`, `Snoozed`, `Closed`), team queues (`Scheduling`, `Billing`, `Messaging`), and the SLA-ordered `Waiting on you` list with live unread counts.
2. **Thread header & actions**: Displays conversation stepper (`J`/`K`), ticket number (`TicketId`), subject, interactive priority star, `Assign`, `Snooze`, `Close` / `Reopen`, and `?` shortcuts trigger.
3. **Retained conversation `DrawingSurface`**: Renders date dividers, system events, customer/agent message bubbles, amber internal notes with `@mention` styling, embedded vector screenshot cards (click to open lightbox), linked help center article cards, and file attachment chips.
4. **Reply / Note composer**: Switches cleanly between public `Reply` and private `Note` modes; typing `/` opens saved-reply macros (`DefaultSavedReplies`), while toolbar buttons attach files or link `DefaultHelpArticles`.
5. **Customer Profile & Activity sidebar**: Provides `Profile` and `Activity` (`All` / `Product` / `Billing`) tabs, connected Google Calendar and Stripe cards, linked engineering issue toggling, collapsible past conversations, and an editable customer note, plus an Undo toast when closing, reopening, or snoozing.

### Design tokens

Tokens referenced by this screen and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- Newly sent replies and internal notes animate smoothly into the `DrawingSurface` timeline (`_itemEnterCur`) and priority toggles spring via `_priorityAnimCur` at 60fps, stopping the animation loop immediately once settled.
- Honors `ArcThemeManager.MotionLevel` (or the local `MotionLevel` override): **Full** animates entry springs, popovers, and drawers, **Reduced** replaces spatial motion with quick fades, and **Off** snaps immediately.

## Accessibility and keyboard

- **Roles and live announcements**: Navigation items expose `aria-current`, popovers and expandable sections use `aria-expanded`, and queue switches, ticket actions, replies, snoozes, and undo notifications announce updates through a polite `status` live region (`aria-live="polite"`, `aria-atomic="true"`).
- **Clear mode distinction**: Public replies and internal notes use distinct labels (`Reply` vs. `Note`), visual containers, and status announcements so agents never confuse customer-visible replies with internal team notes.

### Keyboard interaction

| Key | Action |
| --- | --- |
| `J` / `ArrowDown` | Steps to the next conversation in the waiting/visible queue. |
| `K` / `ArrowUp` | Steps to the previous conversation in the waiting/visible queue. |
| `R` | Switches the composer to public `Reply` mode (when the ticket is not closed). |
| `N` | Switches the composer to private `Note` (internal note) mode (when not closed). |
| `E` | Closes an open conversation or reopens a closed conversation (with Undo toast). |
| `S` | Opens the snooze schedule popover when the conversation is open. |
| `A` | Opens the agent assignee popover. |
| `?` | Opens or closes the keyboard shortcuts dialog. |
| `Escape` | Closes the image lightbox, shortcuts modal, active popover, or narrow queue/customer drawers. |

## API reference

Public properties and callbacks on `SupportConversation`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Workspace` | `string` | `"Kitewing"` | Workspace name displayed in the sidebar switcher. |
| `CurrentAgentId` | `string` | `"jordan"` | Signed-in support agent ID (`"jordan"` — Jordan Reyes by default). |
| `DefaultConversationId` | `string` | `"c4821"` | Initial selected conversation ticket ID on mount. |
| `TicketId` | `string` | `"#4821"` | Optional display ticket number override. |
| `Subject` | `string` | `"Appointments show up twice in Google Calendar"` | Optional initial subject override. |
| `MotionLevel` | `ArcMotionLevel?` | `null` | Optional motion level override for testing or local control. |
| `OnSend` | `Action<string>?` | `null` | Invoked with the message body when a public customer reply is sent. |
| `OnResolve` | `Action<bool>?` | `null` | Invoked when a conversation is closed (`true`) or reopened (`false`). |
| `OnReady` | `Action<SupportConversation>?` | `null` | Invoked once when mounted for programmatic control or test inspection. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the outer screen root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `ActiveConversation` | `SupportTicket?` | `not extracted` | Read-only currently active `SupportTicket` record, or `null`. |
| `ActiveConversationId` | `string` | `not extracted` | Read-only ID of the currently open conversation. |
| `ActiveCustomer` | `SupportCustomer?` | `not extracted` | Read-only `SupportCustomer` linked to `ActiveConversation`, or `null`. |
| `ActiveNavId` | `string` | `not extracted` | Read-only active sidebar folder or team queue ID. |
| `ActivityFilter` | `string` | `not extracted` | Read-only filter on the customer Activity tab (`"all"`, `"product"`, or `"billing"`). |
| `AttachedArticleId` | `string?` | `not extracted` | Read-only ID of the help center article staged on the composer draft, or `null`. |
| `AttachedFiles` | `IReadOnlyList<SupportAttachment>` | `not extracted` | Read-only list of file attachments staged on the current composer draft. |
| `ComposerMode` | `string` | `not extracted` | Read-only composer mode (`"reply"` or `"note"`). |
| `Conversations` | `IReadOnlyList<SupportTicket>` | `not extracted` | Read-only full list of tickets in the workspace. |
| `CustomerTab` | `string` | `not extracted` | Read-only active tab in the right customer panel (`"profile"` or `"activity"`). |
| `Customers` | `IReadOnlyList<SupportCustomer>` | `not extracted` | Read-only list of customer profiles in the workspace. |
| `DraftText` | `string` | `not extracted` | Read-only unsent text staged in the composer for `ActiveConversationId`. |
| `HasUndoToast` | `bool` | `not extracted` | Read-only flag indicating whether an Undo toast is currently active. |
| `IsActiveCustomerIssueLinked` | `bool` | `not extracted` | Read-only flag indicating whether the active customer's engineering issue is linked. |
| `IsAgentAway` | `bool` | `not extracted` | Read-only flag indicating whether the signed-in agent is marked away. |
| `IsLightboxOpen` | `bool` | `not extracted` | Read-only flag indicating whether the attachment screenshot lightbox is open. |
| `IsShortcutsOpen` | `bool` | `not extracted` | Read-only flag indicating whether the keyboard shortcuts modal is open. |
| `OpenPopover` | `string?` | `not extracted` | Read-only identifier of the open header/composer popover (`"assign"`, `"snooze"`, `"saved"`, `"article"`), or `null`. |
| `ToastMessage` | `string?` | `not extracted` | Read-only active toast message, or `null`. |
| `VisibleConversations` | `IReadOnlyList<SupportTicket>` | `not extracted` | Read-only tickets matching `ActiveNavId`. |
| `WaitingQueue` | `IReadOnlyList<SupportTicket>` | `not extracted` | Read-only SLA-sorted tickets waiting for an agent response. |

## Supporting types

### `ArcMotionLevel` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Full` | `0` | Full spring physics and transitions. |
| `Reduced` | `1` | Reduced motion: quick fades, no scale/stretch springs. |
| `Off` | `2` | Disables motion and applies all visual updates immediately. |

### `SupportActivityItem` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Stable identifier for the customer activity event. |
| `Kind` | `string` | `—` | Event kind icon category (such as login, sync, or invoice). |
| `Text` | `string` | `—` | Human-readable activity summary displayed in the Activity tab. |
| `When` | `string` | `—` | Relative or formatted timestamp string. |
| `Group` | `string` | `—` | Filter bucket (`"product"` or `"billing"`). |

### `SupportAttachment` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Name` | `string` | `—` | File name displayed on the attachment chip. |
| `Size` | `string` | `—` | Formatted file size label (for example `"42 KB"`). |

### `SupportCalendarApp` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Name` | `string` | `—` | Connected calendar provider or calendar name. |
| `Synced` | `string` | `—` | Last sync timestamp or status shown on the integration card. |

### `SupportConversationItem` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Stable identifier for the timeline item. |
| `Kind` | `string` | `—` | Timeline entry kind (`"divider"`, `"event"`, `"message"`, or `"note"`). |
| `Text` | `string` | `—` | Body text or divider/event label. |
| `Time` | `string?` | `null` | Optional formatted timestamp shown beside messages and notes. |
| `From` | `string?` | `null` | Sender role (`"customer"` or `"agent"`) for `"message"` entries. |
| `Author` | `string?` | `null` | Agent name or ID for replies and internal notes. |
| `Status` | `string?` | `null` | Optional delivery/read status label. |
| `ImageName` | `string?` | `null` | Optional embedded screenshot filename triggering the vector card & lightbox. |
| `ImageSize` | `string?` | `null` | Optional dimensions or size label for the embedded image. |
| `ArticleId` | `string?` | `null` | Optional linked `SupportHelpArticle` ID attached to the reply. |
| `Attachments` | `IReadOnlyList<SupportAttachment>?` | `null` | Optional list of file attachments rendered below the message body. |

### `SupportCustomer` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Stable unique customer identifier. |
| `Name` | `string` | `—` | Customer full display name. |
| `Email` | `string` | `—` | Customer email address. |
| `Company` | `string` | `—` | Customer organization name. |
| `Role` | `string` | `—` | Customer's job title or role. |
| `City` | `string` | `—` | Customer city label. |
| `LocalTime` | `string` | `—` | Customer local clock time shown in the Profile tab. |
| `Online` | `bool` | `—` | Whether the customer currently shows an active presence dot. |
| `Phone` | `string` | `—` | Customer phone number. |
| `Plan` | `string` | `—` | Subscription plan name. |
| `Price` | `string` | `—` | Formatted subscription billing price. |
| `Seats` | `string` | `—` | Formatted licensed seat summary. |
| `Since` | `string` | `—` | Customer signup or tenure start date. |
| `Browser` | `string` | `—` | Detected browser environment metadata. |
| `LastPage` | `string` | `—` | Last visited application route reported in session context. |
| `Tags` | `IReadOnlyList<string>` | `—` | Segmentation tags attached to the customer profile. |
| `Note` | `string` | `—` | Editable team note saved on the customer profile. |
| `Calendar` | `SupportCalendarApp?` | `null` | Optional connected Google Calendar integration summary. |
| `Stripe` | `SupportStripeApp?` | `null` | Optional connected Stripe billing customer summary. |
| `Issue` | `SupportLinkedIssue?` | `null` | Optional linked engineering issue shown on the profile. |
| `Past` | `IReadOnlyList<SupportPastConversation>` | `—` | Collapsible list of previous resolved conversations. |
| `Activity` | `IReadOnlyList<SupportActivityItem>` | `—` | Chronological product and billing events for the Activity tab. |

### `SupportLinkedIssue` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Key` | `string` | `—` | Issue tracker key (for example `"ENG-412"`). |
| `Title` | `string` | `—` | Issue summary title. |
| `State` | `string` | `—` | Current workflow state of the linked issue. |
| `Owner` | `string` | `—` | Engineering owner assigned to the issue. |

### `SupportPastConversation` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Identifier of the prior conversation. |
| `Subject` | `string` | `—` | Subject line of the prior ticket. |
| `Date` | `string` | `—` | Date label of the prior ticket. |
| `Summary` | `string` | `—` | Short resolution summary revealed when expanded. |

### `SupportStripeApp` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Stripe customer identifier (for example `"cus_..."`). |
| `LastPayment` | `string` | `—` | Formatted summary of the latest Stripe payment. |

### `SupportTicket` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Stable unique ticket identifier. |
| `Number` | `int` | `—` | Numeric ticket sequence number. |
| `CustomerId` | `string` | `—` | Identifier referencing a `SupportCustomer`. |
| `Subject` | `string` | `—` | Ticket subject line. |
| `Channel` | `string` | `—` | Originating support channel. |
| `Team` | `string` | `—` | Assigned team queue (`"scheduling"`, `"billing"`, or `"messaging"`). |
| `Status` | `string` | `—` | Ticket lifecycle state (`"open"`, `"snoozed"`, or `"closed"`). |
| `Assignee` | `string?` | `null` | Assigned `SupportAgent` ID, or `null` when unassigned. |
| `Priority` | `bool` | `—` | Whether the ticket is flagged as high priority. |
| `Unread` | `bool` | `—` | Whether the ticket has unread customer updates. |
| `Mention` | `bool` | `—` | Whether the signed-in agent was `@mentioned` in an internal note. |
| `Waiting` | `string` | `—` | Formatted customer wait duration displayed in the queue list. |
| `SnoozedUntil` | `string?` | `null` | Optional snooze return schedule when `Status` is `"snoozed"`. |
| `Items` | `IReadOnlyList<SupportConversationItem>` | `—` | Ordered timeline items rendered inside the thread `DrawingSurface`. |

## Related

- [Inbox triage](/arc/inbox-triage): High-speed support inbox queue with bulk checkboxes and single-key triage.
- [Help center](/arc/help-center): Knowledge base studio and customer help portal.
- [Docs site](/arc/docs-site): Developer API documentation portal.
- [Chat thread](/arc/chat-thread): Standalone message timeline and composer component.
- [Support widget](/arc/support-widget): Customer-facing floating help widget.

## Source

- `src/AwA.Arc.Blocks.Screens.Support/Screens/InboxSupport/SupportConversation.cs`
- NuGet package: `AwAUI.Arc.Blocks.Screens`
