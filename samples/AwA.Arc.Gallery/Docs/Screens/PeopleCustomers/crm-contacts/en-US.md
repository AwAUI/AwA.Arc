---
title: "CRM contacts"
summary: "A full CRM screen with a dense people table, saved views, status and owner filters, sortable and resizable columns, bulk actions, a side record panel with timeline, deals and notes, plus Companies, Deals and Tasks pages."
---

<Demo name="CRM contacts" />

## When to use

`CrmContacts` — A full CRM screen with a dense people table, saved views, status and owner filters, sortable and resizable columns, bulk actions, a side record panel with timeline, deals and notes, plus Companies, Deals and Tasks pages.

- Use when you need a full CRM screen with a dense people table, saved views, status and owner filters, sortable and resizable columns, bulk actions, a side record panel with timeline, deals and notes, plus Companies, Deals and Tasks pages.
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

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- Full-page Vela CRM Contacts screen (1:1 port of official `uiarc.dev/components/screens/crm-contacts`): Dense people table with saved views (All / My contacts / Favorites / Going cold) and gliding morph underline, Status & Owner filters, column visibility menu, sortable & resizable columns, row checkboxes with same-slot crossfading bulk action bar (bulk status, bulk owner, copy CSV, delete with undo), right-side edge-resizable person record panel (docked at >= 1080px, slide-over sheet below 1080px) with quick actions, editable Status & Owner, day-grouped timeline, interactive deal stage tracks, and note composer; plus live Companies, Deals (with monthly target progress & rolling counters), and Tasks pages all built from the same records, full keyboard navigation, responsive sheets, light/dark themes, and reduced/off motion support.
- Honors `ArcThemeManager.MotionLevel`: **Full** plays spring/transition motion, **Reduced** falls back to short crossfades without spatial movement, and **Off** snaps immediately.

## Accessibility and keyboard

- Full-page Vela CRM Contacts screen (1:1 port of official `uiarc.dev/components/screens/crm-contacts`): Dense people table with saved views (All / My contacts / Favorites / Going cold) and gliding morph underline, Status & Owner filters, column visibility menu, sortable & resizable columns, row checkboxes with same-slot crossfading bulk action bar (bulk status, bulk owner, copy CSV, delete with undo), right-side edge-resizable person record panel (docked at >= 1080px, slide-over sheet below 1080px) with quick actions, editable Status & Owner, day-grouped timeline, interactive deal stage tracks, and note composer; plus live Companies, Deals (with monthly target progress & rolling counters), and Tasks pages all built from the same records, full keyboard navigation, responsive sheets, light/dark themes, and reduced/off motion support.
- **Semantic roles**: `status`.
- **ARIA attributes**: `aria-atomic`, `aria-live`.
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

- **Responsive**: Full-page Vela CRM Contacts screen (1:1 port of official `uiarc.dev/components/screens/crm-contacts`): Dense people table with saved views (All / My contacts / Favorites / Going cold) and gliding morph underline, Status & Owner filters, column visibility menu, sortable & resizable columns, row checkboxes with same-slot crossfading bulk action bar (bulk status, bulk owner, copy CSV, delete with undo), right-side edge-resizable person record panel (docked at >= 1080px, slide-over sheet below 1080px) with quick actions, editable Status & Owner, day-grouped timeline, interactive deal stage tracks, and note composer; plus live Companies, Deals (with monthly target progress & rolling counters), and Tasks pages all built from the same records, full keyboard navigation, responsive sheets, light/dark themes, and reduced/off motion support.

## API reference

