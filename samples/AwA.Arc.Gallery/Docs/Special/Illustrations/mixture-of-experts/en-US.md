---
title: "Mixture of experts"
summary: "A sparse MoE router scores every expert for each token, dispatches photon packets to the top choices within capacity, and blends their outputs along cubic Bézier merge curves."
---

<Demo name="MixtureOfExperts" />

## When to use

`MixtureOfExperts` explains how a sparse Mixture-of-Experts (MoE) layer processes a sequence of tokens: each token enters from the left, a gating router scores every expert with animated probability bars, photon packets travel along gate lines to the `TopK` (1 or 2) experts, active expert tiles light up and roll their token counters, and cubic-Bézier merge curves blend the selected outputs into the final sequence chip. It answers the classic "480B total parameters, 30B active per token" question at a glance. All scores, loads, and parameter counts are illustrative—not live model telemetry.

- **Model architecture and documentation pages**: Show where the smaller active-parameter count comes from alongside a `Parameters` breakdown (`Total`, `Shared`, `PerExpert`).
- **Interactive ML courses and onboarding**: Let readers switch live between `Top 1` and `Top 2`, hover or pin any token to inspect its full gate distribution, or pin an expert to highlight every token it processed.
- **Capacity and load-balancing explainers**: Demonstrate why experts have finite capacity (`CapacityFactor`) and how overflowed tokens are skipped (stopping `5px` short with a warning badge) or pass through unchanged when every choice is full.
- **Inference platform product pages**: Explain visually why serving a sparse MoE model activates only a fraction of its weights per token compared to a dense model.

## When not to use

- **Plotting measured expert utilization from production**: Use [Bar chart](/arc/bar-chart) or [Data grid](/arc/data-grid) for real telemetry; `MixtureOfExperts` computes its plan deterministically from the supplied scores.
- **Routing user requests between separate LLMs**: Request-level model routing is a product-level choice best handled with [Select](/arc/select) or [Model picker](/arc/model-picker).
- **Explaining speculative drafting or prefix caching**: Use [Speculative decoding](/arc/speculative-decoding) for draft-and-verify latency speedups or [Prompt cache](/arc/prompt-cache) for KV-cache prefix reuse.
- **Long paragraphs**: At `2.2s` per token (`1×` speed), 12–20 tokens tell a crisp story; long passages turn into a slow watch.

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

With no `Experts` or `Tokens` specified, `MixtureOfExperts` plays the built-in 15-token, 8-expert Top-2 story (`480B` total, `6B` shared, `12B` per expert → `30B` active at Top 2, `18B` at Top 1) and loops after a `3.6s` summary hold.

```xml
@using AwA.Arc.Special

<MixtureOfExperts Title="Sparse router"
                  TopK="1"
                  CapacityFactor="1.5" />
```

Supply custom `Experts` (`2..12`), `Tokens` (omitting `Scores` synthesizes deterministic FNV-1a hashed scores from `Text`), `Parameters`, and event callbacks in C#:

```csharp
using AwA.Arc;
using AwA.Arc.Special;

var moe = new MixtureOfExperts
{
    Title = "Routing in a code model",
    TopK = 1,
    Parameters = MixtureOfExpertsParameters.Parse("96, 4, 7.5"),
    CapacityFactor = 1.25,
    Experts =
    [
        new("Keywords", "Reserved words such as if, for and return.", ArcIcons.Code),
        new("Names", "Variables, functions and types.", ArcIcons.Hash),
        new("Literals", "Numbers and quoted strings.", ArcIcons.Quote),
        new("Operators", "Arithmetic, comparison and assignment.", ArcIcons.Equal),
        new("Punctuation", "Brackets, commas and semicolons.", ArcIcons.Terminal),
    ],
    Tokens =
    [
        new("for", [62, 12, 3, 4, 6]),
        new("(", [5, 3, 2, 9, 70]),
        new("item", [8, 66, 4, 3, 2]),
        new(" total"), // Scores synthesized deterministically from token text
        new(" return"),
    ],
    OnRouted = route => Console.WriteLine($"{route.Token.Trim()} -> Expert {route.Experts[0]} ({route.Weights[0]:P0})"),
    OnTopKChanged = k => Console.WriteLine($"Switched to Top {k}"),
};
```

### Anatomy and routing math

