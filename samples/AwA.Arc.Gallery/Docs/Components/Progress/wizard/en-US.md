---
title: "Wizard"
summary: "Multi-step workflow orchestrator wrapping Stepper with sync/async validation, cancellable submission, skippable or locked steps, and a ChineseCurrencyFormatter helper."
---

<Demo name="Multi-step workflow wizard" />

## When to use

`Wizard` orchestrates a full multi-step flow by wrapping [Stepper](/arc/stepper) with step content hosting, synchronous and cancellable asynchronous per-step validation, step locking and optional skipping, `Back` / `Skip` / `Next` / `Finish` / `Cancel` footer actions, and an async submission lifecycle (`WizardState`: `Idle`, `Validating`, `Submitting`, `Error`, `Completed`).

- **Workspace and tenant provisioning**: guide admins through organization profile, optional integration setup (`CanSkip = true`), and final confirmation with `OnFinishAsync` provisioning.
- **Form flows requiring server-side validation**: attach `ValidateAsync` (`Func<CancellationToken, Task<string?>>`) to check domain availability or tax IDs before advancing; moving backward or clicking `Cancel operation` aborts the active `CancellationTokenSource` cleanly.
- **Guarded compliance and approval sequences**: mark future steps with `IsLocked = true` and keep `Linear = true` so users cannot skip ahead until prior steps pass validation.
- **Controlled or imperative navigation**: bind `ActiveIndex` and `ActiveIndexChanged` for external state sync, or call `NextAsync()`, `Back()`, `Skip()`, `GoToAsync(index)`, `FinishAsync()`, and `CancelPendingOperation()` directly from code.

## When not to use

- **Display-only progress rail without footer orchestration**: use [Stepper](/arc/stepper) directly when your page already manages its own form container and navigation buttons.
- **Non-linear setup checklists**: use [Onboarding checklist](/arc/onboarding-checklist) when users can complete setup items in any order and dismiss or collapse the card.
- **Single-page multi-section forms**: use [Form](/arc/form) or [Multi-step form](/arc/multi-step-form) / [Tabs](/arc/tabs) when users should edit all sections freely without gated step transitions.
- **Data-import mapping pipelines**: use [Import wizard](/arc/import-wizard) when you want a pre-built file upload, column mapping, and row validation experience.

## Usage

Install `AwAUI.Arc` and register Arc theme tokens and controls once during application startup:

```bash
dotnet add package AwAUI.Arc
```

```csharp
ArcTheme.Register();
AwA.Arc.ArcControls.Register();
// On your UIRoot mount:
ArcTheme.Attach(root);
```

### Declarative `.awaui` usage

```xml
@using AwA.Arc

<Wizard Steps="@_steps"
        Vertical="false"
        Linear="true"
        OnFinishAsync="SubmitWorkspaceAsync"
        CompletedContent="@_doneView"
        Class="w-full max-w-2xl" />
```

### Programmatic C# usage

```csharp
using System.Threading;
using System.Threading.Tasks;
using AwA.Arc;
using AwAUI.UI;

var wizard = new Wizard
{
    Class = "w-full max-w-2xl",
    Steps =
    [
        new("account", "Account", () => new Text("Enter organization details"))
        {
            Description = "Basic profile",
            Validate = () => string.IsNullOrWhiteSpace(orgName) ? "Organization name is required." : null,
        },
        new("options", "Options", () => new Text("Configure optional notifications"))
        {
            Description = "Skippable",
            CanSkip = true,
        },
        new("review", "Review", () => new Text("Confirm settings and launch"))
        {
            Description = "Confirm",
        },
    ],
    OnFinishAsync = async ct =>
    {
        await ProvisionWorkspaceAsync(ct);
        return new WizardSubmitResult(true);
    },
    CompletedContent = new Text("All steps completed successfully."),
};
```

### ChineseCurrencyFormatter helper

Alongside `Wizard`, `AwA.Arc` provides `ChineseCurrencyFormatter`, a zero-reflection RMB uppercase currency converter (`零壹贰叁肆伍陆柒捌玖` / `拾佰仟万亿` / `元角分整` / `负`) designed for financial workflows alongside [Money input](/arc/money-input) and [Record editor](/arc/record-editor). Amounts rounding to zero always return `"零元整"` (never `"负零元整"`).

<Demo name="ChineseCurrencyFormatter helper" />

```csharp
using AwA.Arc;

string standard = ChineseCurrencyFormatter.Format(1234.56m);
// -> "壹仟贰佰叁拾肆元伍角陆分"

string prefixed = ChineseCurrencyFormatter.Format(-123.45m, includeCurrencyPrefix: true);
// -> "人民币负壹佰贰拾叁元肆角伍分"
```

### Anatomy and lifecycle states

