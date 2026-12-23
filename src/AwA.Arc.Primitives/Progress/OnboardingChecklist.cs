using System;
using System.Collections.Generic;
using System.Globalization;
using System.Threading.Tasks;
using AwA.Arc.Motion;
using AwAUI;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc;

/// <summary>Single step item inside <see cref="OnboardingChecklist"/>.</summary>
public sealed record OnboardingStep(
    string Id,
    string Title,
    string? Description = null,
    bool Completed = false,
    string? ActionLabel = null,
    Action? OnAction = null,
    string? EstimatedTime = null)
{
    /// <summary>
    /// Optional asynchronous action invoked when the step's CTA button is clicked.
    /// While running, the step shows a pending spinner; on completion it checks the step off;
    /// on exception it reveals an inline error message and lets the user retry.
    /// </summary>
    public Func<Task>? AsyncAction { get; init; }
}

/// <summary>
/// Arc onboarding checklist (1:1 port of official <c>TKCode.Arc/Progress/OnboardingChecklist</c> with
/// 100% AwA.Arc backward compatibility):
/// <para>
/// Pairs a retained <see cref="DrawingSurface"/> progress ring (spring-swept arc + stroke-drawn completion tick),
/// live count and title swap, interactive step checkboxes with a 720ms settling strikethrough window before folding
/// into a collapsible completed group, auto-advancing expansion to the next unfinished step, async step actions
/// with spinner and inline error recovery, lazy collapsed subtrees, keyboard navigation (<c>ArrowUp</c>/<c>ArrowDown</c>/<c>Home</c>/<c>End</c>),
/// responsive narrow mode (&le;380px), and zero idle timers or per-frame DOM rebuilds.
/// </para>
/// </summary>
public sealed partial class OnboardingChecklist : Component
{
    private const double MaxFrameDt = 0.05;

    // ---- Model & structural revision ----
    private OnboardingChecklistModel _model => field ??= new();
    private State<int> _revision => field ??= new(0);
    private State<bool> _collapsed => field ??= new(false);
    private State<bool> _dismissed => field ??= new(false);
    private State<bool> _narrow => field ??= new(false);

    // ---- Retained DrawingSurface & imperative animation state (0 per-frame DOM rebuilds!) ----
    private OnboardingChecklistRingEngine _ringEngine => field ??= new();
    private Ref<Element> _rootRef => field ??= new();
    private Ref<Element> _ringSurfaceRef => field ??= new();
    private Ref<Element> _countNumberRef => field ??= new();
    private Dictionary<string, Ref<Element>> _titleBtnRefs => field ??= new(StringComparer.Ordinal);
    private Dictionary<string, float> _settleDeadlines => field ??= new(StringComparer.Ordinal);

    private Action<DrawingSurfacePaintContext>? _ringPaintDelegate;
    private IDisposable? _frameSchedule;
    private Action? _tickAction;

    private bool _initialized;
    private bool _defaultCollapsedApplied;
    private bool _readyFired;
    private int _ringPaintVersion;
    private float _clockSeconds;
    private TimeSpan _lastFrameTime;
    private int _lastCountShown = -1;
    private float _countRollOffset;
    private float _countRollVel;

    // ---- Diagnostics for fidelity & perf verification ----
    internal int BuildCount { get; private set; }
    internal int RingPaintCount { get; private set; }
    internal int FrameTickCount { get; private set; }
    internal bool IsAnimationLoopActive => _frameSchedule is not null;
    internal int PendingSettleCount => _settleDeadlines.Count;

    // ---- Public Properties (100% backward compatible + TKCode.Arc 1:1 parity) ----

    /// <summary>Heading shown while steps remain.</summary>
    public string Title { get; set; } = "Get started";

    /// <summary>Heading shown once every step is completed (when <see cref="UseDoneTitle"/> is enabled).</summary>
    public string DoneTitle { get; set; } = "You’re all set";

    /// <summary>When true, swaps the header title to <see cref="DoneTitle"/> once all steps are complete.</summary>
    public bool UseDoneTitle { get; set; } = true;

    /// <summary>Optional subtitle shown beneath the title. When null, displays the live completion counter.</summary>
    public string? Subtitle { get; set; }

    /// <summary>Ordered checklist steps.</summary>
    public IReadOnlyList<OnboardingStep> Steps { get; set; } = Array.Empty<OnboardingStep>();

    /// <summary>Controlled set of completed step IDs. When null, completion state is managed internally.</summary>
    public IReadOnlyCollection<string>? CompletedIds { get; set; }

    /// <summary>Invoked when any step's completion state is toggled.</summary>
    public Action<string, bool>? StepToggled { get; set; }

