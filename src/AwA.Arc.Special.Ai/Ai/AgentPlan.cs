using System;
using System.Collections.Generic;
using System.Globalization;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Special.Ai;

/// <summary>Overall lifecycle status of an <see cref="AgentPlan"/>.</summary>
public enum AgentPlanStatus
{
    Draft,
    Running,
    Paused,
    Completed,
    Failed,
}

/// <summary>Execution state of one step in an <see cref="AgentPlan"/>.</summary>
public enum AgentPlanStepState
{
    Pending,
    Running,
    Done,
    Failed,
    Skipped,
}

/// <summary>One editable, runnable step inside an <see cref="AgentPlan"/>.</summary>
public sealed record AgentPlanStep(
    string Id,
    string Title,
    string? Detail = null,
    AgentPlanStepState State = AgentPlanStepState.Pending,
    string? Duration = null);

/// <summary>
/// Interactive agent plan card: inspect and refine a multi-step plan, request additional suggested steps,
/// approve to run with step-by-step live execution, pause/resume, skip/retry, or reset.
/// </summary>
public sealed partial class AgentPlan : Component
{
    private static readonly TimeSpan StepDelay = TimeSpan.FromMilliseconds(850);

    private static readonly AgentPlanStep[] s_defaultSteps =
    [
        new("s1", "Inspect checkout latency traces", "Scan last 24h p95 spikes across edge regions", AgentPlanStepState.Pending, "1.2s"),
        new("s2", "Index payment_intents lookup query", "Add composite index on (workspace_id, created_at)", AgentPlanStepState.Pending, "2.4s"),
        new("s3", "Run integration & load benchmark", "Verify p95 drops below 120ms under 500 rps", AgentPlanStepState.Pending, "3.1s"),
        new("s4", "Open PR with migration & metrics", "Attach before/after flamegraph summary", AgentPlanStepState.Pending, "0.9s"),
    ];

    private static readonly AgentPlanStep[] s_suggestions =
    [
        new("sug1", "Add circuit-breaker fallback metric", "Emit alert if fallback triggers > 0.5%", AgentPlanStepState.Pending, "1.1s"),
        new("sug2", "Verify rollback script on staging", "Dry-run down migration cleanly", AgentPlanStepState.Pending, "1.6s"),
    ];

    private readonly State<List<AgentPlanStep>> _steps = new(() => new List<AgentPlanStep>());
    private readonly State<AgentPlanStatus> _status = new(AgentPlanStatus.Draft);
    private readonly State<int> _suggestionIndex = new(0);
    private readonly State<bool> _initialized = new(false);

    private IDisposable? _timer;

    public string Goal { get; set; } = "Reduce checkout p95 latency under 120ms";
    public string ModelName { get; set; } = "Claude Opus";
    public string Summary { get; set; } = "All checks passed · p95 latency reduced from 310ms to 88ms.";
    public IReadOnlyList<AgentPlanStep>? Steps { get; set; }
    public AgentPlanStatus? Status { get; set; }
    public bool CanKeepPlanning { get; set; } = true;
    public Action<IReadOnlyList<AgentPlanStep>>? OnApproved { get; set; }
    public Action<AgentPlanStatus>? OnStatusChanged { get; set; }
    public Action<AgentPlanStep>? OnStepRemoved { get; set; }
    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override void OnUnmount()
    {
        StopTimer();
    }

    private void StopTimer()
    {
        _timer?.Dispose();
        _timer = null;
    }

    private void SetStatus(AgentPlanStatus next)
    {
        _status.Value = next;
        OnStatusChanged?.Invoke(next);
    }

    private void ApproveAndRun()
    {
        var list = new List<AgentPlanStep>(_steps.Peek());
        if (list.Count == 0) return;
        OnApproved?.Invoke(list);
        SetStatus(AgentPlanStatus.Running);
        AdvanceNextStep();
    }

