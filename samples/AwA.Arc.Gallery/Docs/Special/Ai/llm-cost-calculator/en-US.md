---
title: "LLM cost calculator"
summary: "An interactive LLM workload cost estimator where presets, stepped sliders, and prompt caching drive cheapest-first spring-ranked model comparison bars and rolling monthly totals."
---

<Demo name="Interactive LLM Cost Estimator" />

## When to use

`LlmCostCalculator` puts a transparent monthly cost estimate for an LLM workload inside a single panel. The header shows the selected model's monthly spend in large `240 ms` rolling odometer digits alongside optional prompt-cache savings. Workload preset pills (`Presets`), stepped sliders for input tokens, output tokens, requests/day, and cache hit rate, and a prompt-caching toggle adjust the traffic model, while every entry in `Models` ranks cheapest-first in a comparison list whose rows glide to new ranks on a `0.24 s` critically damped spring without reflow.

- **Pricing and billing pages**: let prospective customers model monthly spend across model tiers using their own token volumes and caching rates.
- **Model selection for product teams**: visualize how input length, output verbosity, daily request volume, and prompt caching shift the cheapest option.
- **Internal FinOps and migration tools**: compare vendor API rates before switching providers or setting monthly budgets.

## When not to use

- **Choosing an active model inside a chat input**: use [Model picker](/arc/model-picker) when users switch models without needing workload sliders.
- **Live token usage inside a single conversation**: use [Context window](/arc/context-window) for a 200-cell session budget view.
- **Metered historical spend or invoices**: `LlmCostCalculator` estimates projected monthly costs locally on-device; use charts or [Agent timeline](/arc/agent-timeline) for actual recorded usage.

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

<LlmCostCalculator Title="Estimated monthly cost"
                   Description="List API prices per 1M tokens · 30-day month"
                   Models="@_models"
                   Presets="@_presets"
                   Usage="@_usage"
                   CacheHitRate="0.60"
                   SelectedId="claude-sonnet-4"
                   OnUsageChanged="@HandleUsageChanged"
                   OnSelectedModelChanged="@HandleModelSelected" />
```

### Programmatic C# usage

```csharp
@using AwA.Arc.Special.Ai

var calculator = new LlmCostCalculator
{
    Models = priceList
        .Select(p => new LlmModelPrice(p.ApiId, p.Name, p.Provider, p.Input, p.Output, p.CachedInput))
        .ToList(),
    Description = $"List prices per 1M tokens, checked {priceList.CheckedOn:yyyy-MM-dd}",
    Note = "An estimate, not a quote. Calculated on this device, nothing was sent.",
    CacheHitRate = 0.60,
    DaysPerMonth = 30.0,
    OnUsageChanged = usage => Log($"Workload: {usage.InputTokens} in / {usage.OutputTokens} out, {usage.RequestsPerDay}/day"),
    OnSelectedModelChanged = (model, cost) => Log($"Selected {model.Name}: ${cost.Total:N2}/mo"),
};

// Reuse the exact same server-side cost math:
LlmCost estimate = LlmCostCalculator.ComputeCost(
    calculator.SelectedModel!,
    new LlmUsage(InputTokens: 16_000, OutputTokens: 500, RequestsPerDay: 5_000, Cached: true),
    cacheHitRate: 0.60);
