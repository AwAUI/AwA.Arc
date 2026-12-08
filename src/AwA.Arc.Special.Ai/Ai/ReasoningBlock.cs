using System;
using System.Collections.Generic;
using System.Globalization;
using AwAUI;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Special.Ai;

/// <summary>Lifecycle phase of <see cref="ReasoningBlock"/>.</summary>
public enum ReasoningStatus
{
    Idle = 0,
    Thinking = 1,
    Done = 2,
    Error = 3,
}

/// <summary>Visual chrome density for <see cref="ReasoningBlock"/>.</summary>
public enum ReasoningBlockVariant
{
    Card = 0,
    Minimal = 1,
}

/// <summary>One structured chain-of-thought step rendered inside <see cref="ReasoningBlock"/>.</summary>
public sealed record ReasoningStep(string Heading, string Text);

/// <summary>
/// Collapsible AI reasoning / chain-of-thought block with live elapsed thinking timer,
/// streamed multi-step timeline, stop/replay controls, and error state.
/// </summary>
public sealed partial class ReasoningBlock : Component
{
    private static readonly IReadOnlyList<ReasoningStep> s_defaultSteps =
    [
        new("Inspecting token budget", "The prompt includes 3,420 input tokens with 1,840 reusable prefix tokens eligible for prompt caching."),
        new("Evaluating tool dependencies", "Only the pricing table lookup needs fresh data; schema validation can run locally without an extra round trip."),
        new("Composing final response", "Formatting output into concise bullet points with explicit cost deltas and verifying every invariant."),
    ];

    private readonly State<bool> _expanded = new(true);
    private readonly State<ReasoningStatus> _simStatus = new(ReasoningStatus.Done);
    private readonly State<double> _simElapsed = new(3.4);
    private readonly State<int> _visibleSteps = new(3);
    private IDisposable? _timer;
    private bool _synced;

    /// <summary>Explicit status. Leave null to let AutoPlay/Replay stream steps live.</summary>
    public ReasoningStatus? Status { get; set; }

    /// <summary>Card or minimal inline drawer styling.</summary>
    public ReasoningBlockVariant Variant { get; set; } = ReasoningBlockVariant.Card;

    /// <summary>Structured reasoning steps; defaults to 3 sample steps.</summary>
    public IReadOnlyList<ReasoningStep>? Steps { get; set; }

    /// <summary>Optional single-string reasoning text used when <see cref="Steps"/> is not set.</summary>
    public string? Reasoning { get; set; }

    /// <summary>Explicit elapsed thinking duration in seconds.</summary>
    public double? ElapsedSeconds { get; set; }

    /// <summary>Initial expanded state of the reasoning body.</summary>
    public bool IsExpanded { get; set; } = true;

    /// <summary>Error message when status is <see cref="ReasoningStatus.Error"/>.</summary>
    public string? ErrorText { get; set; }

    /// <summary>Shows a Stop button while thinking.</summary>
    public bool AllowsStop { get; set; } = true;

    /// <summary>Automatically streams the simulated steps on mount when <see cref="Status"/> is null.</summary>
    public bool AutoPlay { get; set; } = true;

    /// <summary>Invoked when the drawer is expanded or collapsed.</summary>
    public Action<bool>? OnExpandedChanged { get; set; }

    /// <summary>Invoked when the user clicks Stop during thinking.</summary>
    public Action? OnStop { get; set; }

    /// <summary>Invoked when the user clicks Replay or Retry.</summary>
    public Action? OnRetry { get; set; }

    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override void OnMount()
    {
        if (Status is null && AutoPlay)
        {
            StartStream();
        }
    }

    protected override void OnUnmount()
    {
        _timer?.Dispose();
        _timer = null;
    }

    private IReadOnlyList<ReasoningStep> EffectiveSteps()
    {
        if (Steps is { Count: > 0 }) return Steps;
        if (!string.IsNullOrWhiteSpace(Reasoning)) return [new ReasoningStep("Reasoning", Reasoning)];
        return s_defaultSteps;
    }

