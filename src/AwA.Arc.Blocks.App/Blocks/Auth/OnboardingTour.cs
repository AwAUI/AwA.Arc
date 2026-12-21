using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using AwA.Arc.Motion;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.UI;
using ArcButton = AwA.Arc.Button;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Blocks;

/// <summary>
/// Interactive first-run onboarding tour block (<c>onboarding-tour</c>):
/// a corner checklist shell with a spring progress ring and drawing checkmarks that physically
/// flies and morphs into a target-anchored tour tooltip with an iris spotlight closing onto
/// real <c>data-tour</c> controls inside the self-contained sample workspace app.
/// Doing the highlighted action completes the step, shows brief <c>Done</c> feedback, and advances
/// automatically; <c>Skip</c> or <c>Escape</c> returns to the corner card with <c>Resume</c>.
/// </summary>
[SuppressMessage("Design", "CA1001:Types that own disposable fields should be disposable", Justification = "Clock subscription is disposed in OnUnmount.")]
public sealed partial class OnboardingTour : Component
{
    private static readonly TimeSpan s_frameStep = TimeSpan.FromMilliseconds(16);
    private static readonly string[] s_newProjectNames = ["Release Console", "Edge Analytics", "Mobile SDK", "Billing Sync", "Search Index"];
    private static readonly string[] s_invitees = ["Elena Cho", "Sam Rivera", "Tessa Park", "Noah Kim"];
    private static readonly string[] s_statusFilters = ["All", "Active", "Review"];

    // Structural revision state — ONLY mutated from user events, layout callbacks, or timers (zero AW1005).
    private readonly State<int> _revision = new(0);

    // Retained element refs for geometry measurement, focus, and zero-rebuild imperative motion.
    private readonly Ref<Element> _frameRef = new();
    private readonly Ref<Element> _spotlightRef = new();
    private readonly Ref<Element> _shellRef = new();
    private readonly Ref<Element> _shellContentRef = new();
    private readonly Ref<Element> _ringSurfaceRef = new();
    private readonly Ref<Element> _tooltipPrimaryBtnRef = new();
    private readonly Dictionary<string, Ref<Element>> _stepCheckRefs = new(StringComparer.Ordinal);

    // Motion & painting engines (zero per-frame DOM rebuilds).
    private readonly OnboardingTourMotionEngine _motion = new();
    private readonly OnboardingTourVisuals _visuals = new();
    private readonly HashSet<string> _completed = new(StringComparer.Ordinal);
    private readonly Dictionary<string, float> _checkProgress = new(StringComparer.Ordinal);
    private readonly List<OnboardingTourDefaults.SampleProject> _projects = OnboardingTourDefaults.CreateInitialProjects();
    private readonly List<string> _teammates = ["Maya Lin", "Devon Brooks", "Priya Nair"];

    // Tour & workspace runtime state (plain fields -> never trigger AW1005 during Build).
    private bool _initialized;
    private TourShellMode _mode = TourShellMode.Card;
    private string? _activeStepId;
    private string? _resumeStepId;
    private string? _justCompletedStepId;
    private bool _hasSkipped;
    private string _announcement = string.Empty;
    private bool _pendingFocusPrimary;
    private bool _pendingLayoutMeasure = true;
    private bool _hasInitialLayout;
    private bool _triggerReducedFade;

    // Sample app live state.
    private string _activeNav = "projects";
    private int _projectSeed;
    private int _inviteSeed;
    private bool _repoConnected;
    private int _filterIndex;

    // Responsive frame & placement cache (re-measured only when step, mode, or frame size changes).
    private Size _frameSize = new(960f, 620f);
    private bool _hideSidebar;
    private bool _compactHeader;
    private bool _tooltipPlacedAbove;
    private string? _measuredStepId;
    private TourShellMode _measuredMode = TourShellMode.Card;
    private Size _measuredFrameSize;

    // Unified UIClock loop + auto-advance timer.
    private IDisposable? _frameSchedule;
    private Action? _tickAction;
    private Action<DrawingSurfacePaintContext>? _spotlightPaintDelegate;
    private Action<DrawingSurfacePaintContext>? _ringPaintDelegate;
    private UIRoot? _subscribedInputRoot;
    private float _clockSeconds;
    private float _advanceDeadline = -1f;
    private int _spotlightPaintVersion;
    private int _ringPaintVersion;
    private int _checkPaintVersion;

    // ---- Internal diagnostics for fidelity & performance tests ----
    internal int BuildCount { get; private set; }
    internal int FrameTickCount { get; private set; }
    internal bool IsAnimationLoopActive => _frameSchedule is not null;
    internal TourShellMode CurrentMode => _mode;
    internal string? ActiveStepId => _activeStepId;
    internal string? ResumeStepId => _resumeStepId;
    internal bool HasSkipped => _hasSkipped;
    internal bool SidebarHidden => _hideSidebar;
    internal bool HeaderCompact => _compactHeader;
    internal bool TooltipPlacedAbove => _tooltipPlacedAbove;
    internal Rect CurrentShellRect => _motion.ShellRect;
    internal Rect CurrentIrisRect => _motion.IrisRect;
    internal float CurrentScrimOpacity => _motion.ScrimOpacity;
    internal float CurrentRingRatio => _motion.RingRatio;
    internal string LastAnnouncement => _announcement;
    internal IReadOnlyList<string> CurrentCompletedIds => GetOrderedCompletedIds();

    // ---- Public API (strictly matching uiarc.dev/components/blocks/onboarding-tour) ----

    /// <summary>Ordered tour steps targeting <c>data-tour</c> elements. Defaults to built-in workspace steps.</summary>
    public IReadOnlyList<TourStep>? Steps { get; set; }

    /// <summary>Step IDs already finished before the tour loads (merged with any step having <see cref="TourStep.Done"/>).</summary>
    public IReadOnlyList<string>? DefaultCompleted { get; set; }

    /// <summary>Called with the ordered list of finished step IDs whenever a step completes.</summary>
    public Action<IReadOnlyList<string>>? OnProgress { get; set; }

    /// <summary>Called when the user skips the tour, receiving the step ID they left on.</summary>
    public Action<string>? OnSkip { get; set; }

    /// <summary>Additional Tailwind classes merged onto the root container.</summary>
    public string? Class { get; set; }

    [CaptureUnmatchedAttributes]
    public AttributeDictionary? Rest { get; set; }

    public OnboardingTour()
    {
    }

    private IReadOnlyList<TourStep> EffectiveSteps
        => Steps is { Count: > 0 } custom ? custom : OnboardingTourDefaults.Steps;

    private ArcMotionLevel CurrentMotionLevel => ArcThemeManager.Peek().MotionLevel;

    protected override void OnUnmount()
    {
        StopAnimationLoop();
        DetachInputListener();
        _stepCheckRefs.Clear();
    }

