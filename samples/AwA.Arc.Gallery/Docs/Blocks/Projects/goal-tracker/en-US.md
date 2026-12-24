---
title: "Goal tracker"
summary: "Team goals and key results for a period: progress bars marked where each result should be by today, owners, confidence, inline check-ins with a value and a note, and expected-pace tracking."
---

<Demo name="Goal tracker" />

## When to use

`GoalTracker` organizes team Objectives and Key Results (OKRs) for a reporting cycle, pairing each measurable result with an owner `Avatar`, a confidence badge, a progress bar marked with where progress should be today (`ExpectedPaceFraction`), and an inline check-in editor that updates the recorded value, confidence status, and latest note in place.

- **Weekly OKR check-ins**: Let owners click `Check in` on a single key result, update the numeric value, choose a confidence level (`On track`, `At risk`, or `Off track`), and edit the latest note inline so the pace bar and overall period percentage recalculate immediately.
- **Quarterly leadership reviews**: Group key results by objective beneath a single period summary badge (`"{avgProgress}% overall"`) with support for both higher-is-better targets (`%`, `teams`) and lower-is-better latency metrics (`ms`).
- **Early drift detection**: Compare the colored progress fill (`bg-success` when on pace, `bg-warning` when behind `ExpectedPaceFraction - 0.05`) against the vertical today-pace tick mark on each bar to spot metrics falling behind schedule before end-of-quarter reviews.

## When not to use

- **Task-level execution boards**: Use [Kanban board](/arc/kanban-board) or [Project board](/arc/project-board) for day-to-day issues and cards without numeric targets.
- **Binary launch checklists**: Use [Release readiness](/arc/release-readiness) when readiness is gated by pass/fail checks rather than quantitative metrics.
- **Schedule dependencies and date bars**: Use [Gantt timeline](/arc/gantt-timeline) when tracking multi-week task durations and milestone dependencies across dates.

## Usage

Install `AwAUI.Arc.Blocks.App` and register Arc theme tokens and app blocks once during application startup:

```bash
dotnet add package AwAUI.Arc.Blocks.App
```

```csharp
ArcTheme.Register();
AwA.Arc.Blocks.ArcBlocksAppControls.Register();
// On your UIRoot mount:
ArcTheme.Attach(root);
```

### Declarative `.awaui` usage

```xml
@using AwA.Arc.Blocks

<GoalTracker PeriodLabel="Q3 2026 · Week 7 of 12 (58% elapsed)"
             Class="max-w-4xl" />
```

### Programmatic C# usage

```csharp
using AwA.Arc.Blocks;

var tracker = new GoalTracker
{
    PeriodLabel = "Q4 2026 · Week 4 of 12 (33% elapsed)",
    Class = "max-w-4xl",
};
```

## Anatomy and states

### Objective groups, pace-marked progress bars, and inline check-ins

1. **Header bar**: Uses `BlockParts.HeaderBar` with `ArcIcons.Flag`, rendering `"Q3 Objectives & Key Results"`, `PeriodLabel`, and a trailing `Badge` showing the average completion percentage across all key results (`"{avgProgress:0}% overall"`).
2. **Objective sections**: Groups key results by `KeyResult.Objective` with a subtle muted banner (`bg-surface-muted/30`) for each objective title.
3. **Key result rows**:
   - **Owner & summary**: Displays a small `Avatar` for `Owner`, the `Title`, and `LatestNote`.
   - **Confidence & action**: Shows a `Badge` with `ShowDot = true` (`"On track"` -> `BadgeVariant.Success`, `"At risk"` -> `BadgeVariant.Warning`, otherwise `BadgeVariant.Danger`) next to a `"Check in"` / `"Cancel"` secondary `Button`.
   - **Pace-marked progress bar**: A `h-2.5 rounded-pill` track overlays the progress fill (`bg-success` when `frac >= ExpectedPaceFraction - 0.05`, otherwise `bg-warning`) with a vertical tick mark (`w-0.5 bg-foreground/70`) positioned at `ExpectedPaceFraction`. For `"ms"` (lower-is-better) metrics, values at or below `Target` score `100%` (`Target / Current` when slower) and render `"{Current} ms (target ≤ {Target} ms · {pct}%)"`; all other units render `"{Current} / {Target} {Unit} ({pct}%)"` beside `"Expected pace: {pace}%"`.
