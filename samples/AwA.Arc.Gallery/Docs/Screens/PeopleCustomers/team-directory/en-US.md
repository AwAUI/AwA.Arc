---
title: "Team directory"
summary: "A company directory with search, team filters and the picked person's profile beside the list, from bio and status to an email address to copy."
---

<Demo name="Team directory" />

## When to use

`TeamDirectory` — A company directory with search, team filters and the picked person's profile beside the list, from bio and status to an email address to copy.

- Use when you need a company directory with search, team filters and the picked person's profile beside the list, from bio and status to an email address to copy.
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
AwA.Arc.Blocks.ArcBlocksScreensCommerceControls.Register();
// On your UIRoot mount:
ArcTheme.Attach(root);
```

## Anatomy and states

`TeamDirectory` renders custom geometry through AwAUI's retained drawing surface (`DrawingSurface` / `PaintSurface`), updating automatically when theme tokens or DPI change.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- Honors `ArcThemeManager.MotionLevel`: **Full** plays spring/transition motion, **Reduced** falls back to short crossfades without spatial movement, and **Off** snaps immediately.

## Accessibility and keyboard

- **Semantic roles**: `status`.
- **ARIA attributes**: `aria-atomic`, `aria-current`, `aria-expanded`, `aria-label`, `aria-live`, `aria-pressed`.
- Provide a descriptive `aria-label` (via `Rest` or `Attributes`) whenever a trigger uses an icon without visible text.

### Keyboard interaction

| Key | Action |
| --- | --- |
| `ArrowDown` | Moves focus or selection to the next item, row, or step. |
| `ArrowLeft` | Moves left, decrements the value, or collapses an expanded item. |
| `ArrowRight` | Moves right, increments the value, or expands a collapsed item. |
| `ArrowUp` | Moves focus or selection to the previous item, row, or step. |
| `End` | Jumps to the last item, maximum value, or end of the view. |
| `Enter` | Activates the focused control or confirms the current selection. |
| `Escape` | Closes the active overlay, cancels editing, or clears transient focus. |
| `Home` | Jumps to the first item, minimum value, or start of the view. |

## Responsive and performance notes

- **Responsive**: Full-page Team Directory workspace screen (1:1 port of official `uiarc.dev/components/screens/team-directory`): Features the Saltmarsh workspace sidebar with office local-time clocks, favorites, and viewer away-mode toggle; top header with live search (`/` shortcut), Team & Status filters, Grid/List segmented switch, Undo notices, and Invite popover; a single retained 60fps DrawingSurface rendering grouped People cards, sortable People table, interactive orthogonal Org Chart tree with pointer drag-and-drop re-parenting, and 4-week Time Off approval queue & calendar timeline; plus an isolated slide-over Member Profile panel with working-hours overlap chart, direct Slack message composer, manager reassignment picker, direct reports navigation, and email copy button.
- **Performance**: Full-page Team Directory workspace screen (1:1 port of official `uiarc.dev/components/screens/team-directory`): Features the Saltmarsh workspace sidebar with office local-time clocks, favorites, and viewer away-mode toggle; top header with live search (`/` shortcut), Team & Status filters, Grid/List segmented switch, Undo notices, and Invite popover; a single retained 60fps DrawingSurface rendering grouped People cards, sortable People table, interactive orthogonal Org Chart tree with pointer drag-and-drop re-parenting, and 4-week Time Off approval queue & calendar timeline; plus an isolated slide-over Member Profile panel with working-hours overlap chart, direct Slack message composer, manager reassignment picker, direct reports navigation, and email copy button.

## API reference

Public properties and callbacks on `TeamDirectory`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `DefaultPage` | `string` | `"people"` | Initial active page (`"people"`, `"org"`, or `"timeoff"`). |
| `DefaultProfileOpen` | `bool` | `false` | Whether the right member profile drawer starts open (defaults to `false`). |
| `DefaultSelectedId` | `string` | `"marcus-johnson"` | Initial selected person ID (defaults to `"marcus-johnson"`). |
| `DefaultView` | `string` | `"grid"` | Initial people layout (`"grid"` or `"list"`). |
| `MotionLevel` | `ArcMotionLevel?` | `null` | Optional motion level override for testing or local control. |
| `Title` | `string` | `"Team directory"` | Accessible title preserved for backwards compatibility. |
| `ViewerId` | `string` | `"diane-foster"` | Current signed-in viewer ID (defaults to `"diane-foster"`). |
| `WorkspaceName` | `string` | `"Saltmarsh"` | Workspace name displayed in sidebar and header breadcrumb (defaults to `"Saltmarsh"`). |
| `OnInvite` | `Action<string, string>?` | `null` | Invoked when a new workspace invite is sent (`(email, team)`). |
| `OnManagerChange` | `Action<string, string>?` | `null` | Invoked when a person's manager changes (`(personId, newManagerId)`). |
| `OnPersonSelect` | `Action<string, string, string>?` | `null` | Invoked when a person is selected (`(id, name, team)`). |
| `OnReady` | `Action<TeamDirectory>?` | `null` | Invoked once when mounted for programmatic control or test inspection. |
| `OnTimeOffDecision` | `Action<string, string>?` | `null` | Invoked when a time-off request is approved or declined (`(requestId, decision)`). |
| `Class` | `string?` | `null` | Additional CSS classes merged onto the outer screen root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `ActivePage` | `string` | `not extracted` | Read-only active page state exposed by the component. |
| `ActiveView` | `string` | `not extracted` | Read-only active view state exposed by the component. |
| `Favorites` | `IReadOnlyCollection<string>` | `not extracted` | Read-only favorites state exposed by the component. |
| `HasNoticeUndo` | `bool` | `not extracted` | Read-only has notice undo state exposed by the component. |
| `InviteOpen` | `bool` | `not extracted` | Read-only invite open state exposed by the component. |
| `NoticeText` | `string?` | `not extracted` | Read-only notice text state exposed by the component. |
| `OfficeFilter` | `string` | `not extracted` | Read-only office filter state exposed by the component. |
| `PendingInvites` | `IReadOnlyList<TeamDirectoryInvite>` | `not extracted` | Read-only pending invites state exposed by the component. |
| `People` | `IReadOnlyList<TeamDirectoryPerson>` | `not extracted` | Read-only people state exposed by the component. |
| `ProfileOpen` | `bool` | `not extracted` | Read-only profile open state exposed by the component. |
| `SearchQuery` | `string` | `not extracted` | Read-only search query state exposed by the component. |
| `SelectedPersonId` | `string` | `not extracted` | Read-only selected person id state exposed by the component. |
| `SortDir` | `int` | `not extracted` | Read-only sort dir state exposed by the component. |
| `SortKey` | `string` | `not extracted` | Read-only sort key state exposed by the component. |
| `StatusFilter` | `string` | `not extracted` | Read-only status filter state exposed by the component. |
| `TeamFilter` | `string` | `not extracted` | Read-only team filter state exposed by the component. |
| `TimeOffRequests` | `IReadOnlyList<TeamDirectoryTimeOff>` | `not extracted` | Read-only time off requests state exposed by the component. |
| `ViewerAway` | `bool` | `not extracted` | Read-only viewer away state exposed by the component. |

## Supporting types

### `ArcMotionLevel` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Full` | `0` | Full spring physics and transitions. |
| `Reduced` | `1` | Reduced motion: quick fades, no scale/stretch springs. |
| `Off` | `2` |  |

