---
title: "Training run"
summary: "Live fine-tuning dashboard card with a fixed-axis train and validation loss chart, segmented epoch progress bar, rolling KPI wheels, event log, and deploy flow."
---

<Demo name="Live fine-tuning dashboard" />

## When to use

`TrainingRun` monitors a single fine-tuning, RLHF, or embedding training job on one card. A retained dual-curve loss chart draws live across a fixed `TotalSteps` axis that doubles as the segmented epoch progress bar, so axes never rescale mid-run. Alongside the chart sit rolling tabular KPI wheels (`Step`, `Learning rate`, `Elapsed`, `ETA`), the newest three chronological events, lifecycle actions (**Pause**, **Resume**, two-step **Cancel**, **Retry from checkpoint**, **Run again**), and an async **Deploy** flow once completed.

- **Fine-tuning and training job detail pages**: Let ML engineers watch loss curves, inspect individual steps, pause or cancel jobs, and deploy checkpoints.
- **Evaluation or distillation runs**: Stream training/validation loss samples, checkpoint saves, and final metrics into a single telemetry card.
- **Self-serve customer model onboarding**: Guide workspace owners from queued hardware allocation through training completion to a copyable inference endpoint.

## When not to use

- **General multi-series charts without a job lifecycle**: Use [Line chart](/arc/line-chart) instead.
- **Short step-by-step agent runs without loss telemetry**: Use [Agent status](/arc/agent-status).
- **Multi-job index lists**: Render a compact table row per job via [Table](/arc/table) and open `TrainingRun` for the selected run.

## Usage

Install `AwAUI.Arc.Special.Ai` and register Arc theme tokens and ops controls once during application startup:

```bash
dotnet add package AwAUI.Arc.Special.Ai
```

```csharp
ArcTheme.Register();
AwA.Arc.Special.Ai.ArcSpecialAiOpsControls.Register();
// On your UIRoot mount:
ArcTheme.Attach(root);
```

### Declarative `.awaui` usage

When `Status` is `null` and `Simulation` is unset, `TrainingRun` plays its built-in 2,400-step, 3-epoch `TrainingRunSimulation` (set `Scenario="TrainingRunScenario.Oom"` to preview checkpoint rollback recovery). Configure job metadata and playback controls declaratively:

```xml
@using AwA.Arc.Special.Ai

<TrainingRun
    JobName="support-v4"
    BaseModel="llama-3.3-8b"
    DatasetName="your-org/support-tickets"
    TotalSteps="2400"
    Epochs="3"
    Scenario="TrainingRunScenario.Healthy"
    AutoPlay="true" />
```

### Programmatic C# usage

Set `TotalSteps`, `Epochs`, and `Status`, then stream updates via `Apply(TrainingRunProgress)` or `FollowAsync(IAsyncEnumerable<TrainingRunProgress>, CancellationToken)` with zero throttling required—the retained chart eases smoothly toward bursts at 60 fps with zero per-frame DOM rebuilds:

```csharp
using AwA.Arc.Special.Ai;

var run = new TrainingRun
{
    JobName = job.Name,
    Model = new TrainingRunModel("Llama 3.3 70B", ArcIcons.Sparkles),
    Details = ["LoRA r16", "8× H200"],
    Dataset = new TrainingRunDataset("org/support-tickets-48k", 48210),
    TotalSteps = job.TotalSteps,
    Epochs = job.Epochs,
    Status = TrainingRunStatus.Running,
    OnPauseRequested = () => jobApi.PauseAsync(job.Id),
    OnResumeRequested = () => jobApi.ResumeAsync(job.Id),
    OnCancelRequested = () => jobApi.CancelAsync(job.Id),
    OnRetryRequested = () => jobApi.RetryFromCheckpointAsync(job.Id),
    DeployHandler = async ct =>
    {
        var deployment = await jobApi.DeployAsync(job.Id, ct);
        return deployment.Endpoint;
    },
};

// Stream updates on the UI thread without throttling:
await run.FollowAsync(jobApi.WatchProgressAsync(job.Id, cancellationToken), cancellationToken);
```

## Examples

### Interactive OOM recovery, scrubbing & deploy

Jump across the simulated 2,400-step lifecycle to test GPU out-of-memory failure at step 940, **Retry from checkpoint** rolling back cleanly to step 800, two-step **Confirm cancel** safety, pointer/keyboard chart scrubbing, and async **Deploy** with a copyable endpoint.

<Demo name="Interactive OOM recovery, scrubbing & deploy" />

### Completed results & deploy flow

