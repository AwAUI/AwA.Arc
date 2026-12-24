---
title: "Model summary"
summary: "Compact summary card displaying input/output token pricing, context window capacity, description, and effort-adjusted TTFT latency for an AI model."
---

<Demo name="Model summary" />

## When to use

`ModelSummary` gives users the concrete specifications behind a model choice in one compact card. It pairs the model's provider identity and reasoning effort badge with a readable description and a four-cell metric strip covering input price, output price, context window, and estimated time to first token (TTFT).

- **Alongside a model selector**: embed `ModelSummary` next to [Model menu](/arc/model-menu) (as [Model picker](/arc/model-picker) does) so changing the model or `AiModelEffort` updates price and latency figures immediately.
- **Settings and billing transparency**: surface per-million-token pricing (`$X.XX/1M`) and context capacity (`200K tok`, `1M tok`) before users launch expensive long-context runs.
- **Dynamic TTFT estimation**: pass the active `Effort` (`Low`, `Medium`, `High`) so the card scales baseline `LatencyMs` (`0.72x` for `Low`, `1.0x` for `Medium`, `1.55x` for `High`).
- **Standalone inspection cards**: resolve any model by `Model` descriptor or by `ModelId` against a custom `Models` list or `AiModelCatalog.DefaultModels`.

## When not to use

- **Interactive model and effort switching**: use [Model picker](/arc/model-picker) or [Model menu](/arc/model-menu), since `ModelSummary` is a read-only specification card.
- **Compact toolbar trigger**: use [Model pill](/arc/model-pill) when only the short name and effort badge should appear.
- **Comparing two models' live answers side by side**: use [Model arena](/arc/model-arena) for blind response comparison and actual run telemetry.
- **Estimating full monthly spend or token budgets across workloads**: use [LLM cost calculator](/arc/llm-cost-calculator).

## Usage

Install `AwAUI.Arc.Blocks.Ai` and register Arc theme tokens and AI block styles once during application startup:

```bash
dotnet add package AwAUI.Arc.Blocks.Ai
```

```csharp
ArcTheme.Register();
AwA.Arc.Blocks.ArcBlocksAiControls.Register();
// On your UIRoot mount:
ArcTheme.Attach(root);
```

### Declarative `.awaui` usage

```xml
@using AwA.Arc.Blocks

<ModelSummary ModelId="@_modelId.Value"
              Effort="@_effort.Value"
              Class="max-w-lg" />
```

### Programmatic C# usage

```csharp
var summary = new ModelSummary
{
    Models = customCatalog,
    ModelId = "claude-opus-4.5",
    Effort = AiModelEffort.High,
    Class = "max-w-lg",
};
```

## Anatomy and states

### Card structure

1. **Identity header**: shows the `10px` (`size-2.5`) `ProviderDotClass` indicator, `model.Name` (`text-sm font-semibold`), `model.Provider` (`text-xs text-muted`), and a trailing `Badge` (`BadgeVariant.Default`).
2. **Effort indicator badge**: displays `"Effort: Low"`, `"Effort: Medium"`, or `"Effort: High"` when `model.SupportsEffort` is `true`, and switches to `"Fixed effort"` when `false` (for example on `Llama 4 Maverick`).
3. **Description line**: renders `model.Description` in `text-xs text-secondary leading-relaxed`.
4. **Four-cell metric grid (`grid-cols-2 sm:grid-cols-4`)**: displays four tabular-numeral cells formatted via `AiModelCatalog`:
   - `Input`: `AiModelCatalog.FormatPricePerMillion(model.InputPricePerMillion)` (for example `"$3.00/1M"`).
   - `Output`: `AiModelCatalog.FormatPricePerMillion(model.OutputPricePerMillion)` (for example `"$15.00/1M"`).
   - `Context`: `AiModelCatalog.FormatTokens(model.ContextTokens) + " tok"` (for example `"200K tok"` or `"1M tok"`).
   - `Est. TTFT`: effort-adjusted latency (`(int)(model.LatencyMs * factor) + " ms"`).

### Model resolution

`ModelSummary` resolves its model using `Model ?? AiModelCatalog.FindOrDefault(Models, ModelId)`, falling back to the first entry in `Models` or `AiModelCatalog.DefaultModels[0]` when neither is matched.

### Composition and shell properties

