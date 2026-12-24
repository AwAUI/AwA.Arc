---
title: "Onboarding tour"
summary: "An interactive corner checklist with a spring progress ring that morphs into a target-anchored tour tooltip and iris spotlight over a live sample workspace."
---

<Demo name="Onboarding tour" />

## When to use

`OnboardingTour` delivers a complete, self-contained interactive onboarding experience: a corner checklist shell (`Get started`) with a spring progress ring and animated checkmarks that physically flies and morphs into a target-anchored tour tooltip while a `DrawingSurface` iris spotlight closes onto real `data-tour` controls inside a live workspace app. Performing the highlighted workspace action (`New project`, `Invite`, `Connect repo`, or `Status` filter) completes the step, shows brief `Done` feedback, and advances automatically; skipping or pressing `Escape` docks the shell back into the corner card with a `Resume` CTA.

- **Interactive product walkthroughs**: teach users key workspace actions by letting them click the actual target button through a non-blocking (`pointer-events-none`) spotlight iris rather than reading static slides.
- **Persistent corner checklist with minimize/resume**: allow users to collapse the checklist into a compact `44px` progress pill, jump to any step via `"Show me"`, or pause mid-tour and resume where they left off.
- **Custom step sequences with progress telemetry**: supply `Steps` (`TourStep`), seed `DefaultCompleted`, and persist milestones via `OnProgress` and `OnSkip`.

## When not to use

- **Static four-slide conceptual introduction**: use [Onboarding illustration](/arc/onboarding-illustration) when there are no live workspace controls to spotlight.
- **Standalone onboarding task list without a spotlight overlay**: use [Onboarding checklist](/arc/onboarding-checklist).
- **Wizard collecting structured user inputs**: use [Multi-step form](/arc/multi-step-form).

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

<OnboardingTour DefaultCompleted='@(["create"])'
                OnProgress="@HandleProgress"
                OnSkip="@HandleSkip" />
```

### C# example

```csharp
using AwA.Arc.Blocks;

