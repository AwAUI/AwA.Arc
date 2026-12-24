---
title: "Live visitors"
summary: "Real-time active users presence counter badge."
---

<Demo name="Realtime visitors card" />

## When to use

`LiveVisitors` — Real-time active users presence counter badge.

- Use when you need real-time active users presence counter badge.
- **Agent observability and control**: visualize live reasoning traces, tool invocations, token budgets, handoffs, and execution plans.
- **AI-assisted authoring**: pair ghost text, code diffs, tone tuning, translation, and dictation seamlessly inside user workflows.
- **AI platform operations**: manage model comparisons, provider API keys, usage costs, latency health, and upgrade prompts.

## When not to use

- Do not choose this only for visual novelty when a simpler sibling primitive or block satisfies the same user intent.

## Usage

Install `AwAUI.Arc.Special.Ai` and make sure Arc theme tokens and controls are registered once during application startup:

```bash
dotnet add package AwAUI.Arc.Special.Ai
```

```csharp
ArcTheme.Register();
AwA.Arc.Special.Ai.ArcSpecialGrowthControls.Register();
// On your UIRoot mount:
ArcTheme.Attach(root);
```

## Examples

### Interactive push arrivals & conversions

Wire your own WebSocket or Server-Sent Events stream with PushVisitor and PushEvent. Pushed arrivals ripple onto the map and expire cleanly after 6 seconds; conversions with coordinates ping with a stronger ring and show a 2-second city pill.

<Demo name="Interactive push arrivals & conversions" />

### Connection & empty states

Connecting and empty cards (Simulation = null) hold the exact geometry with rounded placeholder bars so nothing jumps when data arrives. Reconnecting retains the last snapshot under a warning dot.

<Demo name="Connection & empty states" />

### Compact narrow layout (< 520 px)

Below 520 px card width, padding tightens to 16 px and the Top pages and Signups and upgrades lists stack vertically.

<Demo name="Compact narrow layout (< 520 px)" />

### Motion compliance (Reduced & Off)

Reduced motion keeps fades, bar eases, and 2 s city labels while suppressing arrival rings, pulsing halo, and row slides. Off switches everything instantaneously.

<Demo name="Motion compliance (Reduced & Off)" />

## Anatomy and states

Use LiveVisitors for realtime telemetry dashboards and launch-day presence monitors. Pass live snapshots via Count/Pages/Visitors/Events or push single arrivals via PushVisitor/PushEvent; never put personally identifiable data like emails in the conversion ticker.

`LiveVisitors` renders custom geometry through AwAUI's retained drawing surface (`DrawingSurface` / `PaintSurface`), updating automatically when theme tokens or DPI change.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- Responsive side-by-side / stacked (below 520 px) `Top pages` (280 ms eased width bars + 0.28 s bounce-free slide spring + hover highlight) and `Signups and upgrades` (country code chip, city, live-aging relative times).
- Honors `ArcThemeManager.MotionLevel`: **Full** plays spring/transition motion, **Reduced** falls back to short crossfades without spatial movement, and **Off** snaps immediately.
- Drives time-based animations through AwAUI's `UIClock` so timing stays deterministic across desktop, headless tests, and browser frames.

## Accessibility and keyboard

- Realtime visitors analytics card built on retained DrawingSurface layers and a pre-baked static world-map DisplayList driven by a single UIClock loop with zero per-frame DOM rebuilds: Pulsing live status dot (1.6 s ring up to 2.6×) with 160 ms reserved-width crossfading status word and accessible pause toggle (`aria-pressed`).
- **Semantic roles**: `status`.
- **ARIA attributes**: `aria-atomic`, `aria-label`, `aria-live`, `aria-pressed`.
- Provide a descriptive `aria-label` (via `Rest` or `Attributes`) whenever a trigger uses an icon without visible text.

## Responsive and performance notes

- **Responsive**: Pre-baked 90×34 Natural Earth dotted world map (DisplayList cached across frames; rebuilt only on resize/theme change) with arrival pings, 900 ms expanding rings, 2 s conversion city pill label, and hover highlight.
- **Responsive**: Responsive side-by-side / stacked (below 520 px) `Top pages` (280 ms eased width bars + 0.28 s bounce-free slide spring + hover highlight) and `Signups and upgrades` (country code chip, city, live-aging relative times).
- **Performance**: Pre-baked 90×34 Natural Earth dotted world map (DisplayList cached across frames; rebuilt only on resize/theme change) with arrival pings, 900 ms expanding rings, 2 s conversion city pill label, and hover highlight.

## API reference

