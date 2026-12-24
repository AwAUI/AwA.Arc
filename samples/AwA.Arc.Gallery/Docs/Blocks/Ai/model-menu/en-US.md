---
title: "Model menu"
summary: "Structured model and reasoning effort picker menu featuring curated models, effort tier toggles, and a collapsible provider-grouped catalog."
---

<Demo name="Model menu" />

## When to use

`ModelMenu` renders the floating menu panel for choosing an AI model and its reasoning effort. It organizes curated models with one-line blurbs at the top, presents effort tier buttons when the active model supports reasoning levels, and collapses remaining models by provider underneath.

- **Popover and dropdown model selection**: mount `ModelMenu` inside a `Popover` anchored to a [Model pill](/arc/model-pill) in a chat header, composer toolbar, or agent settings bar.
- **Controlled or standalone catalogs**: bind `Models`, `SelectedModelId`, and `Effort` to your own workspace state, or omit `Models` to use `AiModelCatalog.DefaultModels` out of the box.
- **Curated picks plus long-tail providers**: set `Featured = true` on primary models so daily choices stay prominent while secondary models (`GPT-5 Mini`, `Gemini 2.5 Flash`, `Llama 4 Maverick`) remain neatly grouped by `Provider`.
- **Effort-aware model switching**: the `"Reasoning effort"` tier bar (`Low`, `Medium`, `High`) automatically shows for models with `SupportsEffort = true` and hides for fixed-effort models.

## When not to use

- **Complete out-of-the-box selector with pill trigger and cost summary**: use [Model picker](/arc/model-picker), which composes [Model pill](/arc/model-pill), `ModelMenu`, and [Model summary](/arc/model-summary) together.
- **Compact status trigger without an open panel**: use [Model pill](/arc/model-pill) on its own when the menu only opens on demand.
- **Very large catalogs requiring text search**: use [Combobox](/arc/combobox) with custom filtering when users pick from dozens or hundreds of endpoints by name.
- **Non-AI option lists or command actions**: use [Select](/arc/select) or [Dropdown menu](/arc/dropdown-menu).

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

<ModelMenu SelectedModelId="@_modelId.Value"
           Effort="@_effort.Value"
           OnSelectModel="m => _modelId.Value = m.Id"
           OnEffortChanged="e => _effort.Value = e" />
```

### Programmatic C# usage

```csharp
var menu = new ModelMenu
{
    Models = AiModelCatalog.DefaultModels,
    SelectedModelId = "claude-sonnet-4.5",
    Effort = AiModelEffort.Medium,
    OnSelectModel = model => UpdateModel(model),
    OnEffortChanged = effort => UpdateEffort(effort),
};
```

## Anatomy and states

### Menu sections

1. **Featured models**: lists every descriptor with `Featured == true` under the `"Featured models"` header (`"{count} curated"`). Each row renders a colored provider dot (`ProviderDotClass`), model `Name`, optional `Tag` badge, `Blurb`, and either `ArcIcons.Check` (when selected) or formatted context window size (`AiModelCatalog.FormatTokens(m.ContextTokens)`).
2. **Reasoning effort**: displayed when the active model has `SupportsEffort == true`. Renders three equal-width toggle buttons for `AiModelEffort.Low`, `Medium`, and `High` with `aria-pressed` state.
3. **More models**: displayed when at least one non-featured model exists. A collapsible header (`"More models (N)"`) with `ChevronUp` / `ChevronDown` toggles provider-grouped sublists (`OpenAI`, `Google`, `Meta`, etc.), showing each model's dot, truncated `Name`, `Tag` or context size, and selection check icon.

### Controlled vs. uncontrolled selection

- **Controlled**: pass `SelectedModelId` and `Effort` and handle `OnSelectModel` / `OnEffortChanged` to keep parent components (such as [Model picker](/arc/model-picker) or a chat toolbar) synchronized.
- **Uncontrolled**: omit `SelectedModelId` and `Effort` to let `ModelMenu` manage its internal `_selectedId` (defaulting to `AiModelCatalog.DefaultModels[0].Id`), `_effort` (`AiModelEffort.Medium`), and `_showAllProviders` (`true`) state automatically while still firing callbacks.

### Composition and shell properties

`ModelMenu` styles its elevated surface (`max-w-sm rounded-surface border border-border bg-surface-raised p-3.5 shadow-floating`) via `BlockParts.Style` (`data-slot="arc-block-model-menu"`). `Class` merges overrides (for example `"max-w-none"` inside grids), and `Rest` forwards unmatched attributes to the root element.

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-subtle`, `--arc-focus-ring`, `--arc-foreground`, `--arc-shadow-floating`, `--arc-surface`, `--arc-surface-muted`, `--arc-surface-raised`, `--arc-text-muted`, `--arc-text-secondary`

