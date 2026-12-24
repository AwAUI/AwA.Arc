---
title: "Support conversation"
summary: "A support agent's view of one customer conversation: the messages, a composer for replies or internal notes with saved replies, the status, and a panel with the customer's details and the team's notes."
---

<Demo name="Support conversation" />

## When to use

`SupportConversation` — A support agent's view of one customer conversation: the messages, a composer for replies or internal notes with saved replies, the status, and a panel with the customer's details and the team's notes.

- Use when you need a support agent's view of one customer conversation: the messages, a composer for replies or internal notes with saved replies, the status, and a panel with the customer's details and the team's notes.
- **Complete workspace templates**: assemble full-page CRM, calendar, inbox, commerce, or project views wired to Arc tokens.
- **Interactive product prototypes**: demonstrate realistic multi-panel workflows with keyboard navigation and live state.

## When not to use

- Do not choose this only for visual novelty when a simpler sibling primitive or block satisfies the same user intent.

## Usage

Install `AwAUI.Arc.Blocks.Screens` and make sure Arc theme tokens and controls are registered once during application startup:

```bash
dotnet add package AwAUI.Arc.Blocks.Screens
```

```csharp
ArcTheme.Register();
AwA.Arc.Blocks.ArcBlocksScreensSupportControls.Register();
// On your UIRoot mount:
ArcTheme.Attach(root);
```

## Anatomy and states

`SupportConversation` renders custom geometry through AwAUI's retained drawing surface (`DrawingSurface` / `PaintSurface`), updating automatically when theme tokens or DPI change.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- Honors `ArcThemeManager.MotionLevel`: **Full** plays spring/transition motion, **Reduced** falls back to short crossfades without spatial movement, and **Off** snaps immediately.

## Accessibility and keyboard

- **Semantic roles**: `status`.
- **ARIA attributes**: `aria-atomic`, `aria-current`, `aria-expanded`, `aria-label`, `aria-live`.
- Provide a descriptive `aria-label` (via `Rest` or `Attributes`) whenever a trigger uses an icon without visible text.

### Keyboard interaction

| Key | Action |
| --- | --- |
| `ArrowDown` | Moves focus or selection to the next item, row, or step. |
| `ArrowUp` | Moves focus or selection to the previous item, row, or step. |
| `Enter` | Activates the focused control or confirms the current selection. |
| `Escape` | Closes the active overlay, cancels editing, or clears transient focus. |

## Responsive and performance notes

- **Performance**: Full-page Support Conversation workspace screen (1:1 port of official `uiarc.dev/components/screens/support-conversation`): Features the Kitewing support workspace sidebar with queue folders (`Your inbox`, `Mentions`, `Unassigned`, `All open`, `Snoozed`, `Closed`), SLA-sorted `Waiting on you` list, team queues (`Scheduling`, `Billing`, `Messaging`), top stepper & assignee/snooze/close actions, a single retained 60fps DrawingSurface rendering the full conversation thread (bubbles, vector calendar screenshot card, amber internal notes with `@mention` highlights, linked help center articles, attachments, and interactive priority flag), Reply vs Internal Note composer with `/` saved-reply macros & article picker, right Customer Profile / Activity panel with Google Calendar resync, linked issue toggle, collapsible history, and editable note, plus an accessible Undo toast.

## API reference