    protected override Node Build()
    {
        BuildCount++;
        _ = _revision.Value;

        var motionLevel = ArcThemeManager.MotionLevel;

        var steps = EffectiveSteps;
        EnsureInitialized(steps);

        int total = steps.Count;
        int doneCount = CountCompleted(steps);
        bool allDone = total > 0 && doneCount >= total;
        float ratio = total > 0 ? (float)doneCount / total : 0f;

        bool animateRing = IsMounted && _motion.ShellInitialized;
        _motion.SetRingTarget(ratio, allDone, motionLevel, animateRing);

        // Keep step check progress dictionary synced with current steps (no State<T> writes)
        for (int i = 0; i < steps.Count; i++)
        {
            string sid = steps[i].Id;
            if (!_checkProgress.ContainsKey(sid))
            {
                _checkProgress[sid] = _completed.Contains(sid) ? 1f : 0f;
            }
            else if (motionLevel != ArcMotionLevel.Full)
            {
                _checkProgress[sid] = _completed.Contains(sid) ? 1f : 0f;
            }
        }

        // Seed default shell geometry before first layout so initial render is immediately crisp
        if (!_motion.ShellInitialized)
        {
            var initialCard = OnboardingTourMotionEngine.ComputeCardRect(_frameSize, EstimateCardHeight(total));
            _motion.SetShellTarget(initialCard, OnboardingTourMotionEngine.CardRadius, ArcMotionLevel.Off);
            _motion.SetIrisOpen(_frameSize, ArcMotionLevel.Off);
        }

        UseEffect(() =>
        {
            AttachInputListener();
            SyncLayoutAndTargets(forceMeasure: _pendingLayoutMeasure);
            _pendingLayoutMeasure = false;

            if (_pendingFocusPrimary && _mode == TourShellMode.Tour)
            {
                _pendingFocusPrimary = false;
                _tooltipPrimaryBtnRef.Current?.Focus();
            }

            if (NeedsAnimationTick())
            {
                EnsureAnimationLoop();
            }
            return null;
        }, _mode, _activeStepId, _revision.Value);

        // 1. Self-contained interactive sample product workspace
        var workspace = BuildSampleWorkspace(steps);

        // 2. Single lightweight DrawingSurface iris spotlight backdrop (pointer-events-none so real controls stay clickable!)
        _spotlightPaintDelegate ??= PaintSpotlightSurface;
        var spotlight = new DrawingSurface(_spotlightPaintDelegate)
        {
            Ref = _spotlightRef,
            PaintVersion = _spotlightPaintVersion,
            OnContentBoxChanged = (box, _) => HandleFrameBoxChanged(box.Size),
            Class = "pointer-events-none absolute inset-0 z-20 block size-full",
        };
        spotlight.Attributes["data-slot"] = "arc-onboarding-tour-spotlight";
        spotlight.Attributes["aria-hidden"] = "true";

        // 3. Single morphing shell (Card <-> Minimized Pill <-> Anchored Tour Tooltip)
        var shell = BuildMorphingShell(steps, doneCount, total, allDone);

        // 4. Polite live-region announcer
        var announcer = new BlockAnnouncer { Message = _announcement };

        var root = new Div
        {
            Ref = _frameRef,
            OnKeyDown = HandleKeyDown,
            Children = [workspace, spotlight, shell, announcer],
        };
        root.Attributes["data-mode"] = _mode.ToString().ToLowerInvariant();
        root.Attributes["data-completed-count"] = doneCount.ToString(CultureInfo.InvariantCulture);
        root.Attributes["data-total-steps"] = total.ToString(CultureInfo.InvariantCulture);
        root.Attributes["data-complete"] = allDone ? "true" : "false";
        root.Attributes["data-sidebar-hidden"] = _hideSidebar ? "true" : "false";
        root.Attributes["data-compact-header"] = _compactHeader ? "true" : "false";
        if (!string.IsNullOrEmpty(_activeStepId))
        {
            root.Attributes["data-active-step"] = _activeStepId;
        }

        return BlockParts.Style(
            root,
            "arc-block-onboarding-tour",
            "relative flex w-full min-h-[540px] flex-col overflow-hidden rounded-surface border border-border bg-background text-foreground shadow-resting select-none",
            Class,
            Rest);
    }

    // ---- Sample Product Workspace Shell ----

    private Node BuildSampleWorkspace(IReadOnlyList<TourStep> steps)
    {
        var layoutChildren = new NodeList(2);

        // Responsive sidebar: hides cleanly below 700px while keeping all data-tour targets visible in main area
        if (!_hideSidebar)
        {
            layoutChildren.Add(BuildWorkspaceSidebar());
        }

        layoutChildren.Add(BuildWorkspaceMain(steps));

        var appShell = new Div
        {
            Class = "flex min-h-[540px] w-full flex-1 bg-background",
            Children = layoutChildren,
        };
        appShell.Attributes["data-slot"] = "arc-onboarding-tour-workspace";
        return appShell;
    }

    private Node BuildWorkspaceSidebar()
    {
        var navItems = new (string Id, string Label, AwAUI.Svg.SvgDocument Icon, string? Badge)[]
        {
            ("projects", "Projects", ArcIcons.LayoutGrid, _projects.Count.ToString(CultureInfo.InvariantCulture)),
            ("deployments", "Deployments", ArcIcons.Layers, _repoConnected ? "Live" : null),
            ("team", "Team", ArcIcons.Users, _teammates.Count.ToString(CultureInfo.InvariantCulture)),
            ("integrations", "Integrations", ArcIcons.GitBranch, _repoConnected ? "1" : "0"),
            ("settings", "Settings", ArcIcons.Settings, null),
        };

        var navNodes = new NodeList(navItems.Length);
        for (int i = 0; i < navItems.Length; i++)
        {
            var item = navItems[i];
            string capturedId = item.Id;
            bool active = string.Equals(_activeNav, item.Id, StringComparison.Ordinal);

            var rowChildren = new NodeList(3)
            {
                BlockParts.Glyph(item.Icon, "size-4 shrink-0"),
                new Span { Class = "flex-1 truncate text-left", Children = [new UIText(item.Label)] },
            };
            if (!string.IsNullOrEmpty(item.Badge))
            {
                rowChildren.Add(new Span
                {
                    Class = active
                        ? "rounded-pill bg-accent/15 px-1.5 py-0.5 text-[10px] font-semibold tabular-nums text-accent"
                        : "rounded-pill bg-surface-muted px-1.5 py-0.5 text-[10px] font-medium tabular-nums text-muted",
                    Children = [new UIText(item.Badge)],
                });
            }

            var btn = new UIButton
            {
                Class = BlockParts.Cn(
                    "flex h-8 w-full items-center gap-2 rounded-control px-2.5 text-xs font-medium transition-colors cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
                    active
                        ? "bg-surface text-foreground shadow-resting border border-border-subtle"
                        : "text-secondary hover:bg-surface-muted hover:text-foreground"),
                OnClick = _ =>
                {
                    _activeNav = capturedId;
                    BumpRevision();
                },
                Children = rowChildren,
            };
            btn.Attributes["type"] = "button";
            navNodes.Add(btn);
        }

        var sidebar = new Div
        {
            Class = "flex w-52 shrink-0 flex-col justify-between border-r border-border-subtle bg-surface-muted/40 p-3",
            Children =
            [
                new Div
                {
                    Class = "flex flex-col gap-4",
                    Children =
                    [
                        new Div
                        {
                            Class = "flex items-center gap-2.5 px-1.5 py-1",
                            Children =
                            [
                                new Div
                                {
                                    Class = "flex size-7 items-center justify-center rounded-control bg-foreground text-background",
                                    Children = [BlockParts.Glyph(ArcIcons.Sparkles, "size-3.5")],
                                },
                                new Div
                                {
                                    Class = "flex min-w-0 flex-col",
                                    Children =
                                    [
                                        new Span { Class = "truncate text-xs font-semibold text-foreground", Children = [new UIText("Acme Studio")] },
                                        new Span { Class = "truncate text-[10px] text-muted", Children = [new UIText("Pro Workspace")] },
                                    ],
                                },
                            ],
                        },
                        new Div { Class = "flex flex-col gap-1", Children = navNodes },
                    ],
                },
                new Div
                {
                    Class = "rounded-panel border border-border-subtle bg-surface p-2.5 flex flex-col gap-1",
                    Children =
                    [
                        new Div
                        {
                            Class = "flex items-center justify-between text-[11px]",
                            Children =
                            [
                                new Span { Class = "font-medium text-foreground", Children = [new UIText("Preview quota")] },
                                new Span { Class = "tabular-nums text-muted", Children = [new UIText(_projects.Count.ToString(CultureInfo.InvariantCulture) + " / 20")] },
                            ],
                        },
                        BlockParts.ProgressBar(_projects.Count / 20.0, "bg-accent", "h-1.5"),
                    ],
                },
            ],
        };
        sidebar.Attributes["data-slot"] = "arc-onboarding-tour-sidebar";
        return sidebar;
    }

