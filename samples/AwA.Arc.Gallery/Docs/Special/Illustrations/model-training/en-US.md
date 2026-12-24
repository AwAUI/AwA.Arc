---
title: "Model training"
summary: "A neural network trains on batches of data: signals pass forward, error dashes travel backward to thicken useful connections, the loss curve falls, and held-out evaluation checks the score."
---

<Demo name="ModelTraining" />

## When to use

`ModelTraining` illustrates how a neural network learns across five looping steps (`~21.45s` per run at `Speed = 1`). A batch sheet flies off the training data stack into the input layer rendered on 2.5D perspective plates. Signals propagate forward through hidden layers to update class probabilities; error dashes then travel backward, strengthening each useful connection as the loss point descends along the curve and the epoch readout advances. Finally, held-out samples run once through the trained model to score accuracy against a target threshold. All layers, losses, and scores are illustrative.

- **AI product landing pages**: Explain training, fine-tuning, and held-out validation at a glance without dense equations.
- **ML documentation and courses**: Introduce mini-batches, forward/backward passes, learning rate updates, epochs, and overfitting prevention using held-out evaluation.
- **Presentations and demos**: Runs as a self-contained ~21-second loop with interactive step-bar navigation and pointer-hover slow motion (`0.6×`).

## When not to use

- **Streaming live training metrics**: Use [Training run](/arc/training-run) or [Line chart](/arc/line-chart) to plot real loss and accuracy telemetry from an active job.
- **Data ingestion pipelines**: Use [Data flow](/arc/data-flow) to show records moving through ETL or streaming stages.
- **Unqualified benchmarks**: Explicitly state in surrounding copy when sample accuracies or loss curves are illustrative rather than measured model results.

## Usage

Install `AwAUI.Arc.Special` and register the theme and Special visuals controls once at startup:

```bash
dotnet add package AwAUI.Arc.Special
```

```csharp
ArcTheme.Register();
AwA.Arc.Special.ArcSpecialVisualsControls.Register();
// On your UIRoot mount:
ArcTheme.Attach(root);
```

With no properties set, `ModelTraining` trains a `3-4-4-2` Cat vs. Dog classifier over `12` epochs (`12,800` training samples, `1,600` held-out samples, loss `0.69 → 0.08`) and passes a `90%` target with `94.2%` accuracy.

```xml
@using AwA.Arc.Special

<ModelTraining InputCount="4"
               Samples="48000"
               HeldOutSamples="6000"
               BatchSize="64"
               Epochs="20"
               Accuracy="88.6"
               Target="92" />
```

Customize `ClassNames`, `LossValues`, `Labels`, and `OnIterationCompleted` in C# to model your own task (such as a spam filter missing its accuracy target):

```csharp
using AwA.Arc.Special;

var training = new ModelTraining
{
    InputCount = 4,
    Samples = 48000,
    HeldOutSamples = 6000,
    BatchSize = 64,
    Epochs = 20,
    Accuracy = 88.6,
    Target = 92,
    ClassNames = ["Spam", "Inbox"],
    Labels = new ModelTrainingLabels { Unit = "emails" },
    LossValues = [1.12, 0.71, 0.52, 0.44, 0.4, 0.38, 0.37],
    OnIterationCompleted = e => Console.WriteLine($"Step {e.Iteration}: loss {e.Loss:0.00}"),
};
```

### The five steps

| Step | What happens |
| --- | --- |
| `Batch` | A batch sheet lifts from the training data stack and drops into the input layer, lighting up input units. |
| `Forward` | Signals travel forward across every layer connection while output class probabilities update. |
| `Backward` | Error dashes flow backward, thickening useful connections as the loss point advances down the curve. |
| `Epochs` | Subsequent batches stream across epochs; important weights accentuate while unused ones stay light. |
| `Evaluate` | Held-out data passes through once; accuracy counts up and settles as `Passed` or `Below target`. |

### Interactive controls and imperative methods

