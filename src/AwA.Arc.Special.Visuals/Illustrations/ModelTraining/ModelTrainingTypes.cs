using System;
using System.Globalization;
using AwAUI.Localization;

namespace AwA.Arc.Special;

/// <summary>Where a <see cref="ModelTraining"/> run is (<see cref="ModelTraining.Phase"/>).</summary>
public enum ModelTrainingPhase
{
    /// <summary>Nothing has happened yet.</summary>
    Ready = 0,

    /// <summary>A batch leaves the training data for the input layer.</summary>
    Batch = 1,

    /// <summary>The batch flows forward through the layers to a prediction.</summary>
    Forward = 2,

    /// <summary>The prediction is compared with the right answer, giving the loss.</summary>
    Loss = 3,

    /// <summary>The error flows backward, strengthening the connections it passes.</summary>
    Backward = 4,

    /// <summary>The weights take their step and the loss moves along the curve.</summary>
    Update = 5,

    /// <summary>The run has ended (shown as the finished, evaluated model).</summary>
    Done = 6,

    /// <summary>Batch after batch over the epochs; the loss falls along the curve.</summary>
    Epochs = 7,

    /// <summary>The held-out data runs through the trained model once and is scored against the target.</summary>
    Evaluate = 8,

    /// <summary>Backwards-compatible alias for <see cref="Batch"/>.</summary>
    BatchInput = Batch,

    /// <summary>Backwards-compatible alias for <see cref="Forward"/>.</summary>
    ForwardPass = Forward,

    /// <summary>Backwards-compatible alias for <see cref="Loss"/>.</summary>
    ComputeLoss = Loss,

    /// <summary>Backwards-compatible alias for <see cref="Backward"/>.</summary>
    Backprop = Backward,
}

/// <summary>What the pointer rests on in the <see cref="ModelTraining"/> diagram (each shows a detail tag and slows the run).</summary>
public enum ModelTrainingRegion
{
    None = 0,
    TrainingSet = 1,
    HeldOutSet = 2,
    Layer0 = 3,
    Layer1 = 4,
    Layer2 = 5,
    Layer3 = 6,
    Layer4 = 7,
}

/// <summary>Arguments raised when a training step's weight update finishes in <see cref="ModelTraining"/>.</summary>
public sealed class ModelTrainingIterationEventArgs : EventArgs
{
    public ModelTrainingIterationEventArgs(int iteration, double loss)
    {
        Iteration = iteration;
        Loss = loss;
    }

    /// <summary>The training step whose weight update finished, from 1.</summary>
    public int Iteration { get; }

    /// <summary>The loss after that update.</summary>
    public double Loss { get; }
}

/// <summary>
/// Every word a <see cref="ModelTraining"/> shows or announces, in English by default.
/// Replace the instance to translate or reword; texts with numbers are functions so word order can change.
/// Ported 1:1 from official <c>TKCode.Arc.ModelTrainingLabels</c>.
/// </summary>
public sealed class ModelTrainingLabels
{
    /// <summary>Creates labels whose defaults are resolved from the active localization catalogs.</summary>
    public static ModelTrainingLabels FromLocalization(LocalizationManager localization)
    {
        ArgumentNullException.ThrowIfNull(localization);
        return CreateLocalized(localization);
    }

    internal static ModelTrainingLabels ResolveCached(LocalizationManager localization)
    {
        ArgumentNullException.ThrowIfNull(localization);
        return ArcLocalization.GetLabels(localization, static l => CreateLocalized(l));
    }

