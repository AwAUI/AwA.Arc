---
title: "Inbox triage"
summary: "An inbox for getting through it fast: swipe or press a key to archive, snooze, assign or label, undo any step from the bar at the bottom, and watch the count of what is left roll down to inbox zero."
---

<Demo name="Inbox triage" />

## When to use

`InboxTriage` — An inbox for getting through it fast: swipe or press a key to archive, snooze, assign or label, undo any step from the bar at the bottom, and watch the count of what is left roll down to inbox zero.

- Use when you need an inbox for getting through it fast: swipe or press a key to archive, snooze, assign or label, undo any step from the bar at the bottom, and watch the count of what is left roll down to inbox zero.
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

`InboxTriage` renders custom geometry through AwAUI's retained drawing surface (`DrawingSurface` / `PaintSurface`), updating automatically when theme tokens or DPI change.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- Honors `ArcThemeManager.MotionLevel`: **Full** plays spring/transition motion, **Reduced** falls back to short crossfades without spatial movement, and **Off** snaps immediately.

## Accessibility and keyboard

- Full-page support inbox triage screen (1:1 port of official `uiarc.dev/components/screens/inbox-triage`): Features a responsive workspace & queue sidebar with live team load bars and availability switch, a single retained 60fps DrawingSurface rendering the scrollable triage thread list with cached TextLayouts, priority/channel/SLA badges, bulk selection checkboxes, hover/active states, and keyboard navigation (`J`/`K`/Arrows/`E`/`H`/`A`/`X`/`R`/`N`/`?`), undoable triage toast, full thread timeline with inline reply & internal note composer and saved replies, and right customer/billing/issue context sidebar — with zero root VDOM rebuilds and zero idle timers.
- **Semantic roles**: `status`.
- **ARIA attributes**: `aria-atomic`, `aria-current`, `aria-label`, `aria-live`, `aria-pressed`.
- Provide a descriptive `aria-label` (via `Rest` or `Attributes`) whenever a trigger uses an icon without visible text.

### Keyboard interaction

| Key | Action |
| --- | --- |
| `ArrowDown` | Moves focus or selection to the next item, row, or step. |
| `ArrowUp` | Moves focus or selection to the previous item, row, or step. |
| `Enter` | Activates the focused control or confirms the current selection. |
| `Escape` | Closes the active overlay, cancels editing, or clears transient focus. |

## Responsive and performance notes

- **Responsive**: Full-page support inbox triage screen (1:1 port of official `uiarc.dev/components/screens/inbox-triage`): Features a responsive workspace & queue sidebar with live team load bars and availability switch, a single retained 60fps DrawingSurface rendering the scrollable triage thread list with cached TextLayouts, priority/channel/SLA badges, bulk selection checkboxes, hover/active states, and keyboard navigation (`J`/`K`/Arrows/`E`/`H`/`A`/`X`/`R`/`N`/`?`), undoable triage toast, full thread timeline with inline reply & internal note composer and saved replies, and right customer/billing/issue context sidebar — with zero root VDOM rebuilds and zero idle timers.
- **Performance**: Full-page support inbox triage screen (1:1 port of official `uiarc.dev/components/screens/inbox-triage`): Features a responsive workspace & queue sidebar with live team load bars and availability switch, a single retained 60fps DrawingSurface rendering the scrollable triage thread list with cached TextLayouts, priority/channel/SLA badges, bulk selection checkboxes, hover/active states, and keyboard navigation (`J`/`K`/Arrows/`E`/`H`/`A`/`X`/`R`/`N`/`?`), undoable triage toast, full thread timeline with inline reply & internal note composer and saved replies, and right customer/billing/issue context sidebar — with zero root VDOM rebuilds and zero idle timers.

## API reference

