---
title: "Cancel flow"
summary: "A considerate cancellation: ask why, offer a fitting alternative, show what ends, hold to confirm, and allow a quick return."
---

<Demo name="Cancel flow" />

## When to use

`CancelFlow` turns a subscription cancellation into a calm, structured four-step wizard inside a `max-w-lg` `BlockParts.Shell` card (`arc-block-cancel-flow`). Rather than abruptly deleting access or trapping users in dead ends, it walks through **Reason**, a tailored **Offer**, an **Impact** summary tied to `RenewalDate`, and a deliberate `HoldToConfirm` **Confirm** step, while always keeping a one-click `"Keep my plan"` escape hatch in both the header and final footer.

- **SaaS subscription cancellation modal or route**: launch when a workspace admin selects cancel from [Billing overview](/arc/billing-overview), passing `PlanName` and `RenewalDate` so every step names the active plan and access end date.
- **Reason-aware retention offers**: selecting `"Taking a break between projects"` (`seasonal`) tailors Step 1 to a `"Pause option"` (`"Pause billing for 2 months at $0"`), whereas price, missing-feature, or competitor reasons present a `"Loyalty offer"` (`"Stay on Pro with 30% off for 3 months"`).
- **Clear consequence review before irreversible action**: Step 2 renders a warning `Alert` detailing what moves to read-only or pauses on `RenewalDate`, reassuring users that data is never deleted automatically and remains exportable.
- **Accidental-click prevention with instant recovery**: Step 3 requires holding `HoldToConfirm` (`ButtonVariant.Danger`) to reach the canceled confirmation state, which still includes `"Undo cancellation & keep plan"` to reset the flow immediately.

## When not to use

- **Removing a single member, token, or seat inline**: use [Confirm morph](/arc/confirm-morph) or [Hold to confirm](/arc/hold-to-confirm) directly next to the row instead of launching a four-step wizard.
- **Switching or downgrading between active paid tiers**: use [Plan comparison](/arc/plan-comparison) or [Radio cards](/arc/radio-cards) so downgrades feel like a plan change rather than leaving.
- **Simple single-step confirmation dialogs**: use [Dialog](/arc/dialog) with a primary/danger button pair when no reason capture or retention step is needed.
- **Collecting multi-question product onboarding or research feedback**: use [Onboarding survey](/arc/onboarding-survey) for single-choice, multi-choice, and free-text questionnaires.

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

<CancelFlow PlanName="Team Workspace"
            RenewalDate="Nov 1, 2026" />
```

### C# example

```csharp
using AwA.Arc.Blocks;

var cancelFlow = new CancelFlow
{
    PlanName = "Team Workspace",
    RenewalDate = "Nov 1, 2026",
    Class = "mx-auto",
};
```

### Anatomy and interactive steps

1. **Header bar (`BlockParts.HeaderBar`)**: renders `ArcIcons.Heart`, `"Cancel {PlanName}"`, step counter `"Step {n} of 4"`, and a ghost `"Keep my plan"` button that immediately jumps to the retained outcome (`kept`).
2. **Step bar (`Stepper`)**: displays four steps (`Reason`, `Offer`, `Impact`, `Confirm`), marking completed steps with `StepStatus.Completed` and the current step with `StepStatus.Active`.
3. **Step 0 — Reason**: renders `"What's prompting the change?"` with a four-option `RadioGroup` (`too-expensive`, `seasonal`, `missing-feature`, `switching`; defaults to `"too-expensive"`).
4. **Step 1 — Offer**: highlights a tailored `BadgeVariant.Accent` panel:
   - When `seasonal` is selected: `"Pause option"` — `"Pause billing for 2 months at $0"` with `"Accept 2-month pause"`.
   - For all other reasons: `"Loyalty offer"` — `"Stay on Pro with 30% off for 3 months"` with `"Apply 30% discount"`.
   - `"No thanks, continue"` advances to Step 2.
5. **Step 2 — Impact**: summarizes `"What changes on {RenewalDate}"` using an `AlertTone.Warning` callout (`"14 team seats will move to read-only"`) and a reassurance line on CSV/JSON exports.
6. **Step 3 — Confirm**: pairs `"Confirm subscription cancellation"` with a `ButtonVariant.Danger` `HoldToConfirm` control (`"Hold to cancel subscription"` -> `"Canceling..."` -> `"Canceled"`) and a primary `"Keep my plan"` footer button.
7. **Outcome view**: once kept, paused, discounted, or scheduled to cancel, the card replaces the wizard with a centered confirmation view (warning clock icon for `canceled`, success check icon for retained outcomes), summary text referencing `RenewalDate`, and a reset button (`"Undo cancellation & keep plan"` or `"Restart flow"`).

### Composition and shell properties

`CancelFlow` inherits `AwAUI.UI.Component` and renders inside `BlockParts.Shell` (`data-slot="arc-block-cancel-flow"`, `max-w-lg w-full`). Use `Class` to adjust alignment or width constraints and `Rest` to forward custom attributes to the root node.

### Design tokens

Tokens referenced by this block and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-danger`, `--arc-foreground`, `--arc-scrim`, `--arc-success`, `--arc-success-subtle`, `--arc-surface`, `--arc-surface-muted`, `--arc-text-muted`, `--arc-text-secondary`, `--arc-warning`, `--arc-warning-subtle`

## Motion

- Step progress, radio selection, warning alerts, and the `HoldToConfirm` hold-progress fill respond to `ArcThemeManager.MotionLevel`: **Full** animates the hold progress ring/fill and control transitions; **Reduced** simplifies transitions to fast opacity fades; **Off** snaps state changes immediately.

## Accessibility and keyboard

- **Outcome announcements**: reaching any terminal outcome (`kept`, `paused`, `discounted`, or `canceled`) updates a `BlockAnnouncer` (`role="status"`, `aria-live="polite"`) with the outcome title.
- **Deliberate hold confirmation**: Step 3 uses `HoldToConfirm`, requiring sustained pointer press or holding `Space` / `Enter` on the focused button rather than a single accidental tap.
- **Keyboard flow**: `Tab` / `Shift+Tab` moves through `"Keep my plan"`, the `RadioGroup` / step actions, `"Back"`, and `"Continue"` / `"Hold to cancel subscription"`; `ArrowUp` / `ArrowDown` moves between cancellation reasons inside `RadioGroup`.

## API reference

Public properties on `CancelFlow` (inherits `AwAUI.UI.Component`):

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `PlanName` | `string` | `"Pro Workspace"` | Subscription plan name shown in the header title and kept-plan outcome message. |
| `RenewalDate` | `string` | `"Jun 1, 2026"` | End-of-cycle date shown in the impact summary, confirmation prompt, and outcome description. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root shell. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## Related

- [Billing overview](/arc/billing-overview): Plan summary, card management, and invoice table from which cancellation flows typically launch.
- [Hold to confirm](/arc/hold-to-confirm): Press-and-hold confirmation primitive used on the final cancellation step.
- [Confirm morph](/arc/confirm-morph): Lightweight inline confirmation button for single destructive actions.
- [Usage billing](/arc/usage-billing): Metered billing cycle summary, daily spend chart, and spending cap editor.
- [Onboarding survey](/arc/onboarding-survey): Multi-step single/multi-choice and text questionnaire block.

## Source

- `src/AwA.Arc.Blocks.App/Blocks/Settings/CancelFlow.cs`
- NuGet package: `AwAUI.Arc.Blocks.App`
