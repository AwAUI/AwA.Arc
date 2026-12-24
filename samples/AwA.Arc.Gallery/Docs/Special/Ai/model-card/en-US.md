---
title: "Model card"
summary: "A model details card where switching models rolls every price, limit and score in place, a volume slider estimates monthly cost, benchmark bars show each model's rank, and Compare crossfades to a side-by-side table against any rival."
---

<Demo name="Interactive model switcher & live cost estimator" />

## When to use

`ModelCard` describes one AI model: what modalities it accepts, how much context it holds, what each million tokens costs, and how it scores against close rivals. Switching models rolls every price, limit, and score to its new value in place, a geometric volume slider estimates monthly cost live, and a Compare toggle crossfades to a side-by-side table against any rival. Every panel shares one stacked grid cell so the card never changes height between models, views, or states.

- **Detail pane of a model picker**: show what the highlighted model supports and what it costs before a user locks it in as a default.
- **Model catalog or marketplace pages**: pair token limits, per-million pricing, and a quick benchmark comparison against close alternatives.
- **Workspace model settings**: let team admins inspect context capacity and run a side-by-side check against a candidate upgrade.

## When not to use

- **Choosing among dozens of models in one list**: render a compact [Model picker](/arc/model-picker) or [Model menu](/arc/model-menu) and bind a single `ModelCard` to the highlighted item; the card is a detail pane, not a list row.
- **Tracking live conversation context fullness**: use [Context window](/arc/context-window) to show system prompt, history, and tool token consumption inside an active chat.
- **Comparing subscription tiers or flat seat plans**: use [Plan comparison](/arc/plan-comparison); `ModelCard` models per-token API pricing.
- **Full multi-model evaluation leaderboards**: use [Model arena](/arc/model-arena) when you need head-to-head voting or multi-row ranking across many models.

## Usage

Install `AwAUI.Arc.Special.Ai` and register Arc theme tokens and AI ops controls once at application startup:

```bash
dotnet add package AwAUI.Arc.Special.Ai
```

```csharp
ArcTheme.Register();
AwA.Arc.Special.Ai.ArcSpecialAiOpsControls.Register();
// On your UIRoot mount:
ArcTheme.Attach(root);
```

Give `ModelCard` a primary `Model`, a pool of `Rivals`, and the `Benchmarks` to display. Pass one shared catalog for `Rivals`—the card filters out the primary model automatically so benchmark rows and rankings remain consistent while values roll. Without a `Model` and with `AllowEmpty="true"`, the card keeps its frame, reads `"No model selected"`, and shows every value as not listed.

```xml
@using AwA.Arc.Special.Ai

<ModelCard Model="@_selectedModel"
           Rivals="@_catalog"
           Benchmarks="@_benchmarks"
           Currency="USD"
           InputShare="0.75"
           CanSelect="true"
           IsSelected="@(_selectedModel?.Id == _defaultModelId)"
           Note="List prices and vendor-published scores, checked 2026-10-29."
           OnSelect="@(model => SelectDefaultModel(model.Id))" />
```

```csharp
var model = new ModelCardModel
{
    Id = entry.ApiId,
    Name = entry.Name,
    Provider = entry.ProviderName,
    Summary = entry.Summary,
    Modalities = ModelCardModalities.Text | ModelCardModalities.Image | ModelCardModalities.Tools,
    ContextWindow = entry.ContextWindow,
    MaxOutput = entry.MaxOutputTokens,
    KnowledgeCutoff = entry.KnowledgeCutoff,
    Pricing = new ModelCardPricing
    {
        Input = entry.Input,
        Output = entry.Output,
        CachedInput = entry.CachedInput,
    },
    Scores = entry.Scores,
};

var card = new ModelCard
{
    Benchmarks = [new ModelCardBenchmark("gpqa-diamond", "GPQA Diamond", "Science")],
    Rivals = catalog,
    Model = model,
    Note = "List prices and vendor-published scores, checked 2026-10-29.",
    OnSelect = chosen => _defaultModelId = chosen.Id,
    OnViewChanged = view => SavePreference("view", view),
};
```

