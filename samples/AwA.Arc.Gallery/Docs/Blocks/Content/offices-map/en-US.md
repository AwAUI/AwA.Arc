---
title: "Offices map"
summary: "A dotted world map shaded by daylight with pulsing offices, local times, connecting arcs and a detail card that glides from city to city."
---

<Demo name="Offices map" />

## When to use

`OfficesMap` renders a dotted world map on a retained `DrawingSurface` with a live UTC daylight band, curved arcs linking regional hubs to headquarters, direct canvas pin hit-testing, a city selector bar, and a detail card displaying address, team focus, live local `HH:mm` clock, daylight/night badge, and headcount. Selecting a pin triggers a 60 Hz pulse ring on the map canvas with zero DOM rebuilds and zero idle timers.

- **About and Careers pages** showing distributed engineering and design hubs across time zones.
- **Follow-the-sun support sections** highlighting which studios are currently in daytime hours (`07:00–19:00` local time).
- **Interactive global footprint cards** where clicking either a city pill or a pin directly on the map canvas updates the studio detail card.

## When not to use

- **Single-office contact page with an inquiry form**: use [Contact section](/arc/contact-section).
- **Street-level zoomable tile maps or geographic choropleths**: use [Geo map](/arc/geo-map) or [Choropleth explorer](/arc/choropleth-explorer).
- **Highlighting individual team members rather than studio hubs**: use [Team showcase](/arc/team-showcase).

## Usage

Install `AwAUI.Arc.Blocks.Marketing` and register Arc theme tokens and marketing block styles once during application startup:

```bash
dotnet add package AwAUI.Arc.Blocks.Marketing
```

```csharp
ArcTheme.Register();
AwA.Arc.Blocks.ArcBlocksMarketingControls.Register();
// On your UIRoot mount:
ArcTheme.Attach(root);
```

### Declarative `.awaui`

```xml
@using AwA.Arc.Blocks

<OfficesMap MotionLevel="ArcMotionLevel.Full" Class="max-w-5xl" />
```

### C#

```csharp
using AwA.Arc.Blocks;
using AwA.Arc.Motion;

var map = new OfficesMap
{
    MotionLevel = ArcMotionLevel.Full,
    Offices =
    [
        new("sf", "San Francisco", "United States", "548 Market St, Suite 41200", "Product & HQ", 64, -7, 0.16f, 0.42f),
        new("ldn", "London", "United Kingdom", "14 Finsbury Square, EC2A", "EMEA Engineering", 42, 1, 0.49f, 0.31f),
        new("tyo", "Tokyo", "Japan", "Shibuya Scramble Square 24F", "Motion & Runtime", 31, 9, 0.85f, 0.41f),
    ],
    OnReady = m => m.SelectOffice("ldn"),
};
```

### Anatomy and canvas interaction

1. **Header bar**: Displays a globe glyph, `"Global offices"`, subtitle, and an outline `"{count} hubs"` badge.
2. **City pill bar**: Renders one `PillButton` per `OfficePin` with a pin glyph, city name, and live `HH:mm` clock computed from `DateTime.UtcNow.AddHours(office.UtcOffsetHours)`.
3. **Retained `DrawingSurface` map (`640 × 260`)**:
   - Shades a translucent `--arc-accent` daylight band across the 42×18 dotted continent grid (`IsLandMask`).
   - Draws quadratic Bezier arcs from `Offices[0]` to every other hub, emphasizing the arc connected to `ActiveOfficeId`.
   - Supports direct pointer hit-testing (`HitTestPin` within a `22 px` radius) for hover halos (`OnMapPointerMove`), clearing the halo when the pointer leaves (`OnMapPointerLeave`), and selection (`OnMapPointerDown`), calling `InvalidatePaint()` without rebuilding component nodes.
4. **Detail card**: Shows `{City}, {Country}`, a `"Daylight"` (`7 <= Hour < 19`) or `"Night"` status badge, `Address`, `TeamFocus`, tabular `Local time`, and `Headcount`.

### Design tokens