var tour = new OnboardingTour
{
    Steps =
    [
        new("create", "Create your first project", "Spin up a workspace for specs and previews.", "create"),
        new("invite", "Invite your teammates", "Bring collaborators in to review diffs together.", "invite"),
        new("connect", "Connect a repository", "Link Git so pull requests publish live previews.", "connect"),
        new("filter", "Filter active work", "Narrow the project list by release stage.", "filter"),
    ],
    DefaultCompleted = ["create"],
    OnProgress = completedIds => telemetry.SaveCompletedSteps(completedIds),
    OnSkip = stepId => telemetry.TrackTourSkipped(stepId),
};
```

### Anatomy and shell modes

`OnboardingTour` unifies three visual states inside one morphing shell (`arc-onboarding-tour-shell`) layered over the sample workspace and spotlight `DrawingSurface`:

1. **Checklist card (`Card` mode)**: shows a `34px` `DrawingSurface` progress ring, `"Get started"` (or `"You're all set"`), an `AnimatedCounter` showing `"X of N completed"`, a minimize button, the ordered list of steps with `18x18` drawing checkmarks and `"Show me"` triggers, and a `"Start tour"` / `"Resume"` / `"Restart tour"` footer CTA.
2. **Minimized pill (`Minimized` mode)**: collapses to a `44px`-tall corner pill with a `24px` progress ring, `"X of N"` (or `"All set"`), and an expand chevron.
3. **Anchored tour tooltip (`Tour` mode)**: measures the active `[data-tour="<Target>"]` element, positions the shell above or below it, closes the iris spotlight around the target with `6px` padding, and renders `"Step X of N"`, step title/body, an action hint (or `"Done! Moving to the next step..."`), `"Skip"`, and `"Mark done"` / `"Next"` / `"Finish"`.

### Responsive breakpoints

- **Below `700px`**: hides the sample workspace sidebar (`_hideSidebar`) so all `data-tour` targets stay visible in the main pane.
- **Below `520px`**: switches header and toolbar buttons (`Invite`, `New project`, `Connect repo`, `Status`) and KPI grid to a compact icon/abbreviated layout (`_compactHeader`) and adjusts edge padding (`12px` vs. `16px`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- **Zero-rebuild 60 Hz `UIClock` loop**: `OnboardingTourMotionEngine` drives shell geometry (`X`, `Y`, `Width`, `Height`, `BorderRadius`), iris spotlight bounds/scrim opacity, progress ring sweep, and per-step `18x18` checkmark strokes via closed-form damped springs (`ArcMotionPresets.Morph` / `ArcMotionPresets.Smooth`) without rebuilding the component tree per frame.
- **Motion levels**: honors `ArcThemeManager.MotionLevel`—**Full** plays physical spring morphs and `0.56s` `"Done"` auto-advance pauses; **Reduced** uses a `0.35 -> 1.0` opacity crossfade (`0.16s` pause) without spatial travel; **Off** snaps shell, iris, ring, and step transitions immediately.

## Accessibility and keyboard

- **Semantic roles**: the shell switches dynamically between `role="region"` (`"Onboarding checklist"` / `"Onboarding checklist (minimized)"`) and `role="dialog"` (`aria-modal="false"`, `aria-label="Onboarding tour: {Title}"`). The progress ring exposes `role="progressbar"` with `aria-valuemin`, `aria-valuemax`, `aria-valuenow`, and `aria-valuetext`.
- **Step list and announcements**: steps render inside `role="list"` / `role="listitem"` with completion status labels, and a `BlockAnnouncer` (`role="status"`, `aria-live="polite"`) announces step activation, completion, minimize/expand, and skip/resume prompts.
- **Focus and keyboard interaction**: entering a tour step moves focus to the tooltip's primary button (`_tooltipPrimaryBtnRef`), while the spotlight surface uses `pointer-events-none` so real workspace targets remain clickable and focusable.

| Key | Action |
| --- | --- |
| `Escape` | When in `Tour` mode, skips the active step, returns to the corner checklist card, and invokes `OnSkip`. |
| `Tab` / `Shift+Tab` | Moves between workspace controls (including `data-tour` targets) and the shell's interactive buttons. |
| `Enter` / `Space` | Activates the focused checklist, tooltip, or workspace control. |

## API reference

Public properties and callbacks on `OnboardingTour`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `DefaultCompleted` | `IReadOnlyList<string>?` | `null` | Step IDs already finished before the tour loads (merged with any step having `Done = true`). |
| `Steps` | `IReadOnlyList<TourStep>?` | `null` | Ordered tour steps targeting `data-tour` elements. Defaults to the four built-in workspace steps (`create`, `invite`, `connect`, `filter`). |
| `OnProgress` | `Action<IReadOnlyList<string>>?` | `null` | Called with the ordered list of finished step IDs whenever a step completes. |
| `OnSkip` | `Action<string>?` | `null` | Called when the user skips or presses `Escape` in tour mode, receiving the active step ID. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the root container. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## Supporting types

### `TourStep` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Unique identifier for the step, used in `DefaultCompleted`, `OnProgress`, and `OnSkip`. |
| `Title` | `string` | `—` | Short heading displayed in both the checklist row and the anchored tour tooltip. |
| `Body` | `string` | `—` | Instructional copy rendered inside the tour tooltip explaining why the action matters. |
| `Target` | `string` | `—` | Value matching a `data-tour` attribute on the target workspace element (`"create"`, `"invite"`, `"connect"`, `"filter"`). |
| `Done` | `bool` | `false` | Optional initial completion flag merged with `DefaultCompleted` on initialization. |

## Related

- [Onboarding illustration](/arc/onboarding-illustration): Compact four-milestone card with progressive visual badges and Back/Next navigation.
- [Onboarding checklist](/arc/onboarding-checklist): Dedicated onboarding task list without the full workspace backdrop.
- [Multi-step form](/arc/multi-step-form): Four-step configuration card with per-step form validation.
- [Popover](/arc/popover): Anchored floating overlay primitive for lightweight contextual tips.

## Source

- `src/AwA.Arc.Blocks.App/Blocks/Auth/OnboardingTour.cs`
- `src/AwA.Arc.Blocks.App/Blocks/Auth/OnboardingTour/OnboardingTourMotion.cs`
- `src/AwA.Arc.Blocks.App/Blocks/Auth/OnboardingTour/OnboardingTourTypes.cs`
- `src/AwA.Arc.Blocks.App/Blocks/Auth/OnboardingTour/OnboardingTourVisuals.cs`
- NuGet package: `AwAUI.Arc.Blocks.App`
