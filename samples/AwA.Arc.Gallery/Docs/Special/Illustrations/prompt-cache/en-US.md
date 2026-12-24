---
title: "Prompt cache"
summary: "Prefix KV-cache hit/miss latency savings visualizer."
---

<Demo name="PromptCache" />

## When to use

`PromptCache` — Prefix KV-cache hit/miss latency savings visualizer.

- Use when you need prefix KV-cache hit/miss latency savings visualizer.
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

`PromptCache` renders custom geometry through AwAUI's retained drawing surface (`DrawingSurface` / `PaintSurface`), updating automatically when theme tokens or DPI change.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- Animated explainer of prompt caching matching official `AwA.Arc.PromptCache` 1:1.
- Continuous 60fps animations paint via DrawingSurface + InvalidatePaint with zero per-frame DOM rebuilds.
- Honors `ArcThemeManager.MotionLevel`: **Full** plays spring/transition motion, **Reduced** falls back to short crossfades without spatial movement, and **Off** snaps immediately.
- Drives time-based animations through AwAUI's `UIClock` so timing stays deterministic across desktop, headless tests, and browser frames.

## Accessibility and keyboard

- **ARIA attributes**: `aria-label`, `aria-pressed`.
- Provide a descriptive `aria-label` (via `Rest` or `Attributes`) whenever a trigger uses an icon without visible text.

## Responsive and performance notes

- **Performance**: Prefix KV-cache hit/miss latency savings visualizer.
- **Performance**: Animated explainer of prompt caching matching official `AwA.Arc.PromptCache` 1:1.
- **Performance**: The first processes every segment in one steady sweep and carries the prefix into the cache panel where a time-to-live ring fills; later requests read the prefix back under one passing band and only process their message while tokens, cost and first-token time roll down.
- **Performance**: Continuous 60fps animations paint via DrawingSurface + InvalidatePaint with zero per-frame DOM rebuilds.

## API reference

Public properties and callbacks on `PromptCache`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `AreControlsVisible` | `bool` | `true` | Whether header playback buttons (Play/Pause, Step, Restart) are shown (default true). |
| `AutoPlay` | `bool` | `true` | Starts playback automatically on mount in Full motion (default true). |
| `ChangeSegmentId` | `string?` | `"rules"` | Id of the segment the edit toggle invalidates (default "rules"). Null or unmatched hides the toggle. |
| `HideModel` | `bool` | `false` | When true, hides the model mark and name from the header. |
| `IsChangeArmed` | `bool` | `false` | Optional initial/controlled armed state for the prefix edit toggle. |
| `IsLooping` | `bool` | `true` | Loops into a new round after the cache expires (default true, matching official Arc). |
| `Labels` | `PromptCacheLabels` | `PromptCacheLabels` | Label and localization strings consumed by the component. |
| `Model` | `PromptCacheModel?` | `null` | Structured model descriptor (name, custom mark, mark color). Overrides ModelName. |
| `ModelName` | `string` | `"Nimbus 4 Pro"` | Model name shown in the header when Model is not set (default "Nimbus 4 Pro"). |
| `MotionLevelOverride` | `ArcMotionLevel?` | `null` | Optional per-instance motion level override (e.g. Reduced). |
| `PlaybackLabels` | `PromptCachePlaybackLabels` | `PromptCachePlaybackLabels` | Controls the playback labels setting. |
| `Pricing` | `PromptCachePricing?` | `null` | Dollars per million tokens (input / cache write / cache read). Null uses $3.00 / $3.75 / $0.30. |
| `Speed` | `double` | `1` | Story playback speed multiplier (0..4, default 1.0). |
| `Title` | `string` | `"Prompt cache"` | Card title (default "Prompt cache"). |
| `Ttl` | `double?` | `null` | Optional alias for TtlSeconds matching official `AwA.Arc.PromptCache.Ttl`. |
| `TtlSeconds` | `double` | `300` | Simulated seconds the cache lives after its last use (default 300). |
| `Width` | `float?` | `null` | Optional fixed card width in pixels (e.g. 420 for narrow layout). Default responsive up to 744px. |
| `Requests` | `IReadOnlyList<PromptCacheRequest>?` | `null` | Up to four requests per round. Null or empty uses the built-in 4-question story. |
| `Segments` | `IReadOnlyList<PromptCacheSegment>?` | `null` | The stable prefix segments in prompt order. Null or empty uses the built-in 4-segment story. |
| `FirstTokenEstimator` | `PromptCacheFirstTokenEstimator?` | `null` | Custom TTFT estimator (seconds from processed and cached tokens). Null uses the built-in model. |
| `OnChangeArmedChanged` | `Action<bool>?` | `null` | Raised whenever the armed state of the edit toggle changes (including automatic reset when consumed). |
| `OnExpired` | `Action?` | `null` | Raised when the cache expires. |
| `OnPlayingChanged` | `Action<bool>?` | `null` | Raised whenever IsPlaying changes. |
| `OnReady` | `Action<PromptCache>?` | `null` | Raised on mount with this live PromptCache instance for imperative playback control. |
| `OnRequestCompleted` | `Action<int, PromptCacheState, double>?` | `null` | Backwards-compatible request completion callback: (requestIndex, state, costDollars). |
| `OnRequestResult` | `Action<PromptCacheResult>?` | `null` | Rich official request completion callback with the full PromptCacheResult. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `CacheState` | `PromptCacheState` | `not extracted` | Read-only cache state state exposed by the component. |
| `CanStep` | `bool` | `not extracted` | Read-only can step state exposed by the component. |
| `Caption` | `string` | `not extracted` | Caption text rendered with the component. |
| `ChangeArmed` | `bool` | `not extracted` | Read-only change armed state exposed by the component. |
| `HoveredRow` | `int` | `not extracted` | Read-only hovered row state exposed by the component. |
| `HoveredSegment` | `int` | `not extracted` | Read-only hovered segment state exposed by the component. |
| `IsFinished` | `bool` | `not extracted` | Read-only is finished state exposed by the component. |
| `IsLow` | `bool` | `not extracted` | Read-only is low state exposed by the component. |
| `IsPlaying` | `bool` | `not extracted` | Read-only is playing state exposed by the component. |
| `IsStepping` | `bool` | `not extracted` | Read-only is stepping state exposed by the component. |
| `Results` | `IReadOnlyList<PromptCacheResult>` | `not extracted` | Read-only results state exposed by the component. |
| `RingShown` | `double` | `not extracted` | Read-only ring shown state exposed by the component. |
| `SimulatedTime` | `double` | `not extracted` | Read-only simulated time state exposed by the component. |
| `StoryTime` | `double` | `not extracted` | Read-only story time state exposed by the component. |
| `WidthMode` | `PromptCacheWidthMode` | `not extracted` | Read-only width mode state exposed by the component. |