Tokens referenced by this block and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-success`, `--arc-surface`, `--arc-surface-muted`, `--arc-surface-raised`

## Motion

- Selecting a studio under `ArcMotionLevel.Full` runs a `0.55 s` cubic-out concentric pulse ring around the selected pin via `Root.Clock.Schedule`, stopping immediately once complete so zero idle timers remain running.
- `MotionLevel` overrides `ArcThemeManager.MotionLevel`: under **Reduced** or **Off**, selecting an office jumps the pin highlight immediately without running the pulse timer.

## Accessibility and keyboard

- **Keyboard-reachable city selector**: Every office is exposed as a focusable `PillButton` above the map canvas with its city name and local `HH:mm` time, ensuring full keyboard parity alongside direct canvas pin clicking.
- **Polite selection announcements**: Calling `SelectOffice(id)` via a pill click, canvas pin click, or code updates `BlockAnnouncer` (`role="status"`, `aria-live="polite"`) with `"Selected {city} studio."`.
- **Keyboard flow**: `Tab` / `Shift+Tab` moves across the city pill buttons; `Enter` or `Space` selects the focused studio and updates the map highlight and detail card.

## API reference

Public properties and methods on `OfficesMap` (inherits `AwAUI.UI.Component`):

| Property / Method | Type | Default | Description |
| --- | --- | --- | --- |
| `Offices` | `IReadOnlyList<OfficePin>?` | `null` | Office pins plotted on the map; falls back to five built-in hubs (San Francisco, New York, London, Singapore, Tokyo) when `null` or empty. |
| `MotionLevel` | `ArcMotionLevel?` | `null` | Optional per-instance motion intensity override (`Full`, `Reduced`, or `Off`); defaults to `ArcThemeManager.Peek().MotionLevel`. |
| `OnReady` | `Action<OfficesMap>?` | `null` | Invoked once after mount when the map is ready for programmatic calls such as `SelectOffice`. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `ActiveOfficeId` | `string` | `"sf"` | Read-only identifier of the currently selected `OfficePin`. |
| `SelectOffice(string id)` | `void` | `—` | Programmatically selects an office pin by `Id`, updates `BlockAnnouncer`, and triggers the pulse animation when full motion is active. |

## Supporting types

### `ArcMotionLevel` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Full` | `0` | Plays the 60 Hz 0.55 s selection pulse ring on the map canvas and full control transitions. |
| `Reduced` | `1` | Suppresses the expanding pulse ring timer and settles pin highlights immediately with quick control fades. |
| `Off` | `2` | Disables all animations and transitions, snapping pin selection immediately. |

### `OfficePin` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Unique identifier passed to `SelectOffice` and exposed by `ActiveOfficeId`. |
| `City` | `string` | `—` | City name shown on the top selector pills and detail card heading. |
| `Country` | `string` | `—` | Country name paired with `City` in the detail card heading. |
| `Address` | `string` | `—` | Street address displayed inside the selected studio detail card. |
| `TeamFocus` | `string` | `—` | Summary of teams or functions based in this office. |
| `Headcount` | `int` | `—` | Team member count displayed in the detail card metrics. |
| `UtcOffsetHours` | `int` | `—` | Integer UTC hour offset used to compute local `HH:mm` time and `"Daylight"` (`07:00–19:00`) vs. `"Night"` status. |
| `MapX` | `float` | `—` | Normalized horizontal pin coordinate (`0.0` left edge to `1.0` right edge) on the map canvas. |
| `MapY` | `float` | `—` | Normalized vertical pin coordinate (`0.0` top edge to `1.0` bottom edge) on the map canvas. |

## Related

- [Contact section](/arc/contact-section): Inquiry form paired with support channels and studio hour cards.
- [Team showcase](/arc/team-showcase): Department-filtered team gallery with member profiles and bios.
- [Stats band](/arc/stats-band): Headline company metrics band for About and Careers pages.
- [Geo map](/arc/geo-map): Interactive geographic map component for data visualization.
- [Changelog feed](/arc/changelog-feed): Monthly product release notes with search and filtering.

## Source

- `src/AwA.Arc.Blocks.Marketing/Blocks/Content/OfficesMap.cs`
- NuGet package: `AwAUI.Arc.Blocks.Marketing`