    private static ModelTrainingLabels CreateLocalized(LocalizationManager localization)
    {
        ArgumentNullException.ThrowIfNull(localization);
        _ = localization.Culture;
        _ = localization.Version.Value;
        var d = new ModelTrainingLabels();
        return new ModelTrainingLabels
        {
            Steps =
            [
                ArcLocalization.Text(localization, "arc.ModelTraining.StepsBatch", d.Steps[0]),
                ArcLocalization.Text(localization, "arc.ModelTraining.StepsForward", d.Steps[1]),
                ArcLocalization.Text(localization, "arc.ModelTraining.StepsBackward", d.Steps[2]),
                ArcLocalization.Text(localization, "arc.ModelTraining.StepsEpochs", d.Steps[3]),
                ArcLocalization.Text(localization, "arc.ModelTraining.StepsEvaluate", d.Steps[4]),
            ],
            StepsName = ArcLocalization.Text(localization, "arc.ModelTraining.StepsName", d.StepsName),
            StepName = (step, count, name) => ArcLocalization.Text(localization, "arc.ModelTraining.StepName",
                "Step {0} of {1}: {2}", step, count, name),
            TrainingSet = ArcLocalization.Text(localization, "arc.ModelTraining.TrainingSet", d.TrainingSet),
            HeldOutSet = ArcLocalization.Text(localization, "arc.ModelTraining.HeldOutSet", d.HeldOutSet),
            Unit = ArcLocalization.Text(localization, "arc.ModelTraining.Unit", d.Unit),
            SampleCount = (count, unit) => ArcLocalization.Text(localization, "arc.ModelTraining.SampleCount",
                "{0} {1}", count.ToString("N0", CultureInfo.InvariantCulture), unit),
            Input = ArcLocalization.Text(localization, "arc.ModelTraining.Input", d.Input),
            Hidden = ArcLocalization.Text(localization, "arc.ModelTraining.Hidden", d.Hidden),
            Output = ArcLocalization.Text(localization, "arc.ModelTraining.Output", d.Output),
            LossCurve = ArcLocalization.Text(localization, "arc.ModelTraining.LossCurve", d.LossCurve),
            Epoch = ArcLocalization.Text(localization, "arc.ModelTraining.Epoch", d.Epoch),
            NoBatch = ArcLocalization.Text(localization, "arc.ModelTraining.NoBatch", d.NoBatch),
            StartedAt = loss => ArcLocalization.Text(localization, "arc.ModelTraining.StartedAt",
                "From {0}", loss.ToString("0.00", CultureInfo.InvariantCulture)),
            EpochOf = epochs => ArcLocalization.Text(localization, "arc.ModelTraining.EpochOf",
                "of {0}", epochs),
            Validation = loss => ArcLocalization.Text(localization, "arc.ModelTraining.Validation",
                "Validation {0}", loss.ToString("0.00", CultureInfo.InvariantCulture)),
            Evaluation = ArcLocalization.Text(localization, "arc.ModelTraining.Evaluation", d.Evaluation),
            TargetReadout = target => ArcLocalization.Text(localization, "arc.ModelTraining.TargetReadout",
                "Target {0}%", target.ToString("0.#", CultureInfo.InvariantCulture)),
            Pending = ArcLocalization.Text(localization, "arc.ModelTraining.Pending", d.Pending),
            Scoring = ArcLocalization.Text(localization, "arc.ModelTraining.Scoring", d.Scoring),
            Passed = ArcLocalization.Text(localization, "arc.ModelTraining.Passed", d.Passed),
            BelowTarget = ArcLocalization.Text(localization, "arc.ModelTraining.BelowTarget", d.BelowTarget),
            TrainingDetail = (samples, unit, batch) => ArcLocalization.Text(localization,
                "arc.ModelTraining.TrainingDetail",
                "{0} {1}, {2} per batch",
                samples.ToString("N0", CultureInfo.InvariantCulture), unit, batch),
            HeldOutDetail = (samples, unit) => ArcLocalization.Text(localization,
                "arc.ModelTraining.HeldOutDetail",
                "{0} {1} kept out of training",
                samples.ToString("N0", CultureInfo.InvariantCulture), unit),
            InputDetail = units => ArcLocalization.Text(localization, "arc.ModelTraining.InputDetail",
                "{0} features in each sample", units),
            HiddenDetail = (units, weights) => ArcLocalization.Text(localization,
                "arc.ModelTraining.HiddenDetail",
                "{0} units, {1} weights in, ReLU", units, weights),
            OutputDetail = (first, second) => ArcLocalization.Text(localization,
                "arc.ModelTraining.OutputDetail", "Softmax: {0} or {1}", first, second),
            BatchCaption = size => ArcLocalization.Text(localization, "arc.ModelTraining.BatchCaption",
                "A batch of {0} examples is drawn from the training data. Each step learns from one batch.", size),
            ForwardCaption = ArcLocalization.Text(localization, "arc.ModelTraining.ForwardCaption", d.ForwardCaption),
            BackwardCaption = ArcLocalization.Text(localization, "arc.ModelTraining.BackwardCaption", d.BackwardCaption),
            EpochsCaption = (epochs, first, last) => ArcLocalization.Text(localization,
                "arc.ModelTraining.EpochsCaption",
                "The same loop repeats over {0} epochs, and the loss drops from {1} to {2}.",
                epochs, first.ToString("0.00", CultureInfo.InvariantCulture), last.ToString("0.00", CultureInfo.InvariantCulture)),
            EvaluateCaption = (accuracy, target, passed) => passed
                ? ArcLocalization.Text(localization, "arc.ModelTraining.EvaluateCaptionPassed",
                    "Data the model never saw scores {0}%, clearing the {1}% bar: the model ships.",
                    accuracy.ToString("0.0", CultureInfo.InvariantCulture), target.ToString("0.#", CultureInfo.InvariantCulture))
                : ArcLocalization.Text(localization, "arc.ModelTraining.EvaluateCaptionFailed",
                    "Data the model never saw scores {0}%, short of the {1}% bar: back to training.",
                    accuracy.ToString("0.0", CultureInfo.InvariantCulture), target.ToString("0.#", CultureInfo.InvariantCulture)),
            PlayLabel = ArcLocalization.Text(localization, "arc.ModelTraining.PlayLabel", d.PlayLabel),
            PauseLabel = ArcLocalization.Text(localization, "arc.ModelTraining.PauseLabel", d.PauseLabel),
            ReplayLabel = ArcLocalization.Text(localization, "arc.ModelTraining.ReplayLabel", d.ReplayLabel),
        };
    }