1. **Header**: `Top 1` / `Top 2` segmented toggle, live active-parameter readout (`ActiveParameters` of `Total`), and the circular Play/Pause/Route again button (`AreControlsVisible`).
2. **Stage**: Input token chip → Router (score bars proportional to normalized score, colored in `FirstChoiceColor` / `SecondChoiceColor` or `Series1` / `Series2`) → Gate lines (dashed warning line when an expert is full) → Expert tiles (`Icon`, `Name`, rolling load counter, capacity bar) → Cubic-Bézier merge curves → Output chip (dots per active expert, dashed when passed through).
3. **Sequence & Footer**: All tokens under a divider (upcoming, active ring, routed fill), followed by the route breakdown, natural-language note, and proportional `LoadBalance` segmented bar.

Key formulas computed over the whole sequence up front (`PlannedRoutes`):

- **Weights**: Chosen scores normalized by their sum (e.g., `44%` and `22%` mix `67%` / `33%`). A skipped full expert keeps its weight so dropped capacity remains visible.
- **Capacity**: `ceil(CapacityFactor * tokens * TopK / experts)`. Pass `double.PositiveInfinity` for unlimited capacity.
- **Load balance**: `(E - max / mean) / (E - 1)` clamped to `[0, 1]` (`100%` when evenly distributed, `0%` when one expert takes everything).

### Inspection, pinning, and imperative control

Hovering or focusing a token freezes the story on that token's complete route (even before it plays); hovering an expert highlights all tokens it handled so far and displays its `Handles` description in the footer. Clicking, tapping, or pressing `Enter`/`Space` pins the inspection (`PinToken(int)`, `PinExpert(int)`, `Unpin()`). Use `OnReady` to call `Play()`, `Pause()`, `Restart()`, `SetTopK(int)`, or `SeekStoryTime(double, bool)`.