```

Setting `Models` to `[]` renders the empty state (`"No models to compare"`) with dashed placeholders while keeping list height fixed; leaving `Models` `null` loads the curated 6-model catalog. Set `Presets` to `[]` to hide the preset strip, or supply custom `LlmUsagePreset` items—adjusting any slider away from a preset automatically highlights **Custom**.

### Anatomy

1. **Header total**: `Title`, `Description`, `240 ms` rolling monthly dollar total for `SelectedModel`, crossfading selected model subtitle (`"{name} · {provider}"`), and monthly prompt-cache savings badge.
2. **Workload presets & controls**: optional segmented preset pills (`Presets` + automatic `Custom` indicator), drag/keyboard stepped sliders (`Input tokens`, `Output tokens`, `Requests / day`, and optional `CacheHitRate` slider when `ShowCacheHitRateSlider` is `true`), and the `Cached input` toggle switch.
3. **Ranked model list**: cheapest-first list displaying each model's `16 px` `Mark` (or provider letter monogram), name, relative spend bar (with green cache-savings ghost segment when caching is active), and rolling monthly figure. Also supports `IsLoading` skeleton pulse and `ErrorText` + `AllowsRetry` recovery at constant height.
4. **Cost breakdown & footer**: 4-column (`2 × 2` compact) breakdown (`Input`, `Cached`, `Output`, `Per request`) above `Note`.

## Examples

### Custom model catalog & monogram fallback

Pass custom `LlmModelPrice` entries (USD per `1M` tokens, with optional `CachedInput` cache-read rate and `SvgDocument` `Mark`). Any model without a `Mark` automatically renders a tinted provider monogram square, and bars show a subtle green cache-savings segment when `Usage.Cached` is `true`.

<Demo name="Custom model catalog & monogram fallback" />

### Compact responsive layout (< 520 px)

`LlmCostCalculator` adapts to its own width (up to `720 px`, or overridden via `ContainerWidthOverride`): below `600 px` (`Narrow`), the workload sliders stack vertically; below `520 px` (`Compact`), the headline total stacks beneath the heading, each model's spend bar wraps to its own line (`58 px` rows instead of `44 px`), the breakdown wraps into a `2 × 2` grid, and list costs from `$100,000` upward condense to compact figures (`$420K`, `$4.2M`) while the headline total keeps full precision.

<Demo name="Compact responsive layout (< 520 px)" />

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`OnCacheHitRateChanged`, `OnReady`, `OnRetryRequested`, `OnSelectedModelChanged`, `OnUsageChanged`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

All retained `DrawingSurface` layers update through a single `UIClock` frame loop with zero per-frame DOM rebuilds and zero idle timers when settled:

| Change | `Full` | `Reduced` | `Off` |
| --- | --- | --- | --- |
| Row re-ranking (`translateY`) | Rows glide to new rank on a `0.24 s` critically damped spring without reflow | Jumps immediately | Jumps immediately |
| Spend bars | Relative bars follow the same `0.24 s` spring | Jumps immediately | Jumps immediately |
| Rolling dollar figures | Tabular digits roll over `240 ms` ease-out | Jumps immediately | Jumps immediately |
| Selection & list view state | Subtitle and state layers crossfade (`100 ms` out / `160 ms` in); row tint fades `160 ms` | Short fade | Immediate |
| Loading skeleton | Placeholder rows pulse smoothly at fixed height | Still | Still |

## Accessibility and keyboard

- The calculator presents as a labeled region (`Title`), with the ranked model list exposed in rank order as radio options where each row announces model, provider, rank, and monthly cost.
- Sliders expose real token and request counts rather than internal step indices, and a `450 ms` debounced polite live region (`aria-live="polite"`) announces the selected model's monthly cost and rank only after dragging settles.
- Selection combines a tinted row, accent bar, and selection state rather than color alone; `ErrorText` pairs an alert glyph with actionable text and optional **Try again**.

### Keyboard interaction

| Key | Action |
| --- | --- |
| `Tab` / `Shift+Tab` | Moves across preset pills, sliders (including `-`/`+` steppers), Cached input toggle, selected model row, and **Try again** when in error. |
| `ArrowLeft` / `ArrowRight` | Switches workload presets or steps the focused slider by one increment. |
| `PageUp` / `PageDown` | Steps the focused slider by a larger coarse increment. |
| `ArrowUp` / `ArrowDown` | Moves selection and focus up or down the ranked model list. |
| `Home` / `End` | Jumps to min/max on a slider or cheapest/most expensive model in the list. |
| `Enter` / `Space` | Activates a preset, toggles Cached input, selects a model row, or clicks **Try again**. |

## API reference

Public properties and callbacks on `LlmCostCalculator`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `AllowsRetry` | `bool` | `false` | Displays the **Try again** button in error state and invokes `OnRetryRequested`. |
| `CacheHitRate` | `double` | `0.60` | Fraction of input tokens billed at `CachedInput` rate (`0..1`). |
| `ContainerWidthOverride` | `double?` | `null` | Overrides responsive width for Narrow (`< 600 px`) and Compact (`< 520 px`) testing. |
| `DaysPerMonth` | `double` | `30.0` | Billing days per month used in monthly cost totals. |
| `Description` | `string` | `"List API prices per 1M tokens · 30-day month"` | Subtitle and pricing source note. |
| `ErrorText` | `string?` | `null` | Displays the error state with optional **Try again** button instead of the list. |
| `IsLoading` | `bool` | `false` | Shows pulsing skeleton placeholder rows at exact list height and disables controls. |
| `Labels` | `LlmCostCalculatorLabels` | `Default` | Localization strings and format delegates. |
| `MotionLevelOverride` | `ArcMotionLevel?` | `null` | Overrides theme `Full` / `Reduced` / `Off` motion level. |
| `Note` | `string` | `"An estimate, not a quote. Calculated on this device, nothing was sent."` | Fine print displayed at the bottom of the panel. |
| `SelectedId` | `string?` | `"claude-sonnet-4"` | Selected model id for the headline total and breakdown; unknown ids fall back to cheapest. |
| `ShowCacheHitRateSlider` | `bool` | `true` | Displays the interactive prompt cache hit rate percentage slider. |
| `Title` | `string` | `"Estimated monthly cost"` | Card heading text. |
| `Usage` | `LlmUsage?` | `(4000, 800, 2500, true)` | Workload tokens in/out per request, requests/day, and caching toggle. |
| `Models` | `IReadOnlyList<LlmModelPrice>?` | `Curated 6 models` | Models to rank and compare (USD per `1M` tokens). Empty list renders the empty state. |
| `Presets` | `IReadOnlyList<LlmUsagePreset>?` | `4 presets` | Workload preset pills; empty list hides the presets row. |
| `OnCacheHitRateChanged` | `Action<double>?` | `null` | Invoked when the cache hit rate slider changes. |
| `OnReady` | `Action<LlmCostCalculator>?` | `null` | Invoked once mounted for imperative inspection and testing. |
| `OnRetryRequested` | `Action?` | `null` | Invoked when the user clicks **Try again** in the error state. |
| `OnSelectedModelChanged` | `Action<LlmModelPrice, LlmCost>?` | `null` | Invoked when the user selects a different model row. |
| `OnUsageChanged` | `Action<LlmUsage>?` | `null` | Invoked when any usage slider, preset, or cache toggle changes. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `SelectedCacheSavings` | `double` | `Read-only` | Read-only monthly USD savings from prompt caching for `SelectedModel`. |
| `SelectedCost` | `LlmCost` | `Read-only` | Read-only computed `LlmCost` breakdown for `SelectedModel`. |
| `SelectedModel` | `LlmModelPrice?` | `Read-only` | Read-only resolved `LlmModelPrice` currently selected. |

## Supporting types

### `ArcMotionLevel` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Full` | `0` | Full spring rank glides, spend bar springs, rolling odometer figures, and crossfades. |
| `Reduced` | `1` | Reduced motion: short crossfades without rank glides, rolling figures, or skeleton pulse. |
| `Off` | `2` | Motion disabled: all ranks, bars, totals, and state transitions snap immediately. |