    private void AdvanceNextStep()
    {
        StopTimer();
        var list = new List<AgentPlanStep>(_steps.Peek());
        int activeIdx = -1;
        for (int i = 0; i < list.Count; i++)
        {
            if (list[i].State == AgentPlanStepState.Pending)
            {
                activeIdx = i;
                break;
            }
        }
        if (activeIdx < 0)
        {
            SetStatus(AgentPlanStatus.Completed);
            return;
        }

        list[activeIdx] = list[activeIdx] with { State = AgentPlanStepState.Running };
        _steps.Value = list;

        if (Root?.Clock is not { } clock) return;
        int captured = activeIdx;
        _timer = clock.Schedule(StepDelay, () =>
        {
            _timer = null;
            if (!IsMounted || _status.Peek() != AgentPlanStatus.Running) return;
            var cur = new List<AgentPlanStep>(_steps.Peek());
            if (captured < cur.Count && cur[captured].State == AgentPlanStepState.Running)
            {
                cur[captured] = cur[captured] with { State = AgentPlanStepState.Done };
                _steps.Value = cur;
            }
            AdvanceNextStep();
        });
    }

    private void ResetPlan()
    {
        StopTimer();
        var src = Steps is { Count: > 0 } s ? s : s_defaultSteps;
        var fresh = new List<AgentPlanStep>(src.Count);
        for (int i = 0; i < src.Count; i++)
        {
            fresh.Add(src[i] with { State = AgentPlanStepState.Pending });
        }
        _steps.Value = fresh;
        _suggestionIndex.Value = 0;
        SetStatus(AgentPlanStatus.Draft);
    }