## Supporting types

### `ArcMotionLevel` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Full` | `0` | Full spring physics and transitions. |
| `Reduced` | `1` | Reduced motion: quick fades, no scale/stretch springs. |
| `Off` | `2` |  |

### `PromptCacheLabels` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `CardName` | `Func<string, string>` | `—` | Callback supplied by the consuming application; inspect the delegate signature for its payload. |
| `TtlNote` | `Func<double, string>` | `—` | Callback supplied by the consuming application; inspect the delegate signature for its payload. |
| `LegendName` | `string` | `—` | Text data supplied by the consuming application. |
| `MessageLabel` | `string` | `—` | Text data supplied by the consuming application. |
| `ProcessedKey` | `string` | `—` | Text data supplied by the consuming application. |
| `CachedKey` | `string` | `—` | Text data supplied by the consuming application. |
| `ProcessedColumn` | `string` | `—` | Text data supplied by the consuming application. |
| `CostColumn` | `string` | `—` | Text data supplied by the consuming application. |
| `FirstTokenColumn` | `string` | `—` | Text data supplied by the consuming application. |
| `RequestsName` | `string` | `—` | Text data supplied by the consuming application. |
| `RequestTitle` | `Func<int, string>` | `—` | Callback supplied by the consuming application; inspect the delegate signature for its payload. |
| `Processing` | `string` | `—` | Text data supplied by the consuming application. |
| `ReadingCache` | `string` | `—` | Text data supplied by the consuming application. |
| `CacheWrite` | `string` | `—` | Text data supplied by the consuming application. |
| `CacheHit` | `string` | `—` | Text data supplied by the consuming application. |
| `PartialHit` | `string` | `—` | Text data supplied by the consuming application. |
| `CacheName` | `string` | `—` | Text data supplied by the consuming application. |
| `Empty` | `string` | `—` | Nothing has been written yet. |
| `Writing` | `string` | `—` | A request is writing (part of) the prefix. |
| `Reading` | `string` | `—` | A request is reading the cached prefix. |

### `PromptCacheModel` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Name` | `string` | `—` | Display or lookup name for the model instance. |
| `Mark` | `SvgDocument?` | `—` | Structured data supplied by the consuming application. |
| `MarkColor` | `Color?` | `—` | Structured data supplied by the consuming application. |

### `PromptCachePlaybackLabels` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Play` | `string` | `—` | Text data supplied by the consuming application. |
| `Pause` | `string` | `—` | Text data supplied by the consuming application. |
| `Replay` | `string` | `—` | Text data supplied by the consuming application. |
| `Step` | `string` | `—` | Text data supplied by the consuming application. |
| `Restart` | `string` | `—` | Text data supplied by the consuming application. |

