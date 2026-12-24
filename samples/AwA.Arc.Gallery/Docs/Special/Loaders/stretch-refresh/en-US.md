---
title: "Stretch refresh"
summary: "Elastic pull-down stretch-to-refresh spring indicator."
---

<Demo name="StretchRefresh" />

## When to use

`StretchRefresh` — Elastic pull-down stretch-to-refresh spring indicator.

- Use when you need elastic pull-down stretch-to-refresh spring indicator.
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
AwA.Arc.Special.ArcSpecialMotionControls.Register();
// On your UIRoot mount:
ArcTheme.Attach(root);
```

## Anatomy and states

`StretchRefresh` renders custom geometry through AwAUI's retained drawing surface (`DrawingSurface` / `PaintSurface`), updating automatically when theme tokens or DPI change.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- Elastic pull-down stretch-to-refresh spring indicator.
- Releasing past it runs RefreshHandler (or OnRefresh / built-in sample feed): the sheet rests at 60 px, the line runs back and forth, and the header glyph spins; on completion the result shows with a stroke-drawn check (or cross on failure), new rows drop in staggered while surviving rows FLIP-slide, and the sheet springs back.
- All continuous animations (pull, spring return, peel radius, meter fill/run/over-stretch, header icon spin/swap, status mark stroke-draw, row spread, FLIP slide, and row entrance) run via DrawingSurface + InvalidatePaint and imperative SetStyleOverride with ZERO per-frame DOM rebuilds.
- Honors `ArcThemeManager.MotionLevel`: **Full** plays spring/transition motion, **Reduced** falls back to short crossfades without spatial movement, and **Off** snaps immediately.
- Drives time-based animations through AwAUI's `UIClock` so timing stays deterministic across desktop, headless tests, and browser frames.

## Accessibility and keyboard

- Preserves semantic contrast via OKLCH theme tokens across Light and Dark appearances and displays clear keyboard focus rings.
- Provide a descriptive `aria-label` (via `Rest` or `Attributes`) whenever a trigger uses an icon without visible text.

## Responsive and performance notes

- **Responsive**: Pulling the sheet down at the top of the feed (mouse, pen, touch, or wheel/trackpad scrolling up) moves it with rubber-band resistance `280·d / (d + 400)` while the sheet's top corners peel to 26 px, rows spread apart (`index · tension · 0.05`), and a 72 × 3 pill line grows from its centre until it reaches full length exactly at Threshold.

## API reference

Public properties and callbacks on `StretchRefresh`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Height` | `float?` | `null` | Optional height in logical pixels (defaults to 368 px). |
| `Labels` | `StretchRefreshLabels` | `StretchRefreshLabels` | Label and localization strings consumed by the component. |
| `MaxWidth` | `float?` | `null` | Optional max width in logical pixels (defaults to 376 px when Width is unset). |
| `MotionLevelOverride` | `ArcMotionLevel?` | `null` | Optional motion level override (Full, Reduced, or Off). |
| `Narrow` | `bool?` | `null` | Optional override forcing frameless narrow mode (auto-enabled when viewport width <= 475 px). |
| `SimulatedLatency` | `TimeSpan` | `TimeSpan` | Simulated latency used when neither RefreshHandler nor custom async timing is supplied (default 1150 ms). |
| `Subtitle` | `string?` | `"Updated 12 min ago"` | A short status under the heading, such as "Updated 12 min ago". Changes rise in. |
| `Threshold` | `float` | `72` | The pull, in px after resistance, that arms a refresh (72 by default). |
| `Title` | `string` | `"Northbeam activity"` | The heading above the feed; also names the feed region for screen readers. |
| `Width` | `float?` | `null` | Optional fixed width in logical pixels. |
| `Items` | `IReadOnlyList<StretchRefreshActivity>?` | `null` | Backwards-compatible activity list; prefer ItemsSource for generic or observable collections. |
| `ItemsSource` | `IEnumerable?` | `null` | The rows, newest first. Supports any IEnumerable and animates INotifyCollectionChanged updates. |
| `ItemKeySelector` | `Func<object, object>?` | `null` | Stable key for each item across refreshes. Null defaults to Id or the item itself. |
| `ItemTemplate` | `Func<object, Node>?` | `null` | Custom row builder. When null, StretchRefreshActivity renders as StretchRefreshActivityRow and other items as text. |
| `OnReady` | `Action<StretchRefresh>?` | `null` | Callback invoked on mount with this instance for imperative control (RefreshAsync, Reset). |
| `OnRefresh` | `Func<IReadOnlyList<StretchRefreshActivity>>?` | `null` | Backwards-compatible synchronous refresh callback returning newly prepended activities. |
| `OnRefreshCompleted` | `Action<int>?` | `null` | Backwards-compatible completion callback receiving the number of prepended items. |
| `OnRefreshCompletedDetail` | `Action<StretchRefreshCompletedEventArgs>?` | `null` | Raised when a refresh completes (or fails), with the result text or exception. |
| `OnRefreshStarted` | `Action<StretchRefreshStartedEventArgs>?` | `null` | Raised when a refresh starts, before the handler runs. |
| `RefreshHandler` | `Func<CancellationToken, Task<string>>?` | `null` | Official async refresh handler. Update ItemsSource before returning a short result string (null/empty uses Done). Throwing enters Failed. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `Style` | `string?` | `null` | Additional inline style declarations applied to the component root. |
| `HasBuiltinChanges` | `bool` | `not extracted` | Read-only has builtin changes state exposed by the component. |
| `IsBusy` | `bool` | `not extracted` | Read-only is busy state exposed by the component. |
| `IsRefreshing` | `bool` | `not extracted` | Read-only is refreshing state exposed by the component. |
| `PullOffset` | `double` | `not extracted` | Read-only pull offset state exposed by the component. |
| `RunPosition` | `double` | `not extracted` | Read-only run position state exposed by the component. |
| `RunPulse` | `double` | `not extracted` | Read-only run pulse state exposed by the component. |
| `SpinAngle` | `double` | `not extracted` | Read-only spin angle state exposed by the component. |
| `State` | `StretchRefreshState` | `not extracted` | Read-only state state exposed by the component. |
| `Tension` | `double` | `not extracted` | Read-only tension state exposed by the component. |
| `TrackScale` | `double` | `not extracted` | Read-only track scale state exposed by the component. |