### Composition and design tokens

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`.

Tokens referenced by this component: `--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`.

## Responsive behavior

- **Wide (`≥ 568px`, `WideMinCardWidth`)**: Left-to-right stage with expert names and capacity counters visible.
- **Narrow (`< 568px`)**: Stage rotates top-to-bottom—the router turns into vertical score bars above a compact row of `52px`-tall expert icon tiles. Pass `CardWidthHint` (e.g., `360f`) to avoid an initial-frame breakpoint jump in narrow containers.
- **Footer & Compact (`< 640px` / `< 480px`, `CompactMaxCardWidth`)**: Below `640px` the load-balance bar wraps beneath the route text; below `480px` padding tightens, the parameter readout moves onto its own line, and the route line omits the leading token chip.

## Motion

- Each token runs on a `2.2s` timeline at `Speed = 1` (`0.16–0.48s` packet to router, `0.76–1.14s` packets to chosen experts, `1.38–1.84s` merge to output), followed by a `3.6s` summary hold before looping.
- All continuous motion paints on a single `DrawingSurface` via `UIClock` with zero per-frame DOM rebuilds.
- Under **Reduced** or **Off** motion (`ArcThemeManager.MotionLevel` or `MotionLevelOverride`), the card opens directly on the completed summary; pressing Route again steps through tokens at `1.8s` each in place without flying packets and stops on the summary.

## Accessibility and keyboard

- Root uses `role="group"` named by `Title`; the Top-K switch uses `role="radiogroup"` / `radio` with `aria-checked`, and expert tiles and sequence tokens are real focusable buttons announcing full route percentages, capacity warnings (`"full, skipped"`), and load counts.
- A polite live region announces user-triggered actions (pause, resume, restart, pin/unpin, Top-K switch) while remaining silent during autonomous playback.
- Color is reinforced with position, dashed borders, warning icons, and `"full"` text labels.

| Key | Action |
| --- | --- |
| `Tab` / `Shift+Tab` | Move between the Top-K switch, Play button, expert tiles, and token sequence |
| `ArrowLeft` / `ArrowRight` (on Top-K) | Toggle between Top 1 and Top 2 |
| `ArrowUp` / `ArrowDown` / `ArrowLeft` / `ArrowRight` | Navigate and inspect adjacent expert tiles or sequence tokens |
| `Home` / `End` | Jump to the first or last tile or token |
| `Enter` / `Space` | Pin or unpin the focused tile or token (or toggle Play/Pause) |
| `Escape` | Release an active pin |

## API reference

Public properties and callbacks on `MixtureOfExperts`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `AreControlsVisible` | `bool` | `true` | Shows or hides the header Play/Pause/Route again button. |
| `AutoPlay` | `bool` | `true` | Starts playback automatically on mount in Full motion. |
| `CapacityFactor` | `double` | `1` | Capacity multiplier `ceil(factor * tokens * k / experts)`; use `double.PositiveInfinity` for unlimited capacity. |
| `CardWidthHint` | `float?` | `null` | Optional initial card width hint (e.g., `360`) to prevent first-frame breakpoint jumps. |
| `FirstChoiceColor` | `Color?` | `null` | Optional override color for the first-choice expert (defaults to `Series1`). |
| `IsLooping` | `bool` | `true` | Automatically restarts after the `3.6s` summary hold in Full motion. |
| `Labels` | `MixtureOfExpertsLabels` | `MixtureOfExpertsLabels` | Localization strings and sentence formatters for the stage and accessibility. |
| `MotionLevelOverride` | `ArcMotionLevel?` | `null` | Optional per-instance motion level override (e.g., `ArcMotionLevel.Reduced`). |
| `Parameters` | `MixtureOfExpertsParameters?` | `null` | Model parameter breakdown `(Total, Shared, PerExpert)` in billions; defaults to `(480, 6, 12)`. |
| `SecondChoiceColor` | `Color?` | `null` | Optional override color for the second-choice expert (defaults to `Series2`). |
| `Speed` | `double` | `1` | Story playback speed multiplier (`0` to `4`). |
| `Title` | `string` | `"Mixture of experts routing"` | Accessible title displayed in the header. |
| `TopK` | `int` | `2` | Experts activated per token (`1` or `2`). |
| `TotalParametersB` | `double` | `480` | Legacy total parameter count in billions (used only when `Parameters` is `null`). |
| `Experts` | `IReadOnlyList<MixtureOfExpertsExpert>?` | `null` | Custom list of `2..12` experts; `null` or fewer than `2` uses the 8 default experts. |
| `Tokens` | `IReadOnlyList<MixtureOfExpertsToken>?` | `null` | Custom token sequence; `null` or empty uses the 15 default tokens. |
| `OnReady` | `Action<MixtureOfExperts>?` | `null` | Invoked on mount with the live component instance for imperative control. |
| `OnRouted` | `Action<MixtureOfExpertsTokenRoute>?` | `null` | Invoked when a token's packets leave the router with its complete `MixtureOfExpertsTokenRoute`. |
| `OnTokenRouted` | `Action<int, IReadOnlyList<MixtureOfExpertsRoute>>?` | `null` | Backwards-compatible callback delivering `(tokenIndex, routes)` when packets leave the router. |
| `OnTopKChanged` | `Action<int>?` | `null` | Invoked when the user or code switches between `Top 1` and `Top 2`. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `ActiveParameters` | `double` | `—` | Read-only active parameters in billions for the current `TopK`. |
| `Capacity` | `int?` | `—` | Read-only per-expert token capacity, or `null` when `CapacityFactor` is infinite. |
| `CurrentTokenIndex` | `int` | `—` | Read-only zero-based index of the currently routing token (`-1` during summary). |
| `FooterLineText` | `string` | `—` | Read-only primary route summary text in the footer. |
| `FooterNoteText` | `string` | `—` | Read-only natural-language note in the footer. |
| `InspectedExpertIndex` | `int` | `—` | Read-only index of the hovered or pinned expert (`-1` when none). |
| `InspectedTokenIndex` | `int` | `—` | Read-only index of the hovered or pinned token (`-1` when none). |
| `IsFinished` | `bool` | `—` | Read-only flag indicating whether the run reached its summary. |
| `IsPlaying` | `bool` | `—` | Read-only playback state. |
| `IsReducedRun` | `bool` | `—` | Read-only flag indicating whether reduced-motion step-through mode is active. |
| `LastAnnouncement` | `string` | `—` | Read-only most recent accessibility announcement text. |
| `LoadBalance` | `double?` | `—` | Read-only load balance score `[0, 1]` across experts so far (`null` before routing). |
| `PlannedRoutes` | `IReadOnlyList<MixtureOfExpertsTokenRoute>` | `—` | Read-only precomputed route plan for every token under current settings. |

## Supporting types

### `ArcMotionLevel` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Full` | `0` | Full spring counters, flying photon packets, and merge animations. |
| `Reduced` | `1` | Reduced motion: opens on summary and steps cleanly in place without packets. |
| `Off` | `2` | Motion disabled: all route transitions and counters update instantaneously. |

### `MixtureOfExpertsExpert` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Name` | `string` | `—` | Short expert name displayed on wide tiles. |
| `Description` | `string` | `—` | Role description shown when inspecting the expert. |
| `Icon` | `SvgDocument?` | `null` | Optional 24×24 SVG icon (defaults to the first letter of `Name`). |
| `Handles` | `string?` | `null` | Optional plain-language sentence describing which tokens this expert specializes in. |

