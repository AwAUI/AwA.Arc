---
title: "Generation stats"
summary: "A live telemetry strip for a streaming model response: time to first token, speed with a smoothed sparkline, output tokens, and cost that settle into an expandable latency and token cost breakdown."
---

<Demo name="Live simulated generation telemetry" />

## When to use

`GenerationStats` instruments a single language model response while it streams and after it settles. The header shows the model's mark and truncated name alongside a crossfading status indicator (`Idle`, `Waiting`, `Streaming`, `Done in 4.18s`, `Stopped at 1.90s`, or `Failed`) and a **Details** toggle. Four hairline-separated cells track **First token**, **Speed** (with a 56 × 20 EMA-smoothed sparkline), **Output** tokens, and **Cost** in tabular numerals (`tnum`). Expanding **Details** reveals a two-segment latency bar, a six-row token/rate/cost table, an optional footnote (`Note`), and an AOT-safe JSON copy button.

- **Under assistant replies**: pair `Variant="GenerationStatsVariant.Inline"` beneath a chat message to show TTFT, speed, output tokens, and cost in one quiet line with an expandable panel below.
- **Model playgrounds and eval runners**: compare latency, throughput, and prompt-cache savings across models in real time.
- **Debugging and observability panels**: inspect cached vs. uncached input tokens, reasoning tokens, and copy structured JSON telemetry via `OnCopyJson`.

## When not to use

- **How much of a model's context window is filled**: use [Context window](/arc/context-window) for a 200-cell budget breakdown of system prompt, files, and conversation.
- **Aggregate spend across many requests or days**: use a chart or table; `GenerationStats` reports one model response at a time.
- **Multi-step agent runs with tools and sub-tasks**: use [Agent status](/arc/agent-status) or [Agent timeline](/arc/agent-timeline) for multi-turn execution traces.

## Usage

Install `AwAUI.Arc.Special.Ai` and register Arc theme tokens and controls once during application startup:

```bash
dotnet add package AwAUI.Arc.Special.Ai
```

```csharp
ArcTheme.Register();
AwA.Arc.Special.Ai.ArcSpecialAiOpsControls.Register();
// On your UIRoot mount:
ArcTheme.Attach(root);
```

### Declarative `.awaui` usage

```xml
@using AwA.Arc.Special.Ai

<GenerationStats Model="@_model"
                 Pricing="@_pricing"
                 Usage="@_usage"
                 Status="@_status"
                 Variant="GenerationStatsVariant.Card"
                 IsExpanded="false"
                 OnCopyJson="@HandleCopyJson"
                 OnRetry="@HandleRetry" />
```

### Programmatic C# usage

```csharp
@using AwA.Arc.Special.Ai

var started = DateTimeOffset.Now;
var stats = new GenerationStats
{
    Model = new GenerationModel("Claude Sonnet 4", provider: "anthropic", id: "claude-sonnet-4"),
    Pricing = new GenerationPricing(input: 3.00, output: 15.00, cachedInput: 0.30),
    StartedAt = started,
    Usage = new GenerationUsage { InputTokens = 3_682, CachedTokens = 2_816 },
    Status = GenerationStatus.Waiting,
    OnRetry = () => RetryLastPrompt(),
    OnCopyJson = json => Clipboard.SetText(json),
};

// On first token:
stats.Usage = stats.Usage! with { Ttft = DateTimeOffset.Now - started, OutputTokens = 1 };
stats.Status = GenerationStatus.Streaming;

// On subsequent chunks:
stats.Usage = stats.Usage! with { OutputTokens = outputSoFar };

// On completion:
stats.Usage = stats.Usage! with { Duration = DateTimeOffset.Now - started };
stats.Status = GenerationStatus.Done;
```

When `Status` is unset (`null`) and `Simulation` is left at its default, `GenerationStats` plays a deterministic multi-run simulation (`GenerationStatsSimulation`) including a simulated failure and retry pass, pausing automatically when off-screen or when **Details** is open. Setting `Status` hands control immediately to your live telemetry; setting both `Status` and `Simulation` to `null` renders a quiet `Idle` strip with dashes.

### Anatomy

