---
title: "Onboarding survey"
summary: "A short first-run survey asked one question at a time, with single and multiple choice, a text answer, progress, skipping and a thank-you."
---

<Demo name="Onboarding survey" />

## When to use

`OnboardingSurvey` delivers a compact, three-step first-run questionnaire inside a `max-w-lg` `BlockParts.Shell` card (`arc-block-onboarding-survey`). Instead of overwhelming new users with a long form after sign-up, it asks one focused question at a time—single choice, multi-select pills, and an optional free-text note—backed by a live `Progress` bar, `"Skip survey"` escape hatch, back/next navigation, and a personalized completion summary.

- **Workspace personalization right after sign-up**: learn a new member's primary role (`Engineering & Platform`, `Product Design`, `Product Management`, `Operations & Security`) and initial product goals so templates and starter dashboards feel tailored from minute one.
- **Short post-trial or feature-activation check-ins**: collect lightweight qualitative context via the optional `Textarea` step without interrupting flow with a multi-page survey.
- **Skippable preference capture**: keep the `"Skip survey"` button visible in the header throughout steps 0–2 so users who want to jump straight into the workspace can complete the card in one click.

## When not to use

- **Collecting validated account or billing inputs**: use [Multi-step form](/arc/multi-step-form) or [Signup form](/arc/signup-form) when fields require validation rules and submission errors.
- **Visual product walkthroughs or feature spotlights**: use [Onboarding illustration](/arc/onboarding-illustration) or [Onboarding tour](/arc/onboarding-tour) when you are teaching the interface rather than asking questions.
- **Post-signup setup checklists**: use [Onboarding checklist](/arc/onboarding-checklist) for persistent task lists users check off over multiple sessions.
- **Multi-question subscription exit interviews**: use [Cancel flow](/arc/cancel-flow) when gathering cancellation reasons paired with retention offers.

## Usage

Install `AwAUI.Arc.Blocks.App` and register Arc theme tokens and app block styles once during application startup:

```bash
dotnet add package AwAUI.Arc.Blocks.App
```

```csharp
ArcTheme.Register();
AwA.Arc.Blocks.ArcBlocksAppControls.Register();
// On your UIRoot mount:
ArcTheme.Attach(root);
```

### Declarative `.awaui` example

```xml
@using AwA.Arc.Blocks

<OnboardingSurvey Class="mx-auto" />
```

### C# example

```csharp
using AwA.Arc.Blocks;

var survey = new OnboardingSurvey
{
    Class = "mx-auto",
};
```

### Anatomy and step flow

1. **Header bar (`BlockParts.HeaderBar`)**: renders `ArcIcons.Sparkles`, `"Tailor your workspace"`, step counter `"Question {n} of 3"` (switching to `"Preferences saved"` on completion), and either a ghost `"Skip survey"` button or a `BadgeVariant.Success` `"Complete"` dot badge.
2. **Progress bar (`AwA.Arc.Progress`)**: displays completion across `Max = 3`, using `ProgressTone.Accent` during active questions and transitioning to `ProgressTone.Success` when complete.
3. **Step 0 — Single choice (`RadioGroup`)**: asks `"Which team best describes your role?"` with four `RadioGroupItem` options (`Engineering`, `Design`, `Product`, `Operations`).
4. **Step 1 — Multi-select chips (`BlockParts.PillButton`)**: asks `"What are you building first? (Select all that apply)"` with wrap-aligned toggle pills (`"Design systems"`, `"Developer tools"`, `"Analytics dashboards"`, `"Team collaboration"`, `"Customer portals"`).
5. **Step 2 — Optional text (`Textarea`)**: asks `"Anything else we should know? (Optional)"` with a 3-row `Textarea` (`Placeholder = "Share a stack, migration timeline, or goal..."`).
6. **Navigation footer & summary**: `"Back"` (disabled on Step 0) and `"Next"` (`"Finish"` with `ArcIcons.Check` on Step 2). Completing or skipping transitions to a centered `"Thanks for sharing!"` card summarizing the chosen role and goals, plus a `"Your note"` card when a non-empty note was entered in Step 2. Clicking `"Retake survey"` returns to Step 0 and resets the role (`"Engineering"`), goals (`"Design systems"`, `"Developer tools"`), and note (`""`) back to their defaults.

### Composition and shell properties

`OnboardingSurvey` inherits `AwAUI.UI.Component` and renders through `BlockParts.Shell` (`data-slot="arc-block-onboarding-survey"`, `max-w-lg w-full`). Use `Class` to customize alignment or spacing and `Rest` to pass custom attributes to the root node.

### Design tokens

Tokens referenced by this block and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-success`, `--arc-success-subtle`, `--arc-surface`, `--arc-surface-muted`, `--arc-text-secondary`

## Motion

- `OnboardingSurvey` inherits `ArcThemeManager.MotionLevel` behavior from `Progress`, `RadioGroup`, `BlockParts.PillButton` (`arc-block-pill`), and `Button`: **Full** animates the progress bar fill and pill/control transitions; **Reduced** simplifies transitions to fast opacity fades; **Off** snaps step and progress changes immediately.

## Accessibility and keyboard

- **Completion announcement**: reaching the summary screen populates `BlockAnnouncer` (`role="status"`, `aria-live="polite"`) with `"Onboarding survey completed"`.
- **Pressed state on multi-select pills**: each goal pill rendered by `BlockParts.PillButton` sets `type="button"` and `aria-pressed="true" | "false"` so screen readers announce active selections.
- **Keyboard flow**: `Tab` / `Shift+Tab` moves through `"Skip survey"`, the question controls (`RadioGroup`, goal pills, or `Textarea`), `"Back"`, and `"Next"` / `"Finish"`; `ArrowUp` / `ArrowDown` navigates `RadioGroup` options and `Space` / `Enter` toggles multi-select pills.

## API reference

Public properties on `OnboardingSurvey` (inherits `AwAUI.UI.Component`):

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root shell. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## Related

- [Multi-step form](/arc/multi-step-form): Four-step form wizard with `Stepper` and validated form inputs.
- [Onboarding illustration](/arc/onboarding-illustration): Illustrated multi-slide product introduction block.
- [Onboarding tour](/arc/onboarding-tour): Interactive corner checklist and anchored spotlight tour.
- [Cancel flow](/arc/cancel-flow): Multi-step cancellation wizard with reason selection and retention offers.
- [Settings page](/arc/settings-page): Multi-section workspace settings shell with save/reset bar.

## Source

- `src/AwA.Arc.Blocks.App/Blocks/Settings/OnboardingSurvey.cs`
- NuGet package: `AwAUI.Arc.Blocks.App`
