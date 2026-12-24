---
title: "Live visitors"
summary: "A realtime active-visitors card with a place-value rolling odometer count, a pre-baked dotted world map with arrival pings, spring-reordering top pages, and a live conversions ticker."
---

<Demo name="Realtime visitors card" />

## When to use

`LiveVisitors` answers "who is on the site right now" inside a single high-performance card. A pulsing live status dot sits beside a pause toggle and a 36 px place-value rolling odometer visitor count. Below it, a pre-baked `90 × 34` Natural Earth dotted world map (`DisplayList` cached across frames) lights up with expanding accent pings for arrivals and stronger rings with 2-second city pills for conversions. Beneath the map, **Top pages** reorders smoothly with eased traffic bars while **Signups and upgrades** streams country-code chips, cities, and live-aging relative timestamps.

- **Marketing sites and product launch days**: watch active visitors, busiest pages, and real-time signups/upgrades unfold live.
- **Growth and operations dashboards**: dedicate one glanceable tile to current traffic health, connection status (`Live`, `Connecting`, `Reconnecting`, `Offline`), and conversions.
- **Streaming WebSocket or SSE feeds**: update snapshots declaratively via `Count`/`Pages`/`Visitors`/`Events` or push incremental arrivals via `PushVisitor` and `PushEvent`.

## When not to use

- **Historical traffic trends over hours, days, or weeks**: use a time-series chart with axes.
- **Exact geographic Choropleth analytics or per-country tables**: the dotted world map is decorative; use a dedicated map or data table for precise regional breakdowns.
- **A single headline KPI without map or lists**: use [Metric card](/arc/metric-card).

## Usage

Install `AwAUI.Arc.Special.Ai` and register Arc theme tokens and controls once during application startup:

```bash
dotnet add package AwAUI.Arc.Special.Ai
```

```csharp
ArcTheme.Register();
AwA.Arc.Special.Ai.ArcSpecialGrowthControls.Register();
// On your UIRoot mount:
ArcTheme.Attach(root);
```

### Declarative `.awaui` usage

```xml
@using AwA.Arc.Special.Ai

<LiveVisitors Count="@_onlineCount"
              Pages="@_topPages"
              Visitors="@_recentPings"
              Events="@_conversions"
              Connection="@_connection"
              MaxPages="4"
              MaxEvents="4"
              OnPausedChanged="@HandlePausedChanged" />
```

### Programmatic C# usage

```csharp
@using AwA.Arc.Special.Ai

var card = new LiveVisitors
{
    MaxPages = 4,
    MaxEvents = 4,
    OnPausedChanged = paused => streamClient.SetPaused(paused),
};

// Apply full snapshots from your analytics feed:
card.Count = snapshot.Online;
card.Pages = snapshot.Pages.Select(p => new LiveVisitorsPage(p.Path, p.Visitors)).ToArray();
card.Visitors = snapshot.Arrivals
    .Select(a => new LiveVisitorsPing(a.Id, a.Latitude, a.Longitude))
    .ToArray();
card.Events = snapshot.Conversions
    .Select(c => new LiveVisitorsEvent(c.Id, c.Label, c.City, c.CountryCode, c.At))
    .ToArray();
card.Connection = socket.IsOpen ? LiveVisitorsConnection.Live : LiveVisitorsConnection.Reconnecting;
```

Leaving `Count` unset (`null`) plays the built-in seeded `LiveVisitorsSimulation` while visible and unpaused; setting `Count` hands display immediately to your live data, and setting `Simulation = null` without `Count` displays `"No data"` with fixed-geometry placeholder bars.

### Anatomy

1. **Header**: pulsing status dot and crossfading status word (`Live`, `Paused`, `Connecting`, `Reconnecting`, `Offline`, or `No data`), paired with the Pause/Resume toggle (`IsPauseVisible`).
2. **Odometer count**: `36 px` tabular digits rolling independently by place value (`280 ms` ease-out) followed by pluralized `Labels.People`.
3. **Dotted world map**: cached `90 × 34` Natural Earth dot matrix (`80°N` to `56°S`) rendering arrival pings (`Visit`) and conversion pings (`Signup` / `Upgrade` / `Event`) with hover highlights.
4. **Top pages & Signups and upgrades**: side-by-side lists (`MaxPages` and `MaxEvents`, `4` by default) with scaled bars, country-code chips (or optional `Flag` bitmaps), and live-aging relative times.

## Examples

### Interactive push arrivals & conversions

When your backend emits individual events rather than full snapshots, call `PushVisitor(latitude, longitude, kind)` or `PushEvent(conversion)`. Pushed arrivals ripple onto the map and expire cleanly after `6 seconds`, while conversions with coordinates ping with a stronger accent ring and display a `2-second` city pill label.