Public properties and callbacks on `InboxTriage`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `CurrentAgentId` | `string` | `"hannah"` | Signed-in agent ID (defaults to `"hannah"`). |
| `MotionLevel` | `ArcMotionLevel?` | `null` | Optional motion level override for testing or local control. |
| `Title` | `string` | `"Fieldnote"` | Workspace display name (defaults to `"Fieldnote"`). |
| `Workspace` | `string` | `"Fieldnote"` | Alias for Title matching official `workspace` prop. |
| `Agents` | `IReadOnlyList<InboxAgent>` | `4 items` | Support agents available for assignment and team load bars. |
| `Customers` | `IReadOnlyList<InboxCustomer>` | `12 items` | Customer directory displayed in the right context panel. |
| `DefaultConversations` | `IReadOnlyList<InboxConversation>?` | `null` | Optional initial conversations; when null, loads the official 16-thread Fieldnote dataset. |
| `Tags` | `IReadOnlyList<InboxTag>` | `5 items` | Tag taxonomy available on conversations. |
| `OnConversationsChange` | `Action<IReadOnlyList<InboxConversation>>?` | `null` | Invoked whenever the conversation collection mutates. |
| `OnReady` | `Action<InboxTriage>?` | `null` | Invoked once on mount for programmatic control or test inspection. |
| `Class` | `string?` | `null` | Additional Tailwind classes merged onto the outer screen container. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `ActiveConversationId` | `string?` | `not extracted` | Read-only active conversation id state exposed by the component. |
| `ActiveFilter` | `string` | `not extracted` | Read-only active filter state exposed by the component. |
| `ActiveQueue` | `string` | `not extracted` | Read-only active queue state exposed by the component. |
| `ComposerMode` | `string` | `not extracted` | Read-only composer mode state exposed by the component. |
| `Conversations` | `IReadOnlyList<InboxConversation>` | `not extracted` | Read-only conversations state exposed by the component. |
| `HasToast` | `bool` | `not extracted` | Read-only has toast state exposed by the component. |
| `IsAvailable` | `bool` | `not extracted` | Read-only is available state exposed by the component. |
| `IsEmailCopied` | `bool` | `not extracted` | Read-only is email copied state exposed by the component. |
| `IsShortcutsOpen` | `bool` | `not extracted` | Read-only is shortcuts open state exposed by the component. |
| `IsSignedOut` | `bool` | `not extracted` | Read-only is signed out state exposed by the component. |
| `SearchQuery` | `string` | `not extracted` | Read-only search query state exposed by the component. |
| `SelectedConversationIds` | `IReadOnlyCollection<string>` | `not extracted` | Read-only selected conversation ids state exposed by the component. |
| `SortBy` | `string` | `not extracted` | Read-only sort by state exposed by the component. |
| `ToastText` | `string?` | `not extracted` | Read-only toast text state exposed by the component. |
| `VisibleConversations` | `IReadOnlyList<InboxConversation>` | `not extracted` | Read-only visible conversations state exposed by the component. |
| `WorkspaceId` | `string` | `not extracted` | Read-only workspace id state exposed by the component. |

## Supporting types

### `ArcMotionLevel` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Full` | `0` | Full spring physics and transitions. |
| `Reduced` | `1` | Reduced motion: quick fades, no scale/stretch springs. |
| `Off` | `2` |  |

### `InboxAgent` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Stable identifier for the model instance. |
| `Name` | `string` | `—` | Display or lookup name for the model instance. |
| `Role` | `string` | `—` | Text data supplied by the consuming application. |
| `Away` | `string?` | `—` | Text data supplied by the consuming application. |