1. **Header**: model mark (`GenerationModel.Mark` or rounded first-letter monogram), truncated model name, status glyph and label, and the **Details** disclosure button.
2. **Telemetry cells**: **First token**, **Speed** (with a `56 × 20` EMA-smoothed sparkline sampling every `160 ms` and halving at `48` points), **Output**, and **Cost**, separated by hairlines.
3. **Error row**: visible when `Status` is `Error`, displaying `ErrorText` alongside an optional **Retry** button (`AllowsRetry`).
4. **Breakdown panel**: pill latency bar (`First token`, `Generation`, `Total`), fixed-column token table (`Input`, `Cached input`, `Output`, `Reasoning`, `Total`) with optional `Rate` and `Cost`, optional `Note`, and **Copy JSON**.

### Speed & cost calculation

Speed is computed between arriving chunks (`output` tokens since first token over elapsed generation time) and settles to total `OutputTokens / generationTime` once `Done`; pass `Usage.TokensPerSecond` or `SpeedSamples` when your provider reports explicit throughput. Cost multiplies uncached input (`InputTokens - CachedTokens`) by `Pricing.Input`, cached input by `Pricing.CachedInput` (falling back to `Pricing.Input`), and `OutputTokens + ReasoningTokens` by `Pricing.Output`—or displays `Usage.CostUsd` directly while hiding the Rate column when `Pricing` is `null`.

## Examples

### Expanded latency bar and token breakdown

Opening **Details** (`IsExpanded="true"`) animates the breakdown panel open on a `0.26 s` critically damped spring, exposing the two-segment latency bar (`First token` vs `Generation`) and the six-row tabular breakdown with AOT-safe indented JSON export via `OnCopyJson`.

<Demo name="Expanded latency bar and token breakdown" />

### Inline strip under a chat message

Setting `Variant="GenerationStatsVariant.Inline"` removes the card chrome and renders a single quiet wrapping line (`"412ms to first token · 88 tok/s · 284 tokens · $0.0049"`) sized for directly beneath an assistant message, with **Details** opening a `14 px` rounded panel underneath.

<Demo name="Inline strip under a chat message" />

### Lifecycle states: Waiting, Stopped, and Error with Retry

| `GenerationStatus` | Header indicator | Cells |
| --- | --- | --- |
| `Idle` | `"Idle"` | Dashes (`—`) |
| `Waiting` | Quarter-arc spinner and `"Waiting"` | First token counts live from `StartedAt` |
| `Streaming` | Accent spinner and `"Streaming"` | Output, speed, and cost count up; sparkline draws live |
| `Done` / `Complete` | Self-drawing check (`330 ms`) and `"Done in 4.18s"` | Settled exact figures |
| `Stopped` | Square glyph and `"Stopped at 1.90s"` | Partial values received before stop |
| `Error` | Alert icon and `"Failed"` | Partial values plus error row with `ErrorText` and Retry |

<Demo name="Lifecycle states: Waiting, Stopped, and Error with Retry" />

### Responsive breakpoints: Narrow (2×2 grid) & Compact (< 440 px)

Breakpoints measure the strip's own width (or `ContainerWidthOverride`): below `600 px`, the four cells rearrange into a `2 × 2` hairline cross so the speed sparkline retains full horizontal room; below `440 px`, **Details** becomes an icon-only chevron (retaining its accessible `"Show details"` / `"Hide details"` label) and the token breakdown hides its `Rate` column.

<Demo name="Responsive breakpoints: Narrow (2×2 grid) & Compact (< 440 px)" />

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`OnCopyJson`, `OnDetailsToggled`, `OnReady`, `OnRetry`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

All retained `DrawingSurface` layers update through a single `UIClock` frame loop with zero per-frame DOM rebuilds and stop cleanly once settled:

| Change | `Full` | `Reduced` | `Off` |
| --- | --- | --- | --- |
| Tabular readout numbers | Linear `100 ms` glide in `tnum` with monotonic width reservation | Snaps immediately | Snaps immediately |
| Status glyph & text | Crossfades (`100 ms` out, `160 ms` in with `2 px` rise); Done check draws in `330 ms` | Short crossfade; check drawn whole | Snaps immediately |
| Waiting / Streaming spinner | Quarter-arc turns once every `800 ms` | Still arc breathing opacity (`1.8 s`) | Static arc |
| Breakdown & error row | Critically damped `0.26 s` spring height; `160 ms` content fade; rotating chevron | Snaps immediately | Snaps immediately |
| Simulation runs | Loops runs while visible; holds when breakdown is open | Stops on first settled run | Stops on first settled run |

## Accessibility and keyboard

- Presents as a labeled group (`"{model} stats"`), with each telemetry cell and token breakdown row exposing full descriptive labels (`"First token, 412ms"`, `"Input: Tokens 866, Rate $2.00 per million tokens, Cost $0.0017"`).
- **Details** exposes `aria-expanded` and retains `"Show details"` / `"Hide details"` even when collapsed to an icon below `440 px`.
- A polite live region (`aria-live="polite"`, `aria-atomic`) announces settled outcomes, stops, and failures without flooding screen readers during live streaming ticks; the decorative latency bar sets `aria-hidden="true"`.

### Keyboard interaction

| Key | Action |
| --- | --- |
| `Tab` / `Shift+Tab` | Moves focus between **Details**, **Retry** (when in `Error`), and **Copy JSON** inside an open breakdown. |
| `Enter` / `Space` | Expands or collapses **Details**, retries a failed request, or copies telemetry as JSON. |

## API reference

Public properties and callbacks on `GenerationStats`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `AllowsRetry` | `bool` | `true` | Shows the Retry button inside the error row. |
| `AutoPlay` | `bool` | `true` | Automatically plays the simulation on mount when `Status` is `null`. |
| `ContainerWidthOverride` | `double?` | `null` | Optional fixed width override for deterministic `600 px` / `440 px` breakpoint testing. |
| `ErrorText` | `string?` | `null` | Reason shown in the error row when `Status` is `Error`. |
| `IsExpanded` | `bool` | `false` | Whether the latency bar and token breakdown table are expanded. |
| `IsPaused` | `bool` | `false` | Pauses simulation and frame clock with zero active idle timers. |
| `Labels` | `GenerationStatsLabels` | `Default` | All visible and screen-reader copy and formatting callbacks. |
| `Model` | `GenerationModel?` | `null` | Model name, provider key, API id, and optional custom `SvgDocument` mark. |
| `ModelName` | `string` | `"Claude Sonnet 4"` | Display name fallback used when `Model` is `null`. |
| `MotionLevelOverride` | `ArcMotionLevel?` | `null` | Overrides `Full` / `Reduced` / `Off` motion behavior. |
| `Note` | `object?` | `null` | Footnote string or `Node` displayed beside the Copy JSON button. |
| `Pricing` | `GenerationPricing?` | `null` | Per-million-token USD rates (`Input`, `CachedInput`, `Output`); `null` hides Rate column. |
| `Simulation` | `GenerationStatsSimulation?` | `CreateDefault()` | Deterministic multi-run stream simulation; set `null` for an `Idle` strip. |
| `StartedAt` | `DateTimeOffset?` | `null` | Request start timestamp used to count live TTFT and total latency. |
| `Status` | `GenerationStatus?` | `null` | Lifecycle phase (`Idle`, `Waiting`, `Streaming`, `Done`, `Stopped`, `Error`); `null` plays `Simulation`. |
| `Usage` | `GenerationUsage?` | `null` | Token usage (`Input`, `Cached`, `Output`, `Reasoning`), TTFT, duration, speed, and reported cost. |
| `Variant` | `GenerationStatsVariant` | `Card` | Bordered four-cell `Card` or compact wrapping `Inline` strip. |
| `SpeedSamples` | `IReadOnlyList<double>?` | `null` | Explicit tokens/sec sparkline readings overriding the `160 ms` EMA series. |
| `Clock` | `Func<DateTimeOffset>?` | `null` | Optional clock source for deterministic live TTFT and duration calculation. |
| `OnCopyJson` | `Action<string>?` | `null` | Callback receiving the AOT-safe indented JSON payload when copied. |
| `OnDetailsToggled` | `Action<bool>?` | `null` | Callback invoked when the user expands or collapses Details. |
| `OnReady` | `Action<GenerationStats>?` | `null` | Invoked once mounted for imperative control and testing. |
| `OnRetry` | `Action?` | `null` | Callback invoked when the user clicks Retry on a failed response. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## Supporting types