Public properties and callbacks on `CrmContacts`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Currency` | `string` | `"USD"` | ISO currency code for deal amounts and totals (default `"USD"`). |
| `CurrentUser` | `string` | `"Ryan Sullivan"` | Signed-in user (author of calls/notes, owner for My contacts, sidebar footer). |
| `CurrentUserEmail` | `string` | `"ryan@vela.so"` | Email address shown on the second line of the sidebar account footer. |
| `DefaultPage` | `string` | `"people"` | Initial page (`"people"`, `"companies"`, `"deals"`, or `"tasks"`). |
| `DefaultSelectedId` | `string?` | `null` | Initial selected contact ID when uncontrolled (defaults to the first contact). |
| `DefaultView` | `string` | `"all"` | Initial saved view (`"all"`, `"mine"`, `"starred"`, or `"cold"`). |
| `Locale` | `string` | `"en-US"` | Locale used for number formatting (default `"en-US"`). |
| `MonthlyTarget` | `decimal` | `250000` | Monthly closed-won target displayed on the Deals page. |
| `MotionLevel` | `ArcMotionLevel?` | `null` | Optional local motion level override (defaults to ArcThemeManager). |
| `SelectedId` | `string?` | `null` | Controlled ID of the selected contact displayed in the record panel. |
| `Title` | `string` | `"People"` | Title of the People page and its primary sidebar navigation item. |
| `Today` | `string` | `"2026-11-12"` | ISO day (`yyyy-MM-dd`) from which relative dates, Going cold, and overdue tasks are computed. |
| `Workspace` | `string` | `"Vela"` | Workspace name displayed in the sidebar and breadcrumbs. |
| `Contacts` | `IReadOnlyList<CrmContact>?` | `null` | Controlled contacts list. Pair with OnContactsChange. |
| `DefaultContacts` | `IReadOnlyList<CrmContact>?` | `null` | Initial contacts when uncontrolled (defaults to Vela sample contacts). |
| `DefaultTasks` | `IReadOnlyList<CrmTask>?` | `null` | Initial follow-up tasks shown on the Tasks page and sidebar Follow ups widget. |
| `Owners` | `IReadOnlyList<CrmOwner>?` | `null` | Available account owners for filters, menus, and avatars. |
| `Stages` | `IReadOnlyList<string>` | `4 items` | Deal pipeline stages in order. The last stage counts as closed won. |
| `OnContactsChange` | `Action<IReadOnlyList<CrmContact>>?` | `null` | Called with the full updated list after any contact mutation. |
| `OnReady` | `Action<CrmContacts>?` | `null` | Invoked once on mount for programmatic inspection or integration. |
| `OnSelectedChange` | `Action<string>?` | `null` | Called when the selected person changes. |
| `OnTasksChange` | `Action<IReadOnlyList<CrmTask>>?` | `null` | Called whenever a follow-up task is added or toggled done/undone. |
| `Class` | `string?` | `null` | Additional CSS classes merged onto the outer root element. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `ActivePage` | `string` | `not extracted` | Read-only active page state exposed by the component. |
| `ActiveRecordTab` | `string` | `not extracted` | Read-only active record tab state exposed by the component. |
| `ActiveView` | `string` | `not extracted` | Read-only active view state exposed by the component. |
| `CheckedIds` | `IReadOnlyCollection<string>` | `not extracted` | Read-only checked ids state exposed by the component. |
| `CurrentContacts` | `IReadOnlyList<CrmContact>` | `not extracted` | Read-only current contacts state exposed by the component. |
| `CurrentSelectedId` | `string?` | `not extracted` | Read-only current selected id state exposed by the component. |
| `CurrentTasks` | `IReadOnlyList<CrmTask>` | `not extracted` | Read-only current tasks state exposed by the component. |
| `LastCopiedCsv` | `string?` | `not extracted` | Read-only last copied csv state exposed by the component. |
| `LastCopiedEmail` | `string?` | `not extracted` | Read-only last copied email state exposed by the component. |
| `NarrowSidebarOpen` | `bool` | `not extracted` | Read-only narrow sidebar open state exposed by the component. |
| `NewPersonModalOpen` | `bool` | `not extracted` | Read-only new person modal open state exposed by the component. |
| `OwnerFilter` | `string` | `not extracted` | Read-only owner filter state exposed by the component. |
| `RecordPanelWidth` | `int` | `not extracted` | Read-only record panel width state exposed by the component. |
| `RecordSheetOpen` | `bool` | `not extracted` | Read-only record sheet open state exposed by the component. |
| `SearchQuery` | `string` | `not extracted` | Read-only search query state exposed by the component. |
| `SortDir` | `int` | `not extracted` | Read-only sort dir state exposed by the component. |
| `SortKey` | `string` | `not extracted` | Read-only sort key state exposed by the component. |
| `StatusFilter` | `string` | `not extracted` | Read-only status filter state exposed by the component. |
| `ToastText` | `string?` | `not extracted` | Read-only toast text state exposed by the component. |

## Supporting types

### `ArcMotionLevel` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Full` | `0` | Full spring physics and transitions. |
| `Reduced` | `1` | Reduced motion: quick fades, no scale/stretch springs. |
| `Off` | `2` |  |

