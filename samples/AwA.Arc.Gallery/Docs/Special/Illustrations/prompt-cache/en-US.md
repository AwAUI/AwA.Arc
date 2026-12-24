---
title: "Prompt cache"
summary: "Requests that share a prompt prefix read it from the KV cache instead of reprocessing it, rolling down token counts, input cost, and time to first token."
---

<Demo name="PromptCache" />

## When to use

`PromptCache` illustrates prompt prefix caching through a short simulated story. Up to four requests share one stable prefix (tool schemas, instructions, documents, or conversation history) and append a new user message at the end. Request 1 processes every segment and writes the prefix into the cache panel while a time-to-live (TTL) ring fills and starts counting down; subsequent requests read the prefix under a passing light band, process only their new message, and reset the TTL ring. All token prices, counts, and time-to-first-token estimates are illustrative—not live telemetry from a real cache.

- **API and SDK documentation**: Introduce cache breakpoints and prefix ordering before readers write code, showing how an unchanged prefix cuts cost and latency.
- **Pricing and billing pages**: Explain the three-tier pricing model (`InputPrice`, `CacheWritePrice`, `CacheReadPrice`) alongside a live TTL countdown using your own rates.
- **AI product onboarding**: Use the built-in prefix-edit toggle (`ChangeSegmentId`) to prove why changing an early segment invalidates everything after it while appending at the end stays cheap.
- **Engineering blogs and talks**: Highlight the first-token speedup (`TTFT`) and cumulative round savings in an interactive loop.

## When not to use

- **Reporting real production cache hit rates**: Use [Line chart](/arc/line-chart) or [Bar chart](/arc/bar-chart) backed by your telemetry metrics.
- **Tracking live quota consumption**: Use [Usage meter](/arc/usage-meter) to show actual share of a billing or token limit.
- **Listing real request logs and costs**: Use [Data grid](/arc/data-grid) for searchable request-by-request tables.
- **Explaining other inference mechanics**: Use [Speculative decoding](/arc/speculative-decoding) for draft-and-verify speedup or [Agent loop](/arc/agent-loop) for iterative tool-calling loops.

## Usage

Install `AwAUI.Arc.Special` and register the theme and Special visuals controls once at startup:

```bash
dotnet add package AwAUI.Arc.Special
```

```csharp
ArcTheme.Register();
AwA.Arc.Special.ArcSpecialVisualsControls.Register();
// On your UIRoot mount:
ArcTheme.Attach(root);
```

With no `Segments` or `Requests` set, `PromptCache` plays the built-in freight-support assistant story (`Nimbus 4 Pro`, 5-minute TTL, four questions sharing a `45.5K`-token prefix).

```xml
@using AwA.Arc.Special

<PromptCache Title="Review bot cache"
             TtlSeconds="3600"
             ChangeSegmentId="style" />
```

Pass custom `Segments`, `Requests`, `Model`, `Pricing`, `FirstTokenEstimator`, and event callbacks in C#:

```csharp
using AwA.Arc;
using AwA.Arc.Special;

var cache = new PromptCache
{
    Title = "Review bot cache",
    TtlSeconds = 3600,
    ChangeSegmentId = "style",
    Model = new PromptCacheModel("Quill 2 Mini", ArcIcons.Sparkles),
    Pricing = new PromptCachePricing
    {
        InputPrice = 1.20,
        CacheWritePrice = 2.40,
        CacheReadPrice = 0.12,
    },
    Segments =
    [
        new("repo", "Repository map", 7_400),
        new("style", "Style guide", 1_800),
        new("diff", "Open diff", 21_500),
    ],
    Requests =
    [
        new("Flag any unchecked null returns in the parser", 140, 0),
        new("Suggest a clearer name for the retry helper", 90, 64),
        new("Does the new migration need a rollback step?", 210, 118),
    ],
    FirstTokenEstimator = (processed, cached) => 0.25 + processed / 60_000.0 + cached / 900_000.0,
    OnRequestResult = r => Console.WriteLine($"#{r.Index + 1} {r.Kind}: ${r.Cost:0.0000} (vs ${r.UncachedCost:0.0000})"),
    OnExpired = () => Console.WriteLine("Cache expired."),
};
```

