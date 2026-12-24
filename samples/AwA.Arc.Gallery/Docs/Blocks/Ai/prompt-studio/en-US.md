---
title: "Prompt studio"
summary: "Interactive prompt engineering studio with version and model selectors, color-coded {{variable}} chips, saved test cases, variable inputs, Run preview, and live baseline comparison."
---

<Demo name="Prompt studio" />

## When to use

`PromptStudio` puts the prompt-iteration loop onto a single structured workbench for engineers and product owners maintaining AI features rather than end users. It pairs a parameterized template editor with color-coded variable chips, saved test cases, live variable fields, version/model selectors, and side-by-side baseline output comparison.

- **Admin and feature prompt consoles**: maintain support replies, extraction instructions, or summary prompts with `v2.4 (Draft)` vs. `v2.3 (Live)` version switching.
- **Trying templates against real examples**: click saved test-case pills (`Webhook 403`, `Billing credit`, `EU residency`) to populate `{{customer}}`, `{{issue}}`, and `{{tone}}` and click **Run** to preview rendered token counts and model output.
- **Reviewing changes against a live baseline**: toggle **Compare v2.3** to inspect the draft output directly above the `v2.3 (Live) baseline` card before shipping.
- **Model-level cost and phrasing checks**: switch between models in `AiModelCatalog.DefaultModels` via the header model selector to compare tone and token estimates (`AiModelCatalog.EstimateTokens`).

## When not to use

- **End-user multi-turn assistant chat**: use [AI chat](/arc/ai-chat).
- **Blind side-by-side A/B preference voting between two models**: use [Model arena](/arc/model-arena).
- **Automated batch regression scoring across many cases**: use [Eval suite](/arc/eval-suite).
- **General-purpose syntax-highlighted token editing outside prompt workflows**: use [Token text editor](/arc/token-text-editor) or [Code editor](/arc/code-editor).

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

<div class="mx-auto w-full max-w-5xl">
    <PromptStudio Class="shadow-raised" />
</div>
```

### Programmatic C# usage

```csharp
var studio = new PromptStudio
{
    Class = "mx-auto w-full max-w-5xl",
    Rest = new AttributeDictionary
    {
        ["aria-label"] = "Support reply prompt studio",
    },
};
```

## Anatomy and states

### Workbench layout

`PromptStudio` wraps its two-pane workbench in `BlockParts.Shell` (`data-slot="arc-block-prompt-studio"`) with a `BlockParts.HeaderBar` (`ArcIcons.SquareCode` icon tile, `"Prompt studio"` title, subtitle, and trailing controls):

1. **Header toolbar**: contains a version `Select` (`v2.4 (Draft)`, `v2.3 (Live)`), a model `Select` populated from `AiModelCatalog.DefaultModels` grouped by `Provider`, and a primary `"Run"` `Button` (`ArcIcons.Play`).
2. **Template & variables pane (left column)**:
   - **Variable chips**: dynamically extracts unique `{{variable}}` placeholders (`[A-Za-z0-9_]+`) from the active template (defaulting to `{{customer}}`, `{{issue}}`, and `{{tone}}` tinted with `accent`, `success`, and `warning` semantic tokens, or `"No variables"` when none are present).
   - **Template `Textarea`**: a 4-row editor displaying the active version's prompt text and updating detected variables in real time on edit.
   - **Saved test cases**: `BlockParts.PillButton` pills (`Webhook 403`, `Billing credit`, `EU residency`) that populate the `customer`, `issue`, and `tone` variables when selected.
   - **Variable inputs (`grid-cols-1 sm:grid-cols-3`)**: dynamically generated labeled `ControlSize.Small` `Input` fields for every variable currently detected in the template.
3. **Output & baseline pane (right column)**:
   - **Preview header**: displays `"Output preview"`, the active model's `ShortName`, and a `"Compare v2.3"` toggle pill (`aria-pressed="true|false"`) when viewing `v2.4`, or a `"Baseline (v2.3)"` badge when `v2.3` itself is selected.
   - **Active output card**: highlights the current version's output (`border-accent/35 bg-surface-raised`) with a `"{versionId} output"` label. Clicking **Run** substitutes every detected `{{variable}}` into the current template and prints the rendered output with estimated prompt token count (`AiModelCatalog.EstimateTokens`).
   - **Baseline comparison card**: visible when `"Compare v2.3"` is active (disabled automatically on `v2.3`), showing the `"v2.3 (Live) baseline"` output beneath the active version card.

### Composition and shell properties

`Class` merges Tailwind/Arc utility classes onto the outer `BlockParts.Shell` via `BlockParts.Cn`, and `Rest` forwards unmatched attributes to the root element.

### Design tokens

Tokens referenced by this block and its package stylesheet:

`--arc-accent`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-subtle`, `--arc-foreground`, `--arc-success`, `--arc-success-subtle`, `--arc-surface`, `--arc-surface-muted`, `--arc-surface-raised`, `--arc-text-muted`, `--arc-text-secondary`, `--arc-warning`, `--arc-warning-subtle`

## Motion

- Interactive pills, selects, and buttons use Arc's standard control hover and focus transitions without jarring layout jumps when toggling the baseline comparison card.
- Honors `ArcThemeManager.MotionLevel` (`Full`, `Reduced`, `Off`) across all embedded `Select`, `Button`, `Input`, and `Textarea` primitives.

## Accessibility and keyboard

- **Polite live announcements**: embeds a `BlockAnnouncer` (`role="status"`, `aria-live="polite"`, `aria-atomic="true"`) that announces loaded test cases (`"Loaded test case <Name>."`) and executed runs (`"Executed <VersionId> with <ModelShortName>."`).
- **Pressed state semantics**: saved test-case pills and `"Compare v2.3"` use `BlockParts.PillButton`, setting `type="button"` and `aria-pressed="true|false"`.
- **Keyboard flow**: `Tab` navigates sequentially through the version `Select`, model `Select`, **Run** `Button`, template `Textarea`, test-case pills, variable `Input` fields, and `"Compare v2.3"` toggle; `Enter` or `Space` activates buttons and toggles.

## API reference

Public properties on `PromptStudio`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## Related

- [Model arena](/arc/model-arena): Blind A/B comparison of two models against one prompt with TTFT, speed, cost, and ELO standings.
- [Eval suite](/arc/eval-suite): Word-diff baseline vs. candidate comparison and pass/fail scoring across evaluation suites.
- [Model picker](/arc/model-picker): Choose an AI model and reasoning effort tier with cost and latency preview.
- [Token text editor](/arc/token-text-editor): Specialized inline token editor for custom variable or mention syntax.
- [AI chat](/arc/ai-chat): End-user multi-turn assistant chat interface.

## Source

- `src/AwA.Arc.Blocks.Ai/Blocks/Ai/PromptStudio.cs`
- NuGet package: `AwAUI.Arc.Blocks.Ai`