### `CrmActivity` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Stable identifier for the model instance. |
| `Kind` | `string` | `—` | Text data supplied by the consuming application. |
| `Title` | `string` | `—` | Display title shown in the UI. |
| `At` | `string` | `—` | Text data supplied by the consuming application. |
| `Body` | `string?` | `—` | Text data supplied by the consuming application. |
| `Author` | `string?` | `—` | Text data supplied by the consuming application. |
| `Date` | `string?` | `—` | Text data supplied by the consuming application. |
| `Via` | `string?` | `—` | Text data supplied by the consuming application. |

### `CrmContact` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Stable identifier for the model instance. |
| `Name` | `string` | `—` | Display or lookup name for the model instance. |
| `Role` | `string` | `—` | Text data supplied by the consuming application. |
| `Company` | `string` | `—` | Text data supplied by the consuming application. |
| `Email` | `string` | `—` | Text data supplied by the consuming application. |
| `Phone` | `string` | `—` | Text data supplied by the consuming application. |
| `Location` | `string` | `—` | Text data supplied by the consuming application. |
| `Owner` | `string` | `—` | Text data supplied by the consuming application. |
| `Tag` | `string` | `—` | Text data supplied by the consuming application. |
| `LastContact` | `string` | `—` | Text data supplied by the consuming application. |
| `Deals` | `IReadOnlyList<CrmDeal>` | `—` | Collection data supplied by the consuming application. |
| `Activity` | `IReadOnlyList<CrmActivity>` | `—` | Collection data supplied by the consuming application. |
| `Avatar` | `string?` | `—` | Text data supplied by the consuming application. |
| `LastContactAt` | `string?` | `—` | Text data supplied by the consuming application. |
| `Starred` | `bool` | `—` | Boolean state or feature flag supplied by the consuming application. |
| `Brand` | `string?` | `—` | Text data supplied by the consuming application. |
| `Domain` | `string?` | `—` | Text data supplied by the consuming application. |
| `Source` | `string?` | `—` | Text data supplied by the consuming application. |

### `CrmDeal` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Stable identifier for the model instance. |
| `Name` | `string` | `—` | Display or lookup name for the model instance. |
| `Amount` | `decimal` | `—` | Numeric value supplied by the consuming application. |
| `Stage` | `int` | `—` | Numeric value supplied by the consuming application. |
| `CloseDate` | `string?` | `—` | Text data supplied by the consuming application. |

### `CrmOwner` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Name` | `string` | `—` | Display or lookup name for the model instance. |
| `Avatar` | `string?` | `—` | Text data supplied by the consuming application. |

### `CrmTask` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Stable identifier for the model instance. |
| `Title` | `string` | `—` | Display title shown in the UI. |
| `ContactId` | `string` | `—` | Text data supplied by the consuming application. |
| `Due` | `string` | `—` | Text data supplied by the consuming application. |
| `Done` | `bool` | `—` | Boolean state or feature flag supplied by the consuming application. |

## Related

- [Team directory](/arc/team-directory): A company directory with search, team filters and the picked person's profile beside the list, from bio and status to an email address to copy.

## Source

- `src/AwA.Arc.Blocks.Screens.Commerce/Screens/PeopleCustomers/CrmContacts.cs`
- NuGet package: `AwAUI.Arc.Blocks.Screens`