1. **Optional header (`arc-wizard-header`)**: rendered above the stepper when `Header` is set.
2. **Stepper & step body (`arc-wizard-body`)**: arranges the wrapped `Stepper` above the active step panel (`arc-wizard-panel`) by default, or side-by-side (`md:flex-row`) when `Vertical="true"`.
3. **Inline validation error (`arc-wizard-error`)**: renders a `role="alert"` danger banner inside the panel whenever `Validate`, `ValidateAsync`, or `OnFinishAsync` returns an error message or throws.
4. **Busy status indicator (`arc-wizard-busy`)**: displays an `ArcSpinner` and `ValidatingLabel` (`"Validating..."`) or `SubmittingLabel` (`"Submitting..."`) with `aria-live="polite"` and `aria-busy="true"` while async tasks run.
5. **Footer action bar (`arc-wizard-footer`)**: hosts optional `FooterExtra`, `Cancel` / `Cancel operation` (ghost), `Back` (secondary), conditional `Skip` (ghost when `ShowSkipButton && currentStep.CanSkip`), and `Next` / `Finish` (primary).
6. **Completion view (`arc-wizard-completed`)**: once `OnFinishAsync` succeeds (or `OnFinish` runs when `OnFinishAsync` is `null`), `CurrentState` becomes `WizardState.Completed` and renders `CompletedContent` without the footer bar.

### Composition and design tokens

`Wizard` accepts `Class` and `Rest` (`[CaptureUnmatchedAttributes]`) on its `role="region"` card (`rounded-surface border border-border bg-surface p-5`) and references `--arc-control-md`, `--arc-foreground`, `--arc-background`, `--arc-surface`, `--arc-surface-muted`, `--arc-border`, `--arc-border-subtle`, `--arc-danger`, `--arc-danger-subtle`, `--arc-secondary`, and `--arc-focus-ring`.

### Best practices

- **Use `CancellationToken` inside `ValidateAsync` and `OnFinishAsync`**: clicking `Back`, `Skip`, `Cancel`, or unmounting the component immediately cancels any in-flight `CancellationTokenSource` so stale async results never mutate the next step.
- **Give every `WizardStep` a stable `Id`**: step visitation, locked/skipped statuses, and keyed panels (`wizard-step-{Id}`) rely on `WizardStep.Id`.
- **Use `OnEnter` and `OnLeave` for draft syncing**: persist or reset transient step state when navigating between steps without coupling UI validation to external side effects.

## Motion

- **Wrapped Stepper transitions**: step indicator badges (`ArcBlurSwap`), completion checkmarks (`ArcStrokeDraw`), and horizontal/vertical connector bars animate smoothly through the embedded `Stepper` according to `ArcThemeManager.MotionLevel`.
- **Busy spinner & button feedback**: during `WizardState.Validating` and `WizardState.Submitting`, `ArcSpinner` indicates async work while `Next`/`Finish` buttons enter disabled busy state.

## Accessibility and keyboard

- **Region and busy state**: the root container exposes `role="region"`, `aria-label` (from `AriaLabel`, default `"Wizard"`), `data-state`, `data-orientation`, and `aria-busy="true"` while validating or submitting.
- **Error and polite announcements**: validation and submission failures render in a `role="alert"` banner; step transitions, skip events, cancellations, and async busy states update a visually hidden `role="status"` `aria-live="polite"` live region (`arc-wizard-live`).
- **Keyboard navigation**: all enabled step indicators (when `AllowStepClick="true"` and unlocked) and footer action buttons (`Cancel`, `Back`, `Skip`, `Next`/`Finish`) are standard `<button type="button">` controls navigable via `Tab` / `Shift+Tab` and activated with `Enter` or `Space`.

## API reference