## Motion

- Model rows use `.arc-ai-card` (`160ms` `--ease-arc-standard` transitions on border and background colors), while effort tier buttons and provider rows apply `transition-colors` on hover and selection.
- Honors `ArcThemeManager.MotionLevel`: **Reduced** switches transitions to `120ms` opacity-only changes, and **Off** disables transitions immediately.

## Accessibility and keyboard

- Every model row, effort tier button, and `"More models"` toggle renders as an explicit `<button type="button">` with `focus-visible:ring-2 focus-visible:ring-focus-ring`.
- Effort buttons expose `aria-pressed="true"` / `"false"` so assistive technologies announce the active reasoning tier.
- Selection is indicated by both border/background contrast and an explicit `ArcIcons.Check` icon (`aria-hidden="true"`), never by color alone.

## API reference

Public properties and callbacks on `ModelMenu`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Effort` | `AiModelEffort?` | `null` | Controlled reasoning effort tier; falls back to internal state (`AiModelEffort.Medium`) when `null`. |
| `SelectedModelId` | `string?` | `null` | Controlled model identifier; falls back to internal selection (`AiModelCatalog.DefaultModels[0].Id`) when `null`. |
| `Models` | `IReadOnlyList<AiModelDescriptor>?` | `null` | Model catalog to render; falls back to `AiModelCatalog.DefaultModels` when `null` or empty. |
| `OnEffortChanged` | `Action<AiModelEffort>?` | `null` | Invoked when the user clicks an effort tier button (`Low`, `Medium`, or `High`). |
| `OnSelectModel` | `Action<AiModelDescriptor>?` | `null` | Invoked when the user clicks a model in either the featured or provider-grouped list. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## Supporting types

### `AiModelDescriptor` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Stable unique identifier used for matching `SelectedModelId`. |
| `Name` | `string` | `—` | Full display name shown in featured and provider-grouped menu rows. |
| `ShortName` | `string` | `—` | Abbreviated label displayed inside compact triggers such as `ModelPill`. |
| `Provider` | `string` | `—` | Provider display name used to group non-featured models under `"More models"`. |
| `ProviderDotClass` | `string` | `—` | Tailwind background color utility applied to the provider indicator dot (for example `"bg-warning"`). |
| `Blurb` | `string` | `—` | Short one-line capability summary shown under featured model names. |
| `Description` | `string` | `—` | Detailed model summary shown inside `ModelSummary`. |
| `ContextTokens` | `long` | `—` | Maximum context window size in tokens (formatted via `AiModelCatalog.FormatTokens`). |
| `MaxOutputTokens` | `long` | `—` | Maximum output token limit supported by the model. |
| `InputPricePerMillion` | `decimal` | `—` | Input price in USD per one million tokens. |
| `OutputPricePerMillion` | `decimal` | `—` | Output price in USD per one million tokens. |
| `LatencyMs` | `int` | `—` | Baseline time-to-first-token estimate in milliseconds at `Medium` effort. |
| `Featured` | `bool` | `false` | Places the model in the top `"Featured models"` section when `true`. |
| `Tag` | `string?` | `null` | Optional short label (such as `"Recommended"`, `"Fast"`, or `"1M ctx"`) shown as a badge or trailing note. |
| `SupportsEffort` | `bool` | `true` | Controls whether the `"Reasoning effort"` tier bar is displayed when this model is active. |
| `DefaultEffort` | `AiModelEffort` | `AiModelEffort.Medium` | Fallback effort tier applied when switching to a model that does not support adjustable effort. |

### `AiModelEffort` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Low` | `0` | Fast, lower-cost reasoning tier suited to triage and lightweight tasks. |
| `Medium` | `1` | Balanced default reasoning tier for everyday coding, analysis, and tool use. |
| `High` | `2` | Extended reasoning tier for complex architecture, refactors, and deep research. |

## Related

- [Model picker](/arc/model-picker): Full selector block combining `ModelPill`, `ModelMenu`, and `ModelSummary`.
- [Model pill](/arc/model-pill): Compact trigger pill displaying the active model and effort tier.
- [Model summary](/arc/model-summary): Pricing, context window, and estimated TTFT card for the active model.
- [AI composer](/arc/ai-composer): Prompt input box integrating model and effort selection alongside attachments and tools.
- [AI chat](/arc/ai-chat): Full chat workspace with top-bar model selection and streamed assistant replies.

## Source

- `src/AwA.Arc.Blocks.Ai/Blocks/Ai/ModelMenu.cs`
- NuGet package: `AwAUI.Arc.Blocks.Ai`