    private void StartStream()
    {
        _timer?.Dispose();
        _timer = null;
        var steps = EffectiveSteps();
        _simStatus.Value = ReasoningStatus.Thinking;
        _simElapsed.Value = 0.2;
        _visibleSteps.Value = 1;

        var clock = Root?.Clock;
        if (clock is null)
        {
            _visibleSteps.Value = steps.Count;
            _simElapsed.Value = 3.4;
            _simStatus.Value = ReasoningStatus.Done;
            return;
        }

        void ScheduleNext() => _timer = clock.Schedule(TimeSpan.FromMilliseconds(180), OnTick);

        void OnTick()
        {
            _timer = null;
            if (!IsMounted || _simStatus.Peek() != ReasoningStatus.Thinking) return;

            double nextElapsed = _simElapsed.Peek() + 0.18;
            _simElapsed.Value = nextElapsed;
            int targetShown = Math.Clamp(1 + (int)(nextElapsed / 0.85), 1, steps.Count);
            if (targetShown != _visibleSteps.Peek())
            {
                _visibleSteps.Value = targetShown;
            }
            if (nextElapsed >= steps.Count * 0.95)
            {
                _visibleSteps.Value = steps.Count;
                _simStatus.Value = ReasoningStatus.Done;
                return;
            }
            ScheduleNext();
        }

        ScheduleNext();
    }

    private void StopStream()
    {
        _timer?.Dispose();
        _timer = null;
        if (Status is null)
        {
            _simStatus.Value = ReasoningStatus.Done;
        }
        OnStop?.Invoke();
    }

