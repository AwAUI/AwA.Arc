---
title: "Onboarding checklist"
summary: "Collapsible onboarding progress card with a retained DrawingSurface progress ring, interactive step actions, and automatic step settling."
---

<Demo name="Interactive workspace setup guide" />

## When to use

`OnboardingChecklist` guides users through a bounded one-time setup sequence—typically three to eight steps—inside a collapsible card. As steps are checked off or completed asynchronously, the header's `DrawingSurface` progress ring sweeps smoothly, the rolling counter increments, completed steps strike through and settle into a collapsible `N completed` row after a `720 ms` window, and the next unfinished step expands automatically.

- **New workspace or account activation**: lead new owners through branding, domain verification, team invites, and production publishing in any order without forcing a rigid modal wizard.
- **Self-executing setup actions**: attach `ActionLabel` and `AsyncAction` to a `OnboardingStep` so clicking the step button runs an async operation with a pending spinner, auto-checks on success, and shows inline error feedback with one-click retry on failure.
- **Manual verification tasks**: omit `ActionLabel` when only the user can confirm a task; clicking the circular step checkbox marks it complete and lets users reopen it later from the completed group.
- **Persistent dashboard guidance**: let users collapse the checklist body into a compact header bar via `IsHidden` / `DefaultCollapsed`, or dismiss it cleanly with `Dismissible="true"`.

## When not to use

- **Strict sequential workflows with per-step validation**: use [Wizard](/arc/wizard) or [Stepper](/arc/stepper) when step 2 cannot begin until step 1 passes validation.
- **Single measurable background job**: use [Progress](/arc/progress) or [Progress ring](/arc/progress-ring) when tracking bytes uploaded or rows imported.
- **Open-ended or growing task queues**: use [Table](/arc/table) for ongoing issue trackers or backlogs; `OnboardingChecklist` is designed for a finite setup list.
- **Reference sections with no completion state**: use [Accordion](/arc/accordion) for expandable documentation or FAQ panels that do not track progress.
- **A single standalone boolean setting**: use [Checkbox](/arc/checkbox) for an isolated toggle.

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

<OnboardingChecklist Title="Launch your workspace"
                     DoneTitle="You’re all set"
                     GroupCompleted="true"
                     Dismissible="true"
                     Steps="@_steps"
                     CompletedChanged="OnCompletedChanged"
                     Class="w-full max-w-[520px]" />
```

### Programmatic C# usage

```csharp
using System.Collections.Generic;
using AwA.Arc;

