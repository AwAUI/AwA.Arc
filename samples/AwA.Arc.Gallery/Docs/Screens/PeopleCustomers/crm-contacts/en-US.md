---
title: "CRM contacts"
summary: "A full CRM screen with a dense people table, saved views, status and owner filters, sortable and resizable columns, bulk actions, a side record panel with timeline, deals and notes, plus Companies, Deals and Tasks pages."
---

<Demo name="CRM contacts" />

## When to use

`CrmContacts` is a full-page Vela CRM workspace centered on a dense, interactive contacts table paired with a resizable right-side record panel and three live companion pages (`Companies`, `Deals`, and `Tasks`) derived from the same contact records. It supports saved views (`All`, `My contacts`, `Favorites`, `Going cold`), Status and Owner dropdowns, column visibility and drag-resizing, multi-row bulk actions with undo, inline deal stage progression, and follow-up task tracking.

- **B2B sales and customer relationship apps**: browse contacts, filter cold leads (`Going cold` relative to `Today`), check multiple rows for bulk status/owner updates or CSV copy, and delete records with an Undo toast.
- **Record inspection without losing table context**: view and edit a person's status, owner, day-grouped activity timeline, interactive deal pipeline stages (`Stages`), and team notes in the docked `376 px` (resizable `300`–`540 px`) side panel—or slide-over sheet below `1080 px`.
- **Cross-entity CRM navigation**: switch seamlessly to `Companies` (grouped account rollups), `Deals` (monthly `MonthlyTarget` progress and pipeline totals), and `Tasks` (overdue and upcoming follow-ups) with zero root rebuilds.

## When not to use

- **Internal employee lookup, org charts, and time-off approvals**: use [Team directory](/arc/team-directory) for coworker profiles, office clocks, and manager reporting trees.
- **Generic multi-purpose spreadsheet or pivot reporting**: use [Data grid](/arc/data-grid) or [Table](/arc/table) when you do not need CRM timelines, deal stages, or contact record drawers.
- **Editing a single standalone record form**: use [Record editor](/arc/record-editor) inside a simpler page layout.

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

<CrmContacts Workspace="Vela"
             Title="People"
             CurrentUser="Ryan Sullivan"
             CurrentUserEmail="ryan@vela.so"
             DefaultView="all"
             DefaultPage="people" />
```

### C#

```csharp
using System;
using AwA.Arc.Blocks;