    /// <summary>Invoked with the ordered list of completed step IDs whenever completion changes through user interaction.</summary>
    public Action<IReadOnlyList<string>>? CompletedChanged { get; set; }

    /// <summary>Invoked when a step's inline CTA button is clicked.</summary>
    public Action<OnboardingStep>? StepAction { get; set; }

    /// <summary>Starts the checklist collapsed when true.</summary>
    public bool DefaultCollapsed { get; set; }

    /// <summary>Controlled hidden/collapsed state (matches <c>TKCode.Arc</c> <c>IsHidden</c>). Overrides internal collapse state when non-null.</summary>
    public bool? IsHidden { get; set; }

    /// <summary>Raised when a user toggles visibility of the checklist body.</summary>
    public Action<bool>? HiddenChanged { get; set; }

    /// <summary>Shows a dismiss button in the header when true.</summary>
    public bool Dismissible { get; set; }

    /// <summary>Invoked when the user dismisses the checklist.</summary>
    public Action? OnDismiss { get; set; }

    /// <summary>Message shown in the completion banner when all steps are completed.</summary>
    public string CompletedMessage { get; set; } = "All set! You completed every onboarding step.";

    /// <summary>
    /// When true (default, matching <c>TKCode.Arc</c>), settled completed steps fold into a collapsible
    /// <c>N completed</c> disclosure row so open steps stay focused.
    /// </summary>
    public bool GroupCompleted { get; set; } = true;

    /// <summary>
    /// Delay in milliseconds a checked step stays visible (struck through) before folding into the completed row.
    /// Defaults to 720ms (matching <c>TKCode.Arc</c>). Set to 0 to settle immediately.
    /// </summary>
    public int SettleDelayMs { get; set; } = OnboardingChecklistTokens.DefaultSettleDelayMs;

    /// <summary>Fixed visible and spoken strings for localization.</summary>
    public OnboardingChecklistStrings Strings { get; set; } = OnboardingChecklistStrings.Default;

    /// <summary>Optional motion level override.</summary>
    public ArcMotionLevel? MotionLevel { get; set; }

    /// <summary>Optional lifecycle hook invoked once the checklist is mounted.</summary>
    public Action<OnboardingChecklist>? OnReady { get; set; }

    /// <summary>Additional Tailwind classes merged onto the root card.</summary>
    public string? Class { get; set; }

    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    /// <summary>Whether every step is currently complete.</summary>
    public bool IsComplete => _model.IsComplete;

    /// <summary>Ordered IDs of currently completed steps.</summary>
    public IReadOnlyList<string> CompletedStepIds => _model.GetDoneIds();

    /// <summary>The currently expanded open step ID, if any.</summary>
    public string? ExpandedStepId => _model.Expanded;

    /// <summary>Whether the completed-steps disclosure group is currently expanded.</summary>
    public bool IsCompletedGroupOpen => _model.GroupOpen;

    /// <summary>Latest polite screen-reader announcement message.</summary>
    public string StatusMessage => _model.Message;

    private ArcMotionLevel EffectiveMotionLevel => MotionLevel ?? ArcThemeManager.Peek().MotionLevel;

    // ---- Imperative Public API (1:1 TKCode.Arc parity) ----

    /// <summary>Checks a step off, matching a user clicking its checkbox.</summary>
    public void CompleteStep(string id)
    {
        EnsureInitialized();
        ToggleStep(id, completed: true);
    }

    /// <summary>Reopens a finished step, matching a user unchecking it.</summary>
    public void ReopenStep(string id)
    {
        EnsureInitialized();
        ToggleStep(id, completed: false);
    }

    /// <summary>Expands or collapses an open step's guidance panel.</summary>
    public void ExpandStep(string id)
    {
        EnsureInitialized();
        _model.Expand(id);
        BumpRevision();
    }

    /// <summary>Toggles the collapsible completed-steps disclosure group.</summary>
    public void ToggleCompletedGroup()
    {
        EnsureInitialized();
        _model.ToggleGroup();
        BumpRevision();
    }

    /// <summary>Immediately settles all pending struck-through steps into the completed group.</summary>
    public void SettlePendingSteps()
    {
        if (_settleDeadlines.Count == 0) return;
        _settleDeadlines.Clear();
        if (GroupCompleted && _model.SettleAll())
        {
            BumpRevision();
        }
    }

    protected override void OnUnmount()
    {
        StopAnimationLoop();
        if (_settleDeadlines.Count > 0)
        {
            _settleDeadlines.Clear();
            if (GroupCompleted)
            {
                _model.SettleAll();
            }
        }
        _titleBtnRefs.Clear();
    }

