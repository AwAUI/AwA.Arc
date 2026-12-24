---
title: "Stretch refresh"
summary: "A pull-to-refresh feed card: rows spread apart as you pull, a center-growing indicator line stretches until release arms a refresh, then runs while new entries drop in."
---

<Demo name="StretchRefresh" />

## When to use

`StretchRefresh` is an activity feed card that refreshes when pulled down past its top threshold. A header with `Title`, a rise-swapping `Subtitle`, and a 36 px round refresh button sits above a muted well covered by the scrollable surface sheet of rows. Pulling down at the top of the feed (via mouse drag, touch, pen, or wheel/trackpad scrolling up) moves the sheet under rubber-band resistance `280·d / (d + 400)`, peels its top corners to 26 px, spreads rows apart (`index · tension · 0.05`), and grows a 72 × 3 pill indicator line from its center until it reaches full width at `Threshold`. Releasing past `Threshold` rests the sheet at 60 px while `RefreshHandler` runs; on completion a stroke-drawn check (or cross on error) announces the result as new rows drop in and surviving rows FLIP-slide smoothly to their new positions.

- **Activity feeds, inboxes, and deployment queues** where fresh items arrive at the top and users pull periodically to check.
- **Cross-input refresh panels** responding consistently to mouse drag, touch, pen, upward wheel/trackpad overscroll, and the header button.
- **Feeds where refresh outcomes matter**: the indicator announces concise results (`"3 new updates"`) both visually and to screen readers.

## When not to use

- **Static content that never refreshes**: use a standard list or [Table](/arc/table).
- **Paging backward through older entries**: use [Pagination](/arc/pagination).
- **A fixed chronological history with milestone markers**: use [Timeline](/arc/timeline).
- **Self-updating live streams or chat logs** that push items continuously: pulling implies stale data awaiting manual sync.

## Usage

Install `AwAUI.Arc.Special` and register Arc theme tokens and special motion controls once during application startup:

```bash
dotnet add package AwAUI.Arc.Special
```

```csharp
ArcTheme.Register();
AwA.Arc.Special.ArcSpecialMotionControls.Register();
// On your UIRoot mount:
ArcTheme.Attach(root);
```

Set `Title`, `ItemsSource`, and `RefreshHandler` (`Func<CancellationToken, Task<string?>>?`), plus an explicit `Height` (or sized parent) so the feed scrolls inside the card. Inside `RefreshHandler`, insert new items into your collection *before* returning a short summary string (`null` or empty displays `Labels.Done`, while throwing transitions to `Failed` with `Labels.Error`). Provide `ItemKeySelector` and `ItemTemplate` for custom row types so surviving rows animate cleanly via FLIP.

### Declarative `.awaui`

```xml
@using AwA.Arc.Special

<StretchRefresh Title="Northbeam activity"
                Subtitle="@_subtitle"
                ItemsSource="@_items"
                RefreshHandler="@HandleRefreshAsync"
                MaxWidth="376"
                Height="368" />
```

### Programmatic C#

```csharp
using System.Collections.ObjectModel;
using AwA.Arc.Special;
using AwAUI.UI;

var builds = new ObservableCollection<BuildItem>(initialBuilds);

var feed = new StretchRefresh
{
    Title = "Deploy queue",
    Subtitle = $"{builds.Count} builds waiting",
    ItemsSource = builds,
    ItemKeySelector = item => ((BuildItem)item).Id,
    ItemTemplate = item => new Text(((BuildItem)item).Name),
    Width = 340f,
    Height = 340f,
    RefreshHandler = async ct =>
    {
        var fresh = await api.FetchNewAsync(ct);
        foreach (var entry in fresh.Reverse())
        {
            builds.Insert(0, entry);
        }
        return fresh.Count == 1 ? "1 new build" : $"{fresh.Count} new builds";
    },
    OnRefreshCompletedDetail = e =>
    {
        if (e.IsFailed && e.Error is not null) log.Warn(e.Error);
    },
};
```

### Anatomy and states

