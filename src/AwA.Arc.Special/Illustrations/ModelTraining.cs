using System;
using System.Collections.Generic;
using System.Globalization;
using AwA.Arc.Motion;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Special;

/// <summary>Stage of the <see cref="ModelTraining"/> learning cycle.</summary>
public enum ModelTrainingPhase
{
    BatchInput,
    ForwardPass,
    ComputeLoss,
    Backprop,
    Evaluate,
}

/// <summary>
/// Animated neural network training illustration: batches enter a multi-layer network, signals propagate forward,
/// errors propagate backward strengthening learned connections while a live loss curve drops toward target accuracy.
/// </summary>
public sealed partial class ModelTraining : Component
{
    private static readonly ModelTrainingPhase[] Phases =
    [
        ModelTrainingPhase.BatchInput,
        ModelTrainingPhase.ForwardPass,
        ModelTrainingPhase.ComputeLoss,
        ModelTrainingPhase.Backprop,
        ModelTrainingPhase.Evaluate,
    ];

    private static readonly string[] PhaseTitles = ["1. Batch", "2. Forward", "3. Loss", "4. Backprop", "5. Evaluate"];
    private static readonly string[] PhaseCaptions =
    [
        "A labeled mini-batch streams from the training set into the input layer.",
        "Activations propagate forward across weighted connections to predict class probabilities.",
        "Prediction error is measured against ground truth to compute scalar batch loss.",
        "Gradients flow backward from output to input, nudging high-signal weights stronger.",
        "Held-out validation samples verify accuracy crosses the target threshold.",
    ];

    private static readonly int[] LayerSizes = [3, 4, 4, 3];
    private static readonly float[] TargetDash = [4f, 4f];

    private readonly Ref<Element> _surfaceRef = new();
    private readonly State<int> _phaseKey = new(0);
    private readonly State<bool> _playing = new(true);
    private IDisposable? _timer;
    private double _storyTime;
    private int _lastPhaseKey = -1;
    private bool _userControlled;

    public string Title { get; set; } = "Model training";
    public int Epochs { get; set; } = 12;
    public int BatchSize { get; set; } = 32;
    public double LearningRate { get; set; } = 0.003;
    public double LossFrom { get; set; } = 2.14;
    public double LossTo { get; set; } = 0.19;
    public double TargetAccuracy { get; set; } = 0.94;
    public bool AutoPlay { get; set; } = true;
    public double Speed { get; set; } = 1.0;
    public Action<ModelTrainingPhase, int>? OnPhaseChanged { get; set; }
    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override void OnMount()
    {
        if (!AutoPlay || ArcThemeManager.Peek().MotionLevel != ArcMotionLevel.Full)
        {
            _playing.Value = false;
            _storyTime = 4.5;
            EmitPhase();
            return;
        }
        _playing.Value = true;
        ScheduleTick();
    }

    protected override void OnUnmount()
    {
        _timer?.Dispose();
        _timer = null;
    }

    private void ScheduleTick()
    {
        _timer?.Dispose();
        _timer = Root?.Clock?.Schedule(TimeSpan.FromMilliseconds(33), OnTick);
    }