### Anatomy and arithmetic

1. **Header**: `Title`, `Model` mark/name (`HideModel` hides it), TTL note (e.g., `"5-minute cache"`), and Play/Pause, Step, and Restart buttons (`AreControlsVisible`).
2. **Legend & Requests**: Color-coded prefix segments (`sqrt`-scaled bars so short messages remain visible next to large contexts), plus one row per request showing simulated send time, status, processed tokens, input cost, and time to first token (`TTFT`).
3. **Cache panel**: A draining TTL ring (`Empty`, `Writing`, `Reading`, countdown, or `Expired`), cached prefix bar, cached token count, and per-million-token prices.
4. **Footer**: Cumulative input cost vs. uncached baseline, average hit TTFT speedup, and the `ChangeSegmentId` edit toggle (`null` or unmatched ID hides the toggle).

With prefix tokens `P`, message tokens `m`, and per-token prices:

- **Write (cold or expired)**: reads `0`, writes `P`, processes `P + m`, costs `P × write + m × input`.
- **Hit**: reads `P`, writes `0`, processes `m`, costs `P × read + m × input` and resets TTL.
- **Partial hit at segment `k`**: reads segments before `k`, rewrites from `k` onward, and draws a warning break line before segment `k`.

### Playback, stepping, and imperative control

Use `OnReady` to capture the live `PromptCache` instance and call `Play()`, `Pause()`, `StepForward()`, `Restart()`, `SetSpeed(double)`, `SetChangeArmed(bool)`, `AdvanceStory(double)`, or `JumpToEnd()`. `StepForward()` pauses and sends exactly one request; `Restart()` empties the cache while preserving the current play/pause state.

