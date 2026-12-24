---
title: "Model pill"
summary: "Compact button pill displaying the active AI model's provider dot, short name, optional reasoning effort badge, and open/closed chevron."
---

<Demo name="Model pill" />

## When to use

`ModelPill` is the compact `32px`-tall trigger pill used inside chat headers, prompt composers, and [Model picker](/arc/model-picker). It communicates the active model and reasoning effort in minimal horizontal space and toggles a paired [Model menu](/arc/model-menu) or [Popover](/arc/popover) via `OnClick` and `IsOpen`.

- **Chat and composer toolbars**: show `"Sonnet 4.5"` with its provider indicator dot and `"Medium"` effort chip without crowding the prompt input or send button.
- **Triggering a custom model menu**: pair `ModelPill` with a `Popover` holding `ModelMenu` while keeping `IsOpen` synchronized with the popover's open state (`aria-expanded`).
- **Read-only or effort-free indicator**: set `ShowEffort="false"` when space is tight or when displaying models whose `SupportsEffort` property is `false`.
- **Resolving by object or ID**: pass a full `AiModelDescriptor` via `Model`, or pass `ModelId` (and optionally `Models`) to resolve directly from `AiModelCatalog`.

## When not to use

- **Full out-of-the-box selector with menu and cost breakdown**: use [Model picker](/arc/model-picker).
- **The dropdown panel itself**: use [Model menu](/arc/model-menu).
- **General-purpose form or action buttons**: use [Button](/arc/button) or [Select](/arc/select).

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

<ModelPill ModelId="@_modelId.Value"
           Effort="@_effort.Value"
           IsOpen="@_menuOpen.Value"
           OnClick="() => _menuOpen.Value = !_menuOpen.Value" />
```

### Programmatic C# usage

```csharp
var pill = new ModelPill
{
    Models = myCatalog,
    ModelId = "gpt-5.2",
    Effort = AiModelEffort.High,
    ShowEffort = true,
    IsOpen = isMenuOpen,
    OnClick = () => ToggleModelMenu(),
};
```

## Anatomy and states

### Pill structure

1. **Provider dot**: an `8px` (`size-2`) circular indicator colored by `model.ProviderDotClass` (`bg-warning`, `bg-success`, `bg-accent`, `bg-series-3`, etc.).
2. **Short name**: `model.ShortName` rendered in `text-xs font-medium text-foreground truncate` so narrow containers clip cleanly.
3. **Effort badge**: rendered when `ShowEffort` is `true` and `model.SupportsEffort` is `true`, displaying `AiModelCatalog.EffortLabel(Effort)` (`"Low"`, `"Medium"`, or `"High"`) inside a muted rounded pill.
4. **Disclosure chevron**: renders `ArcIcons.ChevronUp` when `IsOpen` is `true` and `ArcIcons.ChevronDown` when `false`.

### Model resolution and states

- **Resolution order**: `Model ?? AiModelCatalog.FindOrDefault(Models, ModelId)`. If both `Model` and `ModelId` are omitted or unmatched, it falls back to the first item in `Models` (or `AiModelCatalog.DefaultModels[0]`).
- **Open / Closed (`IsOpen`)**: flips the trailing chevron icon and updates `aria-expanded="true"` or `"false"` on the underlying `<button type="button">`.
- **Hover and focus**: applies `hover:border-border-strong hover:bg-surface-muted` and a `focus-visible:ring-2 focus-visible:ring-focus-ring` ring for keyboard navigation.

### Composition and shell properties

`ModelPill` passes its `<button>` root through `BlockParts.Style` (`data-slot="arc-block-model-pill"`). `Class` merges Tailwind/Arc utility classes onto the pill button, and `Rest` forwards unmatched attributes (such as `aria-label`, `disabled`, or `data-*`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-focus-ring`, `--arc-foreground`, `--arc-shadow-resting`, `--arc-surface-muted`, `--arc-surface-raised`, `--arc-text-muted`, `--arc-text-secondary`

## Motion

