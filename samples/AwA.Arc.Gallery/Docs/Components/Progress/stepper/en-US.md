---
title: "Stepper"
summary: "Horizontal or vertical multi-step workflow indicator with animated connectors, custom icons, and per-step status overrides."
---

<Demo name="Checkout" />

## When to use

`Stepper` visualizes a fixed sequence of steps and highlights the user's current position alongside completed, warning, skipped, or failed stages. Place it above a multi-step checkout, along the rail of a release pipeline, or inside a sidebar drawer while your page or [Wizard](/arc/wizard) orchestrator manages form fields and transition rules.

- **E-commerce and subscription checkouts**: show `Account`, `Tokens`/`Shipping`, `Review`, and `Launch`, allowing users to jump back to completed stages when `OnStepClick` is wired.
- **Release pipelines and CI/CD checklists**: render a vertical rail (`Vertical="true"`) in a narrow sidebar and set `StepStatus.Error` or `StepStatus.Warning` on individual steps when signing or verification fails.
- **Identity verification and compliance flows**: communicate strict sequential order with animated checkmarks (`ArcStrokeDraw`) on completed nodes and `aria-current="step"` on the active stage.
- **Custom step iconography**: supply `StepItem.Icon` when domain icons clarify stages better than step numbers.

## When not to use

- **Full form orchestration with validation and async submission**: use [Wizard](/arc/wizard), which wraps `Stepper` and manages `Next`/`Back`/`Skip`/`Finish` actions, cancellation, and error banners automatically.
- **Flexible non-linear setup tasks**: use [Onboarding checklist](/arc/onboarding-checklist) when users can complete setup items in any order.
- **Free navigation between peer views**: use [Tabs](/arc/tabs) when sections have no sequential order.
- **Continuous task completion percentage**: use [Progress](/arc/progress) for uploads or row imports measured as a single ratio.
- **Chronological audit logs or event feeds**: use [Timeline](/arc/timeline) to record past events over time rather than active workflow progress.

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

<Stepper ActiveIndex="@_step.Value"
         OnStepClick="idx => _step.Value = idx"
         Steps="@_steps" />

@code {
    readonly State<int> _step = new(1);
    IReadOnlyList<StepItem> _steps =>
    [
        new StepItem("Account", "Workspace details"),
        new StepItem("Tokens", "Accent & density"),
        new StepItem("Review", "Verify settings"),
        new StepItem("Launch", "Go live"),
    ];
}
```

### Programmatic C# usage

```csharp
using AwA.Arc;