### `MixtureOfExpertsLabels` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `TopOne` | `string` | `"Top 1"` | Label for the 1-expert routing option. |
| `TopTwo` | `string` | `"Top 2"` | Label for the 2-expert routing option. |
| `TopKGroup` | `string` | `—` | Accessible name for the Top-K `radiogroup`. |
| `ActiveParameters` | `string` | `"Active parameters"` | Prefix label for the header active-parameter readout. |
| `OfTotal` | `Func<string, string>` | `—` | Formatter appending total parameters (e.g., `"of 480B"`). |
| `ParametersSpoken` | `Func<string, string, string>` | `—` | Accessible sentence formatter `(active, total)` for parameter counts. |
| `Input` | `string` | `"Input"` | Column heading above the incoming token chip. |
| `Router` | `string` | `"Router"` | Column heading above the gating score box. |
| `Experts` | `string` | `"Experts"` | Column heading above the expert tiles. |
| `Output` | `string` | `"Output"` | Column heading above the merged output chip. |
| `Scoring` | `Func<int, string>` | `—` | Footer status formatter while the router rates experts for a token. |
| `ScoringNote` | `Func<int, int, string>` | `—` | Accessible note formatter during the scoring phase. |
| `Full` | `string` | `"full"` | Badge text shown when an expert has reached capacity. |
| `NotePair` | `Func<string, string, int, int, string>` | `—` | Footer note formatter for a two-expert blend `(e1, e2, w1, w2)`. |
| `NoteSingle` | `Func<string, int, string>` | `—` | Footer note formatter for a single-expert route `(expert, weight)`. |
| `NoteDropped` | `Func<string, string, string>` | `—` | Footer note formatter when a chosen expert was full and skipped. |
| `NotePassThrough` | `Func<string, string>` | `—` | Footer note formatter when all chosen experts were full and the token passed through. |
| `And` | `Func<string, string, string>` | `—` | Conjunction formatter joining two clauses in natural-language notes. |
| `Summary` | `Func<int, string>` | `—` | End-of-run summary headline formatter accepting token count. |
| `SummaryNote` | `Func<int, int, string, string, string>` | `—` | End-of-run detailed summary sentence formatter. |

### `MixtureOfExpertsParameters` (struct)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Total` | `double` | `480` | Total model parameters in billions. |
| `Shared` | `double` | `6` | Always-active shared parameters per token in billions. |
| `PerExpert` | `double` | `12` | Additional parameters activated per selected expert in billions. |

### `MixtureOfExpertsRoute` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `TokenIndex` | `int` | `—` | Zero-based index of the routed token. |
| `ExpertIndex` | `int` | `—` | Zero-based index of the target expert. |
| `Weight` | `double` | `—` | Normalized gating weight assigned to this expert. |
| `Rank` | `int` | `—` | Choice rank (`0` for first choice, `1` for second choice). |
| `Dropped` | `bool` | `—` | `true` if the expert was already at capacity and skipped this token. |

### `MixtureOfExpertsToken` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Text` | `string` | `—` | Token text including any leading whitespace (e.g., `" total"`). |
| `Scores` | `IReadOnlyList<double>?` | `null` | Optional raw gating scores per expert (normalized to sum to `1`). |

### `MixtureOfExpertsTokenRoute` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Index` | `int` | `—` | The token's zero-based position in the sequence. |
| `Token` | `string` | `—` | The token's text including leading/trailing whitespace. |
| `Scores` | `IReadOnlyList<double>` | `—` | Normalized gate probabilities summing to `1` across all experts. |
| `Experts` | `IReadOnlyList<int>` | `—` | Selected expert indices ordered best-first. |
| `Weights` | `IReadOnlyList<double>` | `—` | Renormalized blend weights matching `Experts`. |
| `Dropped` | `IReadOnlyList<int>` | `—` | Expert indices that were skipped due to reaching capacity. |
| `IsPassThrough` | `bool` | `—` | `true` when every chosen expert was full and the token passed through unchanged. |
| `Loads` | `IReadOnlyList<int>` | `—` | Cumulative accepted token count per expert after routing this token. |
| `Routes` | `int` | `—` | Total accepted expert assignments up to and including this token. |
| `LoadBalance` | `double?` | `—` | Load balance metric `(E - max / mean) / (E - 1)` clamped to `[0, 1]`, or `null` initially. |

## Related

- [Bar chart](/arc/bar-chart): Plot real measured expert loads from production telemetry.
- [Progress](/arc/progress): Display real capacity utilization of a live resource.
- [Data flow](/arc/data-flow): Visualize events moving across stages in a data pipeline.
- [Vector search](/arc/vector-search): Explain nearest-neighbor retrieval across embedding vectors.
- [Speculative decoding](/arc/speculative-decoding): Visualize draft-and-verify token generation speedup.

## Source

- `src/AwA.Arc.Special.Visuals/Illustrations/MixtureOfExperts.cs`
- NuGet package: `AwAUI.Arc.Special`