`ModelSummary` styles its panel root (`rounded-panel border border-border bg-surface-raised p-4`) via `BlockParts.Style` (`data-slot="arc-block-model-summary"`). `Class` merges Tailwind/Arc utility classes onto the panel, and `Rest` forwards unmatched attributes to the root element.

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-background`, `--arc-border`, `--arc-border-subtle`, `--arc-foreground`, `--arc-surface`, `--arc-surface-muted`, `--arc-surface-raised`, `--arc-text-muted`, `--arc-text-secondary`

## Motion

- `ModelSummary` is a static read-only summary card with zero continuous animations or layout shifts when `Effort` updates.
- Honors `ArcThemeManager.MotionLevel` consistently with sibling AI blocks without altering tabular number legibility or contrast.

## Accessibility and keyboard

- Renders non-interactive semantic text blocks using high-contrast OKLCH foreground, secondary, and muted tokens across Light and Dark appearances.
- Numeric cells apply `tabular-nums` so prices, token counts, and millisecond estimates align cleanly across rows and viewports.
- Because `ModelSummary` contains no interactive focus stops, pair it with [Model pill](/arc/model-pill) or [Model menu](/arc/model-menu) when users need keyboard selection, and provide a region label via `Rest` (such as `aria-label="Selected model details"`) when mounted standalone.

## API reference

Public properties on `ModelSummary`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Effort` | `AiModelEffort` | `AiModelEffort.Medium` | Active reasoning effort tier used for the effort badge and TTFT latency multiplier (`0.72x` Low, `1.0x` Medium, `1.55x` High). |
| `Model` | `AiModelDescriptor?` | `null` | Explicit model descriptor to summarize; takes precedence over `ModelId` lookup. |
| `ModelId` | `string?` | `null` | Model identifier resolved against `Models` (or `AiModelCatalog.DefaultModels`) when `Model` is `null`. |
| `Models` | `IReadOnlyList<AiModelDescriptor>?` | `null` | Optional custom model catalog used when resolving `ModelId`. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## Supporting types

### `AiModelDescriptor` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Model identifier matched against `ModelId`. |
| `Name` | `string` | `—` | Full model name rendered in the summary header. |
| `ShortName` | `string` | `—` | Abbreviated label used by companion triggers such as `ModelPill`. |
| `Provider` | `string` | `—` | Provider name rendered beside the model name in the header. |
| `ProviderDotClass` | `string` | `—` | Tailwind background utility class for the leading `10px` provider dot. |
| `Blurb` | `string` | `—` | Short capability summary used in menus. |
| `Description` | `string` | `—` | Multi-clause model description rendered directly above the four metric cells. |
| `ContextTokens` | `long` | `—` | Context window capacity displayed in the `Context` metric cell. |
| `MaxOutputTokens` | `long` | `—` | Maximum output token limit supported by the model. |
| `InputPricePerMillion` | `decimal` | `—` | Input price per 1M tokens displayed in the `Input` metric cell. |
| `OutputPricePerMillion` | `decimal` | `—` | Output price per 1M tokens displayed in the `Output` metric cell. |
| `LatencyMs` | `int` | `—` | Baseline TTFT in milliseconds scaled by `Effort` in the `Est. TTFT` cell. |
| `Featured` | `bool` | `false` | Whether the model appears in featured lists. |
| `Tag` | `string?` | `null` | Optional short tag metadata. |
| `SupportsEffort` | `bool` | `true` | Switches the header badge between `"Effort: <Tier>"` and `"Fixed effort"`. |
| `DefaultEffort` | `AiModelEffort` | `AiModelEffort.Medium` | Default effort tier for the model. |

### `AiModelEffort` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Low` | `0` | Scales baseline `LatencyMs` by `0.72x` for fast, low-latency replies. |
| `Medium` | `1` | Uses `1.0x` baseline `LatencyMs` for balanced everyday reasoning. |
| `High` | `2` | Scales baseline `LatencyMs` by `1.55x` to reflect deeper reasoning latency. |

## Related

- [Model picker](/arc/model-picker): Full selector composing `ModelPill`, `ModelMenu`, and `ModelSummary`.
- [Model menu](/arc/model-menu): Structured menu for choosing a model and reasoning effort.
- [Model pill](/arc/model-pill): Compact trigger pill displaying the active model and effort badge.
- [LLM cost calculator](/arc/llm-cost-calculator): Interactive token volume and cost estimator across models and workloads.
- [Model arena](/arc/model-arena): Blind A/B comparison of two models with measured TTFT, speed, and cost.

## Source

- `src/AwA.Arc.Blocks.Ai/Blocks/Ai/ModelSummary.cs`
- NuGet package: `AwAUI.Arc.Blocks.Ai`
