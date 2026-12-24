---
title: "Booking pill"
summary: "A compact 64 px booking bar for place, dates, and guests. Opening a segment widens it on coupled springs while a raised chip glides underneath, the search button expands to reveal its label, and a 340 px picker opens below."
---

<Demo name="BookingPill" />

## When to use

`BookingPill` combines three short booking facets — where, when, and who — with a search trigger inside a single 64 px rounded bar. Clicking or activating a segment widens that segment by `OpenGrow` (30% by default) on coupled springs, glides a raised pill chip underneath it, fades adjacent dividers, widens the search button to reveal `SearchText`, and opens a 340 px floating picker below: a searchable list of destinations, a `DrawingSurface` month calendar with a live stay preview band, or guest steppers with rolling odometer counters. Picking a place advances automatically to dates, and completing check-out advances to guests.

- **Stays and short-term rentals**: apartments, cabins, boutique hotels, or workspaces.
- **Dining and experience reservations**: a venue, a date window, and a party size.
- **Sequential three-facet searches**: any compact search bar where users fill destination, dates, and counts in order.

## When not to use

- **Complex multi-facet filtering**: price sliders, amenities, and property types belong in a filter toolbar or [Drawer](/arc/drawer).
- **Single-keyword search**: a standalone [Search field](/arc/search-field) is lighter and faster.
- **Date selection alone**: use [Date range picker](/arc/date-range-picker) or [Calendar](/arc/calendar) when destination and guest counts are unnecessary.

## Usage

Install `AwAUI.Arc.Special` and register Arc theme tokens and Special Visuals controls once at startup:

```bash
dotnet add package AwAUI.Arc.Special
```

```csharp
ArcTheme.Register();
AwA.Arc.Special.ArcSpecialVisualsControls.Register();
// On your UIRoot mount:
ArcTheme.Attach(root);
```

### Declarative `.awaui`

```xml
@using AwA.Arc.Special

<BookingPill Places="@(new BookingPlace[]
             {
                 new("Lisbon", "Old town by the river"),
                 new("Kyoto", "Temples and quiet lanes"),
                 new("Reykjavik", "Hot springs and long light")
             })"
             PlaceLabel="Where"
             DatesLabel="When"
             GuestsLabel="Who"
             SearchText="Search" />
```

### C#

```csharp
using AwA.Arc.Special;

var pill = new BookingPill
{
    Place = "Lisbon",
    CheckIn = new DateOnly(2026, 6, 12),
    CheckOut = new DateOnly(2026, 6, 16),
    Adults = 2,
    Children = 1,
    CultureName = "en-US",
    OnSearchRequested = query =>
    {
        Console.WriteLine($"{query.Place}: {query.CheckIn} -> {query.CheckOut}, {query.Adults + query.Children} guests");
    },
};
```

### Controlled, prefilled, and localized usage

Every facet (`OpenPart`, `Place`, `CheckIn`, `CheckOut`, `Adults`, `Children`, `Infants`) works either uncontrolled or controlled via its `On*Changed` callbacks (`OnOpenPartChanged`, `OnPlaceChanged`, `OnDatesChanged`, `OnGuestsChanged`). Imperative helpers `Open(BookingPillPart)`, `Close()`, `Search()`, `PickPlace(string)`, `PickDay(DateOnly)`, `ClearDates()`, and `ChangeGuests(int, int)` are also available directly on the component instance (deliverable on mount via `OnReady`).

All labels, placeholders, empty states (`AnyPlaceText`, `AnyDatesText`, `AnyGuestsText`), singular/plural formats (`GuestFormat`, `GuestsFormat`, `NightFormat`, `NightsFormat`), and culture-aware month/weekday formatting (`CultureName`) can be customized, while `MinDate`, `AllowPastDates`, `MaxGuests`, and `MaxInfants` enforce booking bounds.

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- Opening a segment widens it by `OpenGrow` while narrowing siblings on coupled `ArcSpring.Morph` springs, glides the raised surface chip underneath, fades adjacent hairline dividers, and expands the search pill to reveal `SearchText`.
- Switching between pickers smoothly glides the floating panel anchor horizontally and crossfades panel content; guest steppers animate count changes through rolling odometer `DrawingSurface` counters.
- Honors `ArcThemeManager.MotionLevel` (or per-instance `MotionLevelOverride`): **Full** drives all spring widths, chip glides, crossfades, and rolling digits; **Reduced** uses quick opacity fades without spatial travel; **Off** snaps immediately.

| Change | Full | Reduced | Off |
| --- | --- | --- | --- |
| Open a segment | Segment widths and raised chip spring together | Crossfades | Snaps immediately |
| Switch segments | Panel anchor glides and body crossfades | Crossfades | Swaps immediately |
| Search button | Expands smoothly to reveal label | Snaps | Snaps |
| Guest counters | Rolling odometer digits | Snaps | Snaps |

## Accessibility and keyboard