Upon entering `TrainingRunStatus.Completed`, the four rolling KPI cells crossfade at identical reserved height into completion metrics (`Train loss` with starting loss hint, `Validation loss` with best step hint, `Steps` with epoch count, and `Duration`), unlocking the **Deploy** action.

<Demo name="Completed results & deploy flow" />

### Narrow responsive card (< 440 px)

Below `440 px` card width, outer padding steps down from `20 px` to `16 px`, the validation legend label shortens to `"Val"`, the 4 KPI cells fold into a 2×2 grid, and the footer stacks actions cleanly beneath the dataset row.

<Demo name="Narrow responsive card (< 440 px)" />

## Anatomy and states

1. **Header**: Base model `24 × 24` mark (or rounded monogram when `Model.Mark` is `null`), `JobName`, model name + `Details` (`"LoRA r16 · 8× H200"`), and semantic status glyph + `160 ms` crossfading word (`Queued`, `Starting`, `Training`, `Paused`, `Completed`, `Failed`, `Cancelled`).
2. **Loss legend & dual-curve chart**: Displays latest (or scrubbed) Train and Validation loss alongside current epoch. The `176 px` retained `TrainingRunChartEngine` paints alternating epoch bands, faint raw train loss, debiased EMA-smoothed train curve, validation sample dots, pulsing live head dot, floating crosshair tooltip, and a segmented epoch progress bar along the X-axis.
3. **KPI / completion grid**: Four rolling tabular cells (`Step`, `Learning rate`, `Elapsed`, `ETA`) that crossfade in place into up to four `Metrics` upon completion with zero card height shift.
4. **Event & checkpoint log**: Displays the newest three chronological `TrainingRunEvent` entries (`Start`, `Checkpoint`, `Eval`, `Epoch`, `Info`, `Warning`, `Error`, `Done`), sliding new entries down on a `0.24 s` bounce-free spring.
5. **Footer**: Crossfading dataset (`TrainingRunDataset`), failure reason (`ErrorText`), or deployed endpoint with copy button, paired with bitmask-gated `Actions` buttons.

### Host-driven lifecycle & rollback

Action buttons emit `OnPauseRequested`, `OnResumeRequested`, `OnCancelRequested`, `OnRetryRequested`, and `OnRestartRequested`. **Cancel** requires a second confirmation click (`Confirm cancel`, active for 3 seconds) to avoid accidental termination. When rolling back to an earlier checkpoint after failure, call `RollbackLossAfter(step)` so the curve snaps back cleanly instead of easing forward.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Callbacks use standard C# delegates (`Action`, `Action<T>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

All animations run on a single `UIClock` loop with zero per-frame DOM rebuilds (except button bitmask structural changes) and respect `ArcThemeManager.MotionLevel` (or `MotionLevelOverride`):

| Change | Full | Reduced | Off |
| --- | --- | --- | --- |
| New loss sample | Chart head and segmented progress bar ease exponentially (`120 ms`) | Snaps to sample | Immediate |
| Checkpoint rollback / reset | Snaps immediately to rollback step | Immediate | Immediate |
| New log event | List slides down on a bounce-free `0.24 s` spring while new row fades in | Immediate swap | Immediate |
| Status & footer copy | Old fades out `100 ms`; new fades in `160 ms` + `2 px` rise | Immediate swap | Immediate |
| KPI counters | Tabular digit wheels roll on a spring | Immediate update | Immediate |
| Spinner & empty-chart activity | Rotating spinner and shimmering queue/startup line | Static | Static |

## Accessibility and keyboard

- Status is always conveyed by both a semantic glyph and spoken text, and failure reasons appear in both the footer and event log.
- The loss chart exposes a descriptive `aria-label` carrying the active step and both losses, and supports full keyboard scrubbing with live legend updates.
- A polite live region (`aria-live="polite"`, `aria-atomic="true"`) announces lifecycle status transitions, `Notice` messages, and deployed confirmations without flooding on individual steps.

### Keyboard interaction

| Key | Action |
| --- | --- |
| `Tab` / `Shift+Tab` | Moves focus to the interactive loss chart and across footer action buttons (**Pause**, **Resume**, **Cancel**, **Retry**, **Run again**, **Deploy**, **Copy**). |
| `ArrowLeft` / `ArrowRight` | On the focused chart, scrubs one loss sample backward or forward. |
| `Shift+ArrowLeft` / `Shift+ArrowRight` | Scrubs ten loss samples backward or forward. |
| `Home` / `End` | Jumps chart inspection to the first or latest sample. |
| `Escape` | Clears chart inspection crosshair back to live tracking. |
| `Enter` / `Space` | Activates the focused footer button (press **Cancel** twice within 3 s to confirm). |