    /// <summary>The names of the five steps in the step bar, in order: batch, forward pass, backward pass, epochs, evaluate.</summary>
    public string[] Steps { get; set; } = ["Batch", "Forward pass", "Backward pass", "Epochs", "Evaluate"];

    /// <summary>The step bar's accessible name.</summary>
    public string StepsName { get; set; } = "Training steps";

    /// <summary>A step button's accessible name; arguments are the step (from 1), step count, and name.</summary>
    public Func<int, int, string, string> StepName { get; set; } =
        (step, count, name) => string.Create(CultureInfo.InvariantCulture, $"Step {step} of {count}: {name}");

    /// <summary>The training data stack's name.</summary>
    public string TrainingSet { get; set; } = "Training data";

    /// <summary>The held-out data stack's name.</summary>
    public string HeldOutSet { get; set; } = "Holdout data";

    /// <summary>What one sample is; it follows every sample count ("12,800 photos").</summary>
    public string Unit { get; set; } = "photos";

    /// <summary>A sample count under a stack; arguments are the count and <see cref="Unit"/>.</summary>
    public Func<int, string, string> SampleCount { get; set; } =
        (count, unit) => string.Create(CultureInfo.InvariantCulture, $"{count:N0} {unit}");

    /// <summary>The input layer's name.</summary>
    public string Input { get; set; } = "Input";

    /// <summary>A hidden layer's name.</summary>
    public string Hidden { get; set; } = "Hidden";

    /// <summary>The output layer's name.</summary>
    public string Output { get; set; } = "Output";

    /// <summary>The loss readout's label.</summary>
    public string LossCurve { get; set; } = "Loss";

    /// <summary>The epoch readout's label.</summary>
    public string Epoch { get; set; } = "Epoch";

    /// <summary>The line under the loss before the first batch has been measured.</summary>
    public string NoBatch { get; set; } = "No batch yet";

    /// <summary>The line under the loss once training runs; argument is the first loss.</summary>
    public Func<double, string> StartedAt { get; set; } =
        loss => string.Create(CultureInfo.InvariantCulture, $"From {loss:0.00}");

    /// <summary>The line under the epoch; argument is the number of epochs.</summary>
    public Func<int, string> EpochOf { get; set; } =
        epochs => string.Create(CultureInfo.InvariantCulture, $"of {epochs}");

    /// <summary>The validation point's label on the loss chart; argument is its loss.</summary>
    public Func<double, string> Validation { get; set; } =
        loss => string.Create(CultureInfo.InvariantCulture, $"Validation {loss:0.00}");

    /// <summary>The evaluation row's name.</summary>
    public string Evaluation { get; set; } = "Evaluation";

    /// <summary>The line under the evaluation; argument is the target accuracy in percent.</summary>
    public Func<double, string> TargetReadout { get; set; } =
        target => string.Create(CultureInfo.InvariantCulture, $"Target {target:0.#}%");

