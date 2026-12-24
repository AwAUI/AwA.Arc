---
title: "Team directory"
summary: "A company directory with search, team filters and the picked person's profile beside the list, from bio and status to an email address to copy."
---

<Demo name="Team directory" />

## When to use

`TeamDirectory` is a full-page Saltmarsh employee directory workspace uniting three live views—**People** (grouped cards or sortable table), **Org chart** (orthogonal reporting tree with pointer drag-and-drop manager reassignment), and **Time off** (4-week calendar timeline and approval queue)—on a single retained 60fps `DrawingSurface`. Selecting any colleague opens a slide-over Member Profile panel featuring a working-hours overlap chart, direct Slack message composer, manager reassignment picker, direct reports navigation, and one-click email copy.

- **Company-wide people and office lookup**: filter colleagues across teams (`Engineering`, `Design`, `Go-to-market`, `Operations`), offices (`Zürich`, `London`, `New York`, `Remote`), and live availability statuses (`Available`, `In a meeting`, `Offline`, `Out of office`, `Starting soon`) alongside live office local-time clocks in the sidebar.
- **Interactive org-chart restructuring**: inspect reporting lines and drag people onto a new manager node (`OnManagerChange`) with cycle protection and an Undo notice.
- **Time-off coordination and onboarding invites**: approve or decline leave requests (`OnTimeOffDecision`) and invite new teammates (`OnInvite`) directly from the directory shell.

## When not to use

- **External sales prospects, deals, and customer timelines**: use [CRM contacts](/arc/crm-contacts) for customer relationship pipelines and account billing follow-ups.
- **Role-based access control and permission matrices**: use [Roles & permissions](/arc/roles-permissions) or [Team members](/arc/team-members) when managing security roles rather than company profiles and reporting trees.
- **Standalone org tree diagram without directory views**: use [Org chart](/arc/org-chart) if you only need the hierarchy diagram.

## Usage

Install `AwAUI.Arc.Blocks.Screens` and register Arc theme tokens and commerce screen styles once during application startup:

```bash
dotnet add package AwAUI.Arc.Blocks.Screens
```

```csharp
ArcTheme.Register();
AwA.Arc.Blocks.ArcBlocksScreensCommerceControls.Register();
// On your UIRoot mount:
ArcTheme.Attach(root);
```

### Declarative `.awaui`

```xml
@using AwA.Arc.Blocks

<TeamDirectory WorkspaceName="Saltmarsh"
               ViewerId="diane-foster"
               DefaultPage="people"
               DefaultView="grid"
               DefaultSelectedId="marcus-johnson" />
```

### C#

```csharp
using System;
using AwA.Arc.Blocks;

var directory = new TeamDirectory
{
    WorkspaceName = "Saltmarsh",
    ViewerId = "diane-foster",
    DefaultPage = "people",
    DefaultProfileOpen = true,
    OnPersonSelect = (id, name, team) => Console.WriteLine($"Selected {name} ({team})"),
    OnManagerChange = (personId, managerId) => Console.WriteLine($"{personId} now reports to {managerId}"),
    OnTimeOffDecision = (reqId, decision) => Console.WriteLine($"Time off {reqId}: {decision}"),
};
```

### Anatomy and states

1. **Workspace sidebar**: Switches between `People`, `Org chart`, and `Time off` (with pending request count), shows live local clocks for each `TeamDirectoryOffice` (clicking filters by office), lists pinned `Favorites`, and includes the viewer's away-mode toggle (`ViewerAway`).
2. **Header, filters & invite popover**: Houses `/` search, Team and Status dropdown filters, `Grid` / `List` segmented switch, Undo notice bar (`NoticeText` / `HasNoticeUndo`), and an `+ Invite` popover (`PendingInvites`).
3. **Retained directory `DrawingSurface`**: Renders grouped People cards (`grid`), a sortable People table (`list` sorting by `name`, `team`, `office`, or `started`), an interactive orthogonal Org Chart tree supporting pointer drag-to-reparent, and the 4-week Time Off approval queue & timeline.
4. **Slide-over Member Profile panel**: Shows availability status, bio, skills, working-hours overlap against `ViewerId`, direct Slack message composer, manager reassignment picker, direct reports quick links, and copyable email/phone details.

### Design tokens