- **Step bar**: Play/Pause and jump directly to any of the five steps (`GoToStep(int)`). While playing, jumping continues from that step; while paused, it displays that step's still frame. Set `DefaultStep` (`0..4`) to start on a specific step before playing, or `-1` (default) to display the evaluated frame prior to starting.
- **Hover inspection**: Resting a mouse pointer on a data stack or network layer (`ModelTrainingRegion`) displays a detail pill and smoothly slows playback to `0.6×` (`HoverRate`) via a critically damped spring.
- **Imperative API**: Capture the instance via `OnReady` to call `Play()`, `Pause()`, `TogglePlay()`, `Restart()`, `StepForward()`, `GoToStep(int)`, `SeekStoryTime(double)`, or `SetHoveredRegion(ModelTrainingRegion)`.

### Composition and design tokens

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Style` applies inline styles, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`.

Tokens referenced by this component: `--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`.

## Responsive behavior

- **Wide (`≥ 720px`, `WideWidth`)**: The loss chart and evaluation readouts sit in a `232px` column beside the 2.5D network diagram.
- **Stacked (`< 720px`)**: The loss chart and readouts stack cleanly below the network diagram.
- **Compact (`< 600px`, `CompactWidth`)**: The step bar condenses to step numbers (`1..5`) and the caption prefixes the active step name.
- **Narrow (`< 480px`, `ModelTrainingNetwork.NarrowWidth`)**: The training and held-out data stacks move side-by-side above the network, and class probabilities stack beneath their class names. Pass `WidthHint` in fixed containers to avoid first-frame jumps.

## Motion

- Driven by AwAUI's `UIClock` and painted onto a `DrawingSurface` with zero per-frame DOM rebuilds.
- Each full loop takes `~21.45s` at `Speed = 1`, including a `0.8s` seamless reset back to untrained weights at the start of each cycle.
- Under **Reduced** or **Off** motion (`ArcThemeManager.MotionLevel` or `MotionLevelOverride`), the play button hides and the card opens directly on the finished evaluation frame; clicking any step in the step bar displays that step's still frame immediately.

## Accessibility and keyboard

- Root uses `role="group"` named by `Title`; the diagram uses `role="img"` with a generated description summarizing classes, dataset sizes, epochs, and target accuracy (overridable via `Description`).
- The step bar exposes each step button as `"Step N of 5: <Name>"` alongside a polite live region announcing step captions when the user steps or selects a stage.
- Evaluation status always pairs color with explicit numeric readouts and status tags (`Pending`, `Scoring`, `Passed`, `Below target`).

| Key | Action |
| --- | --- |
| `Tab` / `Shift+Tab` | Move between the Play/Pause button and the five step buttons |
| `Enter` / `Space` | Toggle Play/Pause or jump to the focused step |

## API reference

