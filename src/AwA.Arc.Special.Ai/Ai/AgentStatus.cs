using System;
using System.Collections.Generic;
using System.Globalization;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Special.Ai;

/// <summary>Live run state displayed by <see cref="AgentStatus"/>.</summary>
public enum AgentStatusRunState
{
    Idle,
    Running,
    Paused,
    WaitingApproval,
    Completed,
    Failed,
    Stopped,
}

/// <summary>State of one step row inside the expanded <see cref="AgentStatus"/> drawer.</summary>
public enum AgentStatusStepState
{
    Pending,
    Active,
    Done,
    Waiting,
    Failed,
    Skipped,
}

/// <summary>One activity step shown inside <see cref="AgentStatus"/>.</summary>
public sealed record AgentStatusStep(
    string Id,
    string Label,
    AgentStatusStepState State,
    string? Detail = null);

/// <summary>
/// Compact expandable agent run status pill and drawer: live elapsed clock, current activity headline,
/// step log with progress badges, and contextual Pause / Resume / Approve / Deny / Retry / Stop controls.
/// </summary>
public sealed partial class AgentStatus : Component
{
    private static readonly TimeSpan TickInterval = TimeSpan.FromMilliseconds(1000);

    private static readonly AgentStatusStep[] s_defaultSteps =
    [
        new("st1", "Scanned 14 workspace modules", AgentStatusStepState.Done, "1.8s"),
        new("st2", "Generated migration & unit tests", AgentStatusStepState.Done, "4.2s"),
        new("st3", "Deploy preview to staging cluster", AgentStatusStepState.Waiting, "Approval required"),
        new("st4", "Run post-deploy smoke suite", AgentStatusStepState.Pending, "Queued"),
    ];

    private readonly State<AgentStatusRunState> _state = new(AgentStatusRunState.WaitingApproval);
    private readonly State<bool> _expanded = new(true);
    private readonly State<int> _elapsedSec = new(14);
    private readonly State<string?> _notice = new((string?)null);
    private readonly State<bool> _initialized = new(false);

    private IDisposable? _timer;

    public AgentStatusRunState? Status { get; set; }
    public string AgentName { get; set; } = "Deploy Agent";
    public string ModelName { get; set; } = "claude-sonnet";
    public string? Activity { get; set; }
    public IReadOnlyList<AgentStatusStep>? Steps { get; set; }
    public bool DefaultExpanded { get; set; } = true;
    public Action<AgentStatusRunState>? OnStatusChanged { get; set; }
    public Action? OnApprove { get; set; }
    public Action? OnDeny { get; set; }
    public Action? OnPause { get; set; }
    public Action? OnResume { get; set; }
    public Action? OnStop { get; set; }
    public Action? OnRetry { get; set; }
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

    private void EnsureTicker()
    {
        if (_timer is not null || !IsMounted || Root?.Clock is not { } clock) return;

        void ScheduleNext() => _timer = clock.Schedule(TickInterval, OnTick);

        void OnTick()
        {
            _timer = null;
            if (!IsMounted) return;
            var cur = Status ?? _state.Peek();
            if (cur == AgentStatusRunState.Running)
            {
                _elapsedSec.Value = _elapsedSec.Peek() + 1;
                if (_elapsedSec.Peek() >= 19)
                {
                    SetState(AgentStatusRunState.Completed, "Staging deployment verified · 4/4 checks green.");
                    return;
                }
                ScheduleNext();
            }
        }

        ScheduleNext();
    }

    private void SetState(AgentStatusRunState next, string? notice = null)
    {
        _state.Value = next;
        _notice.Value = notice;
        OnStatusChanged?.Invoke(next);
        if (next == AgentStatusRunState.Running) EnsureTicker();
        else StopTimer();
    }