var crm = new CrmContacts
{
    Workspace = "Vela",
    CurrentUser = "Ryan Sullivan",
    Currency = "USD",
    MonthlyTarget = 250000m,
    OnSelectedChange = id => Console.WriteLine($"Selected contact: {id}"),
    OnContactsChange = contacts => Console.WriteLine($"Total contacts: {contacts.Count}"),
};
```

### Anatomy and states

1. **Workspace sidebar & follow-ups widget**: Navigates between `People`, `Companies`, `Deals`, and `Tasks`, lists saved views, surfaces overdue/upcoming follow-up tasks (`DefaultTasks`), and renders the signed-in account footer (`CurrentUser`, `CurrentUserEmail`).
2. **Header & saved-view toolbar**: Hosts live search (`⌘K`), saved-view tabs (`All`, `My contacts`, `Favorites`, `Going cold`), Status and Owner filter menus, column visibility toggles, and `+ Add person` modal trigger. When `CheckedIds` is non-empty, the toolbar crossfades into a bulk action bar (`Bulk status`, `Bulk owner`, `Copy CSV`, `Delete` with Undo).
3. **Dense sortable & resizable People grid**: Supports click-to-sort columns (`Person`, `Company`, `Status`, `Owner`, `Pipeline`, `Last contact`, `Source`), pointer drag-resizing on column borders, row checkboxes, and keyboard row stepping.
4. **Edge-resizable right record panel**: Docked beside the table on wide containers (`>= 1080 px`, resizable between `300 px` and `540 px`) or rendered as a slide-over sheet on narrower screens. Includes `Overview`, `Timeline`, `Deals`, and `Notes` tabs, one-click email copy, and interactive pipeline stage advancement.
5. **Companies, Deals, and Tasks pages**: Automatically aggregate `EffectiveContacts` and `_tasks` into account summaries, closed-won progress against `MonthlyTarget`, and interactive follow-up checkboxes (`OnTasksChange`).

### Design tokens

Tokens referenced by this screen and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- Saved-view tab indicators glide cleanly across `All`, `My contacts`, `Favorites`, and `Going cold`, while the toolbar crossfades smoothly into the bulk-selection bar when rows are checked, and Deals KPI counters roll toward updated totals.
- Honors `ArcThemeManager.MotionLevel` (or the local `MotionLevel` override): **Full** animates tab glides, crossfades, drawers, and rolling counters, **Reduced** replaces spatial motion with quick fades, and **Off** snaps immediately.

## Accessibility and keyboard

- **Roles and live announcements**: Announces page changes, saved view switches, applied/cleared filters, bulk actions, copied emails/CSV, and undo events through a polite `status` live region (`aria-live="polite"`, `aria-atomic="true"`).
- **Focus restoration**: Closing toolbar or record dropdown menus restores focus cleanly to the originating trigger button.

### Keyboard interaction

| Key | Action |
| --- | --- |
| `Cmd+K` / `Ctrl+K` | Focuses the contact search field from anywhere in the workspace. |
| `ArrowDown` / `J` | Moves row selection to the next contact in the People grid. |
| `ArrowUp` / `K` | Moves row selection to the previous contact in the People grid. |
| `Home` / `End` | Jumps row selection to the first or last visible contact. |
| `Enter` | Opens the selected contact in the slide-over record sheet on narrow viewports. |
| `Escape` | Closes the Add Person modal, dismisses open filter/record menus, clears search text, or closes the record sheet. |

## API reference

Public properties and callbacks on `CrmContacts`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Title` | `string` | `"People"` | Title of the People page and its primary sidebar navigation item. |
| `Workspace` | `string` | `"Vela"` | Workspace name displayed in the sidebar and breadcrumbs. |
| `CurrentUser` | `string` | `"Ryan Sullivan"` | Signed-in user name (author of logged notes/calls and owner filter for `My contacts`). |
| `CurrentUserEmail` | `string` | `"ryan@vela.so"` | Email address rendered on the second line of the sidebar account footer. |
| `DefaultPage` | `string` | `"people"` | Initial active page (`"people"`, `"companies"`, `"deals"`, or `"tasks"`). |
| `DefaultView` | `string` | `"all"` | Initial saved view (`"all"`, `"mine"`, `"starred"`, or `"cold"`). |
| `DefaultSelectedId` | `string?` | `null` | Initial selected contact ID when uncontrolled (defaults to the first contact). |
| `SelectedId` | `string?` | `null` | Controlled ID of the contact displayed in the right record panel. |
| `Today` | `string` | `"2026-11-12"` | ISO date (`yyyy-MM-dd`) used to evaluate `Going cold` and overdue tasks. |
| `Currency` | `string` | `"USD"` | ISO currency code used for deal amounts and pipeline totals. |
| `Locale` | `string` | `"en-US"` | Locale identifier used for numeric and currency formatting. |
| `MonthlyTarget` | `decimal` | `250000` | Monthly closed-won revenue target shown on the `Deals` page. |
| `Contacts` | `IReadOnlyList<CrmContact>?` | `null` | Controlled contact collection; pair with `OnContactsChange`. |
| `DefaultContacts` | `IReadOnlyList<CrmContact>?` | `null` | Initial uncontrolled contact list (defaults to Vela sample contacts). |
| `DefaultTasks` | `IReadOnlyList<CrmTask>?` | `null` | Initial follow-up tasks shown in the sidebar widget and `Tasks` page. |
| `Owners` | `IReadOnlyList<CrmOwner>?` | `null` | Available account owners for filter menus, reassignment, and avatars. |
| `Stages` | `IReadOnlyList<string>` | `4 items` | Ordered deal pipeline stage names; the final stage counts as closed-won. |
| `MotionLevel` | `ArcMotionLevel?` | `null` | Optional local motion level override. |
| `OnContactsChange` | `Action<IReadOnlyList<CrmContact>>?` | `null` | Invoked with the updated contact list after any mutation. |
| `OnSelectedChange` | `Action<string>?` | `null` | Invoked when the active contact selection changes. |
| `OnTasksChange` | `Action<IReadOnlyList<CrmTask>>?` | `null` | Invoked when a follow-up task is added or toggled done/undone. |
| `OnReady` | `Action<CrmContacts>?` | `null` | Invoked once on mount for programmatic inspection or integration. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the outer root element. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `ActivePage` | `string` | `not extracted` | Read-only active workspace page (`"people"`, `"companies"`, `"deals"`, or `"tasks"`). |
| `ActiveRecordTab` | `string` | `not extracted` | Read-only active tab inside the right record panel (`"overview"`, `"timeline"`, `"deals"`, or `"notes"`). |
| `ActiveView` | `string` | `not extracted` | Read-only active saved view (`"all"`, `"mine"`, `"starred"`, or `"cold"`). |
| `CheckedIds` | `IReadOnlyCollection<string>` | `not extracted` | Read-only set of contact IDs currently checked for bulk actions. |
| `CurrentContacts` | `IReadOnlyList<CrmContact>` | `not extracted` | Read-only resolved list of contacts currently active in the workspace. |
| `CurrentSelectedId` | `string?` | `not extracted` | Read-only ID of the contact currently displayed in the record panel. |
| `CurrentTasks` | `IReadOnlyList<CrmTask>` | `not extracted` | Read-only current list of follow-up tasks. |
| `LastCopiedCsv` | `string?` | `not extracted` | Read-only CSV string copied by the most recent bulk CSV export, or `null`. |
| `LastCopiedEmail` | `string?` | `not extracted` | Read-only email address most recently copied from a record panel, or `null`. |
| `NarrowSidebarOpen` | `bool` | `not extracted` | Read-only flag indicating whether the compact sidebar overlay is open. |
| `NewPersonModalOpen` | `bool` | `not extracted` | Read-only flag indicating whether the `+ Add person` modal is open. |
| `OwnerFilter` | `string` | `not extracted` | Read-only active owner filter (`"all"` or owner name). |
| `RecordPanelWidth` | `int` | `not extracted` | Read-only current width in pixels (`300`–`540`) of the docked record panel. |
| `RecordSheetOpen` | `bool` | `not extracted` | Read-only flag indicating whether the narrow-viewport record sheet is open. |
| `SearchQuery` | `string` | `not extracted` | Read-only live search filter text. |
| `SortDir` | `int` | `not extracted` | Read-only sort direction (`1` ascending, `-1` descending). |
| `SortKey` | `string` | `not extracted` | Read-only active table sort column key. |
| `StatusFilter` | `string` | `not extracted` | Read-only active contact status filter (`"all"` or status tag). |
| `ToastText` | `string?` | `not extracted` | Read-only active toast notification message, or `null`. |

