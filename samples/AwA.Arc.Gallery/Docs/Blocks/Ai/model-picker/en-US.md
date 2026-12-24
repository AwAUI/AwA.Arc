---
title: "Model picker"
summary: "Complete AI model and reasoning effort selector composing ModelPill, ModelMenu, and ModelSummary with live pricing, context window, and latency estimates."
---

<Demo name="Model picker" />

## When to use

`ModelPicker` lets users choose which AI model answers and how deeply it reasons, pairing a compact trigger pill with a structured menu and a live cost/latency summary card. It belongs in AI workspace headers, agent configuration forms, and feature settings where pricing and context trade-offs guide the decision.

- **AI feature configuration panels**: let workspace admins pick a default model while seeing input/output price per million tokens, context size, and estimated TTFT side by side.
- **Curated favorites plus provider catalog**: surface featured recommendations (`Claude Sonnet 4.5`, `Claude Opus 4.5`, `GPT-5.2`, `Gemini 2.5 Pro`) alongside a collapsible `"More models"` list grouped by provider.
- **Effort-aware model switching**: adjust `AiModelEffort` (`Low`, `Medium`, `High`) and automatically fall back to `DefaultEffort` when selecting a model with `SupportsEffort = false` (such as `Llama 4 Maverick`).
- **Custom model registries**: pass your own `IReadOnlyList<AiModelDescriptor>` via `Models` and persist choices through `OnSelectionChanged`.

## When not to use

- **Toolbar trigger only without an inline summary card**: use [Model pill](/arc/model-pill) directly, optionally paired with [Model menu](/arc/model-menu) in a [Popover](/arc/popover).
- **Comparing two models blind on output quality**: use [Model arena](/arc/model-arena), which pits two anonymous models against one prompt.
- **Large searchable lists of non-model items**: use [Combobox](/arc/combobox) or [Select](/arc/select).
- **Short fixed non-AI mode toggles**: use [Segmented control](/arc/segmented-control).
- **Tuning sampling parameters like temperature or max tokens**: place those beside the picker using form controls rather than overloading model selection.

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

<ModelPicker Models="@_catalog"
             OnSelectionChanged="(model, effort) => SaveChoice(model.Id, effort)" />
```

### Programmatic C# usage

```csharp
var picker = new ModelPicker
{
    Models = AiModelCatalog.DefaultModels,
    OnSelectionChanged = (model, effort) =>
    {
        Console.WriteLine($"Selected {model.Name} ({effort})");
    },
    Class = "max-w-4xl",
};
```

## Anatomy and states

### Composed subcomponents

`ModelPicker` wraps its layout in `BlockParts.Shell` (`data-slot="arc-block-model-picker"`) with a `BlockParts.HeaderBar` (`ArcIcons.Cpu` tile, `"Model picker"` title, subtitle, and a `BadgeVariant.Secondary` badge displaying the active model's `Provider`):

1. **Trigger row**: displays a [Model pill](/arc/model-pill) bound to the active `AiModelDescriptor`, current `AiModelEffort`, and `_menuOpen` state, paired with a contextual hint (`"Choose a model and effort tier below"` when open, `"Click the pill to change model"` when collapsed).
2. **Open two-column grid (`grid-cols-1 lg:grid-cols-2`)**: renders [Model menu](/arc/model-menu) (`Class = "max-w-none"`) on the left and [Model summary](/arc/model-summary) on the right so users immediately see how switching models or effort tiers affects token pricing and estimated TTFT.
3. **Collapsed view**: when the user clicks the pill to close the menu, `ModelPicker` keeps [Model summary](/arc/model-summary) visible beneath the pill for at-a-glance inspection.

### Selection and effort fallback

- Clicking a model in `ModelMenu` updates the selected model ID, resets `_effort` to `m.DefaultEffort` if `!m.SupportsEffort`, updates the screen-reader announcement, and invokes `OnSelectionChanged(model, effort)`.
- Clicking an effort tier (`Low`, `Medium`, `High`) updates `_effort`, refreshes the TTFT estimate in `ModelSummary` (`0.72x` for `Low`, `1.0x` for `Medium`, `1.55x` for `High`), and invokes `OnSelectionChanged(selected, effort)`.

### Composition and shell properties

`Class` merges Tailwind/Arc utility classes onto the outer `BlockParts.Shell` via `BlockParts.Cn`, and `Rest` forwards unmatched attributes to the root element.

### Design tokens

Tokens referenced by this block and its subcomponents:

`--arc-accent`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-focus-ring`, `--arc-foreground`, `--arc-surface`, `--arc-surface-muted`, `--arc-surface-raised`, `--arc-text-muted`, `--arc-text-secondary`