    private Node BuildWorkspaceMain(IReadOnlyList<TourStep> steps)
    {
        bool compact = _compactHeader;
        string currentFilter = s_statusFilters[_filterIndex % s_statusFilters.Length];

        // Header action: Invite teammates (data-tour="invite")
        var inviteBtnChildren = new NodeList(2) { BlockParts.Glyph(ArcIcons.Users, "size-3.5") };
        if (!compact)
        {
            inviteBtnChildren.Add(new UIText("Invite"));
        }
        var inviteBtn = new UIButton
        {
            Class = BlockParts.Cn(
                "inline-flex h-8 items-center justify-center gap-1.5 rounded-control border border-border bg-surface text-xs font-medium text-foreground hover:bg-surface-muted transition-colors cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
                compact ? "w-8 px-0" : "px-2.5"),
            OnClick = _ => HandleInviteAction(steps),
            Children = inviteBtnChildren,
        };
        inviteBtn.Attributes["type"] = "button";
        inviteBtn.Attributes["aria-label"] = "Invite teammates";
        inviteBtn.Attributes["data-tour"] = "invite";
        inviteBtn.Attributes["data-slot"] = "arc-onboarding-tour-target-invite";

        // Header action: New project (data-tour="create")
        var createBtnChildren = new NodeList(2) { BlockParts.Glyph(ArcIcons.Plus, "size-3.5") };
        if (!compact)
        {
            createBtnChildren.Add(new UIText("New project"));
        }
        var createBtn = new UIButton
        {
            Class = BlockParts.Cn(
                "inline-flex h-8 items-center justify-center gap-1.5 rounded-control bg-accent text-xs font-medium text-accent-foreground hover:bg-accent-strong transition-colors cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
                compact ? "w-8 px-0" : "px-3"),
            OnClick = _ => HandleCreateProjectAction(steps),
            Children = createBtnChildren,
        };
        createBtn.Attributes["type"] = "button";
        createBtn.Attributes["aria-label"] = "New project";
        createBtn.Attributes["data-tour"] = "create";
        createBtn.Attributes["data-slot"] = "arc-onboarding-tour-target-create";

        // Teammate avatar strip
        var avatarTuples = new List<(string Name, string? ImageUrl)>(_teammates.Count);
        for (int i = 0; i < _teammates.Count; i++)
        {
            avatarTuples.Add((_teammates[i], null));
        }

        var headerRight = new NodeList(3);
        if (!compact)
        {
            headerRight.Add(new AvatarGroup { Size = ControlSize.Small, Max = 4, Items = avatarTuples });
        }
        headerRight.Add(inviteBtn);
        headerRight.Add(createBtn);

        var topHeader = new Div
        {
            Class = "flex items-center justify-between gap-2 border-b border-border-subtle bg-surface px-4 py-3",
            Children =
            [
                new Div
                {
                    Class = "flex min-w-0 items-center gap-2",
                    Children =
                    [
                        new Span { Class = "truncate text-sm font-semibold tracking-tight text-foreground", Children = [new UIText("Projects")] },
                        new Badge
                        {
                            Variant = _repoConnected ? BadgeVariant.Success : BadgeVariant.Secondary,
                            ShowDot = true,
                            Children = [new UIText(_repoConnected ? "Synced" : "Local")],
                        },
                    ],
                },
                new Div { Class = "flex shrink-0 items-center gap-2", Children = headerRight },
            ],
        };

        // Toolbar action: Status filter (data-tour="filter")
        var filterBtnChildren = new NodeList(2)
        {
            BlockParts.Glyph(ArcIcons.Filter, "size-3.5"),
            new UIText(compact ? currentFilter : "Status: " + currentFilter),
        };
        var filterBtn = new UIButton
        {
            Class = "inline-flex h-8 items-center gap-1.5 rounded-control border border-border bg-surface px-2.5 text-xs font-medium text-secondary hover:bg-surface-muted hover:text-foreground transition-colors cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
            OnClick = _ => HandleFilterAction(steps),
            Children = filterBtnChildren,
        };
        filterBtn.Attributes["type"] = "button";
        filterBtn.Attributes["aria-label"] = "Filter projects by status: " + currentFilter;
        filterBtn.Attributes["data-tour"] = "filter";
        filterBtn.Attributes["data-slot"] = "arc-onboarding-tour-target-filter";

        // Toolbar action: Connect repository (data-tour="connect")
        var connectBtnChildren = new NodeList(2)
        {
            BlockParts.Glyph(_repoConnected ? ArcIcons.CircleCheck : ArcIcons.GitBranch, "size-3.5"),
        };
        if (!compact)
        {
            connectBtnChildren.Add(new UIText(_repoConnected ? "acme/arc-web" : "Connect repo"));
        }
        var connectBtn = new UIButton
        {
            Class = BlockParts.Cn(
                "inline-flex h-8 items-center justify-center gap-1.5 rounded-control border text-xs font-medium transition-colors cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
                _repoConnected
                    ? "border-success/40 bg-success-subtle text-success"
                    : "border-border bg-surface text-foreground hover:bg-surface-muted",
                compact ? "w-8 px-0" : "px-2.5"),
            OnClick = _ => HandleConnectRepoAction(steps),
            Children = connectBtnChildren,
        };
        connectBtn.Attributes["type"] = "button";
        connectBtn.Attributes["aria-label"] = _repoConnected ? "Repository connected" : "Connect repository";
        connectBtn.Attributes["data-tour"] = "connect";
        connectBtn.Attributes["data-slot"] = "arc-onboarding-tour-target-connect";

        var toolbar = new Div
        {
            Class = "flex items-center justify-between gap-2 border-b border-border-subtle bg-surface-muted/25 px-4 py-2.5",
            Children =
            [
                new Div { Class = "flex items-center gap-2", Children = [filterBtn] },
                new Div { Class = "flex items-center gap-2", Children = [connectBtn] },
            ],
        };

        // Filtered projects list
        var visibleProjects = new List<OnboardingTourDefaults.SampleProject>(_projects.Count);
        for (int i = 0; i < _projects.Count; i++)
        {
            var proj = _projects[i];
            if (currentFilter == "All" || string.Equals(proj.Status, currentFilter, StringComparison.Ordinal))
            {
                visibleProjects.Add(proj);
            }
        }

        var kpis = new Div
        {
            Class = compact ? "grid grid-cols-2 gap-2.5" : "grid grid-cols-3 gap-3",
            Children =
            [
                BlockParts.KpiTile("Projects", _projects.Count.ToString(CultureInfo.InvariantCulture), _projectSeed > 0 ? "+" + _projectSeed.ToString(CultureInfo.InvariantCulture) + " new" : "Workspace", _projectSeed > 0 ? true : null),
                BlockParts.KpiTile("Teammates", _teammates.Count.ToString(CultureInfo.InvariantCulture), _inviteSeed > 0 ? "+" + _inviteSeed.ToString(CultureInfo.InvariantCulture) + " invited" : "Active seats", _inviteSeed > 0 ? true : null),
                BlockParts.KpiTile("Repository", _repoConnected ? "Synced" : "Unlinked", _repoConnected ? "acme/arc-web" : "Connect Git", _repoConnected ? true : null),
            ],
        };

        var rows = new NodeList(visibleProjects.Count);
        for (int i = 0; i < visibleProjects.Count; i++)
        {
            var proj = visibleProjects[i];
            rows.Add(new Div
            {
                Key = proj.Id,
                Class = "arc-app-row flex items-center justify-between gap-3 border-b border-border-subtle last:border-b-0 px-3.5 py-2.5 hover:bg-surface-muted/40",
                Children =
                [
                    new Div
                    {
                        Class = "flex min-w-0 items-center gap-2.5",
                        Children =
                        [
                            new Span { Class = BlockParts.Cn("size-2 shrink-0 rounded-pill", BlockParts.ToneDotClass(proj.Tone)) },
                            new Div
                            {
                                Class = "flex min-w-0 flex-col",
                                Children =
                                [
                                    new Span { Class = "truncate text-xs font-medium text-foreground", Children = [new UIText(proj.Name)] },
                                    new Span { Class = "truncate text-[11px] text-muted", Children = [new UIText(proj.Repo + " · " + proj.Owner)] },
                                ],
                            },
                        ],
                    },
                    new Div
                    {
                        Class = "flex shrink-0 items-center gap-2",
                        Children =
                        [
                            new Badge { Variant = BlockParts.ToBadgeVariant(proj.Tone), Children = [new UIText(proj.Status)] },
                            !compact
                                ? new Span { Class = "text-[11px] tabular-nums text-muted", Children = [new UIText(proj.Updated)] }
                                : new Fragment(),
                        ],
                    },
                ],
            });
        }

        var tableCard = new Div
        {
            Class = "flex flex-col overflow-hidden rounded-panel border border-border bg-surface",
            Children =
            [
                new Div
                {
                    Class = "flex items-center justify-between border-b border-border-subtle bg-surface-muted/35 px-3.5 py-2 text-[11px] font-medium text-secondary",
                    Children =
                    [
                        new UIText("Workspace projects (" + visibleProjects.Count.ToString(CultureInfo.InvariantCulture) + ")"),
                        new UIText("Filter: " + currentFilter),
                    ],
                },
                new Div { Class = "flex flex-col", Children = rows },
            ],
        };

        return new Div
        {
            Class = "flex min-w-0 flex-1 flex-col",
            Children =
            [
                topHeader,
                toolbar,
                new Div
                {
                    Class = "flex flex-1 flex-col gap-3 p-4 pb-24",
                    Children = [kpis, tableCard],
                },
            ],
        };
    }