- Each segment renders as a `<button type="button">` with `aria-expanded` and a composite `aria-label` (`"{Label}, {Summary}"`, such as `"Where, Lisbon"`).
- Opening a picker from the keyboard moves focus into its first interactive element (the place search input, the month calendar canvas, or the adults stepper); `Escape` closes the picker and returns focus to the triggering segment.
- Calendar dates, steppers, and segment switches announce changes politely through `Announcement`.

### Keyboard interaction

| Key | Action |
| --- | --- |
| `Tab` / `Shift+Tab` | Moves between segments, the Search button, and controls inside the open picker. |
| `Enter` / `Space` | Opens or closes a segment's picker, or activates a focused place, day, or stepper button. |
| `ArrowUp` / `ArrowDown` | Moves between the search input and destination rows in the Place picker, or by week in the Dates calendar. |
| `ArrowLeft` / `ArrowRight` | Moves between segments on the bar, or day-by-day in the Dates calendar. |
| `PageUp` / `PageDown` | Steps backward or forward by one month in the Dates calendar. |
| `Home` / `End` | Jumps to the start or end of the current week in the Dates calendar. |
| `Escape` | Closes the open floating picker and restores focus to its segment. |

## Responsive behavior

- The pill expands up to `max-w-[720px]` and shares horizontal width across the three segments, truncating long summaries with ellipses.
- The floating picker panel defaults to `PanelWidth` (340 px), aligns beneath the active segment (`Place` left, `Dates` centered, `Guests` right), and closes immediately on outside pointer presses via a transparent backdrop layer.

## API reference

Public properties and callbacks on `BookingPill`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Places` | `IReadOnlyList<BookingPlace>?` | `null` | Destinations offered in the Where picker; defaults to six built-in cities when null. |
| `OpenPart` | `BookingPillPart?` | `null` | Optional controlled or initial open segment. |
| `Place` | `string?` | `null` | Optional controlled or initial destination name. |
| `CheckIn` | `DateOnly?` | `null` | Optional controlled or initial check-in date. |
| `CheckOut` | `DateOnly?` | `null` | Optional controlled or initial check-out date. |
| `Adults` | `int?` | `null` | Optional controlled or initial adults count (default `0`). |
| `Children` | `int?` | `null` | Optional controlled or initial children count (default `0`). |
| `Infants` | `int?` | `null` | Optional controlled or initial infants count (default `0`). |
| `MaxGuests` | `int` | `16` | Maximum combined adults and children. |
| `MaxInfants` | `int` | `5` | Maximum infants (infants do not count toward `MaxGuests`). |
| `MinDate` | `DateOnly?` | `null` | Earliest selectable date; defaults to today unless `AllowPastDates` is true. |
| `AllowPastDates` | `bool` | `false` | Allows picking dates before today when `MinDate` is null. |
| `CultureName` | `string` | `"en-US"` | Culture name used for month names, weekday initials, and date summaries. |
| `PlaceLabel` | `string` | `"Where"` | Heading label for the place segment. |
| `DatesLabel` | `string` | `"When"` | Heading label for the dates segment. |
| `GuestsLabel` | `string` | `"Who"` | Heading label for the guests segment. |
| `AnyPlaceText` | `string` | `"Anywhere"` | Summary displayed when no place is picked. |
| `AnyDatesText` | `string` | `"Add dates"` | Summary displayed when no dates are picked. |
| `AnyGuestsText` | `string` | `"Add guests"` | Summary displayed when total guests is zero. |
| `PlaceSearchPlaceholder` | `string` | `"Search places"` | Placeholder text for the destination filter input. |
| `NoPlacesText` | `string` | `"No places match"` | Empty-state text shown when no destination matches the filter query. |
| `SearchText` | `string` | `"Search"` | Label revealed on the expanded search button. |
| `GuestFormat` | `string` | `"{0} guest"` | Singular guest summary format string. |
| `GuestsFormat` | `string` | `"{0} guests"` | Plural guest summary format string. |
| `InfantFormat` | `string` | `"{0} infant"` | Singular infant summary format string. |
| `InfantsFormat` | `string` | `"{0} infants"` | Plural infant summary format string. |
| `NightFormat` | `string` | `"{0} night"` | Singular night count format string in the stay summary. |
| `NightsFormat` | `string` | `"{0} nights"` | Plural night count format string in the stay summary. |
| `PickCheckInText` | `string` | `"Pick the first night"` | Stay guidance line shown while selecting check-in. |
| `PickCheckOutText` | `string` | `"Pick the day you leave"` | Stay guidance line shown while selecting check-out. |
| `CheckInText` | `string` | `"check-in"` | Accessible suffix announced for check-in dates. |
| `CheckOutText` | `string` | `"check-out"` | Accessible suffix announced for check-out dates. |
| `ClearDatesText` | `string` | `"Clear"` | Label of the button that clears check-in and check-out dates. |
| `PreviousMonthText` | `string` | `"Previous month"` | Accessible label of the previous-month calendar button. |
| `NextMonthText` | `string` | `"Next month"` | Accessible label of the next-month calendar button. |
| `AdultsText` | `string` | `"Adults"` | Title of the adults stepper row. |
| `ChildrenText` | `string` | `"Children"` | Title of the children stepper row. |
| `InfantsText` | `string` | `"Infants"` | Title of the infants stepper row. |
| `AdultsDetail` | `string` | `"Ages 13 or above"` | Subtitle of the adults stepper row. |
| `ChildrenDetail` | `string` | `"Ages 2 to 12"` | Subtitle of the children stepper row. |
| `InfantsDetail` | `string` | `"Under 2"` | Subtitle of the infants stepper row. |
| `DecreaseText` | `string` | `"Decrease"` | Accessible prefix for stepper minus buttons. |
| `IncreaseText` | `string` | `"Increase"` | Accessible prefix for stepper plus buttons. |
| `OpenGrow` | `double` | `0.3` | Extra width share added to the open segment relative to an even split. |
| `DayCellSize` | `double` | `40` | Height of each day row in the calendar grid in logical pixels. |
| `PanelWidth` | `double` | `340` | Width of the floating picker panel in logical pixels. |
| `MotionLevelOverride` | `ArcMotionLevel?` | `null` | Optional per-instance motion level override (defaults to `ArcThemeManager.MotionLevel`). |
| `OnSearchRequested` | `Action<BookingPillQuery>?` | `null` | Invoked when the user triggers Search. |
| `OnOpenPartChanged` | `Action<BookingPillPart>?` | `null` | Invoked when the open segment changes or closes. |
| `OnPlaceChanged` | `Action<string?>?` | `null` | Invoked when the selected destination changes. |
| `OnDatesChanged` | `Action<DateOnly?, DateOnly?>?` | `null` | Invoked when check-in or check-out dates change. |
| `OnGuestsChanged` | `Action<int, int, int>?` | `null` | Invoked when guest counts change (`adults`, `children`, `infants`). |
| `OnReady` | `Action<BookingPill>?` | `null` | Optional callback invoked on mount with the component instance. |
| `CurrentOpenPart` | `BookingPillPart` | `—` | Read-only currently open segment picker. |
| `CurrentPlace` | `string?` | `—` | Read-only selected place, or `null` for anywhere. |
| `CurrentCheckIn` | `DateOnly?` | `—` | Read-only current check-in date. |
| `CurrentCheckOut` | `DateOnly?` | `—` | Read-only current check-out date. |
| `CurrentAdults` | `int` | `—` | Read-only current adults count. |
| `CurrentChildren` | `int` | `—` | Read-only current children count. |
| `CurrentInfants` | `int` | `—` | Read-only current infants count. |
| `PlaceSummary` | `string` | `—` | Read-only formatted summary shown in the Where segment. |
| `DatesSummary` | `string` | `—` | Read-only formatted summary shown in the When segment. |
| `GuestsSummary` | `string` | `—` | Read-only formatted summary shown in the Who segment. |
| `StayLine` | `string` | `—` | Read-only guidance or night-count line shown beneath the calendar. |
| `DisplayedMonth` | `DateOnly` | `—` | Read-only first day of the month currently shown in the date picker. |
| `CursorDay` | `DateOnly` | `—` | Read-only current keyboard cursor day in the date picker. |
| `Announcement` | `string?` | `—` | Read-only latest screen-reader live announcement string. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the root container. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## Supporting types

### `ArcMotionLevel` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Full` | `0` | Full spring physics, gliding panels, and rolling counters. |
| `Reduced` | `1` | Reduced motion: quick fades without spatial movement. |
| `Off` | `2` | Snaps immediately to final states without animation. |