### `PromptCachePricing` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `InputPrice` | `double` | `—` | Dollars per million uncached input tokens (default 3.00). |
| `CacheWritePrice` | `double` | `—` | Dollars per million tokens written to the cache (default 3.75). |
| `CacheReadPrice` | `double` | `—` | Dollars per million tokens read from the cache (default 0.30). |

### `PromptCacheRequest` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Prompt` | `string` | `—` | Text data supplied by the consuming application. |
| `Tokens` | `int` | `—` | Numeric value supplied by the consuming application. |
| `DelaySeconds` | `double` | `—` | Numeric value supplied by the consuming application. |
| `Message` | `string?` | `—` | The request's message. |
| `Gap` | `double` | `—` | Numeric value supplied by the consuming application. |

### `PromptCacheRequestKind` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Write` | `0` | Nothing usable was cached: the whole prompt was processed and the prefix written to the cache. |
| `Hit` | `1` | Legacy alias: full prefix hit outcome. |
| `Partial` | `2` | A changed segment broke the match: the prefix before it was read, the rest processed and written again. |

### `PromptCacheResult` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Index` | `int` | `—` | The request's position in its round, from 0. |
| `Time` | `double` | `—` | The simulated seconds since the round started when the request was sent. |
| `Kind` | `PromptCacheRequestKind` | `—` | Write, hit or partial hit. |
| `BreakIndex` | `int?` | `—` | For a partial hit, the index of the first segment that did not match; otherwise null. |
| `BreakSegmentId` | `string?` | `—` | For a partial hit, the id of the first segment that did not match; otherwise null. |
| `CachedTokens` | `int` | `—` | Tokens read from the cache. |
| `WrittenTokens` | `int` | `—` | Tokens written to the cache. |
| `ProcessedTokens` | `int` | `—` | Tokens processed: everything not read from the cache, the new message included. |
| `Cost` | `double` | `—` | Input cost in dollars with the cache. |
| `UncachedCost` | `double` | `—` | Input cost in dollars of the same prompt without any cache. |
| `FirstToken` | `double` | `—` | Estimated seconds to the first output token. |
| `UncachedFirstToken` | `double` | `—` | Estimated seconds to the first output token without any cache. |
| `IsChanged` | `bool` | `—` | True when the change toggle was armed for this request. |
| `IsCold` | `bool` | `—` | True when the cache was empty or had expired, so the request had to write the prefix. |
| `Message` | `string?` | `—` | The request's message. |

### `PromptCacheRowText` (struct)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Number` | `int` | `—` | Numeric value supplied by the consuming application. |
| `Time` | `string` | `—` | Text data supplied by the consuming application. |
| `Message` | `string?` | `—` | Text data supplied by the consuming application. |
| `Outcome` | `string` | `—` | Text data supplied by the consuming application. |
| `CachedTokens` | `string` | `—` | Text data supplied by the consuming application. |
| `ProcessedTokens` | `string` | `—` | Text data supplied by the consuming application. |
| `Cost` | `string` | `—` | Text data supplied by the consuming application. |
| `FirstToken` | `string` | `—` | Text data supplied by the consuming application. |

### `PromptCacheSegment` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Stable identifier for the model instance. |
| `Label` | `string` | `—` | Display label shown in the UI. |
| `Tokens` | `int` | `—` | Numeric value supplied by the consuming application. |
| `Color` | `Color?` | `—` | Structured data supplied by the consuming application. |

### `PromptCacheState` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Empty` | `0` | Nothing has been written yet. |
| `Writing` | `1` | A request is writing (part of) the prefix. |
| `Reading` | `2` | A request is reading the cached prefix. |
| `Warm` | `3` | The prefix is cached and its time to live counts down. |
| `Expired` | `4` | The time to live ran out; the next request writes again. |
| `Cold` | `5` | Legacy alias: cold write outcome. |
| `Hit` | `6` | Legacy alias: full prefix hit outcome. |
| `Invalidated` | `7` | Legacy alias: partial hit / prefix invalidation outcome. |

### `PromptCacheWidthMode` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Wide` | `0` | 660px of content and more. |
| `Narrow` | `1` | 480px..659px of content. |
| `Compact` | `2` | Under 480px of content. |

## Related

- [Agent loop](/arc/agent-loop): Animated observe-think-act-reflect autonomous agent loop with comet glow trail.
- [Branch graph](/arc/branch-graph): Interactive branching execution/commit graph illustration.
- [DNS resolution](/arc/dns-resolution): Animated recursive DNS resolver packet flow diagram.
- [Observability trace](/arc/observability-trace): Distributed trace waterfall that builds span by span under a sweeping playhead, highlighting the slow span and error badge while linked services light up in a mini service map.
- [Mixture of experts](/arc/mixture-of-experts): Sparse MoE token router with glowing probability ribbons and photon trails.

## Source

- `src/AwA.Arc.Special.Visuals/Illustrations/PromptCache.cs`
- NuGet package: `AwAUI.Arc.Special`
