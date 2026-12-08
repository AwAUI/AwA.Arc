using System;
using System.Collections.Generic;
using System.Globalization;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Special.Ai;

/// <summary>Functional kind of one step in an <see cref="AiWorkflow"/>.</summary>
public enum AiWorkflowStepKind
{
    Trigger,
    Ai,
    Action,
    Branch,
}

/// <summary>Runtime test status of one step in an <see cref="AiWorkflow"/>.</summary>
public enum AiWorkflowStepStatus
{
    Idle,
    Running,
    Done,
    Failed,
    Skipped,
}

/// <summary>One automation node in an <see cref="AiWorkflow"/>.</summary>
public sealed record AiWorkflowStep(
    string Id,
    AiWorkflowStepKind Kind,
    string Title,
    string AppName,
    string? OutputPreview = null,
    string? Duration = null,
    AiWorkflowStepStatus Status = AiWorkflowStepStatus.Idle);

/// <summary>
/// Vertical AI workflow rail with Trigger, AI, Branch, and Action nodes: add or remove steps,
/// trigger a live test run that steps down the connector rail, and inspect structured output previews.
/// </summary>
public sealed partial class AiWorkflow : Component
{
    private static readonly TimeSpan StepInterval = TimeSpan.FromMilliseconds(750);

    private static readonly AiWorkflowStep[] s_defaultSteps =
    [
        new("wf1", AiWorkflowStepKind.Trigger, "New inbound support email", "Mail", "From: ops@acme.io · \"Checkout webhook 502\"", "120ms"),
        new("wf2", AiWorkflowStepKind.Ai, "Classify urgency & extract account", "Arc AI", "Label: P1 Incident · Account: Acme Corp (Enterprise)", "640ms"),
        new("wf3", AiWorkflowStepKind.Branch, "Route by severity (P1 → On-call)", "Router", "Matched path: P1 Enterprise Escalation", "45ms"),
        new("wf4", AiWorkflowStepKind.Action, "Post alert to #incidents & open issue", "Tracker", "Created INC-419 · Notified @oncall-payments", "380ms"),
    ];

    private static readonly AiWorkflowStep[] s_catalog =
    [
        new("cat1", AiWorkflowStepKind.Ai, "Draft customer acknowledgement", "Arc AI", "Draft saved to Support Queue (142 words)", "520ms"),
        new("cat2", AiWorkflowStepKind.Action, "Append incident row to SLA sheet", "Database", "Inserted row #2094 in sla_events", "210ms"),
    ];

    private readonly State<List<AiWorkflowStep>> _steps = new(() => new List<AiWorkflowStep>());
    private readonly State<bool> _running = new(false);
    private readonly State<bool> _addMenuOpen = new(false);
    private readonly State<bool> _initialized = new(false);

    private IDisposable? _timer;

    public string Title { get; set; } = "Enterprise incident triage";
    public string Description { get; set; } = "Auto-classify inbound alerts, branch on severity, and page on-call.";
    public IReadOnlyList<AiWorkflowStep>? Steps { get; set; }
    public bool IsEditable { get; set; } = true;
    public Action<IReadOnlyList<AiWorkflowStep>>? OnStepsChanged { get; set; }
    public Action? OnRunCompleted { get; set; }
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

    private void RunWorkflow()
    {
        StopTimer();
        var list = new List<AiWorkflowStep>(_steps.Peek());
        if (list.Count == 0) return;

        for (int i = 0; i < list.Count; i++)
        {
            list[i] = list[i] with { Status = AiWorkflowStepStatus.Idle };
        }
        _steps.Value = list;
        _running.Value = true;
        _addMenuOpen.Value = false;

        RunStepAt(0);
    }

    private void RunStepAt(int idx)
    {
        var list = new List<AiWorkflowStep>(_steps.Peek());
        if (idx >= list.Count)
        {
            _running.Value = false;
            OnRunCompleted?.Invoke();
            return;
        }

        list[idx] = list[idx] with { Status = AiWorkflowStepStatus.Running };
        _steps.Value = list;

        if (Root?.Clock is not { } clock)
        {
            list[idx] = list[idx] with { Status = AiWorkflowStepStatus.Done };
            _steps.Value = list;
            RunStepAt(idx + 1);
            return;
        }

        _timer = clock.Schedule(StepInterval, () =>
        {
            _timer = null;
            if (!IsMounted) return;
            var cur = new List<AiWorkflowStep>(_steps.Peek());
            if (idx < cur.Count)
            {
                cur[idx] = cur[idx] with { Status = AiWorkflowStepStatus.Done };
                _steps.Value = cur;
            }
            RunStepAt(idx + 1);
        });
    }