### Composition and design tokens

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`.

Tokens referenced by this component: `--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`.

## Responsive behavior

`PromptCache` lays itself out from its own content width (`PromptCacheWidthMode`, max card width `744px` or fixed via `Width`):

- **Wide (`≥ 660px` content width)**: Cache panel sits beside the request rows.
- **Narrow (`480px–659px` content width)**: Cache panel moves above the request rows as a horizontal strip while segment flight continues from rows into the cache.
- **Compact (`< 480px` content width)**: Each request spans three lines (title/status, bar, and three equal metric columns), statistics stack, and the edit toggle stretches full width; below `260px` playback buttons wrap beneath the title.

## Motion

- Driven by `UIClock` onto a single `DrawingSurface` with zero per-frame DOM rebuilds (~`10s` per round in Full motion: `1.1s` segment sweep, `460ms` ease-out write flight, `520ms` read light band, `420ms` rolling numbers, and `4.2s` idle TTL drain).
- Honors `ArcThemeManager.MotionLevel` and `MotionLevelOverride`. Under **Reduced** or **Off**, the card opens directly on a finished round; Play and Step still work in place without sweeps, light bands, flights, or rolling numbers.

## Accessibility and keyboard

- The card is named by `Title` and identifies itself as a simulation with sample prices; each request row announces a single clear sentence combining timestamp, message, outcome, cached/processed tokens, cost, and TTFT.
- A polite live region announces user-triggered stepping, edit toggle changes, pausing, and restarting without interrupting autonomous playback.
- Color is paired with icons, text badges, and distinct solid vs. tinted outlines.

| Key | Action |
| --- | --- |
| `Tab` / `Shift+Tab` | Move between Play/Pause, Step, Restart, and the prefix-edit toggle |
| `Enter` / `Space` | Activate Play/Pause, send the next request, restart, or arm/disarm the prefix edit |

## API reference

Public properties and callbacks on `PromptCache`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `AreControlsVisible` | `bool` | `true` | Shows or hides header Play/Pause, Step, and Restart buttons. |
| `AutoPlay` | `bool` | `true` | Starts playback automatically on mount in Full motion. |
| `ChangeSegmentId` | `string?` | `"rules"` | ID of the segment invalidated by the edit toggle (`null` hides the toggle). |
| `HideModel` | `bool` | `false` | Hides the model mark and name from the card header when `true`. |
| `IsChangeArmed` | `bool` | `false` | Initial or controlled armed state of the prefix-edit toggle. |
| `IsLooping` | `bool` | `true` | Starts a new round automatically after the cache expires. |
| `Labels` | `PromptCacheLabels` | `PromptCacheLabels` | Localization strings and formatters for headers, columns, statuses, and panels. |
| `Model` | `PromptCacheModel?` | `null` | Structured model descriptor (name, SVG mark, color). Overrides `ModelName`. |
| `ModelName` | `string` | `"Nimbus 4 Pro"` | Model name shown in the header when `Model` is `null`. |
| `MotionLevelOverride` | `ArcMotionLevel?` | `null` | Optional per-instance motion level override (e.g., `ArcMotionLevel.Reduced`). |
| `PlaybackLabels` | `PromptCachePlaybackLabels` | `PromptCachePlaybackLabels` | Labels for Play, Pause, Replay, Step, and Restart buttons. |
| `Pricing` | `PromptCachePricing?` | `null` | Per-million-token pricing (`$3.00` / `$3.75` / `$0.30` when `null`). |
| `Speed` | `double` | `1` | Story playback speed multiplier (`0..4`). |
| `Title` | `string` | `"Prompt cache"` | Accessible card heading. |
| `Ttl` | `double?` | `null` | Optional alias for `TtlSeconds`. |
| `TtlSeconds` | `double` | `300` | Simulated cache lifetime in seconds after its last use. |
| `Width` | `float?` | `null` | Optional fixed card width in pixels (e.g., `420` for narrow layout). |
| `Requests` | `IReadOnlyList<PromptCacheRequest>?` | `null` | Up to four requests per round; `null` or empty plays the built-in 4-question story. |
| `Segments` | `IReadOnlyList<PromptCacheSegment>?` | `null` | Stable prefix segments in prompt order; `null` or empty uses the 4 default segments. |
| `FirstTokenEstimator` | `PromptCacheFirstTokenEstimator?` | `null` | Custom TTFT estimator `(processedTokens, cachedTokens) => seconds`. |
| `OnChangeArmedChanged` | `Action<bool>?` | `null` | Raised when the edit toggle arms or automatically resets after consumption. |
| `OnExpired` | `Action?` | `null` | Raised each time the simulated cache TTL expires. |
| `OnPlayingChanged` | `Action<bool>?` | `null` | Raised whenever `IsPlaying` changes. |
| `OnReady` | `Action<PromptCache>?` | `null` | Raised on mount with the live `PromptCache` instance for imperative control. |
| `OnRequestCompleted` | `Action<int, PromptCacheState, double>?` | `null` | Legacy completion callback delivering `(requestIndex, state, costDollars)`. |
| `OnRequestResult` | `Action<PromptCacheResult>?` | `null` | Detailed completion callback delivering the full `PromptCacheResult`. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `CacheState` | `PromptCacheState` | `—` | Read-only current state of the cache panel. |
| `CanStep` | `bool` | `—` | Read-only flag indicating whether `StepForward()` can advance. |
| `Caption` | `string` | `—` | Read-only current explanatory caption sentence. |
| `ChangeArmed` | `bool` | `—` | Read-only flag indicating whether the next request will invalidate `ChangeSegmentId`. |
| `HoveredRow` | `int` | `—` | Read-only hovered request row index (`-1` when none). |
| `HoveredSegment` | `int` | `—` | Read-only hovered prefix segment index (`-1` when none). |
| `IsFinished` | `bool` | `—` | Read-only flag indicating whether the current round finished. |
| `IsLow` | `bool` | `—` | Read-only flag indicating whether the TTL ring entered its final warning minute. |
| `IsPlaying` | `bool` | `—` | Read-only playback state. |
| `IsStepping` | `bool` | `—` | Read-only flag indicating whether a single-request step is running. |
| `Results` | `IReadOnlyList<PromptCacheResult>` | `—` | Read-only completed request results in the current round. |
| `RingShown` | `double` | `—` | Read-only normalized TTL fraction (`0..1`) currently painted on the ring. |
| `SimulatedTime` | `double` | `—` | Read-only simulated elapsed clock in seconds. |
| `StoryTime` | `double` | `—` | Read-only animation timeline clock in seconds. |
| `WidthMode` | `PromptCacheWidthMode` | `—` | Read-only active responsive layout tier (`Wide`, `Narrow`, or `Compact`). |

## Supporting types

### `ArcMotionLevel` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Full` | `0` | Full sweep bars, flying prefix segments, light bands, and rolling counters. |
| `Reduced` | `1` | Reduced motion: opens on a finished round and updates steps immediately without flight. |
| `Off` | `2` | Motion disabled: all transitions and counters snap instantaneously. |