## Responsive and performance notes

- **Responsive breakpoints**: Fluid up to `640 px`. Below `440 px` (`IsNarrow`, overridable via `ContainerWidthOverride`), outer padding reduces from `20 px` to `16 px`, the 4-column KPI grid becomes 2×2, the validation legend shortens to `"Val"`, and footer actions stack cleanly below the dataset row.
- **Zero-throttle streaming**: The chart Y-axis locks from initial samples so curves never jump mid-run, and `Apply` / `FollowAsync` update retained `DrawingSurface` layers without rebuilding the DOM.

## API reference

Public properties and callbacks on `TrainingRun`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Actions` | `TrainingRunActions` | `All` | Bitmask controlling visibility of Pause, Resume, Cancel, Retry, Restart, and Deploy. |
| `Activity` | `string?` | `null` | Activity text shown over the empty chart while `Queued` or `Starting`. |
| `AutoPlay` | `bool` | `true` | Whether the built-in simulation auto-advances on mount. |
| `BaseModel` | `string` | `"llama-3.3-8b"` | Backward-compatible base model name string; `Model` takes precedence. |
| `ContainerWidthOverride` | `double?` | `null` | Optional explicit width (px) for testing the `< 440 px` narrow layout. |
| `Dataset` | `TrainingRunDataset?` | `null` | Training dataset name, optional mark, and example count shown in the footer. |
| `DatasetName` | `string` | `"org/support-tickets-18k"` | Backward-compatible dataset name string. |
| `Elapsed` | `TimeSpan?` | `null` | Active training duration so far (excluding pauses). |
| `Epochs` | `int` | `3` | Total epochs; divides the chart into alternating bands and progress segments. |
| `ErrorText` | `string?` | `null` | Failure message shown in the footer in place of the dataset when `Failed`. |
| `Eta` | `TimeSpan?` | `null` | Estimated time remaining (prefixed with `"About"` while `Queued`). |
| `IsPaused` | `bool` | `false` | Freezes simulation clock and animations when `true`. |
| `JobName` | `string?` | `Simulation name` | Header job title; falls back to `Simulation.JobName` or `Labels.DefaultName`. |
| `Labels` | `TrainingRunLabels` | `Default` | Localization table for statuses, stats, buttons, chart ARIA names, and formatters. |
| `LearningRate` | `double?` | `null` | Current optimizer learning rate (formatted as `"1.84e-4"`). |
| `Model` | `TrainingRunModel?` | `null` | Base model identity and optional `24 px` SVG mark; takes precedence over `BaseModel`. |
| `MotionLevelOverride` | `ArcMotionLevel?` | `null` | Per-instance `Full` / `Reduced` / `Off` motion override; `null` follows `ArcThemeManager`. |
| `Notice` | `string?` | `null` | One-off polite live-region announcement message. |
| `Scenario` | `TrainingRunScenario` | `Healthy` | Controls whether `Simulation` runs to completion (`Healthy`) or hits a recoverable OOM at step 940 (`Oom`). |
| `Simulation` | `TrainingRunSimulation?` | `CreateDefault()` | Simulated job played while `Status` is `null`; set explicitly to `null` for an empty queued card. |
| `Status` | `TrainingRunStatus?` | `null` | Explicit job lifecycle state (`Queued`, `Running`, `Paused`, `Completed`, `Failed`, `Cancelled`). |
| `Step` | `int` | `0` | Completed optimizer steps. |
| `TotalSteps` | `int` | `1200` | Total optimizer steps; fixes the chart X-axis from sample 0. |
| `Curve` | `IReadOnlyList<TrainingRunLossPoint>?` | `null` | Backward-compatible loss curve samples list (oldest first). |
| `Details` | `IReadOnlyList<string>?` | `["LoRA r16", "8× H200"]` | Short facts joined by middle dots in the header subtitle. |
| `Events` | `IReadOnlyList<TrainingRunEvent>?` | `null` | Chronological event log (oldest first; newest 3 render on top). |
| `Loss` | `IReadOnlyList<TrainingRunLossPoint>?` | `null` | Alias for `Curve` storing ordered loss samples. |
| `Metrics` | `IReadOnlyList<TrainingRunMetric>?` | `null` | Up to 4 completion results replacing live KPI cells on completion (auto-computed if `null`). |
| `DeployHandler` | `Func<CancellationToken, Task<string?>>?` | `null` | Async deploy handler returning an endpoint URL; cancelled on unmount or status exit. |
| `OnCancelRequested` | `Action?` | `null` | Invoked after the second confirmation click on **Cancel**. |
| `OnCopyEndpoint` | `Action<string>?` | `null` | Invoked when the user copies the deployed endpoint URL. |
| `OnDeploy` | `Action?` | `null` | Invoked when **Deploy** is triggered. |
| `OnDeployed` | `Action<string?>?` | `null` | Invoked when `DeployHandler` (or simulation) finishes with the endpoint URL. |
| `OnInspectedChanged` | `Action<int?>?` | `null` | Invoked when chart crosshair inspection changes step index (`null` when cleared). |
| `OnPauseRequested` | `Action?` | `null` | Invoked when the user clicks **Pause**. |
| `OnReady` | `Action<TrainingRun>?` | `null` | Invoked once on mount with the live `TrainingRun` instance. |
| `OnRestartRequested` | `Action?` | `null` | Invoked when the user clicks **Run again**. |
| `OnResumeRequested` | `Action?` | `null` | Invoked when the user clicks **Resume**. |
| `OnRetryRequested` | `Action?` | `null` | Invoked when the user clicks **Retry from checkpoint**. |
| `OnStatusChanged` | `Action<TrainingRunStatus>?` | `null` | Invoked whenever the effective status changes. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the root. |
| `Rest` | `AttributeDictionary?` | `null` | Unmatched attributes forwarded to the rendered root element. |

## Supporting types

### `ArcMotionLevel` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Full` | `0` | Full chart easing, spring log slides, rolling digit wheels, and shimmers. |
| `Reduced` | `1` | Reduced motion: immediate updates without springs or shimmers. |
| `Off` | `2` | Motion disabled: all telemetry and transitions snap immediately. |