`ContextWindow` and `MaxOutput` are token counts (`1_000_000` formats as `1M`). `KnowledgeCutoff` accepts an ISO month such as `"2026-03"` (rendered as `Mar 2026`) or displays any custom string verbatim. Prices are per million tokens in `Currency`. Missing fields render as `"Not listed"`. Turn `IsSample` on while figures are placeholders so the benchmark caption ends with `"Sample scores"` and the compare footnote notes that prices and scores are samples.

### Anatomy

1. **Header**: a 36 × 36 tinted square holding the model's `Mark` (or first-letter monogram), crossfading model name and provider, and the `Details` / `Compare` view switcher.
2. **Summary**: one sentence with two reserved lines (three on narrow cards), clamped to prevent layout shifts.
3. **Modality chips**: all seven capabilities (`Text`, `Image`, `PDF`, `Audio`, `Video`, `Tools`, `Reasoning`); unsupported chips use dashed `[3,3]` outlines and muted ink.
4. **Specs**: context window with a 4 px gauge bar and rolling page count (`1M` tokens ≈ `1,500` pages), max output, and knowledge cutoff.
5. **Prices**: per-million-token tiles for input, output, and cached input (the cached tile appears whenever at least one model in the pool defines a cached price).
6. **Cost estimate**: a 9-stop geometric monthly volume slider (`1M` to `1B` tokens) with a live rolling cost estimate billed according to `InputShare` (default `0.75` input / `0.25` output).
7. **Benchmarks**: benchmark switcher tabs, caption, spring-animated bars for the model and its first two rivals, and a two-line readout with rank and gap to the leader.
8. **Footer**: monospace API model ID, Copy model ID button with a 1.5 s Copy → Check morph, and `Select` / `Use model` action when `CanSelect` is enabled.

### Side-by-side Compare mode

Setting `View` to `ModelCardView.Compare` or clicking Compare crossfades (100 ms out / 160 ms in) to a side-by-side table against any rival in the pool, highlighting winning values with a green checkmark, formatted margin (`+25%`, `2.5x`, `−20%`, `+2.3`, `+3 mo`), 36 × 4 px mini benchmark bars, and a win tally.

<Demo name="Side-by-side Compare mode" />

### Loading skeleton, Error & Empty states

All four stacked panels (`Details`, `Compare`, `Loading`, `Error`) occupy one grid cell so the card maintains a stable frame. `IsLoading` pulses skeleton bars between `0.5` and `1.0` opacity over `1.6s` in Full motion and disables view switching; `ErrorText` presents a Danger alert glyph and optional Retry button (`CanRetry`); `AllowEmpty="true"` with `Model="null"` preserves the card chrome with `"No model selected"` and `"Not listed"` placeholders.

<Demo name="Loading skeleton, Error & Empty states" />

### Events and localization

Subscribe to `OnViewChanged`, `OnCompareWithChanged`, `OnBenchmarkChanged`, `OnMonthlyTokensChanged`, `OnIdCopied`, `OnSelect`, and `OnRetry` for reactive persistence or analytics. Replace `Labels` with a custom `ModelCardLabels` instance to translate every visible word and formatting function (`Rank`, `Estimate`, `Pages`, and screen-reader announcements).

### Composition and design tokens

`ModelCard` supports AwAUI's standard `Class` and `Rest` hooks and draws its retained layers against `--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-success`, and `--arc-surface`.

## Motion

`ModelCard` renders retained `DrawingSurface` layers driven by a single `UIClock` loop with zero per-frame DOM rebuilds and honors `ArcThemeManager.MotionLevel` (or per-instance `MotionLevelOverride`):

