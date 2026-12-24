---
title: "Training run"
summary: "Live fine-tuning run telemetry, epoch and loss readout."
---

<Demo name="Live fine-tuning dashboard" />

## When to use

`TrainingRun` — Live fine-tuning run telemetry, epoch and loss readout.

- Use when you need live fine-tuning run telemetry, epoch and loss readout.
- **Agent observability and control**: visualize live reasoning traces, tool invocations, token budgets, handoffs, and execution plans.
- **AI-assisted authoring**: pair ghost text, code diffs, tone tuning, translation, and dictation seamlessly inside user workflows.
- **AI platform operations**: manage model comparisons, provider API keys, usage costs, latency health, and upgrade prompts.

## When not to use

- Do not choose this only for visual novelty when a simpler sibling primitive or block satisfies the same user intent.

## Usage

Install `AwAUI.Arc.Special.Ai` and make sure Arc theme tokens and controls are registered once during application startup:

```bash
dotnet add package AwAUI.Arc.Special.Ai
```

```csharp
ArcTheme.Register();
AwA.Arc.Special.Ai.ArcSpecialAiOpsControls.Register();
// On your UIRoot mount:
ArcTheme.Attach(root);
```

## Examples

### Interactive OOM recovery, scrubbing & deploy

Jump across the simulated 2,400-step lifecycle to test GPU out-of-memory failure at step 940, Retry from checkpoint rollback to step 800, two-step Confirm cancel, chart hover/arrow scrubbing, and async Deploy with copyable endpoint.

<Demo name="Interactive OOM recovery, scrubbing & deploy" />

### Completed results & deploy flow

When a run completes, the 4 rolling KPI cells crossfade into completion metrics (Train loss with starting loss hint, Validation loss with best step hint, Steps with epoch count, and Duration) at identical reserved height, unlocking Deploy.

<Demo name="Completed results & deploy flow" />

### Narrow responsive card (< 440 px)

Below 440 px card width, padding drops from 20 px to 16 px, the validation legend shortens to "Val", stats fold into a 2×2 grid, and the footer stacks actions cleanly beneath the dataset.

<Demo name="Narrow responsive card (< 440 px)" />

## Anatomy and states

Use TrainingRun to monitor fine-tuning, RLHF, or embedding jobs in real time. Stream updates with Apply(TrainingRunProgress) or FollowAsync(IAsyncEnumerable<TrainingRunProgress>) without throttling — the retained chart and rolling KPI wheels ease smoothly at 60 fps with zero per-frame DOM rebuilds.

`TrainingRun` renders custom geometry through AwAUI's retained drawing surface (`DrawingSurface` / `PaintSurface`), updating automatically when theme tokens or DPI change.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- 4-cell KPI readout grid (2×2 below 440 px) with rolling tabular digit wheels (`Step`, `Learning rate`, `Elapsed`, `ETA`) that crossfades into completion results without height shift.
- Newest-3 chronological event & checkpoint log with 0.24 s bounce-free critically damped spring slide.
- Honors `ArcThemeManager.MotionLevel`: **Full** plays spring/transition motion, **Reduced** falls back to short crossfades without spatial movement, and **Off** snaps immediately.
- Drives time-based animations through AwAUI's `UIClock` so timing stays deterministic across desktop, headless tests, and browser frames.

## Accessibility and keyboard

- Interactive dual-curve loss chart (`TrainingRunChartEngine`) with fixed Y-axis from initial samples, alternating epoch bands, raw + debiased EMA-smoothed train curve, validation curve with sample dots, exponential 120 ms head & progress easing, pulsing live head dot, empty-chart activity shimmer, pointer/touch/keyboard crosshair scrubbing with smart floating tooltip, and segmented epoch progress bar.
- **ARIA attributes**: `aria-atomic`, `aria-hidden`, `aria-label`, `aria-live`.
- Provide a descriptive `aria-label` (via `Rest` or `Attributes`) whenever a trigger uses an icon without visible text.

## Responsive and performance notes