    protected override Node Build()
    {
        BuildCount++;
        _ = _revision.Value;

        if (_dismissed.Value)
        {
            StopAnimationLoop();
            return new Fragment();
        }

        if (!_defaultCollapsedApplied)
        {
            _defaultCollapsedApplied = true;
            if (DefaultCollapsed && IsHidden is null)
            {
                _collapsed.Value = true;
            }
        }

        var strings = Strings ?? OnboardingChecklistStrings.Default;
        _model.Strings = strings;
        EnsureInitialized();

        var steps = Steps ?? Array.Empty<OnboardingStep>();
        _model.SyncSteps(steps, GroupCompleted);
        if (CompletedIds is not null)
        {
            _settleDeadlines.Clear();
            _model.SyncControlledCompleted(CompletedIds, GroupCompleted);
        }

        bool collapsed = IsHidden ?? _collapsed.Value;
        bool narrow = _narrow.Value;
        int total = _model.Total;
        int doneCount = _model.DoneCount;
        int settledCount = _model.SettledCount;
        bool allDone = _model.IsComplete;
        float targetRatio = total > 0 ? (float)doneCount / total : 0f;

        bool animateMotion = EffectiveMotionLevel == ArcMotionLevel.Full && IsMounted && _lastCountShown >= 0;
        _ringEngine.SetTarget(targetRatio, allDone, animateMotion);

        if (_lastCountShown >= 0 && _lastCountShown != doneCount && animateMotion)
        {
            int dir = doneCount >= _lastCountShown ? 1 : -1;
            _countRollOffset = dir * 6f;
            _countRollVel = 0f;
        }
        else if (_lastCountShown < 0 || !animateMotion)
        {
            _countRollOffset = 0f;
            _countRollVel = 0f;
        }
        _lastCountShown = doneCount;

        if (_ringEngine.IsAnimating || MathF.Abs(_countRollOffset) > 0.05f || _settleDeadlines.Count > 0)
        {
            EnsureAnimationLoop();
        }

        UseEffect(() =>
        {
            if (!_readyFired)
            {
                _readyFired = true;
                OnReady?.Invoke(this);
            }
            UpdateNarrowState();
            if (_ringEngine.IsAnimating || MathF.Abs(_countRollOffset) > 0.05f || _settleDeadlines.Count > 0)
            {
                EnsureAnimationLoop();
            }
            return () => StopAnimationLoop();
        });

        string heading = allDone && UseDoneTitle && !string.IsNullOrEmpty(DoneTitle) ? DoneTitle : Title;
        string countSuffix = string.Format(CultureInfo.CurrentCulture, strings.CountFormat, total);

        // ---- Header Progress Ring (Retained DrawingSurface -> 0 DOM rebuilds!) ----
        _ringPaintDelegate ??= PaintRingSurface;
        var ringSurface = new DrawingSurface(_ringPaintDelegate)
        {
            Ref = _ringSurfaceRef,
            Width = OnboardingChecklistTokens.RingSize,
            Height = OnboardingChecklistTokens.RingSize,
            PaintVersion = _ringPaintVersion,
            OnContentBoxChanged = (_, _) => UpdateNarrowState(),
            Class = "block shrink-0 select-none",
        };
        ringSurface.Attributes["role"] = "progressbar";
        ringSurface.Attributes["aria-label"] = strings.Progress;
        ringSurface.Attributes["aria-valuemin"] = "0";
        ringSurface.Attributes["aria-valuemax"] = total.ToString(CultureInfo.InvariantCulture);
        ringSurface.Attributes["aria-valuenow"] = doneCount.ToString(CultureInfo.InvariantCulture);
        ringSurface.Attributes["aria-valuetext"] = string.Format(CultureInfo.CurrentCulture, strings.ProgressFormat, doneCount, total);
        ringSurface.Attributes["data-slot"] = "arc-onboarding-ring";

        // ---- Header Title + Rolling Counter ----
        Node subtitleNode;
        if (!string.IsNullOrEmpty(Subtitle))
        {
            subtitleNode = new UIText(Subtitle) { Class = "text-xs text-secondary truncate" };
        }
        else
        {
            var countNum = new UIText(doneCount.ToString(CultureInfo.InvariantCulture))
            {
                Ref = _countNumberRef,
                Class = "inline-block text-xs font-medium tabular-nums text-foreground",
            };
            var countRow = new Div
            {
                Class = "flex items-center gap-1 overflow-hidden",
                Children =
                [
                    countNum,
                    new UIText(countSuffix) { Class = "text-xs text-secondary" },
                ],
            };
            countRow.Attributes["data-slot"] = "arc-onboarding-count";
            subtitleNode = countRow;
        }

        var headerTextChildren = new NodeList(2)
        {
            new UIText(heading) { Class = "text-sm font-semibold text-foreground truncate" },
            subtitleNode,
        };

        // ---- Header Controls (Hide/Show + Optional Dismiss) ----
        var headerControls = new NodeList(2);
        var hideChildren = new NodeList(2);
        if (!narrow)
        {
            hideChildren.Add(new UIText(collapsed ? strings.Show : strings.Hide)
            {
                Class = "text-xs font-medium",
            });
        }
        hideChildren.Add(ArcParts.Glyph(
            ArcIcons.ChevronDown,
            ArcParts.Cn("size-3.5 arc-chevron pointer-events-none transition-transform", collapsed ? "" : "rotate-180")));

        var collapseBtn = new UIButton
        {
            Class = ArcParts.Cn(
                "inline-flex h-7 items-center justify-center gap-1 rounded-control text-secondary hover:bg-surface-muted hover:text-foreground transition-colors cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
                narrow ? "w-7 px-0" : "px-2"),
            OnClick = _ => ToggleHidden(),
            Children = hideChildren,
        };
        collapseBtn.Attributes["type"] = "button";
        collapseBtn.Attributes["aria-label"] = collapsed ? strings.ShowChecklist : strings.HideChecklist;
        collapseBtn.Attributes["aria-expanded"] = !collapsed ? "true" : "false";
        collapseBtn.Attributes["data-slot"] = "arc-onboarding-toggle";
        headerControls.Add(collapseBtn);

        if (Dismissible)
        {
            var dismissBtn = ArcParts.IconButton(
                ArcIcons.X,
                "Dismiss onboarding checklist",
                _ =>
                {
                    _dismissed.Value = true;
                    OnDismiss?.Invoke();
                },
                "size-7 rounded-control");
            dismissBtn.Attributes["data-slot"] = "arc-onboarding-dismiss";
            headerControls.Add(dismissBtn);
        }

        var header = new Div
        {
            Class = "flex items-center gap-3 px-4 py-3.5",
            Children =
            [
                ringSurface,
                new Div { Class = "flex min-w-0 flex-1 flex-col gap-0.5", Children = headerTextChildren },
                new Div { Class = "flex shrink-0 items-center gap-1", Children = headerControls },
            ],
        };
        header.Attributes["data-slot"] = "arc-onboarding-header";

        var cardChildren = new NodeList(4) { header };

        // ---- Lazy Body: NOT mounted while collapsed ----
        if (!collapsed)
        {
            var openSteps = new List<OnboardingStep>();
            var settledSteps = new List<OnboardingStep>();
            for (int i = 0; i < _model.Steps.Count; i++)
            {
                var step = _model.Steps[i];
                if (GroupCompleted && _model.IsSettled(step.Id))
                {
                    settledSteps.Add(step);
                }
                else
                {
                    openSteps.Add(step);
                }
            }

            if (openSteps.Count > 0)
            {
                var openNodes = new NodeList(openSteps.Count);
                for (int i = 0; i < openSteps.Count; i++)
                {
                    openNodes.Add(BuildOpenStepRow(openSteps[i], openSteps, i));
                }

                var openList = new Div
                {
                    Role = Role.List,
                    AriaLabel = strings.OpenSteps,
                    Class = "flex flex-col gap-1 border-t border-border-subtle px-2.5 py-2.5",
                    Children = openNodes,
                };
                openList.Attributes["data-slot"] = "arc-onboarding-open-list";
                cardChildren.Add(openList);
            }

            // ---- Collapsible Completed Group (Lazy: rows mounted ONLY when GroupOpen is true!) ----
            if (GroupCompleted && settledSteps.Count > 0)
            {
                bool groupOpen = _model.GroupOpen;
                var groupToggle = new UIButton
                {
                    Class = "flex w-full items-center justify-between px-4 py-2.5 text-xs font-medium text-secondary hover:bg-surface-muted/50 hover:text-foreground transition-colors cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
                    OnClick = _ => ToggleCompletedGroup(),
                    Children =
                    [
                        new Div
                        {
                            Class = "flex items-center gap-2",
                            Children =
                            [
                                ArcParts.Glyph(ArcIcons.CircleCheck, "size-3.5 text-success pointer-events-none"),
                                new UIText(string.Format(CultureInfo.CurrentCulture, "{0} {1}", settledSteps.Count, strings.Completed))
                                {
                                    Class = "tabular-nums",
                                },
                            ],
                        },
                        ArcParts.Glyph(
                            ArcIcons.ChevronDown,
                            ArcParts.Cn("size-3.5 arc-chevron pointer-events-none transition-transform", groupOpen ? "rotate-180" : "")),
                    ],
                };
                groupToggle.Attributes["type"] = "button";
                groupToggle.Attributes["aria-expanded"] = groupOpen ? "true" : "false";
                groupToggle.Attributes["aria-label"] = string.Format(CultureInfo.CurrentCulture, "{0} {1}", settledSteps.Count, strings.Completed);
                groupToggle.Attributes["data-slot"] = "arc-onboarding-completed-toggle";

                var groupChildren = new NodeList(2) { groupToggle };

                if (groupOpen)
                {
                    var doneNodes = new NodeList(settledSteps.Count);
                    for (int i = 0; i < settledSteps.Count; i++)
                    {
                        doneNodes.Add(BuildCompletedRow(settledSteps[i]));
                    }

                    var completedList = new Div
                    {
                        Role = Role.List,
                        AriaLabel = strings.CompletedSteps,
                        Class = "flex flex-col gap-0.5 px-2.5 pb-2.5",
                        Children = doneNodes,
                    };
                    completedList.Attributes["data-slot"] = "arc-onboarding-completed-list";
                    groupChildren.Add(completedList);
                }

                var groupWrap = new Div
                {
                    Class = "flex flex-col border-t border-border-subtle bg-surface-muted/25",
                    Children = groupChildren,
                };
                groupWrap.Attributes["data-slot"] = "arc-onboarding-completed-group";
                cardChildren.Add(groupWrap);
            }

            if (allDone && !string.IsNullOrEmpty(CompletedMessage))
            {
                var banner = new Div
                {
                    Class = "flex items-center gap-2 border-t border-border-subtle bg-success-subtle/60 px-4 py-2.5 text-xs font-medium text-success",
                    Children =
                    [
                        ArcParts.Glyph(ArcIcons.CircleCheck, "size-4 shrink-0 pointer-events-none"),
                        new UIText(CompletedMessage),
                    ],
                };
                banner.Attributes["data-slot"] = "arc-onboarding-complete-banner";
                cardChildren.Add(banner);
            }
        }

        var root = ArcParts.Style(
            new Div
            {
                Ref = _rootRef,
                Role = Role.Group,
                AriaLabel = heading,
                Children = cardChildren,
            },
            "arc-onboarding-checklist",
            "flex w-full flex-col overflow-hidden rounded-surface border border-border bg-surface shadow-resting",
            Class,
            Rest);

        root.Attributes["data-completed-count"] = doneCount.ToString(CultureInfo.InvariantCulture);
        root.Attributes["data-settled-count"] = settledCount.ToString(CultureInfo.InvariantCulture);
        root.Attributes["data-collapsed"] = collapsed ? "true" : "false";
        root.Attributes["data-complete"] = allDone ? "true" : "false";
        root.Attributes["data-group-open"] = _model.GroupOpen ? "true" : "false";
        root.Attributes["data-narrow"] = narrow ? "true" : "false";
        if (!string.IsNullOrEmpty(_model.Message))
        {
            root.Attributes["aria-description"] = _model.Message;
        }
        return root;
    }