Tokens referenced by this screen and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- Selection highlights (`_selAnimCur`) and availability bar pulses (`_barPulseCur`) animate smoothly on 60fps springs inside the retained `DrawingSurface` and halt the frame loop once settled.
- Honors `ArcThemeManager.MotionLevel` (or the local `MotionLevel` override): **Full** runs selection and drawer springs, **Reduced** replaces spatial motion with quick fades, and **Off** snaps immediately.

## Accessibility and keyboard

- **Roles and live announcements**: Announces page changes, layout switches, team/status filters, person selection, manager updates, invites, and time-off decisions via a polite `status` live region (`aria-live="polite"`, `aria-atomic="true"`).
- **Non-color availability cues**: Availability statuses (`Available`, `In a meeting`, `Offline`, `Out of office`, `Starting soon`) always pair colored indicators with explicit text labels.

### Keyboard interaction

| Key | Action |
| --- | --- |
| `/` | Focuses the directory search input from anywhere in the workspace. |
| `ArrowDown` / `ArrowRight` | Moves focus and selection to the next person on the surface. |
| `ArrowUp` / `ArrowLeft` | Moves focus and selection to the previous person on the surface. |
| `Home` / `End` | Jumps to the first or last visible person in the directory. |
| `Enter` / `Space` | Opens the Member Profile panel for the currently focused person. |
| `Escape` | Closes open header filter menus, the Invite popover, or the Member Profile drawer. |

## API reference

Public properties and callbacks on `TeamDirectory`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Title` | `string` | `"Team directory"` | Accessible screen title preserved for host integration. |
| `WorkspaceName` | `string` | `"Saltmarsh"` | Workspace name displayed in the sidebar and header breadcrumb. |
| `ViewerId` | `string` | `"diane-foster"` | Signed-in viewer ID used for working-hours overlap and away-mode state. |
| `DefaultPage` | `string` | `"people"` | Initial active page (`"people"`, `"org"`, or `"timeoff"`). |
| `DefaultView` | `string` | `"grid"` | Initial People layout mode (`"grid"` or `"list"`). |
| `DefaultSelectedId` | `string` | `"marcus-johnson"` | Initial selected person ID on mount. |
| `DefaultProfileOpen` | `bool` | `false` | Whether the right Member Profile drawer starts open on mount. |
| `MotionLevel` | `ArcMotionLevel?` | `null` | Optional motion level override for testing or local control. |
| `OnPersonSelect` | `Action<string, string, string>?` | `null` | Invoked when a person is selected (`(id, name, team)`). |
| `OnInvite` | `Action<string, string>?` | `null` | Invoked when a new workspace invite is sent (`(email, team)`). |
| `OnManagerChange` | `Action<string, string>?` | `null` | Invoked when a person's manager changes (`(personId, newManagerId)`). |
| `OnTimeOffDecision` | `Action<string, string>?` | `null` | Invoked when a time-off request is approved or declined (`(requestId, decision)`). |
| `OnReady` | `Action<TeamDirectory>?` | `null` | Invoked once when mounted for programmatic control or test inspection. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the outer screen root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `ActivePage` | `string` | `not extracted` | Read-only active page (`"people"`, `"org"`, or `"timeoff"`). |
| `ActiveView` | `string` | `not extracted` | Read-only People layout (`"grid"` or `"list"`). |
| `Favorites` | `IReadOnlyCollection<string>` | `not extracted` | Read-only set of starred colleague IDs pinned in the sidebar. |
| `HasNoticeUndo` | `bool` | `not extracted` | Read-only flag indicating whether the active notice banner offers an Undo action. |
| `InviteOpen` | `bool` | `not extracted` | Read-only flag indicating whether the Invite popover is currently open. |
| `NoticeText` | `string?` | `not extracted` | Read-only active notice banner text, or `null`. |
| `OfficeFilter` | `string` | `not extracted` | Read-only active office filter (`"all"` or office ID). |
| `PendingInvites` | `IReadOnlyList<TeamDirectoryInvite>` | `not extracted` | Read-only list of pending workspace invitations. |
| `People` | `IReadOnlyList<TeamDirectoryPerson>` | `not extracted` | Read-only list of team members in the directory. |
| `ProfileOpen` | `bool` | `not extracted` | Read-only flag indicating whether the Member Profile panel is open. |
| `SearchQuery` | `string` | `not extracted` | Read-only live search filter query. |
| `SelectedPersonId` | `string` | `not extracted` | Read-only ID of the currently selected team member. |
| `SortDir` | `int` | `not extracted` | Read-only sort direction (`1` ascending, `-1` descending) in list view. |
| `SortKey` | `string` | `not extracted` | Read-only sort column key (`"name"`, `"team"`, `"office"`, or `"started"`). |
| `StatusFilter` | `string` | `not extracted` | Read-only active availability status filter (`"any"`, `"available"`, `"meeting"`, `"offline"`, `"out"`, or `"joining"`). |
| `TeamFilter` | `string` | `not extracted` | Read-only active team filter (`"all"` or team name). |
| `TimeOffRequests` | `IReadOnlyList<TeamDirectoryTimeOff>` | `not extracted` | Read-only list of time-off requests rendered on the `Time off` page. |
| `ViewerAway` | `bool` | `not extracted` | Read-only away-mode toggle state for the signed-in viewer. |

## Supporting types

### `ArcMotionLevel` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Full` | `0` | Full spring physics and transitions. |
| `Reduced` | `1` | Reduced motion: quick fades, no scale/stretch springs. |
| `Off` | `2` | Disables motion and applies all visual updates immediately. |

