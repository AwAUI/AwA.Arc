---
title: "Stepper"
summary: "Horizontal or vertical multi-step workflow indicator with completed, active and error states."
---

<Demo name="Checkout" />

## When to use

`Stepper` — Horizontal or vertical multi-step workflow indicator with completed, active and error states.

- Use when you need horizontal or vertical multi-step workflow indicator with completed, active and error states.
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

### Declarative `.awaui` usage

```xml
@using AwA.Arc

<Stepper ActiveIndex="@_step.Value"
         OnStepClick="idx => _step.Value = idx"
         Steps="@steps" />

@code {
    readonly State<int> _step = new(1);
    IReadOnlyList<StepItem> steps =>
    [
        new StepItem("Account", "Workspace details"),
        new StepItem("Tokens", "Accent & density"),
        new StepItem("Review", "Verify settings"),
        new StepItem("Launch", "Go live"),
    ];
}
```

## Examples

### Vertical with Error

Set Vertical = true for narrow sidebars and override any StepItem.Status to highlight a failure.

<Demo name="Vertical with Error" />

## Anatomy and states

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-on`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`, `--arc-surface-muted`, `--arc-surface-raised`

## Motion

- Honors `ArcThemeManager.MotionLevel`: **Full** plays spring/transition motion, **Reduced** falls back to short crossfades without spatial movement, and **Off** snaps immediately.

## Accessibility and keyboard

- **ARIA attributes**: `aria-current`, `aria-disabled`, `aria-hidden`.
- Provide a descriptive `aria-label` (via `Rest` or `Attributes`) whenever a trigger uses an icon without visible text.

## API reference

Public properties and callbacks on `Stepper`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `ActiveIndex` | `int` | `0` | Zero-based index of the current active step. |
| `Vertical` | `bool` | `false` | Switches layout from horizontal top rail to vertical timeline rail. |
| `Steps` | `IReadOnlyList<StepItem>?` | `null` | Ordered sequence of StepItem(Title, Description, Status). |
| `OnStepClick` | `Action<int>?` | `null` | Makes step items interactive buttons and reports clicked indices. |
| `Class` | `string?` | `null` | Additional Tailwind classes merged onto the root container. |

## Supporting types

### `StepItem` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Title` | `string` | `—` | Display title shown in the UI. |
| `Description` | `string?` | `—` | Human-readable descriptive text. |
| `Status` | `StepStatus?` | `—` | Structured data supplied by the consuming application. |
| `Icon` | `Node?` | `—` | Optional custom icon node rendered inside the step indicator circle. |
| `IsDisabled` | `bool` | `—` | When true, prevents clicking this step even when OnStepClick is set. |

### `StepStatus` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Pending` | `0` |  |
| `Active` | `1` |  |
| `Completed` | `2` |  |
| `Warning` | `3` |  |
| `Skipped` | `4` |  |
| `Error` | `5` |  |

## Related

- [Progress](/arc/progress): Determinate and indeterminate linear progress track with semantic tone colors.
- [Progress ring](/arc/progress-ring): Circular progress indicator with spring sweep and indeterminate spinner mode.
- [Skeleton](/arc/skeleton): Shimmering loading placeholders in rectangle, circle and multi-line text shapes.
- [Wizard](/arc/wizard): Multi-step workflow orchestrator with sync/async validation, step skipping/locking, async submit lifecycle, and ChineseCurrencyFormatter helper.
- [Onboarding checklist](/arc/onboarding-checklist): Collapsible onboarding progress card with ProgressRing and interactive steps.

## Source

- `src/AwA.Arc.Primitives/Progress/Stepper.cs`
- NuGet package: `AwAUI.Arc`
