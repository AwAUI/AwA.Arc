---
title: "Model training"
summary: "Live loss curve & gradient descent step training diagram."
---

<Demo name="ModelTraining" />

## When to use

`ModelTraining` — Live loss curve & gradient descent step training diagram.

- Use when you need live loss curve & gradient descent step training diagram.
- **Signature brand interactions**: add tactile glass, dock magnification, physics particles, or kinetic surfaces sparingly to hero flows.
- **High-craft product showcases**: elevate marketing pages, onboarding moments, or interactive explorers without breaking dark/light tokens.

## When not to use

- Do not choose this only for visual novelty when a simpler sibling primitive or block satisfies the same user intent.

## Usage

Install `AwAUI.Arc.Special` and make sure Arc theme tokens and controls are registered once during application startup:

```bash
dotnet add package AwAUI.Arc.Special
```

```csharp
ArcTheme.Register();
AwA.Arc.Special.ArcSpecialVisualsControls.Register();
// On your UIRoot mount:
ArcTheme.Attach(root);
```

## Anatomy and states

`ModelTraining` renders custom geometry through AwAUI's retained drawing surface (`DrawingSurface` / `PaintSurface`), updating automatically when theme tokens or DPI change.

### Composition and shell properties

All AwA.Arc controls share AwAUI composition hooks: `Class` merges Tailwind/Arc utility classes onto the root, `Rest` forwards unmatched attributes, `Ref` exposes the mounted `Element`, and `Children` accepts a `NodeList`. Events are standard C# delegate callbacks (`Action`, `Action<T>`, `Func<Task>`).

### Design tokens

Tokens referenced by this component and its package stylesheet:

`--arc-accent`, `--arc-accent-foreground`, `--arc-accent-strong`, `--arc-accent-subtle`, `--arc-background`, `--arc-border`, `--arc-border-strong`, `--arc-border-subtle`, `--arc-control-glyph`, `--arc-control-on`, `--arc-control-on-subtle`, `--arc-foreground`, `--arc-scrim`, `--arc-surface`

## Motion

- An animated illustration of how a model learns, ported 1:1 from official `AwA.Arc.ModelTraining`, told in five steps that loop seamlessly (about 21.45 s at speed 1).
- A step bar with play and pause replays the story or jumps to any step; a caption explains the current step; resting a pointer on a data stack or layer shows a detail pill and slows playback via a critically damped spring.
- Under reduced motion it shows the finished run as a still frame.
- Honors `ArcThemeManager.MotionLevel`: **Full** plays spring/transition motion, **Reduced** falls back to short crossfades without spatial movement, and **Off** snaps immediately.
- Drives time-based animations through AwAUI's `UIClock` so timing stays deterministic across desktop, headless tests, and browser frames.

## Accessibility and keyboard

- **Semantic roles**: `group`, `img`.
- **ARIA attributes**: `aria-label`.
- Provide a descriptive `aria-label` (via `Rest` or `Attributes`) whenever a trigger uses an icon without visible text.

## Responsive and performance notes

- **Responsive**: A step bar with play and pause replays the story or jumps to any step; a caption explains the current step; resting a pointer on a data stack or layer shows a detail pill and slows playback via a critically damped spring.
- **Performance**: Rendered natively via DrawingSurface + InvalidatePaint with zero per-frame DOM rebuilds.

## API reference

Public properties and callbacks on `ModelTraining`:

| Property | Type | Default | Description |
| --- | --- | --- | --- |
| `Accent` | `Color?` | `null` | Optional accent color override for signals, error dashes, learned weights, loss curve, and current step. |
| `Accuracy` | `double` | `94.2` | The accuracy on the held-out data in percent (default 94.2). |
| `AreControlsVisible` | `bool` | `true` | Shows the step bar and play/pause button (default true). |
| `AutoPlay` | `bool` | `true` | Starts the story automatically in full motion (default true). |
| `BatchSize` | `int` | `32` | The samples per batch, named in the batch caption and training data detail (default 32). |
| `DefaultStep` | `int` | `-1` | The step (0 to 4) shown before the story plays and where playing starts; -1 (default) shows the finished, evaluated model and plays from the start. |
| `Description` | `string?` | `null` | Optional custom accessible description; null builds one from the classes and numbers. |
| `Epochs` | `int` | `12` | The epochs the story trains for (1 to 9999, default 12). |
| `HeldOutSamples` | `int` | `1600` | The samples in the held-out data (default 1,600). |
| `InputCount` | `int` | `3` | The units of the input layer, one per feature (2 to 5, default 3). |
| `IsCaptionVisible` | `bool` | `true` | Shows the sentence under the step bar explaining the current step (default true). |
| `Labels` | `ModelTrainingLabels` | `ModelTrainingLabels` | Label and localization strings consumed by the component. |
| `LearningRate` | `double` | `0.05` | How far each update moves the weights toward their trained values (0.0001..1, default 0.05). |
| `LossFrom` | `double` | `0.69` | The loss after the first batch, where the curve starts (default 0.69). |
| `LossTo` | `double` | `0.08` | The loss after the last epoch, where the curve ends (default 0.08). |
| `MotionLevelOverride` | `ArcMotionLevel?` | `null` | Optional motion level override (used by Reduced motion showcase demos and tests). |
| `Samples` | `int` | `12800` | The samples in the training data, shown under its stack (default 12,800). |
| `Speed` | `double` | `1` | Story playback speed multiplier (0 holds still, default 1.0). |
| `StepCount` | `int` | `6` | How many training steps (batches) the story shows (2 to 20, default 6). |
| `Target` | `double` | `90` | The accuracy the evaluation must reach in percent (default 90). |
| `TargetAccuracy` | `double` | `0.9` | Backwards-compatible target accuracy (0..1 fraction or 0..100 percent); when explicitly set, overrides Target. |
| `Title` | `string` | `"Model training"` | Accessible title of the illustration (default "Model training"). |
| `WidthHint` | `float?` | `null` | Optional initial width hint (e.g., 520 or 380) to render stacked/compact/narrow layouts immediately. |
| `ClassNames` | `IReadOnlyList<string>?` | `null` | The two classes the model learns to tell apart, shown beside the output layer (default Cat and Dog). |
| `HiddenUnits` | `IReadOnlyList<int>?` | `null` | The units of the two hidden layers, each 2 to 6 (default 4 and 4). |
| `LossValues` | `IReadOnlyList<double>?` | `null` | Custom loss curve values spread evenly over training (at least two); null draws the parametric curve from LossFrom to LossTo. |
| `OnFinished` | `Action?` | `null` | Callback raised at the end of every completed training run. |
| `OnIterationCompleted` | `Action<ModelTrainingIterationEventArgs>?` | `null` | Callback raised when a training step's weight update finishes, with step number and resulting loss. |
| `OnPhaseChanged` | `Action<ModelTrainingPhase, int>?` | `null` | Backwards-compatible callback raised when the active phase or epoch changes. |
| `OnReady` | `Action<ModelTraining>?` | `null` | Callback raised once mounted so host demos and tests can inspect or drive the illustration. |
| `Class` | `string?` | `null` | Additional Tailwind/Arc utility classes merged onto the component root. |
| `Rest` | `AttributeDictionary?` | `null` | Captured unmatched attributes forwarded to the rendered root element. |
| `Style` | `string?` | `null` | Additional inline style declarations applied to the component root. |
| `CaptionText` | `string` | `not extracted` | Read-only caption text state exposed by the component. |
| `CurrentLoss` | `double` | `not extracted` | Read-only current loss state exposed by the component. |
| `CurrentStep` | `int` | `not extracted` | Read-only current step state exposed by the component. |
| `HoveredRegion` | `ModelTrainingRegion` | `not extracted` | Read-only hovered region state exposed by the component. |
| `IsFinished` | `bool` | `not extracted` | Read-only is finished state exposed by the component. |
| `IsPlaying` | `bool` | `not extracted` | Read-only is playing state exposed by the component. |
| `Iteration` | `int` | `not extracted` | Read-only iteration state exposed by the component. |
| `LastAnnouncement` | `string` | `not extracted` | Read-only last announcement state exposed by the component. |
| `LayerSizes` | `int[]` | `not extracted` | The layer sizes: inputs, the two hidden layers, two outputs. |
| `PaceRate` | `double` | `not extracted` | Read-only pace rate state exposed by the component. |
| `Phase` | `ModelTrainingPhase` | `not extracted` | Read-only phase state exposed by the component. |
| `RenderTime` | `double` | `not extracted` | The run time the diagram shows: the still of the default step before the story has started. |
| `StoryTime` | `double` | `not extracted` | Read-only story time state exposed by the component. |

## Supporting types

### `ArcMotionLevel` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Full` | `0` | Full spring physics and transitions. |
| `Reduced` | `1` | Reduced motion: quick fades, no scale/stretch springs. |
| `Off` | `2` |  |