### `InboxConversation` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Stable identifier for the model instance. |
| `CustomerId` | `string` | `—` | Text data supplied by the consuming application. |
| `Subject` | `string` | `—` | Text data supplied by the consuming application. |
| `Channel` | `string` | `—` | Text data supplied by the consuming application. |
| `Status` | `string` | `—` | Text data supplied by the consuming application. |
| `Priority` | `string` | `—` | Text data supplied by the consuming application. |
| `Tags` | `IReadOnlyList<string>` | `—` | Tag taxonomy available on conversations. |
| `AssigneeId` | `string?` | `—` | Text data supplied by the consuming application. |
| `Unread` | `bool` | `—` | Boolean state or feature flag supplied by the consuming application. |
| `Age` | `int` | `—` | Numeric value supplied by the consuming application. |
| `Time` | `string` | `—` | Text data supplied by the consuming application. |
| `Messages` | `IReadOnlyList<InboxThreadMessage>` | `—` | Collection data supplied by the consuming application. |
| `SlaMinutes` | `int?` | `—` | Structured data supplied by the consuming application. |
| `SnoozedUntil` | `string?` | `—` | Text data supplied by the consuming application. |
| `ResolvedAt` | `string?` | `—` | Text data supplied by the consuming application. |
| `Issue` | `InboxLinkedIssue?` | `—` | Structured data supplied by the consuming application. |
| `Refunded` | `bool` | `—` | Boolean state or feature flag supplied by the consuming application. |

### `InboxCustomer` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Stable identifier for the model instance. |
| `Name` | `string` | `—` | Display or lookup name for the model instance. |
| `Email` | `string` | `—` | Text data supplied by the consuming application. |
| `Company` | `string` | `—` | Text data supplied by the consuming application. |
| `Plan` | `string` | `—` | Text data supplied by the consuming application. |
| `Seats` | `int` | `—` | Numeric value supplied by the consuming application. |
| `Mrr` | `int` | `—` | Numeric value supplied by the consuming application. |
| `Since` | `string` | `—` | Text data supplied by the consuming application. |
| `Location` | `string` | `—` | Text data supplied by the consuming application. |
| `LocalTime` | `string` | `—` | Text data supplied by the consuming application. |
| `LastInvoice` | `string` | `—` | Text data supplied by the consuming application. |
| `NextInvoice` | `string` | `—` | Text data supplied by the consuming application. |
| `DuplicateCharge` | `int?` | `—` | Structured data supplied by the consuming application. |
| `History` | `IReadOnlyList<InboxCustomerHistory>?` | `—` | Collection data supplied by the consuming application. |

### `InboxCustomerHistory` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Subject` | `string` | `—` | Text data supplied by the consuming application. |
| `Date` | `string` | `—` | Text data supplied by the consuming application. |

### `InboxLinkedIssue` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Repo` | `string` | `—` | Text data supplied by the consuming application. |
| `Number` | `int` | `—` | Numeric value supplied by the consuming application. |
| `Title` | `string` | `—` | Workspace display name (defaults to `"Fieldnote"`). |
| `State` | `string` | `—` | Text data supplied by the consuming application. |

### `InboxTag` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Stable identifier for the model instance. |
| `Label` | `string` | `—` | Display label shown in the UI. |
| `Tone` | `string` | `—` | Text data supplied by the consuming application. |

### `InboxThreadMessage` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Stable identifier for the model instance. |
| `Kind` | `string` | `—` | Text data supplied by the consuming application. |
| `Body` | `string` | `—` | Text data supplied by the consuming application. |
| `Time` | `string` | `—` | Text data supplied by the consuming application. |
| `AuthorId` | `string?` | `—` | Text data supplied by the consuming application. |

## Related

- [Support conversation](/arc/support-conversation): A support agent's view of one customer conversation: the messages, a composer for replies or internal notes with saved replies, the status, and a panel with the customer's details and the team's notes.
- [Help center](/arc/help-center): A help center home with search, topics and popular articles, and an article view with a breadcrumb, a table of contents that jumps to each section, related articles and a was-this-helpful question.
- [Docs site](/arc/docs-site): A developer API documentation site on the screen shell with nested folding nav groups, HTTP method tags, version switcher, ⌘K search, tabbed code samples with line highlights, parameter lists, feedback and a scroll-synced outline.

## Source

- `src/AwA.Arc.Blocks.Screens.Support/Screens/InboxSupport/InboxTriage.cs`
- NuGet package: `AwAUI.Arc.Blocks.Screens`
