---
title: "Booking pill"
summary: "Compact interactive reservation pill with slot confirmation."
---

<Demo name="BookingPill" />

## When to use

`BookingPill` — Compact interactive reservation pill with slot confirmation.

- Use when you need compact interactive reservation pill with slot confirmation.
- **Signature brand interactions**: add tactile glass, dock magnification, physics particles, or kinetic surfaces sparingly to hero flows.
- **High-craft product showcases**: elevate marketing pages, onboarding moments, or interactive explorers without breaking dark/light tokens.

## When not to use

- Do not choose this only for visual novelty when a simpler sibling primitive or block satisfies the same user intent.

## Usage

Install `AwAUI.Arc.Special` and make sure Arc theme tokens and controls are registered once during application startup:

```bash
dotnet add package AwAUI.Arc.Special
```

```csharp
ArcTheme.Register();
AwA.Arc.Special.ArcSpecialVisualsControls.Register();
// On your UIRoot mount:
ArcTheme.Attach(root);
```

## Anatomy and states

`BookingPill` renders custom geometry through AwAUI's retained drawing surface (`DrawingSurface` / `PaintSurface`), updating automatically when theme tokens or DPI change.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- Opening a segment widens it by OpenGrow (30%) on coupled Morph springs, glides a raised chip beneath it, fades adjacent dividers, springs the search button wide to reveal its label, and opens a 340px floating picker below (filterable places, custom-rendered DrawingSurface calendar with live stay preview band, or guest steppers with rolling odometer counters).
- All spring, hover, glide, crossfade, and odometer animations run on DrawingSurface + imperative SetStyleOverride with zero per-frame DOM rebuilds.
- Honors `ArcThemeManager.MotionLevel`: **Full** plays spring/transition motion, **Reduced** falls back to short crossfades without spatial movement, and **Off** snaps immediately.
- Drives time-based animations through AwAUI's `UIClock` so timing stays deterministic across desktop, headless tests, and browser frames.

## Accessibility and keyboard

- **ARIA attributes**: `aria-expanded`, `aria-hidden`.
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
| `PageDown` | Moves selection or viewport forward by one page. |
| `PageUp` | Moves selection or viewport backward by one page. |

## Responsive and performance notes

- **Responsive**: All spring, hover, glide, crossfade, and odometer animations run on DrawingSurface + imperative SetStyleOverride with zero per-frame DOM rebuilds.
- **Performance**: Opening a segment widens it by OpenGrow (30%) on coupled Morph springs, glides a raised chip beneath it, fades adjacent dividers, springs the search button wide to reveal its label, and opens a 340px floating picker below (filterable places, custom-rendered DrawingSurface calendar with live stay preview band, or guest steppers with rolling odometer counters).

## API reference

