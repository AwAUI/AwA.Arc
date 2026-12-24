---
title: "Onboarding checklist"
summary: "Collapsible onboarding progress card with ProgressRing and interactive steps."
---

<Demo name="Interactive workspace setup guide" />

## When to use

`OnboardingChecklist` — Collapsible onboarding progress card with ProgressRing and interactive steps.

- Use when you need collapsible onboarding progress card with ProgressRing and interactive steps.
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

### Async step actions & inline error recovery

Steps with AsyncAction run asynchronously with a pending indicator, automatically check off on success, and surface inline errors with one-click retry on failure.

<Demo name="Async step actions & inline error recovery" />

### Dismissible & compact bar

Users can hide the body into a compact header bar or dismiss the checklist once they are ready.

<Demo name="Dismissible & compact bar" />

## Anatomy and states

`OnboardingChecklist` renders custom geometry through AwAUI's retained drawing surface (`DrawingSurface` / `PaintSurface`), updating automatically when theme tokens or DPI change.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- Arc onboarding checklist: Pairs a retained DrawingSurface progress ring (spring-swept arc + stroke-drawn completion tick), live count and title swap, interactive step checkboxes with a 720ms settling strikethrough window before folding into a collapsible completed group, auto-advancing expansion to the next unfinished step, async step actions with spinner and inline error recovery, lazy collapsed subtrees, keyboard navigation (`ArrowUp`/`ArrowDown`/`Home`/`End`), responsive narrow mode (≤380px), and zero idle timers or per-frame DOM rebuilds.
- Honors `ArcThemeManager.MotionLevel`: **Full** plays spring/transition motion, **Reduced** falls back to short crossfades without spatial movement, and **Off** snaps immediately.
- Drives time-based animations through AwAUI's `UIClock` so timing stays deterministic across desktop, headless tests, and browser frames.

## Accessibility and keyboard

- Arc onboarding checklist: Pairs a retained DrawingSurface progress ring (spring-swept arc + stroke-drawn completion tick), live count and title swap, interactive step checkboxes with a 720ms settling strikethrough window before folding into a collapsible completed group, auto-advancing expansion to the next unfinished step, async step actions with spinner and inline error recovery, lazy collapsed subtrees, keyboard navigation (`ArrowUp`/`ArrowDown`/`Home`/`End`), responsive narrow mode (≤380px), and zero idle timers or per-frame DOM rebuilds.
- **Semantic roles**: `progressbar`.
- **ARIA attributes**: `aria-description`, `aria-disabled`, `aria-expanded`, `aria-label`, `aria-pressed`, `aria-valuemax`, `aria-valuemin`, `aria-valuenow`, `aria-valuetext`.
- Provide a descriptive `aria-label` (via `Rest` or `Attributes`) whenever a trigger uses an icon without visible text.

### Keyboard interaction

| Key | Action |
| --- | --- |
| `ArrowDown` | Moves focus or selection to the next item, row, or step. |
| `ArrowUp` | Moves focus or selection to the previous item, row, or step. |
| `End` | Jumps to the last item, maximum value, or end of the view. |
| `Home` | Jumps to the first item, minimum value, or start of the view. |

## Responsive and performance notes

- **Responsive**: Arc onboarding checklist: Pairs a retained DrawingSurface progress ring (spring-swept arc + stroke-drawn completion tick), live count and title swap, interactive step checkboxes with a 720ms settling strikethrough window before folding into a collapsible completed group, auto-advancing expansion to the next unfinished step, async step actions with spinner and inline error recovery, lazy collapsed subtrees, keyboard navigation (`ArrowUp`/`ArrowDown`/`Home`/`End`), responsive narrow mode (≤380px), and zero idle timers or per-frame DOM rebuilds.
- **Performance**: Arc onboarding checklist: Pairs a retained DrawingSurface progress ring (spring-swept arc + stroke-drawn completion tick), live count and title swap, interactive step checkboxes with a 720ms settling strikethrough window before folding into a collapsible completed group, auto-advancing expansion to the next unfinished step, async step actions with spinner and inline error recovery, lazy collapsed subtrees, keyboard navigation (`ArrowUp`/`ArrowDown`/`Home`/`End`), responsive narrow mode (≤380px), and zero idle timers or per-frame DOM rebuilds.

## API reference