1. **Header**: `Title`, rise-swapping `Subtitle`, and a 36 px round refresh button whose glyph spins while refreshing and swaps to a check or cross on completion.
2. **Well**: muted reveal cavity behind the sheet containing the 72 × 3 pill meter and status label (`Labels.PullHint`, `Labels.ReleaseHint`, `Labels.Refreshing`, and outcome).
3. **Sheet**: surface-colored row container whose top corners peel from subtle to 26 px as tension builds.
4. **Rows**: rendered via `ItemTemplate` (or `StretchRefreshActivityRow` for `StretchRefreshActivity` items).

| State | What shows |
| --- | --- |
| `Idle` | Sheet covers the well; indicator is hidden |
| `Pulling` | Gap opens; muted meter line grows from center; `"Pull to refresh"` |
| `Armed` | Pull exceeds `Threshold`: line stretches past full length and turns foreground ink; `"Release to refresh"` |
| `Refreshing` | Sheet rests 60 px down; 40% segment runs back and forth; header glyph spins; `"Refreshing"` |
| `Done` | Line shrinks away; stroke-drawn check and result show; new rows drop in; sheet springs back |
| `Failed` | Line shrinks away; danger cross and `Labels.Error` show until the sheet settles |

### Best practices

- Insert new items into `ItemsSource` *before* returning from `RefreshHandler` so the check mark, result text, and staggered row entrance choreograph together.
- Provide a stable `ItemKeySelector` (or `StretchRefreshActivity.Id`) so unchanged rows FLIP-slide smoothly instead of re-entering as new.
- Keep feeds bounded to one or two screens—rows are intentionally unvirtualized so every visible row spreads proportionally with pull tension.

## Motion

- Pulling maps 1:1 through rubber-band resistance `280·d / (d + 400)` while each row shifts down by `index · tension · 0.05` and top corners peel to `26 px`.
- Crossing `Threshold` springs the meter scale to `1.12` and blends fill to foreground ink over `160 ms`.
- Releasing springs the sheet to `60 px` (`0.4 s` critically damped) while a `40%` segment travels back and forth (`700 ms` per pass) and the header icon rotates every `0.85 s`.
- On completion, the meter shrinks to `0.4` (`180 ms`), a checkmark draws over `320 ms`, surviving rows FLIP-slide on a smooth spring, new rows drop `16 px` out of soft blur (`100 ms` delay, `60 ms` stagger), and the sheet returns after `1.21 s`.
- Honors `ArcThemeManager.MotionLevel` (or `MotionLevelOverride`): **Full** plays full springs, over-stretch, FLIP slides, and blur drops; **Reduced** keeps pointer pull and row spread, jumps sheet rests, breathes opacity (`1.8 s`) on the static refreshing segment and header glyph, and fades new rows; **Off** keeps pull tracking and swaps text/rows immediately.

## Accessibility and keyboard

- Header button provides keyboard and switch access (`aria-label` = `Labels.RefreshButton`) and ignores clicks while busy without losing focus.
- Feed region exposes `Title` for screen readers and scrolls natively via arrow keys, `PageUp`, `PageDown`, `Home`, and `End`.
- Status announcements (`"Refreshing"` and `ResultText`) update politely in a live status region, while activity rows surface unread badges and readable text.

### Keyboard interaction

| Key | Action |
| --- | --- |
| `Tab` / `Shift+Tab` | Moves focus between the header refresh button and the scrollable feed region. |
| `Enter` / `Space` on button | Starts a refresh programmatically (`StretchRefreshTrigger.Button`). |
| `ArrowUp` / `ArrowDown` / `PageUp` / `PageDown` / `Home` / `End` | Scrolls the activity sheet inside the feed viewport. |

## Responsive and performance notes

- Fills available width up to `MaxWidth` (`376 px` default when `Width` is unset) and scrolls inside `Height` (`368 px` default).
- When `Narrow` is `true` or viewport width is `<= 475 px`, the card drops its outer border, corners, and backdrop for edge-to-edge mobile layout.
- All continuous motion runs via `DrawingSurfaceElement.InvalidatePaint()` and imperative `SetStyleOverride` with zero per-frame DOM rebuilds.

## API reference

Public properties, callbacks, events, methods, and read-only state on `StretchRefresh`:

| Property / Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Title` | `string` | `"Northbeam activity"` | Feed heading and accessible region name. |
| `Subtitle` | `string?` | `"Updated 12 min ago"` | Short status below `Title`; changes animate upward. |
| `ItemsSource` | `IEnumerable?` | `null` | Feed items (newest first); animates `INotifyCollectionChanged` updates. |
| `Items` | `IReadOnlyList<StretchRefreshActivity>?` | `null` | Legacy activity list; prefer `ItemsSource` for observable collections. |
| `ItemKeySelector` | `Func<object, object>?` | `null` | Stable key selector for FLIP row tracking; defaults to `StretchRefreshActivity.Id` or item reference. |
| `ItemTemplate` | `Func<object, Node>?` | `null` | Custom row builder; `null` uses `StretchRefreshActivityRow` or plain text. |
| `Threshold` | `float` | `72` | Pull distance in px (after resistance) required to arm a refresh. |
| `RefreshHandler` | `Func<CancellationToken, Task<string?>>?` | `null` | Async refresh handler returning result text (`null`/empty uses `Labels.Done`); throwing enters `Failed`. |
| `OnRefresh` | `Func<IReadOnlyList<StretchRefreshActivity>?>?` | `null` | Legacy synchronous refresh callback returning newly prepended activities. |
| `OnRefreshCompleted` | `Action<int>?` | `null` | Legacy completion callback receiving count of prepended items. |
| `OnRefreshStarted` | `Action<StretchRefreshStartedEventArgs>?` | `null` | Invoked when a refresh begins (also exposed via `RefreshStarted` event). |
| `OnRefreshCompletedDetail` | `Action<StretchRefreshCompletedEventArgs>?` | `null` | Invoked when refresh completes or fails (also exposed via `RefreshCompleted` event). |
| `Labels` | `StretchRefreshLabels` | `StretchRefreshLabels` | Localized strings for pull hints, status text, and refresh button name. |
| `SimulatedLatency` | `TimeSpan` | `1150 ms` | Simulated duration used by the built-in sample feed when no custom handler is supplied. |
| `Width` | `float?` | `null` | Optional fixed width in logical pixels. |
| `MaxWidth` | `float?` | `null` | Optional maximum width (`376 px` default when `Width` is `null`). |
| `Height` | `float?` | `null` | Optional feed height (`368 px` default). |
| `Narrow` | `bool?` | `null` | Forces frameless narrow mode (`null` auto-enables at viewport width `<= 475 px`). |
| `MotionLevelOverride` | `ArcMotionLevel?` | `null` | Optional per-instance motion level override. |
| `OnReady` | `Action<StretchRefresh>?` | `null` | Invoked on mount so callers can call `RefreshAsync()` or `Reset()`. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Style` | `string?` | `null` | Additional inline CSS styles on the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `State` | `StretchRefreshState` | `Idle` | Read-only current pull/refresh state. |
| `IsRefreshing` | `bool` | `false` | Read-only flag: `true` while `RefreshHandler` is executing. |
| `IsBusy` | `bool` | `false` | Read-only flag: `true` from refresh start until sheet settles back to `Idle`. |
| `PullOffset` | `double` | `0` | Read-only current sheet offset in logical px (`0` at rest, `60` while refreshing). |
| `Tension` | `double` | `0` | Read-only current row-spread tension factor. |
| `TrackScale` | `double` | `1` | Read-only meter track scale (`1` normal, `1.12` armed, `0.4` shrunk). |
| `RunPosition` | `double` | `0` | Read-only position of the running segment (`0..1.5`). |
| `RunPulse` | `double` | `1` | Read-only reduced-motion breathing opacity of the running segment. |
| `SpinAngle` | `double` | `0` | Read-only rotation angle (degrees) of the header refresh glyph. |
| `HasBuiltinChanges` | `bool` | `false` | Read-only flag indicating whether the built-in sample feed has been updated. |

Public methods: `Task<bool> RefreshAsync()` and `void Reset()`.

## Supporting types

### `StretchRefreshState` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Idle` | `0` | At rest with the sheet covering the well. |
| `Pulling` | `1` | Sheet is pulled downward, still below `Threshold`. |
| `Armed` | `2` | Pull passed `Threshold`; releasing triggers a refresh. |
| `Refreshing` | `3` | Refresh work is running; sheet rests at 60 px while the meter runs. |
| `Done` | `4` | Refresh succeeded; checkmark and result text display while new rows enter. |
| `Failed` | `5` | Refresh failed; danger cross and `Labels.Error` show until settled. |