Public properties and callbacks on `SupportConversation`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `CurrentAgentId` | `string` | `"jordan"` | Signed-in support agent ID (defaults to `"jordan"` — Jordan Reyes). |
| `DefaultConversationId` | `string` | `"c4821"` | Initial selected conversation ID (defaults to `"c4821"`). |
| `MotionLevel` | `ArcMotionLevel?` | `null` | Optional motion level override for testing or local control. |
| `Subject` | `string` | `"Appointments show up twice in Google Calendar"` | Optional initial subject override (defaults to official conversation subject). |
| `TicketId` | `string` | `"#4821"` | Optional display ticket ID override (defaults to official `#4821`). |
| `Workspace` | `string` | `"Kitewing"` | Workspace name displayed in the sidebar switcher (defaults to `"Kitewing"`). |
| `OnReady` | `Action<SupportConversation>?` | `null` | Invoked once when mounted for programmatic control or test inspection. |
| `OnResolve` | `Action<bool>?` | `null` | Invoked when a conversation is closed (`true`) or reopened (`false`). |
| `OnSend` | `Action<string>?` | `null` | Invoked when a customer reply is sent. |
| `Class` | `string?` | `null` | Additional CSS classes merged onto the outer screen root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `ActiveConversation` | `SupportTicket?` | `not extracted` | Read-only active conversation state exposed by the component. |
| `ActiveConversationId` | `string` | `not extracted` | Read-only active conversation id state exposed by the component. |
| `ActiveCustomer` | `SupportCustomer?` | `not extracted` | Read-only active customer state exposed by the component. |
| `ActiveNavId` | `string` | `not extracted` | Read-only active nav id state exposed by the component. |
| `ActivityFilter` | `string` | `not extracted` | Read-only activity filter state exposed by the component. |
| `AttachedArticleId` | `string?` | `not extracted` | Read-only attached article id state exposed by the component. |
| `AttachedFiles` | `IReadOnlyList<SupportAttachment>` | `not extracted` | Read-only attached files state exposed by the component. |
| `ComposerMode` | `string` | `not extracted` | Read-only composer mode state exposed by the component. |
| `Conversations` | `IReadOnlyList<SupportTicket>` | `not extracted` | Read-only conversations state exposed by the component. |
| `CustomerTab` | `string` | `not extracted` | Read-only customer tab state exposed by the component. |
| `Customers` | `IReadOnlyList<SupportCustomer>` | `not extracted` | Read-only customers state exposed by the component. |
| `DraftText` | `string` | `not extracted` | Read-only draft text state exposed by the component. |
| `HasUndoToast` | `bool` | `not extracted` | Read-only has undo toast state exposed by the component. |
| `IsActiveCustomerIssueLinked` | `bool` | `not extracted` | Read-only is active customer issue linked state exposed by the component. |
| `IsAgentAway` | `bool` | `not extracted` | Read-only is agent away state exposed by the component. |
| `IsLightboxOpen` | `bool` | `not extracted` | Read-only is lightbox open state exposed by the component. |
| `IsShortcutsOpen` | `bool` | `not extracted` | Read-only is shortcuts open state exposed by the component. |
| `OpenPopover` | `string?` | `not extracted` | Read-only open popover state exposed by the component. |
| `ToastMessage` | `string?` | `not extracted` | Read-only toast message state exposed by the component. |
| `VisibleConversations` | `IReadOnlyList<SupportTicket>` | `not extracted` | Read-only visible conversations state exposed by the component. |
| `WaitingQueue` | `IReadOnlyList<SupportTicket>` | `not extracted` | Read-only waiting queue state exposed by the component. |

## Supporting types

### `ArcMotionLevel` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Full` | `0` | Full spring physics and transitions. |
| `Reduced` | `1` | Reduced motion: quick fades, no scale/stretch springs. |
| `Off` | `2` |  |

### `SupportActivityItem` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Stable identifier for the model instance. |
| `Kind` | `string` | `—` | Text data supplied by the consuming application. |
| `Text` | `string` | `—` | Text data supplied by the consuming application. |
| `When` | `string` | `—` | Text data supplied by the consuming application. |
| `Group` | `string` | `—` | Text data supplied by the consuming application. |

### `SupportAttachment` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Name` | `string` | `—` | Display or lookup name for the model instance. |
| `Size` | `string` | `—` | Text data supplied by the consuming application. |

### `SupportCalendarApp` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Name` | `string` | `—` | Display or lookup name for the model instance. |
| `Synced` | `string` | `—` | Text data supplied by the consuming application. |

### `SupportConversationItem` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Stable identifier for the model instance. |
| `Kind` | `string` | `—` | Text data supplied by the consuming application. |
| `Text` | `string` | `—` | Text data supplied by the consuming application. |
| `Time` | `string?` | `—` | Text data supplied by the consuming application. |
| `From` | `string?` | `—` | Text data supplied by the consuming application. |
| `Author` | `string?` | `—` | Text data supplied by the consuming application. |
| `Status` | `string?` | `—` | Text data supplied by the consuming application. |
| `ImageName` | `string?` | `—` | Text data supplied by the consuming application. |
| `ImageSize` | `string?` | `—` | Text data supplied by the consuming application. |
| `ArticleId` | `string?` | `—` | Text data supplied by the consuming application. |
| `Attachments` | `IReadOnlyList<SupportAttachment>?` | `—` | Collection data supplied by the consuming application. |