- **Responsive**: Interactive dual-curve loss chart (`TrainingRunChartEngine`) with fixed Y-axis from initial samples, alternating epoch bands, raw + debiased EMA-smoothed train curve, validation curve with sample dots, exponential 120 ms head & progress easing, pulsing live head dot, empty-chart activity shimmer, pointer/touch/keyboard crosshair scrubbing with smart floating tooltip, and segmented epoch progress bar.
- **Performance**: Stream updates with Apply(TrainingRunProgress) or FollowAsync(IAsyncEnumerable<TrainingRunProgress>) without throttling — the retained chart and rolling KPI wheels ease smoothly at 60 fps with zero per-frame DOM rebuilds.

## API reference

Public properties and callbacks on `TrainingRun`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Actions` | `TrainingRunActions` | `All` | Bitmask controlling Pause, Resume, Cancel, Retry, Restart, and Deploy visibility. |
| `Activity` | `string?` | `null` | Activity line shown over the empty chart while queued or starting. |
| `AutoPlay` | `bool` | `true` | Whether the built-in simulation auto-advances on mount (default true). |
| `BaseModel` | `string` | `"llama-3.3-8b"` | Backward-compatible base model name string (e.g. "llama-3.3-8b"). |
| `ContainerWidthOverride` | `double?` | `null` | Optional explicit container width (px) for testing/showcasing the narrow (< 440 px) layout. |
| `Dataset` | `TrainingRunDataset?` | `null` | The training dataset shown in the footer with its 14px mark and example count. |
| `DatasetName` | `string` | `"org/support-tickets-18k"` | Backward-compatible dataset name string. |
| `Elapsed` | `TimeSpan?` | `null` | Time spent training so far, excluding pauses. |
| `Epochs` | `int` | `3` | Total epochs in the run; splits the chart into alternating bands and progress segments. |
| `ErrorText` | `string?` | `null` | Failure reason shown in the footer in place of the dataset. |
| `Eta` | `TimeSpan?` | `null` | Estimated time remaining. Shown as "About 18m 40s" while queued. |
| `IsPaused` | `bool` | `false` | Freezes all animations and simulation clock when true (ideal for inspection/demos). |
| `JobName` | `string?` | `Simulation name` | Title shown in the header; falls back to Simulation.JobName or Labels.DefaultName. |
| `Labels` | `TrainingRunLabels` | `Default` | Complete localization table for statuses, stats, buttons, chart ARIA names, and formatters. |
| `LearningRate` | `double?` | `null` | Current learning rate (formatted as "1.84e-4"). |
| `Model` | `TrainingRunModel?` | `null` | Base model identity and optional 24px SVG mark. Takes precedence over BaseModel. |
| `MotionLevelOverride` | `ArcMotionLevel?` | `Theme MotionLevel` | Per-instance Full / Reduced / Off motion compliance. |
| `Notice` | `string?` | `null` | One-off screen-reader announcement message. |
| `Scenario` | `TrainingRunScenario` | `TrainingRunScenario.Healthy` | How Simulation plays while Status is null: Healthy or Oom. |
| `Simulation` | `TrainingRunSimulation?` | `null` | Simulated job played while Status is null. Set explicitly to null for an empty queued card. |
| `Status` | `TrainingRunStatus?` | `null (simulated)` | Explicit lifecycle state (Queued, Running, Paused, Completed, Failed, Cancelled). Leave null to play Simulation. |
| `Step` | `int` | `0` | Optimizer steps completed. |
| `TotalSteps` | `int` | `1200` | Total optimizer steps in the run; fixes the chart X-axis from sample 0. |
| `Curve` | `IReadOnlyList<TrainingRunLossPoint>?` | `null` | Backward-compatible loss curve samples list (oldest first). |
| `Details` | `IReadOnlyList<string>?` | `["LoRA r16", "8× H200"]` | Concise facts joined with middle dots in the header subtitle. |
| `Events` | `IReadOnlyList<TrainingRunEvent>?` | `Simulated` | Chronological event log (oldest first); newest 3 render with a 0.24 s spring slide. |
| `Loss` | `IReadOnlyList<TrainingRunLossPoint>?` | `[]` | Alias for Curve matching AwA.Arc terminology. |
| `Metrics` | `IReadOnlyList<TrainingRunMetric>?` | `Auto-computed` | Up to 4 completion results replacing live stats without changing card height. |
| `DeployHandler` | `Func<CancellationToken, Task<string>>?` | `Simulated` | Async deploy callback returning an endpoint; aborted automatically on unmount or status change. |
| `OnCancelRequested` | `Action?` | `null` | Invoked when the cancel requested event occurs; inspect the delegate signature for its event payload. |
| `OnCopyEndpoint` | `Action<string>?` | `null` | Invoked when the copy endpoint event occurs; inspect the delegate signature for its event payload. |
| `OnDeploy` | `Action?` | `null` | Invoked when the deploy event occurs; inspect the delegate signature for its event payload. |
| `OnDeployed` | `Action<string>?` | `null` | Invoked when the deployed event occurs; inspect the delegate signature for its event payload. |
| `OnInspectedChanged` | `Action<int?>?` | `null` | Invoked after inspected changes; inspect the delegate signature for the updated value or event payload. |
| `OnPauseRequested` | `Action?` | `null` | Invoked when the pause requested event occurs; inspect the delegate signature for its event payload. |
| `OnReady` | `Action<TrainingRun>?` | `null` | Invoked when the component has completed initialization and is ready for host interaction. |
| `OnRestartRequested` | `Action?` | `null` | Invoked when the restart requested event occurs; inspect the delegate signature for its event payload. |
| `OnResumeRequested` | `Action?` | `null` | Invoked when the resume requested event occurs; inspect the delegate signature for its event payload. |
| `OnRetryRequested` | `Action?` | `null` | Invoked when the retry requested event occurs; inspect the delegate signature for its event payload. |
| `OnStatusChanged` | `Action<TrainingRunStatus>?` | `null` | Invoked after status changes; inspect the delegate signature for the updated value or event payload. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |

## Supporting types

### `ArcMotionLevel` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Full` | `0` | Full spring physics and transitions. |
| `Reduced` | `1` | Reduced motion: quick fades, no scale/stretch springs. |
| `Off` | `2` |  |