### `PromptCacheLabels` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `CardName` | `Func<string, string>` | `—` | Accessible group name formatter accepting `Title`. |
| `TtlNote` | `Func<double, string>` | `—` | Header TTL note formatter (e.g., `"5-minute cache"`). |
| `LegendName` | `string` | `—` | Accessible name for the prefix segment legend group. |
| `MessageLabel` | `string` | `"Message"` | Legend label for the uncached user message segment. |
| `ProcessedKey` | `string` | `"Processed"` | Key label explaining the solid processed bar fill. |
| `CachedKey` | `string` | `"Cached"` | Key label explaining the tinted cached bar fill. |
| `ProcessedColumn` | `string` | `"Processed"` | Column header for processed token counts. |
| `CostColumn` | `string` | `"Input cost"` | Column header for dollar input costs. |
| `FirstTokenColumn` | `string` | `"First token"` | Column header for TTFT latency readouts. |
| `RequestsName` | `string` | `—` | Accessible group name for the request rows list. |
| `RequestTitle` | `Func<int, string>` | `—` | Formatter for each row title (e.g., `"Request 1"`). |
| `Processing` | `string` | `"Processing"` | Status label while a request processes uncached segments. |
| `ReadingCache` | `string` | `"Reading cache"` | Status label while the read band sweeps cached segments. |
| `CacheWrite` | `string` | `"Cache write"` | Outcome label for a cold or expired write request. |
| `CacheHit` | `string` | `"Cache hit"` | Outcome label for a full prefix hit. |
| `PartialHit` | `string` | `"Partial hit"` | Outcome label when an edited segment breaks prefix matching midway. |
| `CacheName` | `string` | `"Cache"` | Heading for the cache panel. |
| `Empty` | `string` | `"Empty"` | Cache status before any prefix is stored. |
| `Writing` | `string` | `"Writing"` | Cache status while a request populates the cache. |
| `Reading` | `string` | `"Reading"` | Cache status while a request reads from the cache. |

### `PromptCacheModel` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Name` | `string` | `—` | Display name shown in the card header. |
| `Mark` | `SvgDocument?` | `null` | Optional 24×24 SVG icon shown beside `Name`. |
| `MarkColor` | `Color?` | `null` | Optional color override for `Mark`. |

### `PromptCachePlaybackLabels` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Play` | `string` | `"Play"` | Label and tooltip for the Play button. |
| `Pause` | `string` | `"Pause"` | Label and tooltip for the Pause button. |
| `Replay` | `string` | `"Play again"` | Label and tooltip once the round completes. |
| `Step` | `string` | `"Next request"` | Label and tooltip for the step-request button. |
| `Restart` | `string` | `"Restart"` | Label and tooltip for the Restart button. |

### `PromptCachePricing` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `InputPrice` | `double` | `3.0` | Dollars per million uncached input tokens. |
| `CacheWritePrice` | `double` | `3.75` | Dollars per million tokens written to the cache. |
| `CacheReadPrice` | `double` | `0.3` | Dollars per million tokens read from the cache. |

### `PromptCacheRequest` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Prompt` | `string` | `—` | User prompt message text for the request. |
| `Tokens` | `int` | `—` | Token count of the new user message. |
| `DelaySeconds` | `double` | `—` | Simulated gap in seconds since the previous request. |
| `Message` | `string?` | `null` | Optional display override for the request message. |
| `Gap` | `double` | `0` | Simulated elapsed gap alias matching `DelaySeconds`. |