    private Node BuildOpenStepRow(OnboardingStep step, List<OnboardingStep> openSteps, int openIndex)
    {
        string stepId = step.Id;
        var capturedStep = step;
        bool done = _model.IsDone(stepId);
        bool settling = _model.IsSettling(stepId);
        bool expanded = string.Equals(_model.Expanded, stepId, StringComparison.Ordinal);
        bool pending = _model.IsPending(stepId);
        string? error = _model.ErrorOf(stepId);

        if (!_titleBtnRefs.TryGetValue(stepId, out var titleRef))
        {
            titleRef = new Ref<Element>();
            _titleBtnRefs[stepId] = titleRef;
        }

        var checkBtn = new UIButton
        {
            Class = ArcParts.Cn(
                "inline-flex size-5 shrink-0 items-center justify-center rounded-pill border transition-colors cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
                done
                    ? "border-success bg-success text-accent-foreground"
                    : "border-border-strong bg-surface hover:border-accent"),
            OnClick = e =>
            {
                e.StopPropagation();
                ToggleStep(stepId, !done);
            },
            Children = done
                ? [ArcParts.Glyph(ArcIcons.Check, "size-3 pointer-events-none")]
                : new NodeList(),
        };
        checkBtn.Attributes["type"] = "button";
        checkBtn.Attributes["aria-label"] = (done ? "Mark incomplete: " : "Mark complete: ") + step.Title;
        checkBtn.Attributes["aria-pressed"] = done ? "true" : "false";
        checkBtn.Attributes["data-slot"] = "arc-onboarding-step-check";

        var titleChildren = new NodeList(2)
        {
            new UIText(step.Title)
            {
                Class = ArcParts.Cn(
                    "flex-1 truncate text-left text-sm font-medium transition-colors",
                    done ? "text-muted line-through" : "text-foreground"),
            },
        };
        if (!string.IsNullOrEmpty(step.EstimatedTime) && !done)
        {
            titleChildren.Add(new UIText(step.EstimatedTime)
            {
                Class = "shrink-0 text-[11px] tabular-nums text-muted",
            });
        }

        int capturedIndex = openIndex;
        var titleBtn = new UIButton
        {
            Ref = titleRef,
            Class = "flex min-w-0 flex-1 items-center gap-2 text-left cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring rounded-control",
            OnClick = _ => ExpandStep(stepId),
            OnKeyDown = e => OnStepTitleKeyDown(e, openSteps, capturedIndex),
            Children = titleChildren,
        };
        titleBtn.Attributes["type"] = "button";
        titleBtn.Attributes["aria-expanded"] = expanded ? "true" : "false";
        titleBtn.Attributes["data-slot"] = "arc-onboarding-step-title";

        var stepContent = new NodeList(2)
        {
            new Div
            {
                Class = "flex w-full items-center gap-2.5",
                Children = [checkBtn, titleBtn],
            },
        };

        // Lazy panel: ONLY build description / error / CTA when expanded!
        if (expanded && (!string.IsNullOrEmpty(step.Description) || !string.IsNullOrEmpty(step.ActionLabel) || !string.IsNullOrEmpty(error)))
        {
            var detailChildren = new NodeList(3);
            if (!string.IsNullOrEmpty(step.Description))
            {
                detailChildren.Add(new UIText(step.Description)
                {
                    Class = "text-xs leading-relaxed text-secondary",
                });
            }

            if (!string.IsNullOrEmpty(error))
            {
                var errNode = new Div
                {
                    Role = Role.Alert,
                    Class = "rounded-control border border-danger/30 bg-danger-subtle/50 px-2.5 py-1.5 text-xs text-danger",
                    Children = [new UIText(error)],
                };
                errNode.Attributes["data-slot"] = "arc-onboarding-step-error";
                detailChildren.Add(errNode);
            }

            if (!string.IsNullOrEmpty(step.ActionLabel) && !done)
            {
                var ctaChildren = new NodeList(2)
                {
                    new UIText(step.ActionLabel),
                    pending
                        ? new UIText("…") { Class = "text-xs opacity-80" }
                        : ArcParts.Glyph(ArcIcons.ArrowRight, "size-3.5 pointer-events-none"),
                };

                var cta = new UIButton
                {
                    Class = ArcParts.Cn(
                        "mt-1 inline-flex h-7 w-fit items-center gap-1.5 rounded-pill px-3 text-xs font-medium transition-colors outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
                        pending
                            ? "bg-accent/70 text-accent-foreground cursor-wait"
                            : "bg-accent text-accent-foreground hover:bg-accent-strong arc-press-97 cursor-pointer"),
                    OnClick = e =>
                    {
                        e.StopPropagation();
                        InvokeStepAction(capturedStep);
                    },
                    Children = ctaChildren,
                };
                cta.Attributes["type"] = "button";
                cta.Attributes["aria-disabled"] = pending ? "true" : "false";
                cta.Attributes["data-pending"] = pending ? "true" : "false";
                cta.Attributes["data-slot"] = "arc-onboarding-step-action";
                detailChildren.Add(cta);
            }

            var panel = new Div
            {
                Class = "mt-2 flex flex-col gap-1.5 pl-7",
                Children = detailChildren,
            };
            panel.Attributes["data-slot"] = "arc-onboarding-step-panel";
            stepContent.Add(panel);
        }

        var stepCard = new Div
        {
            Key = stepId,
            Role = Role.ListItem,
            Class = ArcParts.Cn(
                "flex flex-col rounded-control px-3 py-2.5 transition-colors",
                expanded ? "bg-surface-muted/70" : "hover:bg-surface-muted/40"),
            Children = stepContent,
        };
        stepCard.Attributes["data-slot"] = "arc-onboarding-step";
        stepCard.Attributes["data-step-id"] = stepId;
        stepCard.Attributes["data-completed"] = done ? "true" : "false";
        stepCard.Attributes["data-expanded"] = expanded ? "true" : "false";
        stepCard.Attributes["data-settling"] = settling ? "true" : "false";
        stepCard.Attributes["data-pending"] = pending ? "true" : "false";
        return stepCard;
    }