    // ---- Single Morphing Shell (Card <-> Minimized Pill <-> Anchored Tour Tooltip) ----

    private Node BuildMorphingShell(IReadOnlyList<TourStep> steps, int doneCount, int total, bool allDone)
    {
        Node content = _mode switch
        {
            TourShellMode.Minimized => BuildMinimizedPillContent(doneCount, total, allDone),
            TourShellMode.Tour => BuildTourTooltipContent(steps, doneCount, total),
            _ => BuildChecklistCardContent(steps, doneCount, total, allDone),
        };

        var inner = new Div
        {
            Ref = _shellContentRef,
            Class = "flex w-full flex-col",
            Children = [content],
        };

        var rect = _motion.ShellRect;
        float radius = _motion.ShellRadius;
        float opacity = _motion.ShellFadeOpacity;

        string initialStyle = _motion.IsShellMoving
            ? FormattableString.Invariant($"left: {rect.Left:0.##}px; top: {rect.Top:0.##}px; width: {rect.Width:0.##}px; height: {rect.Height:0.##}px; border-radius: {radius:0.##}px; opacity: {opacity:0.###};")
            : FormattableString.Invariant($"left: {rect.Left:0.##}px; top: {rect.Top:0.##}px; width: {rect.Width:0.##}px; border-radius: {radius:0.##}px; opacity: {opacity:0.###};");

        var shell = new Div
        {
            Ref = _shellRef,
            OnKeyDown = HandleKeyDown,
            Style = initialStyle,
            Class = "absolute z-30 overflow-hidden border border-border bg-surface-raised text-foreground shadow-floating",
            Children = [inner],
        };

        shell.Attributes["data-slot"] = "arc-onboarding-tour-shell";
        shell.Attributes["data-shell-mode"] = _mode.ToString().ToLowerInvariant();

        if (_mode == TourShellMode.Tour)
        {
            var activeStep = FindStep(steps, _activeStepId) ?? steps[0];
            shell.Attributes["role"] = "dialog";
            shell.Attributes["aria-modal"] = "false";
            shell.Attributes["aria-label"] = "Onboarding tour: " + activeStep.Title;
            shell.Attributes["data-placement"] = _tooltipPlacedAbove ? "above" : "below";
            if (!string.IsNullOrEmpty(_justCompletedStepId) && string.Equals(_justCompletedStepId, activeStep.Id, StringComparison.Ordinal))
            {
                shell.Attributes["data-step-feedback"] = "done";
            }
        }
        else if (_mode == TourShellMode.Minimized)
        {
            shell.Attributes["role"] = "region";
            shell.Attributes["aria-label"] = "Onboarding checklist (minimized)";
        }
        else
        {
            shell.Attributes["role"] = "region";
            shell.Attributes["aria-label"] = "Onboarding checklist";
        }

        return shell;
    }

    private Node BuildChecklistCardContent(IReadOnlyList<TourStep> steps, int doneCount, int total, bool allDone)
    {
        var ring = BuildProgressRingSurface(34f, doneCount, total);

        var minimizeBtn = new UIButton
        {
            Class = "inline-flex size-7 items-center justify-center rounded-control text-secondary hover:bg-surface-muted hover:text-foreground transition-colors cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
            OnClick = _ => MinimizeShell(),
            Children = [BlockParts.Glyph(ArcIcons.Minimize2, "size-3.5")],
        };
        minimizeBtn.Attributes["type"] = "button";
        minimizeBtn.Attributes["aria-label"] = "Minimize checklist";
        minimizeBtn.Attributes["data-slot"] = "arc-onboarding-tour-minimize";

        var header = new Div
        {
            Class = "flex items-center gap-3 border-b border-border-subtle px-4 py-3",
            Children =
            [
                ring,
                new Div
                {
                    Class = "flex min-w-0 flex-1 flex-col gap-0.5",
                    Children =
                    [
                        new UIText(allDone ? "You're all set" : "Get started") { Class = "truncate text-sm font-semibold text-foreground" },
                        new Div
                        {
                            Class = "flex items-center gap-1 text-xs text-secondary tabular-nums",
                            Children =
                            [
                                new AnimatedCounter
                                {
                                    Value = doneCount,
                                    UseRollingDigits = true,
                                    Class = "font-medium text-foreground tabular-nums",
                                },
                                new UIText("of " + total.ToString(CultureInfo.InvariantCulture) + " completed"),
                            ],
                        },
                    ],
                },
                minimizeBtn,
            ],
        };

        var stepRows = new NodeList(steps.Count);
        for (int i = 0; i < steps.Count; i++)
        {
            var step = steps[i];
            string stepId = step.Id;
            bool done = _completed.Contains(stepId);

            if (!_stepCheckRefs.TryGetValue(stepId, out var checkRef))
            {
                checkRef = new Ref<Element>();
                _stepCheckRefs[stepId] = checkRef;
            }

            string capturedId = stepId;
            var checkSurface = new DrawingSurface(ctx =>
            {
                float p = _checkProgress.TryGetValue(capturedId, out var v) ? v : (_completed.Contains(capturedId) ? 1f : 0f);
                _visuals.PaintStepCheck(ctx, p);
            })
            {
                Ref = checkRef,
                Width = 18f,
                Height = 18f,
                PaintVersion = _checkPaintVersion,
                Class = "block shrink-0 pointer-events-none",
            };
            checkSurface.Attributes["aria-hidden"] = "true";

            Node trailing;
            if (done)
            {
                trailing = new Span
                {
                    Class = "shrink-0 text-[11px] font-medium text-success",
                    Children = [new UIText("Done")],
                };
            }
            else
            {
                var showMeBtn = new UIButton
                {
                    Class = "inline-flex h-6 shrink-0 items-center gap-1 rounded-control px-2 text-[11px] font-medium text-accent hover:bg-accent-subtle transition-colors cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
                    OnClick = _ => StartTourAt(capturedId),
                    Children = [new UIText("Show me"), BlockParts.Glyph(ArcIcons.ArrowRight, "size-3")],
                };
                showMeBtn.Attributes["type"] = "button";
                showMeBtn.Attributes["aria-label"] = "Show me: " + step.Title;
                showMeBtn.Attributes["data-slot"] = "arc-onboarding-tour-show-me";
                showMeBtn.Attributes["data-step-id"] = stepId;
                trailing = showMeBtn;
            }

            var row = new Div
            {
                Key = "step-" + stepId,
                Role = Role.ListItem,
                Class = "flex items-center justify-between gap-2.5 rounded-control px-2 py-1.5 hover:bg-surface-muted/40 transition-colors",
                Children =
                [
                    new Div
                    {
                        Class = "flex min-w-0 flex-1 items-center gap-2.5",
                        Children =
                        [
                            checkSurface,
                            new Span
                            {
                                Class = BlockParts.Cn(
                                    "truncate text-xs font-medium",
                                    done ? "text-muted line-through" : "text-foreground"),
                                Children = [new UIText(step.Title)],
                            },
                        ],
                    },
                    trailing,
                ],
            };
            row.Attributes["data-slot"] = "arc-onboarding-tour-step";
            row.Attributes["data-step-id"] = stepId;
            row.Attributes["data-completed"] = done ? "true" : "false";
            row.Attributes["aria-label"] = step.Title + (done ? ", done" : ", incomplete");
            stepRows.Add(row);
        }

        var list = new Div
        {
            Role = Role.List,
            AriaLabel = "Onboarding steps",
            Class = "flex flex-col gap-0.5 px-2.5 py-2",
            Children = stepRows,
        };

        Node footer;
        if (allDone)
        {
            var resetBtn = new UIButton
            {
                Class = "inline-flex h-8 items-center justify-center gap-1.5 rounded-control border border-border bg-surface px-3 text-xs font-medium text-foreground hover:bg-surface-muted transition-colors cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
                OnClick = _ => ResetTour(),
                Children = [BlockParts.Glyph(ArcIcons.RotateCcw, "size-3.5"), new UIText("Restart tour")],
            };
            resetBtn.Attributes["type"] = "button";
            resetBtn.Attributes["data-slot"] = "arc-onboarding-tour-reset";

            footer = new Div
            {
                Class = "flex items-center justify-between gap-2 border-t border-border-subtle bg-success-subtle/40 px-4 py-2.5",
                Children =
                [
                    new Span { Class = "text-xs font-medium text-success", Children = [new UIText("Setup complete")] },
                    resetBtn,
                ],
            };
        }
        else
        {
            string ctaLabel = _hasSkipped ? "Resume" : "Start tour";
            var ctaBtn = new UIButton
            {
                Class = "inline-flex h-8 w-full items-center justify-center gap-1.5 rounded-control bg-accent px-3 text-xs font-medium text-accent-foreground hover:bg-accent-strong transition-colors cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
                OnClick = _ => StartOrResumeTour(),
                Children = [new UIText(ctaLabel), BlockParts.Glyph(ArcIcons.ArrowRight, "size-3.5")],
            };
            ctaBtn.Attributes["type"] = "button";
            ctaBtn.Attributes["data-slot"] = "arc-onboarding-tour-cta";

            footer = new Div
            {
                Class = "border-t border-border-subtle bg-surface-muted/25 px-4 py-2.5",
                Children = [ctaBtn],
            };
        }

        return new Div
        {
            Class = "flex w-full flex-col",
            Children = [header, list, footer],
        };
    }

