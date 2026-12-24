---
title: "LLM cost calculator"
summary: "Interactive input/output token pricing estimator."
---

<Demo name="Interactive LLM Cost Estimator" />

## When to use

`LlmCostCalculator` — Interactive input/output token pricing estimator.

- Use when you need interactive input/output token pricing estimator.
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

### Custom model catalog & monogram fallback

Pass any custom pricing catalog with optional SVG marks (models without a mark automatically display a provider monogram square) and custom cache hit rate. Cache-enabled bars show a subtle green savings ghost segment.

<Demo name="Custom model catalog & monogram fallback" />

### Compact responsive layout (< 520 px)

Below 520 px the headline total stacks beneath the heading, each model's relative spend bar wraps cleanly to its own line (58 px rows), sliders stack vertically, and the breakdown wraps into a 2×2 grid.

<Demo name="Compact responsive layout (< 520 px)" />

## Anatomy and states

Interactive LLM workload cost estimator with rolling odometer figures, workload presets, drag/keyboard sliders, spring-ranked model comparison bars, and prompt cache savings breakdown.

`LlmCostCalculator` renders custom geometry through AwAUI's retained drawing surface (`DrawingSurface` / `PaintSurface`), updating automatically when theme tokens or DPI change.

### Interaction states

- **Loading** (`IsLoading`): indicates asynchronous progress and prevents duplicate triggers while active.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- Cheapest-first ranked model comparison list where rows glide to new ranks on a critically damped 0.24 s spring (`translateY`) without reflow or focus loss, spring-animated relative spend bars with cache-savings ghost segments, provider marks/monograms, and rolling monthly figures.
- Loading skeleton pulse, error + retry, and empty states holding constant list height; 4-column (2×2 compact) rolling breakdown; responsive Narrow (< 600 px) and Compact (< 520 px) breakpoints; 450 ms debounced status announcements; Light/Dark OKLCH palette; and `Full`/`Reduced`/`Off` motion compliance.
- Interactive LLM workload cost estimator with rolling odometer figures, workload presets, drag/keyboard sliders, spring-ranked model comparison bars, and prompt cache savings breakdown.
- Honors `ArcThemeManager.MotionLevel`: **Full** plays spring/transition motion, **Reduced** falls back to short crossfades without spatial movement, and **Off** snaps immediately.
- Drives time-based animations through AwAUI's `UIClock` so timing stays deterministic across desktop, headless tests, and browser frames.

## Accessibility and keyboard

- Interactive drag & keyboard stepped sliders (with `-`/`+` steppers) for input tokens, output tokens, requests/day, and prompt cache hit rate %, plus a prompt-caching switch.
- Cheapest-first ranked model comparison list where rows glide to new ranks on a critically damped 0.24 s spring (`translateY`) without reflow or focus loss, spring-animated relative spend bars with cache-savings ghost segments, provider marks/monograms, and rolling monthly figures.
- Interactive LLM workload cost estimator with rolling odometer figures, workload presets, drag/keyboard sliders, spring-ranked model comparison bars, and prompt cache savings breakdown.
- **ARIA attributes**: `aria-checked`, `aria-hidden`, `aria-label`, `aria-live`, `aria-pressed`.
- Provide a descriptive `aria-label` (via `Rest` or `Attributes`) whenever a trigger uses an icon without visible text.

### Keyboard interaction

| Key | Action |
| --- | --- |
| `ArrowDown` | Moves focus or selection to the next item, row, or step. |
| `ArrowLeft` | Moves left, decrements the value, or collapses an expanded item. |
| `ArrowRight` | Moves right, increments the value, or expands a collapsed item. |
| `ArrowUp` | Moves focus or selection to the previous item, row, or step. |
| `End` | Jumps to the last item, maximum value, or end of the view. |
| `Enter` | Activates the focused control or confirms the current selection. |
| `Home` | Jumps to the first item, minimum value, or start of the view. |
| `PageDown` | Moves selection or viewport forward by one page. |
| `PageUp` | Moves selection or viewport backward by one page. |
| `Space` | Activates the focused control, toggles selection, or opens the menu. |

## Responsive and performance notes