var pipeline = new Stepper
{
    Vertical = true,
    ActiveIndex = 2,
    Class = "max-w-sm",
    Steps =
    [
        new StepItem("Compile binaries", "Completed in 4.2s"),
        new StepItem("Run unit tests", "184 passed, 0 failed"),
        new StepItem("Sign release bundle", "Certificate expired — renewal required", StepStatus.Error),
        new StepItem("Publish artifacts", "Waiting on signing step") { IsDisabled = true },
    ],
};
```

### Vertical with Error

Set `Vertical="true"` to switch from the horizontal top rail (`data-orientation="horizontal"`) to a vertical timeline rail (`data-orientation="vertical"`). Override `StepItem.Status` on any individual step (such as `StepStatus.Error` or `StepStatus.Warning`) to highlight failures independently of `ActiveIndex`.

<Demo name="Vertical with Error" />

### Anatomy and status resolution

1. **Step indicator (`arc-step-indicator`)**: a `32 px` (`size-8`) circular badge wrapped in `ArcBlurSwap` (`ArcSwapMode.Pop`) that displays `StepItem.Icon` when provided, or automatically renders an animated `ArcStrokeDraw` checkmark (`Completed`), warning triangle (`Warning`), skip arrow (`Skipped`), X mark (`Error`), or `tabular-nums` step number (`Pending`/`Active`).
2. **Connector track (`arc-stepper-connector`)**: a `2 px` horizontal (`h-0.5 flex-1`) or vertical (`w-0.5 flex-1`) track between consecutive steps whose inner `arc-stepper-connector-fill` scales smoothly (`scaleX(1)` / `scaleY(1)`) when the preceding step is `Completed`.
3. **Title and description**: `StepItem.Title` adapts typography and color per `StepStatus` (including `line-through` on `Skipped` and `text-danger` on `Error`), paired with optional muted `Description` copy.
4. **Automatic vs. explicit status**: when `StepItem.Status` is `null`, indices below `ActiveIndex` resolve to `Completed`, `ActiveIndex` resolves to `Active`, and higher indices resolve to `Pending`.

### Composition and design tokens

`Stepper` accepts `Class` on the root `role="list"` element and references `--arc-accent`, `--arc-accent-foreground`, `--arc-accent-subtle`, `--arc-warning`, `--arc-warning-subtle`, `--arc-danger`, `--arc-border`, `--arc-border-strong`, `--arc-surface`, `--arc-surface-muted`, `--arc-foreground`, `--arc-secondary`, `--arc-muted`, and `--arc-focus-ring`.

### Best practices

- **Keep step titles concise**: use one to two words (such as `"Account"`, `"Billing"`, `"Review"`) and place longer hints inside `StepItem.Description` so horizontal steps stay aligned.
- **Disable unreachable or locked steps**: set `IsDisabled = true` on `StepItem` when `OnStepClick` is enabled but future steps must not be jumped to yet.
- **Surface errors at the failing step**: assign `StepStatus.Error` and update `Description` with the actionable fix right where the user needs to act.

## Motion

- **Connector fill**: each connector bar animates `transform` (`scaleX` horizontally, `scaleY` vertically) over `717 ms` with `--ease-arc-smooth` when the preceding step becomes `Completed`.
- **Indicator swap & stroke draw**: badge transitions use `467 ms` `--ease-arc-snappy`, `ArcBlurSwap` (`ArcSwapMode.Pop`) smoothly transitions glyph changes, and `Completed` steps draw their checkmark stroke via `ArcStrokeDraw` (`ArcSpring.Snappy`).
- **Press feedback**: interactive step buttons (`OnStepClick != null`) apply `arc-press-97` on pointer press and honor global `ArcThemeManager.MotionLevel`.

## Accessibility and keyboard

- **List and step semantics**: the root container uses `role="list"` (`data-slot="arc-stepper"`) and each step renders with `role="listitem"`, `data-status`, `aria-current="step"` on `StepStatus.Active`, and `aria-disabled="true"` when `StepItem.IsDisabled` is true.
- **Decorative connectors**: connector tracks between steps carry `aria-hidden="true"` so screen readers announce only meaningful step items.
- **Keyboard interaction**: when `OnStepClick` is non-null, non-disabled steps render as `<button type="button">` elements reachable via `Tab` / `Shift+Tab` and activated with `Enter` or `Space`, showing `focus-visible:ring-2 focus-visible:ring-focus-ring`. Read-only steppers (`OnStepClick == null`) render non-focusable `div` items.

## API reference

Public properties on `Stepper`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Steps` | `IReadOnlyList<StepItem>?` | `null` | Ordered sequence of step items to display. |
| `ActiveIndex` | `int` | `0` | Zero-based index of the active step used when `StepItem.Status` is `null`. |
| `OnStepClick` | `Action<int>?` | `null` | Optional callback receiving the clicked step index; turns enabled steps into interactive buttons. |
| `Vertical` | `bool` | `false` | Switches layout from a horizontal top rail to a vertical left-aligned timeline rail. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc classes merged onto the root container. |

## Supporting types

### `StepItem` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Title` | `string` | `—` | Primary step heading displayed beside the indicator. |
| `Description` | `string?` | `null` | Optional secondary description or error explanation beneath `Title`. |
| `Status` | `StepStatus?` | `null` | Explicit `StepStatus` override; when `null`, status is inferred from `ActiveIndex`. |
| `Icon` | `Node?` | `null` | Optional custom icon node rendered inside the circular indicator badge. |
| `IsDisabled` | `bool` | `false` | Disables interaction (`disabled`, `aria-disabled="true"`, reduced opacity) even when `OnStepClick` is provided. |

### `StepStatus` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Pending` | `0` | Upcoming step not yet started; shows step number in muted surface styling. |
| `Active` | `1` | Current step in progress; highlighted with accent border, subtle ring, and `aria-current="step"`. |
| `Completed` | `2` | Finished step; displays accent fill, animated checkmark, and completed connector. |
| `Warning` | `3` | Step requiring attention; renders warning-subtle background with alert triangle icon. |
| `Skipped` | `4` | Optional step bypassed by the user; shows dashed muted border, skip icon, and strikethrough title. |
| `Error` | `5` | Failed step; displays danger fill, X icon, and danger-colored title. |

## Related

- [Wizard](/arc/wizard): Full multi-step orchestrator built around `Stepper` with validation, locking, and async submission.
- [Onboarding checklist](/arc/onboarding-checklist): Collapsible setup checklist for non-linear onboarding tasks.
- [Progress](/arc/progress): Linear bar for continuous completion percentages.
- [Timeline](/arc/timeline): Chronological feed of past events and activity items.
- [Tabs](/arc/tabs): Non-sequential navigation across peer views.

## Source

- `src/AwA.Arc.Primitives/Progress/Stepper.cs`
- NuGet package: `AwAUI.Arc`
