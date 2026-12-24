---
title: "AI setup wizard"
summary: "A five-step workspace AI setup wizard covering provider, default model, and API key, data access scopes, privacy rules, a live connection test, and a go-live review."
---

<Demo name="AI setup wizard" />

## When to use

`AiSetupWizard` guides workspace administrators through enabling AI features in five clear stages controlled by a `Stepper`: selecting a provider, model, and API key; toggling data access scopes; configuring privacy and governance rules; running a preflight connection test; and reviewing the resulting summary before going live.

- **First-time workspace AI onboarding**: walk admins sequentially through credentials, data boundaries, and compliance switches before exposing AI tools to members.
- **Provider migration or BYOK setup**: capture provider selection (`Anthropic`, `OpenAI`, `Google`), default model (`AiModelCatalog.DefaultModels`), and masked API credentials in one step.
- **Compliance & privacy verification**: let security reviewers inspect zero-data-retention, automatic PII redaction, and audit-log settings in the final KPI summary before clicking **Enable workspace AI**.

## When not to use

- **Single user preference toggles**: use [Switch](/arc/switch) or [Settings page](/arc/settings-page) when no multi-step verification flow is needed.
- **Choosing only a model and effort level**: use [Model picker](/arc/model-picker) instead of a 5-step wizard.
- **General non-AI multi-step forms**: use [Multi-step form](/arc/multi-step-form) for generic onboarding or checkout flows.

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

<div class="mx-auto max-w-3xl">
    <AiSetupWizard Class="shadow-raised" />
</div>
```

### Programmatic C# usage

```csharp
using AwA.Arc.Blocks;

var wizard = new AiSetupWizard
{
    Class = "max-w-3xl",
};

// Or instantiate AOT-safely via BlockRegistry:
var fromRegistry = BlockRegistry.Create("AiSetupWizard");
```

## Anatomy and states

### Built-in workflow and interactive state

- **Header bar**: shows the settings glyph, `"AI setup wizard"` title, subtitle, and a live status `Badge` displaying either `"Step <N> of 5"` or `"Live"` once enabled.
- **`Stepper` navigation**: displays five clickable `StepItem` stages (`Provider`, `Data access`, `Privacy`, `Test`, `Go live`) synchronized with **Back** and **Continue** buttons in the footer.
- **Step 1 — Provider & credentials**: pairs `Select` dropdowns for provider and default model (from `AiModelCatalog.DefaultModels`) in a `grid-cols-1 sm:grid-cols-2` layout with a masked password `Input` (`InputType="password"`).
- **Step 2 — Data access scopes**: renders three `Switch` toggle rows (`Product documentation & runbooks`, `Support tickets & summaries`, `Source code repositories`) with descriptions.
- **Step 3 — Privacy & governance rules**: renders three `Switch` toggle rows (`Zero-data-retention inference`, `Automatic PII redaction`, `Immutable audit log`).
- **Step 4 — Connection test**: shows the active provider/model summary and a **Run connection test** button that transitions to **Re-run check** alongside a success badge (`"All 3 preflight checks passed (Auth · Model · ZDR)"`).
- **Step 5 — Review & go live**: summarizes the selected model, enabled scope count, and privacy posture in three `BlockParts.KpiTile` cards above the **Enable workspace AI** button (which transitions into a live confirmation banner).

### Composition and shell properties

`AiSetupWizard` wraps `BlockParts.Shell("arc-block-ai-setup-wizard", Class, Rest, ...)`: `Class` merges Tailwind/Arc utility classes onto the card root, and `Rest` forwards unmatched attributes.

### Design tokens

Tokens referenced by this block and `AwA.Arc.Blocks.Ai`:

`--arc-accent`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-foreground`, `--arc-success`, `--arc-success-subtle`, `--arc-surface`, `--arc-surface-muted`, `--arc-surface-raised`, `--arc-text-secondary`

## Motion

- The card shell and nested `Stepper` / `Switch` / `Select` primitives honor `ArcThemeManager.MotionLevel`: **Full** plays standard transitions, **Reduced** falls back to short opacity fades without spatial movement, and **Off** snaps immediately.

## Accessibility and keyboard

- **Live status announcements**: renders `BlockAnnouncer` (`role="status"`, `aria-live="polite"`, `aria-atomic="true"`) to announce connection test success (`"Connection test passed in 214ms."`) and final activation (`"Workspace AI enabled and live."`).
- **Disabled boundary states**: **Back** disables automatically on Step 1 (`step == 0`) and **Continue** disables on Step 5 (`step == 4`) so focus never triggers invalid step transitions.
- **Keyboard flow**: `Tab` moves through `Stepper` step buttons, active step fields (`Select`, `Input`, `Switch`, test/launch buttons), and footer **Back** / **Continue** controls.

## Responsive behavior

- Step 1 provider/model selects stack vertically on small screens and expand to two columns at `sm` (`grid-cols-1 sm:grid-cols-2`); Step 5 KPI summary tiles expand to three columns (`grid-cols-1 sm:grid-cols-3`).
- Header badges and toggle rows use `flex-wrap` and `min-w-0` to avoid horizontal overflow on narrow viewports.

## API reference

Public properties and callbacks on `AiSetupWizard`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## Related

- [Model picker](/arc/model-picker): Compact model and reasoning-effort selector when only model selection is required.
- [Stepper](/arc/stepper): Horizontal step indicator primitive powering the wizard header.
- [Multi-step form](/arc/multi-step-form): General-purpose stepped form pattern for non-AI workflows.
- [Settings page](/arc/settings-page): Single-page configuration layout for ongoing workspace preferences.
- [Security settings](/arc/security-settings): Dedicated workspace security and compliance settings screen.

## Source

- `src/AwA.Arc.Blocks.Ai/Blocks/Ai/AiSetupWizard.cs`
- NuGet package: `AwAUI.Arc.Blocks.Ai`