Public properties and callbacks on `LiveVisitors`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `AutoPlay` | `bool` | `true` | Automatically plays the simulation/loop when mounted (default true). |
| `Connection` | `LiveVisitorsConnection` | `Live` | Stream health: Live/Connected, Connecting (placeholders), Reconnecting (warning), or Offline (danger). |
| `Count` | `int?` | `null (simulated)` | Explicit live visitor count. Leave null to play Simulation; once set, app data wins over simulation. |
| `IsPauseVisible` | `bool` | `true` | Shows the Pause/Resume toggle button. |
| `IsPaused` | `bool` | `false` | Whether updates are paused. While paused the card holds its last snapshot and stops its clock. |
| `Labels` | `LiveVisitorsLabels` | `Default` | Complete localization table for headings, statuses, relative times, country names, and screen-reader sentences. |
| `MaxEvents` | `int` | `4` | How many conversions to list (1..12, default 4). |
| `MaxPages` | `int` | `4` | How many pages to list (1..12, default 4). |
| `MotionLevelOverride` | `ArcMotionLevel?` | `Theme MotionLevel` | Per-instance Full / Reduced / Off motion compliance. |
| `Simulation` | `LiveVisitorsSimulation?` | `CreateDefault()` | Deterministic seeded traffic simulation; set explicitly to null for an empty No data card. |
| `Events` | `IReadOnlyList<LiveVisitorsEvent>?` | `null` | Explicit conversion ticker events (newest first). |
| `Pages` | `IReadOnlyList<LiveVisitorsPage>?` | `null` | Explicit top active pages (sorted busiest first, ties by path). |
| `Visitors` | `IReadOnlyList<LiveVisitorsPing>?` | `null` | Rolling window of geographic arrival pings plotted on the pre-baked Natural Earth dot matrix. |
| `OnPausedChanged` | `Action<bool>?` | `null` | Invoked when the user toggles pause via the Pause/Resume button. |
| `OnReady` | `Action<LiveVisitors>?` | `null` | Invoked when the component mounts so callers can inspect or drive it programmatically. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `AnnouncementHistory` | `IReadOnlyList<string>` | `not extracted` | Read-only announcement history state exposed by the component. |
| `BuildCount` | `int` | `not extracted` | Read-only build count state exposed by the component. |
| `DisplayedCount` | `int` | `not extracted` | Read-only displayed count state exposed by the component. |
| `DisplayedStatus` | `string` | `not extracted` | Read-only displayed status state exposed by the component. |
| `IsEmpty` | `bool` | `not extracted` | Read-only is empty state exposed by the component. |
| `IsLoopActive` | `bool` | `not extracted` | Read-only is loop active state exposed by the component. |
| `IsNarrow` | `bool` | `not extracted` | Read-only is narrow state exposed by the component. |
| `IsSimulated` | `bool` | `not extracted` | Read-only is simulated state exposed by the component. |
| `LastAnnouncement` | `string` | `not extracted` | Read-only last announcement state exposed by the component. |

## Supporting types

### `ArcMotionLevel` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Full` | `0` | Full spring physics and transitions. |
| `Reduced` | `1` | Reduced motion: quick fades, no scale/stretch springs. |
| `Off` | `2` |  |

### `LiveVisitorsConnection` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Live` | `0` | Connected: the status reads Live and its dot pulses. |
| `Connected` | `0` | Backward-compatible alias for Live. |
| `Reconnecting` | `1` | The connection dropped: the last data stays and the status shows a warning dot with Reconnecting. |
| `Offline` | `2` | The stream is offline: the last data stays and the status shows a danger dot with Offline. |
| `Connecting` | `3` | Not connected yet: placeholders hold the space of the count and the lists. |

### `LiveVisitorsEvent` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Identifies the arrival across updates. |
| `Label` | `string` | `—` | What happened, short and in the past tense ("Signed up", "Upgraded to Pro"). |
| `City` | `string` | `—` | Optional city name displayed on hover. |
| `Country` | `string` | `—` | The ISO 3166 alpha-2 country code ("DE"). It shows as a small code chip and is spelled out for screen readers. |
| `Ago` | `string` | `—` | Static relative time label used when At is not set. |
| `At` | `DateTimeOffset` | `—` | When it happened; the ticker computes and ages how long ago every second. |
| `Latitude` | `double?` | `—` | Alias for Lat (1:1 AwA.Arc property name). |
| `Longitude` | `double?` | `—` | Alias for Lon (1:1 AwA.Arc property name). |
| `Kind` | `LiveVisitorsPingKind` | `—` | A visit, or a conversion (Event/Signup/Upgrade) with a stronger ring. |
| `Flag` | `Bitmap?` | `—` | Optional decorative flag image drawn in place of the country code chip. |