Public properties and callbacks on `OnboardingChecklist`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `CompletedMessage` | `string` | `"All set! You completed every onboarding step."` | Message shown in the completion banner when all steps are completed. |
| `DefaultCollapsed` | `bool` | `false` | Starts the checklist collapsed when true. |
| `Dismissible` | `bool` | `false` | Shows a dismiss button in the header when true. |
| `DoneTitle` | `string` | `"You’re all set"` | Heading shown once every step is completed (when UseDoneTitle is enabled). |
| `GroupCompleted` | `bool` | `true` | When true (default, matching `AwA.Arc`), settled completed steps fold into a collapsible `N completed` disclosure row so open steps stay focused. |
| `IsHidden` | `bool?` | `null` | Controlled hidden/collapsed state (matches `AwA.Arc` `IsHidden`). Overrides internal collapse state when non-null. |
| `MotionLevel` | `ArcMotionLevel?` | `null` | Optional motion level override. |
| `SettleDelayMs` | `int` | `720` | Delay in milliseconds a checked step stays visible (struck through) before folding into the completed row. Defaults to 720ms (matching `AwA.Arc`). Set to 0 to settle immediately. |
| `Strings` | `OnboardingChecklistStrings` | `Default` | Localizable visible and screen-reader labels and format strings. |
| `Subtitle` | `string?` | `null` | Optional subtitle shown beneath the title. When null, displays the live completion counter. |
| `Title` | `string` | `"Get started"` | Heading shown while steps remain. |
| `UseDoneTitle` | `bool` | `true` | When true, swaps the header title to DoneTitle once all steps are complete. |
| `CompletedIds` | `IReadOnlyCollection<string>?` | `null` | Controlled set of completed step IDs. When null, completion state is managed internally. |
| `Steps` | `IReadOnlyList<OnboardingStep>` | `[]` | Ordered onboarding steps with optional Description, ActionLabel, EstimatedTime, OnAction, and AsyncAction. |
| `CompletedChanged` | `Action<IReadOnlyList<string>>?` | `null` | Invoked with the ordered list of completed step IDs whenever completion changes through user interaction. |
| `HiddenChanged` | `Action<bool>?` | `null` | Raised when a user toggles visibility of the checklist body. |
| `OnDismiss` | `Action?` | `null` | Invoked when the user dismisses the checklist. |
| `OnReady` | `Action<OnboardingChecklist>?` | `null` | Optional lifecycle hook invoked once the checklist is mounted. |
| `StepAction` | `Action<OnboardingStep>?` | `null` | Invoked when a step's inline CTA button is clicked. |
| `StepToggled` | `Action<string, bool>?` | `null` | Invoked when any step's completion state is toggled. |
| `Class` | `string?` | `null` | Additional Tailwind classes merged onto the root card. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `CompletedStepIds` | `IReadOnlyList<string>` | `not extracted` | Read-only completed step ids state exposed by the component. |
| `ExpandedStepId` | `string?` | `not extracted` | Read-only expanded step id state exposed by the component. |
| `IsComplete` | `bool` | `not extracted` | Read-only is complete state exposed by the component. |
| `IsCompletedGroupOpen` | `bool` | `not extracted` | Read-only is completed group open state exposed by the component. |
| `StatusMessage` | `string` | `not extracted` | Read-only status message state exposed by the component. |

## Supporting types

### `ArcMotionLevel` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Full` | `0` | Full spring physics and transitions. |
| `Reduced` | `1` | Reduced motion: quick fades, no scale/stretch springs. |
| `Off` | `2` |  |

### `OnboardingChecklistStrings` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Show` | `string` | `—` | Label of the button that shows a hidden checklist. |
| `Hide` | `string` | `—` | Label of the button that hides the checklist. |
| `ShowChecklist` | `string` | `—` | Accessible name of the show button. |
| `HideChecklist` | `string` | `—` | Accessible name of the hide button. |
| `CountFormat` | `string` | `—` | Text after the rolling count under the title; {0} is total steps. |
| `Completed` | `string` | `—` | Text after the rolling count on the completed row. |
| `Progress` | `string` | `—` | Accessible name of the progress ring. |
| `ProgressFormat` | `string` | `—` | Spoken value of the progress ring; {0} is steps done, {1} is total steps. |
| `OpenSteps` | `string` | `—` | Accessible name of the list of open steps. |
| `CompletedSteps` | `string` | `—` | Accessible name of the list of completed steps. |
| `StepDoneFormat` | `string` | `—` | Announced when a step is checked; {0} is title, {1} is done count, {2} is total. |
| `StepUndoneFormat` | `string` | `—` | Announced when a step is unchecked; {0} is title, {1} is done count, {2} is total. |
| `AllDoneFormat` | `string` | `—` | Announced when the last step is checked; {0} is total steps. |
| `ActionFailed` | `string` | `—` | Shown when an async step action fails with an exception that has no message. |

### `OnboardingStep` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Stable identifier for the model instance. |
| `Title` | `string` | `—` | Heading shown while steps remain. |
| `Description` | `string?` | `—` | Human-readable descriptive text. |
| `Completed` | `bool` | `—` | Boolean state or feature flag supplied by the consuming application. |
| `ActionLabel` | `string?` | `—` | Text data supplied by the consuming application. |
| `OnAction` | `Action?` | `—` | Callback supplied by the consuming application; inspect the delegate signature for its payload. |
| `EstimatedTime` | `string?` | `—` | Text data supplied by the consuming application. |
| `AsyncAction` | `Func<Task>?` | `—` | Optional asynchronous action invoked when the step's CTA button is clicked. While running, the step shows a pending spinner; on completion it checks the step off; on exception it reveals an inline error message and lets the user retry. |

## Related

- [Progress](/arc/progress): Determinate and indeterminate linear progress track with semantic tone colors.
- [Progress ring](/arc/progress-ring): Circular progress indicator with spring sweep and indeterminate spinner mode.
- [Skeleton](/arc/skeleton): Shimmering loading placeholders in rectangle, circle and multi-line text shapes.
- [Stepper](/arc/stepper): Horizontal or vertical multi-step workflow indicator with completed, active and error states.
- [Wizard](/arc/wizard): Multi-step workflow orchestrator with sync/async validation, step skipping/locking, async submit lifecycle, and ChineseCurrencyFormatter helper.

## Source

- `src/AwA.Arc.Primitives/Progress/OnboardingChecklist.cs`
- NuGet package: `AwAUI.Arc`