<Demo name="Interactive push arrivals & conversions" />

### Connection & empty states

`LiveVisitorsConnection` keeps geometry stable across transient network states: `Connecting` renders rounded placeholder bars in the exact dimensions of the count and lists, while `Reconnecting` and `Offline` retain the last snapshot under a warning or danger dot. Setting `Simulation = null` with no `Count` renders the `"No data"` state.

<Demo name="Connection & empty states" />

### Compact narrow layout (< 520 px)

`LiveVisitors` is capped at `640 px` wide and measures its own width. Below `520 px` (`IsNarrow`), card padding tightens to `16 px` and **Top pages** and **Signups and upgrades** stack vertically while paths and cities truncate cleanly with ellipses so right-aligned counts and timestamps stay aligned.

<Demo name="Compact narrow layout (< 520 px)" />

### Motion compliance (Reduced & Off)

Under `ArcMotionLevel.Reduced`, rolling digits snap immediately, list rows crossfade without vertical sliding, and the pulsing halo and arrival rings are suppressed while keeping `280 ms` bar eases and `2 s` city labels. Under `ArcMotionLevel.Off`, all changes apply instantaneously.

<Demo name="Motion compliance (Reduced & Off)" />

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`OnPausedChanged`, `OnReady`, `PausedChanged`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

All retained `DrawingSurface` layers update via a single `UIClock` loop with zero per-frame DOM rebuilds and stop completely when paused or off-screen:

| Change | `Full` | `Reduced` | `Off` |
| --- | --- | --- | --- |
| Odometer count | Digits roll independently (`280 ms`, ease-out); new leading digits grow in | Changes at once | Changes at once |
| Arrival & conversion pings | Dot fades in with `900 ms` expanding ring; conversion shows `2 s` city pill | Dot and label fade in | Appears immediately (`2 s` label exit kept) |
| List reordering | Rows slide on a `0.28 s` bounce-free spring; new rows fade in (`160 ms`) | Rows crossfade, no slide | Immediate |
| Page bars & status word | Bars ease over `280 ms`; status crossfades (`100 ms` out / `160 ms` in) | Bars ease; short crossfade | Immediate |
| Live pulse dot | Ring expands to `2.6×` every `1.6 s` while connected and visible | Still dot | Still dot |

## Accessibility and keyboard

- Presents as a labeled region (`Labels.Title`, `"Live visitors"`), exposing the visitor count as plain text (`"128 people on the site now"`) while hiding animated digit strips and suppressing per-tick count announcements so screen readers are never flooded.
- Each page row reads clearly (`"/pricing, 24 people"`), and each event row expands the ISO alpha-2 country code into its full spoken country name and spoken relative time (`"Signed up, Berlin, Germany, 12 seconds ago"`).
- The decorative world map sets `aria-hidden="true"`, status dots always sit beside visible status words, and a polite live region announces pause/resume transitions and simulated stream notice.

### Keyboard interaction

| Key | Action |
| --- | --- |
| `Tab` / `Shift+Tab` | Moves keyboard focus to the **Pause** / **Resume** toggle button (`aria-pressed`). |
| `Enter` / `Space` | Pauses or resumes live updates and invokes `OnPausedChanged`. |

## API reference