    private Node BuildMinimizedPillContent(int doneCount, int total, bool allDone)
    {
        var ring = BuildProgressRingSurface(24f, doneCount, total);
        string text = allDone
            ? "All set"
            : doneCount.ToString(CultureInfo.InvariantCulture) + " of " + total.ToString(CultureInfo.InvariantCulture);

        var pillBtn = new UIButton
        {
            Class = "flex h-[44px] w-full items-center justify-between gap-2.5 px-3 text-xs font-medium text-foreground hover:bg-surface-muted/50 transition-colors cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
            OnClick = _ => ExpandShell(),
            Children =
            [
                new Div
                {
                    Class = "flex items-center gap-2 min-w-0",
                    Children =
                    [
                        ring,
                        new Span { Class = "truncate tabular-nums font-semibold", Children = [new UIText(text)] },
                    ],
                },
                BlockParts.Glyph(ArcIcons.ChevronUp, "size-3.5 text-secondary shrink-0"),
            ],
        };
        pillBtn.Attributes["type"] = "button";
        pillBtn.Attributes["aria-label"] = "Expand onboarding checklist (" + doneCount.ToString(CultureInfo.InvariantCulture) + " of " + total.ToString(CultureInfo.InvariantCulture) + " completed)";
        pillBtn.Attributes["data-slot"] = "arc-onboarding-tour-pill";
        return pillBtn;
    }

    private Node BuildTourTooltipContent(IReadOnlyList<TourStep> steps, int doneCount, int total)
    {
        var step = FindStep(steps, _activeStepId) ?? steps[0];
        int stepIndex = IndexOfStep(steps, step.Id);
        bool stepJustDone = string.Equals(_justCompletedStepId, step.Id, StringComparison.Ordinal);
        bool stepDone = _completed.Contains(step.Id);
        int remainingOpen = total - doneCount;

        var topLeftChildren = new NodeList(2)
        {
            new Span
            {
                Class = "text-[11px] font-medium tabular-nums text-muted",
                Children = [new UIText("Step " + (stepIndex + 1).ToString(CultureInfo.InvariantCulture) + " of " + total.ToString(CultureInfo.InvariantCulture))],
            },
        };
        if (stepJustDone || stepDone)
        {
            topLeftChildren.Add(new Badge
            {
                Variant = BadgeVariant.Success,
                ShowDot = true,
                Children = [new UIText("Done")],
            });
        }

        var closeBtn = new UIButton
        {
            Class = "inline-flex size-6 items-center justify-center rounded-control text-muted hover:bg-surface-muted hover:text-foreground transition-colors cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
            OnClick = _ => SkipTour(),
            Children = [BlockParts.Glyph(ArcIcons.X, "size-3.5")],
        };
        closeBtn.Attributes["type"] = "button";
        closeBtn.Attributes["aria-label"] = "Close tour";

        var skipBtn = new UIButton
        {
            Class = "inline-flex h-7 items-center justify-center rounded-control px-2.5 text-xs font-medium text-secondary hover:bg-surface-muted hover:text-foreground transition-colors cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
            OnClick = _ => SkipTour(),
            Children = [new UIText("Skip")],
        };
        skipBtn.Attributes["type"] = "button";
        skipBtn.Attributes["data-slot"] = "arc-onboarding-tour-skip";

        string primaryLabel = stepJustDone
            ? "Done"
            : stepDone
                ? (remainingOpen > 0 ? "Next" : "Finish")
                : "Mark done";

        var primaryBtn = new UIButton
        {
            Ref = _tooltipPrimaryBtnRef,
            Class = BlockParts.Cn(
                "inline-flex h-7 items-center justify-center gap-1 rounded-control px-3 text-xs font-medium transition-colors cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
                stepJustDone
                    ? "bg-success text-accent-foreground"
                    : "bg-accent text-accent-foreground hover:bg-accent-strong"),
            OnClick = _ => HandleTooltipPrimaryClick(step),
            Children =
            [
                new UIText(primaryLabel),
                BlockParts.Glyph(stepJustDone ? ArcIcons.Check : ArcIcons.ArrowRight, "size-3.5"),
            ],
        };
        primaryBtn.Attributes["type"] = "button";
        primaryBtn.Attributes["data-slot"] = "arc-onboarding-tour-primary";

        string hintText = stepJustDone
            ? "Done! Moving to the next step..."
            : OnboardingTourDefaults.TargetHintFor(step.Target);

        return new Div
        {
            Class = "flex w-full flex-col gap-2.5 p-4",
            Children =
            [
                new Div
                {
                    Class = "flex items-center justify-between gap-2",
                    Children =
                    [
                        new Div { Class = "flex items-center gap-2", Children = topLeftChildren },
                        closeBtn,
                    ],
                },
                new Div
                {
                    Class = "flex flex-col gap-1",
                    Children =
                    [
                        new Div { Class = "text-sm font-semibold text-foreground leading-snug", Children = [new UIText(step.Title)] },
                        new Div { Class = "text-xs text-secondary leading-relaxed", Children = [new UIText(step.Body)] },
                    ],
                },
                new Div
                {
                    Class = BlockParts.Cn(
                        "rounded-control px-2.5 py-1.5 text-[11px] font-medium",
                        stepJustDone
                            ? "bg-success-subtle text-success"
                            : "bg-surface-muted/70 text-secondary"),
                    Children = [new UIText(hintText)],
                },
                new Div
                {
                    Class = "flex items-center justify-between gap-2 pt-1",
                    Children = [skipBtn, primaryBtn],
                },
            ],
        };
    }

