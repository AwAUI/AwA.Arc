---
title: "Revenue globe"
summary: "A live payments map: arcs fly from every city to headquarters on a dotted globe, with a day timeline to replay or scrub and the revenue, regions and top cities beside it."
---

<Demo name="Revenue globe" />

## When to use

`RevenueGlobe` turns a 24-hour global payment stream into a live orthographic globe built on Natural Earth 1:110m Fibonacci land dots. Four-tier lifted great-circle payment arcs fly from origin cities into headquarters (`Denver` by default) with geodesic launch and arrival rings, while a synchronized panel tracks cumulative revenue, order counts, average order value, regional forecast progress (`Americas`, `EMEA`, `APAC`), and the top six cities. Users can drag to spin with release inertia, click a city or region for a smooth great-circle flight, scrub or replay the 24-hour UTC timeline at `1500×` speed, or push live orders directly with `AddPayment`.

- **Global revenue overviews**: answer "are regions tracking to forecast?" and "which cities are driving today's volume?" in one glance.
- **Launch and wallboard displays**: enable `AutoDrift = true` or `AutoPlay = true` so the globe gently oscillates `±43°` around headquarters while arcs stream continuously.
- **Live webhook streams**: call `AddPayment(cityName, amount)` from host order events to fire immediate payment arcs and increment today's totals without full DOM rebuilds.
- **Intraday replay and incident inspection**: use the timeline quick-jump ticks (`00:00`–`24:00` UTC) or `SetHour(hour)` to inspect regional totals at any hour of the day.

## When not to use

- **Exact hourly or multi-column financial auditing**: the globe highlights geographic momentum; use [Data grid](/arc/data-grid) or [Line chart](/arc/line-chart) when exact numerical comparison across hours or SKUs is required.
- **Multi-day, weekly, or monthly trends**: the timeline spans a single 24-hour UTC cycle; use [Activity terrain](/arc/activity-terrain) for 7×24 weekly patterns or [Metric card](/arc/metric-card) for period KPIs.
- **Hundreds of micro-origins**: the globe reads cleanly with a few dozen major cities; aggregate small localities into regional hubs before passing `Cities`.

## Usage

Install `AwAUI.Arc.Blocks.Analytics` and register Arc theme tokens and analytics block controls once during application startup:

```bash
dotnet add package AwAUI.Arc.Blocks.Analytics
```

```csharp
ArcTheme.Register();
AwA.Arc.Blocks.ArcBlocksAnalyticsControls.Register();
// On your UIRoot mount:
ArcTheme.Attach(root);
```

### Declarative `.awaui`

```xml
@using AwA.Arc.Blocks

<RevenueGlobe Title="Live revenue"
              Subtitle="Global payment arcs settling into Denver HQ across 24 UTC hours."
              HeadquartersName="Denver"
              HeadquartersLat="39.74"
              HeadquartersLon="-104.99"
              CurrencySymbol="$"
              AutoDrift="true" />
```

### C#

```csharp
using AwA.Arc.Blocks;

var globe = new RevenueGlobe
{
    Title = "European order stream",
    Subtitle = "Global payment arcs settling into Dublin HQ across 24 UTC hours.",
    HeadquartersName = "Dublin",
    HeadquartersLat = 53.35,
    HeadquartersLon = -6.26,
    CurrencySymbol = "€",
    AutoPlay = true,
    InitialHour = 6.0,
    OnReady = g => g.AddPayment("Tokyo", 640),
};
```

### Examples

#### Playback & replay

Enable `AutoPlay="true"` and an early `InitialHour` to run the 24-hour UTC stream replay at `1500×` speed with continuous payment arcs, arrival rings, and updating regional forecasts.

<Demo name="Playback & replay" />

#### Selection & region focus

Set `InitialSelectedRegion="EMEA"` (or click any region card / city row) to fly along a great circle to its revenue-weighted centroid, dim sibling regions, and highlight the top three cities with haloed rings.

<Demo name="Selection & region focus" />

#### Live feed

Capture the component via `OnReady` and call `AddPayment(city, amount)` as orders arrive to launch glowing great-circle arcs into headquarters and increment live totals.

<Demo name="Live feed" />

#### Reduced motion

Under `MotionLevel="ArcMotionLevel.Reduced"`, idle drift, the replay button, and moving arc heads give way to calm static full arcs while regional filtering and timeline scrubbing remain active.

<Demo name="Reduced motion" />

#### Narrow container