| Change | Full | Reduced | Off |
| --- | --- | --- | --- |
| Details / Compare / Loading / Error panel swap | 100 ms fade out, 160 ms fade in | Instant swap | Instant swap |
| Prices, limits, monthly cost, pages, scores | Digits roll smoothly in tabular numerals | Instant swap | Instant swap |
| Name, provider, summary, cutoff, readout | Crossfade in place (100 ms out / 160 ms in) | Instant swap | Instant swap |
| Benchmark bars and context gauge | 0.24 s critically damped spring (no bounce), 40 ms stagger on initial reveal | Instant swap | Instant swap |
| Hovering or focusing a benchmark row | Row tints, sibling rows dim to `0.5` opacity, 2-line readout crossfades (160 ms) | Instant swap | Instant swap |
| Loading skeleton | 1.6 s cosine pulse (`0.5` to `1.0`) | Static skeleton | Static skeleton |

## Accessibility and keyboard

- **Card and cell naming**: the card is named by the active model's name; each spec and price tile reads with its label, and the Compare table marks winning values in text (`"better"`) as well as checkmarks so comparison never relies on color alone.
- **Polite status announcements**: an `aria-live="polite"` region announces view switches, rival changes, benchmark changes, and `"Loading model details"`; the Copy button announces `"Copied"` via `aria-pressed` and status feedback.
- **Modality chips and benchmark rows**: modality chips announce `Supported` or `Not supported` alongside solid vs. dashed outlines; benchmark rows are focusable buttons whose accessible name includes the full score, rank, and leader gap readout.

### Keyboard interaction

| Key | Action |
| --- | --- |
| `Tab` | Moves through the Details/Compare switcher, volume slider, benchmark tabs, benchmark rows (focus updates the readout), rival tabs in Compare view, Copy model ID, and Use model. |
| `ArrowLeft` / `ArrowRight` | Steps the monthly token volume slider between the 9 geometric stops (`1M`–`1B`), or moves between benchmark/rival tabs. |
| `ArrowUp` / `ArrowDown` | Steps the monthly volume slider or moves between focusable benchmark rows. |
| `Home` / `End` | Jumps the monthly volume slider to `1M` or `1B` tokens. |
| `Enter` / `Space` | Activates Details/Compare, selects a benchmark or rival, copies the API model ID, selects the model, or retries after an error. |

## Responsive and performance notes

- **Responsive**: fills its container up to `640 px` and adapts from its own width—below `480 px` specs and prices stack as label/value rows and the estimate moves beneath the slider; below `420 px` the summary reserves three lines; below `360 px` benchmark bars stack beneath their labels; from `520 px` upward Compare displays a dedicated label column, formatted margins, and 36 × 4 px mini bars.
- **Performance**: built on retained `DrawingSurface` engines with zero per-frame DOM rebuilds and zero idle timers once springs and crossfades settle.

## API reference