Public properties and callbacks on `LiveVisitors`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `AutoPlay` | `bool` | `true` | Automatically plays the simulation/loop when mounted. |
| `Connection` | `LiveVisitorsConnection` | `Live` | Feed health state (`Live`/`Connected`, `Connecting`, `Reconnecting`, `Offline`). |
| `Count` | `int?` | `null (simulated)` | Explicit live visitor count; setting a value switches from `Simulation` to live app data. |
| `IsPauseVisible` | `bool` | `true` | Shows the Pause/Resume toggle button in the header. |
| `IsPaused` | `bool` | `false` | Holds the last snapshot and stops the `UIClock` loop while `true`. |
| `Labels` | `LiveVisitorsLabels` | `Default` | Complete localization table for headings, statuses, relative times, and spoken sentences. |
| `MaxEvents` | `int` | `4` | Maximum conversion ticker rows displayed (`1..12`). |
| `MaxPages` | `int` | `4` | Maximum active page rows displayed (`1..12`). |
| `MotionLevelOverride` | `ArcMotionLevel?` | `null (theme)` | Per-instance `Full` / `Reduced` / `Off` motion compliance override. |
| `Simulation` | `LiveVisitorsSimulation?` | `CreateDefault()` | Deterministic seeded traffic simulation; set `null` for an empty `"No data"` card. |
| `Events` | `IReadOnlyList<LiveVisitorsEvent>?` | `null` | Explicit conversion ticker events (newest first). |
| `Pages` | `IReadOnlyList<LiveVisitorsPage>?` | `null` | Explicit top active pages (sorted busiest first, ties broken by path). |
| `Visitors` | `IReadOnlyList<LiveVisitorsPing>?` | `null` | Rolling window of geographic arrival pings plotted on the dotted world map. |
| `OnPausedChanged` | `Action<bool>?` | `null` | Invoked when the user toggles pause via the Pause/Resume button. |
| `OnReady` | `Action<LiveVisitors>?` | `null` | Invoked once mounted so callers can push arrivals or inspect state programmatically. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `AnnouncementHistory` | `IReadOnlyList<string>` | `Read-only` | Read-only history of polite live-region announcements emitted by the card. |
| `BuildCount` | `int` | `Read-only` | Read-only build counter (remains constant across animation frames). |
| `DisplayedCount` | `int` | `Read-only` | Read-only current integer count rendered in the odometer. |
| `DisplayedStatus` | `string` | `Read-only` | Read-only resolved status text shown beside the status dot. |
| `IsEmpty` | `bool` | `Read-only` | Read-only flag indicating whether no data and no simulation are active. |
| `IsLoopActive` | `bool` | `Read-only` | Read-only flag indicating whether the `UIClock` loop is active. |
| `IsNarrow` | `bool` | `Read-only` | Read-only flag indicating whether the stacked `< 520 px` breakpoint is active. |
| `IsSimulated` | `bool` | `Read-only` | Read-only flag indicating whether the built-in traffic simulation is driving the card. |
| `LastAnnouncement` | `string` | `Read-only` | Read-only most recent live-region announcement text. |

## Supporting types

### `ArcMotionLevel` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Full` | `0` | Full odometer digit roll, expanding arrival rings, `0.28 s` list slides, and pulsing live dot. |
| `Reduced` | `1` | Reduced motion: bar eases, fades, and city pills without digit roll, ring pulse, or row slides. |
| `Off` | `2` | Motion disabled: all counts, pings, bars, and status words update immediately. |

### `LiveVisitorsConnection` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Live` | `0` | Connected: status reads `Live` and the indicator dot pulses. |
| `Connected` | `0` | Compatibility alias for `Live`. |
| `Reconnecting` | `1` | Connection dropped: retains last snapshot under a warning dot and `Reconnecting` label. |
| `Offline` | `2` | Stream offline: retains last snapshot under a danger dot and `Offline` label. |
| `Connecting` | `3` | Connecting: renders fixed-geometry placeholder bars for count and lists. |

### `LiveVisitorsEvent` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Stable event identifier used for animated row transitions. |
| `Label` | `string` | `—` | Short past-tense conversion label (`"Signed up"`, `"Upgraded to Pro"`). |
| `City` | `string` | `—` | City name shown in the ticker and `2 s` map pill. |
| `Country` | `string` | `—` | ISO 3166 alpha-2 country code (`"DE"`) shown as a chip and expanded for screen readers. |
| `Ago` | `string` | `—` | Static relative time string used when `At` is not set. |
| `At` | `DateTimeOffset` | `—` | Event timestamp; relative age updates automatically every second. |
| `Latitude` | `double?` | `—` | Optional latitude (`80°N` to `56°S`) to ping the conversion on the map. |
| `Longitude` | `double?` | `—` | Optional longitude to ping the conversion on the map. |
| `Kind` | `LiveVisitorsPingKind` | `—` | Ping visual weight (`Visit`, `Signup`, `Upgrade`, or `Event`). |
| `Flag` | `Bitmap?` | `—` | Optional decorative flag image rendered instead of the country code chip. |

### `LiveVisitorsLabels` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Title` | `string` | `—` | Accessible card title (`"Live visitors"`). |
| `Live` | `string` | `—` | Status label while connected. |
| `Paused` | `string` | `—` | Status label while paused. |
| `Connecting` | `string` | `—` | Status label while connecting. |
| `Reconnecting` | `string` | `—` | Status label while reconnecting. |
| `Offline` | `string` | `—` | Status label while offline. |
| `NoData` | `string` | `—` | Status label when neither live data nor simulation is present. |
| `People` | `Func<int, string>` | `—` | Pluralized suffix following the visitor count (`"people on the site now"`). |
| `PagesHeading` | `string` | `—` | Heading above the top pages list. |
| `EventsHeading` | `string` | `—` | Heading above the conversions ticker. |
| `NoPages` | `string` | `—` | Empty-list message when no active pages exist. |
| `NoEvents` | `string` | `—` | Empty-list message before the first conversion arrives. |
| `Pause` | `string` | `—` | Accessible name and tooltip of the toggle button while live. |
| `Resume` | `string` | `—` | Accessible name and tooltip of the toggle button while paused. |
| `PausedAnnouncement` | `string` | `—` | Live-region announcement spoken when paused. |
| `ResumedAnnouncement` | `string` | `—` | Live-region announcement spoken when resumed. |
| `SimulatedAnnouncement` | `string` | `—` | Live-region notice spoken when playing a simulated stream. |
| `PageSentence` | `Func<string, int, string>` | `—` | Formats a page row for screen readers (`"/pricing, 24 people"`). |
| `Ago` | `Func<TimeSpan, string>` | `—` | Formats short relative age in the ticker (`"now"`, `"12s"`, `"3m"`, `"2h"`). |
| `AgoSpoken` | `Func<TimeSpan, string>` | `—` | Formats spoken relative age for screen readers (`"12 seconds ago"`). |

