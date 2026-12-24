---
title: "Model card"
summary: "LLM capability card with context length, speed and pricing."
---

<Demo name="Interactive model switcher & live cost estimator" />

## When to use

`ModelCard` — LLM capability card with context length, speed and pricing.

- Use when you need LLM capability card with context length, speed and pricing.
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

### Side-by-side Compare mode

Compare crossfades (100 ms out / 160 ms in) to a side-by-side table against any rival in the pool, highlighting winning values with a green checkmark, formatted margin (+25%, 2.5x, −20%, +2.3, +3 mo), 36×4 px mini benchmark bars, and a win tally.

<Demo name="Side-by-side Compare mode" />

### Loading skeleton, Error & Empty states

All four stacked panels keep a stable frame: Loading pulses between 0.5 and 1.0 over 1.6 s in Full motion; Error presents a Danger alert glyph and Retry action; Empty preserves the card chrome with "No model selected" and "Not listed" placeholders.

<Demo name="Loading skeleton, Error & Empty states" />

## Anatomy and states

1:1 fidelity Arc ModelCard built on retained DrawingSurfaces with 0 per-frame DOM rebuilds.

`ModelCard` renders custom geometry through AwAUI's retained drawing surface (`DrawingSurface` / `PaintSurface`), updating automatically when theme tokens or DPI change.

### Interaction states