    /// <summary>The evaluation tag before the held-out data runs.</summary>
    public string Pending { get; set; } = "Pending";

    /// <summary>The evaluation tag while the held-out data runs.</summary>
    public string Scoring { get; set; } = "Scoring";

    /// <summary>The evaluation tag when the score reaches the target.</summary>
    public string Passed { get; set; } = "Passed";

    /// <summary>The evaluation tag when the score stays under the target.</summary>
    public string BelowTarget { get; set; } = "Below target";

    /// <summary>The hover detail of the training data; arguments are samples, <see cref="Unit"/>, and batch size.</summary>
    public Func<int, string, int, string> TrainingDetail { get; set; } =
        (samples, unit, batch) => string.Create(CultureInfo.InvariantCulture, $"{samples:N0} {unit}, {batch} per batch");

    /// <summary>The hover detail of the held-out data; arguments are samples and <see cref="Unit"/>.</summary>
    public Func<int, string, string> HeldOutDetail { get; set; } =
        (samples, unit) => string.Create(CultureInfo.InvariantCulture, $"{samples:N0} {unit} kept out of training");

    /// <summary>The hover detail of the input layer; argument is its units.</summary>
    public Func<int, string> InputDetail { get; set; } =
        units => string.Create(CultureInfo.InvariantCulture, $"{units} features in each sample");

    /// <summary>The hover detail of a hidden layer; arguments are its units and incoming weights.</summary>
    public Func<int, int, string> HiddenDetail { get; set; } =
        (units, weights) => string.Create(CultureInfo.InvariantCulture, $"{units} units, {weights} weights in, ReLU");

    /// <summary>The hover detail of the output layer; arguments are the two classes.</summary>
    public Func<string, string, string> OutputDetail { get; set; } =
        (first, second) => $"Softmax: {first} or {second}";

    /// <summary>The batch step's caption; argument is the batch size.</summary>
    public Func<int, string> BatchCaption { get; set; } =
        size => string.Create(CultureInfo.InvariantCulture, $"A batch of {size} examples is drawn from the training data. Each step learns from one batch.");

    /// <summary>The forward pass caption.</summary>
    public string ForwardCaption { get; set; } =
        "Forward pass: the examples flow through the layers. Every connection multiplies by its weight, giving a prediction.";

    /// <summary>The backward pass caption.</summary>
    public string BackwardCaption { get; set; } =
        "Backward pass: the loss flows back through the layers, and each weight learns which way would have lowered it.";

    /// <summary>The epochs step's caption; arguments are epoch count, first loss, and last loss.</summary>
    public Func<int, double, double, string> EpochsCaption { get; set; } =
        (epochs, first, last) => string.Create(CultureInfo.InvariantCulture,
            $"The same loop repeats over {epochs} epochs, and the loss drops from {first:0.00} to {last:0.00}.");

    /// <summary>The evaluate step's caption; arguments are accuracy, target (percent), and whether target is reached.</summary>
    public Func<double, double, bool, string> EvaluateCaption { get; set; } =
        (accuracy, target, passed) => passed
            ? string.Create(CultureInfo.InvariantCulture, $"Data the model never saw scores {accuracy:0.0}%, clearing the {target:0.#}% bar: the model ships.")
            : string.Create(CultureInfo.InvariantCulture, $"Data the model never saw scores {accuracy:0.0}%, short of the {target:0.#}% bar: back to training.");

    /// <summary>The play button accessible label.</summary>
    public string PlayLabel { get; set; } = "Play";

    /// <summary>The pause button accessible label.</summary>
    public string PauseLabel { get; set; } = "Pause";

    /// <summary>The replay button accessible label.</summary>
    public string ReplayLabel { get; set; } = "Replay";

    /// <summary>The name of step <paramref name="index"/> (0 to 4), falling back to the English name.</summary>
    internal string StepAt(int index)
    {
        var steps = Steps;
        if (steps is not null && index >= 0 && index < steps.Length && !string.IsNullOrEmpty(steps[index]))
        {
            return steps[index];
        }
        return index switch
        {
            0 => "Batch",
            1 => "Forward pass",
            2 => "Backward pass",
            3 => "Epochs",
            _ => "Evaluate",
        };
    }
}