### `LiveVisitorsLabels` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Title` | `string` | `—` | The accessible name of the card. |
| `Live` | `string` | `—` | The status while connected. |
| `Paused` | `string` | `—` | The status while paused. |
| `Connecting` | `string` | `—` | The status before the stream connects. |
| `Reconnecting` | `string` | `—` | The status after the connection dropped. |
| `Offline` | `string` | `—` | The status while offline. |
| `NoData` | `string` | `—` | The status word when the card has no data and no simulation. |
| `People` | `Func<int, string>` | `—` | The words after the number, pluralized from the count ("people on the site now"). |
| `PagesHeading` | `string` | `—` | The heading of the pages list. |
| `EventsHeading` | `string` | `—` | The heading of the conversions ticker. |
| `NoPages` | `string` | `—` | The pages list when no page has anyone on it. |
| `NoEvents` | `string` | `—` | The ticker before the first conversion. |
| `Pause` | `string` | `—` | The pause button's name and tooltip while live (it names the action). |
| `Resume` | `string` | `—` | The pause button's name and tooltip while paused. |
| `PausedAnnouncement` | `string` | `—` | Said politely when the person pauses. |
| `ResumedAnnouncement` | `string` | `—` | Said politely when the person resumes. |
| `SimulatedAnnouncement` | `string` | `—` | Said politely when the card plays a simulated stream. |
| `PageSentence` | `Func<string, int, string>` | `—` | A page row as read by screen readers ("/pricing, 24 people"). |
| `Ago` | `Func<TimeSpan, string>` | `—` | The short time in the ticker's right column ("now", "12s", "3m", "2h", "4d"). |
| `AgoSpoken` | `Func<TimeSpan, string>` | `—` | The time in words for screen readers ("just now", "12 seconds ago", "3 minutes ago"). |

### `LiveVisitorsPage` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Path` | `string` | `—` | The page's path ("/pricing"). It identifies the row, so a row keeps its place while its count changes. |
| `Visitors` | `int` | `—` | The people on the page right now. |

### `LiveVisitorsPing` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Identifies the arrival across updates. |
| `City` | `string` | `—` | Optional city name displayed on hover. |
| `Lat` | `double` | `—` | Latitude in degrees, north positive. The map covers 80°N to 56°S; latitudes beyond sit on its edge. |
| `Lon` | `double` | `—` | Longitude in degrees, east positive. |
| `Latitude` | `double` | `—` | Alias for Lat (1:1 AwA.Arc property name). |
| `Longitude` | `double` | `—` | Alias for Lon (1:1 AwA.Arc property name). |
| `Kind` | `LiveVisitorsPingKind` | `—` | A visit, or a conversion (Event/Signup/Upgrade) with a stronger ring. |
| `Age` | `float` | `—` | Optional initial normalized age (0–1) for legacy callers. |

### `LiveVisitorsPingKind` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Visit` | `0` | A visitor arriving: a dot with one soft ring. |
| `Signup` | `1` | A signup conversion arrival (stronger conversion dot and ring). |
| `Upgrade` | `2` | An upgrade conversion arrival (stronger conversion dot and ring). |
| `Event` | `3` | A conversion arrival (1:1 AwA.Arc event kind; stronger dot and ring). |

### `LiveVisitorsSimulation` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Cities` | `IReadOnlyList<LiveVisitorsSimulationCity>` | `—` | The cities people come from. |
| `SitePages` | `IReadOnlyList<LiveVisitorsSimulationPage>` | `—` | The pages of the site, with their share of the people on it. |
| `Conversions` | `IReadOnlyList<LiveVisitorsSimulationConversion>` | `—` | The conversions the ticker shows (signups, upgrades), with how often each happens. |
| `TypicalCount` | `int` | `—` | About how many people are on the site: the count starts there and wanders within about 15% of it. |
| `Seed` | `int` | `—` | Seeds the traffic: the same seed and data play the same stream. |
| `Time` | `double` | `—` | Numeric value supplied by the consuming application. |
| `Count` | `int` | `—` | People on the site right now. |
| `Pages` | `IReadOnlyList<LiveVisitorsPage>` | `—` | The pages with people on them, busiest first. |
| `Visitors` | `IReadOnlyList<LiveVisitorsPing>` | `—` | The arrivals of the last six seconds, newest first. |
| `Events` | `IReadOnlyList<LiveVisitorsEvent>` | `—` | The recent conversions, newest first. |

### `LiveVisitorsSimulationCity` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Name` | `string` | `—` | The city's name, shown in the ticker. |
| `Country` | `string` | `—` | The ISO 3166 alpha-2 country code ("DE"). |
| `Latitude` | `double` | `—` | Latitude in degrees, north positive. |
| `Longitude` | `double` | `—` | Longitude in degrees, east positive. |
| `Weight` | `int` | `—` | How much of the traffic comes from here, relative to the other cities. |

### `LiveVisitorsSimulationConversion` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Label` | `string` | `—` | What happened, short and in the past tense ("Signed up"). |
| `Weight` | `int` | `—` | How much of the traffic comes from here, relative to the other cities. |

### `LiveVisitorsSimulationPage` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Path` | `string` | `—` | The page's path ("/pricing"). |
| `Weight` | `int` | `—` | How much of the traffic comes from here, relative to the other cities. |

## Related

- [Agent status](/arc/agent-status): Compact live agent activity status pill.
- [Tool call](/arc/tool-call): Expandable structured tool invocation arguments & result card.
- [Agent plan](/arc/agent-plan): Step-by-step executable agent plan checklist.
- [Agent timeline](/arc/agent-timeline): Chronological trace of agent steps, latency and tokens.
- [Context window](/arc/context-window): Token budget meter visualizing system, prompt and history usage.

## Source

- `src/AwA.Arc.Special.Growth/Ai/LiveVisitors.cs`
- NuGet package: `AwAUI.Arc.Special.Ai`