- **Loading** (`IsLoading`): indicates asynchronous progress and prevents duplicate triggers while active.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-success`, `--arc-surface`

## Motion

- Details panel: 2-line crossfading summary, all 7 modality chips (solid vs dashed `[3,3]` unsupported), 3 spec tiles (Context window with 4 px gauge & rolling page count, Max output, ISO Knowledge cutoff), Input/Output/Cached pricing tiles, 9-stop geometric monthly volume slider with live rolling cost estimate, and interactive benchmark bars (0.24 s critically-damped spring, 40 ms stagger reveal, hover/focus 0.5 dim emphasis, 2-line rank & gap readout).
- Compare panel: rival selector, side-by-side metric & benchmark table with 36×4 px mini spring bars, green checkmarks + formatted margins (`+25%`, `2.5x`, `−20%`, `+2.3`, `+3 mo`), win tally, and optional footnote.
- Loading & Error panels: pulsing skeleton (1.6 s cosine in Full motion, static in Reduced/Off) and centered error state with Retry action.
- Footer: monospace API model ID, Copy model ID button with 1.5 s Copy → Check morph, and Select model action.
- Honors `ArcThemeManager.MotionLevel`: **Full** plays spring/transition motion, **Reduced** falls back to short crossfades without spatial movement, and **Off** snaps immediately.
- Drives time-based animations through AwAUI's `UIClock` so timing stays deterministic across desktop, headless tests, and browser frames.

## Accessibility and keyboard

- Details panel: 2-line crossfading summary, all 7 modality chips (solid vs dashed `[3,3]` unsupported), 3 spec tiles (Context window with 4 px gauge & rolling page count, Max output, ISO Knowledge cutoff), Input/Output/Cached pricing tiles, 9-stop geometric monthly volume slider with live rolling cost estimate, and interactive benchmark bars (0.24 s critically-damped spring, 40 ms stagger reveal, hover/focus 0.5 dim emphasis, 2-line rank & gap readout).
- **ARIA attributes**: `aria-label`, `aria-live`, `aria-pressed`.
- Provide a descriptive `aria-label` (via `Rest` or `Attributes`) whenever a trigger uses an icon without visible text.

### Keyboard interaction

| Key | Action |
| --- | --- |
| `ArrowDown` | Moves focus or selection to the next item, row, or step. |
| `ArrowLeft` | Moves left, decrements the value, or collapses an expanded item. |
| `ArrowRight` | Moves right, increments the value, or expands a collapsed item. |
| `ArrowUp` | Moves focus or selection to the previous item, row, or step. |
| `End` | Jumps to the last item, maximum value, or end of the view. |
| `Home` | Jumps to the first item, minimum value, or start of the view. |

## Responsive and performance notes

- **Responsive**: Details panel: 2-line crossfading summary, all 7 modality chips (solid vs dashed `[3,3]` unsupported), 3 spec tiles (Context window with 4 px gauge & rolling page count, Max output, ISO Knowledge cutoff), Input/Output/Cached pricing tiles, 9-stop geometric monthly volume slider with live rolling cost estimate, and interactive benchmark bars (0.24 s critically-damped spring, 40 ms stagger reveal, hover/focus 0.5 dim emphasis, 2-line rank & gap readout).
- **Performance**: Details panel: 2-line crossfading summary, all 7 modality chips (solid vs dashed `[3,3]` unsupported), 3 spec tiles (Context window with 4 px gauge & rolling page count, Max output, ISO Knowledge cutoff), Input/Output/Cached pricing tiles, 9-stop geometric monthly volume slider with live rolling cost estimate, and interactive benchmark bars (0.24 s critically-damped spring, 40 ms stagger reveal, hover/focus 0.5 dim emphasis, 2-line rank & gap readout).

## API reference

Public properties and callbacks on `ModelCard`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `AllowEmpty` | `bool` | `false` | When true and Model is null, renders the empty "No model selected" card instead of the default sample model. |
| `Benchmark` | `string?` | `first scored` | Benchmark ID currently displayed in the Details bar chart. |
| `CanRetry` | `bool` | `false` | Shows a Retry button in the error state. |
| `CanSelect` | `bool` | `true` | Shows the Select model action in the footer (default true). |
| `CompareWith` | `string?` | `first rival` | Rival model ID selected in Compare view. |
| `Currency` | `string` | `"USD"` | ISO 4217 currency code used to format prices and cost estimates. |
| `ErrorText` | `string?` | `null` | Replaces the body with an error message when non-empty. |
| `InputShare` | `double` | `0.75` | Share of monthly tokens billed at input price (remainder at output price). |
| `IsLoading` | `bool` | `false` | Displays the pulsing loading skeleton and disables view switching. |
| `IsSample` | `bool` | `false` | Marks prices and scores as samples in the benchmark caption and compare footnote. |
| `IsSelected` | `bool` | `false` | Selected state of the Select model button. |
| `Labels` | `ModelCardLabels` | `Default` | All visible copy and formatting functions for localization. |
| `Model` | `ModelCardModel?` | `ClaudeSonnet4 (sample)` | Primary model specification rendered by the card; null with AllowEmpty=true shows the empty state. |
| `MonthlyTokens` | `long` | `100_000_000` | Monthly token volume for the cost estimator, snapped to 9 geometric stops (1M..1B). |
| `MotionLevelOverride` | `ArcMotionLevel?` | `null` | Per-instance Full / Reduced / Off motion compliance override. |
| `Note` | `string?` | `null` | Optional footnote under the compare table; null falls back to sample footnote when IsSample is true. |
| `SelectLabel` | `string?` | `null` | Custom label for the Select button; null uses UseModel. |
| `View` | `ModelCardView` | `Details` | Active panel view: Details or Compare. |
| `Benchmarks` | `IReadOnlyList<ModelCardBenchmark>?` | `DefaultBenchmarks` | Ordered benchmarks offered in the switcher and Compare table. |
| `Rivals` | `IReadOnlyList<ModelCardModel>?` | `DefaultRivals` | Pool of rival models for benchmark rows and Compare mode; the primary model is automatically filtered out. |
| `OnBenchmarkChanged` | `Action<string>?` | `null` | Invoked when switching the active benchmark. |
| `OnCompareWithChanged` | `Action<string>?` | `null` | Invoked when switching the active rival model. |
| `OnIdCopied` | `Action<string>?` | `null` | Invoked when the model API ID is copied. |
| `OnMonthlyTokensChanged` | `Action<long>?` | `null` | Invoked when the monthly token volume changes via the slider. |
| `OnReady` | `Action<ModelCard>?` | `null` | Invoked once mounted with this instance for imperative control or testing. |
| `OnRetry` | `Action?` | `null` | Invoked when the user clicks Retry in the error state. |
| `OnSelect` | `Action<ModelCardModel>?` | `null` | Invoked when the user clicks Select model. |
| `OnViewChanged` | `Action<ModelCardView>?` | `null` | Invoked when switching between Details and Compare. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## Supporting types

### `ArcMotionLevel` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Full` | `0` | Full spring physics and transitions. |
| `Reduced` | `1` | Reduced motion: quick fades, no scale/stretch springs. |
| `Off` | `2` |  |

### `ModelCardBenchmark` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | The API model id, shown in the footer and copied by Copy model id. |
| `Name` | `string` | `—` | The model's display name. |
| `ShortName` | `string?` | `—` | Text data supplied by the consuming application. |
| `Description` | `string?` | `—` | Human-readable descriptive text. |
| `Max` | `double` | `—` | Numeric value supplied by the consuming application. |
| `Unit` | `string` | `—` | Text data supplied by the consuming application. |