var checklist = new OnboardingChecklist
{
    Title = "Launch your Arc workspace",
    DoneTitle = "Workspace ready to ship",
    GroupCompleted = true,
    Steps =
    [
        new("theme", "Configure OKLCH theme", "Pick accent and surface contrast.", Completed: true, EstimatedTime: "1 min"),
        new("domain", "Connect custom domain", "Verify DNS TXT propagation.", ActionLabel: "Verify DNS", EstimatedTime: "2 min")
        {
            AsyncAction = () => VerifyDomainAsync(),
        },
        new("invite", "Invite collaborators", "Assign Maintainer or Reviewer roles.", ActionLabel: "Send invites", EstimatedTime: "1 min"),
    ],
    CompletedChanged = doneIds => SaveChecklistProgress(doneIds),
};
```

### Async step actions & inline error recovery

When an `OnboardingStep` defines `AsyncAction` (`Func<Task>?`), clicking its inline CTA button transitions the step into a pending state with a spinner and ignores duplicate presses. On completion, the step automatically marks itself done; if an exception is thrown, the step remains expanded, surfaces the exception message (or `Strings.ActionFailed` when empty) inline, and allows one-click retry.

<Demo name="Async step actions & inline error recovery" />

### Dismissible & compact bar

Users can collapse the checklist body down to the header bar (showing only the progress ring, title, rolling count, and toggle button), or dismiss the card entirely when `Dismissible="true"`. Bind `IsHidden` and `HiddenChanged` to persist collapsed state across sessions, or use `DefaultCollapsed="true"` for uncontrolled initial collapse.

<Demo name="Dismissible & compact bar" />

### Anatomy, localization, and imperative control

1. **Header (`arc-onboarding-header`)**: houses the 40 px retained `DrawingSurface` progress ring (`arc-onboarding-ring`), heading (`Title`, swapping to `DoneTitle` when `UseDoneTitle` is true and all steps finish), optional `Subtitle` or rolling `N of M done` counter (`arc-onboarding-count`), collapse toggle (`arc-onboarding-toggle`), and optional dismiss button (`arc-onboarding-dismiss`).
2. **Open steps list (`arc-onboarding-open-list`)**: lazily mounted only while expanded; renders each unfinished or settling step with a circular check toggle, title, optional `EstimatedTime` badge, expandable description, and inline CTA button.
3. **Completed disclosure group (`arc-onboarding-completed-toggle`)**: when `GroupCompleted` is true, steps settle into this collapsible `N completed` row after `SettleDelayMs` (default `720 ms`) so unfinished work stays focused. Child rows mount lazily only when opened.
4. **Localization (`Strings`)**: assign a customized `OnboardingChecklistStrings` instance to translate visible labels (`Show`, `Hide`, `CountFormat`, `Completed`, `ActionFailed`) and screen-reader announcements (`StepDoneFormat`, `StepUndoneFormat`, `AllDoneFormat`, `ProgressFormat`).
5. **Imperative helpers**: call `CompleteStep(id)`, `ReopenStep(id)`, `ExpandStep(id)`, `ToggleCompletedGroup()`, or `SettlePendingSteps()` directly from code-behind or lifecycle hooks (`OnReady`).

### Design tokens and shell hooks

`OnboardingChecklist` supports `Class` and `Rest` (`[CaptureUnmatchedAttributes]`) on its root card and references `--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-foreground`, `--arc-surface`, `--arc-surface-muted`, `--arc-success`, and `--arc-focus-ring`.

## Motion

- **Retained ring & rolling count**: the 40 px `DrawingSurface` ring sweeps on a critically damped smooth spring (`omega = 14`, `zeta = 0.92`) and draws a completion checkmark stroke when reaching 100%, while the header count rolls vertically on a snappy spring (`omega = 22`, `zeta = 0.90`) with zero per-frame DOM rebuilds.
- **Settling strikethrough window**: newly checked steps display a 240 ms horizontal strikethrough and remain visible for `SettleDelayMs` (`720 ms` by default) before folding into the completed group; set `SettleDelayMs = 0` to settle immediately.
- **Motion levels**: honors `MotionLevel` or global `ArcThemeManager.MotionLevel`. Under `Reduced` or `Off`, ring and count transitions snap without spring overshoot while preserving the `SettleDelayMs` readability pause when configured.

## Accessibility and keyboard

- **ARIA semantics**: the header ring exposes `role="progressbar"` with `aria-label`, `aria-valuemin`, `aria-valuemax`, `aria-valuenow`, and `aria-valuetext`. Open and completed lists use `role="list"`, toggle buttons expose `aria-expanded`, step checkboxes carry accessible labels, and status updates update `StatusMessage` politely.
- **Lazy focus safety**: collapsed card bodies and closed completed-step groups are not mounted in the DOM, preventing focus from landing on hidden interactive elements.
- **Responsive narrow header**: when card width drops to `380 px` or below, the collapse button switches to an icon-only chevron while keeping its full `aria-label` (`Strings.ShowChecklist` / `Strings.HideChecklist`).

### Keyboard interaction

| Key | Action |
| --- | --- |
| `Tab` / `Shift+Tab` | Moves focus between checkboxes, step title buttons, action CTAs, header collapse/dismiss buttons, and the completed group toggle. |
| `Enter` / `Space` | Activates the focused checkbox, step header, action button, or disclosure toggle. |
| `ArrowDown` | Moves focus to the next open step title (wraps from last to first). |
| `ArrowUp` | Moves focus to the previous open step title (wraps from first to last). |
| `Home` | Moves focus to the first open step title. |
| `End` | Moves focus to the last open step title. |

## API reference

Public properties, read-only state, and callbacks on `OnboardingChecklist`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Title` | `string` | `"Get started"` | Heading shown while steps remain incomplete. |
| `DoneTitle` | `string` | `"You’re all set"` | Heading shown once all steps are complete (when `UseDoneTitle` is true). |
| `UseDoneTitle` | `bool` | `true` | Swaps the header title to `DoneTitle` upon 100% completion. |
| `Subtitle` | `string?` | `null` | Optional static subtitle beneath the title; when `null`, renders the live rolling counter. |
| `Steps` | `IReadOnlyList<OnboardingStep>` | `[]` | Ordered list of onboarding steps. |
| `CompletedIds` | `IReadOnlyCollection<string>?` | `null` | Controlled set of completed step IDs; manages completion internally when `null`. |
| `GroupCompleted` | `bool` | `true` | Folds settled completed steps into a collapsible `N completed` disclosure row. |
| `SettleDelayMs` | `int` | `720` | Milliseconds a newly checked step remains struck through before folding into the completed group (`0` settles immediately). |
| `DefaultCollapsed` | `bool` | `false` | Starts the checklist body collapsed when `IsHidden` is `null`. |
| `IsHidden` | `bool?` | `null` | Controlled collapsed state; overrides internal collapse state when non-null. |
| `Dismissible` | `bool` | `false` | Displays a dismiss (`X`) button in the card header. |
| `CompletedMessage` | `string` | `"All set! You completed every onboarding step."` | Completion banner message displayed once all steps are finished. |
| `Strings` | `OnboardingChecklistStrings` | `Default` | Localizable visible labels and screen-reader announcement formats. |
| `MotionLevel` | `ArcMotionLevel?` | `null` | Optional per-instance motion override; falls back to `ArcThemeManager`. |
| `StepToggled` | `Action<string, bool>?` | `null` | Invoked with `(stepId, isCompleted)` when any step's completion changes. |
| `CompletedChanged` | `Action<IReadOnlyList<string>>?` | `null` | Invoked with the ordered list of completed step IDs on completion changes. |
| `StepAction` | `Action<OnboardingStep>?` | `null` | Invoked when a step's inline CTA button is clicked (or after `AsyncAction` succeeds). |
| `HiddenChanged` | `Action<bool>?` | `null` | Raised when the user toggles header collapse visibility. |
| `OnDismiss` | `Action?` | `null` | Invoked when the user clicks the header dismiss button. |
| `OnReady` | `Action<OnboardingChecklist>?` | `null` | Lifecycle hook invoked once the component mounts. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc classes merged onto the root card. |
| `Rest` | `AttributeDictionary?` | `null` | Unmatched attributes forwarded to the root element. |
| `IsComplete` | `bool` | `false` | Read-only property indicating whether every step is complete. |
| `CompletedStepIds` | `IReadOnlyList<string>` | `[]` | Read-only ordered list of currently completed step IDs. |
| `ExpandedStepId` | `string?` | `null` | Read-only ID of the currently expanded open step, if any. |
| `IsCompletedGroupOpen` | `bool` | `false` | Read-only flag indicating whether the completed-steps disclosure group is expanded. |
| `StatusMessage` | `string` | `""` | Read-only latest polite screen-reader announcement string. |

