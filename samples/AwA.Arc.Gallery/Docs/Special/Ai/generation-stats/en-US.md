---
title: "Generation stats"
summary: "Tokens/sec, TTFT and total cost telemetry strip."
---

<Demo name="Live simulated generation telemetry" />

## When to use

`GenerationStats` — Tokens/sec, TTFT and total cost telemetry strip.

- Use when you need tokens/sec, TTFT and total cost telemetry strip.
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
AwA.Arc.Special.Ai.ArcSpecialAiOpsControls.Register();
// On your UIRoot mount:
ArcTheme.Attach(root);
```

## Examples

### Expanded latency bar and token breakdown

Details opens a two-segment pill latency bar (First token vs Generation) and a 6-row fixed-column tabular token/rate/cost table with an AOT-safe JSON copy button.

<Demo name="Expanded latency bar and token breakdown" />

### Inline strip under a chat message

Variant=Inline drops the card chrome into one quiet wrapping line sized for beneath an AI reply; Details opens the breakdown as a bordered 14 px rounded panel below it.

<Demo name="Inline strip under a chat message" />

### Lifecycle states: Waiting, Stopped, and Error with Retry

Every status has a distinct geometric glyph so color is never the only cue: spinning quarter-arc for Waiting/Streaming, self-drawing check for Done, square for Stopped, and CircleAlert with a Retry row for Error.

<Demo name="Lifecycle states: Waiting, Stopped, and Error with Retry" />

### Responsive breakpoints: Narrow (2×2 grid) & Compact (< 440 px)

Below 600 px the four cells rearrange into a 2×2 hairline cross so the speed sparkline keeps room; below 440 px Details becomes an icon-only chevron and the token table hides its Rate column.

<Demo name="Responsive breakpoints: Narrow (2×2 grid) & Compact (< 440 px)" />

## Anatomy and states

`GenerationStats` renders custom geometry through AwAUI's retained drawing surface (`DrawingSurface` / `PaintSurface`), updating automatically when theme tokens or DPI change.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- Four hairline-separated cells (`First token`, `Speed` with 56×20 EMA-smoothed sparkline, `Output`, `Cost`) with 100 ms linear-gliding tabular digits (`tnum`) and monotonic width reservation; collapses to a 2×2 grid below 600 px and icon-only Details + hidden Rate column below 440 px.
- Deterministic multi-run GenerationStatsSimulation with error + retry recovery, Light/Dark OKLCH palette, `Full`/`Reduced`/`Off` motion compliance, and zero idle timers when settled.
- Honors `ArcThemeManager.MotionLevel`: **Full** plays spring/transition motion, **Reduced** falls back to short crossfades without spatial movement, and **Off** snaps immediately.
- Drives time-based animations through AwAUI's `UIClock` so timing stays deterministic across desktop, headless tests, and browser frames.

## Accessibility and keyboard

- Quiet wrapping Inline strip variant for under chat messages.
- **ARIA attributes**: `aria-atomic`, `aria-expanded`, `aria-hidden`, `aria-label`, `aria-live`.
- Provide a descriptive `aria-label` (via `Rest` or `Attributes`) whenever a trigger uses an icon without visible text.

## API reference

Public properties and callbacks on `GenerationStats`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `AllowsRetry` | `bool` | `true` | Shows the Retry button inside the error row. |
| `AutoPlay` | `bool` | `true` | Automatically plays the simulation on mount when Status is null. |
| `ContainerWidthOverride` | `double?` | `null` | Optional fixed width for testing 600 px / 440 px breakpoints. |
| `ErrorText` | `string?` | `null` | Reason shown in the error row when Status is Error. |
| `IsExpanded` | `bool` | `false` | Whether the latency bar and token breakdown table are expanded. |
| `IsPaused` | `bool` | `false` | Pauses simulation & frame clock with zero idle timers. |
| `Labels` | `GenerationStatsLabels` | `Default` | All visible and screen-reader copy & formatting callbacks. |
| `Model` | `GenerationModel?` | `null` | Model name, provider key, API id, and optional custom SvgDocument mark. |
| `ModelName` | `string` | `"Claude Sonnet 4"` | Backward-compatible display name fallback when Model is null. |
| `MotionLevelOverride` | `ArcMotionLevel?` | `null` | Overrides Full / Reduced / Off motion behavior. |
| `Note` | `object?` | `null` | Footnote string or Node displayed beside the Copy JSON button. |
| `Pricing` | `GenerationPricing?` | `null` | Per-million-token USD rates (input, cachedInput, output); null hides Rate column. |
| `Simulation` | `GenerationStatsSimulation?` | `CreateDefault()` | Deterministic multi-run stream simulation; set null for Idle strip. |
| `StartedAt` | `DateTimeOffset?` | `null` | Request start timestamp used to count live TTFT and total latency. |
| `Status` | `GenerationStatus?` | `null` | Lifecycle phase (Idle, Waiting, Streaming, Done/Complete, Stopped, Error). Null plays Simulation. |
| `Usage` | `GenerationUsage?` | `null` | Token usage (input, cached, output, reasoning), TTFT, duration, speed, and reported cost. |
| `Variant` | `GenerationStatsVariant` | `Card` | Bordered four-cell Card or compact wrapping Inline strip. |
| `SpeedSamples` | `IReadOnlyList<double>?` | `null` | Explicit tokens/sec sparkline readings overriding the 160 ms EMA series. |
| `Clock` | `Func<DateTimeOffset>?` | `null` | Optional clock source for live TTFT/duration calculation (tests replace this; simulation uses its own virtual clock). |
| `OnCopyJson` | `Action<string>?` | `null` | Callback receiving the AOT-safe indented JSON payload when copied. |
| `OnDetailsToggled` | `Action<bool>?` | `null` | Callback when the user expands or collapses Details. |
| `OnReady` | `Action<GenerationStats>?` | `null` | Invoked once mounted (useful for imperative control and testing). |
| `OnRetry` | `Action?` | `null` | Callback when the user clicks Retry on a failed response. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## Supporting types

### `ArcMotionLevel` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Full` | `0` | Full spring physics and transitions. |
| `Reduced` | `1` | Reduced motion: quick fades, no scale/stretch springs. |
| `Off` | `2` |  |