### `TrainingRunActions` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `None` | `0` | Hides all action buttons for a read-only monitor card. |
| `Pause` | `1` | Enables **Pause** while `Running`. |
| `Resume` | `2` | Enables **Resume** while `Paused`. |
| `Cancel` | `4` | Enables two-step **Cancel** while `Queued`, `Running`, or `Paused`. |
| `Retry` | `8` | Enables **Retry from checkpoint** while `Failed`. |
| `Restart` | `16` | Enables **Run again** while `Completed`, `Failed`, or `Cancelled`. |
| `Deploy` | `32` | Enables **Deploy** while `Completed` (when `DeployHandler`, `OnDeploy`, or simulation is present). |
| `All` | `63` | Enables all lifecycle and deploy buttons. |

### `TrainingRunDataset` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Name` | `string` | `—` | Dataset identifier shown in the footer (e.g. `"org/support-tickets-48k"`). |
| `Examples` | `int?` | `null` | Optional example count formatted beside `Name`; `null` omits the count. |
| `Mark` | `SvgDocument?` | `null` | Optional `14 px` SVG mark; `null` draws a database glyph or monogram. |

### `TrainingRunEvent` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Id` | `string` | `—` | Unique event identifier within the run; new top entries animate down on a spring. |
| `Kind` | `TrainingRunEventKind` | `—` | Semantic icon category for the log row. |
| `Label` | `string` | `—` | Concise single-line event description. |
| `Step` | `int?` | `null` | Optimizer step associated with the event. |
| `Message` | `string` | `—` | Backward-compatible alias for `Label`. |
| `IsWarning` | `bool` | `false` | Backward-compatible helper checking whether `Kind` is `Warning`. |

### `TrainingRunEventKind` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Start` | `0` | Job started or resumed training. |
| `Checkpoint` | `1` | Model checkpoint saved to storage. |
| `Eval` | `2` | Validation evaluation pass completed. |
| `Epoch` | `3` | Training epoch boundary reached. |
| `Info` | `4` | Neutral informational log entry. |
| `Warning` | `5` | Non-fatal warning such as gradient clipping or loss spike. |
| `Error` | `6` | Fatal error that halted the run. |
| `Done` | `7` | Training run completed successfully. |

