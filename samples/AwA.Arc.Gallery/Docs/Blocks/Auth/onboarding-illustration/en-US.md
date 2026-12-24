---
title: "Onboarding illustration"
summary: "A compact first-run onboarding card stepping through Workspace, Files, Team, and Ready milestones with progressive visual artwork and a progress bar."
---

<Demo name="Onboarding illustration" />

## When to use

`OnboardingIllustration` is a compact (`max-w-md`) first-run onboarding card that introduces a workspace product across four progressive milestones: **Workspace**, **Files**, **Team**, and **Ready**. Each step updates the central visual stage—adding document badges, teammate avatars, and a verified status indicator as the story progresses—paired with top milestone pills, a horizontal progress bar, and Back/Next controls.

- **First-run welcome dialogs**: orient new users immediately after sign-up before dropping them into an empty dashboard.
- **Quick four-beat product overview**: explain where repositories live, how files and docs sync, how teammates collaborate, and when automated checks are ready.
- **Help menu "Replay intro" panels**: let returning users jump directly to any milestone via the top pill strip or step back and forth at their own pace.

## When not to use

- **Interactive spotlight tour anchored to real UI controls**: use [Onboarding tour](/arc/onboarding-tour) when users should click live workspace buttons under a spotlight iris.
- **Collecting form inputs across steps**: use [Multi-step form](/arc/multi-step-form) when you need text inputs, selectors, toggles, and validation.
- **Persistent task checklists tracked across sessions**: use [Onboarding checklist](/arc/onboarding-checklist) for tasks users complete over time.
- **Empty list or search zero-state placeholders**: use [Empty states](/arc/empty-states) or [Empty state](/arc/empty-state).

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

<OnboardingIllustration Class="mx-auto" />
```

### C# example

```csharp
using AwA.Arc.Blocks;

var onboarding = new OnboardingIllustration
{
    Class = "mx-auto",
};
```

### Anatomy and milestones

`OnboardingIllustration` renders a `max-w-md w-full` `BlockParts.Shell` (`arc-block-onboarding-illustration`) divided into three bands:

1. **Top milestone pill strip**: four `BlockParts.PillButton` tabs (`Workspace`, `Files`, `Team`, `Ready`) allowing direct random-access jumping to any step.
2. **Visual stage and copy**:
   - **Stage (`min-h-[160px]`)**: a `size-16` rounded-surface icon badge colored by the milestone's `BlockStatusTone`, plus progressive orbital elements that accumulate across milestones:
     - Step 0 (`Workspace`): `ArcIcons.Box` (`Neutral`), `"Empty canvas ready for setup"` caption.
     - Step 1 (`Files`): `ArcIcons.FolderOpen` (`Accent`) + `docs.md` file badge.
     - Step 2 (`Team`): `ArcIcons.Users` (`Warning`) + `docs.md` badge + `AvatarGroup` (`Maya Lin`, `Devon Brooks`, `Priya Nair`).
     - Step 3 (`Ready`): `ArcIcons.Trophy` (`Success`) + `docs.md` badge + `AvatarGroup` + `"Verified"` green dot badge.
   - **Copy and progress**: centered title, concise description, and `BlockParts.ProgressBar((index + 1) / 4.0)`.
3. **Footer controls**: `"Back"` ghost button (disabled at index `0`), tabular `"1 / 4"` step counter, and `"Next"` primary button (becoming `"Restart"` at step 3, wrapping back to index `0`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- Stepping between milestones updates the stage, progress bar width, and footer controls via AwAUI reactive rebuilds while inheriting `Button` and `Badge` transitions from `ArcThemeManager.MotionLevel`.

## Accessibility and keyboard

- **Live step announcements**: a `BlockAnnouncer` (`role="status"`, `aria-live="polite"`) announces every milestone transition (`"Onboarding step: Workspace"`, `"Files"`, `"Team"`, `"Ready"`).
- **Disabled boundary state**: `"Back"` sets `Disabled = true` on the first milestone so keyboard focus skips unavailable actions cleanly.
- **Keyboard flow**: `Tab` / `Shift+Tab` navigates across the top milestone pill buttons and the footer `"Back"` and `"Next"` / `"Restart"` buttons; `Enter` or `Space` activates the focused control.

## API reference

Public properties on `OnboardingIllustration`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## Related

- [Onboarding tour](/arc/onboarding-tour): Interactive corner checklist that morphs into an anchored spotlight tour tooltip.
- [Onboarding checklist](/arc/onboarding-checklist): Actionable onboarding task checklist with completion tracking.
- [Multi-step form](/arc/multi-step-form): Four-step configuration wizard with inputs, validation, and summary review.
- [Empty states](/arc/empty-states): Illustrated empty-state cards for zero-data screens.
- [Dialog](/arc/dialog): Modal host suitable for presenting `OnboardingIllustration` on first launch.

## Source

- `src/AwA.Arc.Blocks.App/Blocks/Auth/OnboardingIllustration.cs`
- NuGet package: `AwAUI.Arc.Blocks.App`