    protected override Node Build()
    {
        var stored = _state.Value;
        bool expanded = _expanded.Value;
        int sec = _elapsedSec.Value;
        string? notice = _notice.Value;

        UseEffect(() =>
        {
            if (!_initialized.Peek())
            {
                _initialized.Value = true;
                _expanded.Value = DefaultExpanded;
                if (Status.HasValue) _state.Value = Status.Value;
            }
            if ((Status ?? _state.Peek()) == AgentStatusRunState.Running) EnsureTicker();
            return null;
        }, Status);

        var runState = Status ?? stored;
        var steps = Steps is { Count: > 0 } s ? s : BuildDynamicSteps(runState);

        string headline = Activity ?? HeadlineFor(runState);
        string clockText = FormattableString.Invariant($"{sec / 60}:{sec % 60:00}");

        // Status indicator dot
        var dot = new Span
        {
            Class = ArcSpecialAiParts.Cn(
                "size-2.5 rounded-pill shrink-0",
                runState switch
                {
                    AgentStatusRunState.Running => "bg-accent arc-ai-pulse",
                    AgentStatusRunState.WaitingApproval => "bg-warning arc-ai-pulse",
                    AgentStatusRunState.Completed => "bg-success",
                    AgentStatusRunState.Failed => "bg-danger",
                    _ => "bg-muted",
                }),
        };

        var toggleBtn = new UIButton
        {
            Class = "flex w-full items-center justify-between gap-3 border-0 bg-transparent p-0 text-left cursor-pointer",
            OnClick = _ => _expanded.Value = !expanded,
            Children =
            [
                new Div
                {
                    Class = "flex items-center gap-2.5 min-w-0",
                    Children =
                    [
                        dot,
                        new Div
                        {
                            Class = "flex flex-col min-w-0",
                            Children =
                            [
                                new UIText(headline) { Class = "truncate text-xs font-semibold text-foreground" },
                                new UIText(FormattableString.Invariant($"{AgentName} · {ModelName}")) { Class = "truncate text-[11px] text-muted" },
                            ],
                        },
                    ],
                },
                new Div
                {
                    Class = "flex items-center gap-2 shrink-0",
                    Children =
                    [
                        new Span(clockText) { Class = "rounded-pill bg-surface-muted px-2 py-0.5 text-[11px] font-medium text-secondary tabular-nums" },
                        ArcSpecialAiParts.Glyph(expanded ? ArcIcons.ChevronDown : ArcIcons.ChevronRight, "size-4 text-muted"),
                    ],
                },
            ],
        };
        toggleBtn.Attributes["type"] = "button";
        toggleBtn.Attributes["data-slot"] = "arc-agent-status-toggle";

        var rootChildren = new NodeList { toggleBtn };

        if (expanded)
        {
            var stepNodes = new NodeList(steps.Count);
            for (int i = 0; i < steps.Count; i++)
            {
                var st = steps[i];
                var stIcon = st.State switch
                {
                    AgentStatusStepState.Done => ArcSpecialAiParts.Glyph(ArcIcons.CircleCheck, "size-3.5 text-success shrink-0"),
                    AgentStatusStepState.Active => ArcSpecialAiParts.Glyph(ArcIcons.LoaderCircle, "size-3.5 text-accent arc-ai-pulse shrink-0"),
                    AgentStatusStepState.Waiting => ArcSpecialAiParts.Glyph(ArcIcons.CircleAlert, "size-3.5 text-warning shrink-0"),
                    AgentStatusStepState.Failed => ArcSpecialAiParts.Glyph(ArcIcons.CircleX, "size-3.5 text-danger shrink-0"),
                    _ => ArcSpecialAiParts.Glyph(ArcIcons.CircleDot, "size-3.5 text-muted shrink-0"),
                };
                stepNodes.Add(new Div
                {
                    Key = st.Id,
                    Class = "flex items-center justify-between gap-2 text-xs",
                    Children =
                    [
                        new Div
                        {
                            Class = "flex items-center gap-2 min-w-0",
                            Children =
                            [
                                stIcon,
                                new UIText(st.Label)
                                {
                                    Class = ArcSpecialAiParts.Cn(
                                        "truncate",
                                        st.State is AgentStatusStepState.Pending or AgentStatusStepState.Skipped ? "text-muted" : "text-foreground"),
                                },
                            ],
                        },
                        !string.IsNullOrEmpty(st.Detail)
                            ? new Span(st.Detail) { Class = "text-[11px] text-muted shrink-0 tabular-nums" }
                            : new Span(),
                    ],
                });
            }

            var actions = BuildActions(runState);
            var drawerChildren = new NodeList
            {
                new Div { Class = "flex flex-col gap-2 border-t border-border-subtle pt-3", Children = stepNodes },
            };

            if (!string.IsNullOrEmpty(notice))
            {
                drawerChildren.Add(new UIText(notice) { Class = "rounded-control bg-surface-muted/70 px-2.5 py-1.5 text-[11px] text-secondary" });
            }

            drawerChildren.Add(new Div { Class = "flex flex-wrap items-center gap-2 pt-1", Children = actions });
            rootChildren.Add(new Div { Class = "flex flex-col gap-2.5", Children = drawerChildren });
        }

        return ArcSpecialAiParts.Style(
            new Div { Children = rootChildren },
            "arc-agent-status",
            "flex w-full flex-col gap-3 rounded-surface border border-border bg-surface px-4 py-3.5 shadow-resting text-foreground",
            Class,
            Rest);
    }