    private void OnTick()
    {
        _timer = null;
        if (!IsMounted || !_playing.Peek()) return;

        double spd = Math.Clamp(Speed, 0.25, 4.0);
        _storyTime += 0.033 * spd * 0.42;
        if (_storyTime >= 5.0) _storyTime = 0.0;

        EmitPhase();
        (_surfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
        ScheduleTick();
    }

    private void EmitPhase()
    {
        int pIdx = Math.Clamp((int)_storyTime, 0, 4);
        int epoch = Math.Clamp((int)Math.Ceiling((_storyTime / 5.0) * Math.Max(1, Epochs)), 1, Math.Max(1, Epochs));
        int key = pIdx * 100 + epoch;
        if (key != _lastPhaseKey)
        {
            _lastPhaseKey = key;
            _phaseKey.Value = key;
            OnPhaseChanged?.Invoke(Phases[pIdx], epoch);
        }
    }

    private void JumpToPhase(int phaseIdx)
    {
        _userControlled = true;
        _playing.Value = false;
        _timer?.Dispose();
        _timer = null;
        _storyTime = Math.Clamp(phaseIdx, 0, 4) + 0.55;
        EmitPhase();
        (_surfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
    }

    private void TogglePlay()
    {
        _userControlled = true;
        bool next = !_playing.Peek();
        _playing.Value = next;
        if (next) ScheduleTick();
    }

    private void Restart()
    {
        _userControlled = true;
        _storyTime = 0.0;
        _lastPhaseKey = -1;
        _playing.Value = true;
        EmitPhase();
        (_surfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
        ScheduleTick();
    }

    protected override Node Build()
    {
        _ = _phaseKey.Value;
        bool isPlaying = _userControlled ? _playing.Value : (AutoPlay && _playing.Value);

        int phaseIdx = Math.Clamp((int)_storyTime, 0, 4);
        float subT = (float)Math.Clamp(_storyTime - phaseIdx, 0.0, 1.0);
        double overall = Math.Clamp(_storyTime / 5.0, 0.0, 1.0);
        int totalEpochs = Math.Max(1, Epochs);
        int currentEpoch = Math.Clamp((int)Math.Ceiling(overall * totalEpochs), 1, totalEpochs);
        double loss = LossTo + (LossFrom - LossTo) * Math.Exp(-3.6 * overall);
        double accuracy = 0.34 + (TargetAccuracy - 0.34) * (1.0 - Math.Exp(-3.4 * overall));
        bool evalPassed = phaseIdx == 4 && subT >= 0.4f;

        var header = new Div
        {
            Class = "flex flex-wrap items-center justify-between gap-2",
            Children =
            [
                new Div
                {
                    Class = "flex items-center gap-2",
                    Children =
                    [
                        ArcSpecialParts.Glyph(ArcIcons.Activity, "size-4 text-accent"),
                        new UIText(Title) { Class = "text-sm font-semibold text-foreground" },
                        new Span(FormattableString.Invariant($"Batch {BatchSize} · LR {LearningRate:0.####}"))
                        {
                            Class = "rounded-pill bg-surface-muted px-2 py-0.5 text-[11px] font-mono text-secondary",
                        },
                    ],
                },
                new Span(evalPassed
                    ? FormattableString.Invariant($"Passed · {accuracy * 100:0.0}%")
                    : FormattableString.Invariant($"Epoch {currentEpoch}/{totalEpochs}"))
                {
                    Class = ArcSpecialParts.Cn(
                        "rounded-pill border px-2.5 py-0.5 text-xs font-semibold tabular-nums",
                        evalPassed ? "border-success/35 bg-success-subtle text-success" : "border-accent/30 bg-accent-subtle text-accent"),
                },
            ],
        };

        var phasePills = new Div { Class = "flex flex-wrap items-center gap-1" };
        for (int i = 0; i < Phases.Length; i++)
        {
            int idx = i;
            bool active = i == phaseIdx;
            var pill = new UIButton
            {
                Class = ArcSpecialParts.Cn(
                    "rounded-pill border px-2.5 py-1 text-xs font-medium cursor-pointer transition-colors",
                    active
                        ? "border-accent bg-accent-subtle text-accent font-semibold"
                        : "border-border-subtle bg-surface-muted/40 text-secondary hover:text-foreground"),
                OnClick = _ => JumpToPhase(idx),
                Children = [new UIText(PhaseTitles[i])],
            };
            pill.Attributes["type"] = "button";
            pill.Attributes["data-slot"] = FormattableString.Invariant($"arc-model-training-phase-{i}");
            phasePills.Children.Add(pill);
        }

        var surface = new DrawingSurface(ctx =>
        {
            int pi = Math.Clamp((int)_storyTime, 0, 4);
            float st = (float)Math.Clamp(_storyTime - pi, 0.0, 1.0);
            double ov = Math.Clamp(_storyTime / 5.0, 0.0, 1.0);
            DrawNetworkAndLoss(ctx.DrawingContext, ctx.ContentBox, ArcThemeManager.Tokens, pi, st, ov, LossFrom, LossTo);
        })
        {
            Ref = _surfaceRef,
            Width = 520f,
            Height = 200f,
            Style = "width: 100%; height: 200px;",
            Class = "block",
        };

        var metrics = new Div
        {
            Class = "grid grid-cols-3 gap-2",
            Children =
            [
                MakeMetric("Loss", loss.ToString("0.00", CultureInfo.InvariantCulture)),
                MakeMetric("Accuracy", FormattableString.Invariant($"{accuracy * 100:0.0}%")),
                MakeMetric("Target", FormattableString.Invariant($"{TargetAccuracy * 100:0.0}%")),
            ],
        };

        var playBtn = MakeBtn(isPlaying ? ArcIcons.Pause : ArcIcons.Play, isPlaying ? "Pause" : "Play", "arc-model-training-play", TogglePlay);
        var stepBtn = MakeBtn(ArcIcons.ChevronRight, "Step", "arc-model-training-step", () => JumpToPhase((phaseIdx + 1) % 5));
        var restartBtn = MakeBtn(ArcIcons.RotateCcw, "Restart", "arc-model-training-restart", Restart);

        var root = new Div
        {
            Children =
            [
                header,
                phasePills,
                new Div
                {
                    Class = "rounded-panel border border-border-subtle bg-surface-muted/35 p-3",
                    Children = [surface],
                },
                metrics,
                new Div
                {
                    Class = "flex flex-wrap items-center justify-between gap-2 border-t border-border-subtle pt-3",
                    Children =
                    [
                        new UIText(PhaseCaptions[phaseIdx]) { Class = "text-xs text-secondary flex-1 min-w-[180px]" },
                        new Div { Class = "flex items-center gap-1.5", Children = [playBtn, stepBtn, restartBtn] },
                    ],
                },
            ],
        };

        return ArcSpecialParts.Style(
            root,
            "arc-model-training",
            "flex flex-col gap-4 rounded-surface border border-border bg-surface p-5 shadow-resting",
            Class,
            Rest);
    }

    private static Div MakeMetric(string label, string val)
        => new()
        {
            Class = "flex flex-col rounded-control border border-border-subtle bg-surface-muted/50 px-3 py-2",
            Children =
            [
                new UIText(label) { Class = "text-[11px] text-muted" },
                new UIText(val) { Class = "text-xs font-semibold tabular-nums text-foreground" },
            ],
        };

    private static UIButton MakeBtn(AwAUI.Svg.SvgDocument glyph, string label, string slot, Action onClick)
    {
        var btn = new UIButton
        {
            Class = "inline-flex items-center gap-1 rounded-pill border border-border bg-surface-raised px-2.5 py-1 text-xs font-medium text-foreground hover:bg-surface-muted cursor-pointer",
            OnClick = _ => onClick(),
            Children = [ArcSpecialParts.Glyph(glyph, "size-3.5"), new UIText(label)],
        };
        btn.Attributes["type"] = "button";
        btn.Attributes["data-slot"] = slot;
        return btn;
    }

    private static void DrawNetworkAndLoss(
        DrawingContext dc,
        Rect bounds,
        ArcDesignTokens tokens,
        int phaseIdx,
        float subT,
        double overall,
        double lossFrom,
        double lossTo)
    {
        float w = bounds.Width;
        float h = bounds.Height;
        float netW = w * 0.60f;
        float chartLeft = netW + 18f;
        float chartW = MathF.Max(60f, w - chartLeft - 10f);
        float padY = 22f;
        float usableH = MathF.Max(40f, h - padY * 2f);

        // Compute layer node positions
        var nodes = new Point[LayerSizes.Length][];
        for (int l = 0; l < LayerSizes.Length; l++)
        {
            float lx = 26f + (netW - 52f) * (l / (float)(LayerSizes.Length - 1));
            int count = LayerSizes[l];
            nodes[l] = new Point[count];
            // 2.5D tilted plate behind layer
            var plate = new Rect(lx - 13f, padY - 6f, 26f, usableH + 12f);
            dc.FillRoundRect(new RoundRect(plate, 10f), ArcSpecialParts.WithAlpha(tokens.SurfaceRaised, 0.72f));
            dc.StrokeRoundRect(new RoundRect(plate, 10f), tokens.BorderSubtle, new Stroke(1f));

            for (int n = 0; n < count; n++)
            {
                float ny = padY + (n + 0.5f) * (usableH / count);
                nodes[l][n] = new Point(lx, ny);
            }
        }

        // Draw edges with learned thickness + forward/backprop pulse beads
        bool isForward = phaseIdx == 1 || phaseIdx == 4;
        bool isBack = phaseIdx == 3;
        Color signalCol = phaseIdx == 4 ? tokens.Success : isBack ? tokens.Warning : tokens.Accent;

        for (int l = 0; l < LayerSizes.Length - 1; l++)
        {
            for (int a = 0; a < nodes[l].Length; a++)
            {
                for (int b = 0; b < nodes[l + 1].Length; b++)
                {
                    bool strong = ((a + b + l) % 3) == 0;
                    float learnedW = strong ? (float)(1.1 + 1.8 * overall) : 0.9f;
                    Color edgeCol = strong
                        ? ArcSpecialParts.LerpColor(tokens.BorderStrong, signalCol, (float)(0.25 + 0.7 * overall))
                        : ArcSpecialParts.WithAlpha(tokens.BorderStrong, 0.4f);

                    Point p0 = nodes[l][a];
                    Point p1 = nodes[l + 1][b];
                    dc.DrawLine(p0, p1, edgeCol, new Stroke(learnedW, StrokeCap.Round));

                    if ((isForward || isBack) && strong)
                    {
                        float t = isForward ? subT : (1f - subT);
                        float px = p0.X + (p1.X - p0.X) * t;
                        float py = p0.Y + (p1.Y - p0.Y) * t;
                        ArcSpecialParts.DrawCircle(dc, px, py, 3.2f, signalCol);
                    }
                }
            }
        }

        // Draw neurons
        for (int l = 0; l < LayerSizes.Length; l++)
        {
            bool lit = (phaseIdx == 0 && l == 0)
                || (phaseIdx == 1 && l <= (int)(subT * LayerSizes.Length))
                || (phaseIdx == 2 && l == LayerSizes.Length - 1)
                || (phaseIdx == 3 && l >= LayerSizes.Length - 1 - (int)(subT * LayerSizes.Length))
                || phaseIdx == 4;
            Color c = phaseIdx == 4 ? tokens.Success : (phaseIdx == 2 || phaseIdx == 3 ? tokens.Warning : tokens.Accent);
            for (int n = 0; n < nodes[l].Length; n++)
            {
                Point p = nodes[l][n];
                if (lit) ArcSpecialParts.DrawCircle(dc, p.X, p.Y, 9f, ArcSpecialParts.WithAlpha(c, 0.2f));
                ArcSpecialParts.DrawCircle(dc, p.X, p.Y, 5.5f, tokens.Surface);
                ArcSpecialParts.StrokeCircle(dc, p.X, p.Y, 5.5f, lit ? c : tokens.BorderStrong, new Stroke(lit ? 2.2f : 1.4f));
            }
        }

        // Loss chart on right
        var chartRect = new Rect(chartLeft, padY, chartW, usableH);
        dc.FillRoundRect(new RoundRect(chartRect, 10f), tokens.Surface);
        dc.StrokeRoundRect(new RoundRect(chartRect, 10f), tokens.BorderSubtle, new Stroke(1f));

        float innerL = chartLeft + 12f;
        float innerR = chartLeft + chartW - 12f;
        float innerT = padY + 14f;
        float innerB = padY + usableH - 14f;
        float innerW = MathF.Max(10f, innerR - innerL);
        float innerH = MathF.Max(10f, innerB - innerT);

        // Target baseline
        dc.DrawLine(new Point(innerL, innerB - innerH * 0.12f), new Point(innerR, innerB - innerH * 0.12f),
            ArcSpecialParts.WithAlpha(tokens.Success, 0.55f), new Stroke(1.2f, StrokeCap.Round, StrokeJoin.Round, 4f, TargetDash));

        // Exponential loss curve up to `overall`
        int samples = 24;
        var curve = new PathBuilder();
        Point lastPt = new(innerL, innerT);
        double span = Math.Max(0.1, lossFrom - lossTo);
        for (int i = 0; i <= samples; i++)
        {
            double u = (i / (double)samples) * Math.Max(0.04, overall);
            double v = lossTo + span * Math.Exp(-3.6 * u);
            float normY = (float)Math.Clamp((v - lossTo) / span, 0.0, 1.0);
            float x = innerL + (float)(u * innerW);
            float y = innerB - normY * innerH * 0.88f - innerH * 0.08f;
            lastPt = new Point(x, y);
            if (i == 0) curve.MoveTo(lastPt);
            else curve.LineTo(lastPt);
        }
        dc.StrokePath(curve.ToPath(), tokens.Series1, new Stroke(2.4f, StrokeCap.Round, StrokeJoin.Round));
        ArcSpecialParts.DrawCircle(dc, lastPt.X, lastPt.Y, 6.5f, ArcSpecialParts.WithAlpha(tokens.Series1, 0.25f));
        ArcSpecialParts.DrawCircle(dc, lastPt.X, lastPt.Y, 3.5f, tokens.Series1);
    }
}