- Uses utility hover color transitions (`border-border-strong`, `bg-surface-muted`) and instant `IsOpen` chevron swap so toolbar triggers remain crisp and responsive.
- Honors `ArcThemeManager.MotionLevel`: **Reduced** and **Off** disable motion cleanly without affecting `aria-expanded` or click handling.

## Accessibility and keyboard

- Renders a native `<button type="button">` with `aria-expanded="true"` / `"false"` driven by `IsOpen`.
- Supports `Tab` focus with `focus-visible:ring-2` and `Enter` / `Space` activation via `OnClick`.
- Decorative chevron glyphs set `aria-hidden="true"` via `BlockParts.Glyph`. When pairing with a custom screen-reader context (for example `"Change AI model"`), pass a descriptive `aria-label` via `Rest`.

## API reference

Public properties and callbacks on `ModelPill`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Effort` | `AiModelEffort` | `AiModelEffort.Medium` | Active reasoning effort tier shown in the effort badge when `ShowEffort` and `model.SupportsEffort` are `true`. |
| `IsOpen` | `bool` | `false` | Controls the open/closed chevron direction and `aria-expanded` attribute. |
| `Model` | `AiModelDescriptor?` | `null` | Explicit model descriptor to display; takes precedence over `ModelId` lookup. |
| `ModelId` | `string?` | `null` | Model identifier resolved against `Models` (or `AiModelCatalog.DefaultModels`) when `Model` is `null`. |
| `ShowEffort` | `bool` | `true` | Shows or hides the reasoning effort badge inside the pill. |
| `Models` | `IReadOnlyList<AiModelDescriptor>?` | `null` | Optional custom catalog used when resolving `ModelId`. |
| `OnClick` | `Action?` | `null` | Callback invoked when the user clicks or activates the pill button. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## Supporting types

### `AiModelDescriptor` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Model identifier matched against `ModelId` during catalog lookup. |
| `Name` | `string` | `—` | Full model name for detailed views. |
| `ShortName` | `string` | `—` | Concise model label rendered directly inside `ModelPill`. |
| `Provider` | `string` | `—` | Provider name associated with the model. |
| `ProviderDotClass` | `string` | `—` | Tailwind background class for the leading `8px` provider dot. |
| `Blurb` | `string` | `—` | Short capability tagline used in menus. |
| `Description` | `string` | `—` | Extended description used in `ModelSummary`. |
| `ContextTokens` | `long` | `—` | Maximum context window size in tokens. |
| `MaxOutputTokens` | `long` | `—` | Maximum output token limit. |
| `InputPricePerMillion` | `decimal` | `—` | Input token price in USD per 1M tokens. |
| `OutputPricePerMillion` | `decimal` | `—` | Output token price in USD per 1M tokens. |
| `LatencyMs` | `int` | `—` | Baseline TTFT estimate in milliseconds. |
| `Featured` | `bool` | `false` | Whether the model appears in featured menu lists. |
| `Tag` | `string?` | `null` | Optional short tag shown in menu rows. |
| `SupportsEffort` | `bool` | `true` | Controls whether the effort chip inside `ModelPill` is rendered for this model. |
| `DefaultEffort` | `AiModelEffort` | `AiModelEffort.Medium` | Default effort tier for the model. |

### `AiModelEffort` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Low` | `0` | Displays the `"Low"` effort badge inside the pill. |
| `Medium` | `1` | Displays the `"Medium"` effort badge inside the pill. |
| `High` | `2` | Displays the `"High"` effort badge inside the pill. |

## Related

- [Model picker](/arc/model-picker): Full selector block combining `ModelPill`, `ModelMenu`, and `ModelSummary`.
- [Model menu](/arc/model-menu): Structured featured and provider-grouped menu opened from a pill trigger.
- [Model summary](/arc/model-summary): Token pricing, context window, and latency summary card.
- [AI composer](/arc/ai-composer): Prompt composer toolbar integrating compact model selection.
- [AI chat](/arc/ai-chat): Assistant chat interface with a model pill trigger in the header.

## Source

- `src/AwA.Arc.Blocks.Ai/Blocks/Ai/ModelPill.cs`
- NuGet package: `AwAUI.Arc.Blocks.Ai`