### `TrainingRunActions` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `None` | `0` | No buttons: a read-only monitor. |
| `Pause` | `1` | Pause while running. |
| `Resume` | `2` | Resume while paused. |
| `Cancel` | `4` | Cancel while queued, running or paused (a second press confirms). |
| `Retry` | `8` | Retry from checkpoint after a failure. |
| `Restart` | `16` | Run again after the run completed, failed or was cancelled. |
| `Deploy` | `32` | Deploy after completion (also needs DeployHandler, OnDeploy, or simulation). |
| `All` | `63` | Every button. |

### `TrainingRunDataset` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Name` | `string` | `—` | Display name of the base model (e.g. "Llama 3.3 70B"). |
| `Examples` | `int?` | `—` | How many examples it holds; null omits the count. |
| `Mark` | `SvgDocument?` | `—` | Optional SVG mark drawn at 24px; null draws a rounded monogram badge. |

### `TrainingRunEvent` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | A stable id, unique within the run; a new id at the top of the log slides the list down. |
| `Kind` | `TrainingRunEventKind` | `—` | What the event reports. |
| `Label` | `string` | `—` | The text of the row. |
| `Step` | `int?` | `—` | The optimizer step. |
| `Message` | `string` | `—` | Backward-compatible alias for Label. |
| `IsWarning` | `bool` | `—` | Backward-compatible alias checking Warning. |

### `TrainingRunEventKind` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Start` | `0` | The run started or resumed. |
| `Checkpoint` | `1` | A checkpoint was saved. |
| `Eval` | `2` | An evaluation finished. |
| `Epoch` | `3` | An epoch finished. |
| `Info` | `4` | Neutral information. |
| `Warning` | `5` | Something worth a look that did not stop the run. |
| `Error` | `6` | An error that stopped the run. |
| `Done` | `7` | The run finished. |