    private Node BuildCompletedRow(OnboardingStep step)
    {
        string stepId = step.Id;

        var checkBtn = new UIButton
        {
            Class = "inline-flex size-5 shrink-0 items-center justify-center rounded-pill border border-success bg-success text-accent-foreground transition-colors cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
            OnClick = e =>
            {
                e.StopPropagation();
                ToggleStep(stepId, completed: false);
            },
            Children = [ArcParts.Glyph(ArcIcons.Check, "size-3 pointer-events-none")],
        };
        checkBtn.Attributes["type"] = "button";
        checkBtn.Attributes["aria-label"] = "Mark incomplete: " + step.Title;
        checkBtn.Attributes["aria-pressed"] = "true";
        checkBtn.Attributes["data-slot"] = "arc-onboarding-step-check";

        var row = new Div
        {
            Key = "done-" + stepId,
            Role = Role.ListItem,
            Class = "flex items-center gap-2.5 rounded-control px-3 py-2 hover:bg-surface-muted/40 transition-colors",
            Children =
            [
                checkBtn,
                new UIText(step.Title) { Class = "flex-1 truncate text-sm text-muted line-through" },
            ],
        };
        row.Attributes["data-slot"] = "arc-onboarding-completed-item";
        row.Attributes["data-step-id"] = stepId;
        row.Attributes["data-completed"] = "true";
        return row;
    }