    private DrawingSurface BuildProgressRingSurface(float size, int doneCount, int total)
    {
        _ringPaintDelegate ??= PaintRingSurface;
        var ring = new DrawingSurface(_ringPaintDelegate)
        {
            Ref = _ringSurfaceRef,
            Width = size,
            Height = size,
            PaintVersion = _ringPaintVersion,
            Class = "block shrink-0 pointer-events-none",
        };
        ring.Attributes["role"] = "progressbar";
        ring.Attributes["aria-label"] = "Onboarding progress";
        ring.Attributes["aria-valuemin"] = "0";
        ring.Attributes["aria-valuemax"] = total.ToString(CultureInfo.InvariantCulture);
        ring.Attributes["aria-valuenow"] = doneCount.ToString(CultureInfo.InvariantCulture);
        ring.Attributes["aria-valuetext"] = string.Create(CultureInfo.InvariantCulture, $"{doneCount} of {total} completed");
        ring.Attributes["data-slot"] = "arc-onboarding-tour-ring";
        return ring;
    }

    // ---- Real Workspace Actions (performing them completes matching tour steps!) ----

    private void HandleCreateProjectAction(IReadOnlyList<TourStep> steps)
    {
        string name = s_newProjectNames[_projectSeed % s_newProjectNames.Length];
        _projectSeed++;
        _projects.Insert(0, new OnboardingTourDefaults.SampleProject(
            Id: "p-new-" + _projectSeed.ToString(CultureInfo.InvariantCulture),
            Name: name,
            Repo: "acme/" + name.ToLowerInvariant().Replace(' ', '-'),
            Owner: "You",
            Status: "Active",
            Updated: "Just now",
            Tone: BlockStatusTone.Accent));

        CompleteStepsForTarget(steps, "create");
        BumpRevision();
    }

    private void HandleInviteAction(IReadOnlyList<TourStep> steps)
    {
        string person = s_invitees[_inviteSeed % s_invitees.Length];
        _inviteSeed++;
        if (!_teammates.Contains(person))
        {
            _teammates.Add(person);
        }

        CompleteStepsForTarget(steps, "invite");
        BumpRevision();
    }

    private void HandleConnectRepoAction(IReadOnlyList<TourStep> steps)
    {
        _repoConnected = true;
        CompleteStepsForTarget(steps, "connect");
        BumpRevision();
    }

    private void HandleFilterAction(IReadOnlyList<TourStep> steps)
    {
        _filterIndex = (_filterIndex + 1) % s_statusFilters.Length;
        CompleteStepsForTarget(steps, "filter");
        BumpRevision();
    }

    private void CompleteStepsForTarget(IReadOnlyList<TourStep> steps, string target)
    {
        for (int i = 0; i < steps.Count; i++)
        {
            if (string.Equals(steps[i].Target, target, StringComparison.Ordinal))
            {
                CompleteStepInternal(steps, steps[i]);
                return;
            }
        }
    }

    // ---- Tour State Machine ----

    private void StartOrResumeTour()
    {
        var steps = EffectiveSteps;
        string? nextId = null;

        if (!string.IsNullOrEmpty(_resumeStepId) && !_completed.Contains(_resumeStepId) && FindStep(steps, _resumeStepId) is not null)
        {
            nextId = _resumeStepId;
        }
        else
        {
            nextId = FindFirstIncompleteStepId(steps);
        }

        if (string.IsNullOrEmpty(nextId))
        {
            nextId = steps.Count > 0 ? steps[0].Id : null;
        }

        if (!string.IsNullOrEmpty(nextId))
        {
            StartTourAt(nextId);
        }
    }

    private void StartTourAt(string stepId)
    {
        var steps = EffectiveSteps;
        var step = FindStep(steps, stepId);
        if (step is null) return;

        CaptureCurrentShellBeforeTransition();
        _advanceDeadline = -1f;
        _justCompletedStepId = null;
        _mode = TourShellMode.Tour;
        _activeStepId = step.Id;
        _pendingFocusPrimary = true;
        _pendingLayoutMeasure = true;
        _triggerReducedFade = true;

        int idx = IndexOfStep(steps, step.Id);
        _announcement = string.Create(CultureInfo.InvariantCulture, $"Step {idx + 1} of {steps.Count}: {step.Title}. {step.Body}");
        BumpRevision();
    }

    private void MinimizeShell()
    {
        if (_mode == TourShellMode.Minimized) return;
        CaptureCurrentShellBeforeTransition();
        _advanceDeadline = -1f;
        _justCompletedStepId = null;
        _mode = TourShellMode.Minimized;
        _pendingLayoutMeasure = true;
        _triggerReducedFade = true;
        _announcement = "Onboarding checklist minimized.";
        BumpRevision();
    }

    private void ExpandShell()
    {
        if (_mode == TourShellMode.Card) return;
        CaptureCurrentShellBeforeTransition();
        _advanceDeadline = -1f;
        _justCompletedStepId = null;
        _mode = TourShellMode.Card;
        _pendingLayoutMeasure = true;
        _triggerReducedFade = true;
        _announcement = "Onboarding checklist expanded.";
        BumpRevision();
    }

    private void SkipTour()
    {
        if (_mode != TourShellMode.Tour) return;
        var steps = EffectiveSteps;
        string skippedId = _activeStepId ?? (steps.Count > 0 ? steps[0].Id : string.Empty);
        var step = FindStep(steps, skippedId);

        CaptureCurrentShellBeforeTransition();
        _advanceDeadline = -1f;
        _justCompletedStepId = null;
        _resumeStepId = skippedId;
        _hasSkipped = true;
        _mode = TourShellMode.Card;
        _pendingLayoutMeasure = true;
        _triggerReducedFade = true;
        _announcement = step is not null
            ? $"Tour skipped at {step.Title}. Use Resume to pick up where you left off."
            : "Tour skipped. Use Resume to continue.";

        if (!string.IsNullOrEmpty(skippedId))
        {
            OnSkip?.Invoke(skippedId);
        }
        BumpRevision();
    }

    private void HandleTooltipPrimaryClick(TourStep step)
    {
        var steps = EffectiveSteps;
        if (!_completed.Contains(step.Id))
        {
            CompleteStepInternal(steps, step);
            BumpRevision();
        }
        else
        {
            AdvanceAfterCompletion(steps);
        }
    }

    private void CompleteStepInternal(IReadOnlyList<TourStep> steps, TourStep step)
    {
        bool newlyCompleted = _completed.Add(step.Id);
        if (!newlyCompleted) return;

        var motion = CurrentMotionLevel;
        if (motion == ArcMotionLevel.Full)
        {
            _checkProgress[step.Id] = 0.01f;
        }
        else
        {
            _checkProgress[step.Id] = 1f;
        }

        int doneCount = CountCompleted(steps);
        int total = steps.Count;
        bool allDone = total > 0 && doneCount >= total;
        float ratio = total > 0 ? (float)doneCount / total : 0f;
        _motion.SetRingTarget(ratio, allDone, motion, animate: true);

        _announcement = allDone
            ? $"Completed {step.Title}. All {total} onboarding steps are complete!"
            : $"Completed {step.Title}. {doneCount} of {total} steps done.";

        OnProgress?.Invoke(GetOrderedCompletedIds());

        if (_mode == TourShellMode.Tour && string.Equals(_activeStepId, step.Id, StringComparison.Ordinal))
        {
            if (motion == ArcMotionLevel.Off)
            {
                AdvanceAfterCompletion(steps, bump: false);
            }
            else
            {
                _justCompletedStepId = step.Id;
                _advanceDeadline = _clockSeconds + (motion == ArcMotionLevel.Reduced ? 0.16f : 0.56f);
                EnsureAnimationLoop();
            }
        }
        else if (motion == ArcMotionLevel.Full)
        {
            EnsureAnimationLoop();
        }
    }