### `ArcMotionLevel` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Full` | `0` | Full rolling tabular numbers, spring disclosures, spinning arcs, and self-drawing checkmark. |
| `Reduced` | `1` | Reduced motion: opacity-breathing spinner, short crossfades, instant layout and numbers. |
| `Off` | `2` | Motion disabled: static glyphs and instant updates with no idle loop. |

### `GenerationModel` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Name` | `string` | `—` | Display name used in the header and accessible group label. |
| `Provider` | `string?` | `—` | Provider key emitted into copied JSON; `null` or empty omits it. |
| `Id` | `string?` | `—` | API model identifier emitted into copied JSON. |
| `Mark` | `SvgDocument?` | `—` | Optional 24 × 24 stroked SVG mark; `null` renders a rounded first-letter monogram. |
| `MarkColor` | `Color?` | `—` | Optional tint color for `Mark`; `null` uses secondary foreground color. |

### `GenerationPricing` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Input` | `double` | `—` | Uncached input rate in USD per million tokens. |
| `CachedInput` | `double?` | `—` | Cached input rate per million tokens; `null` bills cached tokens at `Input`. |
| `Output` | `double` | `—` | Output and reasoning rate in USD per million tokens. |
| `InputPerMillion` | `double` | `—` | Backward-compatible alias for `Input`. |
| `CachedInputPerMillion` | `double` | `—` | Backward-compatible alias for `CachedInput` (defaults to `Input` when unset). |
| `OutputPerMillion` | `double` | `—` | Backward-compatible alias for `Output`. |

### `GenerationStatsLabels` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Group` | `Func<string, string>` | `—` | Formats the accessible strip name from the model name (`"{model} stats"`). |
| `UnknownModel` | `string` | `—` | Fallback model label when no model name is supplied. |
| `Idle` | `string` | `—` | Header status label before a request is sent. |
| `Waiting` | `string` | `—` | Header status label while waiting for the first token. |
| `Streaming` | `string` | `—` | Header status label while tokens stream in. |
| `DoneIn` | `Func<string, string>` | `—` | Formats the completed status with total time (`"Done in 4.18s"`). |
| `Done` | `string` | `—` | Completed status label when total duration is unknown. |
| `StoppedAt` | `Func<string, string>` | `—` | Formats the stopped status with elapsed time (`"Stopped at 1.90s"`). |
| `Stopped` | `string` | `—` | Stopped status label when elapsed time is unknown. |
| `Failed` | `string` | `—` | Header status label when the request fails. |
| `DefaultError` | `string` | `—` | Fallback reason shown when `Status` is `Error` and `ErrorText` is empty. |
| `FirstToken` | `string` | `—` | Heading for the time-to-first-token cell. |
| `Speed` | `string` | `—` | Heading for the throughput cell. |
| `Output` | `string` | `—` | Heading for the output tokens cell. |
| `Cost` | `string` | `—` | Heading for the cost cell. |
| `SpeedUnit` | `string` | `—` | Unit appended to throughput values (`"tok/s"`). |
| `ToFirstToken` | `string` | `—` | Inline variant label following TTFT (`"to first token"`). |
| `TokensUnit` | `string` | `—` | Inline variant unit following output count (`"tokens"`). |
| `Currency` | `string` | `—` | Currency symbol prefixing cost values (`"$"`). |
| `NoValue` | `string` | `—` | Placeholder displayed when a metric has no data yet (`"—"`). |