4. **Inline check-in editor**: Clicking `"Check in"` opens a highlighted form strip (`border-accent/40 bg-surface-muted/40`) with a numeric `Input` (`"Current ({Unit})"`), a `"Confidence"` `Select` (`"On track"`, `"At risk"`, `"Off track"`), a `"Check-in note"` `Input`, and a `"Save check-in"` primary `Button` (`ArcIcons.Check`). Both `Input` fields support `Enter` submission; saving requires a non-negative number parsed with `CultureInfo.InvariantCulture` (invalid or negative input marks the value field `Invalid` and displays `"Enter a valid number."`), then updates `Current`, `LatestNote`, and `Confidence` and closes the editor.

### Composition and shell properties

`GoalTracker` is wrapped in `BlockParts.Shell` (`data-slot="arc-block-goal-tracker"`): `Class` merges Tailwind/Arc utility classes onto the root container, and `Rest` forwards unmatched attributes via `[CaptureUnmatchedAttributes]`.

### Design tokens

Tokens referenced by this block and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-success`, `--arc-surface`, `--arc-surface-muted`, `--arc-text-muted`, `--arc-text-secondary`, `--arc-warning`

## Motion

- Progress bar fills use `.arc-block-bar` styling inside the track to reflect updated check-in values smoothly.
- Honors `ArcThemeManager.MotionLevel`: **Full** plays standard theme transitions; **Reduced** limits motion to brief opacity fades; **Off** applies check-in updates without animation.

## Accessibility and keyboard

- Every key result pairs semantic bar colors with explicit text (`"On track"` / `"At risk"` confidence `Badge`, exact `Current / Target Unit` figures, and `"Expected pace: ...%"`).
- Numeric values and percentages use `tabular-nums` so numbers stay aligned when checking in.
- `"Check in"`, `"Cancel"`, and `"Save check-in"` buttons plus the inline value `Input`, `"Confidence"` `Select`, and note `Input` follow natural keyboard tab order.
- A polite `BlockAnnouncer` live region (`role="status"`, `aria-live="polite"`, `aria-atomic="true"`) announces `"Saved OKR check-in"` when a check-in is saved.

## API reference

Public properties on `GoalTracker`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `PeriodLabel` | `string` | `"Q3 2026 · Week 7 of 12 (58% elapsed)"` | Subtitle text describing the active reporting period and elapsed time. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## Supporting types

### `GoalTracker.KeyResult` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Unique identifier used to key row controls and track which key result is open for check-in. |
| `Objective` | `string` | `—` | Parent objective heading used to group related key results. |
| `Title` | `string` | `—` | Measurable key result description displayed beside the owner avatar. |
| `Owner` | `string` | `—` | Person responsible for the key result, rendered as an `Avatar` with initials. |
| `Current` | `double` | `—` | Latest recorded metric value updated during inline check-ins. |
| `Target` | `double` | `—` | Target value representing 100% completion for the period. |
| `Unit` | `string` | `—` | Unit suffix shown in progress labels and the check-in value input (for example, `"%"`, `"teams"`, `"ms"`). |
| `ExpectedPaceFraction` | `double` | `—` | Normalized `0–1` fraction indicating where progress should stand at the current point in the period. |
| `Confidence` | `string` | `—` | Confidence status label (`"On track"`, `"At risk"`, or off-track fallback) displayed in the status `Badge`. |
| `LatestNote` | `string` | `—` | Most recent check-in commentary shown beneath the key result title. |

## Related

- [Progress](/arc/progress): Standalone progress indicator primitive for linear completion readouts.
- [Avatar](/arc/avatar): Owner initials badge displayed on each key result row.
- [Release readiness](/arc/release-readiness): Checklist-driven release gate with automated and manual sign-offs.
- [Gantt timeline](/arc/gantt-timeline): Multi-week schedule timeline for tracking milestone dates and dependencies.

## Source

- `src/AwA.Arc.Blocks.App/Blocks/Projects/GoalTracker.cs`
- NuGet package: `AwAUI.Arc.Blocks.App`