## Motion

- Inherits `.arc-ai-card` (`160ms` `--ease-arc-standard`) hover and selection transitions on model rows inside `ModelMenu` and `transition-colors` on effort buttons.
- Honors `ArcThemeManager.MotionLevel`: **Reduced** switches transitions to `120ms` opacity-only changes, and **Off** disables transitions immediately.

## Accessibility and keyboard

- **Polite live announcements**: embeds a `BlockAnnouncer` (`role="status"`, `aria-live="polite"`, `aria-atomic="true"`) that announces `"Selected <ModelName>"` and `"Reasoning effort set to <Effort>"` on every change.
- **Disclosure & pressed states**: `ModelPill` exposes `aria-expanded="true|false"` for the menu toggle, and effort buttons inside `ModelMenu` expose `aria-pressed="true|false"`.
- **Keyboard navigation**: `Tab` navigates through the pill trigger, featured model buttons, effort toggles, and `"More models"` controls; `Enter` or `Space` activates any control with `focus-visible:ring-2` focus rings.

## API reference

Public properties and callbacks on `ModelPicker`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Models` | `IReadOnlyList<AiModelDescriptor>?` | `null` | Model catalog passed to the inner `ModelMenu` and `ModelSummary`; falls back to `AiModelCatalog.DefaultModels` when `null` or empty. |
| `OnSelectionChanged` | `Action<AiModelDescriptor, AiModelEffort>?` | `null` | Invoked whenever the user picks a different model or changes the reasoning effort tier. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## Supporting types

### `AiModelDescriptor` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Stable unique model identifier. |
| `Name` | `string` | `—` | Full model name shown in `ModelMenu` and `ModelSummary`. |
| `ShortName` | `string` | `—` | Compact label displayed inside `ModelPill`. |
| `Provider` | `string` | `—` | Provider name displayed in the header badge and used to group `"More models"`. |
| `ProviderDotClass` | `string` | `—` | Tailwind background utility class for the provider color dot. |
| `Blurb` | `string` | `—` | One-line capability summary displayed in featured rows. |
| `Description` | `string` | `—` | Detailed description displayed inside `ModelSummary`. |
| `ContextTokens` | `long` | `—` | Maximum context window size in tokens. |
| `MaxOutputTokens` | `long` | `—` | Maximum output token limit per response. |
| `InputPricePerMillion` | `decimal` | `—` | Input token cost in USD per 1M tokens. |
| `OutputPricePerMillion` | `decimal` | `—` | Output token cost in USD per 1M tokens. |
| `LatencyMs` | `int` | `—` | Baseline TTFT estimate in milliseconds at `Medium` effort. |
| `Featured` | `bool` | `false` | Marks the model for the top featured section instead of `"More models"`. |
| `Tag` | `string?` | `null` | Optional short tag (`"Recommended"`, `"Deep"`, `"Fast"`, `"1M ctx"`). |
| `SupportsEffort` | `bool` | `true` | Enables or hides the `"Reasoning effort"` tier selector for this model. |
| `DefaultEffort` | `AiModelEffort` | `AiModelEffort.Medium` | Effort tier applied when selecting a fixed-effort model (`SupportsEffort = false`). |

### `AiModelEffort` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Low` | `0` | Fast, lower-cost reasoning tier (scales estimated TTFT by `0.72x`). |
| `Medium` | `1` | Balanced default reasoning tier (`1.0x` baseline estimated TTFT). |
| `High` | `2` | Extended reasoning tier for harder tasks (scales estimated TTFT by `1.55x`). |

## Related

- [Model pill](/arc/model-pill): Compact standalone trigger pill displaying the active model and effort badge.
- [Model menu](/arc/model-menu): Standalone featured/provider-grouped model and effort menu.
- [Model summary](/arc/model-summary): Standalone pricing, context window, and estimated TTFT summary card.
- [Model arena](/arc/model-arena): Blind A/B comparison of two models with TTFT, throughput, cost, and ELO standings.
- [Prompt studio](/arc/prompt-studio): Prompt template editor with model selection, variable fields, and version comparison.

## Source

- `src/AwA.Arc.Blocks.Ai/Blocks/Ai/ModelPicker.cs`
- NuGet package: `AwAUI.Arc.Blocks.Ai`