    private NodeList BuildActions(AgentStatusRunState runState)
    {
        var actions = new NodeList();
        if (runState == AgentStatusRunState.WaitingApproval)
        {
            var approve = MakeBtn("Approve deploy", true, "arc-agent-status-approve", () =>
            {
                SetState(AgentStatusRunState.Running, "Approved — deploying to staging...");
                OnApprove?.Invoke();
            });
            var deny = MakeBtn("Deny", false, "arc-agent-status-deny", () =>
            {
                SetState(AgentStatusRunState.Stopped, "Denied — staging deployment skipped.");
                OnDeny?.Invoke();
            });
            actions.Add(approve);
            actions.Add(deny);
        }
        else if (runState == AgentStatusRunState.Running)
        {
            actions.Add(MakeBtn("Pause", false, "arc-agent-status-pause", () =>
            {
                SetState(AgentStatusRunState.Paused, "Run paused.");
                OnPause?.Invoke();
            }));
            actions.Add(MakeBtn("Stop", false, "arc-agent-status-stop", () =>
            {
                SetState(AgentStatusRunState.Stopped, "Run stopped by user.");
                OnStop?.Invoke();
            }));
        }
        else if (runState == AgentStatusRunState.Paused)
        {
            actions.Add(MakeBtn("Resume", true, "arc-agent-status-resume", () =>
            {
                SetState(AgentStatusRunState.Running, "Resumed run.");
                OnResume?.Invoke();
            }));
        }
        else if (runState == AgentStatusRunState.Failed)
        {
            actions.Add(MakeBtn("Retry step", true, "arc-agent-status-retry", () =>
            {
                SetState(AgentStatusRunState.Running, "Retrying failed step...");
                OnRetry?.Invoke();
            }));
        }
        else
        {
            actions.Add(MakeBtn("Restart preview", false, "arc-agent-status-restart", () =>
            {
                _elapsedSec.Value = 14;
                SetState(AgentStatusRunState.WaitingApproval, null);
            }));
        }
        return actions;
    }

    private static UIButton MakeBtn(string text, bool primary, string slot, Action onClick)
    {
        var btn = new UIButton(text)
        {
            Class = primary
                ? "inline-flex h-7 items-center rounded-control border-0 bg-accent px-2.5 text-xs font-medium text-accent-foreground hover:bg-accent-strong transition-colors cursor-pointer"
                : "inline-flex h-7 items-center rounded-control border border-border bg-surface px-2.5 text-xs font-medium text-secondary hover:bg-surface-muted hover:text-foreground transition-colors cursor-pointer",
            OnClick = _ => onClick(),
        };
        btn.Attributes["type"] = "button";
        btn.Attributes["data-slot"] = slot;
        return btn;
    }

    private static AgentStatusStep[] BuildDynamicSteps(AgentStatusRunState state) => state switch
    {
        AgentStatusRunState.Running =>
        [
            s_defaultSteps[0],
            s_defaultSteps[1],
            new("st3", "Deploying preview to staging cluster", AgentStatusStepState.Active, "In progress"),
            s_defaultSteps[3],
        ],
        AgentStatusRunState.Completed =>
        [
            s_defaultSteps[0],
            s_defaultSteps[1],
            new("st3", "Deployed preview to staging cluster", AgentStatusStepState.Done, "3.1s"),
            new("st4", "Post-deploy smoke suite passed", AgentStatusStepState.Done, "1.9s"),
        ],
        AgentStatusRunState.Stopped =>
        [
            s_defaultSteps[0],
            s_defaultSteps[1],
            new("st3", "Staging deploy skipped", AgentStatusStepState.Skipped, "Cancelled"),
            new("st4", "Post-deploy smoke suite skipped", AgentStatusStepState.Skipped, "Cancelled"),
        ],
        _ => s_defaultSteps,
    };

    private static string HeadlineFor(AgentStatusRunState state) => state switch
    {
        AgentStatusRunState.Idle => "Ready to start",
        AgentStatusRunState.Running => "Deploying preview to staging...",
        AgentStatusRunState.Paused => "Paused",
        AgentStatusRunState.WaitingApproval => "Waiting on you to deploy to staging",
        AgentStatusRunState.Completed => "Done · 4 steps completed",
        AgentStatusRunState.Failed => "Step failed · Needs retry",
        AgentStatusRunState.Stopped => "Stopped",
        _ => "Ready",
    };
}
