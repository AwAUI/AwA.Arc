using System;
using System.Collections.Generic;
using System.Globalization;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;
using UIInput = AwAUI.UI.Input;

namespace AwA.Arc.Special.Ai;

/// <summary>Lifecycle state of a fine-tuning job in <see cref="TrainingRun"/>.</summary>
public enum TrainingRunStatus
{
    Queued,
    Running,
    Paused,
    Completed,
    Failed,
}

/// <summary>Single training and optional validation loss sample for <see cref="TrainingRun"/>.</summary>
public sealed record TrainingRunLossPoint(int Step, double TrainLoss, double? ValidationLoss = null);

/// <summary>Milestone event emitted during a <see cref="TrainingRun"/>.</summary>
public sealed record TrainingRunEvent(int Step, string Message, bool IsWarning = false);

/// <summary>
/// Fine-tuning and model training monitor featuring a live PaintSurface dual-curve loss chart
/// with epoch shading, segmented epoch progress bar, live metrics, event log, and lifecycle actions.
/// </summary>
public sealed partial class TrainingRun : Component
{
    private static readonly TrainingRunLossPoint[] s_defaultCurve =
    [
        new(0, 2.42, 2.48),
        new(100, 1.96),
        new(200, 1.62, 1.71),
        new(300, 1.38),
        new(400, 1.18, 1.29),
        new(500, 1.04),
        new(600, 0.92, 1.05),
        new(700, 0.84),
        new(800, 0.76, 0.89),
        new(900, 0.69),
        new(1000, 0.63, 0.78),
        new(1100, 0.58),
        new(1200, 0.54, 0.72),
    ];

    private static readonly TrainingRunEvent[] s_defaultEvents =
    [
        new(800, "Checkpoint ckpt-800 saved · val_loss 0.89"),
        new(400, "Epoch 1 completed · lr cosine decay active"),
        new(0, "Job started on 4x H100 · dataset 18,400 examples"),
    ];

    private readonly State<TrainingRunStatus> _status = new(TrainingRunStatus.Running);
    private readonly State<int> _visiblePoints = new(9);
    private readonly State<bool> _deployed = new(false);
    private IDisposable? _timer;

    public string JobName { get; set; } = "arc-support-triage-v3";
    public string BaseModel { get; set; } = "llama-3.3-8b";
    public string DatasetName { get; set; } = "org/support-tickets-18k";
    public int TotalSteps { get; set; } = 1200;
    public int Epochs { get; set; } = 3;
    public IReadOnlyList<TrainingRunLossPoint>? Curve { get; set; }
    public IReadOnlyList<TrainingRunEvent>? Events { get; set; }
    public bool AutoPlay { get; set; } = true;
    public Action<TrainingRunStatus>? OnStatusChanged { get; set; }
    public Action? OnDeploy { get; set; }
    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override void OnUnmount()
    {
        _timer?.Dispose();
        _timer = null;
    }