- **Responsive**: Loading skeleton pulse, error + retry, and empty states holding constant list height; 4-column (2×2 compact) rolling breakdown; responsive Narrow (< 600 px) and Compact (< 520 px) breakpoints; 450 ms debounced status announcements; Light/Dark OKLCH palette; and `Full`/`Reduced`/`Off` motion compliance.
- **Performance**: Interactive LLM workload pricing calculator rebuilt on retained DrawingSurface layers driven by a single UIClock loop with strictly zero per-frame DOM rebuilds: Headline monthly total with 240 ms ease-out rolling odometer digits, crossfading selected model subtitle, and monthly prompt-cache savings callout.
- **Performance**: Interactive drag & keyboard stepped sliders (with `-`/`+` steppers) for input tokens, output tokens, requests/day, and prompt cache hit rate %, plus a prompt-caching switch.
- **Performance**: Cheapest-first ranked model comparison list where rows glide to new ranks on a critically damped 0.24 s spring (`translateY`) without reflow or focus loss, spring-animated relative spend bars with cache-savings ghost segments, provider marks/monograms, and rolling monthly figures.
- **Performance**: Interactive LLM workload cost estimator with rolling odometer figures, workload presets, drag/keyboard sliders, spring-ranked model comparison bars, and prompt cache savings breakdown.

## API reference

Public properties and callbacks on `LlmCostCalculator`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `AllowsRetry` | `bool` | `false` | Displays the Try again button in error state and invokes OnRetryRequested. |
| `CacheHitRate` | `double` | `0.60` | Fraction of input tokens billed at the cache read rate (0..1). |
| `ContainerWidthOverride` | `double?` | `null` | Overrides responsive width for Narrow (< 600 px) and Compact (< 520 px) layouts. |
| `DaysPerMonth` | `double` | `30.0` | Billing days per month. |
| `Description` | `string` | `"List API prices per 1M tokens · 30-day month"` | Subtitle / pricing source note. Defaults to Description. |
| `ErrorText` | `string?` | `null` | Shows the error state with optional Try again retry button. |
| `IsLoading` | `bool` | `false` | Shows pulsing placeholder skeleton rows with exact list geometry and disables controls. |
| `Labels` | `LlmCostCalculatorLabels` | `Default` | Localization strings and format delegates. |
| `MotionLevelOverride` | `ArcMotionLevel?` | `null` | Overrides Arc theme motion level (Full, Reduced, Off). |
| `Note` | `string` | `"An estimate, not a quote. Calculated on this device, nothing was sent."` | Fine print at the bottom of the panel. Defaults to Note. |
| `SelectedId` | `string?` | `"claude-sonnet-4"` | Selected model id for the headline total and breakdown; unknown id falls back to cheapest. |
| `ShowCacheHitRateSlider` | `bool` | `true` | Displays the interactive prompt cache hit rate % slider. |
| `Title` | `string` | `"Estimated monthly cost"` | Card heading. Defaults to Title. |
| `Usage` | `LlmUsage?` | `(4000, 800, 2500, true)` | Workload tokens in/out per request, requests/day, and prompt caching flag. |
| `Models` | `IReadOnlyList<LlmModelPrice>?` | `Curated 6 models` | Models to rank and compare (USD per 1M tokens). Empty list shows the empty state. |
| `Presets` | `IReadOnlyList<LlmUsagePreset>?` | `4 presets` | Workload preset pills. Empty list hides the presets row; custom inputs light up Custom. |
| `OnCacheHitRateChanged` | `Action<double>?` | `null` | Invoked when the cache hit rate slider changes. |
| `OnReady` | `Action<LlmCostCalculator>?` | `null` | Invoked once mounted (useful for imperative control and fidelity testing). |
| `OnRetryRequested` | `Action?` | `null` | Invoked when the user clicks Try again in the error state. |
| `OnSelectedModelChanged` | `Action<LlmModelPrice, LlmCost>?` | `null` | Invoked when the user picks a different model row. |
| `OnUsageChanged` | `Action<LlmUsage>?` | `null` | Invoked when any usage slider, preset, or cache toggle changes. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `SelectedCacheSavings` | `double` | `not extracted` | Read-only selected cache savings state exposed by the component. |
| `SelectedCost` | `LlmCost` | `not extracted` | Read-only selected cost state exposed by the component. |
| `SelectedModel` | `LlmModelPrice?` | `not extracted` | Read-only selected model state exposed by the component. |

## Supporting types

### `ArcMotionLevel` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Full` | `0` | Full spring physics and transitions. |
| `Reduced` | `1` | Reduced motion: quick fades, no scale/stretch springs. |
| `Off` | `2` |  |