### `TrainingRunLabels` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `DefaultName` | `string` | `—` | The title when no job name is given. |
| `Queued` | `string` | `—` | The status while queued. |
| `Starting` | `string` | `—` | The status while running with no loss samples yet. |
| `Training` | `string` | `—` | The status while training. |
| `Paused` | `string` | `—` | The status while paused. |
| `Completed` | `string` | `—` | The status once the run completed. |
| `Failed` | `string` | `—` | The status after a failure. |
| `Cancelled` | `string` | `—` | The status after a cancel. |
| `Deployed` | `string` | `—` | What screen readers hear once a deploy has finished. |
| `WaitingInQueue` | `string` | `—` | The line over the empty chart while queued, when no activity is given. |
| `StartingUp` | `string` | `—` | The line over the empty chart while starting, when no activity is given. |
| `Train` | `string` | `—` | The legend entry of the train loss. |
| `Validation` | `string` | `—` | The legend entry of the validation loss. |
| `ValidationShort` | `string` | `—` | The validation legend entry on a narrow card (under 440px). |
| `Step` | `string` | `—` | The step stat. |
| `LearningRate` | `string` | `—` | The learning rate stat. |
| `Elapsed` | `string` | `—` | The elapsed time stat. |
| `Eta` | `string` | `—` | The time left stat. |
| `About` | `string` | `—` | The word before the ETA while queued ("About 18m 40s"). |
| `Missing` | `string` | `—` | A value that is not known yet. |

### `TrainingRunLossPoint` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Step` | `int` | `—` | The optimizer step. |
| `Train` | `double?` | `—` | The train loss at the step, or null when this sample only carries validation. |
| `Validation` | `double?` | `—` | The validation loss at the step, or null when no evaluation ran there. |
| `TrainLoss` | `double` | `—` | Backward-compatible non-nullable alias for Train. |
| `ValidationLoss` | `double?` | `—` | Backward-compatible alias for Validation. |

### `TrainingRunMetric` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Label` | `string` | `—` | The text of the row. |
| `Value` | `string` | `—` | The value as shown, such as "0.468". |
| `Hint` | `string?` | `—` | A short note under the value, or null. |

### `TrainingRunModel` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Name` | `string` | `—` | Display name of the base model (e.g. "Llama 3.3 70B"). |
| `Mark` | `SvgDocument?` | `—` | Optional SVG mark drawn at 24px; null draws a rounded monogram badge. |
| `MarkColor` | `Color?` | `—` | Optional explicit color for Mark; null uses the card foreground. |

### `TrainingRunScenario` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Healthy` | `0` | A run that trains through its three epochs and completes. |
| `Oom` | `1` | A run that runs out of GPU memory once at step 940, so Retry from checkpoint can be tried. |

### `TrainingRunSimulation` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `JobName` | `string?` | `—` | The job or output model name (the card's own JobName wins). |
| `Model` | `TrainingRunModel?` | `—` | The base model and its mark (the card's own Model / BaseModel wins). |
| `Details` | `IReadOnlyList<string>?` | `—` | Short facts after the model, such as the method and hardware (the card's own Details win). |
| `Dataset` | `TrainingRunDataset?` | `—` | The training data (the card's own Dataset wins). |
| `Hardware` | `string?` | `—` | The hardware the job waits for and trains on ("8× H200"), named in the queue and start texts; "GPUs" when null. |
| `Endpoint` | `string?` | `—` | The address a simulated deploy returns; null deploys without one. |

### `TrainingRunStatus` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Queued` | `0` | Waiting for hardware: the chart is empty and the ETA reads "About 18m 40s". |
| `Running` | `1` | Training. With no loss samples yet it reads as starting up. |
| `Paused` | `2` | Held by the person; Resume carries on from the same step. |
| `Completed` | `3` | Finished: the results replace the live stats and Deploy is offered. |
| `Failed` | `4` | Stopped by an error: the reason shows in the footer and Retry from checkpoint is offered. |
| `Cancelled` | `5` | Cancelled by the person. |

## Related

- [Agent status](/arc/agent-status): Compact live agent activity status pill.
- [Tool call](/arc/tool-call): Expandable structured tool invocation arguments & result card.
- [Agent plan](/arc/agent-plan): Step-by-step executable agent plan checklist.
- [Agent timeline](/arc/agent-timeline): Chronological trace of agent steps, latency and tokens.
- [Context window](/arc/context-window): Token budget meter visualizing system, prompt and history usage.

## Source

- `src/AwA.Arc.Special.Ai.Ops/Ai/TrainingRun.cs`
- NuGet package: `AwAUI.Arc.Special.Ai`