### `LlmCost` (struct)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Input` | `double` | `—` | Monthly uncached input cost in US dollars. |
| `Cached` | `double` | `—` | Monthly cached input cost in US dollars. |
| `Output` | `double` | `—` | Monthly output cost in US dollars. |
| `Total` | `double` | `—` | Total monthly cost (`Input + Cached + Output`). |
| `PerRequest` | `double` | `—` | Average cost per single request in US dollars. |
| `CachedInput` | `double` | `—` | Alias for `Cached`. |

### `LlmCostCalculatorLabels` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Title` | `string` | `—` | Default card heading when `Title` is unset. |
| `Description` | `string` | `—` | Default subtitle when `Description` is unset. |
| `Note` | `string` | `—` | Default fine print when `Note` is unset. |
| `PerMonth` | `string` | `—` | Unit suffix after the headline total (`"/mo"`). |
| `Workload` | `string` | `—` | Accessible name of the workload presets strip. |
| `Custom` | `string` | `—` | Pill label highlighted when sliders match no preset. |
| `InputTokens` | `string` | `—` | Label for the input tokens per request slider. |
| `OutputTokens` | `string` | `—` | Label for the output tokens per request slider. |
| `RequestsPerDay` | `string` | `—` | Label for the requests per day slider. |
| `CacheHitRate` | `string` | `—` | Label for the prompt cache hit rate percentage slider. |
| `Count` | `Func<int, string>` | `—` | Formats slider token or request counts (e.g. `"16,000"`). |
| `CachedInput` | `string` | `—` | Label for the prompt caching toggle switch. |
| `CacheShare` | `Func<double, string>` | `—` | Note beside the cache switch formatted from `CacheHitRate` (`"60% at the cache rate"`). |
| `CacheSavings` | `Func<string, string>` | `—` | Formats the monthly cache savings callout (`"Saves $420/mo"`). |
| `ModelList` | `string` | `—` | Accessible name of the ranked model comparison list. |
| `Row` | `Func<string, string, int, int, string, string>` | `—` | Formats a row's accessible name from model, provider, rank, count, and monthly cost. |
| `Selected` | `Func<string, string, string>` | `—` | Formats the selected model subtitle (`"{name} · {provider}"`). |
| `Input` | `string` | `—` | Breakdown column label for uncached input spend. |
| `Cached` | `string` | `—` | Breakdown column label for cached input spend. |
| `Output` | `string` | `—` | Breakdown column label for output spend. |