## Supporting types

### `OnboardingStep` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Stable unique identifier used for tracking completion, settling, and focus. |
| `Title` | `string` | `—` | Visible step heading. |
| `Description` | `string?` | `null` | Optional guidance copy revealed when the step is expanded. |
| `Completed` | `bool` | `false` | Initial completion flag for uncontrolled usage. |
| `ActionLabel` | `string?` | `null` | Optional label for the step's inline action button. |
| `OnAction` | `Action?` | `null` | Synchronous callback invoked when the inline CTA button is clicked. |
| `EstimatedTime` | `string?` | `null` | Optional duration hint badge (for example `"2 min"`). |
| `AsyncAction` | `Func<Task>?` | `null` | Asynchronous action showing a pending spinner while running, checking off on success, and displaying inline retryable errors on failure. |

### `OnboardingChecklistStrings` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Show` | `string` | `"Show"` | Visible text on the expand button when collapsed. |
| `Hide` | `string` | `"Hide"` | Visible text on the collapse button when expanded. |
| `ShowChecklist` | `string` | `"Show checklist"` | Accessible `aria-label` of the expand button. |
| `HideChecklist` | `string` | `"Hide checklist"` | Accessible `aria-label` of the collapse button. |
| `CountFormat` | `string` | `"of {0} done"` | Suffix after the rolling done count (`{0}` = total steps). |
| `Completed` | `string` | `"completed"` | Label after the count on the completed disclosure row. |
| `Progress` | `string` | `"Setup progress"` | Accessible `aria-label` of the header progress ring. |
| `ProgressFormat` | `string` | `"{0} of {1} steps done"` | Accessible `aria-valuetext` format for the progress ring. |
| `OpenSteps` | `string` | `"Steps to do"` | Accessible label for the open steps list. |
| `CompletedSteps` | `string` | `"Completed steps"` | Accessible label for the completed steps list. |
| `StepDoneFormat` | `string` | `"{0} done. {1} of {2} complete."` | Announcement template when a step is checked (`{0}` = title, `{1}` = done, `{2}` = total). |
| `StepUndoneFormat` | `string` | `"{0} marked as not done. {1} of {2} complete."` | Announcement template when a step is unchecked. |
| `AllDoneFormat` | `string` | `"All {0} steps done."` | Announcement template when the final step completes. |
| `ActionFailed` | `string` | `"That didn’t work. Try again."` | Fallback error message when `AsyncAction` throws an exception with an empty message. |

### `ArcMotionLevel` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Full` | `0` | Full spring physics, stroke drawing, and smooth transitions. |
| `Reduced` | `1` | Reduced motion: avoids spatial movement and snaps spring values cleanly. |
| `Off` | `2` | Motion disabled: applies all visual state changes immediately without animation. |

## Related

- [Wizard](/arc/wizard): Full multi-step workflow orchestrator with sync/async validation, locking, and submission lifecycle.
- [Stepper](/arc/stepper): Horizontal or vertical step progress indicator for ordered sequences.
- [Progress ring](/arc/progress-ring): Standalone circular progress indicator used in headers and compact status slots.
- [Progress](/arc/progress): Linear determinate and indeterminate progress bar.
- [Accordion](/arc/accordion): Expandable content sections without task completion tracking.

## Source

- `src/AwA.Arc.Primitives/Progress/OnboardingChecklist.cs`
- NuGet package: `AwAUI.Arc`