Public properties and callbacks on `ModelCard`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `AllowEmpty` | `bool` | `false` | When true and `Model` is null, renders the empty `"No model selected"` card instead of the default sample model. |
| `Benchmark` | `string?` | `first scored` | Benchmark ID currently displayed in the Details bar chart. |
| `CanRetry` | `bool` | `false` | Shows a Retry button in the error state. |
| `CanSelect` | `bool` | `true` | Shows the Select model action in the footer (default `true`). |
| `CompareWith` | `string?` | `first rival` | Rival model ID selected in Compare view. |
| `Currency` | `string` | `"USD"` | ISO 4217 currency code used to format prices and cost estimates. |
| `ErrorText` | `string?` | `null` | Replaces the body with an error message when non-empty. |
| `InputShare` | `double` | `0.75` | Share of monthly tokens billed at input price (remainder at output price). |
| `IsLoading` | `bool` | `false` | Displays the pulsing loading skeleton and disables view switching. |
| `IsSample` | `bool` | `false` | Marks prices and scores as samples in the benchmark caption and compare footnote. |
| `IsSelected` | `bool` | `false` | Selected state of the Select model button. |
| `Labels` | `ModelCardLabels` | `Default` | All visible copy and formatting functions for localization. |
| `Model` | `ModelCardModel?` | `ClaudeSonnet4 (sample)` | Primary model specification rendered by the card; `null` with `AllowEmpty=true` shows the empty state. |
| `MonthlyTokens` | `long` | `100_000_000` | Monthly token volume for the cost estimator, snapped to 9 geometric stops (`1M`..`1B`). |
| `MotionLevelOverride` | `ArcMotionLevel?` | `null` | Per-instance `Full` / `Reduced` / `Off` motion compliance override. |
| `Note` | `string?` | `null` | Optional footnote under the compare table; `null` falls back to sample footnote when `IsSample` is true. |
| `SelectLabel` | `string?` | `null` | Custom label for the Select button; `null` uses `Labels.UseModel`. |
| `View` | `ModelCardView` | `Details` | Active panel view: `Details` or `Compare`. |
| `Benchmarks` | `IReadOnlyList<ModelCardBenchmark>?` | `DefaultBenchmarks` | Ordered benchmarks offered in the switcher and Compare table. |
| `Rivals` | `IReadOnlyList<ModelCardModel>?` | `DefaultRivals` | Pool of rival models for benchmark rows and Compare mode; the primary model is automatically filtered out. |
| `OnBenchmarkChanged` | `Action<string>?` | `null` | Invoked when switching the active benchmark. |
| `OnCompareWithChanged` | `Action<string>?` | `null` | Invoked when switching the active rival model. |
| `OnIdCopied` | `Action<string>?` | `null` | Invoked when the model API ID is copied. |
| `OnMonthlyTokensChanged` | `Action<long>?` | `null` | Invoked when the monthly token volume changes via the slider. |
| `OnReady` | `Action<ModelCard>?` | `null` | Invoked once mounted with this instance for imperative control or testing. |
| `OnRetry` | `Action?` | `null` | Invoked when the user clicks Retry in the error state. |
| `OnSelect` | `Action<ModelCardModel>?` | `null` | Invoked when the user clicks Select model. |
| `OnViewChanged` | `Action<ModelCardView>?` | `null` | Invoked when switching between `Details` and `Compare`. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## Supporting types

### `ArcMotionLevel` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Full` | `0` | Full spring physics, rolling digits, and crossfade transitions. |
| `Reduced` | `1` | Reduced motion: quick crossfades without spatial springs or pulsing skeleton. |
| `Off` | `2` | Motion disabled: all state, view, and value changes snap immediately. |

### `ModelCardBenchmark` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Benchmark identifier matching keys in `ModelCardModel.Scores`. |
| `Name` | `string` | `—` | Full benchmark display name shown in captions and Compare rows. |
| `ShortName` | `string?` | `—` | Compact tab label used in the Details benchmark switcher. |
| `Description` | `string?` | `—` | Caption explaining what the benchmark measures. |
| `Max` | `double` | `—` | Upper bound of the benchmark scale (for example `100`). |
| `Unit` | `string` | `—` | Unit suffix appended to scores (for example `"%"`). |