### `ModelTrainingIterationEventArgs` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Iteration` | `int` | `—` | The training step whose weight update finished, from 1. |
| `Loss` | `double` | `—` | The loss after that update. |

### `ModelTrainingLabels` (class)

| Member | Type | Default | Description |
| --- | --- | --- | --- |
| `Steps` | `string[]` | `—` | The names of the five steps in the step bar, in order: batch, forward pass, backward pass, epochs, evaluate. |
| `StepsName` | `string` | `—` | The step bar's accessible name. |
| `StepName` | `Func<int, int, string, string>` | `—` | A step button's accessible name; arguments are the step (from 1), step count, and name. |
| `TrainingSet` | `string` | `—` | The training data stack's name. |
| `HeldOutSet` | `string` | `—` | The held-out data stack's name. |
| `Unit` | `string` | `—` | What one sample is; it follows every sample count ("12,800 photos"). |
| `SampleCount` | `Func<int, string, string>` | `—` | A sample count under a stack; arguments are the count and Unit. |
| `Input` | `string` | `—` | The input layer's name. |
| `Hidden` | `string` | `—` | A hidden layer's name. |
| `Output` | `string` | `—` | The output layer's name. |
| `LossCurve` | `string` | `—` | The loss readout's label. |
| `Epoch` | `string` | `—` | The epoch readout's label. |
| `NoBatch` | `string` | `—` | The line under the loss before the first batch has been measured. |
| `StartedAt` | `Func<double, string>` | `—` | The line under the loss once training runs; argument is the first loss. |
| `EpochOf` | `Func<int, string>` | `—` | The line under the epoch; argument is the number of epochs. |
| `Validation` | `Func<double, string>` | `—` | The validation point's label on the loss chart; argument is its loss. |
| `Evaluation` | `string` | `—` | The evaluation row's name. |
| `TargetReadout` | `Func<double, string>` | `—` | The line under the evaluation; argument is the target accuracy in percent. |
| `Pending` | `string` | `—` | The evaluation tag before the held-out data runs. |
| `Scoring` | `string` | `—` | The evaluation tag while the held-out data runs. |

### `ModelTrainingPhase` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `Ready` | `0` | Nothing has happened yet. |
| `Batch` | `1` | A batch leaves the training data for the input layer. |
| `Forward` | `2` | The batch flows forward through the layers to a prediction. |
| `Loss` | `3` | The loss after that update. |
| `Backward` | `4` | The error flows backward, strengthening the connections it passes. |
| `Update` | `5` | The weights take their step and the loss moves along the curve. |
| `Done` | `6` | The run has ended (shown as the finished, evaluated model). |
| `Epochs` | `7` | Batch after batch over the epochs; the loss falls along the curve. |
| `Evaluate` | `8` | The held-out data runs through the trained model once and is scored against the target. |
| `BatchInput` | `1` | Backwards-compatible alias for Batch. |
| `ForwardPass` | `2` | Backwards-compatible alias for Forward. |
| `ComputeLoss` | `3` | Backwards-compatible alias for Loss. |
| `Backprop` | `4` | Backwards-compatible alias for Backward. |

### `ModelTrainingRegion` (enum)

| Member | Value | Description |
| --- | --- | --- |
| `None` | `0` |  |
| `TrainingSet` | `1` | The training data stack's name. |
| `HeldOutSet` | `2` | The held-out data stack's name. |
| `Layer0` | `3` |  |
| `Layer1` | `4` |  |
| `Layer2` | `5` |  |
| `Layer3` | `6` |  |
| `Layer4` | `7` |  |

## Related

- [Agent loop](/arc/agent-loop): Animated observe-think-act-reflect autonomous agent loop with comet glow trail.
- [Branch graph](/arc/branch-graph): Interactive branching execution/commit graph illustration.
- [DNS resolution](/arc/dns-resolution): Animated recursive DNS resolver packet flow diagram.
- [Observability trace](/arc/observability-trace): Distributed trace waterfall that builds span by span under a sweeping playhead, highlighting the slow span and error badge while linked services light up in a mini service map.
- [Mixture of experts](/arc/mixture-of-experts): Sparse MoE token router with glowing probability ribbons and photon trails.

## Source

- `src/AwA.Arc.Special.Visuals/Illustrations/ModelTraining.cs`
- NuGet package: `AwAUI.Arc.Special`