### `ModelCardLabels` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `NoModel` | `string` | `—` | The name the header shows while the card has no model. |
| `Details` | `string` | `—` | The label of the Details view tab. |
| `Compare` | `string` | `—` | The label of the Compare switch/tab in the header. |
| `Text` | `string` | `—` | The modality chips, in order: text, image, PDF, audio, video, tools, reasoning. |
| `Image` | `string` | `—` | Text data supplied by the consuming application. |
| `Pdf` | `string` | `—` | Text data supplied by the consuming application. |
| `Audio` | `string` | `—` | Text data supplied by the consuming application. |
| `Video` | `string` | `—` | Text data supplied by the consuming application. |
| `Tools` | `string` | `—` | Text data supplied by the consuming application. |
| `Reasoning` | `string` | `—` | Text data supplied by the consuming application. |
| `Supported` | `string` | `—` | What screen readers add to a chip the model supports. |
| `NotSupported` | `string` | `—` | What screen readers add to a chip the model does not support. |
| `ContextWindow` | `string` | `—` | The spec labels. |
| `MaxOutput` | `string` | `—` | Text data supplied by the consuming application. |
| `KnowledgeCutoff` | `string` | `—` | Text data supplied by the consuming application. |
| `Pages` | `string` | `—` | The unit after the page count under the context window ("≈ 1,500 pages"). |
| `PricesHeading` | `string` | `—` | The heading of the prices. |
| `Input` | `string` | `—` | The price labels. |
| `Output` | `string` | `—` | Text data supplied by the consuming application. |
| `CachedInput` | `string` | `—` | Text data supplied by the consuming application. |

### `ModelCardModalities` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `None` | `0` | Nothing listed. |
| `Text` | `1` | Text in and out. |
| `Image` | `2` | Images as input. |
| `Pdf` | `4` | PDF documents as input. |
| `Audio` | `8` | Audio as input. |
| `Video` | `16` | Video as input. |
| `Tools` | `32` | Tool (function) calling. |
| `Reasoning` | `64` | Extended reasoning. |

### `ModelCardModel` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | The API model id, shown in the footer and copied by Copy model id. |
| `Name` | `string` | `—` | The model's display name. |
| `Provider` | `string?` | `—` | Who makes the model. |
| `Mark` | `SvgDocument?` | `—` | Optional 24×24 stroked SVG mark (Lucide style). Null shows the first letter of the name in a tinted rounded square. |
| `MarkColor` | `Color?` | `—` | Optional mark color and tint of its square; null uses the theme accent. |
| `Summary` | `string?` | `—` | One-sentence summary (two reserved lines; three on compact cards). |
| `Modalities` | `ModelCardModalities` | `—` | Capabilities and input modalities supported by the model. |
| `ContextWindow` | `long?` | `—` | The context window in tokens (e.g. 1_000_000 reads as 1M). |
| `MaxOutput` | `long?` | `—` | The maximum tokens one response can hold. |
| `KnowledgeCutoff` | `string?` | `—` | Training cutoff as ISO month ("2026-03" -> "Mar 2026") or display text as-is. |
| `Pricing` | `ModelCardPricing?` | `—` | Prices per million tokens. |
| `Scores` | `IReadOnlyDictionary<string, double>?` | `—` | Benchmark scores keyed by Id. |

### `ModelCardPricing` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Input` | `double` | `—` | Numeric value supplied by the consuming application. |
| `Output` | `double` | `—` | Numeric value supplied by the consuming application. |
| `CachedInput` | `double?` | `—` | Structured data supplied by the consuming application. |

### `ModelCardView` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Details` | `0` | The model's summary, modalities, limits, prices, cost estimate and benchmarks. |
| `Compare` | `1` | A side-by-side table against one rival. |

## Related

- [Agent status](/arc/agent-status): Compact live agent activity status pill.
- [Tool call](/arc/tool-call): Expandable structured tool invocation arguments & result card.
- [Agent plan](/arc/agent-plan): Step-by-step executable agent plan checklist.
- [Agent timeline](/arc/agent-timeline): Chronological trace of agent steps, latency and tokens.
- [Context window](/arc/context-window): Token budget meter visualizing system, prompt and history usage.

## Source

- `src/AwA.Arc.Special.Ai.Ops/Ai/ModelCard.cs`
- NuGet package: `AwAUI.Arc.Special.Ai`