    protected override Node Build()
    {
        var storedSteps = _steps.Value;
        bool running = _running.Value;
        bool addOpen = _addMenuOpen.Value;

        UseEffect(() =>
        {
            if (!_initialized.Peek())
            {
                _initialized.Value = true;
                var src = Steps is { Count: > 0 } s ? s : s_defaultSteps;
                _steps.Value = new List<AiWorkflowStep>(src);
            }
            return null;
        });

        IReadOnlyList<AiWorkflowStep> steps = _initialized.Peek() ? storedSteps : (Steps is { Count: > 0 } s ? s : s_defaultSteps);

        var runBtn = new UIButton
        {
            Disabled = running,
            Class = "inline-flex h-8 items-center gap-1.5 rounded-control border-0 bg-accent px-3 text-xs font-medium text-accent-foreground hover:bg-accent-strong disabled:opacity-50 transition-colors cursor-pointer shrink-0",
            OnClick = _ => RunWorkflow(),
            Children =
            [
                ArcSpecialAiParts.Glyph(running ? ArcIcons.LoaderCircle : ArcIcons.Play, ArcSpecialAiParts.Cn("size-3.5", running ? "arc-ai-pulse" : null)),
                new UIText(running ? "Running..." : "Test run"),
            ],
        };
        runBtn.Attributes["type"] = "button";
        runBtn.Attributes["data-slot"] = "arc-ai-workflow-run";

        var header = new Div
        {
            Class = "flex flex-wrap items-start justify-between gap-3 border-b border-border-subtle pb-3",
            Children =
            [
                new Div
                {
                    Class = "flex flex-col gap-0.5 min-w-0",
                    Children =
                    [
                        new UIText(Title) { Class = "text-sm font-semibold text-foreground" },
                        new UIText(Description) { Class = "text-xs text-muted" },
                    ],
                },
                runBtn,
            ],
        };

        // Vertical rail of step cards
        var railNodes = new NodeList(steps.Count * 2);
        for (int i = 0; i < steps.Count; i++)
        {
            var st = steps[i];
            int idx = i;
            bool isAi = st.Kind == AiWorkflowStepKind.Ai;
            var iconDoc = st.Kind switch
            {
                AiWorkflowStepKind.Trigger => ArcIcons.Zap,
                AiWorkflowStepKind.Ai => ArcIcons.Sparkles,
                AiWorkflowStepKind.Branch => ArcIcons.GitBranch,
                _ => ArcIcons.Server,
            };

            var topRight = new NodeList();
            if (st.Status == AiWorkflowStepStatus.Done && !string.IsNullOrEmpty(st.Duration))
            {
                topRight.Add(new Span(st.Duration) { Class = "text-[11px] text-success tabular-nums font-medium" });
                topRight.Add(ArcSpecialAiParts.Glyph(ArcIcons.CircleCheck, "size-3.5 text-success"));
            }
            else if (st.Status == AiWorkflowStepStatus.Running)
            {
                topRight.Add(new Span("Running") { Class = "text-[11px] text-accent font-medium arc-ai-pulse" });
            }
            else if (IsEditable && st.Kind != AiWorkflowStepKind.Trigger && !running)
            {
                var remBtn = new UIButton
                {
                    Class = "inline-flex size-6 items-center justify-center rounded-control border-0 bg-transparent text-muted hover:bg-danger-subtle hover:text-danger transition-colors cursor-pointer",
                    OnClick = _ =>
                    {
                        var cur = new List<AiWorkflowStep>(_steps.Peek());
                        if (idx < cur.Count)
                        {
                            cur.RemoveAt(idx);
                            _steps.Value = cur;
                            OnStepsChanged?.Invoke(cur);
                        }
                    },
                    Children = [ArcSpecialAiParts.Glyph(ArcIcons.X, "size-3")],
                };
                remBtn.Attributes["type"] = "button";
                remBtn.Attributes["aria-label"] = "Remove step";
                remBtn.Attributes["data-slot"] = "arc-ai-workflow-remove";
                topRight.Add(remBtn);
            }

            var cardChildren = new NodeList
            {
                new Div
                {
                    Class = "flex items-center justify-between gap-2",
                    Children =
                    [
                        new Div
                        {
                            Class = "flex items-center gap-2.5 min-w-0",
                            Children =
                            [
                                new Div
                                {
                                    Class = ArcSpecialAiParts.Cn(
                                        "flex size-7 shrink-0 items-center justify-center rounded-control border",
                                        isAi
                                            ? "border-accent/30 bg-accent-subtle text-accent"
                                            : "border-border bg-surface text-secondary"),
                                    Children = [ArcSpecialAiParts.Glyph(iconDoc, "size-3.5")],
                                },
                                new Div
                                {
                                    Class = "flex flex-col min-w-0",
                                    Children =
                                    [
                                        new UIText(st.Title) { Class = "truncate text-xs font-medium text-foreground" },
                                        new UIText(FormattableString.Invariant($"{st.AppName} · {st.Kind}")) { Class = "text-[10px] text-muted" },
                                    ],
                                },
                            ],
                        },
                        new Div { Class = "flex items-center gap-1.5 shrink-0", Children = topRight },
                    ],
                },
            };

            if (st.Status == AiWorkflowStepStatus.Done && !string.IsNullOrEmpty(st.OutputPreview))
            {
                cardChildren.Add(new Div
                {
                    Class = "mt-2 rounded-control border border-border-subtle bg-surface px-2.5 py-1.5 text-[11px] font-mono text-secondary",
                    Children = [new UIText(st.OutputPreview)],
                });
            }

            var stepCard = new Div
            {
                Key = st.Id,
                Class = ArcSpecialAiParts.Cn(
                    "flex flex-col rounded-panel border px-3 py-2.5 transition-colors",
                    st.Status == AiWorkflowStepStatus.Running
                        ? "border-accent bg-accent-subtle/40"
                        : st.Status == AiWorkflowStepStatus.Done
                            ? "border-success/30 bg-success-subtle/20"
                            : "border-border-subtle bg-surface-muted/35"),
                Children = cardChildren,
            };
            stepCard.Attributes["data-slot"] = "arc-ai-workflow-step";
            railNodes.Add(stepCard);

            if (i < steps.Count - 1)
            {
                railNodes.Add(new Div
                {
                    Class = "ml-6 h-3 w-0.5 bg-border",
                });
            }
        }

        var rootChildren = new NodeList
        {
            header,
            new Div { Class = "flex flex-col", Children = railNodes },
        };

        if (IsEditable && !running)
        {
            var addToggle = new UIButton
            {
                Class = "inline-flex items-center gap-1.5 self-start rounded-control border border-dashed border-border px-3 py-1.5 text-xs font-medium text-secondary hover:border-border-strong hover:text-foreground transition-colors cursor-pointer",
                OnClick = _ => _addMenuOpen.Value = !addOpen,
                Children = [ArcSpecialAiParts.Glyph(ArcIcons.Plus, "size-3.5"), new UIText("Add step")],
            };
            addToggle.Attributes["type"] = "button";
            addToggle.Attributes["data-slot"] = "arc-ai-workflow-add";
            rootChildren.Add(addToggle);

            if (addOpen)
            {
                var catButtons = new NodeList(s_catalog.Length);
                for (int i = 0; i < s_catalog.Length; i++)
                {
                    var template = s_catalog[i];
                    var cBtn = new UIButton
                    {
                        Key = template.Id,
                        Class = "flex w-full items-center justify-between gap-2 rounded-control border-0 bg-transparent px-2.5 py-1.5 text-left text-xs text-foreground hover:bg-surface-muted cursor-pointer",
                        OnClick = _ =>
                        {
                            var cur = new List<AiWorkflowStep>(_steps.Peek())
                            {
                                template with { Id = ArcSpecialAiParts.NextId("wf"), Status = AiWorkflowStepStatus.Idle },
                            };
                            _steps.Value = cur;
                            _addMenuOpen.Value = false;
                            OnStepsChanged?.Invoke(cur);
                        },
                        Children =
                        [
                            new UIText(template.Title) { Class = "font-medium" },
                            new Span(template.AppName) { Class = "text-[11px] text-muted" },
                        ],
                    };
                    cBtn.Attributes["type"] = "button";
                    catButtons.Add(cBtn);
                }

                rootChildren.Add(new Div
                {
                    Class = "flex flex-col rounded-panel border border-border bg-surface-raised p-1 shadow-raised",
                    Children = catButtons,
                });
            }
        }

        return ArcSpecialAiParts.Style(
            new Div { Children = rootChildren },
            "arc-ai-workflow",
            "flex w-full flex-col gap-3 rounded-surface border border-border bg-surface p-5 shadow-resting text-foreground",
            Class,
            Rest);
    }
}