    protected override Node Build()
    {
        var storedSteps = _steps.Value;
        var storedStatus = _status.Value;
        int sugIdx = _suggestionIndex.Value;

        UseEffect(() =>
        {
            if (!_initialized.Peek())
            {
                _initialized.Value = true;
                var src = Steps is { Count: > 0 } s ? s : s_defaultSteps;
                _steps.Value = new List<AgentPlanStep>(src);
                if (Status.HasValue) _status.Value = Status.Value;
            }
            return null;
        });

        IReadOnlyList<AgentPlanStep> steps = _initialized.Peek() ? storedSteps : (Steps is { Count: > 0 } s ? s : s_defaultSteps);
        var activeStatus = Status ?? storedStatus;

        int doneCount = 0;
        for (int i = 0; i < steps.Count; i++)
        {
            if (steps[i].State is AgentPlanStepState.Done or AgentPlanStepState.Skipped) doneCount++;
        }

        // Header
        var header = new Div
        {
            Class = "flex flex-wrap items-start justify-between gap-2 border-b border-border-subtle pb-3",
            Children =
            [
                new Div
                {
                    Class = "flex flex-col gap-0.5 min-w-0",
                    Children =
                    [
                        new Div
                        {
                            Class = "flex items-center gap-1.5 text-[11px] font-medium text-muted",
                            Children =
                            [
                                ArcSpecialAiParts.Glyph(ArcIcons.Layers, "size-3.5 text-accent"),
                                new UIText("Execution plan"),
                                new Span("·"),
                                new UIText(ModelName),
                            ],
                        },
                        new UIText(Goal) { Class = "text-sm font-semibold tracking-tight text-foreground" },
                    ],
                },
                new Span(FormattableString.Invariant($"{doneCount}/{steps.Count} steps"))
                {
                    Class = ArcSpecialAiParts.Cn(
                        "rounded-pill px-2.5 py-0.5 text-[11px] font-medium tabular-nums shrink-0",
                        activeStatus == AgentPlanStatus.Completed
                            ? "bg-success-subtle text-success"
                            : activeStatus == AgentPlanStatus.Running
                                ? "bg-accent-subtle text-accent"
                                : "bg-surface-muted text-secondary"),
                },
            ],
        };

        // Steps list
        var stepRows = new NodeList(steps.Count);
        for (int i = 0; i < steps.Count; i++)
        {
            var step = steps[i];
            int idx = i;
            Node icon = step.State switch
            {
                AgentPlanStepState.Done => ArcSpecialAiParts.Glyph(ArcIcons.CircleCheck, "size-4 text-success shrink-0"),
                AgentPlanStepState.Running => ArcSpecialAiParts.Glyph(ArcIcons.LoaderCircle, "size-4 text-accent arc-ai-pulse shrink-0"),
                AgentPlanStepState.Failed => ArcSpecialAiParts.Glyph(ArcIcons.CircleX, "size-4 text-danger shrink-0"),
                AgentPlanStepState.Skipped => ArcSpecialAiParts.Glyph(ArcIcons.Minus, "size-4 text-muted shrink-0"),
                _ => new Span(FormattableString.Invariant($"{idx + 1}"))
                {
                    Class = "inline-flex size-4 shrink-0 items-center justify-center rounded-pill border border-border text-[10px] font-semibold text-muted tabular-nums",
                },
            };

            var trailing = new NodeList();
            if (!string.IsNullOrEmpty(step.Duration) && step.State == AgentPlanStepState.Done)
            {
                trailing.Add(new Span(step.Duration) { Class = "text-[11px] text-muted tabular-nums" });
            }
            if (activeStatus == AgentPlanStatus.Draft && steps.Count > 1)
            {
                var delBtn = new UIButton
                {
                    Class = "inline-flex size-6 items-center justify-center rounded-control border-0 bg-transparent text-muted hover:bg-danger-subtle hover:text-danger transition-colors cursor-pointer",
                    OnClick = _ =>
                    {
                        var cur = new List<AgentPlanStep>(_steps.Peek());
                        if (idx < cur.Count)
                        {
                            var removed = cur[idx];
                            cur.RemoveAt(idx);
                            _steps.Value = cur;
                            OnStepRemoved?.Invoke(removed);
                        }
                    },
                    Children = [ArcSpecialAiParts.Glyph(ArcIcons.X, "size-3")],
                };
                delBtn.Attributes["type"] = "button";
                delBtn.Attributes["aria-label"] = "Remove step " + step.Title;
                delBtn.Attributes["data-slot"] = "arc-agent-plan-remove";
                trailing.Add(delBtn);
            }

            var row = new Div
            {
                Key = step.Id,
                Class = ArcSpecialAiParts.Cn(
                    "flex items-start justify-between gap-2.5 rounded-panel border px-3 py-2.5 transition-colors",
                    step.State == AgentPlanStepState.Running
                        ? "border-accent/40 bg-accent-subtle/40"
                        : "border-border-subtle bg-surface-muted/30"),
                Children =
                [
                    new Div
                    {
                        Class = "flex items-start gap-2.5 min-w-0",
                        Children =
                        [
                            new Div { Class = "pt-0.5", Children = [icon] },
                            new Div
                            {
                                Class = "flex flex-col gap-0.5 min-w-0",
                                Children =
                                [
                                    new UIText(step.Title)
                                    {
                                        Class = ArcSpecialAiParts.Cn(
                                            "text-xs font-medium",
                                            step.State == AgentPlanStepState.Skipped ? "text-muted line-through" : "text-foreground"),
                                    },
                                    !string.IsNullOrEmpty(step.Detail)
                                        ? new UIText(step.Detail) { Class = "text-[11px] text-muted" }
                                        : new Span(),
                                ],
                            },
                        ],
                    },
                    new Div { Class = "flex items-center gap-1.5 shrink-0", Children = trailing },
                ],
            };
            row.Attributes["data-slot"] = "arc-agent-plan-step";
            stepRows.Add(row);
        }

        // Footer controls
        var footerControls = new NodeList();
        if (activeStatus == AgentPlanStatus.Draft)
        {
            var approveBtn = new UIButton
            {
                Class = "inline-flex h-8 items-center gap-1.5 rounded-control border-0 bg-accent px-3 text-xs font-medium text-accent-foreground hover:bg-accent-strong transition-colors cursor-pointer",
                OnClick = _ => ApproveAndRun(),
                Children = [ArcSpecialAiParts.Glyph(ArcIcons.Play, "size-3.5"), new UIText("Approve plan")],
            };
            approveBtn.Attributes["type"] = "button";
            approveBtn.Attributes["data-slot"] = "arc-agent-plan-approve";
            footerControls.Add(approveBtn);

            if (CanKeepPlanning && sugIdx < s_suggestions.Length)
            {
                var planBtn = new UIButton
                {
                    Class = "inline-flex h-8 items-center gap-1.5 rounded-control border border-border bg-surface px-3 text-xs font-medium text-secondary hover:bg-surface-muted hover:text-foreground transition-colors cursor-pointer",
                    OnClick = _ =>
                    {
                        var cur = new List<AgentPlanStep>(_steps.Peek());
                        int insertAt = Math.Max(0, cur.Count - 1);
                        cur.Insert(insertAt, s_suggestions[sugIdx]);
                        _steps.Value = cur;
                        _suggestionIndex.Value = sugIdx + 1;
                    },
                    Children = [ArcSpecialAiParts.Glyph(ArcIcons.Plus, "size-3.5"), new UIText("Keep planning")],
                };
                planBtn.Attributes["type"] = "button";
                planBtn.Attributes["data-slot"] = "arc-agent-plan-suggest";
                footerControls.Add(planBtn);
            }
        }
        else if (activeStatus == AgentPlanStatus.Running)
        {
            var pauseBtn = new UIButton
            {
                Class = "inline-flex h-8 items-center gap-1.5 rounded-control border border-border bg-surface px-3 text-xs font-medium text-foreground hover:bg-surface-muted cursor-pointer",
                OnClick = _ =>
                {
                    StopTimer();
                    SetStatus(AgentPlanStatus.Paused);
                },
                Children = [ArcSpecialAiParts.Glyph(ArcIcons.Pause, "size-3.5"), new UIText("Pause")],
            };
            pauseBtn.Attributes["type"] = "button";
            pauseBtn.Attributes["data-slot"] = "arc-agent-plan-pause";
            footerControls.Add(pauseBtn);
        }
        else if (activeStatus == AgentPlanStatus.Paused)
        {
            var resumeBtn = new UIButton
            {
                Class = "inline-flex h-8 items-center gap-1.5 rounded-control border-0 bg-accent px-3 text-xs font-medium text-accent-foreground hover:bg-accent-strong cursor-pointer",
                OnClick = _ =>
                {
                    var cur = new List<AgentPlanStep>(_steps.Peek());
                    for (int i = 0; i < cur.Count; i++)
                    {
                        if (cur[i].State == AgentPlanStepState.Running)
                        {
                            cur[i] = cur[i] with { State = AgentPlanStepState.Pending };
                        }
                    }
                    _steps.Value = cur;
                    SetStatus(AgentPlanStatus.Running);
                    AdvanceNextStep();
                },
                Children = [ArcSpecialAiParts.Glyph(ArcIcons.Play, "size-3.5"), new UIText("Resume")],
            };
            resumeBtn.Attributes["type"] = "button";
            resumeBtn.Attributes["data-slot"] = "arc-agent-plan-resume";
            footerControls.Add(resumeBtn);
        }
        else
        {
            var resetBtn = new UIButton
            {
                Class = "inline-flex h-8 items-center gap-1.5 rounded-control border border-border bg-surface px-3 text-xs font-medium text-foreground hover:bg-surface-muted cursor-pointer",
                OnClick = _ => ResetPlan(),
                Children = [ArcSpecialAiParts.Glyph(ArcIcons.RotateCcw, "size-3.5"), new UIText("Start over")],
            };
            resetBtn.Attributes["type"] = "button";
            resetBtn.Attributes["data-slot"] = "arc-agent-plan-reset";
            footerControls.Add(resetBtn);
        }

        var children = new NodeList
        {
            header,
            new Div { Class = "flex flex-col gap-2", Children = stepRows },
        };

        if (activeStatus == AgentPlanStatus.Completed && !string.IsNullOrEmpty(Summary))
        {
            children.Add(new Div
            {
                Class = "flex items-center gap-2 rounded-control border border-success/30 bg-success-subtle/60 px-3 py-2 text-xs text-success",
                Children =
                [
                    ArcSpecialAiParts.Glyph(ArcIcons.CheckCheck, "size-4 shrink-0"),
                    new UIText(Summary) { Class = "font-medium" },
                ],
            });
        }

        children.Add(new Div { Class = "flex flex-wrap items-center gap-2 pt-1", Children = footerControls });

        return ArcSpecialAiParts.Style(
            new Div { Children = children },
            "arc-agent-plan",
            "flex w-full flex-col gap-3 rounded-surface border border-border bg-surface p-5 shadow-resting text-foreground",
            Class,
            Rest);
    }
}