### `TeamDirectoryInvite` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Stable unique identifier for the pending invite. |
| `Email` | `string` | `—` | Invited teammate's email address. |
| `Team` | `string` | `—` | Assigned department/team for the pending invite. |

### `TeamDirectoryPerson` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Stable unique person identifier. |
| `Name` | `string` | `—` | Full display name. |
| `Role` | `string` | `—` | Job title displayed on directory cards, table rows, and profile header. |
| `Team` | `string` | `—` | Department or team name (`"Engineering"`, `"Design"`, `"Go-to-market"`, `"Operations"`). |
| `Office` | `string` | `—` | Office location identifier (`"Zürich"`, `"London"`, `"New York"`, or `"Remote"`). |
| `City` | `string?` | `null` | Optional specific city label for remote or regional members. |
| `UtcOffset` | `int` | `—` | Whole-hour UTC offset used to compute local time and overlap charts. |
| `HoursStart` | `int` | `—` | Local working-day start hour (`0`–`23`). |
| `HoursEnd` | `int` | `—` | Local working-day end hour (`0`–`23`). |
| `ManagerId` | `string?` | `null` | Optional reporting manager's `Id` used to construct the Org Chart tree. |
| `Email` | `string` | `—` | Work email address with copy support in the profile panel. |
| `Phone` | `string?` | `null` | Optional work phone number. |
| `Pronouns` | `string?` | `null` | Optional personal pronouns displayed in the profile header. |
| `Started` | `string` | `—` | Start date label used for tenure display and `started` sorting. |
| `About` | `string?` | `null` | Optional short personal bio displayed in the profile drawer. |
| `Skills` | `IReadOnlyList<string>` | `—` | List of skill or specialty tags displayed on the profile. |
| `GitHub` | `string?` | `null` | Optional GitHub handle displayed on the profile. |
| `LinkedIn` | `string?` | `null` | Optional LinkedIn handle displayed on the profile. |
| `StatusKind` | `string?` | `null` | Optional availability status override (`"available"`, `"meeting"`, `"offline"`, `"out"`, `"joining"`). |
| `StatusDetail` | `string?` | `null` | Optional status detail note (for example meeting or return date). |

### `TeamDirectoryTimeOff` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Stable unique identifier for the time-off entry. |
| `PersonId` | `string` | `—` | Identifier referencing the requesting `TeamDirectoryPerson`. |
| `Kind` | `string` | `—` | Leave category (for example `"Vacation"`, `"Sick"`, or `"Conference"`). |
| `From` | `string` | `—` | Inclusive ISO start date (`yyyy-MM-dd`). |
| `To` | `string` | `—` | Inclusive ISO end date (`yyyy-MM-dd`). |
| `Days` | `int` | `—` | Total number of leave days requested. |
| `Status` | `string` | `—` | Approval state (`"pending"`, `"approved"`, or `"declined"`). |
| `Note` | `string?` | `null` | Optional context note provided with the request. |

## Related

- [CRM contacts](/arc/crm-contacts): External customer/contact table with deals, timelines, and tasks.
- [Org chart](/arc/org-chart): Standalone interactive hierarchy tree diagram.
- [Team members](/arc/team-members): Workspace member management and role assignment table.
- [Roles & permissions](/arc/roles-permissions): Granular permission matrix for workspace roles.

## Source

- `src/AwA.Arc.Blocks.Screens.Commerce/Screens/PeopleCustomers/TeamDirectory.cs`
- NuGet package: `AwAUI.Arc.Blocks.Screens`