### `LlmCost` (struct)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Input` | `double` | `—` | Numeric value supplied by the consuming application. |
| `Cached` | `double` | `—` | Numeric value supplied by the consuming application. |
| `Output` | `double` | `—` | Numeric value supplied by the consuming application. |
| `Total` | `double` | `—` | Numeric value supplied by the consuming application. |
| `PerRequest` | `double` | `—` | Numeric value supplied by the consuming application. |
| `CachedInput` | `double` | `—` | Numeric value supplied by the consuming application. |

### `LlmCostCalculatorLabels` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Title` | `string` | `—` | The heading, unless Title is explicitly set. |
| `Description` | `string` | `—` | The line under the heading, unless Description is explicitly set. |
| `Note` | `string` | `—` | The fine print, unless Note is explicitly set. |
| `PerMonth` | `string` | `—` | The unit after the large total. |
| `Workload` | `string` | `—` | The accessible name of the presets row. |
| `Custom` | `string` | `—` | The segment that lights up when the sliders match no preset. |
| `InputTokens` | `string` | `—` | The input tokens per request slider label. |
| `OutputTokens` | `string` | `—` | The output tokens per request slider label. |
| `RequestsPerDay` | `string` | `—` | The requests per day slider label. |
| `CacheHitRate` | `string` | `—` | The prompt cache hit rate percentage slider label. |
| `Count` | `Func<int, string>` | `—` | Formats a slider's token or request count (e.g. `"16,000"`). |
| `CachedInput` | `string` | `—` | The cache switch label. |
| `CacheShare` | `Func<double, string>` | `—` | The note beside the cache switch, from the cache hit rate (0 to 1): `"60% at the cache rate"`. |
| `CacheSavings` | `Func<string, string>` | `—` | Formats cache savings callout from the saved monthly amount (already formatted): `"Saves $420/mo"`. |
| `ModelList` | `string` | `—` | The accessible name of the ranked model list. |
| `Row` | `Func<string, string, int, int, string, string>` | `—` | A row's accessible name, from model, provider, 1-based rank, model count, and monthly cost. |
| `Selected` | `Func<string, string, string>` | `—` | The selected model subtitle under the total: `"{name} · {provider}"`. |
| `Input` | `string` | `—` | The breakdown label for uncached input. |
| `Cached` | `string` | `—` | The breakdown label for cached input. |
| `Output` | `string` | `—` | The breakdown label for output. |

### `LlmModelPrice` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Stable identifier for the model instance. |
| `Name` | `string` | `—` | Display or lookup name for the model instance. |
| `Provider` | `string` | `—` | Text data supplied by the consuming application. |
| `Input` | `double` | `—` | Numeric value supplied by the consuming application. |
| `Output` | `double` | `—` | Numeric value supplied by the consuming application. |
| `CachedInput` | `double?` | `—` | Structured data supplied by the consuming application. |
| `Mark` | `SvgDocument?` | `—` | Optional 16px vector mark drawn beside the model name; null renders a provider monogram square. |
| `MarkColor` | `Color?` | `—` | Optional tint color for Mark; null uses the row's secondary text color. |

### `LlmUsage` (struct)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `InputTokens` | `int` | `—` | Numeric value supplied by the consuming application. |
| `OutputTokens` | `int` | `—` | Numeric value supplied by the consuming application. |
| `RequestsPerDay` | `int` | `—` | Numeric value supplied by the consuming application. |
| `Cached` | `bool` | `—` | Boolean state or feature flag supplied by the consuming application. |

### `LlmUsagePreset` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Stable identifier for the model instance. |
| `Label` | `string` | `—` | Display label shown in the UI. |
| `Usage` | `LlmUsage` | `—` | Structured data supplied by the consuming application. |

## Related

- [Agent status](/arc/agent-status): Compact live agent activity status pill.
- [Tool call](/arc/tool-call): Expandable structured tool invocation arguments & result card.
- [Agent plan](/arc/agent-plan): Step-by-step executable agent plan checklist.
- [Agent timeline](/arc/agent-timeline): Chronological trace of agent steps, latency and tokens.
- [Context window](/arc/context-window): Token budget meter visualizing system, prompt and history usage.

## Source

- `src/AwA.Arc.Special.Ai.Ops/Ai/LlmCostCalculator.cs`
- NuGet package: `AwAUI.Arc.Special.Ai`