Public properties, read-only state, and callbacks on `Wizard`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Steps` | `IReadOnlyList<WizardStep>` | `[]` | Ordered step definitions with content factory, validators, and skip/lock flags. |
| `ActiveIndex` | `int?` | `null` | Controlled zero-based active step index. |
| `DefaultActiveIndex` | `int` | `0` | Initial active step index when uncontrolled. |
| `Vertical` | `bool` | `false` | Lays out the wrapped `Stepper` and step panel side-by-side on medium+ viewports. |
| `AllowStepClick` | `bool` | `true` | Allows clicking unlocked/reachable steps in the `Stepper` to navigate directly. |
| `Linear` | `bool` | `true` | Prevents jumping forward via step clicks to unvisited steps until prior steps complete or skip. |
| `ShowCancelButton` | `bool` | `true` | Shows the `Cancel` (or `Cancel operation` while busy) button in the footer. |
| `ShowSkipButton` | `bool` | `true` | Shows the `Skip` button whenever the active step has `CanSkip = true`. |
| `Header` | `Node?` | `null` | Optional header node rendered above the stepper. |
| `FooterExtra` | `Node?` | `null` | Optional extra node rendered on the left side of the footer bar. |
| `CompletedContent` | `Node?` | `null` | Optional view displayed once final submission succeeds (`WizardState.Completed`). |
| `AriaLabel` | `string` | `"Wizard"` | Accessible `aria-label` on the wizard `region`. |
| `BackLabel` | `string` | `"Back"` | Label for the Back button. |
| `NextLabel` | `string` | `"Next"` | Label for the Next button. |
| `SkipLabel` | `string` | `"Skip"` | Label for the Skip button. |
| `FinishLabel` | `string` | `"Finish"` | Label for the Finish button on the final unlocked step. |
| `CancelLabel` | `string` | `"Cancel"` | Label for the Cancel button while idle. |
| `CancelOperationLabel` | `string` | `"Cancel operation"` | Label for the Cancel button while validating or submitting. |
| `ValidatingLabel` | `string` | `"Validating..."` | Status text shown during async step validation. |
| `SubmittingLabel` | `string` | `"Submitting..."` | Status text shown during `OnFinishAsync`. |
| `ActiveIndexChanged` | `Action<int>?` | `null` | Callback invoked when the active step index changes. |
| `OnFinishAsync` | `Func<CancellationToken, Task<WizardSubmitResult>>?` | `null` | Final async submission handler invoked after validating the last step. |
| `OnFinish` | `Action?` | `null` | Sync callback invoked after finishing successfully. |
| `OnCancel` | `Action?` | `null` | Callback invoked when `Cancel` is pressed while idle (after cancelling pending work). |
| `OnStepChanged` | `Action<int, int>?` | `null` | Invoked with `(previousIndex, nextIndex)` whenever the active step changes. |
| `OnStepSkipped` | `Action<int>?` | `null` | Invoked with the skipped step index when the user skips an optional step. |
| `OnReady` | `Action<Wizard>?` | `null` | Lifecycle callback invoked once the wizard mounts. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc classes merged onto the root container. |
| `Rest` | `AttributeDictionary?` | `null` | Unmatched attributes forwarded to the rendered root element. |
| `CurrentState` | `WizardState` | `Idle` | Read-only lifecycle state: `Idle`, `Validating`, `Submitting`, `Error`, or `Completed`. |
| `CurrentIndex` | `int` | `0` | Read-only clamped active step index. |
| `CurrentError` | `string?` | `null` | Read-only current validation or submission error message, if any. |

## Supporting types

### `WizardState` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Idle` | `0` | Waiting for user input or navigation with no async task in flight. |
| `Validating` | `1` | Executing `WizardStep.ValidateAsync` before advancing to a target step. |
| `Submitting` | `2` | Executing `Wizard.OnFinishAsync` on the final step. |
| `Error` | `3` | A step validator or submission returned an error message or threw an exception. |
| `Completed` | `4` | Final submission succeeded and `CompletedContent` (if set) is displayed. |

### `WizardStep` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Required non-whitespace identifier for tracking visitation, status, and panel keys. |
| `Title` | `string` | `—` | Display heading shown in the embedded `Stepper`. |
| `Description` | `string?` | `null` | Optional subtitle shown beneath `Title` in the `Stepper`. |
| `Icon` | `Node?` | `null` | Optional custom icon node forwarded to `StepItem.Icon`. |
| `HasWarning` | `bool` | `false` | Displays a warning indicator on the step until resolved or overridden. |
| `CanSkip` | `bool` | `false` | Permits skipping the step via the `Skip` button without running validation. |
| `IsLocked` | `bool` | `false` | Blocks entering or jumping to this step until unlocked. |
| `Content` | `Func<Node>` | `—` | Render factory returning the step body UI. |
| `Validate` | `Func<string?>?` | `null` | Optional synchronous validator returning an error message or `null` when valid. |
| `ValidateAsync` | `Func<CancellationToken, Task<string?>>?` | `null` | Optional asynchronous validator returning an error message or `null` when valid. |
| `OnEnter` | `Action?` | `null` | Callback invoked when entering the step. |
| `OnLeave` | `Action?` | `null` | Callback invoked when leaving the step. |

### `WizardSubmitResult` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Success` | `bool` | `false` | Indicates whether final submission succeeded (`true`) or failed (`false`). |
| `ErrorMessage` | `string?` | `null` | Optional failure message displayed in the step error alert when `Success` is `false`. |

## Related

- [Stepper](/arc/stepper): Underlying horizontal or vertical step indicator wrapped by `Wizard`.
- [Onboarding checklist](/arc/onboarding-checklist): Collapsible non-linear setup checklist with `ProgressRing` and async step actions.
- [Multi-step form](/arc/multi-step-form): Pre-composed multi-step form pattern block.
- [Import wizard](/arc/import-wizard): Dedicated multi-step file upload and column-mapping block.
- [Money input](/arc/money-input): Currency input that pairs with `ChineseCurrencyFormatter` for financial amounts.

## Source

- `src/AwA.Arc.Primitives/Progress/Wizard.cs`
- `src/AwA.Arc.Primitives/SpecialInputs/ChineseCurrencyFormatter.cs`
- NuGet package: `AwAUI.Arc`