### `GenerationStatsRun` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Model` | `GenerationModel?` | `—` | Model metadata credited for the simulated run. |
| `Pricing` | `GenerationPricing?` | `—` | Pricing rates used to calculate Rate and Cost columns. |
| `InputTokens` | `long` | `—` | Total prompt input tokens including cached tokens. |
| `CachedTokens` | `long` | `—` | Portion of input tokens served from prompt cache. |
| `OutputTokens` | `long` | `—` | Final output token count excluding reasoning tokens. |
| `ReasoningTokens` | `long` | `—` | Reasoning/thinking tokens; `0` omits the Reasoning row. |
| `TimeToFirstToken` | `TimeSpan` | `—` | Simulated delay before the first token arrives. |
| `PeakTokensPerSecond` | `double` | `—` | Peak streaming throughput in tokens/sec. |
| `FailAtTokens` | `long?` | `—` | Output token count at which attempt `1` fails; `null` never fails. |
| `ErrorText` | `string?` | `—` | Error message shown when `FailAtTokens` triggers. |

### `GenerationStatsSimulation` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Runs` | `IReadOnlyList<GenerationStatsRun>` | `—` | Ordered runs played by the virtual clock; reassigning restarts from index `0`. |
| `Loop` | `bool` | `—` | Loops across `Runs` continuously (`true` by default). |
| `Hold` | `bool` | `—` | Holds on the current settled or failed run while `true` (set automatically when expanded). |
| `Now` | `DateTimeOffset` | `—` | Current virtual clock timestamp inside the simulation. |
| `Run` | `GenerationStatsRun` | `—` | Active `GenerationStatsRun` on screen. |
| `Index` | `int` | `—` | Zero-based index of the active run within `Runs`. |
| `Status` | `GenerationStatus` | `—` | Current simulated `GenerationStatus`. |
| `StartedAt` | `DateTimeOffset?` | `—` | Virtual start timestamp for the active run. |
| `Usage` | `GenerationUsage` | `—` | Live simulated `GenerationUsage` snapshot. |
| `Error` | `string?` | `—` | Error text if the active simulated run failed. |

### `GenerationStatsVariant` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Card` | `0` | Bordered four-cell telemetry card for developer panels and evals. |
| `Inline` | `1` | Single quiet wrapping line sized for directly below an assistant chat reply. |

### `GenerationStatus` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Idle` | `0` | No active request; all telemetry cells display dashes. |
| `Waiting` | `1` | Request sent and awaiting first token; TTFT counts live. |
| `Streaming` | `2` | Tokens arriving; output, speed, cost, and sparkline update live. |
| `Done` | `3` | Response completed; metrics settle on exact figures (`"Done in 4.18s"`). |
| `Complete` | `3` | Backward-compatible alias for `Done`. |
| `Error` | `4` | Request failed; reveals error row with `ErrorText` and Retry. |
| `Stopped` | `5` | Generation stopped early (`"Stopped at 1.90s"`), preserving arrived counts. |

### `GenerationUsage` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `InputTokens` | `long?` | `—` | Total prompt input tokens including cached tokens. |
| `CachedTokens` | `long?` | `—` | Cached prompt tokens billed at `Pricing.CachedInput`. |
| `OutputTokens` | `long?` | `—` | Generated output tokens so far (excluding reasoning tokens). |
| `ReasoningTokens` | `long?` | `—` | Reasoning tokens billed at the output rate. |
| `Ttft` | `TimeSpan?` | `—` | Time elapsed from request start to the first token. |
| `Duration` | `TimeSpan?` | `—` | Total elapsed request duration from start to final token. |
| `TokensPerSecond` | `double?` | `—` | Provider-reported throughput; `null` derives speed from output tokens over generation time. |
| `CostUsd` | `double?` | `—` | Provider-reported total cost in USD; `null` derives cost from `Pricing`. |
| `TimeToFirstTokenMs` | `double?` | `—` | Backward-compatible millisecond alias for `Ttft`. |
| `DurationMs` | `double?` | `—` | Backward-compatible millisecond alias for `Duration`. |

## Related

- [Context window](/arc/context-window): 200-cell budget breakdown of a session's context window.
- [Agent status](/arc/agent-status): Compact live agent activity status pill.
- [Tool call](/arc/tool-call): Expandable structured tool invocation arguments & result card.
- [Agent timeline](/arc/agent-timeline): Chronological trace of agent steps, latency, and tokens.

## Source

- `src/AwA.Arc.Special.Ai.Ops/Ai/GenerationStats.cs`
- NuGet package: `AwAUI.Arc.Special.Ai`