Public properties and callbacks on `BookingPill`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Adults` | `int?` | `null` | Optional controlled or initial adults count (default 0). |
| `AdultsDetail` | `string` | `"Ages 13 or above"` | Subtitle of the adults stepper row (default "Ages 13 or above"). |
| `AdultsText` | `string` | `"Adults"` | Title of the adults stepper row (default "Adults"). |
| `AllowPastDates` | `bool` | `false` | When true and MinDate is null, allows picking dates before today (default false). |
| `AnyDatesText` | `string` | `"Add dates"` | Value of the dates segment when no dates are picked (default "Add dates"). |
| `AnyGuestsText` | `string` | `"Add guests"` | Value of the guests segment when there are no guests (default "Add guests"). |
| `AnyPlaceText` | `string` | `"Anywhere"` | Value of the place segment when no place is picked (default "Anywhere"). |
| `CheckIn` | `DateOnly?` | `null` | Optional controlled or initial check-in date. |
| `CheckInText` | `string` | `"check-in"` | Accessible suffix for check-in day (default "check-in"). |
| `CheckOut` | `DateOnly?` | `null` | Optional controlled or initial check-out date. |
| `CheckOutText` | `string` | `"check-out"` | Accessible suffix for check-out day (default "check-out"). |
| `ChildrenDetail` | `string` | `"Ages 2 to 12"` | Subtitle of the children stepper row (default "Ages 2 to 12"). |
| `ChildrenText` | `string` | `"Children"` | Title of the children stepper row (default "Children"). |
| `ClearDatesText` | `string` | `"Clear"` | Text of the clear dates button (default "Clear"). |
| `CultureName` | `string` | `"en-US"` | Culture name for month names, weekday initials, and date summaries (default `en-US`). |
| `DatesLabel` | `string` | `"When"` | Label for the dates segment (default "When"). |
| `DayCellSize` | `double` | `40` | Height of one day row in the calendar grid in logical pixels (default 40). |
| `DecreaseText` | `string` | `"Decrease"` | Accessible prefix for minus buttons (default "Decrease"). |
| `GuestFormat` | `string` | `"{0} guest"` | Singular guest format (default "{0} guest"). |
| `GuestsFormat` | `string` | `"{0} guests"` | Plural guest format (default "{0} guests"). |
| `GuestsLabel` | `string` | `"Who"` | Label for the guests segment (default "Who"). |
| `IncreaseText` | `string` | `"Increase"` | Accessible prefix for plus buttons (default "Increase"). |
| `InfantFormat` | `string` | `"{0} infant"` | Singular infant format (default "{0} infant"). |
| `Infants` | `int?` | `null` | Optional controlled or initial infants count (default 0). |
| `InfantsDetail` | `string` | `"Under 2"` | Subtitle of the infants stepper row (default "Under 2"). |
| `InfantsFormat` | `string` | `"{0} infants"` | Plural infant format (default "{0} infants"). |
| `InfantsText` | `string` | `"Infants"` | Title of the infants stepper row (default "Infants"). |
| `MaxGuests` | `int` | `16` | Maximum combined adults and children (default 16). |
| `MaxInfants` | `int` | `5` | Maximum infants (default 5; infants do not count toward MaxGuests). |
| `MinDate` | `DateOnly?` | `null` | Earliest selectable date; defaults to today unless AllowPastDates is true. |
| `MotionLevelOverride` | `ArcMotionLevel?` | `null` | Optional motion level override (defaults to MotionLevel). |
| `NextMonthText` | `string` | `"Next month"` | Accessible name of the next month button (default "Next month"). |
| `NightFormat` | `string` | `"{0} night"` | Singular night format (default "{0} night"). |
| `NightsFormat` | `string` | `"{0} nights"` | Plural night format (default "{0} nights"). |
| `NoPlacesText` | `string` | `"No places match"` | Shown when no place matches the search query (default "No places match"). |
| `OpenGrow` | `double` | `0.3` | How much wider the open segment grows as a share of an even split (default 0.3). |
| `OpenPart` | `BookingPillPart?` | `null` | Optional controlled or initial open segment. |
| `PanelWidth` | `double` | `340` | Width of the floating picker panel in logical pixels (default 340). |
| `PickCheckInText` | `string` | `"Pick the first night"` | Stay guidance line while picking check-in (default "Pick the first night"). |
| `PickCheckOutText` | `string` | `"Pick the day you leave"` | Stay guidance line while picking check-out (default "Pick the day you leave"). |
| `Place` | `string?` | `null` | Optional controlled or initial destination name. |
| `PlaceLabel` | `string` | `"Where"` | Label for the place segment (default "Where"). |
| `PlaceSearchPlaceholder` | `string` | `"Search places"` | Placeholder of the search box in the place picker (default "Search places"). |
| `PreviousMonthText` | `string` | `"Previous month"` | Accessible name of the previous month button (default "Previous month"). |
| `SearchText` | `string` | `"Search"` | Label for the expanded search action button (default "Search"). |
| `Places` | `IReadOnlyList<BookingPlace>?` | `null` | Destinations offered in the Where picker; defaults to six official cities. |
| `OnDatesChanged` | `Action<DateOnly?, DateOnly?>?` | `null` | Invoked when check-in or check-out dates change. |
| `OnGuestsChanged` | `Action<int, int, int>?` | `null` | Invoked when guest counts change (`adults`, `children`, `infants`). |
| `OnOpenPartChanged` | `Action<BookingPillPart>?` | `null` | Invoked when the active segment opens or closes. |
| `OnPlaceChanged` | `Action<string>?` | `null` | Invoked when the selected place changes. |
| `OnReady` | `Action<BookingPill>?` | `null` | Optional callback invoked on mount with this component instance for imperative control or testing. |
| `OnSearchRequested` | `Action<BookingPillQuery>?` | `null` | Invoked when the user triggers Search. |
| `Children` | `int?` | `null` | Optional controlled or initial children count (default 0). |
| `Class` | `string?` | `null` | Additional Tailwind classes merged onto the root container. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `Announcement` | `string?` | `not extracted` | Read-only announcement state exposed by the component. |
| `CurrentAdults` | `int` | `not extracted` | Read-only current adults state exposed by the component. |
| `CurrentCheckIn` | `DateOnly?` | `not extracted` | Read-only current check in state exposed by the component. |
| `CurrentCheckOut` | `DateOnly?` | `not extracted` | Read-only current check out state exposed by the component. |
| `CurrentChildren` | `int` | `not extracted` | Read-only current children state exposed by the component. |
| `CurrentInfants` | `int` | `not extracted` | Read-only current infants state exposed by the component. |
| `CurrentOpenPart` | `BookingPillPart` | `not extracted` | Read-only current open part state exposed by the component. |
| `CurrentPlace` | `string?` | `not extracted` | Read-only current place state exposed by the component. |
| `CursorDay` | `DateOnly` | `not extracted` | Read-only cursor day state exposed by the component. |
| `DatesSummary` | `string` | `not extracted` | Read-only dates summary state exposed by the component. |
| `DisplayedMonth` | `DateOnly` | `not extracted` | Read-only displayed month state exposed by the component. |
| `GuestsSummary` | `string` | `not extracted` | Read-only guests summary state exposed by the component. |
| `PlaceSummary` | `string` | `not extracted` | Read-only place summary state exposed by the component. |
| `StayLine` | `string` | `not extracted` | Read-only stay line state exposed by the component. |

## Supporting types

### `ArcMotionLevel` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Full` | `0` | Full spring physics and transitions. |
| `Reduced` | `1` | Reduced motion: quick fades, no scale/stretch springs. |
| `Off` | `2` |  |