### `StretchRefreshTrigger` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Pull` | `0` | Mouse, pen, or touch drag released past `Threshold`. |
| `Wheel` | `1` | Scroll wheel or trackpad overscroll at the top of the feed going idle past `Threshold`. |
| `Button` | `2` | Header refresh button activated by pointer, `Enter`, or `Space`. |
| `Code` | `3` | Imperative call to `RefreshAsync()`. |

### `StretchRefreshActivityTone` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Neutral` | `0` | Neutral receipt glyph (e.g., payment or invoice event). |
| `Success` | `1` | Green circled check glyph (e.g., passing build or completed job). |
| `Danger` | `2` | Red circled cross glyph (e.g., failed build or rejected action). |
| `Person` | `3` | Circular OKLCH gradient avatar generated for `Actor`. |

### `StretchRefreshLabels` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `PullHint` | `string` | `"Pull to refresh"` | Hint below the meter while `Pulling`. |
| `ReleaseHint` | `string` | `"Release to refresh"` | Hint below the meter once `Armed`. |
| `Refreshing` | `string` | `"Refreshing"` | Status text shown and announced during `Refreshing`. |
| `Done` | `string` | `"Up to date"` | Default result text when `RefreshHandler` returns `null` or empty. |
| `Error` | `string` | `"Couldn't refresh"` | Result text shown and announced when `RefreshHandler` throws. |
| `RefreshButton` | `string` | `"Refresh"` | Accessible `aria-label` of the header refresh button. |

### `StretchRefreshStartedEventArgs` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Trigger` | `StretchRefreshTrigger` | `—` | Input source that initiated the refresh cycle. |

### `StretchRefreshCompletedEventArgs` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Trigger` | `StretchRefreshTrigger` | `—` | Input source that initiated the refresh cycle. |
| `ResultText` | `string` | `—` | Final result or error label displayed and announced. |
| `Error` | `Exception?` | `—` | Exception thrown by `RefreshHandler`, or `null` on success. |
| `IsFailed` | `bool` | `—` | `true` when the cycle ended in `Failed`. |

### `StretchRefreshActivity` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Stable unique key used for FLIP tracking across refreshes. |
| `Actor` | `string` | `—` | Person or system initiating the activity. |
| `Action` | `string` | `—` | Verb phrase describing what occurred. |
| `Target` | `string?` | `null` | Optional object or resource affected by the action. |
| `Meta` | `string?` | `null` | Secondary timestamp or contextual metadata line. |
| `Quote` | `string?` | `null` | Optional quoted comment or snippet block. |
| `Tone` | `StretchRefreshActivityTone` | `Person` | Visual avatar or status icon treatment. |
| `IsUnread` | `bool` | `false` | Shows the accent unread dot beside the row when `true`. |
| `AvatarSeed` | `int` | `0` | Seed generating the deterministic OKLCH avatar gradient. |
| `PhotoSeed` | `int?` | `null` | Optional seed rendering an inline 4:3 attachment image. |
| `Sentence` | `string` | `—` | Computed readable activity sentence combining `Actor`, `Action`, and `Target`. |

### `ArcMotionLevel` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Full` | `0` | Full pull resistance, row spread, over-stretch spring, FLIP slide, and blur drop-in. |
| `Reduced` | `1` | Reduced motion: keeps pull and row spread, jumps sheet rests, and breathes opacity while refreshing. |
| `Off` | `2` | Disables motion: keeps pull tracking while snapping text and rows immediately. |

## Related

- [Timeline](/arc/timeline): Fixed chronological history of events with milestone markers.
- [Pagination](/arc/pagination): Page controls for navigating older records.
- [Skeleton](/arc/skeleton): Placeholder bars while initial feed data loads.
- [Black hole](/arc/black-hole): Gravitational delete transition for removing rows from a list.

## Source

- `src/AwA.Arc.Special.Motion/Loaders/StretchRefresh.cs`
- NuGet package: `AwAUI.Arc.Special`