### `BookingPillPart` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `None` | `0` | No segment picker is open. |
| `Place` | `1` | Where: destination search and list picker. |
| `Dates` | `2` | When: check-in and check-out calendar range picker. |
| `Guests` | `3` | Who: adults, children, and infants stepper picker. |

### `BookingPillQuery` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Place` | `string?` | `—` | Selected destination name, or `null` when anywhere. |
| `CheckIn` | `DateOnly?` | `—` | Selected check-in date, or `null`. |
| `CheckOut` | `DateOnly?` | `—` | Selected check-out date, or `null`. |
| `Adults` | `int` | `—` | Selected adult guest count. |
| `Children` | `int` | `—` | Selected child guest count. |
| `Infants` | `int` | `—` | Selected infant count. |

### `BookingPlace` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Name` | `string` | `—` | Destination display name shown in the list and pill summary. |
| `Detail` | `string?` | `null` | Optional descriptive subtitle shown beneath the destination name. |

## Related

- [Date range picker](/arc/date-range-picker): Dedicated check-in/check-out range field without destination or guest pickers.
- [Search field](/arc/search-field): Single-input search control for keyword queries.
- [Date reel](/arc/date-reel): Tactile cylindrical wheel picker for distant single dates.
- [Activity rings](/arc/activity-rings): Concentric fitness-style goal rings.

## Source

- `src/AwA.Arc.Special.Visuals/Data/BookingPill.cs`
- NuGet package: `AwAUI.Arc.Special`