    protected override Node Build()
    {
        var tokens = ArcThemeManager.Tokens;
        var curve = Curve ?? s_defaultCurve;
        var events = Events ?? s_defaultEvents;
        var status = _status.Value;
        int visible = Math.Clamp(_visiblePoints.Value, 1, Math.Max(1, curve.Count));
        bool fullMotion = tokens.MotionLevel == ArcMotionLevel.Full;
        bool running = AutoPlay && status == TrainingRunStatus.Running && fullMotion && curve.Count > 1;

        UseEffect(() =>
        {
            _timer?.Dispose();
            _timer = null;
            var clock = Root?.Clock;
            if (!running || clock is null) return null;

            void Tick()
            {
                int next = _visiblePoints.Peek() + 1;
                if (next >= curve.Count)
                {
                    _visiblePoints.Value = curve.Count;
                    _status.Value = TrainingRunStatus.Completed;
                    OnStatusChanged?.Invoke(TrainingRunStatus.Completed);
                    _timer = null;
                    return;
                }
                _visiblePoints.Value = next;
                _timer = clock.Schedule(TimeSpan.FromMilliseconds(900), Tick);
            }

            _timer = clock.Schedule(TimeSpan.FromMilliseconds(900), Tick);
            return () =>
            {
                _timer?.Dispose();
                _timer = null;
            };
        }, running, curve.Count);

        var latest = curve[visible - 1];
        int step = latest.Step;
        int totalSteps = Math.Max(1, TotalSteps);
        double latestVal = LatestValidation(curve, visible);
        int epochs = Math.Max(1, Epochs);
        bool deployed = _deployed.Value;

        (string statusLabel, string statusClass) = status switch
        {
            TrainingRunStatus.Running => ("Running", "bg-accent-subtle text-accent"),
            TrainingRunStatus.Paused => ("Paused", "bg-warning-subtle text-warning"),
            TrainingRunStatus.Completed => ("Completed", "bg-success-subtle text-success"),
            TrainingRunStatus.Failed => ("Failed", "bg-danger-subtle text-danger"),
            _ => ("Queued", "bg-surface-muted text-muted"),
        };

        var actions = new Div { Class = "flex items-center gap-1.5" };
        if (status == TrainingRunStatus.Running || status == TrainingRunStatus.Paused)
        {
            bool isPaused = status == TrainingRunStatus.Paused;
            var toggleBtn = new UIButton
            {
                Class = "inline-flex items-center gap-1 rounded-control border border-border-subtle bg-surface px-2.5 py-1 text-xs font-medium text-secondary hover:bg-surface-muted hover:text-foreground cursor-pointer",
                OnClick = _ =>
                {
                    var next = isPaused ? TrainingRunStatus.Running : TrainingRunStatus.Paused;
                    _status.Value = next;
                    OnStatusChanged?.Invoke(next);
                },
                Children =
                [
                    ArcSpecialAiParts.Glyph(isPaused ? ArcIcons.Play : ArcIcons.Pause, "size-3"),
                    new UIText(isPaused ? "Resume" : "Pause"),
                ],
            };
            toggleBtn.Attributes["type"] = "button";
            toggleBtn.Attributes["data-slot"] = "arc-training-run-toggle";
            actions.Children.Add(toggleBtn);
        }
        else
        {
            var restartBtn = new UIButton
            {
                Class = "inline-flex items-center gap-1 rounded-control border border-border-subtle bg-surface px-2.5 py-1 text-xs font-medium text-secondary hover:bg-surface-muted hover:text-foreground cursor-pointer",
                OnClick = _ =>
                {
                    _deployed.Value = false;
                    _visiblePoints.Value = 2;
                    _status.Value = TrainingRunStatus.Running;
                    OnStatusChanged?.Invoke(TrainingRunStatus.Running);
                },
                Children = [ArcSpecialAiParts.Glyph(ArcIcons.RotateCcw, "size-3"), new UIText("Restart")],
            };
            restartBtn.Attributes["type"] = "button";
            restartBtn.Attributes["data-slot"] = "arc-training-run-restart";
            actions.Children.Add(restartBtn);

            if (status == TrainingRunStatus.Completed)
            {
                var deployBtn = new UIButton
                {
                    Class = ArcSpecialAiParts.Cn(
                        "inline-flex items-center gap-1 rounded-control px-2.5 py-1 text-xs font-medium cursor-pointer",
                        deployed ? "bg-success-subtle text-success" : "bg-accent text-accent-foreground hover:bg-accent-strong"),
                    OnClick = _ =>
                    {
                        _deployed.Value = true;
                        OnDeploy?.Invoke();
                    },
                    Children =
                    [
                        ArcSpecialAiParts.Glyph(deployed ? ArcIcons.Check : ArcIcons.Zap, "size-3"),
                        new UIText(deployed ? "Deployed" : "Deploy"),
                    ],
                };
                deployBtn.Attributes["type"] = "button";
                deployBtn.Attributes["data-slot"] = "arc-training-run-deploy";
                actions.Children.Add(deployBtn);
            }
        }

        const float chartW = 460f;
        const float chartH = 148f;
        var chart = new PaintSurface((dc, rect) => DrawLossChart(dc, rect, curve, visible, totalSteps, epochs, tokens))
        {
            Width = chartW,
            Height = chartH,
            Style = FormattableString.Invariant($"width: {chartW:0.##}px; height: {chartH:0.##}px;"),
            Class = "block w-full rounded-control border border-border-subtle bg-surface-muted/30",
        };
        chart.Attributes["data-slot"] = "arc-training-run-chart";

        var epochBar = new Div { Class = "flex items-center gap-1.5" };
        double stepsPerEpoch = (double)totalSteps / epochs;
        for (int e = 0; e < epochs; e++)
        {
            double frac = Math.Clamp((step - e * stepsPerEpoch) / stepsPerEpoch, 0.0, 1.0);
            int pct = (int)Math.Round(frac * 100.0);
            epochBar.Children.Add(new Div
            {
                Class = "flex flex-1 flex-col gap-1",
                Children =
                [
                    new Div
                    {
                        Class = "h-1.5 w-full overflow-hidden rounded-pill bg-control-track",
                        Children = [new Div { Class = "h-full rounded-pill bg-accent", Style = FormattableString.Invariant($"width: {pct}%;") }],
                    },
                    new UIText(FormattableString.Invariant($"Epoch {e + 1}")) { Class = "text-[10px] text-muted" },
                ],
            });
        }

        var metricsRow = new Div
        {
            Class = "grid grid-cols-3 gap-2",
            Children =
            [
                MetricTile("Step", FormattableString.Invariant($"{step}/{totalSteps}")),
                MetricTile("Train loss", latest.TrainLoss.ToString("0.00", CultureInfo.InvariantCulture)),
                MetricTile("Val loss", latestVal.ToString("0.00", CultureInfo.InvariantCulture)),
            ],
        };

        var eventLog = new Div { Class = "flex flex-col gap-1 border-t border-border-subtle pt-2.5" };
        eventLog.Attributes["data-slot"] = "arc-training-run-events";
        for (int i = 0; i < Math.Min(events.Count, 3); i++)
        {
            var ev = events[i];
            eventLog.Children.Add(new Div
            {
                Class = "flex items-center justify-between gap-2 text-[11px]",
                Children =
                [
                    new Div
                    {
                        Class = "flex items-center gap-1.5 min-w-0",
                        Children =
                        [
                            ArcSpecialAiParts.Glyph(ev.IsWarning ? ArcIcons.CircleAlert : ArcIcons.CircleCheck, ArcSpecialAiParts.Cn("size-3 shrink-0", ev.IsWarning ? "text-warning" : "text-success")),
                            new UIText(ev.Message) { Class = "truncate text-secondary" },
                        ],
                    },
                    new UIText(FormattableString.Invariant($"#{ev.Step}")) { Class = "font-mono text-[10px] tabular-nums text-muted shrink-0" },
                ],
            });
        }

        return ArcSpecialAiParts.Style(
            new Div
            {
                Children =
                [
                    new Div
                    {
                        Class = "flex flex-wrap items-center justify-between gap-2",
                        Children =
                        [
                            new Div
                            {
                                Class = "flex flex-col gap-0.5 min-w-0",
                                Children =
                                [
                                    new Div
                                    {
                                        Class = "flex items-center gap-2",
                                        Children =
                                        [
                                            ArcSpecialAiParts.Glyph(ArcIcons.ChartLine, "size-4 shrink-0 text-accent"),
                                            new UIText(JobName) { Class = "truncate text-sm font-semibold text-foreground" },
                                            new Div
                                            {
                                                Class = ArcSpecialAiParts.Cn("rounded-pill px-2 py-0.5 text-[10px] font-medium", statusClass),
                                                Children = [new UIText(statusLabel)],
                                            },
                                        ],
                                    },
                                    new UIText(BaseModel + " · " + DatasetName) { Class = "text-[11px] text-muted" },
                                ],
                            },
                            actions,
                        ],
                    },
                    chart,
                    epochBar,
                    metricsRow,
                    eventLog,
                ],
            },
            "arc-training-run",
            "flex w-full max-w-[520px] flex-col gap-3 rounded-panel border border-border bg-surface p-4 shadow-resting",
            Class,
            Rest);
    }