### `ModelCardLabels` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `NoModel` | `string` | `—` | Heading shown while `AllowEmpty` is true and `Model` is null. |
| `Details` | `string` | `—` | Label of the Details view tab. |
| `Compare` | `string` | `—` | Label of the Compare switch/tab in the header. |
| `Text` | `string` | `—` | Label for the Text modality chip. |
| `Image` | `string` | `—` | Label for the Image modality chip. |
| `Pdf` | `string` | `—` | Label for the PDF modality chip. |
| `Audio` | `string` | `—` | Label for the Audio modality chip. |
| `Video` | `string` | `—` | Label for the Video modality chip. |
| `Tools` | `string` | `—` | Label for the Tools modality chip. |
| `Reasoning` | `string` | `—` | Label for the Reasoning modality chip. |
| `Supported` | `string` | `—` | Screen-reader suffix for a supported modality chip. |
| `NotSupported` | `string` | `—` | Screen-reader suffix for an unsupported modality chip. |
| `ContextWindow` | `string` | `—` | Label for the Context window spec tile. |
| `MaxOutput` | `string` | `—` | Label for the Max output spec tile. |
| `KnowledgeCutoff` | `string` | `—` | Label for the Knowledge cutoff spec tile. |
| `Pages` | `string` | `—` | Unit suffix after the page count under the context window (`"≈ 1,500 pages"`). |
| `PricesHeading` | `string` | `—` | Heading above the per-million-token price tiles. |
| `Input` | `string` | `—` | Label for the Input token price tile. |
| `Output` | `string` | `—` | Label for the Output token price tile. |
| `CachedInput` | `string` | `—` | Label for the Cached input token price tile. |

### `ModelCardModalities` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `None` | `0` | No declared capabilities or input modalities. |
| `Text` | `1` | Text input and output. |
| `Image` | `2` | Image input understanding. |
| `Pdf` | `4` | PDF document input understanding. |
| `Audio` | `8` | Audio input understanding. |
| `Video` | `16` | Video input understanding. |
| `Tools` | `32` | Tool (function) calling support. |
| `Reasoning` | `64` | Extended reasoning support. |

### `ModelCardModel` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | API model identifier displayed in the footer and copied by Copy model ID. |
| `Name` | `string` | `—` | Human-readable model display name. |
| `Provider` | `string?` | `—` | Model provider or vendor name. |
| `Mark` | `SvgDocument?` | `—` | Optional 24 × 24 stroked SVG mark; null shows the first letter of `Name` in a tinted square. |
| `MarkColor` | `Color?` | `—` | Optional mark stroke and square tint color; null uses the theme accent. |
| `Summary` | `string?` | `—` | One-sentence summary (two reserved lines; three on narrow cards). |
| `Modalities` | `ModelCardModalities` | `—` | Capabilities and input modalities supported by the model. |
| `ContextWindow` | `long?` | `—` | Context window size in tokens (`1_000_000` formats as `1M`). |
| `MaxOutput` | `long?` | `—` | Maximum tokens generated in a single response. |
| `KnowledgeCutoff` | `string?` | `—` | Training cutoff as ISO month (`"2026-03"` -> `"Mar 2026"`) or custom text shown as-is. |
| `Pricing` | `ModelCardPricing?` | `—` | Per-million-token prices. |
| `Scores` | `IReadOnlyDictionary<string, double>?` | `—` | Benchmark scores keyed by `ModelCardBenchmark.Id`. |

### `ModelCardPricing` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Input` | `double` | `—` | Input price per million tokens in `Currency`. |
| `Output` | `double` | `—` | Output price per million tokens in `Currency`. |
| `CachedInput` | `double?` | `—` | Optional cached input price per million tokens; null omits the cached value. |

### `ModelCardView` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Details` | `0` | Shows summary, modalities, specs, prices, monthly cost estimate, and benchmarks. |
| `Compare` | `1` | Shows a side-by-side comparison table against one selected rival model. |

## Related

- [Context window](/arc/context-window): Token budget meter visualizing live system, prompt, and history usage.
- [Model picker](/arc/model-picker): Compact selector for choosing among multiple models.
- [Model arena](/arc/model-arena): Side-by-side response evaluation across competing models.
- [Agent status](/arc/agent-status): Compact live agent activity status pill.
- [Copy button](/arc/copy-button): One-click clipboard action with confirmation feedback.

## Source

- `src/AwA.Arc.Special.Ai.Ops/Ai/ModelCard.cs`
- NuGet package: `AwAUI.Arc.Special.Ai`