    // ---- Interaction & Async Action Handling ----

    private void EnsureInitialized()
    {
        if (_initialized) return;
        _initialized = true;
        _model.Strings = Strings ?? OnboardingChecklistStrings.Default;
        _model.Init(Steps ?? Array.Empty<OnboardingStep>(), CompletedIds, GroupCompleted);
    }

    private void ToggleHidden()
    {
        bool current = IsHidden ?? _collapsed.Value;
        bool next = !current;
        if (IsHidden is null)
        {
            _collapsed.Value = next;
        }
        HiddenChanged?.Invoke(next);
    }

    private void ToggleStep(string id, bool completed)
    {
        if (CompletedIds is not null)
        {
            StepToggled?.Invoke(id, completed);
            if (CompletedChanged is not null)
            {
                var nextDone = _model.GetDoneIds();
                if (completed && !nextDone.Contains(id)) nextDone.Add(id);
                else if (!completed) nextDone.Remove(id);
                CompletedChanged.Invoke(nextDone);
            }
            return;
        }

        bool changed;
        if (completed)
        {
            bool immediate = !GroupCompleted || SettleDelayMs <= 0 || EffectiveMotionLevel == ArcMotionLevel.Off;
            changed = _model.Check(id, settleImmediately: GroupCompleted && immediate);
            if (changed && GroupCompleted && !immediate)
            {
                _settleDeadlines[id] = _clockSeconds + (SettleDelayMs / 1000f);
                EnsureAnimationLoop();
            }
        }
        else
        {
            _settleDeadlines.Remove(id);
            changed = _model.Uncheck(id);
        }

        if (changed)
        {
            BumpRevision();
            StepToggled?.Invoke(id, completed);
            CompletedChanged?.Invoke(_model.GetDoneIds());
        }
    }