Public properties and callbacks on `ModelTraining`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Accent` | `Color?` | `null` | Optional accent color override for signals, error dashes, learned weights, loss curve, and active step. |
| `Accuracy` | `double` | `94.2` | Evaluation accuracy achieved on held-out samples in percent. |
| `AreControlsVisible` | `bool` | `true` | Shows or hides the footer step bar and Play/Pause button. |
| `AutoPlay` | `bool` | `true` | Starts playback automatically on mount in Full motion. |
| `BatchSize` | `int` | `32` | Number of samples per batch shown in captions and stack details. |
| `DefaultStep` | `int` | `-1` | Step (`0..4`) shown before playing; `-1` shows the finished model before starting from step `0`. |
| `Description` | `string?` | `null` | Custom accessible diagram description; `null` generates one from classes and metrics. |
| `Epochs` | `int` | `12` | Total training epochs (`1..9999`). |
| `HeldOutSamples` | `int` | `1600` | Sample count in the held-out validation dataset. |
| `InputCount` | `int` | `3` | Number of units in the input layer (`2..5`). |
| `IsCaptionVisible` | `bool` | `true` | Shows or hides the explanatory caption sentence beneath the step bar. |
| `Labels` | `ModelTrainingLabels` | `ModelTrainingLabels` | Localization strings for steps, layers, sample units, and evaluation states. |
| `LearningRate` | `double` | `0.05` | Step size (`0.0001..1`) controlling how fast weights converge. |
| `LossFrom` | `double` | `0.69` | Initial loss value at the start of the parametric loss curve. |
| `LossTo` | `double` | `0.08` | Final loss value at the end of the parametric loss curve. |
| `MotionLevelOverride` | `ArcMotionLevel?` | `null` | Optional per-instance motion level override (e.g., `ArcMotionLevel.Reduced`). |
| `Samples` | `int` | `12800` | Sample count in the training dataset stack. |
| `Speed` | `double` | `1` | Story playback speed multiplier (`0` holds still). |
| `StepCount` | `int` | `6` | Number of training batch steps illustrated (`2..20`). |
| `Target` | `double` | `90` | Target accuracy percentage required for evaluation to pass. |
| `TargetAccuracy` | `double` | `0.9` | Legacy target accuracy (`0..1` fraction or `0..100` percent); overrides `Target` when set. |
| `Title` | `string` | `"Model training"` | Accessible card heading. |
| `WidthHint` | `float?` | `null` | Optional initial width hint (e.g., `440`) for immediate stacked/compact layout sizing. |
| `ClassNames` | `IReadOnlyList<string>?` | `null` | Two output class labels shown beside the output layer (defaults to `Cat` and `Dog`). |
| `HiddenUnits` | `IReadOnlyList<int>?` | `null` | Unit counts for the two hidden layers (`2..6` each; defaults to `[4, 4]`). |
| `LossValues` | `IReadOnlyList<double>?` | `null` | Explicit loss curve values (minimum 2); `null` renders a smooth curve from `LossFrom` to `LossTo`. |
| `OnFinished` | `Action?` | `null` | Invoked at the end of every completed training loop. |
| `OnIterationCompleted` | `Action<ModelTrainingIterationEventArgs>?` | `null` | Invoked after each training step's weight update with step number and loss. |
| `OnPhaseChanged` | `Action<ModelTrainingPhase, int>?` | `null` | Invoked when the active `ModelTrainingPhase` or epoch changes. |
| `OnReady` | `Action<ModelTraining>?` | `null` | Invoked on mount with the live `ModelTraining` instance for imperative control. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `Style` | `string?` | `null` | Additional inline style declarations applied to the component root. |
| `CaptionText` | `string` | `—` | Read-only caption sentence for `CurrentStep`. |
| `CurrentLoss` | `double` | `—` | Read-only current loss value along the curve. |
| `CurrentStep` | `int` | `—` | Read-only zero-based index (`0..4`) of the active step. |
| `HoveredRegion` | `ModelTrainingRegion` | `—` | Read-only region currently under the pointer. |
| `IsFinished` | `bool` | `—` | Read-only flag indicating whether the current run reached evaluation completion. |
| `IsPlaying` | `bool` | `—` | Read-only playback state. |
| `Iteration` | `int` | `—` | Read-only 1-based current training step index. |
| `LastAnnouncement` | `string` | `—` | Read-only most recent accessibility live-region announcement. |
| `LayerSizes` | `int[]` | `—` | Read-only array of `[InputCount, Hidden1, Hidden2, 2]`. |
| `PaceRate` | `double` | `—` | Read-only effective pace multiplier including hover slowdown. |
| `Phase` | `ModelTrainingPhase` | `—` | Read-only current fine-grained training phase. |
| `RenderTime` | `double` | `—` | Read-only story clock time rendered (respects `DefaultStep` before playback). |
| `StoryTime` | `double` | `—` | Read-only current story clock position in seconds. |

## Supporting types

### `ArcMotionLevel` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Full` | `0` | Full flying batch sheets, forward/backward pulses, and hover spring slowdown. |
| `Reduced` | `1` | Reduced motion: opens on the finished evaluation still frame; step bar jumps in place. |
| `Off` | `2` | Motion disabled: all step transitions and readouts snap instantaneously. |

### `ModelTrainingIterationEventArgs` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Iteration` | `int` | `—` | The 1-based training step whose weight update finished. |
| `Loss` | `double` | `—` | Loss value recorded immediately after that weight update. |