    private void AdvanceAfterCompletion(IReadOnlyList<TourStep> steps, bool bump = true)
    {
        _advanceDeadline = -1f;
        _justCompletedStepId = null;

        string? nextOpen = FindNextIncompleteStepId(steps, _activeStepId);
        if (!string.IsNullOrEmpty(nextOpen))
        {
            CaptureCurrentShellBeforeTransition();
            _activeStepId = nextOpen;
            _mode = TourShellMode.Tour;
            _pendingFocusPrimary = true;
            _pendingLayoutMeasure = true;
            _triggerReducedFade = true;

            var nextStep = FindStep(steps, nextOpen);
            if (nextStep is not null)
            {
                int idx = IndexOfStep(steps, nextStep.Id);
                _announcement = string.Create(CultureInfo.InvariantCulture, $"Step {idx + 1} of {steps.Count}: {nextStep.Title}. {nextStep.Body}");
            }
        }
        else
        {
            CaptureCurrentShellBeforeTransition();
            _mode = TourShellMode.Card;
            _activeStepId = null;
            _resumeStepId = null;
            _hasSkipped = false;
            _pendingLayoutMeasure = true;
            _triggerReducedFade = true;
            _announcement = $"All {steps.Count} onboarding steps completed!";
        }

        if (bump)
        {
            BumpRevision();
        }
    }

    private void ResetTour()
    {
        CaptureCurrentShellBeforeTransition();
        _completed.Clear();
        var steps = EffectiveSteps;
        for (int i = 0; i < steps.Count; i++)
        {
            _checkProgress[steps[i].Id] = 0f;
        }
        _hasSkipped = false;
        _resumeStepId = null;
        _activeStepId = null;
        _justCompletedStepId = null;
        _advanceDeadline = -1f;
        _mode = TourShellMode.Card;
        _pendingLayoutMeasure = true;
        _motion.SetRingTarget(0f, false, CurrentMotionLevel, animate: true);
        _announcement = "Onboarding checklist reset.";
        BumpRevision();
    }

    // ---- Keyboard & Global Escape Handling ----

    private void HandleKeyDown(KeyEvent e)
    {
        if (e.DefaultPrevented) return;
        if (_mode == TourShellMode.Tour && string.Equals(e.Key, "Escape", StringComparison.Ordinal))
        {
            e.PreventDefault();
            SkipTour();
        }
    }

    private void AttachInputListener()
    {
        var root = Root;
        if (ReferenceEquals(_subscribedInputRoot, root)) return;
        DetachInputListener();
        if (root is not null)
        {
            root.Input.PreviewKeyDown += HandleKeyDown;
            _subscribedInputRoot = root;
        }
    }

    private void DetachInputListener()
    {
        if (_subscribedInputRoot is not null)
        {
            _subscribedInputRoot.Input.PreviewKeyDown -= HandleKeyDown;
            _subscribedInputRoot = null;
        }
    }

    // ---- Layout Measurement & Responsive Geometry ----

    private void HandleFrameBoxChanged(Size newSize)
    {
        if (newSize.Width <= 1f || newSize.Height <= 1f) return;

        bool sizeChanged = MathF.Abs(newSize.Width - _frameSize.Width) > 0.5f
            || MathF.Abs(newSize.Height - _frameSize.Height) > 0.5f;
        _frameSize = newSize;

        bool nextHideSidebar = newSize.Width < 700f;
        bool nextCompactHeader = newSize.Width < 520f;
        bool breakpointsChanged = nextHideSidebar != _hideSidebar || nextCompactHeader != _compactHeader;

        if (breakpointsChanged)
        {
            _hideSidebar = nextHideSidebar;
            _compactHeader = nextCompactHeader;
            _hasInitialLayout = false;
            _pendingLayoutMeasure = true;
            BumpRevision();
            return;
        }

        if (sizeChanged)
        {
            SyncLayoutAndTargets(forceMeasure: true);
        }
    }

    private void CaptureCurrentShellBeforeTransition()
    {
        if (_frameRef.Current is { } frameEl && _shellRef.Current is { } shellEl)
        {
            var fRect = frameEl.GetBoundingClientRect();
            var sRect = shellEl.GetBoundingClientRect();
            if (fRect.Width > 1f && sRect.Width > 1f && sRect.Height > 1f)
            {
                var local = new Rect(sRect.Left - fRect.Left, sRect.Top - fRect.Top, sRect.Width, sRect.Height);
                _motion.CaptureShellGeometry(local, _motion.ShellRadius);
            }
        }
    }

    private void SyncLayoutAndTargets(bool forceMeasure)
    {
        if (_frameRef.Current is not { } frameEl) return;

        var fRect = frameEl.GetBoundingClientRect();
        bool hasRealFrame = fRect.Width > 1f && fRect.Height > 1f;
        if (hasRealFrame)
        {
            _frameSize = fRect.Size;
        }

        bool needMeasure = forceMeasure
            || _measuredMode != _mode
            || !string.Equals(_measuredStepId, _activeStepId, StringComparison.Ordinal)
            || MathF.Abs(_measuredFrameSize.Width - _frameSize.Width) > 0.5f
            || MathF.Abs(_measuredFrameSize.Height - _frameSize.Height) > 0.5f;

        if (!needMeasure) return;

        _measuredMode = _mode;
        _measuredStepId = _activeStepId;
        _measuredFrameSize = _frameSize;

        bool isFirstRealLayout = !_hasInitialLayout;
        if (hasRealFrame)
        {
            _hasInitialLayout = true;
        }

        var motion = isFirstRealLayout ? ArcMotionLevel.Off : CurrentMotionLevel;
        bool reducedFade = !isFirstRealLayout && _triggerReducedFade;
        _triggerReducedFade = false;

        float measuredContentH = 0f;
        if (_shellContentRef.Current is { } contentEl)
        {
            var cRect = contentEl.GetBoundingClientRect();
            if (cRect.Height > 10f)
            {
                measuredContentH = cRect.Height;
            }
        }

        if (_mode == TourShellMode.Minimized)
        {
            var pillRect = OnboardingTourMotionEngine.ComputePillRect(_frameSize);
            _motion.SetShellTarget(pillRect, OnboardingTourMotionEngine.PillRadius, motion, reducedFade);
            _motion.SetIrisOpen(_frameSize, motion);
            _tooltipPlacedAbove = false;
        }
        else if (_mode == TourShellMode.Tour)
        {
            var steps = EffectiveSteps;
            var active = FindStep(steps, _activeStepId) ?? steps[0];
            var targetRect = MeasureDataTourRect(frameEl, fRect, active.Target);
            float tooltipH = measuredContentH > 40f ? measuredContentH : 196f;
            var placement = OnboardingTourMotionEngine.ComputeTooltipPlacement(targetRect, _frameSize, tooltipH);
            _tooltipPlacedAbove = placement.PlacedAbove;

            var shellTarget = new Rect(placement.X, placement.Y, placement.Width, placement.Height);
            _motion.SetShellTarget(shellTarget, OnboardingTourMotionEngine.TooltipRadius, motion, reducedFade);
            _motion.SetIrisTarget(targetRect, _frameSize, motion);
        }
        else
        {
            float cardH = measuredContentH > 60f ? measuredContentH : EstimateCardHeight(EffectiveSteps.Count);
            var cardRect = OnboardingTourMotionEngine.ComputeCardRect(_frameSize, cardH);
            _motion.SetShellTarget(cardRect, OnboardingTourMotionEngine.CardRadius, motion, reducedFade);
            _motion.SetIrisOpen(_frameSize, motion);
            _tooltipPlacedAbove = false;
        }

        ApplyShellStyleOverrides();
        InvalidateSpotlight();
        InvalidateRing();

        if (NeedsAnimationTick())
        {
            EnsureAnimationLoop();
        }
        else
        {
            StopAnimationLoop();
        }
    }

    private Rect MeasureDataTourRect(Element frameEl, Rect frameRect, string target)
    {
        var targetEl = FindElementByDataTour(frameEl, target);
        if (targetEl is not null)
        {
            var tRect = targetEl.GetBoundingClientRect();
            if (tRect.Width > 1f && tRect.Height > 1f)
            {
                return new Rect(
                    tRect.Left - frameRect.Left,
                    tRect.Top - frameRect.Top,
                    tRect.Width,
                    tRect.Height);
            }
        }

        // Graceful fallback if custom steps reference an external target not present in sample workspace
        float w = MathF.Min(140f, _frameSize.Width * 0.35f);
        float h = 36f;
        return new Rect((_frameSize.Width - w) * 0.5f, 72f, w, h);
    }

