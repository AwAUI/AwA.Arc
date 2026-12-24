---
title: "Multi-step form"
summary: "A four-step workspace setup wizard in a card with a top progress stepper, Back and Continue navigation, per-step validation, and a completion summary."
---

<Demo name="Multi-step form" />

## When to use

`MultiStepForm` breaks a multi-part configuration flow into four focused steps inside a `max-w-xl` `BlockParts.Shell` card: **Workspace**, **Team**, **Security**, and **Review**. A top header tracks percentage progress (`25%`–`100%` / `Ready`), a `Stepper` bar shows completed and active steps, each step validates its required fields before advancing, and the final step transitions into an interactive completion summary with an `"Edit setup"` action.

- **Workspace and tenant provisioning**: guide admins through naming a workspace, setting a URL slug, choosing team size and primary workflow, and reviewing security defaults before launch.
- **Guided onboarding intake**: break 5–8 related configuration settings into logical chunks so users are never confronted with a tall, intimidating form.
- **Review-before-commit flows**: let users step back and adjust earlier answers while keeping state intact, then confirm every choice on a dedicated summary step.

## When not to use

- **Progress indicator only**: use [Stepper](/arc/stepper) when you already own the surrounding card, buttons, and form layout.
- **Single-screen credential or signup forms**: use [Sign in](/arc/sign-in) or [Sign up form](/arc/signup-form) for compact two- or three-field auth cards.
- **Non-input feature tours**: use [Onboarding illustration](/arc/onboarding-illustration) or [Onboarding tour](/arc/onboarding-tour) when walking users through concepts or UI elements without collecting form data.
- **Interactive data-grid or settings consoles**: use [Settings page](/arc/settings-page) when settings can be edited independently in any order.

## Usage

Install `AwAUI.Arc.Blocks.App` and register Arc theme tokens and app block styles once at application startup:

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

<MultiStepForm Class="mx-auto" />
```

### C# example

```csharp
using AwA.Arc.Blocks;

var wizard = new MultiStepForm
{
    Class = "mx-auto",
};
```

### Anatomy and steps

1. **Header bar**: renders `ArcIcons.Layers`, `"Workspace setup"` title, `"Step {n} of 4"` (or `"Configuration complete"`) subtitle, and a percentage `Badge` (`25%`, `50%`, `75%`, `100%`, switching to `BadgeVariant.Success` `"Ready"` upon completion).
2. **Stepper bar**: displays the four `StepItem` milestones (`Workspace`, `Team`, `Security`, `Review`) with `StepStatus.Completed`, `StepStatus.Active`, and `StepStatus.Pending` states.
3. **Step 0 — Workspace**: `"Workspace name"` (`"Acme Studio"`) and `"Workspace URL slug"` (`"acme-studio"`) inputs with a live URL preview hint (`"Used in https://app.arc.dev/{slug}"`). Requires both fields to be non-empty before advancing.
4. **Step 1 — Team**: `"Team size"` `Select` (`1–10`, `11–50`, `51–200`, `200+`) and `"Primary workflow"` `Input` (`"Product shipping"`). Requires a non-empty workflow description.
5. **Step 2 — Security**: `"Require SSO / 2FA"` `Switch` toggle card and an informational `Alert` (`"Audit logs enabled"`).
6. **Step 3 — Review & completion**: key-value summary table (`Workspace`, `Slug`, `Team size`, `Focus`, `SSO / 2FA`). Clicking `"Launch workspace"` enters the completion view showing the provisioned URL and an `"Edit setup"` button that returns to step 0 without clearing entered values.
7. **Footer navigation**: `"Back"` secondary button (disabled on step 0) and `"Continue"` primary button (labeled `"Launch workspace"` on step 3).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- Step switches, validation alerts, and the completion transition update through AwAUI reactive rebuilds and inherit indicator and switch transitions from `Stepper`, `Select`, `Switch`, `Button`, and `Alert` according to `ArcThemeManager.MotionLevel`.

## Accessibility and keyboard

- **Live announcements**: a `BlockAnnouncer` (`role="status"`, `aria-live="polite"`) announces per-step validation errors (`"Enter both a workspace name and URL slug."`, `"Specify your team's primary workflow."`) and completion (`"Workspace setup complete"`).
- **Button availability**: `"Back"` sets `Disabled = true` on step 0 so keyboard users skip it cleanly until they advance.
- **Keyboard flow**: `Tab` / `Shift+Tab` moves through the active step's `Input`, `Select`, or `Switch` controls and the footer `"Back"` and `"Continue"` / `"Launch workspace"` buttons.

## API reference

Public properties on `MultiStepForm`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## Related

- [Stepper](/arc/stepper): Horizontal or vertical step progress indicator used inside `MultiStepForm`.
- [Two-factor setup](/arc/two-factor-setup): Three-step security enrollment wizard with QR code, code verification, and recovery codes.
- [Onboarding illustration](/arc/onboarding-illustration): Compact four-milestone card with progressive visual badges and Back/Next navigation.
- [Onboarding tour](/arc/onboarding-tour): Interactive corner checklist and anchored spotlight tour inside a sample workspace.
- [Sign up form](/arc/signup-form): Single-screen account registration form with password strength meter.

## Source

- `src/AwA.Arc.Blocks.App/Blocks/Auth/MultiStepForm.cs`
- NuGet package: `AwAUI.Arc.Blocks.App`