### `SupportCustomer` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Stable identifier for the model instance. |
| `Name` | `string` | `—` | Display or lookup name for the model instance. |
| `Email` | `string` | `—` | Text data supplied by the consuming application. |
| `Company` | `string` | `—` | Text data supplied by the consuming application. |
| `Role` | `string` | `—` | Text data supplied by the consuming application. |
| `City` | `string` | `—` | Text data supplied by the consuming application. |
| `LocalTime` | `string` | `—` | Text data supplied by the consuming application. |
| `Online` | `bool` | `—` | Boolean state or feature flag supplied by the consuming application. |
| `Phone` | `string` | `—` | Text data supplied by the consuming application. |
| `Plan` | `string` | `—` | Text data supplied by the consuming application. |
| `Price` | `string` | `—` | Text data supplied by the consuming application. |
| `Seats` | `string` | `—` | Text data supplied by the consuming application. |
| `Since` | `string` | `—` | Text data supplied by the consuming application. |
| `Browser` | `string` | `—` | Text data supplied by the consuming application. |
| `LastPage` | `string` | `—` | Text data supplied by the consuming application. |
| `Tags` | `IReadOnlyList<string>` | `—` | Collection data supplied by the consuming application. |
| `Note` | `string` | `—` | Text data supplied by the consuming application. |
| `Calendar` | `SupportCalendarApp?` | `—` | Structured data supplied by the consuming application. |
| `Stripe` | `SupportStripeApp?` | `—` | Structured data supplied by the consuming application. |
| `Issue` | `SupportLinkedIssue?` | `—` | Structured data supplied by the consuming application. |

### `SupportLinkedIssue` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Key` | `string` | `—` | Text data supplied by the consuming application. |
| `Title` | `string` | `—` | Display title shown in the UI. |
| `State` | `string` | `—` | Text data supplied by the consuming application. |
| `Owner` | `string` | `—` | Text data supplied by the consuming application. |

### `SupportPastConversation` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Stable identifier for the model instance. |
| `Subject` | `string` | `—` | Optional initial subject override (defaults to official conversation subject). |
| `Date` | `string` | `—` | Text data supplied by the consuming application. |
| `Summary` | `string` | `—` | Text data supplied by the consuming application. |

### `SupportStripeApp` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Stable identifier for the model instance. |
| `LastPayment` | `string` | `—` | Text data supplied by the consuming application. |

### `SupportTicket` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Stable identifier for the model instance. |
| `Number` | `int` | `—` | Numeric value supplied by the consuming application. |
| `CustomerId` | `string` | `—` | Text data supplied by the consuming application. |
| `Subject` | `string` | `—` | Optional initial subject override (defaults to official conversation subject). |
| `Channel` | `string` | `—` | Text data supplied by the consuming application. |
| `Team` | `string` | `—` | Text data supplied by the consuming application. |
| `Status` | `string` | `—` | Text data supplied by the consuming application. |
| `Assignee` | `string?` | `—` | Text data supplied by the consuming application. |
| `Priority` | `bool` | `—` | Boolean state or feature flag supplied by the consuming application. |
| `Unread` | `bool` | `—` | Boolean state or feature flag supplied by the consuming application. |
| `Mention` | `bool` | `—` | Boolean state or feature flag supplied by the consuming application. |
| `Waiting` | `string` | `—` | Text data supplied by the consuming application. |
| `SnoozedUntil` | `string?` | `—` | Text data supplied by the consuming application. |
| `Items` | `IReadOnlyList<SupportConversationItem>` | `—` | Collection data supplied by the consuming application. |

## Related

- [Inbox triage](/arc/inbox-triage): An inbox for getting through it fast: swipe or press a key to archive, snooze, assign or label, undo any step from the bar at the bottom, and watch the count of what is left roll down to inbox zero.
- [Help center](/arc/help-center): A help center home with search, topics and popular articles, and an article view with a breadcrumb, a table of contents that jumps to each section, related articles and a was-this-helpful question.
- [Docs site](/arc/docs-site): A developer API documentation site on the screen shell with nested folding nav groups, HTTP method tags, version switcher, ⌘K search, tabbed code samples with line highlights, parameter lists, feedback and a scroll-synced outline.

## Source

- `src/AwA.Arc.Blocks.Screens.Support/Screens/InboxSupport/SupportConversation.cs`
- NuGet package: `AwAUI.Arc.Blocks.Screens`