### `ModelTrainingLabels` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Steps` | `string[]` | `—` | Names of the five steps in order: batch, forward pass, backward pass, epochs, evaluate. |
| `StepsName` | `string` | `—` | Accessible name for the footer step-bar group. |
| `StepName` | `Func<int, int, string, string>` | `—` | Accessible button formatter `(stepOneBased, totalSteps, name)`. |
| `TrainingSet` | `string` | `"Training data"` | Heading for the training dataset stack. |
| `HeldOutSet` | `string` | `"Held-out data"` | Heading for the held-out evaluation stack. |
| `Unit` | `string` | `"photos"` | Noun appended after sample counts (e.g., `"12,800 photos"`, `"48,000 emails"`). |
| `SampleCount` | `Func<int, string, string>` | `—` | Formatter combining `(count, Unit)` beneath each dataset stack. |
| `Input` | `string` | `"Input"` | Label for the input network layer. |
| `Hidden` | `string` | `"Hidden"` | Label for the hidden network layers. |
| `Output` | `string` | `"Output"` | Label for the output layer. |
| `LossCurve` | `string` | `"Loss"` | Heading above the live loss curve chart. |
| `Epoch` | `string` | `"Epoch"` | Heading for the epoch counter readout. |
| `NoBatch` | `string` | `—` | Subtitle under the loss readout before the first batch completes. |
| `StartedAt` | `Func<double, string>` | `—` | Subtitle formatter showing the initial measured loss. |
| `EpochOf` | `Func<int, string>` | `—` | Subtitle formatter displaying total epoch count. |
| `Validation` | `Func<double, string>` | `—` | Label for the held-out validation marker on the loss chart. |
| `Evaluation` | `string` | `"Evaluation"` | Row heading for the held-out evaluation score. |
| `TargetReadout` | `Func<double, string>` | `—` | Subtitle formatter displaying the target accuracy threshold. |
| `Pending` | `string` | `"Pending"` | Evaluation badge text before held-out scoring begins. |
| `Scoring` | `string` | `"Scoring"` | Evaluation badge text while held-out samples run. |

### `ModelTrainingPhase` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Ready` | `0` | Initial idle state before playback starts. |
| `Batch` | `1` | A batch sheet leaves the training data stack for the input layer. |
| `Forward` | `2` | Signals travel forward through the layers to produce class probabilities. |
| `Loss` | `3` | Prediction is compared with the target label to compute loss. |
| `Backward` | `4` | Error dashes flow backward, strengthening useful layer connections. |
| `Update` | `5` | Weights step toward trained values and the loss point advances along the curve. |
| `Done` | `6` | Training and evaluation completed for the current loop. |
| `Epochs` | `7` | Subsequent batches stream over multiple epochs as loss declines. |
| `Evaluate` | `8` | Held-out samples pass through once and are scored against `Target`. |
| `BatchInput` | `1` | Backwards-compatible alias for `Batch`. |
| `ForwardPass` | `2` | Backwards-compatible alias for `Forward`. |
| `ComputeLoss` | `3` | Backwards-compatible alias for `Loss`. |
| `Backprop` | `4` | Backwards-compatible alias for `Backward`. |

### `ModelTrainingRegion` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `None` | `0` | No region is currently hovered. |
| `TrainingSet` | `1` | The training dataset stack on the left. |
| `HeldOutSet` | `2` | The held-out validation dataset stack. |
| `Layer0` | `3` | The input layer plate (`InputCount` units). |
| `Layer1` | `4` | The first hidden layer plate. |
| `Layer2` | `5` | The second hidden layer plate. |
| `Layer3` | `6` | The output layer plate (two class units). |
| `Layer4` | `7` | Reserved extra layer slot for extended network configurations. |

## Related

- [Training run](/arc/training-run): Live fine-tuning job monitor with real telemetry metrics and checkpoints.
- [Line chart](/arc/line-chart): Plot real measured training and validation loss curves.
- [Data flow](/arc/data-flow): Visualize records moving across pipeline processing stages.
- [Mixture of experts](/arc/mixture-of-experts): Sparse MoE token routing inside a forward pass.

## Source

- `src/AwA.Arc.Special.Visuals/Illustrations/ModelTraining.cs`
- NuGet package: `AwAUI.Arc.Special`