### `LiveVisitorsPage` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Path` | `string` | `—` | Page route path (`"/pricing"`) used as row identity across updates. |
| `Visitors` | `int` | `—` | Current active visitor count on this page. |

### `LiveVisitorsPing` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Stable arrival identifier across rolling snapshot updates. |
| `City` | `string` | `—` | Optional city name displayed on hover or conversion pill. |
| `Lat` | `double` | `—` | Latitude in degrees (north positive, clamped to map bounds `80°N..56°S`). |
| `Lon` | `double` | `—` | Longitude in degrees (east positive). |
| `Latitude` | `double` | `—` | Alias for `Lat`. |
| `Longitude` | `double` | `—` | Alias for `Lon`. |
| `Kind` | `LiveVisitorsPingKind` | `—` | Ping visual style (`Visit` or stronger conversion dot/ring). |
| `Age` | `float` | `—` | Optional initial normalized age (`0..1`) for pre-aged pings. |

### `LiveVisitorsPingKind` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Visit` | `0` | Standard visitor arrival dot with a single soft expanding ring. |
| `Signup` | `1` | Signup conversion ping with larger dot, stronger ring, and `2 s` city pill. |
| `Upgrade` | `2` | Upgrade conversion ping with larger dot, stronger ring, and `2 s` city pill. |
| `Event` | `3` | General conversion event ping with stronger dot and ring. |

### `LiveVisitorsSimulation` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Cities` | `IReadOnlyList<LiveVisitorsSimulationCity>` | `—` | Weighted cities from which simulated arrivals originate. |
| `SitePages` | `IReadOnlyList<LiveVisitorsSimulationPage>` | `—` | Weighted site pages across which simulated traffic distributes. |
| `Conversions` | `IReadOnlyList<LiveVisitorsSimulationConversion>` | `—` | Weighted conversion event labels emitted into the ticker. |
| `TypicalCount` | `int` | `—` | Baseline active visitor count around which traffic fluctuates (`±15%`). |
| `Seed` | `int` | `—` | Deterministic random seed controlling traffic playback. |
| `Time` | `double` | `—` | Current simulation clock time in seconds. |
| `Count` | `int` | `—` | Current simulated active visitor count. |
| `Pages` | `IReadOnlyList<LiveVisitorsPage>` | `—` | Current simulated active pages ordered busiest first. |
| `Visitors` | `IReadOnlyList<LiveVisitorsPing>` | `—` | Arrival pings over the trailing six seconds, newest first. |
| `Events` | `IReadOnlyList<LiveVisitorsEvent>` | `—` | Recent simulated conversions, newest first. |

### `LiveVisitorsSimulationCity` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Name` | `string` | `—` | City name displayed in the ticker and map conversion pill. |
| `Country` | `string` | `—` | ISO 3166 alpha-2 country code (`"DE"`). |
| `Latitude` | `double` | `—` | City latitude in degrees (north positive). |
| `Longitude` | `double` | `—` | City longitude in degrees (east positive). |
| `Weight` | `int` | `—` | Relative sampling weight among configured cities. |

### `LiveVisitorsSimulationConversion` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Label` | `string` | `—` | Past-tense event description (`"Signed up"`, `"Upgraded to Pro"`). |
| `Weight` | `int` | `—` | Relative sampling weight among configured conversion types. |

### `LiveVisitorsSimulationPage` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Path` | `string` | `—` | Simulated route path (`"/pricing"`). |
| `Weight` | `int` | `—` | Relative traffic weight among configured pages. |

## Related

- [Metric card](/arc/metric-card): Single focused KPI tile without map or streaming lists.
- [Agent status](/arc/agent-status): Compact live agent activity status pill.
- [Context window](/arc/context-window): Self-playing 200-cell data visualizer.
- [Agent timeline](/arc/agent-timeline): Chronological replay of an agent run with rolling counters.

## Source

- `src/AwA.Arc.Special.Growth/Ai/LiveVisitors.cs`
- NuGet package: `AwAUI.Arc.Special.Ai`