### `TrainingRunLabels` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `DefaultName` | `string` | `"Fine-tuning job"` | Fallback title when neither `JobName` nor `Simulation.JobName` is set. |
| `Queued` | `string` | `"Queued"` | Status label while waiting for compute allocation. |
| `Starting` | `string` | `"Starting"` | Status label while running before the first loss sample arrives. |
| `Training` | `string` | `"Training"` | Status label while actively training. |
| `Paused` | `string` | `"Paused"` | Status label while paused. |
| `Completed` | `string` | `"Completed"` | Status label upon completion. |
| `Failed` | `string` | `"Failed"` | Status label after a failure. |
| `Cancelled` | `string` | `"Cancelled"` | Status label after user cancellation. |
| `Deployed` | `string` | `"Deployed"` | Live-region announcement emitted when deployment finishes. |
| `WaitingInQueue` | `string` | `"Waiting in queue"` | Empty-chart overlay text while `Queued` without custom `Activity`. |
| `StartingUp` | `string` | `"Starting up"` | Empty-chart overlay text while `Starting` without custom `Activity`. |
| `Train` | `string` | `"Train"` | Legend label for training loss. |
| `Validation` | `string` | `"Validation"` | Legend label for validation loss in wide mode. |
| `ValidationShort` | `string` | `"Val"` | Compact validation legend label below `440 px`. |
| `Step` | `string` | `"Step"` | Label for the Step KPI cell. |
| `LearningRate` | `string` | `"Learning rate"` | Label for the Learning rate KPI cell. |
| `Elapsed` | `string` | `"Elapsed"` | Label for the Elapsed time KPI cell. |
| `Eta` | `string` | `"ETA"` | Label for the ETA KPI cell. |
| `About` | `string` | `"About"` | Prefix before ETA while the run is queued. |
| `Missing` | `string` | `"—"` | Placeholder for unavailable KPI values. |

### `TrainingRunLossPoint` (record)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Step` | `int` | `—` | Optimizer step index for the sample. |
| `Train` | `double?` | `—` | Training loss at `Step`, or `null` for validation-only points. |
| `Validation` | `double?` | `null` | Validation loss at `Step`, or `null` if no eval ran at that step. |
| `TrainLoss` | `double` | `—` | Backward-compatible non-nullable alias for `Train`. |
| `ValidationLoss` | `double?` | `null` | Backward-compatible alias for `Validation`. |

### `TrainingRunMetric` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Label` | `string` | `—` | Metric title shown in the completion summary cell. |
| `Value` | `string` | `—` | Formatted metric value (e.g. `"0.468"`). |
| `Hint` | `string?` | `null` | Optional secondary note below `Value` (e.g. `"best at 2,100"`). |

### `TrainingRunModel` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Name` | `string` | `—` | Display name of the base model (e.g. `"Llama 3.3 70B"`). |
| `Mark` | `SvgDocument?` | `null` | Optional `24 px` SVG mark; `null` draws a rounded monogram badge. |
| `MarkColor` | `Color?` | `null` | Optional explicit color override for `Mark`. |

### `TrainingRunScenario` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Healthy` | `0` | Simulates a smooth 3-epoch, 2,400-step run to completion. |
| `Oom` | `1` | Simulates an out-of-memory failure at step 940 to demonstrate checkpoint rollback and retry. |

### `TrainingRunSimulation` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `JobName` | `string?` | `null` | Simulated job or output model name. |
| `Model` | `TrainingRunModel?` | `null` | Simulated base model identity and mark. |
| `Details` | `IReadOnlyList<string>?` | `null` | Short method and hardware summary chips. |
| `Dataset` | `TrainingRunDataset?` | `null` | Simulated training dataset metadata. |
| `Hardware` | `string?` | `null` | Hardware label named in queue/startup messages (defaults to `"GPUs"`). |
| `Endpoint` | `string?` | `null` | Inference endpoint URL returned by simulated deploy. |

### `TrainingRunStatus` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Queued` | `0` | Waiting for hardware allocation; empty chart and `"About …"` ETA. |
| `Running` | `1` | Actively training; shows startup shimmer until the first loss sample arrives. |
| `Paused` | `2` | Paused by the user; **Resume** continues from the current step. |
| `Completed` | `3` | Training finished; completion metrics replace live KPIs and **Deploy** unlocks. |
| `Failed` | `4` | Halted by an error; footer displays `ErrorText` and **Retry from checkpoint**. |
| `Cancelled` | `5` | Stopped by the user via two-step **Cancel** confirmation. |

## Related

- [Agent status](/arc/agent-status): Compact live activity pill for an active agent run.
- [Tool call](/arc/tool-call): Expandable structured tool invocation arguments and result card.
- [Line chart](/arc/line-chart): General-purpose multi-series line chart without job controls.
- [Copy button](/arc/copy-button): One-click copy button with inline check confirmation.
- [Table](/arc/table): Compact index table for browsing many training jobs at once.

## Source

- `src/AwA.Arc.Special.Ai.Ops/Ai/TrainingRun.cs`
- NuGet package: `AwAUI.Arc.Special.Ai`