Setting `CompactLayout="true"` switches the stage height from `410px` to `300px` and stacks the `264px` breakdown sidebar cleanly beneath the globe and timeline.

<Demo name="Narrow container" />

### Anatomy and states

1. **Header**: Displays `Title` and `Subtitle` at the top of the block.
2. **Globe stage (`DrawingSurface`)**: Renders the orthographic Fibonacci-dotted globe, city markers scaled by daily volume, headquarters beacon, lifted 4-tier great-circle arcs, hover tooltip cards, and geodesic launch/arrival rings.
3. **24-hour UTC timeline bar**: Includes the `▶ Replay` / `⏸ Pause` toggle button (shown when `EffectiveMotionLevel == ArcMotionLevel.Full`), live status dot with `HH:mm UTC` readout, clickable hour tick buttons (`00:00`, `06:00`, `12:00`, `18:00`, `24:00`), and progress track driven by fine-grained style bindings without rebuilding the component tree.
4. **Summary and breakdown panel**: Shows scoped revenue (`Today's revenue` or `{Region} revenue`), order count and average order size, clickable `Regions` forecast cards (`Americas`, `EMEA`, `APAC`) with progress bars, and the top 6 `Top cities` rows (hovering a city row highlights its marker ring on the globe).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-success`, `--arc-surface`

## Motion

- **Idle drift & 24h replay**: With `AutoDrift = true`, the globe oscillates `±43°` around headquarters at `4°/s` while ambient payment arcs launch toward HQ; with `AutoPlay = true` (or `TogglePlayback()`), the UTC clock advances across 24 hours at `1500×` speed (~57.6 seconds per day).
- **Drag inertia & pitch rubber-band**: Dragging spins the globe with `×0.987` per-frame release inertia, while vertical tilt rubber-bands within `±65°` and eases back to the `22°` home tilt.
- **Great-circle flights & arc pulses**: Selecting a city or region runs a spherical linear interpolation (Slerp) flight directly to the target; arcs launch with an expanding city ring and trigger an HQ arrival ring on touchdown.
- **Reduced & Off modes**: Honors `MotionLevel` and `ArcThemeManager.MotionLevel`. Under **Reduced** or **Off**, ambient drift, playback animation, and animated arc heads stop, rendering static full arcs and jumping camera selections immediately.

## Accessibility and keyboard

- The `DrawingSurface` stage is focusable (`tabindex="0"`), and every region forecast card, top-city row, `"All regions"` clear link, `"▶ Replay"` / `"⏸ Pause"` button, and timeline hour tick (`00:00`–`24:00`) is a standard `<button type="button">`.
- City selections, region filters, playback toggles, and timeline scrubs update `BlockAnnouncer` (`role="status"`, `aria-live="polite"`) with clear text summaries.
- Hovering a city row in the sidebar highlights the corresponding city ring on the globe, pairing visual geographic context with explicit numeric readouts (`DayUsd`, forecast `%`, orders, average order value).

### Keyboard interaction

| Key | Action |
| --- | --- |
| `ArrowLeft` / `ArrowRight` | Applies a horizontal spin impulse to rotate the globe east or west. |
| `ArrowUp` / `ArrowDown` | Applies a vertical tilt impulse that springs back to the home tilt. |
| `Space` | Toggles 24-hour UTC payment stream replay (`TogglePlayback`). |
| `Escape` | Clears the active city selection or resets the active region filter back to `"All"`. |
| `Tab` / `Enter` | Moves focus across timeline controls, region cards, and top-city rows and activates the focused button. |

## API reference

Public properties and methods on `RevenueGlobe` (inherits `AwAUI.UI.Component`):

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Title` | `string` | `"Live revenue"` | Primary title displayed above the globe and breakdown panel. |
| `Subtitle` | `string` | `"Global payment arcs settling into Denver HQ across 24 UTC hours."` | Descriptive subtitle displayed beneath `Title`. |
| `HeadquartersName` | `string` | `"Denver"` | Label rendered next to the headquarters destination marker on the globe. |
| `HeadquartersLat` | `double` | `39.74` | Destination latitude in degrees (`-90` to `90`) for all incoming payment arcs. |
| `HeadquartersLon` | `double` | `-104.99` | Destination longitude in degrees (`-180` to `180`) for all incoming payment arcs. |
| `CurrencySymbol` | `string` | `"$"` | Currency prefix formatted onto total revenue, forecast, average order, and city amounts. |
| `Cities` | `IReadOnlyList<RevenueCityFlow>` | `DefaultCities (41)` | Origin city nodes with coordinates, region (`Americas`, `EMEA`, `APAC`), and daily USD volume. |
| `AutoDrift` | `bool` | `false` | Enables idle `±43°` back-and-forth yaw drift (`4°/s`) and ambient payment arcs. |
| `AutoPlay` | `bool` | `false` | Starts 24-hour UTC timeline replay automatically on mount. |
| `CompactLayout` | `bool` | `false` | Stacks the globe (`300px` high), timeline, and breakdown panel vertically for narrow viewports. |
| `InitialSelectedCity` | `string?` | `null` | Optional city name focused immediately on mount. |
| `InitialSelectedRegion` | `string?` | `null` | Optional region (`"Americas"`, `"EMEA"`, `"APAC"`) focused immediately on mount. |
| `InitialHour` | `double` | `14.5` | Starting UTC hour (`0.0`–`24.0`) used for cumulative revenue calculations on mount. |
| `MotionLevel` | `ArcMotionLevel?` | `null` | Overrides `ArcThemeManager.MotionLevel` for this component instance. |
| `OnReady` | `Action<RevenueGlobe>?` | `null` | Invoked once after mount so host code can call `AddPayment` or camera methods. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `ActiveRegion` | `string` | `"All"` | Read-only active region filter (`"All"`, `"Americas"`, `"EMEA"`, or `"APAC"`). |
| `ActiveCity` | `string?` | `null` | Read-only currently selected city name, or `null` when none is selected. |
| `ActiveHour` | `int` | `14` | Read-only floored UTC hour (`0`–`24`) of the timeline scrubber. |
| `IsPlaying` | `bool` | `false` | Read-only playback state indicating whether 24-hour replay is currently running. |