    private void InvokeStepAction(OnboardingStep step)
    {
        string id = step.Id;
        if (_model.IsPending(id) || _model.IsDone(id))
        {
            return;
        }

        if (step.AsyncAction is not null)
        {
            _ = RunAsyncStepAction(step);
            return;
        }

        step.OnAction?.Invoke();
        StepAction?.Invoke(step);
    }

    private async Task RunAsyncStepAction(OnboardingStep step)
    {
        string id = step.Id;
        _model.Start(id);
        BumpRevision();

        try
        {
            if (step.AsyncAction is { } asyncAction)
            {
                await asyncAction();
            }
            step.OnAction?.Invoke();
            StepAction?.Invoke(step);
            _model.FinishPendingWithoutCheck(id);
            ToggleStep(id, completed: true);
        }
        catch (Exception ex)
        {
            var strings = Strings ?? OnboardingChecklistStrings.Default;
            string msg = string.IsNullOrEmpty(ex.Message) ? strings.ActionFailed : ex.Message;
            _model.Fail(id, msg);
            BumpRevision();
        }
    }

    private void OnStepTitleKeyDown(KeyEvent e, List<OnboardingStep> openSteps, int index)
    {
        if (openSteps.Count <= 1) return;

        int next = e.Key switch
        {
            "ArrowDown" => (index + 1) % openSteps.Count,
            "ArrowUp" => (index - 1 + openSteps.Count) % openSteps.Count,
            "Home" => 0,
            "End" => openSteps.Count - 1,
            _ => -1,
        };

        if (next < 0) return;

        e.PreventDefault();
        if (_titleBtnRefs.TryGetValue(openSteps[next].Id, out var targetRef) && targetRef.Current is { } el)
        {
            el.Focus();
        }
    }