### `PromptCacheRequestKind` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Write` | `0` | Nothing usable was cached; the whole prompt was processed and written. |
| `Hit` | `1` | Full prefix hit; only the new user message was processed. |
| `Partial` | `2` | A changed segment broke the match midway; earlier segments were read and the rest rewritten. |

### `PromptCacheResult` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Index` | `int` | `—` | Zero-based request index within the round. |
| `Time` | `double` | `—` | Simulated seconds elapsed since round start when sent. |
| `Kind` | `PromptCacheRequestKind` | `—` | Outcome kind (`Write`, `Hit`, or `Partial`). |
| `BreakIndex` | `int?` | `null` | Zero-based index of the first mismatched segment on a partial hit. |
| `BreakSegmentId` | `string?` | `null` | Identifier of the first mismatched segment on a partial hit. |
| `CachedTokens` | `int` | `—` | Tokens read from the cache. |
| `WrittenTokens` | `int` | `—` | Tokens written into the cache. |
| `ProcessedTokens` | `int` | `—` | Uncached tokens processed (written tokens plus user message). |
| `Cost` | `double` | `—` | Input cost in dollars with prompt caching applied. |
| `UncachedCost` | `double` | `—` | Baseline input cost in dollars without caching. |
| `FirstToken` | `double` | `—` | Estimated time to first token (seconds) with caching. |
| `UncachedFirstToken` | `double` | `—` | Estimated baseline TTFT (seconds) without caching. |
| `IsChanged` | `bool` | `—` | `true` when the prefix-edit toggle was armed for this request. |
| `IsCold` | `bool` | `—` | `true` when the cache was empty or expired before this request. |
| `Message` | `string?` | `null` | User message text associated with this request. |

### `PromptCacheRowText` (struct)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Number` | `int` | `—` | 1-based request number displayed in the row header. |
| `Time` | `string` | `—` | Formatted simulated timestamp string. |
| `Message` | `string?` | `null` | Request message preview text. |
| `Outcome` | `string` | `—` | Formatted cache outcome status label. |
| `CachedTokens` | `string` | `—` | Formatted cached token count string. |
| `ProcessedTokens` | `string` | `—` | Formatted processed token count string. |
| `Cost` | `string` | `—` | Formatted dollar cost string. |
| `FirstToken` | `string` | `—` | Formatted time-to-first-token string. |

### `PromptCacheSegment` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Stable segment identifier matched against `ChangeSegmentId`. |
| `Label` | `string` | `—` | Short label shown in the legend and edit toggle. |
| `Tokens` | `int` | `—` | Token count of this prefix segment. |
| `Color` | `Color?` | `null` | Optional segment color (defaults to chart series colors `3, 2, 4, 1`). |

### `PromptCacheState` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Empty` | `0` | Nothing has been written to the cache yet. |
| `Writing` | `1` | A request is actively writing prefix segments into the cache. |
| `Reading` | `2` | A request is reading the cached prefix. |
| `Warm` | `3` | The prefix is cached and its TTL ring is counting down. |
| `Expired` | `4` | The TTL expired; the next request must perform a cold write. |
| `Cold` | `5` | Legacy alias representing a cold write outcome. |
| `Hit` | `6` | Legacy alias representing a full cache hit outcome. |
| `Invalidated` | `7` | Legacy alias representing a partial hit / prefix invalidation outcome. |

### `PromptCacheWidthMode` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Wide` | `0` | `660px` of content width or more (side-by-side cache panel). |
| `Narrow` | `1` | `480px–659px` of content width (cache strip stacked above requests). |
| `Compact` | `2` | Under `480px` of content width (three-line request rows and stacked stats). |

## Related

- [Speculative decoding](/arc/speculative-decoding): Draft-and-verify parallel token generation speedup diagram.
- [Agent loop](/arc/agent-loop): Iterative context gathering, tool execution, and verification loop.
- [Data flow](/arc/data-flow): Animated multi-stage data pipeline diagram.
- [Line chart](/arc/line-chart): Plot real measured cache hit rates or latency over time.
- [Usage meter](/arc/usage-meter): Display real token or billing quota utilization.

## Source

- `src/AwA.Arc.Special.Visuals/Illustrations/PromptCache.cs`
- NuGet package: `AwAUI.Arc.Special`