## Supporting types

### `ArcMotionLevel` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Full` | `0` | Full spring physics and transitions. |
| `Reduced` | `1` | Reduced motion: quick fades, no scale/stretch springs. |
| `Off` | `2` |  |

### `StretchRefreshActivity` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Stable identifier for the model instance. |
| `Actor` | `string` | `—` | Text data supplied by the consuming application. |
| `Action` | `string` | `—` | Text data supplied by the consuming application. |
| `Target` | `string?` | `—` | Text data supplied by the consuming application. |
| `Meta` | `string?` | `—` | Text data supplied by the consuming application. |
| `Quote` | `string?` | `—` | Text data supplied by the consuming application. |
| `Tone` | `StretchRefreshActivityTone` | `—` | Structured data supplied by the consuming application. |
| `IsUnread` | `bool` | `—` | Boolean state or feature flag supplied by the consuming application. |
| `AvatarSeed` | `int` | `—` | Numeric value supplied by the consuming application. |
| `PhotoSeed` | `int?` | `—` | Structured data supplied by the consuming application. |
| `Sentence` | `string` | `—` | Text data supplied by the consuming application. |

### `StretchRefreshActivityTone` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Neutral` | `0` | A neutral receipt glyph (a payment, an invoice). |
| `Success` | `1` | A green circled check (a passing build, a finished job). |
| `Danger` | `2` | A red circled cross (a failed build, a rejected payment). |
| `Person` | `3` | A round avatar for Actor (a generated OKLCH gradient). |

### `StretchRefreshCompletedEventArgs` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Trigger` | `StretchRefreshTrigger` | `—` | What started the refresh. |
| `ResultText` | `string` | `—` | The text the indicator shows and the status region announces: the handler's result, or the done or error label. |
| `Error` | `Exception?` | `—` | The exception the refresh handler threw, or null when it succeeded. |
| `IsFailed` | `bool` | `—` | Boolean state or feature flag supplied by the consuming application. |

### `StretchRefreshLabels` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `PullHint` | `string` | `—` | The hint under the line while pulling: "Pull to refresh". |
| `ReleaseHint` | `string` | `—` | The hint once the pull is past the threshold: "Release to refresh". |
| `Refreshing` | `string` | `—` | Shown and announced while the refresh runs: "Refreshing". |
| `Done` | `string` | `—` | The result when the refresh handler returns no text: "Up to date". |
| `Error` | `string` | `—` | The exception the refresh handler threw, or null when it succeeded. |
| `RefreshButton` | `string` | `—` | The accessible name of the refresh button: "Refresh". |

### `StretchRefreshStartedEventArgs` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Trigger` | `StretchRefreshTrigger` | `—` | What started the refresh. |

### `StretchRefreshState` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Idle` | `0` | At rest: the sheet covers the well. |
| `Pulling` | `1` | Being pulled, not yet far enough to refresh on release. |
| `Armed` | `2` | Pulled past Threshold: letting go starts a refresh. |
| `Refreshing` | `3` | Shown and announced while the refresh runs: "Refreshing". |
| `Done` | `4` | The result when the refresh handler returns no text: "Up to date". |
| `Failed` | `5` | The work failed; the error label shows until the sheet has settled again. |

### `StretchRefreshTrigger` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Pull` | `0` | A mouse, pen or touch pull released past the threshold. |
| `Wheel` | `1` | A wheel or trackpad pull at the top of the feed that went idle past the threshold. |
| `Button` | `2` | The refresh button (pointer, Enter or Space). |
| `Code` | `3` | A call to RefreshAsync. |

## Related

- [Black hole](/arc/black-hole): Gravitational lensing spacetime grid, conic accretion disk, photon ring & spiral ingestion.
- [Shatter button](/arc/shatter-button): Delete button that breaks its row into falling Voronoi glass shards, closes the gap and reassembles on undo.
- [Arming switch](/arc/arming-switch): Guarded two-step safety arming switch for critical actions.
- [Celebrate button](/arc/celebrate-button): Confetti-bursting milestone confirmation button.
- [Charge session](/arc/charge-session): EV/battery charging progress session readout with pulse.

## Source

- `src/AwA.Arc.Special.Motion/Loaders/StretchRefresh.cs`
- NuGet package: `AwAUI.Arc.Special`