### `GenerationModel` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Name` | `string` | `—` | The name as people know it; the strip is named after it and its monogram is the name's first letter. |
| `Provider` | `string?` | `—` | Your key for the provider, written as given into the copied JSON; null or empty leaves it out. |
| `Id` | `string?` | `—` | The API id, written into the copied JSON. |
| `Mark` | `SvgDocument?` | `—` | An optional stroked SVG mark drawn as the model's mark; null draws a rounded monogram. |
| `MarkColor` | `Color?` | `—` | The mark's tint color; null uses the secondary foreground color. |

### `GenerationPricing` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Input` | `double` | `—` | Input, per million tokens. |
| `CachedInput` | `double?` | `—` | Cached input, per million tokens; null bills cached tokens at the input rate. |
| `Output` | `double` | `—` | Output (and reasoning), per million tokens. |
| `InputPerMillion` | `double` | `—` | Backward-compatible alias for Input. |
| `CachedInputPerMillion` | `double` | `—` | Backward-compatible alias for CachedInput (defaults to Input when unset). |
| `OutputPerMillion` | `double` | `—` | Backward-compatible alias for Output. |

### `GenerationStatsLabels` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Group` | `Func<string, string>` | `—` | The name of the strip, from the model's name: "{model} stats". |
| `UnknownModel` | `string` | `—` | The name shown when no model is given. |
| `Idle` | `string` | `—` | The status before the request is sent. |
| `Waiting` | `string` | `—` | The status until the first token. |
| `Streaming` | `string` | `—` | The status while tokens arrive. |
| `DoneIn` | `Func<string, string>` | `—` | The status of a finished response, from its total time: "Done in 4.18s". |
| `Done` | `string` | `—` | The status of a finished response whose time is not known. |
| `StoppedAt` | `Func<string, string>` | `—` | The status of a stopped response, from its total time: "Stopped at 1.90s". |
| `Stopped` | `string` | `—` | The status of a stopped response whose time is not known. |
| `Failed` | `string` | `—` | The status of a failed request. |
| `DefaultError` | `string` | `—` | The reason shown when a request failed without one. |
| `FirstToken` | `string` | `—` | The label of the first cell. |
| `Speed` | `string` | `—` | The label of the second cell. |
| `Output` | `string` | `—` | The label of the third cell. |
| `Cost` | `string` | `—` | The label of the fourth cell. |
| `SpeedUnit` | `string` | `—` | The unit after a speed: "88 tok/s". |
| `ToFirstToken` | `string` | `—` | The words after the time to first token on the inline line: "412ms to first token". |
| `TokensUnit` | `string` | `—` | The words after the output tokens on the inline line: "284 tokens". |
| `Currency` | `string` | `—` | The symbol before a cost. |
| `NoValue` | `string` | `—` | What a value without data reads. |