## Supporting types

### `ArcMotionLevel` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Full` | `0` | Full spring physics and transitions. |
| `Reduced` | `1` | Reduced motion: quick fades, no scale/stretch springs. |
| `Off` | `2` | Disables motion and applies all visual updates immediately. |

### `CrmActivity` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Stable unique identifier for the timeline activity item. |
| `Kind` | `string` | `—` | Activity category (for example `"note"`, `"call"`, `"email"`, or `"deal"`). |
| `Title` | `string` | `—` | Short headline displayed on the timeline row. |
| `At` | `string` | `—` | Human-readable time label (for example `"2:15 PM"`). |
| `Body` | `string?` | `null` | Optional detailed note or call summary body. |
| `Author` | `string?` | `null` | Optional name of the team member who logged the activity. |
| `Date` | `string?` | `null` | Optional ISO date string used to group activities by day. |
| `Via` | `string?` | `null` | Optional channel or source detail (for example `"Email"` or `"Zoom"`). |

### `CrmContact` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Stable unique identifier for the contact record. |
| `Name` | `string` | `—` | Contact full name displayed in the grid and record header. |
| `Role` | `string` | `—` | Contact job title or role. |
| `Company` | `string` | `—` | Company or account name used for table display and `Companies` aggregation. |
| `Email` | `string` | `—` | Contact email address with one-click copy support. |
| `Phone` | `string` | `—` | Contact phone number. |
| `Location` | `string` | `—` | Contact city or region. |
| `Owner` | `string` | `—` | Assigned account owner matching an entry in `Owners`. |
| `Tag` | `string` | `—` | Lifecycle status tag (for example `"Lead"`, `"Active"`, or `"Prospect"`). |
| `LastContact` | `string` | `—` | Formatted relative or short date of the most recent interaction. |
| `Deals` | `IReadOnlyList<CrmDeal>` | `—` | Associated sales deals tracked in the `Deals` tab and `Deals` page. |
| `Activity` | `IReadOnlyList<CrmActivity>` | `—` | Chronological activity items rendered in the `Timeline` and `Notes` tabs. |
| `Avatar` | `string?` | `null` | Optional avatar image URL or identifier. |
| `LastContactAt` | `string?` | `null` | Optional ISO date (`yyyy-MM-dd`) used for accurate sorting and `Going cold` evaluation. |
| `Starred` | `bool` | `false` | Whether the contact is favorited (`Favorites` saved view). |
| `Brand` | `string?` | `null` | Optional company brand mark key. |
| `Domain` | `string?` | `null` | Optional company web domain displayed on the `Companies` page. |
| `Source` | `string?` | `null` | Optional acquisition channel (for example `"Inbound web"` or `"Referral"`). |

### `CrmDeal` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Stable unique identifier for the deal. |
| `Name` | `string` | `—` | Deal title displayed in the record panel and `Deals` page. |
| `Amount` | `decimal` | `—` | Monetary value of the deal formatted with `Currency`. |
| `Stage` | `int` | `—` | Zero-based index into `CrmContacts.Stages`. |
| `CloseDate` | `string?` | `null` | Optional target or actual close date label. |

### `CrmOwner` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Name` | `string` | `—` | Account owner's display name. |
| `Avatar` | `string?` | `null` | Optional avatar image URL or initials token. |

### `CrmTask` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Stable unique identifier for the follow-up task. |
| `Title` | `string` | `—` | Task description shown in the sidebar Follow ups widget and `Tasks` page. |
| `ContactId` | `string` | `—` | Identifier referencing the associated `CrmContact`. |
| `Due` | `string` | `—` | ISO due date (`yyyy-MM-dd`) evaluated against `Today` for overdue highlighting. |
| `Done` | `bool` | `false` | Completion state toggled via the task checkbox. |

## Related

- [Team directory](/arc/team-directory): Company people directory with org chart drag-reparenting and time-off approvals.
- [Data grid](/arc/data-grid): General-purpose virtualized table and grid primitive.
- [Record editor](/arc/record-editor): Focused single-record editing block.
- [Table](/arc/table): Lightweight data table primitive.

## Source

- `src/AwA.Arc.Blocks.Screens.Commerce/Screens/PeopleCustomers/CrmContacts.cs`
- NuGet package: `AwAUI.Arc.Blocks.Screens`