### Imperative methods

| Method | Signature | Description |
| --- | --- | --- |
| `SelectCity` | `void SelectCity(string? cityName)` | Selects (or toggles off) a city, flies along a great circle to it, and fires a sample payment arc. |
| `SelectRegion` | `void SelectRegion(string region)` | Filters to `"All"`, `"Americas"`, `"EMEA"`, or `"APAC"` and flies to its weighted centroid. |
| `TogglePlayback` | `void TogglePlayback()` | Starts or pauses the 24-hour UTC payment stream replay under `ArcMotionLevel.Full`. |
| `SetHour` | `void SetHour(int hour)` | Pauses replay and jumps the UTC timeline to `hour` (`0`–`24`). |
| `AddPayment` | `void AddPayment(string cityName, double amount)` | Fires a live payment arc from `cityName` to HQ and increments live revenue and order counters. |

## Supporting types

### `RevenueCityFlow` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `City` | `string` | `—` | City display name shown on globe pins, tooltips, and the top-cities list. |
| `Region` | `string` | `—` | Region bucket (`"Americas"`, `"EMEA"`, or `"APAC"`) used for filtering and forecast totals. |
| `LatDeg` | `double` | `—` | City latitude in decimal degrees. |
| `LonDeg` | `double` | `—` | City longitude in decimal degrees. |
| `DayUsd` | `double` | `—` | Full-day payment volume in currency units scaled proportionally by the UTC clock. |
| `SharePct` | `double` | `—` | Percentage share of global daily volume represented by this city. |

### `ArcMotionLevel` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Full` | `0` | Full globe drift, flying 4-tier payment arcs, arrival rings, inertia spin, and Slerp flights. |
| `Reduced` | `1` | Reduced motion: disables drift, playback, and flying heads while showing calm static arcs. |
| `Off` | `2` | Motion disabled: all globe rotations, selections, and timeline updates snap immediately. |

## Related

- [Activity terrain](/arc/activity-terrain): Weekly 7×24 hourly activity as an interactive 3D bar terrain and heat map.
- [Customer galaxy](/arc/customer-galaxy): 2,400-account interactive spiral and cluster explorer sized by MRR.
- [Semantic zoom](/arc/semantic-zoom): Continuous 1×–53× organization map from teams to task checklists.
- [Layout morph](/arc/layout-morph): Multi-layout card showcase morphing across Grid, Masonry, List, Stack, Carousel, and Helix.
- [Exploded view](/arc/exploded-view): Interactive 3D screen layer breakdown with story stops.
- [Metric card](/arc/metric-card): Single KPI headline card with delta badge and trend context.

## Source

- `src/AwA.Arc.Blocks.Analytics/Blocks/Showpieces/RevenueGlobe.cs`
- NuGet package: `AwAUI.Arc.Blocks.Analytics`
