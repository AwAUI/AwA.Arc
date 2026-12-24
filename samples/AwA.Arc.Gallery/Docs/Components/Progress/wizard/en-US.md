---
title: "Wizard"
summary: "Multi-step workflow orchestrator with sync/async validation, step skipping/locking, async submit lifecycle, and ChineseCurrencyFormatter helper."
---

<Demo name="Multi-step workflow wizard" />

## When to use

`Wizard` — Multi-step workflow orchestrator with sync/async validation, step skipping/locking, async submit lifecycle, and ChineseCurrencyFormatter helper.

- Use when you need multi-step workflow orchestrator with sync/async validation, step skipping/locking, async submit lifecycle, and ChineseCurrencyFormatter helper.
- **Short and long-running jobs**: communicate upload, import, build, or sync status with deterministic or indeterminate progress.
- **Multi-step workflows**: guide users through onboarding, checkout, or setup sequences with clear completion checkpoints.
- **Quotas and loading placeholders**: show plan usage thresholds or preserve layout geometry with skeletons while data loads.

## When not to use

- Do not choose this only for visual novelty when a simpler sibling primitive or block satisfies the same user intent.

## Usage

Install `AwAUI.Arc` and make sure Arc theme tokens and controls are registered once during application startup:

```bash
dotnet add package AwAUI.Arc
```

```csharp
ArcTheme.Register();
AwA.Arc.ArcControls.Register();
// On your UIRoot mount:
ArcTheme.Attach(root);
```

## Examples

### ChineseCurrencyFormatter helper

Zero-reflection RMB uppercase currency converter used alongside RecordEditor totals and MoneyInput.

<Demo name="ChineseCurrencyFormatter helper" />

## Anatomy and states

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-md`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Accessibility and keyboard

- **Semantic roles**: `status`.
- **ARIA attributes**: `aria-busy`, `aria-label`, `aria-live`.
- Provide a descriptive `aria-label` (via `Rest` or `Attributes`) whenever a trigger uses an icon without visible text.

## API reference

Public properties and callbacks on `Wizard`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `ActiveIndex` | `int?` | `null` | Controlled active step index. |
| `AllowStepClick` | `bool` | `true` | Allows clicking steps in the Stepper to navigate directly (subject to Linear and IsLocked). |
| `AriaLabel` | `string` | `"Wizard"` | Accessible label for the wizard region. |
| `BackLabel` | `string` | `"Back"` | Text used for the back label. |
| `CancelLabel` | `string` | `"Cancel"` | Text used for the cancel label. |
| `CancelOperationLabel` | `string` | `"Cancel operation"` | Text used for the cancel operation label. |
| `DefaultActiveIndex` | `int` | `0` | Initial step index when uncontrolled. |
| `FinishLabel` | `string` | `"Finish"` | Text used for the finish label. |
| `Linear` | `bool` | `true` | When true, prevents jumping forward via step clicks to unvisited steps. |
| `NextLabel` | `string` | `"Next"` | Text used for the next label. |
| `ShowCancelButton` | `bool` | `true` | Shows the Cancel button in the action bar (default true). |
| `ShowSkipButton` | `bool` | `true` | When true, shows the Skip button whenever the current step allows skipping. |
| `SkipLabel` | `string` | `"Skip"` | Text used for the skip label. |
| `SubmittingLabel` | `string` | `"Submitting..."` | Text used for the submitting label. |
| `ValidatingLabel` | `string` | `"Validating..."` | Text used for the validating label. |
| `Vertical` | `bool` | `false` | Lays out the wrapped Stepper and step panel side-by-side when true. |
| `Steps` | `IReadOnlyList<WizardStep>` | `[]` | Ordered step definitions with content factory, validation, and skip/lock flags. |
| `CompletedContent` | `Node?` | `null` | Optional completion view shown after OnFinishAsync succeeds. |
| `FooterExtra` | `Node?` | `null` | Optional extra node rendered on the left side of the footer bar. |
| `Header` | `Node?` | `null` | Optional header content rendered above the stepper. |
| `ActiveIndexChanged` | `Action<int>?` | `null` | Callback invoked when the active step index changes. |
| `OnCancel` | `Action?` | `null` | Optional callback invoked when Cancel is pressed (after aborting any in-flight operation). |
| `OnFinish` | `Action?` | `null` | Optional sync callback invoked after finishing successfully. |
| `OnFinishAsync` | `Func<CancellationToken, Task<WizardSubmitResult>>?` | `null` | Final async submission handler. |
| `OnReady` | `Action<Wizard>?` | `null` | Optional callback invoked once mounted and ready. |
| `OnStepChanged` | `Action<int, int>?` | `null` | Optional callback invoked with (previousIndex, nextIndex) whenever the step changes. |
| `OnStepSkipped` | `Action<int>?` | `null` | Raised when the user skips an optional step. |
| `Class` | `string?` | `null` | Additional Tailwind classes merged onto the root container. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `CurrentError` | `string?` | `not extracted` | Read-only current error state exposed by the component. |
| `CurrentIndex` | `int` | `not extracted` | Read-only current index state exposed by the component. |
| `CurrentState` | `WizardState` | `Idle` | Idle, Validating, Submitting, Error, or Completed. |

## Supporting types

### `WizardState` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Idle` | `0` |  |
| `Validating` | `1` |  |
| `Submitting` | `2` |  |
| `Error` | `3` |  |
| `Completed` | `4` |  |

### `WizardStep` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Stable identifier for the step. |
| `Title` | `string` | `—` | Step display title. |
| `Description` | `string?` | `—` | Optional subtitle shown below the title in Stepper. |
| `Icon` | `Node?` | `—` | Optional custom icon node passed to Icon. |
| `HasWarning` | `bool` | `—` | When true, displays a warning indicator until resolved or overridden. |
| `CanSkip` | `bool` | `—` | Allows skipping this step without running validation. |
| `IsLocked` | `bool` | `—` | When true, prevents entering or jumping to this step until unlocked. |
| `Content` | `Func<Node>` | `—` | Render factory for the step body content. |
| `Validate` | `Func<string>?` | `—` | Optional synchronous validator returning an error message, or null when valid. |
| `ValidateAsync` | `Func<CancellationToken, Task<string>>?` | `—` | Optional asynchronous validator returning an error message, or null when valid. |
| `OnEnter` | `Action?` | `—` | Optional callback invoked when entering the step. |
| `OnLeave` | `Action?` | `—` | Optional callback invoked when leaving the step. |

### `WizardSubmitResult` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Success` | `bool` | `—` | Boolean state or feature flag supplied by the consuming application. |
| `ErrorMessage` | `string?` | `—` | Text data supplied by the consuming application. |

## Related

- [Progress](/arc/progress): Determinate and indeterminate linear progress track with semantic tone colors.
- [Progress ring](/arc/progress-ring): Circular progress indicator with spring sweep and indeterminate spinner mode.
- [Skeleton](/arc/skeleton): Shimmering loading placeholders in rectangle, circle and multi-line text shapes.
- [Stepper](/arc/stepper): Horizontal or vertical multi-step workflow indicator with completed, active and error states.
- [Onboarding checklist](/arc/onboarding-checklist): Collapsible onboarding progress card with ProgressRing and interactive steps.

## Source

- `src/AwA.Arc.Primitives/Progress/Wizard.cs`
- NuGet package: `AwAUI.Arc`