### `GenerationStatsRun` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Model` | `GenerationModel?` | `—` | The model that answers; the strip is named after it. |
| `Pricing` | `GenerationPricing?` | `—` | The prices the run's cost is worked out from; null leaves the Rate and Cost columns empty. |
| `InputTokens` | `long` | `—` | Input (prompt) tokens, cached ones included. |
| `CachedTokens` | `long` | `—` | The part of the input read from the prompt cache. |
| `OutputTokens` | `long` | `—` | Output tokens the run ends on, reasoning tokens not included. |
| `ReasoningTokens` | `long` | `—` | Reasoning (thinking) tokens; zero leaves the row out. |
| `TimeToFirstToken` | `TimeSpan` | `—` | Time from the request to the first token. |
| `PeakTokensPerSecond` | `double` | `—` | The speed the stream ramps up to, in tokens per second. |
| `FailAtTokens` | `long?` | `—` | The output count at which the first attempt fails; null never fails. |
| `ErrorText` | `string?` | `—` | The reason a failed attempt shows; null shows DefaultError. |

### `GenerationStatsSimulation` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Runs` | `IReadOnlyList<GenerationStatsRun>` | `—` | The runs to play, in order. Setting it starts again from the first run. |
| `Loop` | `bool` | `—` | Plays the runs in a loop (true by default); otherwise it stops on the last settled run. |
| `Hold` | `bool` | `—` | Keeps a settled (or failed) run on screen instead of moving on; the strip sets it while the breakdown is open. |
| `Now` | `DateTimeOffset` | `—` | The virtual clock. |
| `Run` | `GenerationStatsRun` | `—` | The run on screen (an empty run while Runs is empty). |
| `Index` | `int` | `—` | Numeric value supplied by the consuming application. |
| `Status` | `GenerationStatus` | `—` | Where the run is. |
| `StartedAt` | `DateTimeOffset?` | `—` | When the run's request was sent (virtual time). |
| `Usage` | `GenerationUsage` | `—` | The run's usage so far. |
| `Error` | `string?` | `—` | The reason of a failed run. |

### `GenerationStatsVariant` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Card` | `0` | A bordered card with four cells, for dev panels and run views. |
| `Inline` | `1` | One quiet wrapping line for the space under a chat message; the breakdown opens as a panel below it. |

### `GenerationStatus` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Idle` | `0` | Nothing has been sent yet: every value reads a dash. |
| `Waiting` | `1` | The request is out and no token has arrived: time to first token counts live. |
| `Streaming` | `2` | Tokens are arriving: output, speed and cost count up and the sparkline draws. |
| `Done` | `3` | The response finished: every value settles on its exact number ("Done in 4.18s"). |
| `Complete` | `3` | Backward-compatible alias for Done. |
| `Error` | `4` | The request failed: "Failed", with the reason and Retry in a row under the stats. |
| `Stopped` | `5` | The person stopped the response ("Stopped at 1.90s"). |

### `GenerationUsage` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `InputTokens` | `long?` | `—` | Input (prompt) tokens, cached ones included. |
| `CachedTokens` | `long?` | `—` | The part of the input read from the prompt cache. |
| `OutputTokens` | `long?` | `—` | Output tokens so far, reasoning tokens not included. |
| `ReasoningTokens` | `long?` | `—` | Reasoning (thinking) tokens; they bill at the output rate. |
| `Ttft` | `TimeSpan?` | `—` | Time to the first token, from when the request was sent. |
| `Duration` | `TimeSpan?` | `—` | Total time, from when the request was sent to the last token. |
| `TokensPerSecond` | `double?` | `—` | The speed your provider reports; null derives it from the output tokens and the generation time. |
| `CostUsd` | `double?` | `—` | The cost your provider reports, in US dollars; null derives it from Pricing. |
| `TimeToFirstTokenMs` | `double?` | `—` | Backward-compatible millisecond alias for Ttft. |
| `DurationMs` | `double?` | `—` | Backward-compatible millisecond alias for Duration. |

## Related

- [Agent status](/arc/agent-status): Compact live agent activity status pill.
- [Tool call](/arc/tool-call): Expandable structured tool invocation arguments & result card.
- [Agent plan](/arc/agent-plan): Step-by-step executable agent plan checklist.
- [Agent timeline](/arc/agent-timeline): Chronological trace of agent steps, latency and tokens.
- [Context window](/arc/context-window): Token budget meter visualizing system, prompt and history usage.

## Source

- `src/AwA.Arc.Special.Ai.Ops/Ai/GenerationStats.cs`
- NuGet package: `AwAUI.Arc.Special.Ai`