### `BookingPillPart` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `None` | `0` | No segment is open. |
| `Place` | `1` | Where: the place. |
| `Dates` | `2` | When: the check-in and check-out dates. |
| `Guests` | `3` | Who: the guests. |

### `BookingPillQuery` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Place` | `string?` | `—` | Where: the place. |
| `CheckIn` | `DateOnly?` | `—` | Structured data supplied by the consuming application. |
| `CheckOut` | `DateOnly?` | `—` | Structured data supplied by the consuming application. |
| `Adults` | `int` | `—` | Numeric value supplied by the consuming application. |
| `Children` | `int` | `—` | Numeric value supplied by the consuming application. |
| `Infants` | `int` | `—` | Numeric value supplied by the consuming application. |

### `BookingPlace` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Name` | `string` | `—` | Display or lookup name for the model instance. |
| `Detail` | `string?` | `—` | Text data supplied by the consuming application. |

## Related

- [Activity rings](/arc/activity-rings): Concentric fitness-style multi-ring completion gauges.
- [Date reel](/arc/date-reel): Tactile horizontal scrolling date picker reel.
- [Server rack](/arc/server-rack): Interactive brushed-aluminum infrastructure rack with telescopic slide-out telemetry drawers and power-cycle simulation.
- [Time dial](/arc/time-dial): Rotary circular time dial with radial hand selection.

## Source

- `src/AwA.Arc.Special.Visuals/Data/BookingPill.cs`
- NuGet package: `AwAUI.Arc.Special`