    private static Element? FindElementByDataTour(Element root, string target)
    {
        if (string.Equals(root.GetAttribute("data-tour"), target, StringComparison.Ordinal))
        {
            return root;
        }
        foreach (var child in root.Children)
        {
            if (child is Element ce)
            {
                var hit = FindElementByDataTour(ce, target);
                if (hit is not null) return hit;
            }
        }
        return null;
    }

    // ---- Unified Zero-Rebuild 60 Hz Animation Loop ----

    private bool NeedsAnimationTick()
    {
        if (_motion.IsAnimating || _advanceDeadline >= 0f) return true;
        return HasActiveCheckAnimations();
    }

    private bool HasActiveCheckAnimations()
    {
        foreach (var (stepId, progress) in _checkProgress)
        {
            float target = _completed.Contains(stepId) ? 1f : 0f;
            if (MathF.Abs(target - progress) > 0.005f) return true;
        }
        return false;
    }

    private void EnsureAnimationLoop()
    {
        if (_frameSchedule is not null || !IsMounted) return;
        var clock = Root?.Clock;
        if (clock is null) return;
        _tickAction ??= OnFrameTick;
        _frameSchedule = clock.Schedule(s_frameStep, _tickAction);
    }

    private void StopAnimationLoop()
    {
        _frameSchedule?.Dispose();
        _frameSchedule = null;
    }

    private void OnFrameTick()
    {
        _frameSchedule = null;
        if (!IsMounted) return;

        FrameTickCount++;
        const float dt = 1f / 60f;
        _clockSeconds += dt;

        bool wasShellMoving = _motion.IsShellMoving || _motion.IsFadeMoving;
        bool wasIrisMoving = _motion.IsIrisMoving;
        bool wasRingMoving = _motion.IsRingMoving;

        bool motionActive = _motion.Step(dt);

        if (wasShellMoving || _motion.IsShellMoving || _motion.IsFadeMoving)
        {
            ApplyShellStyleOverrides();
        }
        if (wasIrisMoving || _motion.IsIrisMoving)
        {
            InvalidateSpotlight();
        }
        if (wasRingMoving || _motion.IsRingMoving)
        {
            InvalidateRing();
        }

        // Step per-item checkmark stroke animations (zero DOM rebuilds)
        bool checksActive = false;
        if (_checkProgress.Count > 0)
        {
            List<string>? dirtyChecks = null;
            foreach (var (stepId, cur) in _checkProgress)
            {
                float target = _completed.Contains(stepId) ? 1f : 0f;
                if (MathF.Abs(target - cur) > 0.005f)
                {
                    dirtyChecks ??= new List<string>(2);
                    dirtyChecks.Add(stepId);
                }
            }

            if (dirtyChecks is not null)
            {
                for (int i = 0; i < dirtyChecks.Count; i++)
                {
                    string sid = dirtyChecks[i];
                    float cur = _checkProgress[sid];
                    float target = _completed.Contains(sid) ? 1f : 0f;
                    float next = cur < target
                        ? MathF.Min(target, cur + dt / 0.28f)
                        : MathF.Max(target, cur - dt / 0.16f);
                    _checkProgress[sid] = next;
                    if (MathF.Abs(target - next) > 0.005f)
                    {
                        checksActive = true;
                    }
                    if (_stepCheckRefs.TryGetValue(sid, out var r) && r.Current is DrawingSurfaceElement dse)
                    {
                        dse.InvalidatePaint();
                    }
                }
                _checkPaintVersion++;
            }
        }

        // Auto-advance timer after brief "Done" feedback in tour mode
        bool pendingAdvance = false;
        if (_advanceDeadline >= 0f)
        {
            if (_clockSeconds >= _advanceDeadline)
            {
                AdvanceAfterCompletion(EffectiveSteps, bump: true);
            }
            else
            {
                pendingAdvance = true;
            }
        }

        if (motionActive || checksActive || pendingAdvance)
        {
            EnsureAnimationLoop();
        }
    }

    private void ApplyShellStyleOverrides()
    {
        if (_shellRef.Current is not { } shellEl) return;
        var rect = _motion.ShellRect;
        shellEl.SetStyleOverride("left", FormattableString.Invariant($"{rect.Left:0.##}px"));
        shellEl.SetStyleOverride("top", FormattableString.Invariant($"{rect.Top:0.##}px"));
        shellEl.SetStyleOverride("width", FormattableString.Invariant($"{rect.Width:0.##}px"));
        shellEl.SetStyleOverride("height", _motion.IsShellMoving
            ? FormattableString.Invariant($"{rect.Height:0.##}px")
            : null);
        shellEl.SetStyleOverride("border-radius", FormattableString.Invariant($"{_motion.ShellRadius:0.##}px"));
        shellEl.SetStyleOverride("opacity", FormattableString.Invariant($"{_motion.ShellFadeOpacity:0.###}"));
    }

    private void PaintSpotlightSurface(DrawingSurfacePaintContext ctx)
        => _visuals.PaintSpotlight(ctx, _motion);

    private void PaintRingSurface(DrawingSurfacePaintContext ctx)
        => _visuals.PaintProgressRing(ctx, _motion);

    private void InvalidateSpotlight()
    {
        _spotlightPaintVersion++;
        (_spotlightRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
    }

    private void InvalidateRing()
    {
        _ringPaintVersion++;
        (_ringSurfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
    }

    // ---- Helpers ----

    private void EnsureInitialized(IReadOnlyList<TourStep> steps)
    {
        if (_initialized) return;
        _initialized = true;

        for (int i = 0; i < steps.Count; i++)
        {
            if (steps[i].Done)
            {
                _completed.Add(steps[i].Id);
                _checkProgress[steps[i].Id] = 1f;
            }
            else
            {
                _checkProgress[steps[i].Id] = 0f;
            }
        }

        if (DefaultCompleted is { Count: > 0 } defaults)
        {
            for (int i = 0; i < defaults.Count; i++)
            {
                string id = defaults[i];
                if (!string.IsNullOrEmpty(id))
                {
                    _completed.Add(id);
                    _checkProgress[id] = 1f;
                }
            }
        }
    }

    private int CountCompleted(IReadOnlyList<TourStep> steps)
    {
        int count = 0;
        for (int i = 0; i < steps.Count; i++)
        {
            if (_completed.Contains(steps[i].Id)) count++;
        }
        return count;
    }

    private List<string> GetOrderedCompletedIds()
    {
        var steps = EffectiveSteps;
        var list = new List<string>(_completed.Count);
        for (int i = 0; i < steps.Count; i++)
        {
            if (_completed.Contains(steps[i].Id))
            {
                list.Add(steps[i].Id);
            }
        }
        return list;
    }

    private static TourStep? FindStep(IReadOnlyList<TourStep> steps, string? id)
    {
        if (string.IsNullOrEmpty(id)) return null;
        for (int i = 0; i < steps.Count; i++)
        {
            if (string.Equals(steps[i].Id, id, StringComparison.Ordinal)) return steps[i];
        }
        return null;
    }

    private static int IndexOfStep(IReadOnlyList<TourStep> steps, string id)
    {
        for (int i = 0; i < steps.Count; i++)
        {
            if (string.Equals(steps[i].Id, id, StringComparison.Ordinal)) return i;
        }
        return 0;
    }

    private string? FindFirstIncompleteStepId(IReadOnlyList<TourStep> steps)
    {
        for (int i = 0; i < steps.Count; i++)
        {
            if (!_completed.Contains(steps[i].Id)) return steps[i].Id;
        }
        return null;
    }

    private string? FindNextIncompleteStepId(IReadOnlyList<TourStep> steps, string? afterStepId)
    {
        if (steps.Count == 0) return null;
        int start = !string.IsNullOrEmpty(afterStepId) ? IndexOfStep(steps, afterStepId) : -1;
        for (int offset = 1; offset <= steps.Count; offset++)
        {
            int idx = (start + offset) % steps.Count;
            if (!_completed.Contains(steps[idx].Id))
            {
                return steps[idx].Id;
            }
        }
        return null;
    }

    private static float EstimateCardHeight(int stepCount)
        => 156f + Math.Max(1, stepCount) * 38f;

    private void BumpRevision() => _revision.Update(v => v + 1);
}