    private static void DrawLossChart(
        DrawingContext dc,
        Rect rect,
        IReadOnlyList<TrainingRunLossPoint> curve,
        int visible,
        int totalSteps,
        int epochs,
        ArcDesignTokens tokens)
    {
        float padL = 12f;
        float padR = 12f;
        float padT = 12f;
        float padB = 12f;
        float plotW = MathF.Max(1f, rect.Width - padL - padR);
        float plotH = MathF.Max(1f, rect.Height - padT - padB);
        float left = rect.Left + padL;
        float top = rect.Top + padT;
        float bottom = rect.Bottom - padB;

        // Alternating epoch bands
        for (int e = 1; e < epochs; e += 2)
        {
            float bx = left + plotW * ((float)e / epochs);
            float bw = plotW / epochs;
            dc.FillRect(new Rect(bx, top, bw, plotH), ArcSpecialAiParts.WithAlpha(tokens.BorderSubtle, 0.35f));
        }

        // Hairline gridlines
        var gridStroke = new Stroke(1f);
        for (int g = 0; g < 3; g++)
        {
            float gy = top + plotH * (g / 2f);
            dc.DrawLine(new Point(left, gy), new Point(left + plotW, gy), tokens.BorderSubtle, gridStroke);
        }

        double maxLoss = 2.6;
        double minLoss = 0.3;

        float MapX(int s) => left + plotW * Math.Clamp((float)s / totalSteps, 0f, 1f);
        float MapY(double loss) => bottom - plotH * Math.Clamp((float)((loss - minLoss) / (maxLoss - minLoss)), 0f, 1f);

        // Train loss curve + area
        var trainPath = new PathBuilder();
        var areaPath = new PathBuilder();
        Point head = new(left, bottom);
        for (int i = 0; i < visible; i++)
        {
            float x = MapX(curve[i].Step);
            float y = MapY(curve[i].TrainLoss);
            head = new Point(x, y);
            if (i == 0)
            {
                trainPath.MoveTo(x, y);
                areaPath.MoveTo(x, y);
            }
            else
            {
                trainPath.LineTo(x, y);
                areaPath.LineTo(x, y);
            }
        }
        if (visible >= 2)
        {
            areaPath.LineTo(head.X, bottom);
            areaPath.LineTo(MapX(curve[0].Step), bottom);
            areaPath.Close();
            dc.FillPath(areaPath.ToPath(), ArcSpecialAiParts.WithAlpha(tokens.Series1, 0.14f));
            dc.StrokePath(trainPath.ToPath(), tokens.Series1, new Stroke(2.2f, StrokeCap.Round, StrokeJoin.Round));
        }

        // Validation loss curve + sample dots
        var valPath = new PathBuilder();
        bool startedVal = false;
        for (int i = 0; i < visible; i++)
        {
            if (!curve[i].ValidationLoss.HasValue) continue;
            float x = MapX(curve[i].Step);
            float y = MapY(curve[i].ValidationLoss!.Value);
            if (!startedVal)
            {
                valPath.MoveTo(x, y);
                startedVal = true;
            }
            else
            {
                valPath.LineTo(x, y);
            }
            ArcSpecialAiParts.DrawCircle(dc, x, y, 2.8f, tokens.Series2);
        }
        if (startedVal)
        {
            dc.StrokePath(valPath.ToPath(), tokens.Series2, new Stroke(1.75f, StrokeCap.Round, StrokeJoin.Round));
        }

        // Active glowing head dot
        ArcSpecialAiParts.DrawCircle(dc, head.X, head.Y, 6.5f, ArcSpecialAiParts.WithAlpha(tokens.Series1, 0.22f));
        ArcSpecialAiParts.DrawCircle(dc, head.X, head.Y, 3.2f, tokens.Series1);
    }

    private static Div MetricTile(string label, string value) => new()
    {
        Class = "flex flex-col rounded-control border border-border-subtle bg-surface-muted/35 px-2.5 py-2",
        Children =
        [
            new UIText(label) { Class = "text-[10px] text-muted" },
            new UIText(value) { Class = "text-xs font-semibold tabular-nums text-foreground" },
        ],
    };

    private static double LatestValidation(IReadOnlyList<TrainingRunLossPoint> curve, int visible)
    {
        for (int i = visible - 1; i >= 0; i--)
        {
            if (curve[i].ValidationLoss.HasValue) return curve[i].ValidationLoss!.Value;
        }
        return curve[visible - 1].TrainLoss;
    }
}