    private void UpdateNarrowState()
    {
        float width = 0f;
        if (_rootRef.Current is { } el)
        {
            var rect = el.GetBoundingClientRect();
            if (rect.Width > 1f)
            {
                width = rect.Width;
            }
        }
        if (width <= 1f && Root?.RootElement is { } rootEl)
        {
            var rootRect = rootEl.GetBoundingClientRect();
            if (rootRect.Width > 1f)
            {
                width = rootRect.Width;
            }
        }
        if (width <= 1f) return;

        bool isNarrow = width <= OnboardingChecklistTokens.NarrowWidthPx;
        if (isNarrow != _narrow.Peek())
        {
            _narrow.Value = isNarrow;
        }
    }

    // ---- Shared UIClock Animation & Settle Loop (Zero Idle Timers, 0 DOM rebuilds during spring frames!) ----

    private void EnsureAnimationLoop()
    {
        if (_frameSchedule is not null || !IsMounted) return;
        var clock = Root?.Clock;
        if (clock is null) return;
        _tickAction ??= OnFrameTick;
        _lastFrameTime = clock.Now;
        _frameSchedule = clock.ScheduleFrame(_tickAction);
    }

    private void StopAnimationLoop()
    {
        _frameSchedule?.Dispose();
        _frameSchedule = null;
    }

    private void OnFrameTick()
    {
        _frameSchedule = null;
        if (!IsMounted || _dismissed.Peek()) return;

        FrameTickCount++;
        // 按真实流逝时间推进：ScheduleFrame 跟随屏幕刷新率，固定步长在 120 Hz 上会快一倍
        var now = Root?.Clock?.Now ?? _lastFrameTime;
        float dt = (float)Math.Clamp((now - _lastFrameTime).TotalSeconds, 0.0, MaxFrameDt);
        _lastFrameTime = now;
        _clockSeconds += dt;

        bool keepRunning = false;

        // 1. Step retained progress ring + completion tick (0 DOM rebuilds!)
        bool ringMoving = _ringEngine.Step(dt);
        if (ringMoving || _ringEngine.IsAnimating)
        {
            keepRunning = true;
        }
        InvalidateRingSurface();

        // 2. Imperative rolling count vertical spring (0 DOM rebuilds!)
        if (MathF.Abs(_countRollOffset) > 0.05f || MathF.Abs(_countRollVel) > 0.1f)
        {
            float w = OnboardingChecklistTokens.RollSpringOmega;
            float z = OnboardingChecklistTokens.RollSpringZeta;
            float acc = -(w * w) * _countRollOffset - (2f * z * w) * _countRollVel;
            _countRollVel += acc * dt;
            _countRollOffset += _countRollVel * dt;
            if (MathF.Abs(_countRollOffset) <= 0.05f && MathF.Abs(_countRollVel) <= 0.1f)
            {
                _countRollOffset = 0f;
                _countRollVel = 0f;
            }
            else
            {
                keepRunning = true;
            }

            if (_countNumberRef.Current is { } countEl)
            {
                if (MathF.Abs(_countRollOffset) > 0.05f)
                    countEl.SetVisualOverride(new VisualProps { TranslateY = _countRollOffset });
                else
                    countEl.ClearVisualOverride();
            }
        }

        // 3. Check 720ms settle deadlines (only triggers a structural rebuild at the exact settle boundary)
        if (_settleDeadlines.Count > 0)
        {
            List<string>? due = null;
            foreach (var (stepId, deadline) in _settleDeadlines)
            {
                if (_clockSeconds >= deadline)
                {
                    due ??= new List<string>(2);
                    due.Add(stepId);
                }
            }

            if (due is not null)
            {
                bool settledAny = false;
                for (int i = 0; i < due.Count; i++)
                {
                    _settleDeadlines.Remove(due[i]);
                    if (GroupCompleted && _model.Settle(due[i]))
                    {
                        settledAny = true;
                    }
                }
                if (settledAny)
                {
                    BumpRevision();
                }
            }

            if (_settleDeadlines.Count > 0)
            {
                keepRunning = true;
            }
        }

        if (keepRunning)
        {
            EnsureAnimationLoop();
        }
    }

    private void PaintRingSurface(DrawingSurfacePaintContext ctx)
    {
        RingPaintCount++;
        _ringEngine.Paint(ctx);
    }

    private void InvalidateRingSurface()
    {
        _ringPaintVersion++;
        (_ringSurfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
    }

    private void BumpRevision() => _revision.Update(v => v + 1);
}