### `TeamDirectoryInvite` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Stable identifier for the model instance. |
| `Email` | `string` | `—` | Text data supplied by the consuming application. |
| `Team` | `string` | `—` | Text data supplied by the consuming application. |

### `TeamDirectoryPerson` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Stable identifier for the model instance. |
| `Name` | `string` | `—` | Display or lookup name for the model instance. |
| `Role` | `string` | `—` | Text data supplied by the consuming application. |
| `Team` | `string` | `—` | Text data supplied by the consuming application. |
| `Office` | `string` | `—` | Text data supplied by the consuming application. |
| `City` | `string?` | `—` | Text data supplied by the consuming application. |
| `UtcOffset` | `int` | `—` | Numeric value supplied by the consuming application. |
| `HoursStart` | `int` | `—` | Numeric value supplied by the consuming application. |
| `HoursEnd` | `int` | `—` | Numeric value supplied by the consuming application. |
| `ManagerId` | `string?` | `—` | Text data supplied by the consuming application. |
| `Email` | `string` | `—` | Text data supplied by the consuming application. |
| `Phone` | `string?` | `—` | Text data supplied by the consuming application. |
| `Pronouns` | `string?` | `—` | Text data supplied by the consuming application. |
| `Started` | `string` | `—` | Text data supplied by the consuming application. |
| `About` | `string?` | `—` | Text data supplied by the consuming application. |
| `Skills` | `IReadOnlyList<string>` | `—` | Collection data supplied by the consuming application. |
| `GitHub` | `string?` | `—` | Text data supplied by the consuming application. |
| `LinkedIn` | `string?` | `—` | Text data supplied by the consuming application. |
| `StatusKind` | `string?` | `—` | Text data supplied by the consuming application. |
| `StatusDetail` | `string?` | `—` | Text data supplied by the consuming application. |

### `TeamDirectoryTimeOff` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Stable identifier for the model instance. |
| `PersonId` | `string` | `—` | Text data supplied by the consuming application. |
| `Kind` | `string` | `—` | Text data supplied by the consuming application. |
| `From` | `string` | `—` | Text data supplied by the consuming application. |
| `To` | `string` | `—` | Text data supplied by the consuming application. |
| `Days` | `int` | `—` | Numeric value supplied by the consuming application. |
| `Status` | `string` | `—` | Text data supplied by the consuming application. |
| `Note` | `string?` | `—` | Text data supplied by the consuming application. |

## Related

- [CRM contacts](/arc/crm-contacts): A full CRM screen with a dense people table, saved views, status and owner filters, sortable and resizable columns, bulk actions, a side record panel with timeline, deals and notes, plus Companies, Deals and Tasks pages.

## Source

- `src/AwA.Arc.Blocks.Screens.Commerce/Screens/PeopleCustomers/TeamDirectory.cs`
- NuGet package: `AwAUI.Arc.Blocks.Screens`