### `LlmModelPrice` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Stable identifier matched against `SelectedId`. |
| `Name` | `string` | `—` | Model display name shown in the ranked list and header subtitle. |
| `Provider` | `string` | `—` | Provider name used for subtitle and monogram fallback initial. |
| `Input` | `double` | `—` | Uncached input price in USD per `1M` tokens. |
| `Output` | `double` | `—` | Output price in USD per `1M` tokens. |
| `CachedInput` | `double?` | `—` | Optional cache-read price per `1M` tokens; `null` bills cached tokens at `Input`. |
| `Mark` | `SvgDocument?` | `—` | Optional `16 px` vector mark; `null` draws a tinted provider monogram square. |
| `MarkColor` | `Color?` | `—` | Optional tint color applied to `Mark`. |

### `LlmUsage` (struct)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `InputTokens` | `int` | `—` | Average input tokens per request. |
| `OutputTokens` | `int` | `—` | Average output tokens per request. |
| `RequestsPerDay` | `int` | `—` | Number of requests processed per day. |
| `Cached` | `bool` | `—` | Whether prompt caching is enabled for the workload. |

### `LlmUsagePreset` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Stable identifier for the workload preset pill. |
| `Label` | `string` | `—` | Short label displayed inside the segmented preset strip. |
| `Usage` | `LlmUsage` | `—` | Workload parameters applied when the preset is selected. |

## Related

- [Context window](/arc/context-window): Live 200-cell token budget breakdown of one conversation.
- [Agent timeline](/arc/agent-timeline): Time, tokens, and cost trace for one agent run.
- [Slider](/arc/slider): Stepped range slider used inside the workload controls.
- [Segmented control](/arc/segmented-control): Segmented pill selector used for workload presets.
- [Model picker](/arc/model-picker): Model selector for chat composers without cost modeling.

## Source

- `src/AwA.Arc.Special.Ai.Ops/Ai/LlmCostCalculator.cs`
- NuGet package: `AwAUI.Arc.Special.Ai`