    protected override Node Build()
    {
        if (!_synced)
        {
            _synced = true;
            _expanded.Value = IsExpanded;
        }

        var steps = EffectiveSteps();
        var status = Status ?? _simStatus.Value;
        bool expanded = _expanded.Value;
        double elapsed = ElapsedSeconds ?? _simElapsed.Value;
        int shownCount = Status is null ? Math.Clamp(_visibleSteps.Value, 0, steps.Count) : steps.Count;

        string headline = status switch
        {
            ReasoningStatus.Thinking => FormattableString.Invariant($"Thinking · {elapsed:0.0}s"),
            ReasoningStatus.Done => FormattableString.Invariant($"Thought for {elapsed:0.1}s · {steps.Count} steps"),
            ReasoningStatus.Error => "Reasoning interrupted",
            _ => "Reasoning ready",
        };

        var toggleBtn = new UIButton
        {
            Class = "flex min-w-0 flex-1 items-center gap-2 text-left cursor-pointer",
            OnClick = _ =>
            {
                bool next = !_expanded.Peek();
                _expanded.Value = next;
                OnExpandedChanged?.Invoke(next);
            },
            Children =
            [
                ArcSpecialAiParts.Glyph(
                    status == ReasoningStatus.Error ? ArcIcons.CircleAlert : ArcIcons.Brain,
                    ArcSpecialAiParts.Cn(
                        "size-4 shrink-0",
                        status == ReasoningStatus.Thinking ? "text-accent arc-ai-pulse" :
                        status == ReasoningStatus.Error ? "text-danger" : "text-secondary")),
                new UIText(headline)
                {
                    Class = ArcSpecialAiParts.Cn(
                        "text-xs font-semibold tabular-nums",
                        status == ReasoningStatus.Thinking ? "text-accent" : "text-foreground"),
                },
                ArcSpecialAiParts.Glyph(expanded ? ArcIcons.ChevronDown : ArcIcons.ChevronRight, "size-3.5 shrink-0 text-muted"),
            ],
        };
        toggleBtn.Attributes["data-slot"] = "arc-reasoning-block-toggle";

        var actionNodes = new NodeList();
        if (status == ReasoningStatus.Thinking && AllowsStop)
        {
            var stopBtn = new UIButton
            {
                Class = "inline-flex h-6 items-center gap-1 rounded-pill border border-border-subtle bg-surface-muted px-2 text-[11px] font-medium text-secondary hover:text-foreground cursor-pointer",
                OnClick = _ => StopStream(),
                Children =
                [
                    ArcSpecialAiParts.Glyph(ArcIcons.Pause, "size-3 shrink-0"),
                    new UIText("Stop"),
                ],
            };
            stopBtn.Attributes["data-slot"] = "arc-reasoning-block-stop";
            actionNodes.Add(stopBtn);
        }
        else
        {
            var replayBtn = new UIButton
            {
                Class = "inline-flex h-6 items-center gap-1 rounded-pill border border-border-subtle bg-surface-muted px-2 text-[11px] font-medium text-secondary hover:text-foreground cursor-pointer",
                OnClick = _ =>
                {
                    OnRetry?.Invoke();
                    if (Status is null) StartStream();
                },
                Children =
                [
                    ArcSpecialAiParts.Glyph(ArcIcons.RotateCcw, "size-3 shrink-0"),
                    new UIText(status == ReasoningStatus.Error ? "Retry" : "Replay"),
                ],
            };
            replayBtn.Attributes["data-slot"] = "arc-reasoning-block-replay";
            actionNodes.Add(replayBtn);
        }

        var children = new NodeList
        {
            new Div
            {
                Class = "flex items-center justify-between gap-2",
                Children = [toggleBtn, new Div { Class = "flex items-center gap-1.5", Children = actionNodes }],
            },
        };

        if (status == ReasoningStatus.Error)
        {
            children.Add(new Div
            {
                Class = "rounded-control bg-danger-subtle px-3 py-2 text-xs text-danger",
                Children = [new UIText(ErrorText ?? "The reasoning stream stopped unexpectedly.")],
            });
        }

        if (expanded && shownCount > 0)
        {
            var stepNodes = new NodeList();
            for (int i = 0; i < shownCount; i++)
            {
                var step = steps[i];
                bool isActiveStep = status == ReasoningStatus.Thinking && i == shownCount - 1;
                stepNodes.Add(new Div
                {
                    Class = "flex gap-2.5",
                    Children =
                    [
                        new Div
                        {
                            Class = "flex flex-col items-center pt-1",
                            Children =
                            [
                                new Span
                                {
                                    Class = ArcSpecialAiParts.Cn(
                                        "size-2 shrink-0 rounded-pill",
                                        isActiveStep ? "bg-accent arc-ai-pulse" : "bg-border-strong"),
                                },
                                i < shownCount - 1
                                    ? new Div { Class = "mt-1 w-px flex-1 bg-border-subtle" }
                                    : new Span(),
                            ],
                        },
                        new Div
                        {
                            Class = "flex flex-col gap-0.5 pb-2",
                            Children =
                            [
                                new UIText(step.Heading) { Class = "text-xs font-semibold text-foreground" },
                                new UIText(step.Text) { Class = "text-xs leading-relaxed text-secondary" },
                            ],
                        },
                    ],
                });
            }

            var body = new Div
            {
                Class = "flex flex-col border-t border-border-subtle pt-3",
                Children = stepNodes,
            };
            body.Attributes["data-slot"] = "arc-reasoning-block-body";
            children.Add(body);
        }

        string surfaceClasses = Variant == ReasoningBlockVariant.Minimal
            ? "flex w-full max-w-2xl flex-col gap-2 rounded-panel border border-border-subtle bg-surface-muted/40 px-3.5 py-2.5"
            : "flex w-full max-w-2xl flex-col gap-2.5 rounded-surface border border-border bg-surface p-4 shadow-resting";

        var root = new Div { Children = children };
        return ArcSpecialAiParts.Style(root, "arc-reasoning-block", surfaceClasses, Class, Rest);
    }
}
